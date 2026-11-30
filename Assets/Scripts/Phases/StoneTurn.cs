using UnityEngine;

namespace Dreamscape.Phases
{
    public sealed class StoneTurn : MonoBehaviour
    {
        Quaternion rest;

        void Awake() => rest = transform.localRotation;

        void Update()
        {
            float angle = 6f * Mathf.Sin(Time.time * 0.65f + transform.position.z * 0.4f);
            transform.localRotation = rest * Quaternion.Euler(0f, angle, 0f);
        }
    }
}
