using UnityEngine;

namespace Dreamscape
{
    /// <summary>Movimento lento de cenário de sonho: gira no próprio eixo e flutua. Sem física, só visual.</summary>
    public sealed class DreamDrift : MonoBehaviour
    {
        [SerializeField] Vector3 spinAxis = Vector3.up;
        [SerializeField] float degreesPerSecond = 10f;
        [SerializeField] float bobHeight = 0.3f;
        [SerializeField] float bobSpeed = 0.4f;

        Vector3 origin;
        float phase;

        public void Configure(Vector3 axis, float degrees, float bob, float speed)
        {
            spinAxis = axis; degreesPerSecond = degrees; bobHeight = bob; bobSpeed = speed;
        }

        void Start()
        {
            origin = transform.localPosition;
            phase = (transform.position.x * 0.37f + transform.position.z * 0.21f) % 6.28f;
        }

        void Update()
        {
            if (degreesPerSecond != 0f) transform.Rotate(spinAxis, degreesPerSecond * Time.deltaTime, Space.Self);
            if (bobHeight != 0f) transform.localPosition = origin + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
        }
    }
}
