using UnityEngine;

namespace Dreamscape.Core
{
    internal sealed class DreamGateVisual : MonoBehaviour
    {
        Material material;
        Mesh surface;

        internal static void Attach(BoxCollider gate)
        {
            Shader shader = Resources.Load<Shader>("DreamGate");
            if (shader == null || !shader.isSupported)
                return;

            var effect = new GameObject("Portal de luz", typeof(DreamGateVisual));
            effect.transform.SetParent(gate.transform, false);
            effect.transform.localPosition = gate.center;
            effect.GetComponent<DreamGateVisual>().Build(gate, shader);
        }

        void Build(BoxCollider gate, Shader shader)
        {
            material = new Material(shader);
            surface = new Mesh { name = "Superfície do portal" };
            surface.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
            };
            surface.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            surface.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            surface.bounds = new Bounds(Vector3.zero, new Vector3(1f, 1f, 0.2f));

            var original = gate.GetComponent<MeshFilter>();
            bool plainBlock = original != null && original.sharedMesh != null && original.sharedMesh.name == "Cube";
            if (plainBlock && gate.TryGetComponent<MeshRenderer>(out var block))
                block.enabled = false;

            Vector3 size = gate.size;
            float offset = plainBlock ? 0.01f : size.z * 0.5f;
            AddFace(size, offset);
            AddFace(size, -offset);

            var lightSource = new GameObject("Luz do portal", typeof(Light));
            lightSource.transform.SetParent(transform, false);
            var glow = lightSource.GetComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.37f, 0.7f, 1f);
            glow.range = 4f;
            glow.intensity = 1.4f;
            glow.shadows = LightShadows.None;
        }

        void AddFace(Vector3 size, float depth)
        {
            var face = new GameObject("Arco", typeof(MeshFilter), typeof(MeshRenderer));
            face.transform.SetParent(transform, false);
            face.transform.localPosition = new Vector3(0f, size.y * 0.06f, depth);
            if (depth > 0f)
                face.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            face.transform.localScale = new Vector3(size.x * 1.25f, size.y * 1.12f, 1f);
            face.GetComponent<MeshFilter>().sharedMesh = surface;
            var renderer = face.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.allowOcclusionWhenDynamic = false;
        }

        void OnDestroy()
        {
            Destroy(surface);
            Destroy(material);
        }
    }
}
