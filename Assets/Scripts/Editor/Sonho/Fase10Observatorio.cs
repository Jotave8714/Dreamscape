using System.Collections.Generic;
using Dreamscape.Dream;
using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 10 — Observatório dos Sonhos. Espaço, gravidade baixa, o último trecho antes de acordar.
    /// Regra: LEMBRE DO CAMINHO DAS ESTRELAS — ao pisar no pedestal, estrelas acendem uma a uma sobre os asteroides
    /// certos e somem; os outros asteroides cedem. Desafio próprio: gravidade baixa (pulos longos entre planetas)
    /// e um final que junta as regras anteriores: ponte de ladrilhos com luz (fase 3) até a porta ACORDAR.
    /// </summary>
    public static class Fase10Observatorio
    {
        public const string Scene = "Fase10_ObservatorioDosSonhos";

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho10", Floor = Color.gray, Wall = Color.gray, Accent = new Color(0.8f, 0.6f, 1f),
                Sky = new Color(0.05f, 0.02f, 0.12f), Equator = new Color(0.1f, 0.06f, 0.2f), Ground = new Color(0.02f, 0.01f, 0.05f),
                Fog = new Color(0.08f, 0.04f, 0.16f), FogDensity = 0.008f, Sun = new Color(0.85f, 0.8f, 1f), SunIntensity = 1f,
                SunEuler = new Vector3(50f, 30f, 0f), Bloom = 1f, Vignette = 0.3f
            };
            var L = new DreamLevel(Scene, theme);
            var rock = L.Tri("Asteroide", "pedra", 0.7f, new Color(0.75f, 0.7f, 0.8f), 1f);
            var metal = L.Lit("Metal do observatorio", new Color(0.55f, 0.58f, 0.7f), 0.7f, 1f);
            var star = L.Lit("Estrela guia", new Color(1f, 0.95f, 0.7f), 0f, 0f, new Color(5f, 4.4f, 2.4f));
            var pedestalTop = L.Lit("Pedestal", new Color(0.6f, 0.5f, 1f), 0.5f, 0f, new Color(0.6f, 0.4f, 1.4f));
            var bulb = L.Lit("Lampada", new Color(1f, 0.9f, 0.7f), 0.2f, 0f, new Color(4f, 3f, 1.8f));
            var marble = L.Tri("Marmore", "pedra", 0.55f, new Color(0.45f, 0.42f, 0.5f), 1f);
            var glowFloor = L.Lit("Chao certo brilhando", new Color(1f, 0.85f, 0.4f), 0.6f, 0f, new Color(3.2f, 2.4f, 0.9f));

            L.Piece(PrimitiveType.Cube, "Gravidade da fase", new Vector3(0f, -40f, 0f), Vector3.one * 0.1f, metal).AddComponent<SceneGravity>().Configure(0.6f);

            // 0) cúpula do observatório
            L.Disc("Plataforma do observatorio", new Vector3(0f, 0f, 0f), 6f, 1f, metal);
            L.Spawn(new Vector3(0f, 0f, -3.5f), 0f);
            L.Piece(PrimitiveType.Cylinder, "Telescopio", new Vector3(-3.5f, 2.2f, -1f), new Vector3(0.8f, 2.2f, 0.8f), metal, new Vector3(-35f, 20f, 0f));
            L.Sign("LEMBRE DO CAMINHO DAS ESTRELAS", new Vector3(0f, 3.2f, 4.5f), 180f, 0.3f, new Color(0.9f, 0.85f, 1f));
            L.Sign("(pise no pedestal para ver de novo)", new Vector3(0f, 2.7f, 4.5f), 180f, 0.16f, new Color(0.8f, 0.75f, 1f));

            // campo de asteroides com caminho de memória
            float Field(Vector3 origin, string[] grid, Vector3 pedestal, float step, float hold)
            {
                var marks = new List<GameObject>();
                var order = new List<Vector2Int>();
                for (int r = 0; r < grid.Length; r++)
                    for (int c = 0; c < grid[r].Length; c++)
                    {
                        char k = grid[r][c];
                        if (k == ' ') continue;
                        Vector3 top = origin + new Vector3((c - (grid[r].Length - 1) / 2f) * 3f, 0f, r * 3f);
                        bool real = k != '.';
                        L.Disc("Asteroide", top, 1.15f, 0.8f, rock, !real, 0.25f);
                        if (real) order.Add(new Vector2Int(c, r));
                    }
                // marcas na ordem do caminho (linha por linha)
                foreach (var cell in order)
                {
                    Vector3 top = origin + new Vector3((cell.x - (grid[cell.y].Length - 1) / 2f) * 3f, 0f, cell.y * 3f);
                    // a marca acende a estrela, o chão do asteroide certo brilha e uma luz pinta a pedra
                    var m = new GameObject("Marca do caminho");
                    m.transform.SetParent(L.Deco, false);
                    m.transform.position = top;
                    L.Prim(PrimitiveType.Sphere, m.transform, "Estrela", top + Vector3.up * 1.4f, Vector3.one * 0.5f, star);
                    L.Prim(PrimitiveType.Cylinder, m.transform, "Chao brilhando", top + Vector3.up * 0.02f, new Vector3(2.1f, 0.02f, 2.1f), glowFloor);
                    L.Point(top + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.45f), 6f, 4f, m.transform);
                    marks.Add(m);
                }
                var trig = L.Solid(PrimitiveType.Cylinder, "Pedestal", pedestal + Vector3.up * 0.3f, new Vector3(1.2f, 0.3f, 1.2f), pedestalTop);
                Object.DestroyImmediate(trig.GetComponent<Collider>());
                var box = new GameObject("Gatilho da memoria", typeof(BoxCollider)).GetComponent<BoxCollider>();
                box.transform.SetParent(L.Deco, false);
                box.transform.position = pedestal + Vector3.up * 1f;
                box.size = new Vector3(1.6f, 2f, 1.6f);
                box.isTrigger = true;
                box.gameObject.AddComponent<MemoryReveal>().Configure(marks.ToArray(), step, hold);
                return origin.z + grid.Length * 3f;
            }

            string[] g1 =
            {
                "..#..",
                ".##..",
                ".#...",
                ".###.",
                "...#.",
                "..##.",
                "..#..",
            };
            float z1 = Field(new Vector3(0f, 0f, 8f), g1, new Vector3(2.5f, 0f, 2.5f), 0.4f, 2.5f);

            // planetas: pulos longos com a gravidade baixa
            L.Disc("Lua de descanso", new Vector3(0f, 0f, z1 + 2f), 3f, 1f, rock);
            Color[] tints = { new Color(0.9f, 0.55f, 0.35f), new Color(0.5f, 0.65f, 1f), new Color(0.85f, 0.5f, 0.9f), new Color(0.4f, 0.85f, 0.8f) };
            Vector3[] planets = { new Vector3(4f, 1.2f, z1 + 8.5f), new Vector3(-1f, 2.4f, z1 + 14f), new Vector3(3.5f, 3.6f, z1 + 19.5f), new Vector3(-1.5f, 4.8f, z1 + 25f) };
            for (int i = 0; i < planets.Length; i++)
            {
                var mat = L.Lit("Planeta " + i, tints[i], 0.3f, 0f, tints[i] * 0.25f);
                L.Disc("Planeta", planets[i], 2f, 0.6f, mat);
                L.Piece(PrimitiveType.Sphere, "Corpo do planeta", planets[i] + Vector3.down * 2f, Vector3.one * 4f, mat);
            }
            float z2 = z1 + 30f;
            L.Disc("Estação", new Vector3(0f, 6f, z2), 3.5f, 1f, metal);

            // segundo campo: mais longo, estrelas mais rápidas
            string[] g2 =
            {
                "...#..",
                "..##..",
                "..#...",
                "..####",
                ".....#",
                "...###",
                "...#..",
                ".###..",
                ".#....",
            };
            float z3 = Field(new Vector3(0f, 6f, z2 + 5f), g2, new Vector3(-2f, 6f, z2 + 1.5f), 0.32f, 2f);

            // final: ponte de ladrilhos — só os iluminados existem (como na fase 3)
            L.Disc("Patamar", new Vector3(0f, 6f, z3 + 2f), 2.5f, 1f, metal);
            string[] bridge = { ".#.", "##.", "#..", "##.", ".##", "..#", ".##", ".#." };
            for (int r = 0; r < bridge.Length; r++)
                for (int c = 0; c < 3; c++)
                {
                    Vector3 top = new Vector3((c - 1) * 2f, 6f, z3 + 5.5f + r * 2f);
                    bool real = bridge[r][c] == '#';
                    var t = real ? L.Floor("Ladrilho", top, new Vector3(2f, 0.4f, 2f), marble) : L.Fake("Ladrilho", top, new Vector3(2f, 0.4f, 2f), marble, 0.25f);
                    if (real)
                    {
                        L.Prim(PrimitiveType.Sphere, t.transform, "Lampada", top + Vector3.up * 3f, Vector3.one * 0.22f, bulb);
                        L.Spot(top + Vector3.up * 2.85f, new Color(1f, 0.85f, 0.6f), 28f, 5.5f, 46f, t.transform);
                    }
                }
            float zEnd = z3 + 5.5f + bridge.Length * 2f + 1.5f;
            EpicPortal(L, new Vector3(0f, 6f, zEnd + 2f));
            L.FallZone(-20f);

            // planetas gigantes e anéis ao longe
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3((i % 2 == 0 ? -1 : 1) * L.R(40f, 90f), L.R(-10f, 50f), L.R(0f, zEnd + 40f));
                float r = L.R(6f, 18f);
                var mat = L.Lit("Planeta distante " + (i % 4), tints[i % 4], 0.3f, 0f, tints[i % 4] * 0.35f);
                var body = L.Piece(PrimitiveType.Sphere, "Planeta distante", p, Vector3.one * r * 2f, mat);
                if (i % 2 == 0) L.Piece(PrimitiveType.Cylinder, "Anel", p, new Vector3(r * 3.4f, 0.05f, r * 3.4f), L.Glass("Anel", new Color(0.9f, 0.85f, 1f, 0.25f)), new Vector3(L.R(-25f, 25f), 0f, L.R(-25f, 25f)));
                L.Drift(body, Vector3.up, L.R(3f, 8f), 0f, 0f);
            }

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.01f, 0f, 0.05f), Horizon = new Color(0.15f, 0.05f, 0.3f), Bottom = new Color(0.02f, 0f, 0.05f), Stars = 1.5f,
                Nebula = new Color(0.9f, 0.35f, 0.85f, 0.7f),
                Fog = new Color(0.08f, 0.03f, 0.15f), FogDensity = 0.006f,
                AmbSky = new Color(0.3f, 0.25f, 0.5f), AmbEq = new Color(0.2f, 0.15f, 0.35f), AmbGround = new Color(0.04f, 0.02f, 0.08f),
                Filter = new Color(0.98f, 0.96f, 1.05f), Exposure = 0.2f, Bloom = 1f, Vignette = 0.3f, Saturation = 10f,
            });
        }
    
        /// <summary>O último portal: plataforma grande, anéis de luz girando, coluna de luz, orbes em volta e o ACORDAR brilhando.</summary>
        static void EpicPortal(DreamLevel L, Vector3 c)
        {
            var stone = L.Lit("Pedra do portal", new Color(0.32f, 0.3f, 0.42f), 0.6f, 0.4f);
            var gold = L.Lit("Ouro do portal", new Color(1f, 0.8f, 0.4f), 0.8f, 1f, new Color(1.6f, 1.1f, 0.4f));
            var ringA = L.Lit("Anel do despertar", new Color(0.7f, 0.85f, 1f), 0.8f, 0f, new Color(1.2f, 2.4f, 4.5f));
            var ringB = L.Lit("Anel do despertar 2", new Color(1f, 0.7f, 1f), 0.8f, 0f, new Color(3.6f, 1.4f, 3.8f));
            var beam = L.Glass("Coluna de luz", new Color(0.75f, 0.85f, 1f, 0.12f));
            var orb = L.Lit("Orbe", new Color(1f, 0.95f, 0.8f), 0f, 0f, new Color(5f, 4.4f, 3f));

            // plataforma em degraus, com um anel dourado no chão
            L.Disc("Portal do despertar", c, 5.5f, 1.2f, stone);
            L.Disc("Degrau do portal", c + new Vector3(0f, 0.4f, 1.2f), 3.4f, 0.4f, stone);
            L.Piece(PrimitiveType.Cylinder, "Circulo dourado", c + new Vector3(0f, 0.03f, 0f), new Vector3(10.6f, 0.02f, 10.6f), gold);
            L.Piece(PrimitiveType.Cylinder, "Circulo escuro", c + new Vector3(0f, 0.04f, 0f), new Vector3(10f, 0.02f, 10f), stone);
            Vector3 door = c + new Vector3(0f, 0.4f, 1.2f);
            var goal = L.Kit.Goal(door, 0f);
            goal.transform.localScale = Vector3.one * 1.5f;

            // dois anéis grandes em pé girando em sentidos opostos em volta da porta
            Vector3 mid = door + Vector3.up * 2.4f;
            for (int i = 0; i < 2; i++)
            {
                var pivot = new GameObject("Anel girando " + i);
                pivot.transform.SetParent(L.Deco, false);
                pivot.transform.position = mid;
                pivot.transform.rotation = Quaternion.Euler(90f, 0f, i * 35f);
                var mat = i == 0 ? ringA : ringB;
                float rad = i == 0 ? 3.6f : 4.3f;
                for (int k = 0; k < 28; k++)
                {
                    float a = k * Mathf.PI * 2f / 28f;
                    Vector3 local = new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                    var seg = L.Prim(PrimitiveType.Cube, pivot.transform, "Segmento", pivot.transform.TransformPoint(local), new Vector3(0.18f, 0.18f, 0.9f), mat);
                    seg.transform.rotation = pivot.transform.rotation * Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                }
                L.Drift(pivot, Vector3.up, i == 0 ? 25f : -18f, 0f, 0f);
            }

            // coluna de luz até o céu
            L.Piece(PrimitiveType.Cylinder, "Coluna de luz", door + Vector3.up * 30f, new Vector3(2.6f, 30f, 2.6f), beam);
            L.Piece(PrimitiveType.Cylinder, "Coluna de luz interna", door + Vector3.up * 30f, new Vector3(1.2f, 30f, 1.2f), beam);

            // orbes girando em volta e pilares com chama
            var orbit = new GameObject("Orbes");
            orbit.transform.SetParent(L.Deco, false);
            orbit.transform.position = mid;
            for (int k = 0; k < 10; k++)
            {
                float a = k * Mathf.PI * 2f / 10f;
                L.Prim(PrimitiveType.Sphere, orbit.transform, "Orbe", mid + new Vector3(Mathf.Cos(a) * 5.2f, Mathf.Sin(a * 2f) * 1.2f, Mathf.Sin(a) * 5.2f), Vector3.one * 0.35f, orb);
            }
            L.Drift(orbit, Vector3.up, 30f, 0.4f, 1.2f);
            for (int k = 0; k < 4; k++)
            {
                float x = k < 2 ? -4.2f : 4.2f, z = k % 2 == 0 ? -2.5f : 2.5f;
                Vector3 p = c + new Vector3(x, 0f, z);
                L.Piece(PrimitiveType.Cylinder, "Pilar", p + Vector3.up * 1.6f, new Vector3(0.7f, 1.6f, 0.7f), stone);
                L.Piece(PrimitiveType.Sphere, "Chama", p + Vector3.up * 3.5f, Vector3.one * 0.6f, k % 2 == 0 ? ringA : ringB);
                L.Point(p + Vector3.up * 3.5f, k % 2 == 0 ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.6f, 1f), 8f, 8f);
            }
            L.Point(mid, new Color(0.8f, 0.85f, 1f), 18f, 14f);
            L.Sign("ACORDAR", door + new Vector3(0f, 6.6f, 0.2f), 180f, 0.8f, new Color(1f, 0.92f, 0.65f));
        }
}
}
