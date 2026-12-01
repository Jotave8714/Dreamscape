using Dreamscape.Dream;
using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 9 — Mar de Páginas. Noite de lua sobre um oceano de folhas de papel.
    /// Regra: BARCO QUE BALANÇA AFUNDA — na travessia, cada par de barcos de papel tem um parado (firme) e um que
    /// balança (cede). Desafio próprio: A MARÉ SOBE — depois de alguns segundos o mar começa a subir e persegue o
    /// jogador pela espiral de pilhas de livros em volta do farol até o topo.
    /// </summary>
    public static class Fase09Mar
    {
        public const string Scene = "Fase09_MarDePaginas";

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho09", Floor = Color.white, Wall = Color.white, Accent = new Color(0.7f, 0.85f, 1f),
                Sky = new Color(0.05f, 0.08f, 0.2f), Equator = new Color(0.1f, 0.15f, 0.28f), Ground = new Color(0.03f, 0.04f, 0.08f),
                Fog = new Color(0.08f, 0.12f, 0.24f), FogDensity = 0.015f, Sun = new Color(0.7f, 0.8f, 1f), SunIntensity = 0.7f,
                SunEuler = new Vector3(40f, 160f, 0f), Bloom = 0.8f, Vignette = 0.35f
            };
            var L = new DreamLevel(Scene, theme);
            var paper = L.Lit("Papel", new Color(0.92f, 0.92f, 0.88f), 0.2f);
            var sea = L.Lit("Mar de papel", new Color(0.75f, 0.82f, 0.95f), 0.5f, 0f, new Color(0.06f, 0.08f, 0.14f));
            var wood = L.Tri("Madeira do cais", "madeira", 1f, new Color(0.85f, 0.75f, 0.65f), 1f);
            Color[] covers = { new Color(0.2f, 0.3f, 0.6f), new Color(0.6f, 0.2f, 0.25f), new Color(0.2f, 0.45f, 0.35f), new Color(0.65f, 0.5f, 0.2f) };
            var white = L.Lit("Farol", new Color(0.95f, 0.95f, 0.92f), 0.4f);
            var redStripe = L.Lit("Faixa do farol", new Color(0.75f, 0.15f, 0.15f), 0.4f);
            var beam = L.Lit("Luz do farol", new Color(1f, 0.95f, 0.7f), 0f, 0f, new Color(4f, 3.6f, 2.2f));

            // cais inicial
            L.Floor("Cais", new Vector3(0f, 1f, 2f), new Vector3(6f, 0.5f, 8f), wood);
            L.Spawn(new Vector3(0f, 1f, -0.5f), 0f);
            L.Sign("BARCO QUE BALANÇA AFUNDA", new Vector3(0f, 3.6f, 5.6f), 180f, 0.3f, new Color(0.85f, 0.9f, 1f));
            L.Sign("...e a maré vai subir. Corra até o farol!", new Vector3(0f, 3.1f, 5.6f), 180f, 0.16f, new Color(0.75f, 0.8f, 0.95f));

            // a maré: superfície visual que sobe e mata quem fica abaixo
            var tide = L.Piece(PrimitiveType.Cube, "Mare", new Vector3(0f, -0.6f, 40f), new Vector3(200f, 0.2f, 200f), sea);
            tide.AddComponent<RisingTide>().Configure(25f, 0.15f, 30f);
            for (int i = 0; i < 300; i++)
            {
                var f = L.Piece(PrimitiveType.Cube, "Folha", new Vector3(L.R(-60f, 60f), -0.45f, L.R(-20f, 110f)), new Vector3(L.R(1.5f, 3.2f), 0.03f, L.R(2f, 3.8f)), paper, new Vector3(L.R(-8f, 8f), L.R(0f, 360f), L.R(-8f, 8f)));
                f.transform.SetParent(tide.transform, true);
            }

            // barco de papel: casco + vela; o falso balança e afunda
            void Boat(Vector3 top, bool real)
            {
                var size = new Vector3(2f, 0.5f, 3f);
                var hull = real ? L.Floor("Barco", top, size, paper) : L.Fake("Barco", top, size, paper, 0.25f);
                var visual = new GameObject("Visual").transform;
                visual.SetParent(hull.transform, true);
                visual.position = top;
                L.Prim(PrimitiveType.Cube, visual, "Vela", top + new Vector3(0f, 0.7f, 0.6f), new Vector3(0.04f, 1.2f, 1.2f), paper, new Vector3(0f, 0f, 0f));
                L.Prim(PrimitiveType.Cube, visual, "Proa", top + new Vector3(0f, -0.1f, 1.7f), new Vector3(1.6f, 0.4f, 0.6f), paper, new Vector3(40f, 0f, 0f));
                L.Prim(PrimitiveType.Cube, visual, "Popa", top + new Vector3(0f, -0.1f, -1.7f), new Vector3(1.6f, 0.4f, 0.6f), paper, new Vector3(-40f, 0f, 0f));
                if (!real)
                {
                    hull.GetComponent<Renderer>().enabled = false;
                    L.Prim(PrimitiveType.Cube, visual, "Casco", top - Vector3.up * 0.25f, size, paper);
                    L.Drift(visual.gameObject, new Vector3(0f, 0f, 1f), 0f, 0.12f, 2.2f);
                }
            }

            // travessia: 6 pares de barcos (um parado, um balançando)
            float z = 8.5f;
            int[] side = { 1, -1, 1, 1, -1, 1 };
            for (int i = 0; i < side.Length; i++)
            {
                Boat(new Vector3(side[i] * 1.7f, 0.5f, z), true);
                Boat(new Vector3(-side[i] * 1.7f, 0.5f, z), false);
                z += 4.2f;
            }

            // ilha do farol e a espiral de pilhas de livros
            Vector3 c = new Vector3(0f, 0f, z + 6.5f);
            L.Disc("Ilha do farol", new Vector3(c.x, 1f, c.z), 9f, 4f, wood);
            L.Disc("Farol", new Vector3(c.x, 25f, c.z), 3f, 25f, white);
            for (int s = 0; s < 6; s++)
                L.Piece(PrimitiveType.Cylinder, "Faixa", new Vector3(c.x, 3f + s * 4f, c.z), new Vector3(6.05f, 0.5f, 6.05f), redStripe);
            L.Disc("Topo do farol", new Vector3(c.x, 25.6f, c.z), 3.6f, 0.6f, wood);
            L.Piece(PrimitiveType.Sphere, "Lanterna", new Vector3(c.x, 27.2f, c.z), Vector3.one * 1.4f, beam);
            L.Point(new Vector3(c.x, 27.2f, c.z), new Color(1f, 0.95f, 0.75f), 4f, 25f);
            var beamArm = new GameObject("Facho").transform;
            beamArm.SetParent(L.Deco, false); beamArm.position = new Vector3(c.x, 27.2f, c.z);
            L.Piece(PrimitiveType.Cube, "Facho", new Vector3(c.x, 27.2f, c.z + 20f), new Vector3(1.6f, 1.2f, 40f), L.Glass("Facho de luz", new Color(1f, 0.95f, 0.7f, 0.12f)), null, beamArm);
            L.Drift(beamArm.gameObject, Vector3.up, 25f, 0f, 0f);

            int stacks = 31;
            for (int i = 0; i < stacks; i++)
            {
                float a = (200f + i * 30f) * Mathf.Deg2Rad;
                float h = 1.8f + i * 0.8f;
                var p = new Vector3(c.x + Mathf.Cos(a) * 6.2f, h, c.z + Mathf.Sin(a) * 6.2f);
                var books = L.Floor("Pilha de livros", p, new Vector3(2.2f, 0.8f, 2.2f), L.Lit("Capa " + (i % 4), covers[i % 4], 0.3f), -i * 30f);
                L.Prim(PrimitiveType.Cube, books.transform, "Folhas", p + Vector3.down * 0.4f, new Vector3(2.1f, 0.5f, 2.25f), paper, new Vector3(0f, -i * 30f, 0f));
            }
            L.Goal(new Vector3(c.x, 25.6f, c.z), 0f);
            L.FallZone(-8f);

            // lua, estrelas e barquinhos ao longe
            var moon = L.Lit("Lua", new Color(0.95f, 0.95f, 0.85f), 0f, 0f, new Color(1.6f, 1.6f, 1.4f));
            L.Piece(PrimitiveType.Sphere, "Lua", new Vector3(-60f, 70f, 160f), Vector3.one * 14f, moon);
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector3(L.R(-50f, 50f), 0.2f, L.R(-10f, 120f));
                if (Mathf.Abs(p.x) < 10f) p.x += 20f;
                var g = L.Piece(PrimitiveType.Cube, "Barquinho", p, new Vector3(1.4f, 0.4f, 2.2f), paper, new Vector3(0f, L.R(0f, 360f), 0f));
                g.transform.SetParent(tide.transform, true);
                L.Drift(g, new Vector3(0f, 0f, 1f), 0f, 0.15f, 1.8f);
            }

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.01f, 0.03f, 0.1f), Horizon = new Color(0.1f, 0.2f, 0.4f), Bottom = new Color(0.03f, 0.06f, 0.12f), Stars = 1.1f,
                SunColor = new Color(0.8f, 0.85f, 1f), SunGlow = 0.6f, SunDir = new Vector3(-0.35f, 0.4f, 0.85f), SunSize = 0.05f,
                Fog = new Color(0.08f, 0.13f, 0.25f), FogDensity = 0.012f,
                AmbSky = new Color(0.25f, 0.32f, 0.55f), AmbEq = new Color(0.15f, 0.2f, 0.32f), AmbGround = new Color(0.04f, 0.05f, 0.1f),
                Filter = new Color(0.95f, 0.98f, 1.05f), Exposure = 0.2f, Bloom = 0.9f, Vignette = 0.35f,
            });
        }
    }
}
