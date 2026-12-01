using UnityEngine;
using UnityEngine.Rendering;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 7 — Ilhas no Céu. Ilhas de grama flutuando sobre um mar de nuvens, sol a pino.
    /// Regra: ILHA SEM SOMBRA É ILUSÃO — nas bifurcações há duas ilhas iguais; a falsa não projeta sombra nas nuvens.
    /// Desafio próprio: ilhas que andam e um trecho de pulos longos com pulo duplo.
    /// </summary>
    public static class Fase07Ilhas
    {
        public const string Scene = "Fase07_IlhasNoCeu";

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho07", Floor = Color.green, Wall = Color.white, Accent = new Color(1f, 0.9f, 0.5f),
                Sky = new Color(0.5f, 0.7f, 1f), Equator = new Color(0.7f, 0.75f, 0.85f), Ground = new Color(0.6f, 0.6f, 0.65f),
                Fog = new Color(0.85f, 0.9f, 1f), FogDensity = 0.004f, Sun = new Color(1f, 0.96f, 0.85f), SunIntensity = 1.6f,
                SunEuler = new Vector3(78f, 20f, 0f), Bloom = 0.5f, Vignette = 0.15f
            };
            var L = new DreamLevel(Scene, theme);
            var grass = L.Tri("Grama da ilha", "grama", 0.8f, new Color(1.05f, 1.1f, 0.95f), 1f);
            var rock = L.Tri("Rocha da ilha", "pedra", 0.5f, new Color(0.85f, 0.75f, 0.65f), 1f);
            var cloud = L.Lit("Nuvem", new Color(1f, 1f, 1f), 0.1f);
            var bark = L.Lit("Tronco", new Color(0.4f, 0.28f, 0.2f), 0.2f);
            var leaves = L.Lit("Copa", new Color(0.35f, 0.7f, 0.3f), 0.2f);
            var waterfall = L.Lit("Cachoeira", new Color(0.7f, 0.9f, 1f), 0.9f, 0f, new Color(0.2f, 0.3f, 0.4f));
            var stoneArch = L.Lit("Arco de pedra", new Color(0.9f, 0.88f, 0.8f), 0.3f);

            // mar de nuvens que recebe as sombras (bem abaixo das ilhas)
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3(L.R(-60f, 60f), -14f + L.R(-1f, 1f), L.R(-20f, 190f));
                var c = L.Piece(PrimitiveType.Sphere, "Nuvem", p, new Vector3(L.R(14f, 26f), L.R(3f, 5f), L.R(14f, 26f)), cloud);
                c.GetComponent<Renderer>().receiveShadows = true;
            }
            L.FallZone(-11f);

            // ilha: tampo de grama (colisor quadrado inscrito) + pedra embaixo; a falsa não projeta sombra
            GameObject Island(Vector3 top, float r, bool real, bool tree = false)
            {
                var go = L.Disc("Ilha", top, r, 0.6f, grass, !real, 0.3f);
                L.Prim(PrimitiveType.Sphere, go.transform, "Rocha", top + Vector3.down * (r * 0.55f + 0.3f), new Vector3(r * 1.9f, r * 1.2f, r * 1.9f), rock);
                L.Prim(PrimitiveType.Sphere, go.transform, "Ponta", top + Vector3.down * (r * 1.15f + 0.3f), new Vector3(r * 0.8f, r * 0.9f, r * 0.8f), rock);
                if (tree)
                {
                    L.Prim(PrimitiveType.Cylinder, go.transform, "Tronco", top + new Vector3(r * 0.4f, 1.2f, r * 0.3f), new Vector3(0.3f, 1.2f, 0.3f), bark);
                    L.Prim(PrimitiveType.Sphere, go.transform, "Copa", top + new Vector3(r * 0.4f, 2.9f, r * 0.3f), new Vector3(2.4f, 2f, 2.4f), leaves);
                }
                var mode = real ? ShadowCastingMode.On : ShadowCastingMode.Off;
                foreach (var rr in go.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = mode;
                return go;
            }

            // 0) ilha inicial com arco e a regra
            Island(new Vector3(0f, 0f, 0f), 5f, true, true);
            L.Spawn(new Vector3(0f, 0f, -2.5f), 0f);
            L.Sign("ILHA SEM SOMBRA É ILUSÃO", new Vector3(0f, 3.2f, 3.4f), 180f, 0.3f, new Color(0.3f, 0.3f, 0.45f));
            L.Sign("(olhe para baixo, nas nuvens)", new Vector3(0f, 2.7f, 3.4f), 180f, 0.16f, new Color(0.35f, 0.35f, 0.5f));

            // 1) bifurcações: (lado real, altura)
            float z = 7.5f;
            float[] side = { 1f, -1f, -1f, 1f, -1f };
            float y = 0f;
            for (int i = 0; i < side.Length; i++)
            {
                y += 0.4f;
                Island(new Vector3(side[i] * 1.9f, y, z), 1.8f, true, i % 2 == 0);
                Island(new Vector3(-side[i] * 1.9f, y, z), 1.8f, false, i % 2 == 0);
                z += 4.2f;
            }
            Island(new Vector3(0f, y, z + 1f), 3.5f, true, true);
            z += 6f;

            // 2) ilhas que andam
            L.Moving("Ilha que anda", new Vector3(-4f, y, z), new Vector3(2.6f, 0.4f, 2.6f), grass, new Vector3(8f, 0f, 0f), 6f, 0f);
            L.Moving("Ilha que anda", new Vector3(4f, y, z + 4f), new Vector3(2.6f, 0.4f, 2.6f), grass, new Vector3(0f, 0f, 6f), 5f, 1.5f);
            L.Moving("Ilha que anda", new Vector3(4f, y, z + 13.5f), new Vector3(2.6f, 0.4f, 2.6f), grass, new Vector3(-8f, 2f, 0f), 6f, 3f);
            z += 18f; y += 2f;
            Island(new Vector3(-4f, y, z), 3f, true, true);
            L.Kit.Pickup(PickupKind.DoubleJump, new Vector3(-4f, y, z));

            // 3) pulos longos (com pulo duplo) e mais duas bifurcações com sombra
            Vector3[] hops = { new Vector3(-1f, y + 0.5f, z + 5.5f), new Vector3(2.5f, y + 1f, z + 10.5f), new Vector3(-0.5f, y + 1.6f, z + 15.8f) };
            foreach (var p in hops) Island(p, 1.4f, true);
            z += 21f; y += 1.6f;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                Island(new Vector3(s * 2f, y, z), 1.6f, true);
                Island(new Vector3(-s * 2f, y, z), 1.6f, false);
                Island(new Vector3(s * 1.9f, y + 0.4f, z + 4f), 1.6f, true);
                Island(new Vector3(-s * 1.9f, y + 0.4f, z + 4f), 1.6f, false);
                z += 7.5f; y += 0.8f;
            }

            // 4) ilha final com arco e cachoeira
            Island(new Vector3(0f, y, z + 2f), 5.5f, true, true);
            L.Solid(PrimitiveType.Cube, "Arco", new Vector3(-1.6f, y + 1.8f, z + 4f), new Vector3(0.5f, 3.6f, 0.5f), stoneArch);
            L.Solid(PrimitiveType.Cube, "Arco", new Vector3(1.6f, y + 1.8f, z + 4f), new Vector3(0.5f, 3.6f, 0.5f), stoneArch);
            L.Piece(PrimitiveType.Cube, "Arco", new Vector3(0f, y + 3.8f, z + 4f), new Vector3(3.8f, 0.5f, 0.6f), stoneArch);
            L.Goal(new Vector3(0f, y, z + 4f), 0f);
            L.Piece(PrimitiveType.Cube, "Cachoeira", new Vector3(5.4f, y - 6f, z + 2f), new Vector3(0.2f, 12f, 2.5f), waterfall);

            // ilhas decorativas distantes
            for (int i = 0; i < 18; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(s * L.R(18f, 50f), L.R(-6f, 18f), L.R(-10f, z + 30f));
                float r = L.R(2f, 6f);
                L.Piece(PrimitiveType.Cylinder, "Ilha distante", p, new Vector3(r * 2f, 0.4f, r * 2f), grass);
                L.Piece(PrimitiveType.Sphere, "Rocha distante", p + Vector3.down * r * 0.6f, new Vector3(r * 1.9f, r * 1.3f, r * 1.9f), rock);
                L.Piece(PrimitiveType.Sphere, "Copa distante", p + Vector3.up * 2.5f, Vector3.one * r * 0.8f, leaves);
            }

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.3f, 0.55f, 0.95f), Horizon = new Color(0.85f, 0.92f, 1f), Bottom = new Color(0.95f, 0.97f, 1f),
                Clouds = new Color(1f, 1f, 1f, 0.6f), SunColor = new Color(1f, 0.95f, 0.8f), SunGlow = 1.2f, SunDir = new Vector3(0.1f, 0.95f, 0.3f),
                Fog = new Color(0.88f, 0.92f, 1f), FogDensity = 0.004f,
                AmbSky = new Color(0.7f, 0.8f, 1f), AmbEq = new Color(0.75f, 0.78f, 0.85f), AmbGround = new Color(0.7f, 0.7f, 0.75f),
                Filter = Color.white, Exposure = 0f, Bloom = 0.5f, Vignette = 0.15f, Saturation = 8f,
            });
        }
    }
}
