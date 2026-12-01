using UnityEngine;

namespace Dreamscape.Dream
{
    /// <summary>
    /// Plataforma que some e volta no ritmo (tique de relógio): fica <see cref="onSeconds"/> sólida, pisca um aviso
    /// no fim e some por <see cref="offSeconds"/>. Ritmo pelo tempo da cena: toda tentativa é igual.
    /// </summary>
    public sealed class BlinkPlatform : MonoBehaviour
    {
        [SerializeField, Min(0.2f)] float onSeconds = 2f;
        [SerializeField, Min(0.2f)] float offSeconds = 1.2f;
        [SerializeField] float offset;
        const float Warning = 0.5f;

        Collider solid;
        Renderer[] visuals;
        Light[] lights;
        bool visible = true;

        public void Configure(float on, float off, float phase) { onSeconds = on; offSeconds = off; offset = phase; }

        void Awake()
        {
            solid = GetComponent<Collider>();
            visuals = GetComponentsInChildren<Renderer>();
            lights = GetComponentsInChildren<Light>();
        }

        void Update()
        {
            float cycle = onSeconds + offSeconds;
            float t = Mathf.Repeat(Time.timeSinceLevelLoad + offset, cycle);
            bool on = t < onSeconds;
            if (solid != null) solid.enabled = on;
            bool show = on && !(t > onSeconds - Warning && Mathf.Repeat(t * 10f, 1f) < 0.5f);
            if (show != visible)
            {
                visible = show;
                foreach (var r in visuals) r.enabled = show;
                foreach (var l in lights) l.enabled = show;
            }
        }
    }
}
