using UnityEngine;
using UnityEngine.Rendering;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Jaula de sonho que segura a Moema antes de ela ser solta: grades brilhantes em círculo, um disco no chão
    /// e outro no alto. Treme cada vez mais perto da soltura e, ao abrir, as grades voam para fora e somem.
    /// Só visual (sem colisores).
    /// </summary>
    public sealed class MoemaCage : MonoBehaviour
    {
        const int Bars = 12;
        const float Radius = 0.8f, Height = 2.5f;
        static readonly Color Glow = new Color(0.55f, 0.25f, 1f);

        Transform[] bars;
        Vector3[] rest;
        Material material;
        float shake;
        float brokenAt = -1f;

        public static MoemaCage Build(Vector3 feet)
        {
            var go = new GameObject("Jaula da Moema");
            go.transform.position = feet;
            var cage = go.AddComponent<MoemaCage>();
            cage.Create();
            return cage;
        }

        /// <summary>0 = parada, 1 = tremendo forte (a soltura está chegando).</summary>
        public void SetShake(float amount) => shake = Mathf.Clamp01(amount);

        /// <summary>Abre a jaula: as grades voam para fora e somem.</summary>
        public void Break()
        {
            if (brokenAt < 0f)
                brokenAt = Time.time;
        }

        void Create()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader != null ? shader : Shader.Find("Standard"));
            material.SetColor("_BaseColor", new Color(0.18f, 0.08f, 0.35f));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Glow * 2.2f);

            bars = new Transform[Bars];
            rest = new Vector3[Bars];
            for (int i = 0; i < Bars; i++)
            {
                float a = i * Mathf.PI * 2f / Bars;
                rest[i] = new Vector3(Mathf.Cos(a) * Radius, Height * 0.5f, Mathf.Sin(a) * Radius);
                bars[i] = Piece(PrimitiveType.Cylinder, "Grade", rest[i], new Vector3(0.05f, Height * 0.5f, 0.05f));
            }
            Piece(PrimitiveType.Cylinder, "Base", new Vector3(0f, 0.02f, 0f), new Vector3(Radius * 2.15f, 0.02f, Radius * 2.15f));
            Piece(PrimitiveType.Cylinder, "Tampa", new Vector3(0f, Height, 0f), new Vector3(Radius * 2.15f, 0.03f, Radius * 2.15f));

            var light = new GameObject("Brilho da jaula").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = Vector3.up * 1.4f;
            light.type = LightType.Point;
            light.color = Glow;
            light.range = 5f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;
        }

        Transform Piece(PrimitiveType type, string name, Vector3 local, Vector3 scale)
        {
            var piece = GameObject.CreatePrimitive(type);
            Destroy(piece.GetComponent<Collider>());
            piece.name = name;
            piece.transform.SetParent(transform, false);
            piece.transform.localPosition = local;
            piece.transform.localScale = scale;
            var r = piece.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return piece.transform;
        }

        void Update()
        {
            if (brokenAt >= 0f)
            {
                // grades voam para fora girando e encolhem
                float k = (Time.time - brokenAt) / 0.6f;
                if (k >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
                for (int i = 0; i < Bars; i++)
                {
                    Vector3 outward = new Vector3(rest[i].x, 0f, rest[i].z).normalized;
                    bars[i].localPosition = rest[i] + outward * (k * 3f) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.8f;
                    bars[i].localRotation = Quaternion.AngleAxis(k * 220f, Vector3.Cross(Vector3.up, outward));
                    bars[i].localScale = new Vector3(0.05f, Height * 0.5f * (1f - k), 0.05f);
                }
                transform.GetChild(Bars).localScale *= 1f - Time.deltaTime * 4f;
                transform.GetChild(Bars + 1).localScale *= 1f - Time.deltaTime * 4f;
                return;
            }

            float pulse = 1.6f + Mathf.Sin(Time.time * (3f + shake * 12f)) * (0.5f + shake);
            material.SetColor("_EmissionColor", Glow * pulse);
            for (int i = 0; i < Bars; i++)
            {
                float j = shake * 0.035f;
                bars[i].localPosition = rest[i] + new Vector3(Random.Range(-j, j), 0f, Random.Range(-j, j));
            }
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }
    }
}
