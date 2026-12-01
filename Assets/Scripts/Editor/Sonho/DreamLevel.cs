using System.Collections.Generic;
using Dreamscape.Dream;
using Dreamscape.Hazards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Kit das fases novas (3 a 10): cada fase tem ambiente próprio (sem estantes) e um truque de caminho certo/falso.
    /// Usa o PhaseKit só para jogador, porta, zona de queda, armadilhas e poderes; o resto (pisos, paredes, cenário)
    /// é feito aqui com materiais do tema. Pisos falsos têm o MESMO visual dos verdadeiros e cedem ao pisar.
    /// Medidas: metros; <c>Floor(topo, tamanho)</c> usa o centro da face de cima.
    /// Pulo: 1,1 m de altura; correndo alcança ~3,3 m. Projete vãos até 2,2 m e degraus até 0,8 m sem poder.
    /// </summary>
    public sealed class DreamLevel
    {
        public readonly PhaseKit Kit;
        public readonly string Name;
        readonly Transform geo, fakes, deco, lights;
        readonly string folder;
        readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        System.Random rnd;

        public DreamLevel(string sceneName, PhaseTheme theme)
        {
            Name = sceneName;
            Kit = PhaseKit.Begin(sceneName, theme);
            var root = new GameObject("Nivel").transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, Kit.Scene);
            geo = Child(root, "Chao e paredes");
            fakes = Child(root, "Pisos falsos");
            deco = Child(root, "Cenario do sonho");
            lights = Child(root, "Luzes");
            folder = "Assets/Design/Sonho/" + sceneName;
            if (!AssetDatabase.IsValidFolder("Assets/Design/Sonho")) AssetDatabase.CreateFolder("Assets/Design", "Sonho");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Design/Sonho", sceneName);
            rnd = new System.Random(sceneName.GetHashCode());
        }

        /// <summary>Tira cenas do build (ex.: fases em construção), separadas por vírgula.</summary>
        public static string RemoveFromBuild(string names)
        {
            var drop = new HashSet<string>(names.Split(','));
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int before = list.Count;
            list.RemoveAll(s => drop.Contains(System.IO.Path.GetFileNameWithoutExtension(s.path)));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            return $"build: {before} -> {list.Count}";
        }

        public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        public int RI(int a, int b) => rnd.Next(a, b);

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        public Transform Deco => deco;

        // ------------------------------------------------------------------ materiais

        public Material Tri(string name, string set, float tiling, Color tint, float smooth = 1f)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            var m = Asset(name, "Dreamscape/Triplanar Lit");
            m.SetTexture("_BaseMap", Tex($"{set}_albedo"));
            m.SetTexture("_BumpMap", Tex($"{set}_normal"));
            m.SetTexture("_MaskMap", Tex($"{set}_mask"));
            m.SetFloat("_Tiling", tiling); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 1f);
            EditorUtility.SetDirty(m);
            return cache[name] = m;
        }

        static Texture2D Tex(string n)
        {
            foreach (var dir in new[] { "Assets/Art/Textures/Biblioteca/", "Assets/Art/Textures/Casarao/" })
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + n + ".png");
                if (t != null) return t;
            }
            return null;
        }

        public Material Lit(string name, Color color, float smooth = 0.3f, float metal = 0f, Color? glow = null)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            var m = Asset(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (glow.HasValue)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
            return cache[name] = m;
        }

        public Material Glass(string name, Color color)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            var m = Asset(name, "Universal Render Pipeline/Lit");
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", 0.95f);
            EditorUtility.SetDirty(m);
            return cache[name] = m;
        }

        Material Asset(string name, string shader)
        {
            string path = $"{folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader.name != shader) m.shader = Shader.Find(shader);
            return m;
        }

        // ------------------------------------------------------------------ peças

        public GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            // escala sempre em metros do mundo, mesmo pendurada num piso esticado
            Vector3 ps = parent != null ? parent.lossyScale : Vector3.one;
            go.transform.localScale = new Vector3(scale.x / ps.x, scale.y / ps.y, scale.z / ps.z);
            if (euler.HasValue) go.transform.rotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>Piso sólido: <paramref name="top"/> é o centro da face de cima; size = (largura X, espessura, profundidade Z).</summary>
        public GameObject Floor(string name, Vector3 top, Vector3 size, Material m, float yaw = 0f)
        {
            var go = Prim(PrimitiveType.Cube, geo, name, top - Vector3.up * size.y / 2f, size, m, new Vector3(0, yaw, 0), true);
            return go;
        }

        /// <summary>Piso falso: igual a um verdadeiro, cede logo depois de pisado.</summary>
        public GameObject Fake(string name, Vector3 top, Vector3 size, Material m, float delay = 0.3f, float yaw = 0f)
        {
            var go = Prim(PrimitiveType.Cube, fakes, "Falso - " + name, top - Vector3.up * size.y / 2f, size, m, new Vector3(0, yaw, 0), true);
            var floor = go.AddComponent<CrumblingFloor>();
            var so = new SerializedObject(floor);
            so.FindProperty("delay").floatValue = delay;
            so.FindProperty("shake").floatValue = 0.03f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        /// <summary>Disco (cilindro) com colisor do mesmo formato. Falso = cede ao pisar.</summary>
        public GameObject Disc(string name, Vector3 top, float radius, float thick, Material m, bool fake = false, float delay = 0.3f)
        {
            var go = Prim(PrimitiveType.Cylinder, fake ? fakes : geo, (fake ? "Falso - " : "") + name, top - Vector3.up * thick / 2f,
                new Vector3(radius * 2f, thick / 2f, radius * 2f), m);
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = true;
            if (fake)
            {
                var floor = go.AddComponent<CrumblingFloor>();
                var so = new SerializedObject(floor);
                so.FindProperty("delay").floatValue = delay;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return go;
        }

        public GameObject Moving(string name, Vector3 top, Vector3 size, Material m, Vector3 travel, float period, float offset = 0f)
        {
            var go = Floor(name, top, size, m);
            go.AddComponent<MovingPlatform>().Configure(travel, period, 0.15f, offset);
            return go;
        }

        public GameObject Blink(string name, Vector3 top, Vector3 size, Material m, float on, float off, float offset)
        {
            var go = Floor(name, top, size, m);
            go.AddComponent<BlinkPlatform>().Configure(on, off, offset);
            return go;
        }

        /// <summary>Parede sólida de <paramref name="from"/> a <paramref name="to"/> (Y de from é a base).</summary>
        public GameObject Wall(string name, Vector3 from, Vector3 to, float height, float thick, Material m)
        {
            Vector3 d = new Vector3(to.x - from.x, 0, to.z - from.z);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Vector3 mid = (from + new Vector3(to.x, from.y, to.z)) / 2f + Vector3.up * height / 2f;
            return Prim(PrimitiveType.Cube, geo, name, mid, new Vector3(thick, height, d.magnitude + thick), m, new Vector3(0, yaw, 0), true);
        }

        public GameObject Solid(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null) =>
            Prim(type, geo, name, pos, scale, m, euler, true);

        public GameObject Piece(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null, Transform parent = null)
        {
            var go = Prim(type, parent ?? deco, name, pos, scale, m, euler);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public Light Spot(Vector3 pos, Color color, float intensity = 3f, float range = 6f, float angle = 55f, Transform parent = null)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(parent ?? lights, false);
            l.transform.position = pos;
            l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.6f;
            l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        public Light Point(Vector3 pos, Color color, float intensity = 2f, float range = 6f, Transform parent = null)
        {
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(parent ?? lights, false);
            l.transform.position = pos;
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        public void Drift(GameObject go, Vector3 axis, float degrees, float bob, float speed) =>
            go.AddComponent<DreamDrift>().Configure(axis, degrees, bob, speed);

        /// <summary>Placa com texto (dica ou nome do lugar), sempre legível.</summary>
        public GameObject Sign(string text, Vector3 pos, float yaw, float size, Color color, Material board = null)
        {
            var root = new GameObject("Placa - " + text).transform;
            root.SetParent(deco, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0, yaw, 0);
            if (board != null)
            {
                var b = Prim(PrimitiveType.Cube, root, "Fundo", pos - root.forward * 0.03f, new Vector3(text.Length * size * 0.62f + 0.4f, size * 2.2f, 0.04f), board, new Vector3(0, yaw, 0));
                b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            var go = new GameObject("Texto", typeof(TextMesh));
            go.transform.SetParent(root, false);
            go.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var tm = go.GetComponent<TextMesh>();
            tm.text = text; tm.fontSize = 96; tm.characterSize = size / 9.6f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            return root.gameObject;
        }

        // ------------------------------------------------------------------ marcos

        public void Spawn(Vector3 ground, float yaw = 0f) => Kit.Spawn(ground, yaw);
        public void Goal(Vector3 ground, float yaw = 0f) => Kit.Goal(ground, yaw);
        public void FallZone(float y) => Kit.FallZone(y, 400f);

        public void Moema()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Moema/Moema.fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, Kit.Scene);
            go.name = "Moema";
            go.AddComponent<Dreamscape.Characters.HairSpring>();
            go.AddComponent<Dreamscape.Characters.MoemaChaser>();
        }

        // ------------------------------------------------------------------ céu, névoa, pós

        public struct Mood
        {
            public Color Top, Horizon, Bottom, Fog, AmbSky, AmbEq, AmbGround, Filter, SunColor;
            public float Stars, FogDensity, Exposure, Bloom, Saturation, SunSize, SunGlow, Vignette;
            public Color Nebula, Clouds; public Vector3 SunDir;
        }

        /// <summary>Grava a cena com o céu e o clima da fase (o PhaseKit põe sol, volume e câmera; aqui troca o céu e a névoa).</summary>
        public string Finish(Mood mood)
        {
            Kit.Finish();
            var sky = Asset("Ceu", "Dreamscape/Dream Sky");
            sky.SetColor("_Top", mood.Top); sky.SetColor("_Horizon", mood.Horizon); sky.SetColor("_Bottom", mood.Bottom);
            sky.SetFloat("_Stars", mood.Stars); sky.SetColor("_Nebula", mood.Nebula); sky.SetColor("_Clouds", mood.Clouds);
            sky.SetVector("_SunDir", (mood.SunDir == Vector3.zero ? new Vector3(0.3f, 0.4f, 0.8f) : mood.SunDir).normalized);
            sky.SetColor("_SunColor", mood.SunColor); sky.SetFloat("_SunSize", mood.SunSize > 0 ? mood.SunSize : 0.04f); sky.SetFloat("_SunGlow", mood.SunGlow);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.fog = mood.FogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = mood.Fog; RenderSettings.fogDensity = mood.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = mood.AmbSky; RenderSettings.ambientEquatorColor = mood.AmbEq; RenderSettings.ambientGroundColor = mood.AmbGround;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (cam.gameObject.scene == Kit.Scene) { cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = 600f; }
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            {
                if (v.gameObject.scene != Kit.Scene || v.sharedProfile == null) continue;
                var p = v.sharedProfile;
                if (!p.TryGet(out ColorAdjustments c)) c = p.Add<ColorAdjustments>(true);
                c.colorFilter.Override(mood.Filter == default ? Color.white : mood.Filter);
                c.postExposure.Override(mood.Exposure); c.saturation.Override(mood.Saturation);
                if (!p.TryGet(out Bloom b)) b = p.Add<Bloom>(true);
                b.intensity.Override(mood.Bloom);
                if (!p.TryGet(out Vignette vg)) vg = p.Add<Vignette>(true);
                vg.intensity.Override(mood.Vignette);
                EditorUtility.SetDirty(p);
                AssetDatabase.SaveAssetIfDirty(p);
            }
            foreach (var r in deco.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            EditorSceneManager.MarkSceneDirty(Kit.Scene);
            EditorSceneManager.SaveScene(Kit.Scene);
            AssetDatabase.SaveAssets();
            return $"{Name}: {geo.childCount} pisos/paredes, {fakes.childCount} falsos, {lights.GetComponentsInChildren<Light>().Length} luzes";
        }
    }
}
