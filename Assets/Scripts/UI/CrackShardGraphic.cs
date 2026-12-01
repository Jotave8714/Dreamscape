using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    /// <summary>Desenha os cacos com a imagem da tela congelada; cada caco se move sozinho na queda.</summary>
    public sealed class CrackShardGraphic : MaskableGraphic
    {
        Texture image;
        List<CrackShards.Shard> shards;
        float fall, shake, time;

        public override Texture mainTexture => image != null ? image : s_WhiteTexture;

        public void Setup(Texture shot, List<CrackShards.Shard> pieces)
        {
            image = shot;
            shards = pieces;
            raycastTarget = false;
            SetAllDirty();
        }

        public void Animate(float fallAmount, float shakePixels, float t)
        {
            fall = fallAmount; shake = shakePixels; time = t;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (shards == null) return;
            Rect r = rectTransform.rect;
            float aspect = r.height > 0 ? r.width / r.height : 1f;
            Vector2 jitter = new Vector2(Mathf.Sin(time * 91f), Mathf.Cos(time * 77f)) * shake;
            foreach (var s in shards)
            {
                int start = vh.currentVertCount;
                float f = Mathf.Clamp01((fall - s.Delay) / (1f - s.Delay));
                // vidro solto escurece um pouco ao cair
                Color tint = Color.Lerp(Color.white, new Color(0.55f, 0.6f, 0.7f), f);
                foreach (var p in s.Points)
                {
                    Vector2 q = CrackShards.Transform(s, p, fall, aspect);
                    vh.AddVert(new Vector3(r.xMin + q.x * r.width + jitter.x, r.yMin + q.y * r.height + jitter.y), tint, p);
                }
                for (int k = 1; k < s.Points.Count - 1; k++)
                    vh.AddTriangle(start, start + k, start + k + 1);
            }
        }
    }
}
