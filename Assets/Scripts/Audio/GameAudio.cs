using System.Collections.Generic;
using System.Text.RegularExpressions;
using Dreamscape.Characters;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Audio
{
    /// <summary>
    /// Som do jogo: uma música por cena (Resources/Musica, com transição suave) e efeitos curtos (Resources/Sons)
    /// tocados de um pool. Liga sozinho antes da primeira cena e põe os passos no jogador e na Moema.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        const float MusicVolume = 0.42f;
        const float FadeSeconds = 1.4f;
        static GameAudio instance;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static readonly Regex PhaseNumber = new Regex(@"Fase(\d+)", RegexOptions.Compiled);

        AudioSource[] music;
        int current;
        float fade = 1f;
        string playing;
        readonly List<AudioSource> pool = new List<AudioSource>();
        int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            listener = null;
            cache.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static GameAudio Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Áudio do jogo");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<GameAudio>();
                }
                return instance;
            }
        }

        void Awake()
        {
            music = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                music[i] = gameObject.AddComponent<AudioSource>();
                music[i].playOnAwake = false;
                music[i].spatialBlend = 0f;
                music[i].volume = 0f;
                music[i].ignoreListenerPause = true;
            }
            for (int i = 0; i < 14; i++)
            {
                var child = new GameObject("Efeito " + i);
                child.transform.SetParent(transform, false);
                var s = child.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 2f;
                s.maxDistance = 28f;
                s.dopplerLevel = 0f;
                pool.Add(s);
            }
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            string key = MusicFor(scene.name, out bool loop);
            if (key != null) Instance.PlayMusic(key, loop);
            foreach (var motor in Object.FindObjectsByType<CharacterMotor>(FindObjectsInactive.Exclude))
                if (motor.GetComponent<PlayerInputController>() != null && motor.GetComponent<PlayerSounds>() == null)
                    motor.gameObject.AddComponent<PlayerSounds>();
            foreach (var moema in Object.FindObjectsByType<MoemaChaser>(FindObjectsInactive.Include))
                if (moema.GetComponent<MoemaSounds>() == null)
                    moema.gameObject.AddComponent<MoemaSounds>();
        }

        /// <summary>Qual música toca em cada cena; null = mantém a que está tocando.</summary>
        public static string MusicFor(string scene, out bool loop)
        {
            loop = true;
            if (scene == GameFlow.MenuScene) return "menu";
            if (scene == GameFlow.IntroScene) { loop = false; return "abertura"; }
            if (scene == GameFlow.FinalScene) { loop = false; return "final"; }
            if (scene == GameFlow.EndingScene) return "menu";
            var m = PhaseNumber.Match(scene ?? "");
            if (!m.Success) return null;
            // fases novas (Fase03..Fase10) usam as trilhas que combinam com cada ambiente
            switch (m.Groups[1].Value)
            {
                case "03": return "fase3";
                case "04": return "fase4";
                case "05": return "fase5";
                case "06": return "fase18";
                case "07": return "fase11";
                case "08": return "fase14";
                case "09": return "fase15";
                case "10": return "fase16";
            }
            return "fase" + m.Groups[1].Value;
        }

        /// <summary>Troca a música da cena (ex.: a perseguição da Moema). Ao recarregar a fase volta a música dela.</summary>
        public static void SwitchMusic(string key, bool loop = true)
        {
            if (!string.IsNullOrEmpty(key)) Instance.PlayMusic(key, loop);
        }

        /// <summary>Volta para a música da cena atual (ex.: depois que a Moema morre).</summary>
        public static void RestoreSceneMusic()
        {
            string key = MusicFor(SceneManager.GetActiveScene().name, out bool loop);
            if (key != null) Instance.PlayMusic(key, loop);
        }

        void PlayMusic(string key, bool loop)
        {
            if (key == playing && music[current].isPlaying) return;
            var clip = Load("Musica/" + key);
            playing = key;
            current = 1 - current;
            var src = music[current];
            src.clip = clip;
            src.loop = loop;
            src.volume = 0f;
            if (clip != null) src.Play();
            fade = 0f;
        }

        void Update()
        {
            if (fade >= 1f) return;
            fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeSeconds);
            music[current].volume = MusicVolume * fade;
            var old = music[1 - current];
            old.volume = MusicVolume * (1f - fade) * (old.clip != null ? 1f : 0f);
            if (fade >= 1f) old.Stop();
        }

        static AudioClip Load(string path)
        {
            if (!cache.TryGetValue(path, out var clip))
            {
                clip = Resources.Load<AudioClip>(path);
                cache[path] = clip;
            }
            return clip;
        }

        /// <summary>Toca um efeito de Resources/Sons. Com <paramref name="at"/>, o som sai daquele ponto do mundo.</summary>
        public static void Play(string sound, Vector3? at = null, float volume = 1f, float pitchJitter = 0.06f, bool ignorePause = false)
        {
            if (string.IsNullOrEmpty(sound)) return;
            var clip = Load("Sons/" + sound);
            if (clip == null) return;
            var self = Instance;
            var src = self.pool[self.next];
            self.next = (self.next + 1) % self.pool.Count;
            src.Stop();
            src.clip = clip;
            src.volume = volume;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.ignoreListenerPause = ignorePause;
            if (at.HasValue)
            {
                src.transform.position = at.Value;
                src.spatialBlend = 1f;
            }
            else
            {
                src.transform.localPosition = Vector3.zero;
                src.spatialBlend = 0f;
            }
            src.Play();
        }

        /// <summary>Clipe de Resources/Sons (ou null se não existir).</summary>
        public static AudioClip Clip(string sound) => string.IsNullOrEmpty(sound) ? null : Load("Sons/" + sound);

        /// <summary>
        /// Fonte 3D de curto alcance presa a um objeto do mundo (armadilhas): volume cai em linha reta até zero em
        /// <paramref name="range"/> metros, então só se ouve chegando perto. Respeita a pausa do jogo.
        /// </summary>
        public static AudioSource NearbySource(GameObject host, float range)
        {
            var s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = range;
            s.dopplerLevel = 0f;
            s.spread = 60f;
            return s;
        }

        static AudioListener listener;

        /// <summary>Distância do ouvinte (câmera) até <paramref name="point"/>; infinito se não houver ouvinte.</summary>
        public static float ListenerDistance(Vector3 point)
        {
            if (listener == null || !listener.isActiveAndEnabled)
                listener = Object.FindAnyObjectByType<AudioListener>();
            return listener == null ? float.PositiveInfinity : Vector3.Distance(listener.transform.position, point);
        }

        /// <summary>Toca uma das variações "nome_0", "nome_1"... ao acaso.</summary>
        public static void PlayVariant(string sound, int variants, Vector3? at = null, float volume = 1f) =>
            Play(sound + "_" + Random.Range(0, variants), at, volume);
    }

    /// <summary>Passos, pulo e aterrissagem do jogador.</summary>
    public sealed class PlayerSounds : MonoBehaviour
    {
        const float Stride = 1.7f;
        CharacterMotor motor;
        float travelled;
        bool wasGrounded = true;
        float airborneSince;

        void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            airborneSince = Time.time;
            motor.Landed += OnLanded;
        }

        void OnDestroy()
        {
            if (motor != null) motor.Landed -= OnLanded;
        }

        void Update()
        {
            if (motor == null || Time.deltaTime <= 0f) return;
            bool grounded = motor.IsGrounded;
            if (grounded)
            {
                float speed = motor.HorizontalSpeed;
                if (speed > 0.4f)
                {
                    travelled += speed * Time.deltaTime;
                    if (travelled >= Stride)
                    {
                        travelled = 0f;
                        GameAudio.PlayVariant("passo", 4, null, motor.IsCrouching ? 0.12f : Mathf.Lerp(0.2f, 0.34f, speed / Mathf.Max(1f, motor.SprintSpeed)));
                    }
                }
                else travelled = Stride * 0.6f;
            }
            else if (wasGrounded)
            {
                airborneSince = Time.time;
                if (motor.Velocity.y > 1.5f) GameAudio.Play("pulo", null, 0.22f);
            }
            wasGrounded = grounded;
        }

        void OnLanded()
        {
            if (Time.time - airborneSince > 0.3f) GameAudio.Play("aterrissagem", null, 0.4f);
            travelled = 0f;
        }
    }

    /// <summary>Passadas pesadas e o "bum" grave da Moema quando ela está por perto.</summary>
    public sealed class MoemaSounds : MonoBehaviour
    {
        Vector3 last;
        float travelled, nextCall;
        Transform player;
        MoemaChaser chaser;

        void Start()
        {
            chaser = GetComponent<MoemaChaser>();
            last = transform.position;
            nextCall = Time.time + Random.Range(2f, 4f);
            var p = FindAnyObjectByType<PlayerInputController>();
            if (p != null) player = p.transform;
        }

        void Update()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 d = transform.position - last; d.y = 0f;
            last = transform.position;
            // voando, sumida ou desmaiada não há passos nem gritos (o voo tem as batidas de asa)
            if (chaser != null && (chaser.IsFlying || chaser.IsDead || chaser.IsFainted)) { travelled = 0f; return; }
            travelled += d.magnitude;
            if (travelled > 1.3f)
            {
                travelled = 0f;
                GameAudio.PlayVariant("ema_passo", 3, transform.position, 0.55f);
            }
            if (player != null && Time.time >= nextCall)
            {
                nextCall = Time.time + Random.Range(6f, 11f);
                if ((player.position - transform.position).sqrMagnitude < 18f * 18f)
                    GameAudio.Play("ema_grito", transform.position + Vector3.up, 0.7f, 0.04f);
            }
        }
    }
}
