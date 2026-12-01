using Dreamscape.Characters;
using Dreamscape.Core;
using Dreamscape.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PhaseFallZone : MonoBehaviour
    {
        [SerializeField] bool checkPlayerBelowHeight;
        [SerializeField] float fallbackHeight = -8f;

        private bool restarting;
        PlayerInputController player;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        private void OnTriggerEnter(Collider other) => TryRestart(other);

        private void OnTriggerStay(Collider other) => TryRestart(other);

        void Update()
        {
            if (!checkPlayerBelowHeight || restarting || GamePause.IsPaused || DeathScreen.IsPlaying)
                return;

            if (player == null)
                player = FindAnyObjectByType<PlayerInputController>();
            if (player != null && player.gameObject.scene == gameObject.scene &&
                player.transform.position.y < fallbackHeight)
                Restart();
        }

        private void TryRestart(Collider other)
        {
            // a Moema empurrada para o vão morre aqui
            var moema = other.GetComponentInParent<Dreamscape.Characters.MoemaChaser>();
            if (moema != null)
            {
                moema.Kill();
                return;
            }
            if (restarting || Dreamscape.Core.DevCheats.Active || GamePause.IsPaused || DeathScreen.IsPlaying || !other.GetComponentInParent<PlayerInputController>())
                return;

            Restart();
        }

        void Restart()
        {
            restarting = true;
            var scene = gameObject.scene;
            if (scene.buildIndex < 0)
            {
                Debug.LogError("Adicione a cena ao perfil de build para reiniciar a fase.", this);
                return;
            }

            DeathScreen.Play(() => SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single));
        }
    }
}
