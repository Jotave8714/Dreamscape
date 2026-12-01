using Dreamscape.Characters;
using UnityEngine;

namespace Dreamscape.Dream
{
    /// <summary>
    /// Plataforma que vai e volta entre a posição inicial e <see cref="travel"/> (mundial), com pausa nas pontas.
    /// Leva o jogador junto quando ele está em pé em cima dela. Usa o tempo da cena, então toda tentativa é igual.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class MovingPlatform : MonoBehaviour
    {
        [SerializeField] Vector3 travel = new Vector3(0f, 0f, 4f);
        [SerializeField, Min(0.5f)] float period = 5f;
        [SerializeField, Range(0f, 0.45f)] float hold = 0.15f;
        [SerializeField] float offset;

        Vector3 start;
        Collider solid;
        CharacterController player;

        public void Configure(Vector3 worldTravel, float seconds, float pause, float phase)
        {
            travel = worldTravel; period = seconds; hold = pause; offset = phase;
        }

        void Awake()
        {
            start = transform.position;
            solid = GetComponent<Collider>();
        }

        float Position(float t)
        {
            float k = Mathf.Repeat((t + offset) / period, 1f);
            // vai (0 → 0,5) e volta (0,5 → 1), parando um pouco em cada ponta
            float half = k < 0.5f ? k * 2f : (1f - k) * 2f;
            float s = Mathf.Clamp01((half - hold) / (1f - 2f * hold));
            return s * s * (3f - 2f * s);
        }

        void Update()
        {
            Vector3 next = start + travel * Position(Time.timeSinceLevelLoad);
            Vector3 delta = next - transform.position;
            if (delta.sqrMagnitude < 1e-10f) return;
            bool carry = Standing();
            transform.position = next;
            if (carry) player.Move(delta);
        }

        bool Standing()
        {
            if (player == null)
            {
                var input = FindAnyObjectByType<PlayerInputController>();
                if (input == null) return false;
                player = input.GetComponent<CharacterController>();
                if (player == null) return false;
            }
            if (!player.isGrounded || solid == null) return false;
            Vector3 feet = player.transform.position + Vector3.up * 0.2f;
            return Physics.Raycast(feet, Vector3.down, out RaycastHit hit, 0.6f, ~0, QueryTriggerInteraction.Ignore) && hit.collider == solid;
        }
    }
}
