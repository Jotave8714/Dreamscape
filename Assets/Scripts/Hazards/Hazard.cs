using System.Collections.Generic;
using Dreamscape.Audio;
using Dreamscape.Characters;
using Dreamscape.PowerUps;
using Dreamscape.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Hazards
{
    /// <summary>
    /// Base das armadilhas: tocar o colisor (trigger) reinicia a fase, como a <see cref="PhaseFallZone"/>,
    /// a menos que o jogador tenha o escudo, que é gasto no lugar.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class Hazard : MonoBehaviour
    {
        /// <summary>Até onde o som de uma armadilha alcança (m). Longe disso ela fica muda.</summary>
        protected const float SoundRange = 11f;

        // várias armadilhas em sincronia (fileira de espinhos) soariam juntas: só a primeira de cada som toca
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => lastPlayed.Clear();

        bool restarting;
        AudioSource sfx;

        /// <summary>Armadilhas desligadas (laser apagado, prensa levantada) não ferem.</summary>
        protected virtual bool IsDangerous => true;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerStay(Collider other) => Touch(other);

        void OnTriggerEnter(Collider other) => Touch(other);

        void Touch(Collider other)
        {
            if (restarting || !IsDangerous || DeathScreen.IsPlaying)
                return;
            // a Moema também morre nas armadilhas
            MoemaChaser moema = other.GetComponentInParent<MoemaChaser>();
            if (moema != null)
            {
                moema.Kill();
                return;
            }
            PlayerInputController player = other.GetComponentInParent<PlayerInputController>();
            if (player == null)
                return;
            if (PlayerShield.IsProtected || Dreamscape.Core.DevCheats.Active)
                return;
            if (PlayerShield.TryAbsorb(player.gameObject))
            {
                OnShieldAbsorbed();
                return;
            }

            Scene scene = gameObject.scene;
            if (scene.buildIndex < 0)
            {
                Debug.LogError("Adicione a cena ao perfil de build para reiniciar a fase.", this);
                return;
            }
            restarting = true;
            DeathScreen.Play(() => SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single));
        }

        /// <summary>Gancho para áudio/efeito quando o escudo absorve o golpe.</summary>
        protected virtual void OnShieldAbsorbed() { }

        /// <summary>Ponto de onde o som sai: o centro do colisor (a bola do pêndulo, o feixe do laser...).</summary>
        protected Transform SoundAnchor
        {
            get
            {
                if (sfx == null) sfx = CreateSource(SoundRange);
                return sfx.transform;
            }
        }

        /// <summary>Cria uma fonte 3D de curto alcance no centro do colisor, que acompanha a armadilha.</summary>
        protected AudioSource CreateSource(float range)
        {
            Collider col = GetComponent<Collider>();
            Vector3 center = col is SphereCollider sphere ? sphere.center
                : col is BoxCollider box ? box.center
                : col is CapsuleCollider capsule ? capsule.center
                : Vector3.zero;
            var anchor = new GameObject("Som");
            anchor.transform.SetParent(transform, false);
            anchor.transform.localPosition = center;
            return GameAudio.NearbySource(anchor, range);
        }

        /// <summary>Efeito curto que só se ouve perto da armadilha.</summary>
        protected void PlaySound(string sound, float volume)
        {
            Vector3 at = SoundAnchor.position;
            if (GameAudio.ListenerDistance(at) > SoundRange)
                return;
            if (lastPlayed.TryGetValue(sound, out float last) && Time.time - last < 0.08f)
                return;
            AudioClip clip = GameAudio.Clip(sound);
            if (clip == null)
                return;
            lastPlayed[sound] = Time.time;
            sfx.pitch = 1f + Random.Range(-0.05f, 0.05f);
            sfx.PlayOneShot(clip, volume);
        }
    }
}
