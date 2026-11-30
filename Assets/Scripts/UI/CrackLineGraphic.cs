using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    /// <summary>Trincas brancas que nascem no ponto de impacto e acompanham as bordas dos cacos.</summary>
    public sealed class CrackLineGraphic : MaskableGraphic
    {
        List<CrackShards.Shard> shards;
        Vector2 impact;
        float grow, fall, shake, time;

        public void Setup(List<CrackShards.Shard> pieces, Vector2 hit)
        {
            shards = pieces; impact = hit;
            raycastTarget = false;
            SetAllDirty();
        }

        public void Animate(float growAmount, float fallAmount, float shakePixels, float t)
        {
            grow = growAmount; fall = fallAmount; shake = shakePixels; time = t;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (shards == null) return;
            Rect r = rectTransform.rect;
            float aspect = r.height > 0 ? r.width / r.height : 1f;
            Vector2 jitter = new Vector2(Mathf.Sin(time * 91f), Mathf.Cos(time * 77f)) * shake;
            float reach = grow * 1.25f;   // raio já trincado, em altura de tela
            float fade = 1f - Mathf.Clamp01(fall * 1.6f);
            foreach (var s in shards)
                for (int k = 0; k < s.Points.Count; k++)
                {
                    Vector2 a = s.Points[k], b = s.Points[(k + 1) % s.Points.Count];
                    if (IsBorder(a, b)) continue;
                    float da = Vector2.Distance(new Vector2(a.x * aspect, a.y), new Vector2(impact.x * aspect, impact.y));
                    float db = Vector2.Distance(new Vector2(b.x * aspect, b.y), new Vector2(impact.x * aspect, impact.y));
                    if (Mathf.Min(da, db) > reach) continue;
                    // a trinca avança do ponto mais perto do impacto até o alcance atual
                    Vector2 near = da < db ? a : b, far = da < db ? b : a;
                    float dn = Mathf.Min(da, db), df = Mathf.Max(da, db);
                    float part = df - dn < 1e-4f ? 1f : Mathf.Clamp01((reach - dn) / (df - dn));
                    Vector2 end = Vector2.Lerp(near, far, part);
                    Vector2 p0 = CrackShards.Transform(s, near, fall, aspect), p1 = CrackShards.Transform(s, end, fall, aspect);
                    float width = Mathf.Lerp(3.2f, 1.2f, Mathf.Clamp01(dn / 0.8f));
                    Line(vh, r, p0, p1, width, new Color(1f, 1f, 1f, 0.85f * fade), jitter);
                    Line(vh, r, p0, p1, width * 3.5f, new Color(0.75f, 0.85f, 1f, 0.12f * fade), jitter);
                }
        }

        static bool IsBorder(Vector2 a, Vector2 b) =>
            (Mathf.Abs(a.x - b.x) < 1e-4f && (a.x < 1e-3f || a.x > 0.999f)) ||
            (Mathf.Abs(a.y - b.y) < 1e-4f && (a.y < 1e-3f || a.y > 0.999f));

        static void Line(VertexHelper vh, Rect r, Vector2 a, Vector2 b, float width, Color c, Vector2 jitter)
        {
            Vector2 pa = new Vector2(r.xMin + a.x * r.width, r.yMin + a.y * r.height) + jitter;
            Vector2 pb = new Vector2(r.xMin + b.x * r.width, r.yMin + b.y * r.height) + jitter;
            Vector2 d = pb - pa;
            if (d.sqrMagnitude < 0.01f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
            int i = vh.currentVertCount;
            vh.AddVert(pa - n, c, Vector2.zero); vh.AddVert(pa + n, c, Vector2.zero);
            vh.AddVert(pb + n, c, Vector2.zero); vh.AddVert(pb - n, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
