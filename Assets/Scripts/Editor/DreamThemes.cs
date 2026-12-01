using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Dá a cada fase (3 em diante) um "mundo de sonho" próprio sem tocar no percurso: céu procedural, névoa, paleta
    /// das estantes e dos livros, pós-processamento e um cenário flutuante acima e em volta da área jogável (sem
    /// colisores e sem luzes — nas fases as luminárias são pistas). Pistas de cor (piso, frisos, cúpulas verdes,
    /// chegada, armadilhas, power-ups) nunca são trocadas. Rodar de novo refaz tudo do zero.
    /// </summary>
    public static class DreamThemes
    {
        const string RootName = "Sonho - cenario do tema";
        const string Folder = "Assets/Design/Temas";

        enum Decor { None, PaperPlanes, Pencils, Flasks, Bubbles, Helix, Gears, Saws, Pipes, Clouds, Sun, Columns, Pages, Candles,
            ShelfTowers, BookStairs, Islands, Photos, Drawers, Chains, Cages, Clocks, PaperSea, Boats, Planets, Constellations,
            Trees, Flowers, Butterflies, Birds, Rays }

        sealed class Theme
        {
            public string Scene;
            public Color Top, Horizon, Bottom; public float HorizonSharp = 2.5f;
            public float Stars; public Color Nebula = Color.clear; public Color Clouds = Color.clear; public float CloudScale = 2f;
            public Vector3 SunDir = new Vector3(0.3f, 0.35f, 0.85f); public Color SunColor = Color.black; public float SunSize = 0.035f, SunGlow = 1f;
            public Color Fog; public float FogDensity = 0.02f;
            public Color AmbSky, AmbEq, AmbGround;
            public Color Wood, WoodDark, Brass; public Color[] Books;
            public Color Filter = Color.white; public float Saturation, Exposure, Bloom = 0.6f; public Color BloomTint = Color.white; public float Vignette = 0.3f;
            public bool Glow = true;
            public Decor[] Decor = new Decor[0];
        }

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        static Color[] P(params string[] hex) => hex.Select(H).ToArray();

        static readonly Theme[] Themes =
        {
            new Theme { Scene = "Fase3_CorredorDasLuzes", Top = H("03050c"), Horizon = H("0d1a33"), Bottom = H("020306"), Stars = 0.9f,
                SunDir = new Vector3(-0.4f, 0.55f, 0.7f), SunColor = C(0.55f, 0.6f, 0.7f), SunSize = 0.03f, SunGlow = 0.4f,
                Fog = H("0a1222"), FogDensity = 0.03f, AmbSky = H("1a2440"), AmbEq = H("101624"), AmbGround = H("05060a"),
                Wood = H("3a2a22"), WoodDark = H("1e1612"), Brass = H("8a7650"), Books = P("1e4d5c", "2a3a6a", "22503a", "5a2430", "3c3c58", "1f2f3f"),
                Filter = C(0.9f, 0.96f, 1.05f), Saturation = -10f, Exposure = 0f, Bloom = 0.7f, BloomTint = C(0.7f, 0.85f, 1f), Vignette = 0.38f,
                Glow = false, Decor = new[] { Decor.Constellations } },
            new Theme { Scene = "Fase4_BlocoDeAulas", Top = H("3d6fb8"), Horizon = H("ffd6a0"), Bottom = H("6b5a48"), Clouds = new Color(1f, 0.95f, 0.88f, 0.75f),
                SunDir = new Vector3(0.6f, 0.3f, 0.75f), SunColor = C(1f, 0.85f, 0.6f), SunSize = 0.045f, SunGlow = 1.3f,
                Fog = H("e6c9a4"), FogDensity = 0.012f, AmbSky = H("a8c4ea"), AmbEq = H("caa27a"), AmbGround = H("4a3a2c"),
                Wood = H("c89a62"), WoodDark = H("8a6038"), Brass = H("d4b060"), Books = P("d8452f", "f2c230", "2f6fd8", "3aa24a", "f08a2a", "8a4ac8"),
                Filter = C(1.04f, 1f, 0.94f), Saturation = 12f, Exposure = 0.15f, Bloom = 0.5f, BloomTint = C(1f, 0.9f, 0.7f), Vignette = 0.22f,
                Decor = new[] { Decor.PaperPlanes, Decor.Pencils, Decor.Clouds } },
            new Theme { Scene = "Fase5_Laboratorio", Top = H("02100f"), Horizon = H("1f6b62"), Bottom = H("020606"), Stars = 0.3f,
                Nebula = new Color(0.15f, 0.9f, 0.6f, 0.35f), SunColor = Color.black,
                Fog = H("0d2b28"), FogDensity = 0.025f, AmbSky = H("2e7a70"), AmbEq = H("1a3a38"), AmbGround = H("060d0c"),
                Wood = H("d9e2e0"), WoodDark = H("8fa3a0"), Brass = H("7fd8c8"), Books = P("38c8d8", "8ee04a", "f0f4f4", "4a5868", "8a5ad8", "20a080"),
                Filter = C(0.92f, 1.04f, 1.02f), Saturation = 6f, Exposure = 0.05f, Bloom = 0.9f, BloomTint = C(0.5f, 1f, 0.8f), Vignette = 0.32f,
                Decor = new[] { Decor.Flasks, Decor.Bubbles, Decor.Helix } },
            new Theme { Scene = "Fase6_OficinaDasSerras", Top = H("1a0c06"), Horizon = H("b0521e"), Bottom = H("120804"), HorizonSharp = 1.6f,
                SunDir = new Vector3(-0.5f, 0.12f, 0.85f), SunColor = C(1f, 0.5f, 0.2f), SunSize = 0.06f, SunGlow = 2f,
                Fog = H("4a2412"), FogDensity = 0.028f, AmbSky = H("8a4a28"), AmbEq = H("4a2a1a"), AmbGround = H("120a06"),
                Wood = H("5a5450"), WoodDark = H("2e2a28"), Brass = H("b07a3a"), Books = P("8a3a1a", "6a6a2a", "4a4a50", "b08a3a", "3a2a22", "7a4a30"),
                Filter = C(1.06f, 0.96f, 0.88f), Saturation = -4f, Exposure = 0f, Bloom = 0.8f, BloomTint = C(1f, 0.6f, 0.3f), Vignette = 0.36f,
                Decor = new[] { Decor.Gears, Decor.Saws, Decor.Pipes } },
            new Theme { Scene = "Fase7_Despertar", Top = H("4f7fd0"), Horizon = H("ffc4a8"), Bottom = H("8a7a90"), Clouds = new Color(1f, 0.86f, 0.86f, 0.85f),
                SunDir = new Vector3(0.2f, 0.12f, 0.95f), SunColor = C(1f, 0.8f, 0.6f), SunSize = 0.05f, SunGlow = 2f,
                Fog = H("f0c8b8"), FogDensity = 0.01f, AmbSky = H("b8c8f0"), AmbEq = H("e8b8a8"), AmbGround = H("6a5a60"),
                Wood = H("d0a070"), WoodDark = H("906040"), Brass = H("e8c080"), Books = P("f4a8b8", "a8c8f4", "f8e0a0", "b8e0c0", "d0b0f0", "f8c8a0"),
                Filter = C(1.03f, 0.99f, 0.98f), Saturation = 10f, Exposure = 0f, Bloom = 0.55f, BloomTint = C(1f, 0.85f, 0.8f), Vignette = 0.2f,
                Decor = new[] { Decor.Clouds, Decor.Birds, Decor.Pages } },
            new Theme { Scene = "Fase8_SaguaoDosSussurros", Top = H("020406"), Horizon = H("1c3236"), Bottom = H("010203"), Stars = 0.35f,
                Fog = H("172628"), FogDensity = 0.04f, AmbSky = H("2a4044"), AmbEq = H("1a2224"), AmbGround = H("050808"),
                Wood = H("221a18"), WoodDark = H("120e0c"), Brass = H("8a8070"), Books = P("4a5a5c", "2a4a50", "5a3a50", "6a6a6a", "203038", "3a3030"),
                Filter = C(0.92f, 1f, 1.02f), Saturation = -22f, Exposure = 0f, Bloom = 0.8f, BloomTint = C(0.7f, 1f, 0.95f), Vignette = 0.42f,
                Decor = new[] { Decor.Columns, Decor.Pages, Decor.Candles } },
            new Theme { Scene = "Fase9_EstantesSemFim", Top = H("020604"), Horizon = H("1e3a26"), Bottom = H("010302"),
                Fog = H("152a1c"), FogDensity = 0.05f, AmbSky = H("2a4a32"), AmbEq = H("1a2a1e"), AmbGround = H("050806"),
                Wood = H("2a2018"), WoodDark = H("141008"), Brass = H("a08a50"), Books = P("1e4a2a", "3a6a2a", "a08a3a", "2a3a2a", "5a7a3a", "142a1a"),
                Filter = C(0.95f, 1.03f, 0.95f), Saturation = -8f, Exposure = 0f, Bloom = 0.6f, BloomTint = C(0.8f, 1f, 0.7f), Vignette = 0.45f,
                Glow = false, Decor = new[] { Decor.ShelfTowers } },
            new Theme { Scene = "Fase10_EscadariaDeLivros", Top = H("2a2050"), Horizon = H("ff9a4a"), Bottom = H("3a2028"), HorizonSharp = 1.8f, Clouds = new Color(1f, 0.7f, 0.5f, 0.5f),
                SunDir = new Vector3(0.7f, 0.1f, 0.7f), SunColor = C(1f, 0.65f, 0.3f), SunSize = 0.06f, SunGlow = 2.2f,
                Fog = H("8a4a3a"), FogDensity = 0.016f, AmbSky = H("8070a8"), AmbEq = H("c07a50"), AmbGround = H("2a1a1a"),
                Wood = H("7a4a2a"), WoodDark = H("4a2a18"), Brass = H("e0b050"), Books = P("c8a040", "8a2a30", "2a3a6a", "e0d0a0", "5a2a5a", "a05a20"),
                Filter = C(1.05f, 0.98f, 0.92f), Saturation = 8f, Exposure = 0.1f, Bloom = 0.8f, BloomTint = C(1f, 0.75f, 0.45f), Vignette = 0.28f,
                Decor = new[] { Decor.BookStairs, Decor.Clouds } },
            new Theme { Scene = "Fase11_SalaDeLeituraFlutuante", Top = H("5a8fe0"), Horizon = H("d8e8ff"), Bottom = H("f4f6ff"), Clouds = new Color(1f, 1f, 1f, 0.9f), CloudScale = 1.5f,
                SunDir = new Vector3(0.4f, 0.6f, 0.7f), SunColor = C(1f, 0.95f, 0.85f), SunSize = 0.04f, SunGlow = 1.4f,
                Fog = H("b8c8e8"), FogDensity = 0.006f, AmbSky = H("c0d4f8"), AmbEq = H("d8d8e8"), AmbGround = H("8890a8"),
                Wood = H("b08860"), WoodDark = H("6a5038"), Brass = H("e0c070"), Books = P("5a8ad8", "e07a9a", "6ac08a", "e8c050", "9a7ad8", "e8e0d0"),
                Filter = C(1f, 1f, 1.03f), Saturation = 12f, Exposure = -0.15f, Bloom = 0.45f, BloomTint = C(0.9f, 0.95f, 1f), Vignette = 0.18f,
                Decor = new[] { Decor.Islands, Decor.Clouds, Decor.Birds } },
            new Theme { Scene = "Fase12_ArquivoDasLembrancas", Top = H("2a2016"), Horizon = H("c09a6a"), Bottom = H("1a140e"), Clouds = new Color(0.9f, 0.78f, 0.6f, 0.4f),
                SunDir = new Vector3(-0.3f, 0.25f, 0.9f), SunColor = C(1f, 0.85f, 0.6f), SunSize = 0.05f, SunGlow = 1.2f,
                Fog = H("6a5440"), FogDensity = 0.02f, AmbSky = H("a08a6a"), AmbEq = H("70604a"), AmbGround = H("1a140e"),
                Wood = H("8a6a48"), WoodDark = H("4a3828"), Brass = H("c0a070"), Books = P("8a6a4a", "c0a880", "5a4a3a", "e0d0b0", "7a5a40", "a08060"),
                Filter = C(1.08f, 1f, 0.86f), Saturation = -45f, Exposure = 0.05f, Bloom = 0.5f, BloomTint = C(1f, 0.9f, 0.7f), Vignette = 0.4f,
                Decor = new[] { Decor.Photos, Decor.Drawers, Decor.Pages } },
            new Theme { Scene = "Fase13_AlaProibida", Top = H("030001"), Horizon = H("2e0408"), Bottom = H("010000"), HorizonSharp = 3.5f, Stars = 0.25f,
                SunDir = new Vector3(0.1f, 0.4f, 0.9f), SunColor = C(0.7f, 0.1f, 0.08f), SunSize = 0.06f, SunGlow = 0.6f,
                Fog = H("2a0508"), FogDensity = 0.035f, AmbSky = H("5a1018"), AmbEq = H("2a0a0e"), AmbGround = H("080203"),
                Wood = H("1a1214"), WoodDark = H("0a0606"), Brass = H("6a5a5a"), Books = P("2a0a0e", "6a0e18", "1a1a1a", "3a1a40", "4a2a2a", "8a1a20"),
                Filter = C(1.06f, 0.94f, 0.94f), Saturation = -12f, Exposure = -0.05f, Bloom = 0.9f, BloomTint = C(1f, 0.4f, 0.4f), Vignette = 0.5f,
                Decor = new[] { Decor.Chains, Decor.Cages } },
            new Theme { Scene = "Fase14_TorreDoRelogio", Top = H("161230"), Horizon = H("e07040"), Bottom = H("201018"), HorizonSharp = 1.7f, Clouds = new Color(0.9f, 0.55f, 0.45f, 0.45f),
                SunDir = new Vector3(-0.6f, 0.08f, 0.8f), SunColor = C(1f, 0.55f, 0.3f), SunSize = 0.07f, SunGlow = 2f,
                Fog = H("5a3040"), FogDensity = 0.018f, AmbSky = H("6a5088"), AmbEq = H("a0604a"), AmbGround = H("1a1018"),
                Wood = H("5a2a1e"), WoodDark = H("2e140e"), Brass = H("d0a048"), Books = P("8a2a2a", "c09040", "2a2a4a", "6a4a2a", "a06a30", "4a1a2a"),
                Filter = C(1.04f, 0.98f, 0.94f), Saturation = 4f, Exposure = 0.05f, Bloom = 0.8f, BloomTint = C(1f, 0.75f, 0.5f), Vignette = 0.32f,
                Decor = new[] { Decor.Clocks, Decor.Gears } },
            new Theme { Scene = "Fase15_MarDePaginas", Top = H("01030c"), Horizon = H("163258"), Bottom = H("050c18"), Stars = 1.1f,
                SunDir = new Vector3(0.35f, 0.45f, 0.82f), SunColor = C(0.85f, 0.9f, 1f), SunSize = 0.05f, SunGlow = 0.9f,
                Fog = H("102038"), FogDensity = 0.02f, AmbSky = H("2a4070"), AmbEq = H("1a2a48"), AmbGround = H("05080f"),
                Wood = H("8a8478"), WoodDark = H("4a4640"), Brass = H("b0b8c8"), Books = P("2a4a8a", "e8ecf4", "5a7ab0", "1a2a4a", "8aa8d8", "3a5a7a"),
                Filter = C(0.94f, 0.98f, 1.06f), Saturation = -6f, Exposure = 0.05f, Bloom = 0.7f, BloomTint = C(0.75f, 0.85f, 1f), Vignette = 0.34f,
                Decor = new[] { Decor.PaperSea, Decor.Boats, Decor.Pages } },
            new Theme { Scene = "Fase16_ObservatorioDosSonhos", Top = H("020010"), Horizon = H("2a0e4a"), Bottom = H("05000c"), Stars = 1.5f,
                Nebula = new Color(0.9f, 0.35f, 0.85f, 0.7f),
                Fog = H("1a0a2e"), FogDensity = 0.018f, AmbSky = H("3a2a6a"), AmbEq = H("2a1a40"), AmbGround = H("06030c"),
                Wood = H("1a2040"), WoodDark = H("0c1020"), Brass = H("c0c8e0"), Books = P("1a2a6a", "c0c8e0", "5a3a9a", "2a1a4a", "8a6ad8", "3a4a8a"),
                Filter = C(0.98f, 0.95f, 1.06f), Saturation = 10f, Exposure = 0.05f, Bloom = 1f, BloomTint = C(0.85f, 0.7f, 1f), Vignette = 0.34f,
                Decor = new[] { Decor.Planets, Decor.Constellations } },
            new Theme { Scene = "Fase17_Despertar", Top = H("8ab4f0"), Horizon = H("fff0d8"), Bottom = H("d8d0c8"), Clouds = new Color(1f, 0.97f, 0.92f, 0.7f),
                SunDir = new Vector3(0.1f, 0.3f, 0.95f), SunColor = C(1f, 0.95f, 0.8f), SunSize = 0.06f, SunGlow = 3f,
                Fog = H("f4ead8"), FogDensity = 0.012f, AmbSky = H("d8e4f8"), AmbEq = H("f0e0c8"), AmbGround = H("807868"),
                Wood = H("e8d0b0"), WoodDark = H("b09878"), Brass = H("f8e0a0"), Books = P("e8d8b8", "c8a8d8", "a8c8e8", "e8b0a0", "b8d8a8", "f0e0a0"),
                Filter = C(1.03f, 1.01f, 0.98f), Saturation = 0f, Exposure = -0.1f, Bloom = 0.7f, BloomTint = C(1f, 0.95f, 0.85f), Vignette = 0.15f,
                Decor = new[] { Decor.Clouds, Decor.Birds, Decor.Pages } },
            new Theme { Scene = "Fase18_JardimDasEntrelinhas", Top = H("3a78e0"), Horizon = H("d8f0ff"), Bottom = H("4a6a3a"), Clouds = new Color(1f, 1f, 1f, 0.6f),
                SunDir = new Vector3(0.45f, 0.55f, 0.7f), SunColor = C(1f, 0.95f, 0.75f), SunSize = 0.045f, SunGlow = 1.5f,
                Fog = H("c8e0c8"), FogDensity = 0.008f, AmbSky = H("a8c8f0"), AmbEq = H("a0c090"), AmbGround = H("3a4a2a"),
                Wood = H("6a5a3a"), WoodDark = H("3a3020"), Brass = H("c8b060"), Books = P("4a8a3a", "e85a8a", "f0d040", "3a6a8a", "a05ad0", "e8a040"),
                Filter = C(1f, 1.03f, 0.98f), Saturation = 14f, Exposure = 0.15f, Bloom = 0.6f, BloomTint = C(0.95f, 1f, 0.85f), Vignette = 0.2f,
                Decor = new[] { Decor.Trees, Decor.Flowers, Decor.Butterflies, Decor.Clouds } },
        };

        public static string ApplyAll()
        {
            var sb = new StringBuilder();
            foreach (var t in Themes) sb.AppendLine(Apply(t));
            return sb.ToString();
        }

        public static string ApplyOne(string sceneName)
        {
            var t = Themes.FirstOrDefault(x => x.Scene == sceneName);
            return t == null ? "tema desconhecido: " + sceneName : Apply(t);
        }

        static string Apply(Theme t)
        {
            string path = $"Assets/Scenes/{t.Scene}.unity";
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            EnsureFolder(t.Scene);
            int swapped = Retint(scene, t);
            Sky(t);
            Atmosphere(scene, t);
            int props = Dress(scene, t);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{t.Scene}: {swapped} materiais trocados, {props} peças de cenário";
        }

        // ------------------------------------------------------------------ paleta das estantes

        static int Retint(Scene scene, Theme t)
        {
            var map = new Dictionary<Material, Material>();
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "Geometria" && root.name != "Cenario" && root.name != "Cenario biblioteca") continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m == null) continue;
                        Material src = Original(m);
                        Color? tint = TintFor(src.name, t);
                        if (tint == null) continue;
                        if (!map.TryGetValue(src, out var themed))
                        {
                            themed = Variant(src, t, tint.Value);
                            map[src] = themed;
                        }
                        if (mats[i] != themed) { mats[i] = themed; changed = true; }
                    }
                    if (changed) { r.sharedMaterials = mats; n++; }
                }
            }
            return n;
        }

        // um material já tematizado aponta de volta para o original do kit (rodar de novo não empilha cores)
        static Material Original(Material m)
        {
            if (!m.name.StartsWith("Tema_")) return m;
            string kit = m.name.Substring(m.name.IndexOf("Kit_", StringComparison.Ordinal));
            return AssetDatabase.LoadAssetAtPath<Material>($"Assets/Design/Fases/{kit}.mat") ?? m;
        }

        static Color? TintFor(string name, Theme t)
        {
            switch (name)
            {
                case "Kit_Madeira": return t.Wood;
                case "Kit_MadeiraEscura": return t.WoodDark;
                case "Kit_Latao": return t.Brass;
            }
            if (name.StartsWith("Kit_Livro_") && int.TryParse(name.Substring(10), out int k)) return t.Books[k % t.Books.Length];
            return null;
        }

        static Material Variant(Material src, Theme t, Color tint)
        {
            string path = $"{Folder}/{t.Scene}/Tema_{t.Scene}_{src.name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            // as texturas do kit já carregam o tom da madeira; a cor do tema multiplica por cima, um pouco clareada
            Color c = tint.linear.maxColorComponent < 0.02f ? tint : tint * 1.25f;
            c.a = 1f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ céu, névoa, ambiente e pós

        static void Sky(Theme t)
        {
            string path = $"{Folder}/{t.Scene}/Ceu_{t.Scene}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Dreamscape/Dream Sky")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_Top", t.Top); m.SetColor("_Horizon", t.Horizon); m.SetColor("_Bottom", t.Bottom);
            m.SetFloat("_HorizonSharp", t.HorizonSharp); m.SetFloat("_Stars", t.Stars);
            m.SetColor("_Nebula", t.Nebula); m.SetColor("_Clouds", t.Clouds); m.SetFloat("_CloudScale", t.CloudScale);
            m.SetVector("_SunDir", t.SunDir.normalized); m.SetColor("_SunColor", t.SunColor);
            m.SetFloat("_SunSize", t.SunSize); m.SetFloat("_SunGlow", t.SunGlow);
            EditorUtility.SetDirty(m);
            RenderSettings.skybox = m;
        }

        static void Atmosphere(Scene scene, Theme t)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.fogDensity = t.FogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = t.AmbSky;
            RenderSettings.ambientEquatorColor = t.AmbEq;
            RenderSettings.ambientGroundColor = t.AmbGround;

            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (cam.gameObject.scene != scene || cam.targetTexture != null || cam.name.Contains("planta")) continue;
                cam.clearFlags = CameraClearFlags.Skybox;
                if (cam.farClipPlane < 400f) cam.farClipPlane = 400f;
                EditorUtility.SetDirty(cam);
            }

            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            {
                if (v.gameObject.scene != scene || !v.isGlobal || v.sharedProfile == null) continue;
                var p = v.sharedProfile;
                if (!p.TryGet(out ColorAdjustments c)) c = p.Add<ColorAdjustments>(true);
                c.colorFilter.Override(t.Filter);
                c.saturation.Override(t.Saturation);
                c.postExposure.Override(t.Exposure);
                if (!p.TryGet(out Bloom b)) b = p.Add<Bloom>(true);
                b.intensity.Override(t.Bloom);
                b.tint.Override(t.BloomTint);
                if (!p.TryGet(out Vignette vg)) vg = p.Add<Vignette>(true);
                vg.intensity.Override(t.Vignette);
                vg.color.Override(Color.Lerp(Color.black, t.Fog, 0.35f));
                EditorUtility.SetDirty(p);
                AssetDatabase.SaveAssetIfDirty(p);
            }
        }

        // ------------------------------------------------------------------ cenário de sonho

        static Bounds playArea, wallsArea;
        static System.Random rnd;
        static Transform root;
        static Theme theme;
        static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        static int Dress(Scene scene, Theme t)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName || go.name == "Livros voando - alto") Object.DestroyImmediate(go);
            if (t.Decor.Length == 0) return 0;

            bool any = false;
            foreach (var col in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (col.gameObject.scene != scene || col.isTrigger) continue;
                Bounds b = col.bounds;
                if (b.size.x > 200f || b.size.z > 200f) continue; // zona de queda
                if (!any) { playArea = b; any = true; } else playArea.Encapsulate(b);
            }
            if (!any) return 0;
            wallsArea = playArea;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Cenario" || go.name == "Cenario biblioteca")
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) wallsArea.Encapsulate(r.bounds);

            var holder = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(holder, scene);
            root = holder.transform;
            rnd = new System.Random(t.Scene.GetHashCode());
            theme = t;
            int before = 0;
            foreach (var d in t.Decor) Place(d);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                before++;
            }
            return before;
        }

        // pontos de cenário: no alto (acima de tudo o que é jogável) ou em volta (fora da caixa das paredes)
        static Vector3 High(float minAbove = 6f, float maxAbove = 22f) =>
            new Vector3(R(wallsArea.min.x - 20f, wallsArea.max.x + 20f), wallsArea.max.y + R(minAbove, maxAbove), R(wallsArea.min.z - 10f, wallsArea.max.z + 10f));

        static Vector3 Around(float minDist = 10f, float maxDist = 45f, float yMin = -6f, float yMax = 25f)
        {
            float side = rnd.NextDouble() < 0.5 ? -1f : 1f;
            float dist = R(minDist, maxDist);
            float x = side < 0 ? wallsArea.min.x - dist : wallsArea.max.x + dist;
            float z = R(wallsArea.min.z - 15f, wallsArea.max.z + 15f);
            return new Vector3(x, R(playArea.min.y + yMin, wallsArea.max.y + yMax), z);
        }

        static Vector3 Below(float depth = 12f) =>
            new Vector3(R(wallsArea.min.x - 40f, wallsArea.max.x + 40f), playArea.min.y - depth, R(wallsArea.min.z - 30f, wallsArea.max.z + 30f));

        static int Count(float perHundredMeters, int min, int max) =>
            Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(wallsArea.size.z, wallsArea.size.x) / 100f * perHundredMeters), min, max);

        static void Place(Decor d)
        {
            switch (d)
            {
                case Decor.PaperPlanes: for (int i = 0; i < Count(14, 8, 24); i++) PaperPlane(High(3f, 14f)); break;
                case Decor.Pencils: for (int i = 0; i < Count(8, 5, 14); i++) Pencil(Around(8f, 30f, 2f, 18f)); break;
                case Decor.Clouds: for (int i = 0; i < Count(10, 6, 18); i++) Cloud(rnd.NextDouble() < 0.5 ? High(12f, 30f) : Around(20f, 70f, -10f, 20f)); break;
                case Decor.Flasks: for (int i = 0; i < Count(10, 6, 18); i++) Flask(Around(6f, 30f, 0f, 16f)); break;
                case Decor.Bubbles: for (int i = 0; i < Count(30, 20, 60); i++) Bubble(rnd.NextDouble() < 0.6 ? High(2f, 18f) : Around(4f, 30f, 0f, 20f)); break;
                case Decor.Helix: for (int i = 0; i < Count(3, 2, 5); i++) Helix(Around(12f, 35f, 0f, 4f)); break;
                case Decor.Gears: for (int i = 0; i < Count(10, 6, 16); i++) Gear(rnd.NextDouble() < 0.4 ? High(4f, 18f) : Around(8f, 35f, 0f, 20f), R(1.5f, 6f)); break;
                case Decor.Saws: for (int i = 0; i < Count(6, 4, 10); i++) Saw(Around(6f, 30f, 2f, 18f)); break;
                case Decor.Pipes: for (int i = 0; i < Count(6, 4, 12); i++) Pipe(Around(5f, 25f, 0f, 15f)); break;
                case Decor.Sun: break;
                case Decor.Columns: for (int i = 0; i < Count(12, 8, 22); i++) Column(Around(6f, 40f, 0f, 0f)); break;
                case Decor.Pages: for (int i = 0; i < Count(40, 25, 80); i++) Page(rnd.NextDouble() < 0.6 ? High(2f, 20f) : Around(4f, 35f, 0f, 22f)); break;
                case Decor.Candles: if (theme.Glow) for (int i = 0; i < Count(14, 10, 26); i++) Candle(High(2f, 12f)); break;
                case Decor.ShelfTowers: for (int i = 0; i < Count(16, 10, 30); i++) ShelfTower(Around(10f, 70f, -20f, -20f)); break;
                case Decor.BookStairs: for (int i = 0; i < Count(4, 3, 7); i++) BookStair(Around(8f, 35f, -4f, 4f)); break;
                case Decor.Islands: for (int i = 0; i < Count(6, 4, 10); i++) Island(Around(12f, 50f, -12f, 14f)); break;
                case Decor.Photos: for (int i = 0; i < Count(20, 12, 36); i++) Photo(rnd.NextDouble() < 0.5 ? High(2f, 14f) : Around(4f, 25f, 0f, 16f)); break;
                case Decor.Drawers: for (int i = 0; i < Count(6, 4, 12); i++) Drawer(Around(6f, 30f, 0f, 16f)); break;
                case Decor.Chains: for (int i = 0; i < Count(14, 8, 24); i++) Chain(High(0f, 6f)); break;
                case Decor.Cages: for (int i = 0; i < Count(5, 3, 9); i++) Cage(rnd.NextDouble() < 0.5 ? High(1f, 8f) : Around(6f, 25f, 2f, 14f)); break;
                case Decor.Clocks: for (int i = 0; i < Count(6, 4, 10); i++) Clock(Around(8f, 35f, 4f, 22f), R(3f, 8f)); break;
                case Decor.PaperSea: PaperSea(); break;
                case Decor.Boats: for (int i = 0; i < Count(8, 5, 14); i++) Boat(Below(10f) + Vector3.up * 0.9f); break;
                case Decor.Planets: for (int i = 0; i < Count(4, 3, 7); i++) Planet(Around(30f, 90f, 10f, 50f), R(4f, 14f)); break;
                case Decor.Constellations: for (int i = 0; i < Count(4, 3, 8); i++) Constellation(High(15f, 40f)); break;
                case Decor.Trees: for (int i = 0; i < Count(14, 8, 26); i++) { var a = Around(4f, 35f, 0f, 0f); Tree(new Vector3(a.x, playArea.min.y, a.z), null, R(1.6f, 2.6f)); } break;
                case Decor.Flowers: for (int i = 0; i < Count(12, 8, 22); i++) Flower(Around(3f, 25f, 0f, 6f)); break;
                case Decor.Butterflies: for (int i = 0; i < Count(20, 12, 36); i++) Butterfly(rnd.NextDouble() < 0.5 ? High(1f, 8f) : Around(2f, 20f, 1f, 10f)); break;
                case Decor.Birds: for (int i = 0; i < Count(6, 4, 10); i++) Birds(High(10f, 30f)); break;
                case Decor.Rays: for (int i = 0; i < Count(6, 4, 10); i++) Ray(High(4f, 10f)); break;
            }
        }

        // ------------------------------------------------------------------ peças

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material Mat(string name, Color c, float smooth = 0.3f, float metal = 0f, Color? glow = null)
        {
            string key = theme.Scene + "/" + name;
            if (mats.TryGetValue(key, out var cached) && cached != null) return cached;
            string path = $"{Folder}/{theme.Scene}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (glow.HasValue && theme.Glow)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
            mats[key] = m;
            return m;
        }

        static Transform Group(string name, Vector3 pos, Vector3 euler)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.position = pos;
            g.rotation = Quaternion.Euler(euler);
            return g;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 local, Vector3 scale, Material m, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static void Drift(Transform t, Vector3 axis, float deg, float bob, float speed) =>
            t.gameObject.AddComponent<DreamDrift>().Configure(axis, deg, bob, speed);

        static Vector3 RandomEuler(float tilt = 25f) => new Vector3(R(-tilt, tilt), R(0, 360), R(-tilt, tilt));

        static void PaperPlane(Vector3 p)
        {
            var paper = Mat("Papel", C(0.96f, 0.95f, 0.9f), 0.2f);
            var g = Group("Aviao de papel", p, new Vector3(R(-8, 8), R(0, 360), R(-15, 15)));
            float s = R(0.8f, 1.8f);
            Part(g, PrimitiveType.Cube, new Vector3(-0.18f, 0, 0) * s, new Vector3(0.38f, 0.01f, 1.1f) * s, paper, new Vector3(0, 0, -12));
            Part(g, PrimitiveType.Cube, new Vector3(0.18f, 0, 0) * s, new Vector3(0.38f, 0.01f, 1.1f) * s, paper, new Vector3(0, 0, 12));
            Part(g, PrimitiveType.Cube, new Vector3(0, -0.08f, 0.05f) * s, new Vector3(0.02f, 0.16f, 0.95f) * s, paper);
            Drift(g, Vector3.up, R(-6, 6), R(0.3f, 0.9f), R(0.3f, 0.6f));
        }

        static void Pencil(Vector3 p)
        {
            var g = Group("Lapis gigante", p, RandomEuler(60f));
            float L = R(4f, 9f);
            var body = Mat("Lapis", theme.Books[rnd.Next(theme.Books.Length)], 0.4f);
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, L / 2f, 0.45f), body);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, L / 2f + 0.25f, 0), new Vector3(0.47f, 0.25f, 0.47f), Mat("Metal do lapis", C(0.75f, 0.75f, 0.72f), 0.7f, 0.8f));
            Part(g, PrimitiveType.Cylinder, new Vector3(0, L / 2f + 0.6f, 0), new Vector3(0.45f, 0.18f, 0.45f), Mat("Borracha", C(0.95f, 0.55f, 0.6f), 0.2f));
            Part(g, PrimitiveType.Cube, new Vector3(0, -L / 2f - 0.45f, 0), new Vector3(0.32f, 0.9f, 0.32f), Mat("Madeira do lapis", C(0.92f, 0.75f, 0.55f), 0.2f), new Vector3(0, 45, 0));
            Drift(g, Vector3.up, R(-5, 5), R(0.3f, 0.8f), R(0.2f, 0.4f));
        }

        static void Cloud(Vector3 p)
        {
            var white = Mat("Nuvem", Color.Lerp(Color.white, theme.Horizon, 0.25f), 0f, 0f, theme.Glow ? Color.Lerp(theme.Horizon, Color.white, 0.5f) * 0.25f : (Color?)null);
            var g = Group("Nuvem", p, new Vector3(0, R(0, 360), 0));
            float s = R(2.5f, 7f);
            int puffs = rnd.Next(5, 9);
            for (int i = 0; i < puffs; i++)
            {
                float k = i / (float)(puffs - 1) - 0.5f;
                float sz = s * R(0.45f, 0.8f) * (1f - Mathf.Abs(k) * 0.8f);
                Part(g, PrimitiveType.Sphere, new Vector3(k * s * 1.8f, R(-0.1f, 0.3f) * s, R(-0.3f, 0.3f) * s), new Vector3(sz, sz * 0.7f, sz), white);
            }
            Drift(g, Vector3.up, R(-1.5f, 1.5f), R(0.2f, 0.6f), R(0.1f, 0.25f));
        }

        static void Flask(Vector3 p)
        {
            var glass = Mat("Vidro", C(0.75f, 0.95f, 0.92f), 0.95f);
            Color liquid = new[] { C(0.2f, 1f, 0.6f), C(0.3f, 0.8f, 1f), C(0.7f, 0.4f, 1f), C(1f, 0.6f, 0.2f) }[rnd.Next(4)];
            var g = Group("Frasco", p, RandomEuler(20f));
            float s = R(1.2f, 3.5f);
            Part(g, PrimitiveType.Sphere, Vector3.zero, Vector3.one * s, glass);
            Part(g, PrimitiveType.Sphere, new Vector3(0, -0.12f * s, 0), Vector3.one * s * 0.82f, Mat("Liquido " + liquid.GetHashCode(), liquid * 0.6f, 0.8f, 0f, liquid * 1.6f));
            Part(g, PrimitiveType.Cylinder, new Vector3(0, 0.62f * s, 0), new Vector3(0.28f, 0.3f, 0.28f) * s, glass);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, 0.95f * s, 0), new Vector3(0.32f, 0.05f, 0.32f) * s, Mat("Rolha", C(0.55f, 0.4f, 0.28f), 0.2f));
            Drift(g, Vector3.up, R(-8, 8), R(0.3f, 0.8f), R(0.3f, 0.6f));
        }

        static void Bubble(Vector3 p)
        {
            var b = Mat("Bolha", C(0.6f, 1f, 0.9f), 0.95f, 0f, C(0.2f, 0.8f, 0.6f));
            var g = Group("Bolha", p, Vector3.zero);
            float s = R(0.15f, 0.6f);
            Part(g, PrimitiveType.Sphere, Vector3.zero, Vector3.one * s, b);
            Drift(g, Vector3.up, 0f, R(0.6f, 2f), R(0.2f, 0.5f));
        }

        static void Helix(Vector3 p)
        {
            var g = Group("Helice", p, new Vector3(0, R(0, 360), 0));
            var a = Mat("Helice A", C(0.3f, 0.9f, 0.8f), 0.6f, 0f, C(0.1f, 0.6f, 0.5f));
            var bm = Mat("Helice B", C(0.7f, 0.5f, 1f), 0.6f, 0f, C(0.4f, 0.2f, 0.7f));
            var link = Mat("Helice ponte", C(0.85f, 0.9f, 0.9f), 0.5f);
            for (int i = 0; i < 28; i++)
            {
                float y = i * 0.7f, ang = i * 30f * Mathf.Deg2Rad;
                Vector3 o = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 1.6f;
                Part(g, PrimitiveType.Sphere, new Vector3(o.x, y, o.z), Vector3.one * 0.5f, a);
                Part(g, PrimitiveType.Sphere, new Vector3(-o.x, y, -o.z), Vector3.one * 0.5f, bm);
                if (i % 2 == 0) Part(g, PrimitiveType.Cylinder, new Vector3(0, y, 0), new Vector3(0.12f, 1.6f, 0.12f), link, new Vector3(0, -i * 30f, 90f));
            }
            Drift(g, Vector3.up, R(6, 12), 0.3f, 0.2f);
        }

        static void Gear(Vector3 p, float radius)
        {
            var metal = Mat("Engrenagem", theme.Brass, 0.55f, 0.85f);
            var g = Group("Engrenagem", p, rnd.NextDouble() < 0.6 ? new Vector3(90, R(0, 360), 0) : RandomEuler(40f));
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 2f, 0.18f, radius * 2f), metal);
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radius * 0.5f, 0.3f, radius * 0.5f), Mat("Engrenagem escura", theme.WoodDark, 0.4f, 0.6f));
            int teeth = Mathf.RoundToInt(radius * 6f);
            for (int i = 0; i < teeth; i++)
            {
                float a = i * 360f / teeth;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Part(g, PrimitiveType.Cube, dir * (radius + 0.18f), new Vector3(0.45f, 0.34f, 0.5f), metal, new Vector3(0, a, 0));
            }
            Drift(g, Vector3.up, R(8f, 20f) * (rnd.NextDouble() < 0.5 ? -1 : 1) / radius * 2f, 0f, 0f);
        }

        static void Saw(Vector3 p)
        {
            var steel = Mat("Serra", C(0.78f, 0.8f, 0.82f), 0.8f, 1f);
            float r = R(1.5f, 3.5f);
            var g = Group("Serra gigante", p, new Vector3(90, R(0, 360), 0));
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(r * 2f, 0.04f, r * 2f), steel);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Part(g, PrimitiveType.Cube, dir * r, new Vector3(0.25f, 0.05f, 0.35f), steel, new Vector3(0, a + 30f, 0));
            }
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.5f, 0.08f, 0.5f), Mat("Engrenagem escura", theme.WoodDark, 0.4f, 0.6f));
            Drift(g, Vector3.up, R(60, 140), 0f, 0f);
        }

        static void Pipe(Vector3 p)
        {
            var m = Mat("Cano", theme.Brass * 0.8f, 0.5f, 0.9f);
            var g = Group("Cano", p, new Vector3(R(0, 90), R(0, 360), 0));
            float L = R(6, 20);
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.7f, L / 2f, 0.7f), m);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, L / 2f, 0), new Vector3(0.95f, 0.12f, 0.95f), m);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, -L / 2f, 0), new Vector3(0.95f, 0.12f, 0.95f), m);
        }

        static void Column(Vector3 p)
        {
            var stone = Mat("Coluna", Color.Lerp(theme.Horizon, Color.white, 0.25f), 0.3f);
            float h = R(18, 40);
            var g = Group("Coluna", new Vector3(p.x, playArea.min.y - 4f, p.z), Vector3.zero);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, h / 2f, 0), new Vector3(1.6f, h / 2f, 1.6f), stone);
            Part(g, PrimitiveType.Cube, new Vector3(0, h, 0), new Vector3(2.4f, 0.6f, 2.4f), stone);
        }

        static void Page(Vector3 p)
        {
            var paper = Mat("Pagina", C(0.95f, 0.93f, 0.86f), 0.2f, 0f, theme.Glow ? C(0.18f, 0.18f, 0.16f) : (Color?)null);
            var g = Group("Pagina", p, RandomEuler(70f));
            Part(g, PrimitiveType.Cube, Vector3.zero, new Vector3(0.42f, 0.006f, 0.58f), paper);
            Drift(g, new Vector3(R(-1, 1), 1, R(-1, 1)).normalized, R(-30, 30), R(0.2f, 0.8f), R(0.3f, 0.8f));
        }

        static void Candle(Vector3 p)
        {
            var wax = Mat("Vela", C(0.92f, 0.88f, 0.8f), 0.3f);
            var flame = Mat("Chama", C(1f, 0.7f, 0.3f), 0f, 0f, C(3f, 1.6f, 0.5f));
            var g = Group("Vela flutuante", p, Vector3.zero);
            float h = R(0.3f, 0.8f);
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, h / 2f, 0.12f), wax);
            Part(g, PrimitiveType.Sphere, new Vector3(0, h / 2f + 0.07f, 0), new Vector3(0.06f, 0.12f, 0.06f), flame);
            Drift(g, Vector3.up, 0f, R(0.15f, 0.45f), R(0.3f, 0.7f));
        }

        static void ShelfTower(Vector3 p)
        {
            var wood = Mat("Torre de estante", theme.WoodDark, 0.2f);
            var g = Group("Torre de estantes", new Vector3(p.x, playArea.min.y - 20f, p.z), new Vector3(0, R(0, 360), 0));
            float h = R(40, 90), w = R(3, 7);
            Part(g, PrimitiveType.Cube, new Vector3(0, h / 2f, 0), new Vector3(w, h, w * 0.4f), wood);
            for (float y = 1.5f; y < h; y += 2.2f)
                Part(g, PrimitiveType.Cube, new Vector3(0, y, -w * 0.21f), new Vector3(w * 0.95f, 1.6f, 0.05f), Mat("Lombadas " + (int)(y % 5), theme.Books[(int)y % theme.Books.Length] * 0.7f, 0.2f));
        }

        static void BookStair(Vector3 p)
        {
            var g = Group("Escada de livros", p, new Vector3(0, R(0, 360), 0));
            int steps = rnd.Next(10, 20);
            for (int i = 0; i < steps; i++)
            {
                float a = i * 28f * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(a) * 3f, i * 0.9f, Mathf.Sin(a) * 3f);
                var book = Mat("Livro gigante " + (i % theme.Books.Length), theme.Books[i % theme.Books.Length], 0.35f);
                var b = Part(g, PrimitiveType.Cube, pos, new Vector3(2.4f, 0.45f, 1.6f), book, new Vector3(0, -i * 28f + R(-8, 8), R(-3, 3)));
                Part(b.transform, PrimitiveType.Cube, new Vector3(0.02f, 0, 0), new Vector3(0.96f, 0.85f, 0.94f), Mat("Folhas", C(0.95f, 0.92f, 0.84f), 0.1f));
            }
            Drift(g, Vector3.up, R(2, 5), R(0.3f, 0.8f), 0.15f);
        }

        static void Island(Vector3 p)
        {
            var rock = Mat("Rocha", C(0.55f, 0.48f, 0.45f), 0.15f);
            var grass = Mat("Grama da ilha", C(0.45f, 0.72f, 0.35f), 0.2f);
            var g = Group("Ilha flutuante", p, new Vector3(0, R(0, 360), 0));
            float s = R(3f, 7f);
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(s * 2f, 0.3f, s * 2f), grass);
            Part(g, PrimitiveType.Sphere, new Vector3(0, -s * 0.55f, 0), new Vector3(s * 1.9f, s * 1.3f, s * 1.9f), rock);
            for (int i = 0; i < rnd.Next(1, 4); i++)
                Tree(g.position + new Vector3(R(-s * 0.6f, s * 0.6f), 0.3f, R(-s * 0.6f, s * 0.6f)), g, 0.6f);
            if (rnd.NextDouble() < 0.6)
            {
                var chair = Mat("Poltrona", theme.Books[rnd.Next(theme.Books.Length)], 0.3f);
                Part(g, PrimitiveType.Cube, new Vector3(0.5f, 0.75f, 0), new Vector3(1.2f, 0.6f, 1.1f), chair);
                Part(g, PrimitiveType.Cube, new Vector3(0.5f, 1.3f, 0.5f), new Vector3(1.2f, 1.1f, 0.25f), chair);
            }
            Drift(g, Vector3.up, R(-1.5f, 1.5f), R(0.4f, 1f), R(0.1f, 0.2f));
        }

        static void Photo(Vector3 p)
        {
            var frame = Mat("Moldura", C(0.96f, 0.94f, 0.88f), 0.2f);
            var g = Group("Foto", p, RandomEuler(35f));
            float s = R(0.8f, 1.8f);
            Part(g, PrimitiveType.Cube, Vector3.zero, new Vector3(0.9f, 1.05f, 0.02f) * s, frame);
            Color img = Color.Lerp(theme.Books[rnd.Next(theme.Books.Length)], theme.Horizon, 0.3f);
            Part(g, PrimitiveType.Cube, new Vector3(0, 0.08f * s, -0.012f * s), new Vector3(0.78f * s, 0.75f * s, 0.01f), Mat("Foto " + rnd.Next(4), img, 0.4f));
            Drift(g, Vector3.up, R(-10, 10), R(0.2f, 0.6f), R(0.2f, 0.5f));
        }

        static void Drawer(Vector3 p)
        {
            var wood = Mat("Arquivo", theme.Wood, 0.35f);
            var brass = Mat("Puxador", theme.Brass, 0.7f, 0.9f);
            var g = Group("Gaveteiro", p, RandomEuler(30f));
            Part(g, PrimitiveType.Cube, Vector3.zero, new Vector3(1.6f, 4f, 1.6f), wood);
            for (int i = 0; i < 4; i++)
            {
                float y = -1.5f + i;
                var dr = Part(g, PrimitiveType.Cube, new Vector3(0, y, -0.82f - (i == 1 ? 0.5f : 0f)), new Vector3(1.45f, 0.85f, 0.08f + (i == 1 ? 1f : 0f)), wood);
                Part(g, PrimitiveType.Cube, new Vector3(0, y, -0.9f - (i == 1 ? 1f : 0f)), new Vector3(0.35f, 0.08f, 0.06f), brass);
            }
            Drift(g, Vector3.up, R(-4, 4), R(0.2f, 0.6f), 0.2f);
        }

        static void Chain(Vector3 p)
        {
            var iron = Mat("Corrente", C(0.22f, 0.2f, 0.2f), 0.6f, 0.9f);
            var g = Group("Corrente", p, new Vector3(0, R(0, 360), 0));
            int links = rnd.Next(8, 20);
            for (int i = 0; i < links; i++)
                Part(g, PrimitiveType.Cube, new Vector3(0, -i * 0.42f, 0), new Vector3(0.08f, 0.42f, 0.2f), iron, new Vector3(0, i % 2 == 0 ? 0 : 90, 0));
            if (rnd.NextDouble() < 0.5)
                Part(g, PrimitiveType.Cube, new Vector3(0, -links * 0.42f - 0.4f, 0), new Vector3(0.6f, 0.8f, 0.2f), Mat("Livro preso", theme.Books[rnd.Next(theme.Books.Length)], 0.3f), new Vector3(0, 0, R(-15, 15)));
            Drift(g, Vector3.up, R(-6, 6), 0.1f, 0.3f);
        }

        static void Cage(Vector3 p)
        {
            var iron = Mat("Gaiola", C(0.18f, 0.16f, 0.16f), 0.6f, 0.9f);
            var g = Group("Gaiola", p, new Vector3(0, R(0, 360), 0));
            float r = R(0.8f, 1.6f), h = r * 2f;
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Part(g, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), new Vector3(0.06f, h / 2f, 0.06f), iron);
            }
            Part(g, PrimitiveType.Cylinder, new Vector3(0, h / 2f, 0), new Vector3(r * 2.1f, 0.06f, r * 2.1f), iron);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, -h / 2f, 0), new Vector3(r * 2.1f, 0.06f, r * 2.1f), iron);
            Part(g, PrimitiveType.Cube, new Vector3(0, -h / 2f + 0.3f, 0), new Vector3(0.7f, 0.15f, 0.9f), Mat("Livro preso", theme.Books[rnd.Next(theme.Books.Length)], 0.3f), new Vector3(0, R(0, 90), 0));
            Drift(g, Vector3.up, R(-5, 5), R(0.1f, 0.4f), 0.3f);
        }

        static void Clock(Vector3 p, float r)
        {
            var face = Mat("Mostrador", C(0.95f, 0.9f, 0.78f), 0.3f, 0f, theme.Glow ? C(0.35f, 0.3f, 0.2f) : (Color?)null);
            var brass = Mat("Moldura do relogio", theme.Brass, 0.6f, 0.9f);
            var dark = Mat("Ponteiro", C(0.08f, 0.06f, 0.05f), 0.4f);
            var g = Group("Relogio", p, new Vector3(0, R(0, 360), R(-12, 12)));
            Part(g, PrimitiveType.Cylinder, Vector3.zero, new Vector3(r * 2.15f, 0.25f, r * 2.15f), brass, new Vector3(90, 0, 0));
            Part(g, PrimitiveType.Cylinder, new Vector3(0, 0, -0.14f), new Vector3(r * 2f, 0.04f, r * 2f), face, new Vector3(90, 0, 0));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                var dir = Quaternion.Euler(0, 0, a) * Vector3.up;
                Part(g, PrimitiveType.Cube, dir * r * 0.85f + new Vector3(0, 0, -0.18f), new Vector3(0.12f, r * 0.15f, 0.02f) * (i % 3 == 0 ? 1.6f : 1f), dark, new Vector3(0, 0, a));
            }
            var hour = new GameObject("Ponteiro das horas").transform; hour.SetParent(g, false); hour.localPosition = new Vector3(0, 0, -0.2f);
            Part(hour, PrimitiveType.Cube, new Vector3(0, r * 0.25f, 0), new Vector3(0.18f, r * 0.5f, 0.03f), dark);
            hour.gameObject.AddComponent<DreamDrift>().Configure(Vector3.forward, R(4, 10), 0f, 0f);
            var minute = new GameObject("Ponteiro dos minutos").transform; minute.SetParent(g, false); minute.localPosition = new Vector3(0, 0, -0.22f);
            Part(minute, PrimitiveType.Cube, new Vector3(0, r * 0.38f, 0), new Vector3(0.1f, r * 0.76f, 0.03f), dark);
            minute.gameObject.AddComponent<DreamDrift>().Configure(Vector3.forward, R(40, 90), 0f, 0f);
        }

        static void PaperSea()
        {
            var paper = Mat("Mar de papel", C(0.88f, 0.9f, 0.95f), 0.25f, 0f, theme.Glow ? C(0.08f, 0.1f, 0.16f) : (Color?)null);
            float y = playArea.min.y - 8f;
            int n = 0;
            for (float x = wallsArea.min.x - 45f; x <= wallsArea.max.x + 45f; x += 5f)
                for (float z = wallsArea.min.z - 30f; z <= wallsArea.max.z + 30f; z += 5f)
                {
                    if (n++ > 900) return;
                    var g = Group("Folha do mar", new Vector3(x + R(-1.5f, 1.5f), y + R(-0.6f, 0.6f), z + R(-1.5f, 1.5f)), RandomEuler(18f));
                    Part(g, PrimitiveType.Cube, Vector3.zero, new Vector3(R(2.5f, 4.2f), 0.04f, R(3f, 5f)), paper);
                    Drift(g, Vector3.up, 0f, R(0.4f, 1.1f), R(0.35f, 0.6f));
                }
        }

        static void Boat(Vector3 p)
        {
            var paper = Mat("Barco de papel", C(0.98f, 0.97f, 0.92f), 0.2f);
            var g = Group("Barco de papel", p, new Vector3(0, R(0, 360), 0));
            float s = R(1.5f, 4f);
            Part(g, PrimitiveType.Cube, Vector3.zero, new Vector3(2.2f, 0.35f, 0.9f) * s, paper);
            Part(g, PrimitiveType.Cube, new Vector3(0, 0.55f, 0) * s, new Vector3(1.2f, 0.8f, 0.04f) * s, paper, new Vector3(0, 0, 45));
            Part(g, PrimitiveType.Cube, new Vector3(1.05f, 0.18f, 0) * s, new Vector3(0.4f, 0.4f, 0.88f) * s, paper, new Vector3(0, 0, 40));
            Part(g, PrimitiveType.Cube, new Vector3(-1.05f, 0.18f, 0) * s, new Vector3(0.4f, 0.4f, 0.88f) * s, paper, new Vector3(0, 0, -40));
            Drift(g, Vector3.up, R(-3, 3), R(0.3f, 0.8f), R(0.3f, 0.5f));
        }

        static void Planet(Vector3 p, float r)
        {
            Color c = new[] { C(0.9f, 0.55f, 0.35f), C(0.5f, 0.6f, 1f), C(0.85f, 0.5f, 0.9f), C(0.4f, 0.85f, 0.8f), C(0.95f, 0.85f, 0.55f) }[rnd.Next(5)];
            var body = Mat("Planeta " + c.GetHashCode(), c, 0.25f, 0f, c * 0.35f);
            var g = Group("Planeta", p, new Vector3(R(-25, 25), R(0, 360), R(-25, 25)));
            Part(g, PrimitiveType.Sphere, Vector3.zero, Vector3.one * r * 2f, body);
            Part(g, PrimitiveType.Sphere, new Vector3(0, r * 0.25f, 0), new Vector3(r * 2.02f, r * 0.35f, r * 2.02f), Mat("Faixa " + c.GetHashCode(), c * 0.7f, 0.3f, 0f, c * 0.2f));
            if (rnd.NextDouble() < 0.6)
            {
                var ring = Mat("Anel", Color.Lerp(c, Color.white, 0.5f), 0.4f, 0f, c * 0.3f);
                for (int i = 0; i < 48; i++)
                {
                    float a = i * 7.5f;
                    var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    Part(g, PrimitiveType.Cube, dir * r * 1.7f, new Vector3(r * 0.24f, 0.05f, r * 0.5f), ring, new Vector3(0, a, 0));
                }
            }
            Drift(g, Vector3.up, R(3, 8), R(0.5f, 1.5f), 0.08f);
        }

        static void Constellation(Vector3 p)
        {
            var star = Mat("Estrela", C(1f, 0.95f, 0.8f), 0f, 0f, theme.Glow ? C(2.5f, 2.3f, 1.8f) : C(0.6f, 0.6f, 0.55f));
            var line = Mat("Traco", C(0.6f, 0.7f, 1f), 0f, 0f, theme.Glow ? C(0.3f, 0.4f, 0.7f) : (Color?)null);
            var g = Group("Constelacao", p, new Vector3(R(-30, 30), R(0, 360), 0));
            var pts = new List<Vector3>();
            for (int i = 0; i < rnd.Next(5, 9); i++) pts.Add(new Vector3(R(-8, 8), R(-3, 3), R(-8, 8)));
            foreach (var s in pts) Part(g, PrimitiveType.Sphere, s, Vector3.one * R(0.25f, 0.5f), star);
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1], mid = (a + b) / 2f;
                var l = Part(g, PrimitiveType.Cube, mid, new Vector3(0.04f, 0.04f, (b - a).magnitude), line);
                l.transform.localRotation = Quaternion.LookRotation(b - a);
            }
            Drift(g, Vector3.up, R(-2, 2), 0.3f, 0.1f);
        }

                static void Tree(Vector3 p, Transform parent, float scale)
        {
            var bark = Mat("Tronco", C(0.4f, 0.28f, 0.2f), 0.15f);
            var leaves = Mat("Copa " + rnd.Next(3), Color.Lerp(C(0.3f, 0.6f, 0.25f), C(0.55f, 0.8f, 0.3f), (float)rnd.NextDouble()), 0.2f);
            var g = Group("Arvore", p, new Vector3(0, R(0, 360), 0));
            if (parent != null) g.SetParent(parent, true);
            float h = R(4f, 9f) * scale;
            Part(g, PrimitiveType.Cylinder, new Vector3(0, h / 2f, 0), new Vector3(0.5f, h / 2f, 0.5f) * Mathf.Max(scale, 0.5f), bark);
            for (int i = 0; i < 4; i++)
                Part(g, PrimitiveType.Sphere, new Vector3(R(-1, 1), h + R(-0.5f, 1.2f), R(-1, 1)) * 1f, Vector3.one * R(2.2f, 3.6f) * scale, leaves);
            if (parent == null) Drift(g, Vector3.up, 0f, 0f, 0f);
        }

        static void Flower(Vector3 p)
        {
            Color petal = new[] { C(1f, 0.4f, 0.6f), C(1f, 0.85f, 0.2f), C(0.7f, 0.45f, 1f), C(1f, 0.55f, 0.3f), C(1f, 1f, 1f) }[rnd.Next(5)];
            var stem = Mat("Caule", C(0.3f, 0.6f, 0.25f), 0.2f);
            var pm = Mat("Petala " + petal.GetHashCode(), petal, 0.3f);
            var core = Mat("Miolo", C(1f, 0.8f, 0.2f), 0.3f);
            float h = R(3f, 8f);
            var g = Group("Flor gigante", new Vector3(p.x, playArea.min.y, p.z), Vector3.zero);
            Part(g, PrimitiveType.Cylinder, new Vector3(0, h / 2f, 0), new Vector3(0.25f, h / 2f, 0.25f), stem);
            var head = new GameObject("Cabeca").transform; head.SetParent(g, false); head.localPosition = new Vector3(0, h, 0); head.localRotation = Quaternion.Euler(R(-30, 30), R(0, 360), 0);
            Part(head, PrimitiveType.Sphere, Vector3.zero, new Vector3(1f, 0.4f, 1f), core);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Part(head, PrimitiveType.Sphere, dir * 1.1f, new Vector3(0.9f, 0.15f, 1.6f), pm, new Vector3(0, a, 0));
            }
            head.gameObject.AddComponent<DreamDrift>().Configure(Vector3.up, R(-6, 6), 0.1f, 0.4f);
        }

        static void Butterfly(Vector3 p)
        {
            Color c = new[] { C(1f, 0.6f, 0.2f), C(0.4f, 0.7f, 1f), C(1f, 0.5f, 0.8f), C(1f, 0.95f, 0.4f) }[rnd.Next(4)];
            var wing = Mat("Asa " + c.GetHashCode(), c, 0.3f, 0f, c * 0.3f);
            var g = Group("Borboleta", p, new Vector3(0, R(0, 360), 0));
            Part(g, PrimitiveType.Cube, new Vector3(-0.12f, 0, 0), new Vector3(0.22f, 0.01f, 0.18f), wing, new Vector3(0, 0, 25));
            Part(g, PrimitiveType.Cube, new Vector3(0.12f, 0, 0), new Vector3(0.22f, 0.01f, 0.18f), wing, new Vector3(0, 0, -25));
            Drift(g, Vector3.up, R(-40, 40), R(0.3f, 1f), R(0.8f, 1.6f));
        }

        static void Birds(Vector3 p)
        {
            var dark = Mat("Passaro", C(0.15f, 0.15f, 0.2f), 0.2f);
            var g = Group("Bando", p, new Vector3(0, R(0, 360), 0));
            for (int i = 0; i < rnd.Next(4, 9); i++)
            {
                var b = new GameObject("Passaro").transform; b.SetParent(g, false);
                b.localPosition = new Vector3(R(-4, 4), R(-1, 1), R(-4, 4));
                Part(b, PrimitiveType.Cube, new Vector3(-0.3f, 0.08f, 0), new Vector3(0.6f, 0.03f, 0.18f), dark, new Vector3(0, 0, 18));
                Part(b, PrimitiveType.Cube, new Vector3(0.3f, 0.08f, 0), new Vector3(0.6f, 0.03f, 0.18f), dark, new Vector3(0, 0, -18));
            }
            Drift(g, Vector3.up, R(-8, 8), R(0.5f, 1.5f), 0.3f);
        }

        static void Ray(Vector3 p)
        {
            if (!theme.Glow) return;
            var beam = Mat("Raio de luz", C(1f, 0.95f, 0.8f), 0f, 0f, C(0.5f, 0.45f, 0.3f));
            var g = Group("Raio de sol", p, new Vector3(R(10, 25), R(0, 360), 0));
            Part(g, PrimitiveType.Cube, new Vector3(0, -10f, 0), new Vector3(R(0.6f, 1.8f), 24f, 0.02f), beam);
        }

        static void EnsureFolder(string scene)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Design", "Temas");
            if (!AssetDatabase.IsValidFolder($"{Folder}/{scene}")) AssetDatabase.CreateFolder(Folder, scene);
        }
    }
}
