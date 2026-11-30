using System;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dreamscape.Cutscenes
{
    public enum CutsceneExit { FirstPhase, Ending }

    [Serializable] public struct CamKey { public float time; public Vector3 position; public Vector3 euler; public float fov; }
    [Serializable] public struct PoseKey { public float time; public string pose; public float blendSeconds; }
    [Serializable] public struct MoveKey { public float time; public Vector3 position; public Vector3 euler; }
    [Serializable] public struct Caption { public float start; public float end; public string pt; public string en; }
    [Serializable] public struct FloatKey { public float time; public float value; }
    [Serializable] public struct Activation { public float time; public GameObject target; }

    [Serializable]
    public sealed class Actor
    {
        public Animator animator;
        [Tooltip("Objeto sem Animator (ex.: o caderno) movido pelos mesmos keyframes.")]
        public Transform body;
        public bool usePoses = true;
        public PoseKey[] poses = new PoseKey[0];
        public MoveKey[] moves = new MoveKey[0];
        [Tooltip("Envia a velocidade do movimento ao parâmetro Speed do Animator (caminhada).")]
        public bool driveLocomotion;
        [NonSerialized] public HumanPoseHandler handler;
        [NonSerialized] public HumanPose pose;
        [NonSerialized] public Vector3 lastPosition;
    }

    /// <summary>
    /// Toca uma cutscene montada por keyframes: câmera, atores (posição, poses humanoides sobre o Idle,
    /// caminhada), legendas em PT/EN, fades, peso do "volume de sonho", objetos que se ativam e créditos.
    /// Tudo é função do tempo (<see cref="Evaluate"/>), então dá para pré-visualizar e pular sem efeitos colaterais.
    /// Esc, Enter, Espaço ou clique pulam.
    /// </summary>
    public sealed class CutsceneDirector : MonoBehaviour
    {
        [SerializeField] float duration = 30f;
        [SerializeField] CutsceneExit exit;
        [SerializeField] Camera shotCamera;
        [SerializeField] CamKey[] cameraKeys = new CamKey[0];
        [SerializeField] Actor[] actors = new Actor[0];
        [SerializeField] Caption[] captions = new Caption[0];
        [SerializeField] FloatKey[] blackFade = new FloatKey[0];
        [SerializeField] FloatKey[] whiteFlash = new FloatKey[0];
        [SerializeField] FloatKey[] dreamWeight = new FloatKey[0];
        [SerializeField] Volume dreamVolume;
        [SerializeField] Activation[] activations = new Activation[0];
        [SerializeField] float creditsStart = -1f;
        [SerializeField] string[] credits = new string[0];

        float time;
        bool finished;
        Text caption, creditText, skipHint;
        Image black, white;
        RectTransform creditRoll;

        public float Duration => duration;
        public float Time01 => duration > 0f ? time / duration : 1f;

        void Start()
        {
            if (GameFlow.SkipCutscenes) { Finish(); return; }
            BuildUi();
            foreach (var a in activations) if (a.target != null) a.target.SetActive(false);
            foreach (var actor in actors)
                if (actor.animator != null) actor.lastPosition = actor.animator.transform.position;
            Evaluate(0f);
        }

        void Update()
        {
            if (finished) return;
            if (SkipPressed()) { Finish(); return; }
            time += UnityEngine.Time.deltaTime;
            Evaluate(time);
            if (time >= duration) Finish();
        }

        void LateUpdate()
        {
            if (!finished) ApplyPoses(time);
        }

        static bool SkipPressed()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) ||
                   (m != null && m.leftButton.wasPressedThisFrame) ||
                   (g != null && (g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame));
        }

        /// <summary>Coloca tudo no estado do instante t (câmera, atores, luz de sonho, interface).</summary>
        public void Evaluate(float t)
        {
            if (shotCamera != null && cameraKeys.Length > 0)
            {
                Sample(cameraKeys, t, out CamKey a, out CamKey b, out float k);
                shotCamera.transform.position = Vector3.Lerp(a.position, b.position, k);
                shotCamera.transform.rotation = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), k);
                shotCamera.fieldOfView = Mathf.Lerp(a.fov, b.fov, k);
            }
            foreach (var actor in actors)
            {
                Transform tr = actor.animator != null ? actor.animator.transform : actor.body;
                if (tr == null || actor.moves.Length == 0) continue;
                Sample(actor.moves, t, out MoveKey a, out MoveKey b, out float k);
                tr.position = Vector3.Lerp(a.position, b.position, k);
                tr.rotation = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), k);
                if (actor.driveLocomotion && actor.animator != null && UnityEngine.Time.deltaTime > 0f)
                {
                    Vector3 v = (tr.position - actor.lastPosition) / UnityEngine.Time.deltaTime;
                    actor.animator.SetFloat("Speed", new Vector2(v.x, v.z).magnitude, 0.15f, UnityEngine.Time.deltaTime);
                    actor.animator.SetBool("Grounded", true);
                }
                actor.lastPosition = tr.position;
            }
            foreach (var a in activations)
                if (a.target != null && t >= a.time && !a.target.activeSelf) a.target.SetActive(true);
            if (dreamVolume != null) dreamVolume.weight = Value(dreamWeight, t);
            if (black != null) black.color = new Color(0, 0, 0, Value(blackFade, t));
            if (white != null) white.color = new Color(1, 1, 1, Value(whiteFlash, t));
            if (caption != null) UpdateCaption(t);
            if (creditRoll != null)
            {
                bool on = creditsStart >= 0f && t >= creditsStart;
                creditRoll.gameObject.SetActive(on);
                if (on)
                {
                    float span = Mathf.Max(1f, duration - creditsStart);
                    float h = creditText.preferredHeight;
                    creditRoll.anchoredPosition = new Vector2(0f, Mathf.Lerp(-540f - h * 0.5f, 540f + h * 0.5f, (t - creditsStart) / span));
                }
            }
            if (skipHint != null) skipHint.color = new Color(1, 1, 1, Mathf.Clamp01((t - 1.5f) * 0.5f) * 0.45f);
        }

        /// <summary>Usado pela pré-visualização no editor.</summary>
        public void ApplyPosesAt(float t) => ApplyPoses(t);

        void ApplyPoses(float t)
        {
            foreach (var actor in actors)
            {
                if (!actor.usePoses || actor.animator == null || actor.poses.Length == 0 || actor.animator.avatar == null ||
                    !actor.animator.avatar.isHuman) continue;
                if (actor.handler == null)
                    actor.handler = new HumanPoseHandler(actor.animator.avatar, actor.animator.transform);
                actor.handler.GetHumanPose(ref actor.pose);

                // pose atual: a última que começou, misturada com a anterior durante o tempo de transição
                int cur = 0;
                for (int i = 0; i < actor.poses.Length; i++) if (actor.poses[i].time <= t) cur = i;
                var to = HumanPoses.Get(actor.poses[cur].pose);
                var from = HumanPoses.Get(cur > 0 ? actor.poses[cur - 1].pose : actor.poses[cur].pose);
                float blend = actor.poses[cur].blendSeconds <= 0f ? 1f :
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - actor.poses[cur].time) / actor.poses[cur].blendSeconds));

                for (int m = 0; m < HumanTrait.MuscleCount; m++)
                {
                    string name = HumanTrait.MuscleName[m];
                    from.Muscles.TryGetValue(name, out float va);
                    to.Muscles.TryGetValue(name, out float vb);
                    float add = Mathf.Lerp(va, vb, blend);
                    if (add != 0f) actor.pose.muscles[m] = Mathf.Clamp(actor.pose.muscles[m] + add, -1.4f, 1.4f);
                }
                float drop = Mathf.Lerp(from.HipDrop, to.HipDrop, blend);
                float pitch = Mathf.Lerp(from.BodyPitch, to.BodyPitch, blend);
                float scale = actor.animator.humanScale > 0f ? actor.animator.humanScale : 1f;
                actor.pose.bodyPosition += Vector3.down * (drop / scale);
                actor.pose.bodyRotation = actor.pose.bodyRotation * Quaternion.Euler(-pitch, 0f, 0f);
                actor.handler.SetHumanPose(ref actor.pose);
            }
        }

        static void Sample(CamKey[] keys, float t, out CamKey a, out CamKey b, out float k)
        {
            int i = 0;
            while (i < keys.Length - 1 && keys[i + 1].time <= t) i++;
            a = keys[i]; b = keys[Mathf.Min(i + 1, keys.Length - 1)];
            k = b.time > a.time ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a.time) / (b.time - a.time))) : 0f;
        }

        static void Sample(MoveKey[] keys, float t, out MoveKey a, out MoveKey b, out float k)
        {
            int i = 0;
            while (i < keys.Length - 1 && keys[i + 1].time <= t) i++;
            a = keys[i]; b = keys[Mathf.Min(i + 1, keys.Length - 1)];
            k = b.time > a.time ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a.time) / (b.time - a.time))) : 0f;
        }

        static float Value(FloatKey[] keys, float t)
        {
            if (keys == null || keys.Length == 0) return 0f;
            int i = 0;
            while (i < keys.Length - 1 && keys[i + 1].time <= t) i++;
            FloatKey a = keys[i], b = keys[Mathf.Min(i + 1, keys.Length - 1)];
            float k = b.time > a.time ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a.time) / (b.time - a.time))) : 0f;
            return Mathf.Lerp(a.value, b.value, k);
        }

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
            caption.color = new Color(1f, 0.95f, 0.86f, alpha);
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            if (exit == CutsceneExit.FirstPhase)
                GameFlow.StartFirstPhase();
            else
                GameFlow.FinishGame();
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

            // faixas de cinema
            foreach (int side in new[] { -1, 1 })
            {
                var bar = Box(root.transform, "Faixa", new Color(0, 0, 0, 1));
                bar.anchorMin = new Vector2(0f, side < 0 ? 0f : 1f);
                bar.anchorMax = new Vector2(1f, side < 0 ? 0f : 1f);
                bar.pivot = new Vector2(0.5f, side < 0 ? 0f : 1f);
                bar.sizeDelta = new Vector2(0f, 110f);
            }

            creditRoll = new GameObject("Créditos", typeof(RectTransform)).GetComponent<RectTransform>();
            creditRoll.SetParent(root.transform, false);
            creditRoll.sizeDelta = new Vector2(1600f, 10f);
            var bg = Box(root.transform, "Fundo dos créditos", Color.black);
            bg.SetSiblingIndex(0);
            bg.gameObject.SetActive(false);
            creditText = Label(creditRoll, string.Join("\n", credits), font, 30, TextAnchor.MiddleCenter);
            creditText.rectTransform.sizeDelta = new Vector2(1600f, 2400f);
            creditText.lineSpacing = 1.6f;
            creditRoll.gameObject.SetActive(false);

            black = Box(root.transform, "Fade", Color.clear).GetComponent<Image>();
            white = Box(root.transform, "Clarão", Color.clear).GetComponent<Image>();
            creditRoll.SetAsLastSibling();

            caption = Label(root.transform, "", font, 26, TextAnchor.MiddleCenter);
            caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            caption.rectTransform.anchoredPosition = new Vector2(0f, 175f);
            caption.rectTransform.sizeDelta = new Vector2(1700f, 120f);
            caption.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);

            skipHint = Label(root.transform, GameSettings.Text("ESC  pular", "ESC  skip"), font, 16, TextAnchor.MiddleRight);
            skipHint.rectTransform.anchorMin = skipHint.rectTransform.anchorMax = new Vector2(1f, 0f);
            skipHint.rectTransform.pivot = new Vector2(1f, 0f);
            skipHint.rectTransform.anchoredPosition = new Vector2(-40f, 40f);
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
