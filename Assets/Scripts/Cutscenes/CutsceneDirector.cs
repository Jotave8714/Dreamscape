using System;
using System.Collections.Generic;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Dreamscape.Cutscenes
{
    public enum CutsceneExit { FirstPhase, Ending }

    /// <summary>Quadro-chave de câmera. <c>cut</c> = começa um plano novo (corte seco, sem deslizar do anterior).</summary>
    [Serializable] public struct CamKey { public float time; public Vector3 position; public Vector3 euler; public float fov; public bool cut; }
    [Serializable] public struct PoseKey { public float time; public string pose; public float blendSeconds; }
    /// <summary>Posição do ator; <c>linear</c> = velocidade constante até o próximo (caminhada), senão suaviza.</summary>
    [Serializable] public struct MoveKey { public float time; public Vector3 position; public Vector3 euler; public bool linear; }
    /// <summary>Animação de captura de movimento a partir de <c>time</c>, com transição de <c>fade</c> segundos.</summary>
    [Serializable] public struct ClipKey { public float time; public AnimationClip clip; public float speed; public float offset; public float fade; public bool hold; }
    [Serializable] public struct Caption { public float start; public float end; public string pt; public string en; }
    [Serializable] public struct FloatKey { public float time; public float value; }
    [Serializable] public struct Activation { public float time; public GameObject target; }
    /// <summary>Efeito sonoro (Resources/Sons) disparado no instante <c>time</c>.</summary>
    [Serializable] public struct SoundCue { public float time; public string sound; public float volume; }

    [Serializable]
    public sealed class Actor
    {
        public Animator animator;
        [Tooltip("Objeto sem Animator (ex.: o caderno) movido pelos mesmos keyframes.")]
        public Transform body;
        public ClipKey[] clips = new ClipKey[0];
        public PoseKey[] poses = new PoseKey[0];
        public MoveKey[] moves = new MoveKey[0];
        [Tooltip("Envia a velocidade do movimento ao parâmetro Speed do Animator (caminhada da Moema).")]
        public bool driveLocomotion;
        [NonSerialized] public PlayableGraph graph;
        [NonSerialized] public AnimationMixerPlayable mixer;
        [NonSerialized] public AnimationClipPlayable[] playables;
        [NonSerialized] public Vector3 lastPosition;
        [NonSerialized] public RuntimeAnimatorController savedController;
    }

    /// <summary>
    /// Toca uma cutscene por keyframes: planos de câmera (com cortes secos e leve câmera na mão), atores com
    /// animações de captura de movimento misturadas e ajustes expressivos por cima, legendas PT/EN, fades,
    /// luz animada, volume de sonho, objetos que se ativam e créditos por cima da imagem.
    /// Tudo é função do tempo (<see cref="Evaluate"/>): dá para pré-visualizar no editor e pular sem efeitos colaterais.
    /// </summary>
    public sealed class CutsceneDirector : MonoBehaviour
    {
        [SerializeField] float duration = 30f;
        [SerializeField] CutsceneExit exit;
        [SerializeField] Camera shotCamera;
        [SerializeField] float handheld = 0.6f;
        [SerializeField] CamKey[] cameraKeys = new CamKey[0];
        [SerializeField] Actor[] actors = new Actor[0];
        [SerializeField] Caption[] captions = new Caption[0];
        [SerializeField] FloatKey[] blackFade = new FloatKey[0];
        [SerializeField] FloatKey[] whiteFlash = new FloatKey[0];
        [SerializeField] FloatKey[] dreamWeight = new FloatKey[0];
        [SerializeField] Volume dreamVolume;
        [SerializeField] FloatKey[] lightScale = new FloatKey[0];
        [SerializeField] Light[] animatedLights = new Light[0];
        [SerializeField] Activation[] activations = new Activation[0];
        [SerializeField] SoundCue[] sounds = new SoundCue[0];
        [SerializeField] float creditsStart = -1f;
        [SerializeField] string[] credits = new string[0];

        float time;
        bool finished;
        float[] baseIntensity;
        Text caption, creditText, skipHint;
        Image black, white;
        RectTransform creditRoll;

        public float Duration => duration;

        void Start()
        {
            if (GameFlow.SkipCutscenes) { Finish(); return; }
            BuildUi();
            foreach (var a in activations) if (a.target != null) a.target.SetActive(false);
            foreach (var actor in actors)
            {
                Transform tr = actor.body != null ? actor.body : (actor.animator != null ? actor.animator.transform : null);
                if (tr != null) actor.lastPosition = actor.moves.Length > 0 ? actor.moves[0].position : tr.position;
            }
            Evaluate(0f);
        }

        void Update()
        {
            if (finished) return;
            // o primeiro segundo ignora o pulo: quem chega apertando Espaço/clique (pulo do jogo) não pula sem querer
            // só conta um aperto novo depois do primeiro segundo (botão segurado desde o jogo não pula)
            if (time > 1f && SkipPressedNow()) skipArmed = true;
            if (!SkipHeld()) skipArmed = false;
            if (skipArmed) skipHold += Time.unscaledDeltaTime;
            else skipHold = Mathf.Max(0f, skipHold - Time.unscaledDeltaTime * 2f);
            if (skipHold >= SkipSeconds) { Finish(); return; }
            float previous = time > 0f ? time : -1f;
            time += Time.deltaTime;
            foreach (var cue in sounds)
                if (cue.time > previous && cue.time <= time)
                    Dreamscape.Audio.GameAudio.Play(cue.sound, null, cue.volume > 0f ? cue.volume : 1f);
            Evaluate(time);
            if (time >= duration) Finish();
        }

        void LateUpdate()
        {
            if (!finished) ApplyPosesAt(time);
        }

        void OnDestroy() => ReleaseGraphs();

        // segurar (não só apertar) para pular: um toque sem querer não joga a história fora
        const float SkipSeconds = 0.8f;
        float skipHold;
        bool skipArmed;

        static bool SkipPressedNow()
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) ||
                   (m != null && m.leftButton.wasPressedThisFrame) ||
                   (g != null && (g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame));
        }

        static bool SkipHeld()
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            return (k != null && (k.escapeKey.isPressed || k.enterKey.isPressed || k.spaceKey.isPressed)) ||
                   (m != null && m.leftButton.isPressed) ||
                   (g != null && (g.startButton.isPressed || g.buttonSouth.isPressed));
        }

        // ------------------------------------------------------------------ avaliação

        /// <summary>Coloca tudo no estado do instante t (câmera, atores, luzes, interface).</summary>
        public void Evaluate(float t)
        {
            EvaluateCamera(t);
            foreach (var actor in actors) EvaluateActor(actor, t);
            foreach (var a in activations)
                if (a.target != null && t >= a.time && !a.target.activeSelf) a.target.SetActive(true);
            if (dreamVolume != null) dreamVolume.weight = Value(dreamWeight, t, 0f);
            EvaluateLights(t);
            if (black != null) black.color = new Color(0, 0, 0, Value(blackFade, t, 0f));
            if (white != null) white.color = new Color(1, 1, 1, Value(whiteFlash, t, 0f));
            if (caption != null) UpdateCaption(t);
            UpdateCredits(t);
            if (skipHint != null)
            {
                float hold = Mathf.Clamp01(skipHold / SkipSeconds);
                skipHint.color = new Color(1, 1, 1, Mathf.Max(Mathf.Clamp01((t - 1.5f) * 0.5f) * 0.4f, hold > 0f ? 0.5f + hold * 0.5f : 0f));
                skipHint.text = GameSettings.Text("segure ESC para pular", "hold ESC to skip") + (hold > 0f ? "  " + new string('|', Mathf.CeilToInt(hold * 10f)) : "");
            }
        }

        void EvaluateCamera(float t)
        {
            if (shotCamera == null || cameraKeys.Length == 0) return;
            int i = 0;
            while (i < cameraKeys.Length - 1 && cameraKeys[i + 1].time <= t) i++;
            CamKey a = cameraKeys[i];
            CamKey b = i + 1 < cameraKeys.Length ? cameraKeys[i + 1] : a;
            // o próximo quadro começa outro plano: este plano fica no seu último enquadramento até o corte
            float k = b.cut || b.time <= a.time ? 0f : Ease(Mathf.Clamp01((t - a.time) / (b.time - a.time)));
            Vector3 pos = Vector3.Lerp(a.position, b.position, k);
            Quaternion rot = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), k);
            // câmera na mão: respiração leve e contínua, igual em todo plano
            if (handheld > 0f)
            {
                float n1 = Mathf.PerlinNoise(t * 0.35f, 1.3f) - 0.5f, n2 = Mathf.PerlinNoise(2.7f, t * 0.31f) - 0.5f;
                float n3 = Mathf.PerlinNoise(t * 0.27f, 5.1f) - 0.5f;
                rot *= Quaternion.Euler(n1 * 1.4f * handheld, n2 * 1.8f * handheld, n3 * 0.6f * handheld);
                pos += rot * new Vector3(n2, n1, 0f) * 0.02f * handheld;
            }
            shotCamera.transform.SetPositionAndRotation(pos, rot);
            shotCamera.fieldOfView = Mathf.Lerp(a.fov, b.fov, k);
        }

        void EvaluateActor(Actor actor, float t)
        {
            Transform tr = actor.body != null ? actor.body : (actor.animator != null ? actor.animator.transform : null);
            if (tr != null && actor.moves.Length > 0)
            {
                int i = 0;
                while (i < actor.moves.Length - 1 && actor.moves[i + 1].time <= t) i++;
                MoveKey a = actor.moves[i];
                MoveKey b = i + 1 < actor.moves.Length ? actor.moves[i + 1] : a;
                float raw = b.time > a.time ? Mathf.Clamp01((t - a.time) / (b.time - a.time)) : 0f;
                float k = a.linear ? raw : Ease(raw);
                tr.position = Vector3.Lerp(a.position, b.position, k);
                tr.rotation = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), a.linear ? Ease(Mathf.Clamp01(raw * 4f)) : k);
                if (actor.driveLocomotion && actor.animator != null)
                {
                    float dt = Mathf.Max(Time.deltaTime, 1e-4f);
                    Vector3 v = (tr.position - actor.lastPosition) / dt;
                    if ((tr.position - actor.lastPosition).sqrMagnitude > 4f) v = Vector3.zero; // corte de cena: teletransporte, não corrida
                    actor.animator.SetFloat("Speed", Application.isPlaying ? new Vector2(v.x, v.z).magnitude : (a.linear ? 1.3f : 0f), 0.15f, dt);
                    actor.animator.SetBool("Grounded", true);
                }
                actor.lastPosition = tr.position;
            }
            if (actor.animator != null && actor.clips.Length > 0) EvaluateClips(actor, t);
        }

        void EvaluateClips(Actor actor, float t)
        {
            EnsureGraph(actor);
            int cur = 0;
            for (int i = 0; i < actor.clips.Length; i++) if (actor.clips[i].time <= t) cur = i;
            for (int i = 0; i < actor.clips.Length; i++)
            {
                ClipKey c = actor.clips[i];
                float w = 0f;
                if (i == cur) w = c.fade > 0f ? Mathf.Clamp01((t - c.time) / c.fade) : 1f;
                else if (i == cur - 1)
                {
                    ClipKey n = actor.clips[cur];
                    w = n.fade > 0f ? 1f - Mathf.Clamp01((t - n.time) / n.fade) : 0f;
                }
                if (i == 0 && cur == 0) w = 1f;
                actor.mixer.SetInputWeight(i, w);
                if (w <= 0f || c.clip == null) continue;
                float speed = c.speed;
                float local = c.offset + Mathf.Max(0f, t - c.time) * speed;
                if (c.hold) local = Mathf.Min(local, c.clip.length - 0.001f);
                else if (c.clip.isLooping) local = Mathf.Repeat(local, c.clip.length);
                else local = Mathf.Min(local, c.clip.length - 0.001f);
                actor.playables[i].SetTime(local);
            }
            actor.graph.Evaluate(0f);
        }

        void EnsureGraph(Actor actor)
        {
            if (actor.graph.IsValid()) return;
            actor.savedController = actor.animator.runtimeAnimatorController;
            actor.animator.runtimeAnimatorController = null;
            actor.graph = PlayableGraph.Create("Cutscene " + actor.animator.name);
            actor.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(actor.graph, "anim", actor.animator);
            actor.mixer = AnimationMixerPlayable.Create(actor.graph, actor.clips.Length);
            output.SetSourcePlayable(actor.mixer);
            actor.playables = new AnimationClipPlayable[actor.clips.Length];
            for (int i = 0; i < actor.clips.Length; i++)
            {
                var p = AnimationClipPlayable.Create(actor.graph, actor.clips[i].clip);
                p.SetApplyFootIK(true);
                p.Pause();
                actor.playables[i] = p;
                actor.graph.Connect(p, 0, actor.mixer, i);
            }
            actor.graph.Play();
        }

        /// <summary>Libera os grafos de animação (pré-visualização no editor e ao sair da cena).</summary>
        public void ReleaseGraphs()
        {
            foreach (var actor in actors)
            {
                if (actor.graph.IsValid()) actor.graph.Destroy();
                if (actor.animator != null && actor.savedController != null && actor.animator.runtimeAnimatorController == null)
                    actor.animator.runtimeAnimatorController = actor.savedController;
            }
        }

        /// <summary>Ajustes expressivos por cima da animação do quadro (chamado no LateUpdate e na pré-visualização).</summary>
        public void ApplyPosesAt(float t)
        {
            foreach (var actor in actors)
            {
                if (actor.animator == null || actor.poses.Length == 0) continue;
                int cur = 0;
                for (int i = 0; i < actor.poses.Length; i++) if (actor.poses[i].time <= t) cur = i;
                var to = HumanPoses.Get(actor.poses[cur].pose);
                var from = HumanPoses.Get(cur > 0 ? actor.poses[cur - 1].pose : actor.poses[cur].pose);
                float blend = actor.poses[cur].blendSeconds <= 0f ? 1f :
                    Ease(Mathf.Clamp01((t - actor.poses[cur].time) / actor.poses[cur].blendSeconds));
                HumanPoses.Apply(actor.animator, from, to, blend);
            }
        }

        void EvaluateLights(float t)
        {
            if (animatedLights.Length == 0 || lightScale.Length == 0) return;
            if (baseIntensity == null || baseIntensity.Length != animatedLights.Length)
            {
                baseIntensity = new float[animatedLights.Length];
                for (int i = 0; i < animatedLights.Length; i++) baseIntensity[i] = animatedLights[i] != null ? animatedLights[i].intensity : 0f;
            }
            float s = Value(lightScale, t, 1f);
            for (int i = 0; i < animatedLights.Length; i++)
                if (animatedLights[i] != null) animatedLights[i].intensity = baseIntensity[i] * s;
        }

        static float Ease(float x) => x * x * (3f - 2f * x);

        static float Value(FloatKey[] keys, float t, float fallback)
        {
            if (keys == null || keys.Length == 0) return fallback;
            int i = 0;
            while (i < keys.Length - 1 && keys[i + 1].time <= t) i++;
            FloatKey a = keys[i], b = keys[Mathf.Min(i + 1, keys.Length - 1)];
            float k = b.time > a.time ? Ease(Mathf.Clamp01((t - a.time) / (b.time - a.time))) : 0f;
            return Mathf.Lerp(a.value, b.value, k);
        }

        // ------------------------------------------------------------------ interface

        void UpdateCaption(float t)
        {
            string text = null; float alpha = 0f;
            foreach (var c in captions)
                if (t >= c.start && t <= c.end)
                {
                    text = GameSettings.Text(c.pt, c.en);
                    alpha = Mathf.Clamp01(Mathf.Min(t - c.start, c.end - t) / 0.5f);
                }
            caption.text = text ?? "";
            caption.color = new Color(1f, 0.96f, 0.9f, alpha);
        }

        void UpdateCredits(float t)
        {
            if (creditRoll == null) return;
            bool on = creditsStart >= 0f && t >= creditsStart;
            creditRoll.gameObject.SetActive(on);
            if (!on) return;
            float span = Mathf.Max(1f, duration - creditsStart);
            float h = creditText.preferredHeight;
            creditRoll.anchoredPosition = new Vector2(0f, Mathf.Lerp(-540f - h * 0.5f, 540f + h * 0.5f, (t - creditsStart) / span));
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            // o grafo continua até a cena sair (OnDestroy): pular não congela o personagem durante a travessia
            if (exit == CutsceneExit.FirstPhase) GameFlow.StartFirstPhase();
            else GameFlow.FinishGame();
        }

        void BuildUi()
        {
            Font font = Resources.Load<Font>("Fonts/PressStart2P");
            var root = new GameObject("Interface da cutscene", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            black = Box(root.transform, "Fade", Color.clear).GetComponent<Image>();
            white = Box(root.transform, "Clarão", Color.clear).GetComponent<Image>();
            // faixas de cinema (2,39:1)
            foreach (int side in new[] { -1, 1 })
            {
                var bar = Box(root.transform, "Faixa", Color.black);
                bar.anchorMin = new Vector2(0f, side < 0 ? 0f : 1f);
                bar.anchorMax = new Vector2(1f, side < 0 ? 0f : 1f);
                bar.pivot = new Vector2(0.5f, side < 0 ? 0f : 1f);
                bar.sizeDelta = new Vector2(0f, 128f);
            }
            creditRoll = new GameObject("Créditos", typeof(RectTransform)).GetComponent<RectTransform>();
            creditRoll.SetParent(root.transform, false);
            creditRoll.sizeDelta = new Vector2(1600f, 10f);
            creditText = Label(creditRoll, string.Join("\n", credits), font, 30, TextAnchor.MiddleCenter);
            creditText.rectTransform.sizeDelta = new Vector2(1600f, 2600f);
            creditText.lineSpacing = 1.7f;
            creditText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
            creditRoll.gameObject.SetActive(false);

            caption = Label(root.transform, "", font, 24, TextAnchor.MiddleCenter);
            caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            caption.rectTransform.anchoredPosition = new Vector2(0f, 64f);
            caption.rectTransform.sizeDelta = new Vector2(1700f, 100f);
            caption.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);

            skipHint = Label(root.transform, GameSettings.Text("segure ESC para pular", "hold ESC to skip"), font, 14, TextAnchor.MiddleRight);
            skipHint.rectTransform.anchorMin = skipHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            skipHint.rectTransform.pivot = new Vector2(1f, 1f);
            skipHint.rectTransform.anchoredPosition = new Vector2(-40f, -48f);
            skipHint.rectTransform.sizeDelta = new Vector2(500f, 30f);
        }

        static RectTransform Box(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var r = go.GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color; img.raycastTarget = false;
            return r;
        }

        static Text Label(Transform parent, string text, Font font, int size, TextAnchor anchor)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }
}
