using System.Collections.Generic;
using UnityEngine;

namespace Dreamscape.UI
{
    /// <summary>Divide a tela em cacos (células de Voronoi): menores perto do ponto de impacto, maiores nas bordas.</summary>
    public static class CrackShards
    {
        public sealed class Shard
        {
            public List<Vector2> Points;   // contorno convexo, em coordenadas 0..1 da tela
            public Vector2 Center;
            public float Delay;            // cacos perto do impacto caem primeiro
            public Vector2 Push;
            public float Spin;
        }

        public static List<Shard> Build(Vector2 impact, float aspect, int seed)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var sites = new List<Vector2>();
            void Ring(int count, float rMin, float rMax)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = (i + R(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                    float r = R(rMin, rMax);
                    sites.Add(new Vector2(impact.x * aspect + Mathf.Cos(a) * r, impact.y + Mathf.Sin(a) * r));
                }
            }
            sites.Add(new Vector2(impact.x * aspect, impact.y));
            Ring(6, 0.04f, 0.09f);
            Ring(10, 0.16f, 0.3f);
            Ring(12, 0.45f, 0.75f);
            Ring(10, 0.9f, 1.4f);

            var shards = new List<Shard>();
            var box = new List<Vector2> { new Vector2(0, 0), new Vector2(aspect, 0), new Vector2(aspect, 1), new Vector2(0, 1) };
            for (int i = 0; i < sites.Count; i++)
            {
                var poly = new List<Vector2>(box);
                for (int j = 0; j < sites.Count && poly.Count > 2; j++)
                {
                    if (i == j) continue;
                    Vector2 mid = (sites[i] + sites[j]) * 0.5f, n = sites[j] - sites[i];
                    poly = Clip(poly, mid, n);
                }
                if (poly.Count < 3) continue;
                Vector2 c = Vector2.zero;
                foreach (var p in poly) c += p;
                c /= poly.Count;
                var shard = new Shard { Points = new List<Vector2>(), Center = new Vector2(c.x / aspect, c.y) };
                foreach (var p in poly) shard.Points.Add(new Vector2(p.x / aspect, p.y));
                Vector2 away = shard.Center - impact;
                shard.Delay = Mathf.Clamp01(away.magnitude * 0.55f) * 0.35f + R(0f, 0.08f);
                shard.Push = away.normalized * R(0.05f, 0.2f);
                shard.Spin = R(-260f, 260f);
                shards.Add(shard);
            }
            return shards;
        }

        // mantém o lado do polígono mais perto do sítio (n aponta para o vizinho)
        static List<Vector2> Clip(List<Vector2> poly, Vector2 mid, Vector2 n)
        {
            var result = new List<Vector2>();
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 a = poly[k], b = poly[(k + 1) % poly.Count];
                float da = Vector2.Dot(a - mid, n), db = Vector2.Dot(b - mid, n);
                if (da <= 0) result.Add(a);
                if ((da < 0 && db > 0) || (da > 0 && db < 0))
                    result.Add(a + (b - a) * (da / (da - db)));
            }
            return result;
        }

        /// <summary>Posição animada de um ponto do caco, em 0..1, durante a queda.</summary>
        public static Vector2 Transform(Shard s, Vector2 p, float fall, float aspect)
        {
            float f = Mathf.Clamp01((fall - s.Delay) / (1f - s.Delay));
            float ease = f * f;
            Vector2 local = p - s.Center;
            local.x *= aspect;
            float angle = s.Spin * ease * Mathf.Deg2Rad;
            float cs = Mathf.Cos(angle), sn = Mathf.Sin(angle);
            local = new Vector2(local.x * cs - local.y * sn, local.x * sn + local.y * cs) * (1f - 0.25f * ease);
            local.x /= aspect;
            return s.Center + local + s.Push * f + Vector2.down * (1.6f * ease);
        }
    }
}
