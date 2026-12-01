using System;
using System.Linq;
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

        internal static void AddStone(GameObject floor, Transform interior, Material rock, Material moss, int variant)
        {
            string path = $"Assets/Art/Environment/PedrasFase1/Pedra_{variant}.obj";
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().SingleOrDefault();
            if (mesh == null || mesh.subMeshCount != 2)
                throw new InvalidOperationException($"Modelo de pedra incompleto: {path}");

            var body = new GameObject("Pedra com musgo", typeof(MeshFilter), typeof(MeshRenderer), typeof(StoneTurn));
            body.transform.SetParent(interior, false);
            Vector3 size = mesh.bounds.size;
            Vector3 scale = new Vector3(floor.transform.localScale.x * 1.06f / size.x, 0.86f / size.y,
                floor.transform.localScale.z * 1.06f / size.z);
            body.transform.localScale = scale;
            Vector3 landing = floor.transform.position + Vector3.up * (floor.transform.localScale.y * 0.5f);
            var topCenter = new Vector3(mesh.bounds.center.x, mesh.bounds.max.y, mesh.bounds.center.z);
            body.transform.position = landing - Vector3.Scale(topCenter, scale);
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.GetComponent<MeshRenderer>().sharedMaterials = new[] { rock, moss };
            floor.GetComponent<Renderer>().enabled = false;
        }
    }
}
