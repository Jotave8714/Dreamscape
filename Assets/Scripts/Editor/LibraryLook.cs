using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Acabamento visual da biblioteca: troca os materiais de arquitetura pelo shader triplanar com texturas PBR
    /// (cor, relevo e brilho), mantendo a cor média de cada material, e ajusta luz e pós-processamento de uma fase.
    /// Só visual: não mexe em colisores, posições nem scripts. Pode rodar de novo sem duplicar nada.
    /// </summary>
    public static class LibraryLook
    {
        const string TextureFolder = "Assets/Art/Textures/Biblioteca";
        const string ShaderName = "Dreamscape/Triplanar Lit";
        const string FloorMaterialPath = "Assets/Design/Fases/Kit_PisoTabuas.mat";
        const string ProbeName = "Reflexos da biblioteca";

        // material -> (conjunto de textura, repetições por metro, força do relevo, metal)
        static readonly (string path, string set, float tiling, float bump, float metal, Color tint)[] Rules =
        {
            ("Assets/Design/Fases/Kit_Madeira.mat", "madeira", 0.9f, 0.8f, 0f, Color.white),
            ("Assets/Design/Fases/Kit_MadeiraEscura.mat", "madeira_escura", 0.9f, 0.8f, 0f, Color.white),
            ("Assets/Design/Fases/Kit_Tapete.mat", "carpete", 0.7f, 1f, 0f, C(0.55f, 0.12f, 0.12f)),
            ("Assets/Design/Fases/Kit_Papel.mat", "papel", 1.2f, 0.5f, 0f, Color.white),
            ("Assets/Design/Fases/Kit_Latao.mat", "latao", 1.5f, 0.6f, 1f, Color.white),
            ("Assets/Design/DS02/Interior/Reboco ocre.mat", "reboco", 0.45f, 1f, 0f, Auto),
            ("Assets/Design/DS02/Interior/Reboco do casarão.mat", "reboco", 0.45f, 1f, 0f, Auto),
            ("Assets/Design/DS02/Interior/Carpete de linho.mat", "carpete", 0.7f, 1f, 0f, C(0.78f, 0.70f, 0.58f)),
            ("Assets/Design/DS02/Interior/Veludo vinho.mat", "carpete", 1.4f, 0.6f, 0f, C(0.45f, 0.08f, 0.12f)),
            ("Assets/Design/DS02/Interior/Ardósia.mat", "pedra", 0.45f, 1f, 0f, C(0.95f, 0.97f, 1f)),
            ("Assets/Design/DS02/Interior/Teto fumê.mat", "teto", 0.3f, 1f, 0f, Auto),
            ("Assets/Design/DS02/Interior/Azulejo petróleo.mat", "teto", 0.6f, 1f, 0f, Auto),
            ("Assets/Design/DS02/Interior/Carvalho do casarão.mat", "madeira", 0.9f, 0.8f, 0f, C(0.85f, 0.75f, 0.70f)),
            ("Assets/Design/DS02/Interior/Bronze do casarão.mat", "latao", 1.5f, 0.6f, 1f, C(0.85f, 0.70f, 0.55f)),
            ("Assets/Design/DS02/Interior/Cobre da estação.mat", "latao", 1.5f, 0.6f, 1f, C(0.95f, 0.60f, 0.45f)),
            ("Assets/Design/DS02/Interior/Aço da estação.mat", "latao", 1.5f, 0.6f, 1f, C(0.70f, 0.72f, 0.75f)),
        };

        static readonly Color Auto = new Color(0, 0, 0, 0); // alfa 0: calcula a cor pela média antiga
        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        public static string ApplyMaterials()
        {
            ConfigureTextures();
            Shader shader = Shader.Find(ShaderName) ?? throw new InvalidOperationException("Shader ausente: " + ShaderName);
            var report = new StringBuilder();
            foreach (var r in Rules)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(r.path);
                if (mat == null) { report.AppendLine("ausente " + r.path); continue; }
                Convert(mat, shader, r.set, r.tiling, r.bump, r.metal);
                if (r.tint.a > 0f)
                    mat.SetColor("_BaseColor", r.tint);
                report.AppendLine($"ok {mat.name} -> {r.set} {mat.GetColor("_BaseColor")}");
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Design/Fases" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path);
                string set = file.EndsWith("_Parede") ? "reboco" : file.EndsWith("_Piso") ? "piso_tabuas" : null;
                if (set == null) continue;
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Convert(mat, shader, set, set == "reboco" ? 0.45f : 0.5f, 1f, 0f);
                report.AppendLine($"ok {file} -> {set}");
            }
            FloorMaterial(shader);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        static Material FloorMaterial(Shader shader)
        {
            var floor = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
            if (floor == null)
            {
                floor = new Material(shader) { name = "Kit_PisoTabuas" };
                AssetDatabase.CreateAsset(floor, FloorMaterialPath);
            }
            floor.shader = shader;
            SetTextures(floor, "piso_tabuas", 0.5f, 1f, 0f);
            floor.SetColor("_BaseColor", new Color(0.82f, 0.78f, 0.74f));
            EditorUtility.SetDirty(floor);
            return floor;
        }

        static void Convert(Material mat, Shader shader, string set, float tiling, float bump, float metal)
        {
            if (mat.shader != shader)
            {
                Color oldAverage = AverageOf(mat);
                mat.shader = shader;
                SetTextures(mat, set, tiling, bump, metal);
                Color newAverage = AverageOfFile(set);
                // conserva a cor média que o material tinha, para não mudar a paleta da fase
                var tint = new Color(Ratio(oldAverage.r, newAverage.r), Ratio(oldAverage.g, newAverage.g),
                    Ratio(oldAverage.b, newAverage.b), 1f);
                mat.SetColor("_BaseColor", tint);
            }
            else
                SetTextures(mat, set, tiling, bump, metal);
            EditorUtility.SetDirty(mat);
        }

        static float Ratio(float target, float source) => Mathf.Clamp(target / Mathf.Max(source, 0.02f), 0.05f, 2.2f);

        static void SetTextures(Material mat, string set, float tiling, float bump, float metal)
        {
            mat.SetTexture("_BaseMap", Load(set, "albedo"));
            mat.SetTexture("_BumpMap", Load(set, "normal"));
            mat.SetTexture("_MaskMap", Load(set, "mask"));
            mat.SetFloat("_Tiling", tiling);
            mat.SetFloat("_BumpScale", bump);
            mat.SetFloat("_Metallic", metal > 0f ? 1f : 0f);
            mat.SetFloat("_Smoothness", 1f);
        }

        static Texture2D Load(string set, string kind) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{set}_{kind}.png") ??
            throw new InvalidOperationException($"Textura ausente: {set}_{kind}");

        static Color AverageOf(Material mat)
        {
            Color baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
            var tex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") as Texture2D : null;
            if (tex == null)
                return baseColor;
            try
            {
                Color average = tex.isReadable ? Average(tex.GetPixels32(0)) : Color.white;
                return average * baseColor;
            }
            catch (Exception)
            {
                return baseColor;
            }
        }

        static Color AverageOfFile(string set)
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes($"{TextureFolder}/{set}_albedo.png"));
            Color c = Average(tex.GetPixels32(0));
            UnityEngine.Object.DestroyImmediate(tex);
            return c;
        }

        static Color Average(Color32[] pixels)
        {
            double r = 0, g = 0, b = 0; int n = 0;
            for (int i = 0; i < pixels.Length; i += 7) { r += pixels[i].r; g += pixels[i].g; b += pixels[i].b; n++; }
            // média em espaço linear, como o shader calcula
            return new Color(Mathf.GammaToLinearSpace((float)(r / n / 255.0)), Mathf.GammaToLinearSpace((float)(g / n / 255.0)),
                Mathf.GammaToLinearSpace((float)(b / n / 255.0)), 1f).gamma;
        }

        static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                bool normal = path.EndsWith("_normal.png"), mask = path.EndsWith("_mask.png");
                bool changed = false;
                void Set<T>(T current, T wanted, Action<T> apply) { if (!Equals(current, wanted)) { apply(wanted); changed = true; } }
                Set(imp.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => imp.textureType = v);
                Set(imp.sRGBTexture, !normal && !mask, v => imp.sRGBTexture = v);
                Set(imp.maxTextureSize, 1024, v => imp.maxTextureSize = v);
                Set(imp.anisoLevel, 8, v => imp.anisoLevel = v);
                Set(imp.wrapMode, TextureWrapMode.Repeat, v => imp.wrapMode = v);
                Set(imp.mipmapEnabled, true, v => imp.mipmapEnabled = v);
                if (changed) imp.SaveAndReimport();
            }
        }

        // --- fase

        /// <summary>Acabamento de uma cena de fase já existente: piso de tábuas, luzes práticas, reflexos e pós.</summary>
        public static string PolishPhase(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Shader shader = Shader.Find(ShaderName);
            var floor = FloorMaterial(shader);
            var report = new StringBuilder();

            report.AppendLine("pisos: " + RetileFloors(scene, floor));
            report.AppendLine("luzes: " + WarmPracticalLights(scene));
            report.AppendLine("lustres: " + Chandeliers(scene, scenePath));
            report.AppendLine("reflexo: " + ReflectionProbe(scene));
            report.AppendLine("ambiente: " + Ambient());
            report.AppendLine("pos: " + PostProcess(scene));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return report.ToString();
        }

        /// <summary>
        /// Acabamento para fases geradas (3 em diante) sem mexer em luzes: nelas as luminárias são pistas
        /// ("onde há luz, há chão"). Só reflexos, pós-processamento e livros voando bem acima das rotas.
        /// </summary>
        public static string PolishGeneric(string scenePath, string exposure)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            report.AppendLine("reflexo: " + ReflectionProbe(scene));
            report.AppendLine("pos: " + PostProcess(scene));
            Volume volume = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)
                .FirstOrDefault(v => v.gameObject.scene == scene && v.isGlobal);
            if (volume != null && volume.sharedProfile.TryGet(out ColorAdjustments c))
            {
                c.postExposure.Override(float.Parse(exposure, inv));
                c.saturation.Override(0f); // a paleta do tema decide a cor de cada fase
                EditorUtility.SetDirty(volume.sharedProfile);
                AssetDatabase.SaveAssetIfDirty(volume.sharedProfile);
            }
            report.AppendLine("livros: " + HighBooks(scene));
            int hidden = 0;
            foreach (TextMesh label in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TextMesh>(true)))
                foreach (Renderer r in label.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) { r.enabled = false; hidden++; }
            report.AppendLine("textos escondidos: " + hidden);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return report.ToString();
        }

        // livros voando no alto da área jogável (acima do chão mais alto + 4 m), sem colisor nem luz
        static string HighBooks(Scene scene)
        {
            const string rootName = "Livros voando - alto";
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == rootName) UnityEngine.Object.DestroyImmediate(go);
            Bounds area = default; bool any = false;
            foreach (Collider col in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (col.gameObject.scene != scene || col.isTrigger) continue;
                Bounds b = col.bounds;
                if (b.size.y > 2f || b.size.x * b.size.z < 2f) continue; // pisos, não paredes
                if (!any) { area = b; any = true; } else area.Encapsulate(b);
            }
            if (!any) return "sem pisos";
            var root = new GameObject(rootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var covers = Enumerable.Range(0, 7).Select(k => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Design/Fases/Kit_Livro_{k}.mat"))
                .Where(m => m != null).ToArray();
            var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_Papel.mat");
            var rnd = new System.Random(scene.name.GetHashCode());
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int count = Mathf.Clamp(Mathf.RoundToInt(area.size.x * area.size.z / 14f), 12, 50);
            for (int i = 0; i < count; i++)
            {
                var book = new GameObject("Livro voando");
                book.transform.SetParent(root.transform, false);
                book.transform.position = new Vector3(R(area.min.x, area.max.x), area.max.y + R(4f, 8f), R(area.min.z, area.max.z));
                book.transform.rotation = Quaternion.Euler(R(-35, 35), R(0, 360), R(-50, 50));
                float w = R(0.16f, 0.26f), h = R(0.22f, 0.36f), d = R(0.04f, 0.09f);
                BookPart(book.transform, Vector3.zero, new Vector3(w, d, h), covers[rnd.Next(covers.Length)]);
                BookPart(book.transform, new Vector3(0.006f, 0, 0), new Vector3(w * 0.97f, d * 0.8f, h * 0.95f), paper);
                var spin = book.AddComponent<Spinner>();
                var so = new SerializedObject(spin);
                so.FindProperty("degreesPerSecond").floatValue = R(-14f, 14f);
                so.FindProperty("bobHeight").floatValue = R(0.08f, 0.3f);
                so.FindProperty("bobSpeed").floatValue = R(0.4f, 1.1f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return count.ToString();
        }

        static void BookPart(Transform parent, Vector3 local, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Multiplica intensidade e alcance das luzes pontuais da cena e define a exposição do pós.</summary>
        public static string Brighten(string scenePath, string intensityFactor, string rangeFactor, string exposure)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            float fi = float.Parse(intensityFactor, inv), fr = float.Parse(rangeFactor, inv), ev = float.Parse(exposure, inv);
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int n = 0;
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l.gameObject.scene == scene && l.type == LightType.Point && !l.name.StartsWith("Luz - "))
                { l.intensity *= fi; l.range *= fr; n++; }
            Volume volume = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)
                .FirstOrDefault(v => v.gameObject.scene == scene && v.isGlobal);
            if (volume != null && volume.sharedProfile != null && volume.sharedProfile.TryGet(out ColorAdjustments c))
            {
                c.postExposure.Override(ev);
                EditorUtility.SetDirty(volume.sharedProfile);
                AssetDatabase.SaveAssetIfDirty(volume.sharedProfile);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"{n} luzes x{fi} alcance x{fr}, exposição {ev}";
        }

        // superfícies largas e baixas de madeira escura viram assoalho de tábuas
        static int RetileFloors(Scene scene, Material floor)
        {
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_MadeiraEscura.mat");
            int count = 0;
            foreach (MeshRenderer r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (r.gameObject.scene != scene || r.sharedMaterials.Length != 1 || r.sharedMaterial != dark)
                    continue;
                Vector3 size = r.bounds.size;
                if (size.y > 0.7f || size.x * size.z < 6f || Mathf.Min(size.x, size.z) < 1.2f)
                    continue;
                r.sharedMaterial = floor;
                count++;
            }
            return count;
        }

        static string WarmPracticalLights(Scene scene)
        {
            int warmed = 0, shadowed = 0;
            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.gameObject.scene != scene || l.type != LightType.Point)
                    continue;
                string n = l.name;
                bool practical = n.Contains("abajur") || n.Contains("Luz baixa") || n.Contains("Arandela") ||
                    n.Contains("Lustre") || n.Contains("vela") || n.Contains("Vela");
                if (!practical)
                    continue;
                // marca de que já foi aquecida, para não somar de novo ao rodar duas vezes
                if (!l.name.EndsWith(" ·"))
                {
                    l.intensity *= 1.45f;
                    l.range *= 1.3f;
                    l.color = Color.Lerp(l.color, new Color(1f, 0.66f, 0.36f), 0.35f);
                    l.name += " ·";
                    warmed++;
                }
                if (n.Contains("abajur") && shadowed < 4)
                {
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.8f;
                    shadowed++;
                }
            }
            return $"{warmed} aquecidas, {shadowed} com sombra";
        }

        const string ChandelierRoot = "Lustres";

        // posições (x, altura, z) por fase: no alto, fora das rotas de pulo; só visual, sem colisor
        static readonly Dictionary<string, Vector3[]> ChandelierSpots = new Dictionary<string, Vector3[]>
        {
            ["DS07_Fase1_Jogavel"] = new[]
            {
                new Vector3(-14f, 7.2f, 2.5f), new Vector3(-3f, 7.2f, 2.5f),
                new Vector3(-8f, 8.4f, 10f), new Vector3(0.5f, 8.4f, 10f), new Vector3(8f, 8.4f, 10f),
                new Vector3(-8f, 8.4f, 18f), new Vector3(8f, 8.4f, 18f),
                new Vector3(-4f, 8.6f, 25f), new Vector3(4f, 8.6f, 25f),
            },
        };

        static string Chandeliers(Scene scene, string scenePath)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == ChandelierRoot) UnityEngine.Object.DestroyImmediate(go);
            if (!ChandelierSpots.TryGetValue(Path.GetFileNameWithoutExtension(scenePath), out Vector3[] spots))
                return "nenhum";
            var root = new GameObject(ChandelierRoot);
            SceneManager.MoveGameObjectToScene(root, scene);
            var brass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_Latao.mat");
            var wax = AssetDatabase.LoadAssetAtPath<Material>("Assets/Design/Fases/Kit_Papel.mat");
            var flame = FlameMaterial();
            for (int i = 0; i < spots.Length; i++)
                BuildChandelier(root.transform, spots[i], i, brass, wax, flame);
            return spots.Length.ToString();
        }

        static Material FlameMaterial()
        {
            const string path = "Assets/Design/Fases/Kit_Chama.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Kit_Chama" };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(4f, 2.3f, 0.9f)); // HDR: acende o bloom
            EditorUtility.SetDirty(m);
            return m;
        }

        static void BuildChandelier(Transform parent, Vector3 at, int index, Material brass, Material wax, Material flame)
        {
            var lamp = new GameObject($"Lustre {index + 1}");
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = at;
            Part(lamp.transform, "Corrente", PrimitiveType.Cylinder, new Vector3(0, 1.4f, 0), new Vector3(0.03f, 1.4f, 0.03f), brass);
            Part(lamp.transform, "Corpo", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.32f, 0.42f, 0.32f), brass);
            Part(lamp.transform, "Pingente", PrimitiveType.Sphere, new Vector3(0, -0.3f, 0), Vector3.one * 0.12f, brass);
            const int arms = 6;
            for (int a = 0; a < arms; a++)
            {
                float angle = a * Mathf.PI * 2f / arms;
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var arm = Part(lamp.transform, "Braço", PrimitiveType.Cylinder, dir * 0.38f + Vector3.up * 0.02f,
                    new Vector3(0.025f, 0.36f, 0.025f), brass);
                arm.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0, 0, 0);
                Part(lamp.transform, "Prato", PrimitiveType.Cylinder, dir * 0.74f + Vector3.up * 0.05f, new Vector3(0.13f, 0.012f, 0.13f), brass);
                Part(lamp.transform, "Vela", PrimitiveType.Cylinder, dir * 0.74f + Vector3.up * 0.16f, new Vector3(0.05f, 0.1f, 0.05f), wax);
                Part(lamp.transform, "Chama", PrimitiveType.Sphere, dir * 0.74f + Vector3.up * 0.3f, new Vector3(0.035f, 0.06f, 0.035f), flame)
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            var lightGo = new GameObject("Luz do lustre");
            lightGo.transform.SetParent(lamp.transform, false);
            lightGo.transform.localPosition = new Vector3(0, 0.2f, 0);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.79f, 0.56f);
            l.intensity = 24f;
            l.range = 19f;
            l.shadows = index % 3 == 0 ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.7f;
            lamp.AddComponent<Dreamscape.Core.CandleFlicker>();
        }

        static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 local, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static string ReflectionProbe(Scene scene)
        {
            Bounds bounds = default;
            bool first = true;
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (r.gameObject.scene != scene || r is ParticleSystemRenderer) continue;
                if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
            }
            ReflectionProbe probe = null;
            foreach (ReflectionProbe p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include))
                if (p.gameObject.scene == scene && p.name == ProbeName) probe = p;
            if (probe == null)
            {
                probe = new GameObject(ProbeName, typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
                SceneManager.MoveGameObjectToScene(probe.gameObject, scene);
            }
            probe.transform.position = new Vector3(bounds.center.x, bounds.min.y + 2f, bounds.center.z);
            probe.size = bounds.size + Vector3.one * 2f;
            probe.center = bounds.center - probe.transform.position;
            probe.boxProjection = false;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 128;
            probe.intensity = 0.8f;
            return probe.size.ToString();
        }

        static string Ambient()
        {
            // preenchimento quente e neutro (antes azulado) e neblina leve, mantendo o começo do jogo escuro
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.27f, 0.28f, 0.34f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.24f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.085f, 0.065f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.fogColor = new Color(0.10f, 0.08f, 0.075f);
            RenderSettings.reflectionIntensity = 0.8f;
            foreach (Camera cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (!cam.name.Contains("planta")) cam.backgroundColor = RenderSettings.fogColor;
            return "quente";
        }

        static string PostProcess(Scene scene)
        {
            Volume volume = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)
                .FirstOrDefault(v => v.gameObject.scene == scene && v.isGlobal);
            if (volume == null || volume.sharedProfile == null)
                return "sem volume";
            VolumeProfile p = volume.sharedProfile;

            if (!p.TryGet(out Tonemapping tone)) tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!p.TryGet(out ColorAdjustments color)) color = p.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.6f);
            color.contrast.Override(16f);
            color.saturation.Override(-6f);
            color.colorFilter.Override(Color.white);

            if (!p.TryGet(out WhiteBalance wb)) wb = p.Add<WhiteBalance>(true);
            wb.temperature.Override(2f);
            wb.tint.Override(2f);

            if (!p.TryGet(out ShadowsMidtonesHighlights smh)) smh = p.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.92f, 0.98f, 1.06f, -0.02f));
            smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.94f, 0.02f));

            if (!p.TryGet(out Bloom bloom)) bloom = p.Add<Bloom>(true);
            bloom.intensity.Override(0.75f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.78f));

            if (!p.TryGet(out Vignette vig)) vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);

            if (!p.TryGet(out FilmGrain grain)) grain = p.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);
            grain.response.Override(0.85f);

            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssetIfDirty(p);
            return p.name;
        }
    }
}
