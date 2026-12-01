using UnityEngine;

namespace Dreamscape.Core
{
    /// <summary>Tremulação suave de velas: varia a intensidade das luzes filhas com ruído, sem custo de física.</summary>
    public sealed class CandleFlicker : MonoBehaviour
    {
        [SerializeField] float amount = 0.12f;
        [SerializeField] float speed = 7f;

        Light[] lights;
        float[] baseIntensity;
        float seed;

        void Awake()
        {
            lights = GetComponentsInChildren<Light>();
            baseIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++)
                baseIntensity[i] = lights[i].intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float t = Time.time * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) * 0.7f + Mathf.PerlinNoise(t * 2.3f, seed + 5f) * 0.3f;
            for (int i = 0; i < lights.Length; i++)
                lights[i].intensity = baseIntensity[i] * (1f - amount + n * amount * 2f);
        }
    }
}
