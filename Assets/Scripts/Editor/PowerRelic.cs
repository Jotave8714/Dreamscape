using UnityEngine;

namespace Dreamscape.EditorTools
{
    internal static class PowerRelic
    {
        internal static void Dress(GameObject pickup, bool speed)
        {
            const string name = "Relíquia visual";
            Transform old = pickup.transform.Find(name);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var root = new GameObject(name).transform;
            root.SetParent(pickup.transform, false);
            pickup.GetComponent<Renderer>().enabled = false;
            Color color = speed ? new Color(0.24f, 0.95f, 1f) : new Color(1f, 0.75f, 0.20f);
            Material symbol = PhaseOneInterior.Finish(speed ? "Símbolo do raio" : "Símbolo da bota",
                color, Color.white, unlit: true);
            Material metal = PhaseOneInterior.Finish("Liga das relíquias", new Color(0.14f, 0.23f, 0.31f),
                new Color(0.31f, 0.43f, 0.53f));
            Material dark = PhaseOneInterior.Finish("Fundo das relíquias", new Color(0.022f, 0.04f, 0.073f),
                Color.black, unlit: true);
            Part(root, PrimitiveType.Sphere, "Núcleo", Vector3.zero, new Vector3(0.92f, 0.92f, 0.39f), metal);
            Part(root, PrimitiveType.Sphere, "Fundo do emblema", Vector3.zero, new Vector3(0.83f, 0.83f, 0.43f), dark);

            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                var position = new Vector3(0.49f * Mathf.Cos(angle), 0.49f * Mathf.Sin(angle), 0f);
                Transform shard = Part(root, PrimitiveType.Cube, "Fragmento luminoso", position,
                    new Vector3(0.043f, 0.085f, 0.055f), symbol);
                shard.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
            }

            foreach (int side in new[] { -1, 1 })
            {
                var face = new GameObject("Emblema").transform;
                face.SetParent(root, false);
                face.localPosition = Vector3.forward * (side * 0.225f);
                face.localRotation = Quaternion.Euler(0f, side < 0 ? 180f : 0f, 0f);
                if (speed)
                {
                    Stroke(face, symbol, new Vector2(0.065f, 0.25f), new Vector2(-0.12f, -0.013f), 0.108f);
                    Stroke(face, symbol, new Vector2(-0.12f, -0.013f), new Vector2(0.13f, 0.023f), 0.088f);
                    Stroke(face, symbol, new Vector2(0.13f, 0.023f), new Vector2(-0.075f, -0.25f), 0.108f);
                }
                else
                {
                    Part(face, PrimitiveType.Cube, "Cano", new Vector3(-0.10f, 0.04f, 0f),
                        new Vector3(0.22f, 0.37f, 0.08f), symbol);
                    Part(face, PrimitiveType.Sphere, "Bico", new Vector3(0.047f, -0.112f, 0f),
                        new Vector3(0.36f, 0.22f, 0.085f), symbol);
                    Part(face, PrimitiveType.Cube, "Sola", new Vector3(0f, -0.20f, 0.015f),
                        new Vector3(0.43f, 0.075f, 0.09f), symbol);
                    for (int i = 0; i < 3; i++)
                        Stroke(face, dark, new Vector2(-0.14f, 0.14f - i * 0.078f),
                            new Vector2(-0.015f, 0.131f - i * 0.078f), 0.022f, 0.048f);
                }
            }
        }

        static void Stroke(Transform parent, Material material, Vector2 a, Vector2 b, float width, float z = 0f)
        {
            Vector2 mid = (a + b) * 0.5f;
            var piece = Part(parent, PrimitiveType.Cube, "Traço do símbolo", new Vector3(mid.x, mid.y, z),
                new Vector3(Vector2.Distance(a, b) + width * 0.37f, width, 0.04f), material);
            piece.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        static Transform Part(Transform parent, PrimitiveType shape, string name, Vector3 position,
            Vector3 size, Material material)
        {
            var piece = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            return piece.transform;
        }
    }
}
