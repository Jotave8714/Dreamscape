using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Acabamento visual da Fase 2 (casarão assombrado), sem mexer em colisões nem no percurso:
    /// papel de parede adamascado nas paredes, quadros nas paredes (achados por raios), fantasmas translúcidos
    /// flutuando perto do teto, poeira no ar e uma névoa arroxeada.
    /// </summary>
    public static class PhaseTwoDressing
    {
        const string ScenePath = "Assets/Scenes/DS09_Fase2_Jogavel.unity";
        const string RootName = "Casarão - acabamento";
        const string Folder = "Assets/Design/DS09";
        const string Tex = "Assets/Art/Textures/Casarao";

        public static string Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName) Object.DestroyImmediate(go);
            ImportTextures();
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            int walls = Wallpaper(scene);
            Physics.SyncTransforms();
            var floor = FloorPoints(scene);
            int frames = Frames(root.transform, floor);
            int ghosts = Ghosts(root.transform, floor);
            int dust = Dust(root.transform, floor);
            Mood(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"paredes {walls}, quadros {frames}, fantasmas {ghosts}, poeira {dust}, pontos {floor.Count}";
        }

        static void ImportTextures()
        {
            foreach (var name in new[] { "damasco_normal" })
                if (AssetImporter.GetAtPath($"{Tex}/{name}.png") is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
                { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            if (AssetImporter.GetAtPath($"{Tex}/damasco_mask.png") is TextureImporter tm && tm.sRGBTexture)
            { tm.sRGBTexture = false; tm.SaveAndReimport(); }
        }

        static Material Asset(string name, Shader shader)
        {
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        // ------------------------------------------------------------------ papel de parede

        static int Wallpaper(Scene scene)
        {
            var paper = Asset("Papel de parede do casarão", Shader.Find("Dreamscape/Triplanar Lit"));
            paper.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/damasco_albedo.png"));
            paper.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/damasco_normal.png"));
            paper.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/damasco_mask.png"));
            paper.SetFloat("_Tiling", 1.15f);
            paper.SetColor("_BaseColor", Color.white);
            paper.SetFloat("_Metallic", 1f);
            paper.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(paper);

            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (r.gameObject.scene != scene) continue;
                var mats = r.sharedMaterials;
                if (mats.Length != 1 || mats[0] == null) continue;
                string mn = mats[0].name;
                if (mn != "Carvalho do casarão" && mn != "Reboco do casarão" && mn != "Papel de parede do casarão") continue;
                Bounds b = r.bounds;
                float thin = Mathf.Min(b.size.x, b.size.z), wide = Mathf.Max(b.size.x, b.size.z);
                if (b.size.y < 2.3f || wide < 1.5f || thin > 0.6f) continue; // só placas de parede altas e finas
                r.sharedMaterial = paper;
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ pontos do chão (onde dá para andar)

        static List<Vector3> FloorPoints(Scene scene)
        {
            var pts = new List<Vector3>();
            for (float x = -10f; x <= 34f; x += 1.2f)
                for (float z = -19f; z <= 35f; z += 1.2f)
                {
                    var origin = new Vector3(x, 2.4f, z);
                    if (!Physics.Raycast(origin, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.8f || hit.point.y < -1f || hit.point.y > 1.5f || hit.collider.bounds.size.x > 120f) continue;
                    pts.Add(hit.point);
                }
            return pts;
        }

        // ------------------------------------------------------------------ quadros

        static int Frames(Transform root, List<Vector3> floor)
        {
            var gold = Asset("Moldura dourada", Shader.Find("Universal Render Pipeline/Lit"));
            gold.SetColor("_BaseColor", new Color(0.62f, 0.45f, 0.2f)); gold.SetFloat("_Metallic", 0.9f); gold.SetFloat("_Smoothness", 0.55f);
            EditorUtility.SetDirty(gold);
            var canvases = new[] { "quadro_retrato", "quadro_casa", "quadro_olhos" }.Select(t =>
            {
                var m = Asset("Tela " + t, Shader.Find("Universal Render Pipeline/Lit"));
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{t}.png"));
                m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.35f);
                EditorUtility.SetDirty(m);
                return m;
            }).ToArray();

            var placed = new List<Vector3>();
            var rnd = new System.Random(9);
            var dirs = new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (var p in floor.OrderBy(_ => rnd.Next()))
            {
                if (placed.Count >= 26) break;
                Vector3 eye = p + Vector3.up * 1.75f;
                foreach (var d in dirs)
                {
                    if (!Physics.Raycast(eye, d, out var hit, 3.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (Mathf.Abs(hit.normal.y) > 0.1f || hit.distance < 0.8f) continue;
                    if (hit.collider.bounds.size.y < 2.2f) continue;
                    Vector3 tangent = Vector3.Cross(Vector3.up, hit.normal).normalized;
                    // parede lisa e livre em volta (1,4 m de largura, de 1,1 m a 2,5 m de altura)
                    bool flat = true;
                    foreach (var o in new[] { tangent * 0.7f, -tangent * 0.7f, Vector3.up * 0.7f, Vector3.down * 0.6f })
                    {
                        if (!Physics.Raycast(hit.point + hit.normal * 0.3f + o, -hit.normal, out var h2, 0.5f, ~0, QueryTriggerInteraction.Ignore)
                            || Mathf.Abs(h2.distance - 0.3f) > 0.04f) { flat = false; break; }
                    }
                    if (!flat) continue;
                    if (placed.Any(q => (q - hit.point).sqrMagnitude < 3.2f * 3.2f)) continue;
                    placed.Add(hit.point);
                    Frame(root, hit.point + hit.normal * 0.03f, hit.normal, gold, canvases[rnd.Next(canvases.Length)], rnd);
                    break;
                }
            }
            return placed.Count;
        }

        static void Frame(Transform root, Vector3 at, Vector3 normal, Material gold, Material canvas, System.Random rnd)
        {
            var g = new GameObject("Quadro").transform;
            g.SetParent(root, false);
            g.position = at;
            g.rotation = Quaternion.LookRotation(-normal, Vector3.up) * Quaternion.Euler(0, 0, (float)(rnd.NextDouble() - 0.5) * 4f);
            float s = 0.75f + (float)rnd.NextDouble() * 0.35f;
            Piece(g, "Moldura", new Vector3(0, 0, 0.0f), new Vector3(0.86f, 1.06f, 0.05f) * s, gold);
            var tela = Piece(g, "Tela", new Vector3(0, 0, -0.04f), new Vector3(0.7f, 0.88f, 1f) * s, canvas, PrimitiveType.Quad);
            tela.transform.localRotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ fantasmas e poeira

        static int Ghosts(Transform root, List<Vector3> floor)
        {
            var veil = Asset("Fantasma", Shader.Find("Universal Render Pipeline/Unlit"));
            veil.SetFloat("_Surface", 1f);
            veil.SetFloat("_Blend", 0f);
            veil.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            veil.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            veil.SetFloat("_ZWrite", 0f);
            veil.SetOverrideTag("RenderType", "Transparent");
            veil.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            veil.renderQueue = (int)RenderQueue.Transparent;
            veil.SetColor("_BaseColor", new Color(0.72f, 0.85f, 1f, 0.22f));
            EditorUtility.SetDirty(veil);
            var eye = Asset("Olho do fantasma", Shader.Find("Universal Render Pipeline/Unlit"));
            eye.SetColor("_BaseColor", new Color(0.05f, 0.06f, 0.12f));
            EditorUtility.SetDirty(eye);

            var rnd = new System.Random(4);
            var spots = new List<Vector3>();
            foreach (var p in floor.OrderBy(_ => rnd.Next()))
            {
                if (spots.Count >= 8) break;
                if (spots.Any(q => (q - p).sqrMagnitude < 9f * 9f)) continue;
                float up = Physics.Raycast(p + Vector3.up * 0.2f, Vector3.up, out var ceil, 8f, ~0, QueryTriggerInteraction.Ignore) ? ceil.distance : 3.2f;
                if (up < 2.8f) continue;
                spots.Add(p);
                var g = new GameObject("Fantasma").transform;
                g.SetParent(root, false);
                g.position = p + Vector3.up * Mathf.Min(up - 0.5f, 2.6f);
                g.rotation = Quaternion.Euler(0, rnd.Next(360), 0);
                Piece(g, "Cabeça", new Vector3(0, 0.35f, 0), new Vector3(0.5f, 0.55f, 0.5f), veil, PrimitiveType.Sphere);
                Piece(g, "Manto", new Vector3(0, -0.05f, 0), new Vector3(0.56f, 0.5f, 0.56f), veil, PrimitiveType.Capsule);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f * Mathf.Deg2Rad;
                    Piece(g, "Ponta", new Vector3(Mathf.Cos(a) * 0.17f, -0.5f, Mathf.Sin(a) * 0.17f), new Vector3(0.2f, 0.3f, 0.2f), veil, PrimitiveType.Sphere);
                }
                Piece(g, "Olho", new Vector3(-0.1f, 0.4f, 0.22f), new Vector3(0.07f, 0.12f, 0.04f), eye, PrimitiveType.Sphere);
                Piece(g, "Olho", new Vector3(0.1f, 0.4f, 0.22f), new Vector3(0.07f, 0.12f, 0.04f), eye, PrimitiveType.Sphere);
                Piece(g, "Boca", new Vector3(0, 0.22f, 0.23f), new Vector3(0.1f, 0.13f, 0.04f), eye, PrimitiveType.Sphere);
                g.gameObject.AddComponent<DreamDrift>().Configure(Vector3.up, (float)(rnd.NextDouble() * 30 - 15), 0.22f, 0.7f);
            }
            return spots.Count;
        }

        static int Dust(Transform root, List<Vector3> floor)
        {
            var mote = Asset("Poeira no ar", Shader.Find("Universal Render Pipeline/Lit"));
            mote.SetColor("_BaseColor", new Color(1f, 0.85f, 0.6f));
            mote.EnableKeyword("_EMISSION");
            mote.SetColor("_EmissionColor", new Color(0.9f, 0.6f, 0.3f));
            mote.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mote);
            var rnd = new System.Random(12);
            int n = 0;
            foreach (var p in floor.OrderBy(_ => rnd.Next()).Take(70))
            {
                var g = new GameObject("Poeira").transform;
                g.SetParent(root, false);
                g.position = p + new Vector3((float)rnd.NextDouble() - 0.5f, 0.6f + (float)rnd.NextDouble() * 2f, (float)rnd.NextDouble() - 0.5f);
                Piece(g, "Grão", Vector3.zero, Vector3.one * 0.018f, mote, PrimitiveType.Sphere);
                g.gameObject.AddComponent<DreamDrift>().Configure(Vector3.up, 0f, 0.15f + (float)rnd.NextDouble() * 0.25f, 0.2f + (float)rnd.NextDouble() * 0.3f);
                n++;
            }
            return n;
        }

        static void Mood(Scene scene)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.09f, 0.06f, 0.13f);
            RenderSettings.fogDensity = 0.03f;
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            {
                if (v.gameObject.scene != scene || !v.isGlobal || v.sharedProfile == null) continue;
                var p = v.sharedProfile;
                if (!p.TryGet(out ColorAdjustments c)) c = p.Add<ColorAdjustments>(true);
                c.colorFilter.Override(new Color(0.98f, 0.95f, 1.04f));
                c.contrast.Override(14f);
                if (!p.TryGet(out Vignette vg)) vg = p.Add<Vignette>(true);
                vg.intensity.Override(0.4f);
                vg.color.Override(new Color(0.06f, 0.02f, 0.08f));
                EditorUtility.SetDirty(p);
                AssetDatabase.SaveAssetIfDirty(p);
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (cam.gameObject.scene == scene && cam.clearFlags == CameraClearFlags.SolidColor && !cam.name.Contains("planta"))
                { cam.backgroundColor = RenderSettings.fogColor; EditorUtility.SetDirty(cam); }
        }

        static GameObject Piece(Transform parent, string name, Vector3 local, Vector3 size, Material m, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}
