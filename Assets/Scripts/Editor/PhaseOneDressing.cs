using System.Collections.Generic;
using System.Linq;
using System.Text;
using Dreamscape.Routes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Acabamento da Fase 1: degraus de pedra redonda que giram no próprio eixo, livros voando pelo salão
    /// e galeria do corredor da sala da bota com lambris, telas pintadas e luzes de quadro.
    /// Os degraus mudam de forma (círculos), mas cobrem todos os pontos do percurso testado.
    /// </summary>
    public static class PhaseOneDressing
    {
        const string ScenePath = "Assets/Scenes/DS07_Fase1_Jogavel.unity";
        const string Folder = "Assets/Design/DS02/Interior";

        // (plataforma, centro x, centro z, raio, topo)
        static readonly (string name, float x, float z, float r, float top)[] Steps =
        {
            ("N3 - Plataforma A", -5.25f, 7.5f, 1.7f, 0.25f),
            ("N4 - Plataforma B [exige pulo duplo - calibrar]", -5.25f, 11.0f, 1.9f, 1.90f),
            ("N5 - Plataforma C", -5.25f, 16.0f, 2.1f, 3.55f),
        };

        public static string Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("degraus: " + RoundSteps(scene));
            sb.AppendLine("livros: " + FlyingBooks(scene));
            sb.AppendLine("galeria: " + Gallery(scene));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        // --- degraus

        static string RoundSteps(Scene scene)
        {
            var stone = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Ardósia.mat");
            var moss = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Musgo.mat");
            foreach (var old in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                         .Where(t => t.gameObject.scene == scene && (t.name == "Pedra com musgo" || t.name.StartsWith("Pedra redonda")))
                         .ToArray())
                if (old != null) Object.DestroyImmediate(old.gameObject);

            int i = 0;
            foreach (var s in Steps)
            {
                GameObject floor = GameObject.Find(s.name);
                if (floor == null) return "plataforma ausente: " + s.name;
                Collider oldCollider = floor.GetComponent<Collider>();

                floor.transform.SetPositionAndRotation(new Vector3(s.x, s.top - 0.25f, s.z), Quaternion.identity);
                floor.transform.localScale = Vector3.one;
                var renderer = floor.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.enabled = false;

                var mesh = SaveMesh(Cylinder(s.r, 0.5f, 40), $"Degrau redondo {i + 1} - colisor");
                MeshCollider collider = floor.GetComponent<MeshCollider>();
                if (collider == null) collider = floor.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
                if (oldCollider != null && oldCollider != collider)
                {
                    Redirect(scene, oldCollider, collider);
                    Object.DestroyImmediate(oldCollider);
                }

                var body = new GameObject($"Pedra redonda {i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                SceneManager.MoveGameObjectToScene(body, scene);
                body.transform.SetParent(floor.transform.parent, true);
                body.transform.position = new Vector3(s.x, s.top, s.z);
                body.GetComponent<MeshFilter>().sharedMesh = SaveMesh(Boulder(s.r, 1.05f, 17 + i * 31), $"Pedra redonda {i + 1}");
                body.GetComponent<MeshRenderer>().sharedMaterials = moss != null ? new[] { stone, moss } : new[] { stone };
                var spin = body.AddComponent<Spinner>();
                var so = new SerializedObject(spin);
                so.FindProperty("degreesPerSecond").floatValue = i % 2 == 0 ? 9f : -11f;
                so.FindProperty("bobHeight").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                i++;
            }
            return i.ToString();
        }

        // troca referências serializadas ao colisor antigo (grafo de rotas e afins) pelo novo
        static void Redirect(Scene scene, Object from, Object to)
        {
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (mb == null || mb.gameObject.scene != scene) continue;
                var so = new SerializedObject(mb);
                var it = so.GetIterator();
                bool changed = false;
                while (it.Next(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == from)
                    {
                        it.objectReferenceValue = to;
                        changed = true;
                    }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string folder = "Assets/Art/Environment/PedrasFase1";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Art/Environment", "PedrasFase1");
            string path = $"{folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            mesh.name = name;
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // cilindro de topo em y=+h/2, centrado na origem
        static Mesh Cylinder(float r, float h, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            float y0 = -h / 2f, y1 = h / 2f;
            v.Add(new Vector3(0, y1, 0)); v.Add(new Vector3(0, y0, 0));
            for (int k = 0; k < sides; k++)
            {
                float a = k * Mathf.PI * 2f / sides;
                v.Add(new Vector3(Mathf.Cos(a) * r, y1, Mathf.Sin(a) * r));
                v.Add(new Vector3(Mathf.Cos(a) * r, y0, Mathf.Sin(a) * r));
            }
            for (int k = 0; k < sides; k++)
            {
                int a0 = 2 + k * 2, b0 = 2 + ((k + 1) % sides) * 2;
                t.AddRange(new[] { 0, b0, a0 });
                t.AddRange(new[] { 1, a0 + 1, b0 + 1 });
                t.AddRange(new[] { a0, b0, a0 + 1, b0, b0 + 1, a0 + 1 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // pedra arredondada: topo quase plano em y=0 (onde se pisa), corpo abaulado para baixo, musgo no topo
        static Mesh Boulder(float r, float depth, int seed)
        {
            const int rings = 18, segs = 48;
            var v = new List<Vector3>(); var uv = new List<Vector2>();
            var rock = new List<int>(); var mossTris = new List<int>();
            var rnd = new System.Random(seed);
            float[] wobble = Enumerable.Range(0, 6).Select(_ => (float)rnd.NextDouble() * 6.28f).ToArray();
            for (int i = 0; i <= rings; i++)
            {
                float p = i / (float)rings;                      // 0 = centro do topo, 1 = fundo
                float phi = p * Mathf.PI;
                for (int j = 0; j <= segs; j++)
                {
                    float a = j / (float)segs * Mathf.PI * 2f;
                    float n = 1f + 0.035f * Mathf.Sin(a * 3 + wobble[0]) + 0.025f * Mathf.Sin(a * 7 + wobble[1]) +
                              0.02f * Mathf.Sin(a * 13 + wobble[2] + p * 4f);
                    float radial = Mathf.Sin(phi) * r * n;
                    float y;
                    if (p < 0.5f)   // metade de cima: achatada, borda arredondada
                        y = -depth * 0.28f * Mathf.Pow(1f - Mathf.Cos(phi), 3f) + 0.006f * Mathf.Sin(a * 5 + wobble[3]);
                    else
                        y = -depth * 0.28f - (depth * 0.72f) * (1f - Mathf.Sin(phi)) ;
                    if (p < 0.5f) radial = Mathf.Min(radial, r * n);
                    v.Add(new Vector3(Mathf.Cos(a) * radial, y, Mathf.Sin(a) * radial));
                    uv.Add(new Vector2(j / (float)segs, p));
                }
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = i * (segs + 1) + j, b = a + segs + 1;
                    var list = (i < 6 && ((j * 7 + i * 3 + seed) % 5 != 0)) ? mossTris : rock;
                    list.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var m = new Mesh { subMeshCount = 2 };
            m.SetVertices(v); m.SetUVs(0, uv);
            m.SetTriangles(rock, 0); m.SetTriangles(mossTris, 1);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        // --- livros voando

        static string FlyingBooks(Scene scene)
        {
            const string rootName = "Livros voando - salão";
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == rootName) Object.DestroyImmediate(go);
            var root = new GameObject(rootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            var covers = Enumerable.Range(0, 7).Select(k => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Design/Fases/Kit_Livro_{k}.mat"))
                .Where(m => m != null).ToArray();
            var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_Papel.mat");
            var rnd = new System.Random(1914);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int count = 0;
            for (int i = 0; i < 46; i++)
            {
                // salão (x -12..11, z 6..29) e alto do corredor de entrada; sempre acima de 4,6 m, fora das rotas
                Vector3 p = i < 38 ? new Vector3(R(-11.5f, 10.5f), R(4.8f, 8.6f), R(6.5f, 28.5f))
                                   : new Vector3(R(-12f, 7.5f), R(3.9f, 7.0f), R(0.2f, 5f));
                var book = new GameObject("Livro voando");
                book.transform.SetParent(root.transform, false);
                book.transform.position = p;
                book.transform.rotation = Quaternion.Euler(R(-35, 35), R(0, 360), R(-50, 50));
                float w = R(0.16f, 0.26f), h = R(0.22f, 0.36f), d = R(0.04f, 0.09f);
                Material cover = covers[rnd.Next(covers.Length)];
                bool open = rnd.NextDouble() < 0.4;
                if (open)
                {
                    float spread = R(25f, 70f);
                    foreach (int side in new[] { -1, 1 })
                    {
                        var half = new GameObject("Metade").transform;
                        half.SetParent(book.transform, false);
                        half.localRotation = Quaternion.Euler(0, 0, side * (90f - spread * 0.5f));
                        Box(half, "Capa", new Vector3(0, w * 0.5f, 0), new Vector3(0.012f, w, h), cover);
                        Box(half, "Páginas", new Vector3(side * -0.012f, w * 0.48f, 0), new Vector3(d * 0.45f, w * 0.94f, h * 0.94f), paper);
                    }
                }
                else
                {
                    Box(book.transform, "Capa", Vector3.zero, new Vector3(w, d, h), cover);
                    Box(book.transform, "Páginas", new Vector3(0.006f, 0, 0), new Vector3(w * 0.97f, d * 0.8f, h * 0.95f), paper);
                }
                var spin = book.AddComponent<Spinner>();
                var so = new SerializedObject(spin);
                so.FindProperty("degreesPerSecond").floatValue = R(-14f, 14f);
                so.FindProperty("bobHeight").floatValue = R(0.08f, 0.3f);
                so.FindProperty("bobSpeed").floatValue = R(0.4f, 1.1f);
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
            }
            return count.ToString();
        }

        static GameObject Box(Transform parent, string name, Vector3 local, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // --- galeria do corredor da sala da bota

        static string Gallery(Scene scene)
        {
            Transform gallery = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .FirstOrDefault(t => t.gameObject.scene == scene && t.name == "Galeria lateral");
            if (gallery == null) return "galeria ausente";
            Transform old = gallery.Find("Acabamento da galeria");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var extra = new GameObject("Acabamento da galeria").transform;
            extra.SetParent(gallery, false);

            var darkWood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_MadeiraEscura.mat");
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_Madeira.mat");
            var brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_Latao.mat");

            // telas: textura pintada iluminada pela cena no lugar da cor chapada
            string[] paintings = { "lua", "livros", "relogio" };
            var canvases = gallery.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Tela a óleo").ToArray();
            for (int k = 0; k < canvases.Length; k++)
            {
                var mat = PaintingMaterial(paintings[k % paintings.Length]);
                canvases[k].GetComponent<Renderer>().sharedMaterial = mat;
                Vector3 c = canvases[k].position;
                // luz de quadro: barra de latão e luz quente apontada para a tela
                var bar = Box(extra, "Luz de quadro", Vector3.zero, new Vector3(0.6f, 0.05f, 0.07f), brass);
                bar.transform.position = c + new Vector3(0, 0.58f, 0.16f);
                var spot = new GameObject("Luz da tela", typeof(Light)).GetComponent<Light>();
                spot.transform.SetParent(extra, false);
                spot.transform.position = c + new Vector3(0, 0.62f, 0.45f);
                spot.transform.LookAt(c);
                spot.type = LightType.Spot;
                spot.spotAngle = 70f;
                spot.innerSpotAngle = 35f;
                spot.range = 2.4f;
                spot.intensity = 2.2f;
                spot.color = new Color(1f, 0.85f, 0.65f);
                spot.shadows = LightShadows.None;
            }
            foreach (var t in gallery.GetComponentsInChildren<Transform>(true))
                if (t.name == "Horizonte da pintura" || t.name == "Lua pintada") t.gameObject.SetActive(false);
            foreach (var t in gallery.GetComponentsInChildren<Transform>(true))
                if (t.name == "Moldura da galeria") t.GetComponent<Renderer>().sharedMaterial = brass;

            // lambris: painéis de madeira escura com rodameio na metade de baixo das duas paredes
            var forro = gallery.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Forro da galeria");
            var paredeGaleria = gallery.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Parede da galeria");
            if (forro != null && paredeGaleria != null)
            {
                Bounds b = forro.GetComponent<Renderer>().bounds;
                float zBack = canvases.Length > 0 ? canvases[0].position.z - 0.025f : b.min.z;
                float zFront = paredeGaleria.GetComponent<Renderer>().bounds.min.z;
                foreach (var (z, dir) in new[] { (zBack + 0.03f, 1f), (zFront - 0.03f, -1f) })
                {
                    Box(extra, "Lambri", Vector3.zero, new Vector3(b.size.x, 1.05f, 0.04f), darkWood).transform.position =
                        new Vector3(b.center.x, 0.55f, z);
                    Box(extra, "Rodameio", Vector3.zero, new Vector3(b.size.x, 0.07f, 0.07f), wood).transform.position =
                        new Vector3(b.center.x, 1.1f, z + dir * 0.02f);
                    for (float x = b.min.x + 0.6f; x < b.max.x - 0.3f; x += 1.2f)
                        Box(extra, "Almofada do lambri", Vector3.zero, new Vector3(0.95f, 0.7f, 0.03f), wood).transform.position =
                            new Vector3(x, 0.55f, z + dir * 0.025f);
                }
                // vigas no forro
                for (float x = b.min.x + 0.8f; x < b.max.x; x += 1.6f)
                    Box(extra, "Viga do forro", Vector3.zero, new Vector3(0.14f, 0.14f, b.size.z), darkWood).transform.position =
                        new Vector3(x, b.min.y - 0.07f, b.center.z);
            }
            return canvases.Length + " telas";
        }

        static Material PaintingMaterial(string name)
        {
            string path = $"{Folder}/Pintura {name}.mat";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/Pinturas/pintura_{name}.png");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.45f);
            mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
