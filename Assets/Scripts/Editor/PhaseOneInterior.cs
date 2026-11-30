using System.Collections.Generic;
using Dreamscape.Phases;
using UnityEditor;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    internal static class PhaseOneInterior
    {
        const string Folder = "Assets/Design/DS02/Interior";

        internal static Material Finish(string name, Color dark, Color bright, bool woven = false, bool unlit = false)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Design/DS02", "Interior");
            string path = $"{Folder}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) is Material existing)
                return existing;

            var material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"))
            {
                name = name
            };
            material.SetColor("_BaseColor", unlit ? dark : Color.white);
            if (!unlit)
            {
                material.SetFloat("_Smoothness", 0.19f);
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, true)
                {
                    name = name + " - textura",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Trilinear
                };
                for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                {
                    float grain = Mathf.PerlinNoise(x * 0.24f + 22f, y * 0.24f + 11f);
                    float detail = woven ? ((x + y) % 2) * 0.14f : Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.3f;
                    texture.SetPixel(x, y, Color.Lerp(dark, bright, grain * 0.65f + detail));
                }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, $"{Folder}/{name}.asset");
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", woven ? new Vector2(5f, 10f) : new Vector2(3f, 4f));
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        internal static void AddStone(GameObject floor, Transform interior, Material rock, Material moss)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/Pedra arredondada.asset");
            if (mesh == null)
            {
                mesh = MakeStone();
                AssetDatabase.CreateAsset(mesh, $"{Folder}/Pedra arredondada.asset");
            }
            var body = new GameObject("Pedra com musgo", typeof(MeshFilter), typeof(MeshRenderer), typeof(StoneTurn));
            body.transform.SetParent(interior, false);
            body.transform.position = floor.transform.position + Vector3.down * 0.17f;
            body.transform.localScale = new Vector3(floor.transform.localScale.x * 1.04f, 0.86f,
                floor.transform.localScale.z * 1.04f);
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.GetComponent<MeshRenderer>().sharedMaterials = new[] { rock, moss };
            floor.GetComponent<Renderer>().enabled = false;
        }

        static Mesh MakeStone()
        {
            const int sides = 32;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var edge = new List<int>();
            var crown = new List<int>();
            float[] heights = { -0.5f, -0.28f, 0.33f, 0.49f };
            float[] widths = { 0.77f, 1f, 1f, 0.94f };
            for (int ring = 0; ring < heights.Length; ring++)
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                float x = Mathf.Cos(angle), z = Mathf.Sin(angle);
                float roughness = 1f + 0.023f * Mathf.Sin(5f * angle) + 0.014f * Mathf.Cos(9f * angle);
                float radius = 0.5f * widths[ring] * roughness;
                var point = new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.36f) * radius, heights[ring],
                    Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.36f) * radius);
                vertices.Add(point);
                uv.Add(new Vector2(point.x + 0.5f, point.z + 0.5f + (ring < 3 ? 0.18f * ring : 0f)));
                if (ring == 0)
                    continue;
                int a = (ring - 1) * sides + i;
                int b = (ring - 1) * sides + (i + 1) % sides;
                var triangles = ring == 3 && i % 7 < 4 ? crown : edge;
                triangles.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
            }

            int top = vertices.Count;
            vertices.Add(new Vector3(0f, 0.49f, 0f));
            uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < sides; i++)
                crown.AddRange(new[] { top, 3 * sides + (i + 1) % sides, 3 * sides + i });
            var mesh = new Mesh { name = "Pedra arredondada", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(edge, 0);
            mesh.SetTriangles(crown, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
