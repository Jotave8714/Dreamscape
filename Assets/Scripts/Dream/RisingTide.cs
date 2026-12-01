using Dreamscape.Characters;
using Dreamscape.Core;
using UnityEngine;

namespace Dreamscape.Dream
{
    /// <summary>
    /// Maré que sobe com o tempo (depois de <see cref="delay"/>): quem fica abaixo da superfície recomeça a fase.
    /// Para em <see cref="maxHeight"/>. O objeto é a própria superfície visual (seu Y é a altura da água).
    /// </summary>
    public sealed class RisingTide : MonoBehaviour
    {
        [SerializeField] float delay = 6f;
        [SerializeField] float speed = 0.35f;
        [SerializeField] float maxHeight = 20f;

        float startY;
        Transform player;

        public void Configure(float wait, float metersPerSecond, float top) { delay = wait; speed = metersPerSecond; maxHeight = top; }

        void Awake() => startY = transform.position.y;

        void Update()
        {
            float t = Mathf.Max(0f, Time.timeSinceLevelLoad - delay);
            Vector3 p = transform.position;
            p.y = Mathf.Min(maxHeight, startY + t * speed);
            transform.position = p;
            if (player == null)
            {
                var input = FindAnyObjectByType<PlayerInputController>();
                if (input != null) player = input.transform;
            }
            if (player != null && player.position.y + 0.3f < p.y && !GamePause.IsPaused && !DevCheats.Active)
                PhaseRestart.Restart(gameObject.scene);
        }
    }
}
