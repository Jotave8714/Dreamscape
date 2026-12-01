using UnityEngine;

namespace Dreamscape.Hazards
{
    /// <summary>Pêndulo que balança em torno do eixo local Z, a partir do pivô (topo do modelo).</summary>
    public sealed class PendulumTrap : Hazard
    {
        [SerializeField, Range(10f, 80f)] float angle = 55f;
        [SerializeField, Min(0.3f)] float period = 2.4f;
        [SerializeField, Min(0f)] float offset;
        [SerializeField] Vector3 axis = Vector3.forward;

        Quaternion rest;
        float lastAhead;

        // o "vuuush" tem o pico no meio do clipe: dispara um pouco antes de a bola passar pelo ponto mais baixo
        float Lead => Mathf.Min(0.35f, period * 0.2f);

        float Swing(float time) => Mathf.Sin((time + offset) / period * Mathf.PI * 2f);

        void Start()
        {
            rest = transform.localRotation;
            lastAhead = Swing(Time.timeSinceLevelLoad + Lead);
        }

        void Update()
        {
            float swing = Swing(Time.timeSinceLevelLoad) * angle;
            transform.localRotation = rest * Quaternion.AngleAxis(swing, axis);

            float ahead = Swing(Time.timeSinceLevelLoad + Lead);
            if (Mathf.Sign(ahead) != Mathf.Sign(lastAhead))
                PlaySound("pendulo_passa", 0.5f);
            lastAhead = ahead;
        }
    }
}
