using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 5 — Laboratório. Salão branco de azulejos sobre um tanque de ácido verde.
    /// Regra: SÓ A COR DO FRASCO AGUENTA — cada estação tem um frasco gigante; das passarelas coloridas, só a da cor
    /// dele é firme. Desafio próprio: plataformas que se movem sobre o ácido (vai e volta, de lado e para cima).
    /// </summary>
    public static class Fase05Lab
    {
        public const string Scene = "Fase05_Laboratorio";

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho05", Floor = Color.white, Wall = Color.white, Accent = new Color(0.3f, 1f, 0.6f),
                Sky = new Color(0.5f, 0.7f, 0.7f), Equator = new Color(0.5f, 0.6f, 0.6f), Ground = new Color(0.1f, 0.3f, 0.2f),
                Fog = new Color(0.6f, 0.85f, 0.8f), FogDensity = 0.012f, Sun = new Color(0.9f, 1f, 1f), SunIntensity = 1f,
                SunEuler = new Vector3(60f, 20f, 0f), Bloom = 0.9f, Vignette = 0.25f
            };
            var L = new DreamLevel(Scene, theme);
            var tile = L.Tri("Azulejo branco", "pedra", 1.6f, new Color(1.35f, 1.4f, 1.4f), 1f);
            var steel = L.Lit("Aco inox", new Color(0.75f, 0.78f, 0.8f), 0.8f, 1f);
            var acid = L.Lit("Acido", new Color(0.2f, 0.9f, 0.3f), 0.9f, 0f, new Color(0.25f, 1.1f, 0.35f));
            var glass = L.Glass("Vidro do frasco", new Color(0.85f, 0.95f, 1f, 0.25f));
            Color[] colors = { new Color(0.2f, 1f, 0.4f), new Color(0.25f, 0.55f, 1f), new Color(1f, 0.35f, 0.75f) };
            string[] names = { "Verde", "Azul", "Rosa" };
            var paint = new Material[3];
            var liquid = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                paint[i] = L.Lit("Passarela " + names[i], colors[i] * 0.85f, 0.6f, 0.2f, colors[i] * 0.6f);
                liquid[i] = L.Lit("Liquido " + names[i], colors[i], 0.9f, 0f, colors[i] * 1.6f);
            }

            // tanque de ácido em todo o salão
            L.Piece(PrimitiveType.Cube, "Acido", new Vector3(0f, -2.2f, 70f), new Vector3(80f, 0.2f, 200f), acid);
            for (int i = 0; i < 60; i++)
            {
                var b = L.Piece(PrimitiveType.Sphere, "Bolha", new Vector3(L.R(-30f, 30f), -2f, L.R(-10f, 150f)), Vector3.one * L.R(0.2f, 0.6f), acid);
                L.Drift(b, Vector3.up, 0f, L.R(0.1f, 0.35f), L.R(0.8f, 1.6f));
            }
            L.FallZone(-3f);

            // frasco gigante que diz a cor da estação
            void Flask(Vector3 ground, int color)
            {
                L.Solid(PrimitiveType.Cylinder, "Pedestal", ground + Vector3.up * 0.4f, new Vector3(1.2f, 0.4f, 1.2f), steel);
                L.Piece(PrimitiveType.Sphere, "Liquido", ground + Vector3.up * 1.6f, new Vector3(1.4f, 1.1f, 1.4f), liquid[color]);
                L.Piece(PrimitiveType.Sphere, "Frasco", ground + Vector3.up * 1.8f, new Vector3(1.7f, 1.7f, 1.7f), glass);
                L.Piece(PrimitiveType.Cylinder, "Gargalo", ground + Vector3.up * 2.9f, new Vector3(0.5f, 0.5f, 0.5f), glass);
                L.Point(ground + Vector3.up * 2f, colors[color], 3f, 7f);
            }

            // estação (plataforma de azulejo com borda de aço)
            void Station(Vector3 top, Vector2 size)
            {
                var s = L.Floor("Estacao", top, new Vector3(size.x, 0.6f, size.y), tile);
                L.Piece(PrimitiveType.Cube, "Borda", top + new Vector3(0f, 0.02f, -size.y / 2f + 0.06f), new Vector3(size.x, 0.05f, 0.12f), steel);
                L.Piece(PrimitiveType.Cube, "Borda", top + new Vector3(0f, 0.02f, size.y / 2f - 0.06f), new Vector3(size.x, 0.05f, 0.12f), steel);
            }

            // passarela colorida: real ou falsa, mesmo visual
            void Walkway(Vector3 top, Vector2 size, int color, bool real)
            {
                var sz = new Vector3(size.x, 0.25f, size.y);
                var w = real ? L.Floor("Passarela", top, sz, paint[color]) : L.Fake("Passarela", top, sz, paint[color], 0.3f);
                L.Prim(PrimitiveType.Cube, w.transform, "Corrimao", top + new Vector3(-size.x / 2f, 0.5f, 0f), new Vector3(0.05f, 0.05f, size.y), steel);
                L.Prim(PrimitiveType.Cube, w.transform, "Corrimao", top + new Vector3(size.x / 2f, 0.5f, 0f), new Vector3(0.05f, 0.05f, size.y), steel);
            }

            // 0) entrada
            Station(new Vector3(0f, 0f, 0f), new Vector2(10f, 8f));
            L.Spawn(new Vector3(0f, 0f, -2f), 0f);
            L.Sign("SÓ A COR DO FRASCO AGUENTA", new Vector3(0f, 3.4f, 3.6f), 180f, 0.3f, new Color(0.2f, 0.5f, 0.3f));
            Flask(new Vector3(0f, 0f, 2.6f), 0);

            // 1) três passarelas retas; a verde é a certa
            int[] order1 = { 1, 0, 2 };
            for (int i = 0; i < 3; i++) Walkway(new Vector3(-3.2f + i * 3.2f, 0f, 9.25f), new Vector2(1.6f, 11f), order1[i], order1[i] == 0);
            Station(new Vector3(0f, 0f, 17.5f), new Vector2(10f, 6f));
            Flask(new Vector3(-3.5f, 0f, 18.5f), 1);

            // 2) azul: passarelas quebradas em degraus (pulos entre pedaços), cores embaralhadas por linha
            for (int row = 0; row < 5; row++)
            {
                int realCol = new[] { 1, 0, 1, 2, 1 }[row];
                for (int col = 0; col < 3; col++)
                {
                    int color = (col + row) % 3 == 1 ? 1 : (col + row) % 3;
                    if (col == realCol) color = 1;
                    else if (color == 1) color = 2;
                    Walkway(new Vector3(-3.2f + col * 3.2f, 0.3f * row, 23.2f + row * 3.4f), new Vector2(2.2f, 2.2f), color, col == realCol);
                }
            }
            Station(new Vector3(0f, 1.5f, 42f), new Vector2(10f, 6f));
            L.Sign("O LABORATÓRIO SE MEXE", new Vector3(0f, 4.8f, 44.6f), 180f, 0.28f, new Color(0.2f, 0.5f, 0.3f));

            // 3) plataformas que se movem: de lado, para a frente, para cima
            L.Moving("Plataforma movel", new Vector3(-4f, 1.5f, 47.5f), new Vector3(2.6f, 0.3f, 2.6f), steel, new Vector3(8f, 0f, 0f), 6f, 0f);
            L.Moving("Plataforma movel", new Vector3(4f, 1.5f, 51f), new Vector3(2.6f, 0.3f, 2.6f), steel, new Vector3(0f, 0f, 6f), 5f, 1.5f);
            L.Floor("Ilha", new Vector3(4f, 1.5f, 60f), new Vector3(3f, 0.6f, 3f), tile);
            L.Moving("Elevador", new Vector3(1f, 1.5f, 60f), new Vector3(2.4f, 0.3f, 2.4f), steel, new Vector3(0f, 3f, 0f), 5f, 0f);
            L.Floor("Ilha alta", new Vector3(-2.2f, 4.5f, 60f), new Vector3(3f, 0.6f, 3f), tile);
            L.Moving("Plataforma movel", new Vector3(-2.2f, 4.5f, 63.5f), new Vector3(2.6f, 0.3f, 2.6f), steel, new Vector3(0f, 0f, 7f), 6f, 0f);
            Station(new Vector3(0f, 4.5f, 76f), new Vector2(10f, 6f));
            Flask(new Vector3(3.5f, 4.5f, 77f), 2);

            // 4) rosa: tabuleiro de ladrilhos coloridos (6 x 7), só o caminho rosa é firme
            string[] grid =
            {
                "..#...",
                "..##..",
                "...#..",
                ".###..",
                ".#....",
                ".####.",
                "....#.",
            };
            for (int r = 0; r < grid.Length; r++)
                for (int c = 0; c < 6; c++)
                {
                    bool real = grid[r][c] == '#';
                    int color = real ? 2 : (r * 7 + c * 3) % 2;
                    Vector3 top = new Vector3(-5f + c * 2f, 4.5f, 80f + r * 2f);
                    var t = real ? L.Floor("Ladrilho", top, new Vector3(1.95f, 0.3f, 1.95f), paint[color])
                                 : L.Fake("Ladrilho", top, new Vector3(1.95f, 0.3f, 1.95f), paint[color], 0.25f);
                }
            // tentação: ladrilhos verdes e azuis formam uma linha reta até a saída — falsos
            Station(new Vector3(0f, 4.5f, 95f), new Vector2(10f, 4f));

            // 5) elevador final até a porta
            L.Moving("Elevador final", new Vector3(3f, 4.5f, 99.5f), new Vector3(2.6f, 0.3f, 2.6f), steel, new Vector3(0f, 4f, 0f), 5f, 0f);
            L.Floor("Patamar da saida", new Vector3(0f, 8.5f, 103f), new Vector3(6f, 0.6f, 4f), tile);
            L.Goal(new Vector3(0f, 8.5f, 104f), 0f);

            // cenário: tanques de vidro com líquidos, canos, tubos de ensaio gigantes nas laterais
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * L.R(12f, 22f), -2f, L.R(0f, 110f));
                int c = L.RI(0, 3);
                L.Piece(PrimitiveType.Cylinder, "Tanque", p + Vector3.up * 6f, new Vector3(3f, 8f, 3f), glass);
                var liq = L.Piece(PrimitiveType.Cylinder, "Liquido do tanque", p + Vector3.up * 4f, new Vector3(2.7f, 6f, 2.7f), liquid[c]);
                L.Piece(PrimitiveType.Cylinder, "Tampa", p + Vector3.up * 14.1f, new Vector3(3.3f, 0.2f, 3.3f), steel);
                L.Piece(PrimitiveType.Cylinder, "Cano", p + new Vector3(-side * 3f, 12f, 0f), new Vector3(0.4f, 3f, 0.4f), steel, new Vector3(0, 0, 90));
            }
            for (int i = 0; i < 6; i++)
            {
                var helix = new Vector3((i % 2 == 0 ? -1 : 1) * 30f, 0f, 15f + i * 18f);
                for (int k = 0; k < 24; k++)
                {
                    float a = k * 30f * Mathf.Deg2Rad;
                    L.Piece(PrimitiveType.Sphere, "DNA", helix + new Vector3(Mathf.Cos(a) * 1.5f, k * 0.8f, Mathf.Sin(a) * 1.5f), Vector3.one * 0.5f, liquid[0]);
                    L.Piece(PrimitiveType.Sphere, "DNA", helix + new Vector3(-Mathf.Cos(a) * 1.5f, k * 0.8f, -Mathf.Sin(a) * 1.5f), Vector3.one * 0.5f, liquid[2]);
                }
            }

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.55f, 0.8f, 0.8f), Horizon = new Color(0.85f, 1f, 0.95f), Bottom = new Color(0.1f, 0.4f, 0.2f),
                Clouds = new Color(1f, 1f, 1f, 0.3f), SunColor = new Color(0.9f, 1f, 1f), SunGlow = 0.6f,
                Fog = new Color(0.7f, 0.92f, 0.85f), FogDensity = 0.01f,
                AmbSky = new Color(0.8f, 0.9f, 0.9f), AmbEq = new Color(0.6f, 0.75f, 0.7f), AmbGround = new Color(0.2f, 0.45f, 0.3f),
                Filter = new Color(0.98f, 1.02f, 1f), Exposure = 0.1f, Bloom = 0.9f, Vignette = 0.25f,
            });
        }
    }
}
