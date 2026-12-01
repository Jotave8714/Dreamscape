using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 4 — Bloco de Aulas. Corredores de um bloco da UNIFOR sonhado, com a Moema correndo atrás.
    /// Regra: a ordem das salas está no quadro da entrada. Cada corredor termina em três portas numeradas; só a
    /// porta do próximo número leva adiante — atrás das outras o piso parece igual mas cede.
    /// Cada corredor tem um obstáculo diferente: carteiras, piso quebrado, serra do zelador, armários.
    /// </summary>
    public static class Fase04Aulas
    {
        public const string Scene = "Fase04_BlocoDeAulas";
        static readonly int[] Order = { 3, 8, 1, 6, 4 };
        static readonly int[][] Doors = { new[] { 5, 3, 9 }, new[] { 8, 2, 7 }, new[] { 4, 6, 1 }, new[] { 6, 1, 3 }, new[] { 2, 9, 4 } };

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho04", Floor = Color.gray, Wall = Color.gray, Accent = new Color(0.3f, 0.6f, 1f),
                Sky = new Color(0.5f, 0.6f, 0.8f), Equator = new Color(0.45f, 0.45f, 0.45f), Ground = new Color(0.2f, 0.2f, 0.2f),
                Fog = new Color(0.8f, 0.78f, 0.72f), FogDensity = 0.01f, Sun = new Color(1f, 0.92f, 0.8f), SunIntensity = 1.2f,
                SunEuler = new Vector3(40f, 30f, 0f), Bloom = 0.5f, Vignette = 0.25f, PostExposure = 0.1f
            };
            var L = new DreamLevel(Scene, theme);
            var floor = L.Tri("Piso da escola", "calcada", 0.9f, new Color(0.85f, 0.85f, 0.82f), 1f);
            var wall = L.Tri("Parede da escola", "reboco", 0.6f, new Color(1f, 0.97f, 0.88f), 1f);
            var band = L.Lit("Faixa azul", new Color(0.08f, 0.3f, 0.7f), 0.4f);
            var locker = L.Lit("Armario", new Color(0.15f, 0.4f, 0.75f), 0.5f, 0.6f);
            var board = L.Lit("Quadro verde", new Color(0.08f, 0.22f, 0.14f), 0.2f);
            var wood = L.Tri("Madeira da carteira", "madeira", 1.2f, new Color(0.9f, 0.7f, 0.5f), 1f);
            var steel = L.Lit("Aco da carteira", new Color(0.3f, 0.3f, 0.32f), 0.5f, 0.9f);
            var panel = L.Lit("Luminaria fluorescente", new Color(1f, 1f, 1f), 0.2f, 0f, new Color(2.2f, 2.2f, 2.1f));
            var window = L.Lit("Janela", new Color(0.6f, 0.8f, 1f), 0.9f, 0f, new Color(0.7f, 0.9f, 1.2f));
            var ceiling = L.Lit("Forro", new Color(0.92f, 0.92f, 0.9f), 0.2f);
            var chalk = new Color(0.95f, 0.95f, 0.9f);

            const float W = 6f, H = 4f, HallLen = 12f, Pass = 6f;
            float z = 0f;
            L.Spawn(new Vector3(0f, 0f, 1.2f), 0f);
            // a Moema entra sozinha em toda fase (MoemaSpawner, do Lucas)

            for (int h = 0; h < Order.Length; h++)
            {
                float z0 = z, z1 = z + HallLen;
                // corredor: piso, paredes, forro, faixa azul, janelas, luzes
                if (h == 2)
                {
                    // piso quebrado: ilhas de piso sobre o vão (pulos de 1,6 m)
                    for (int k = 0; k < 5; k++)
                        L.Floor("Piso quebrado", new Vector3((k % 2 == 0 ? -1.5f : 1.5f), 0f, z0 + 1.2f + k * 2.4f), new Vector3(3.6f, 0.5f, 1.2f), floor);
                    L.Floor("Piso", new Vector3(0f, 0f, z0 + 0.5f), new Vector3(W * 2f, 0.5f, 1f), floor);
                    L.Floor("Piso", new Vector3(0f, 0f, z1 - 0.9f), new Vector3(W * 2f, 0.5f, 1.8f), floor);
                }
                else L.Floor("Piso do corredor", new Vector3(0f, 0f, (z0 + z1) / 2f), new Vector3(W * 2f, 0.5f, HallLen), floor);
                L.Wall("Parede esquerda", new Vector3(-W, 0f, z0), new Vector3(-W, 0f, z1 + Pass), H, 0.4f, wall);
                L.Wall("Parede direita", new Vector3(W, 0f, z0), new Vector3(W, 0f, z1 + Pass), H, 0.4f, wall);
                L.Piece(PrimitiveType.Cube, "Forro", new Vector3(0f, H + 0.1f, (z0 + z1 + Pass) / 2f), new Vector3(W * 2f + 0.4f, 0.2f, HallLen + Pass), ceiling);
                foreach (float side in new[] { -1f, 1f })
                {
                    L.Piece(PrimitiveType.Cube, "Faixa", new Vector3(side * (W - 0.21f), 0.6f, (z0 + z1) / 2f), new Vector3(0.02f, 1.2f, HallLen), band);
                    for (float wz = z0 + 2f; wz < z1 - 1f; wz += 3.2f)
                        L.Piece(PrimitiveType.Cube, "Janela", new Vector3(side * (W - 0.21f), 2.4f, wz), new Vector3(0.03f, 1.3f, 2.2f), window);
                }
                for (float lz = z0 + 2.5f; lz < z1; lz += 4f)
                {
                    L.Piece(PrimitiveType.Cube, "Luminaria", new Vector3(0f, H - 0.03f, lz), new Vector3(0.6f, 0.05f, 2.4f), panel);
                    L.Point(new Vector3(0f, H - 0.4f, lz), new Color(1f, 0.98f, 0.92f), 1.6f, 8f);
                }

                // quadro com a ordem (só no primeiro corredor) e o número da vez nos outros
                L.Piece(PrimitiveType.Cube, "Quadro", new Vector3(-W + 0.25f, 1.9f, z0 + 4f), new Vector3(0.05f, 1.4f, 3.6f), board);
                string text = h == 0 ? "A ORDEM DAS SALAS\n3  ·  8  ·  1  ·  6  ·  4" : $"CORREDOR {h + 1}\nPRÓXIMA SALA: ?";
                L.Sign(text, new Vector3(-W + 0.3f, 1.95f, z0 + 4f), 90f, 0.22f, chalk);

                // obstáculo do corredor
                switch (h)
                {
                    case 0: // carteiras enfileiradas: zigue-zague
                    case 3:
                        for (int row = 0; row < 3; row++)
                            for (int col = 0; col < 4; col++)
                            {
                                if ((row + col + h) % 3 == 0) continue;
                                Desk(L, new Vector3(-4.5f + col * 3f, 0f, z0 + 5.5f + row * 2.2f), wood, steel);
                            }
                        if (h == 3) L.Kit.Saw("Serra do zelador", new Vector3(-4.5f, 0f, z0 + 10.5f), new Vector3(9f, 0f, 0f), 3.2f);
                        break;
                    case 1: // armários caindo do teto? não: corredor de armários com prensas
                        for (float lz = z0 + 1f; lz < z1 - 1f; lz += 1.1f)
                        {
                            L.Solid(PrimitiveType.Cube, "Armario", new Vector3(-W + 0.6f, 1f, lz), new Vector3(0.8f, 2f, 1f), locker);
                            L.Solid(PrimitiveType.Cube, "Armario", new Vector3(W - 0.6f, 1f, lz), new Vector3(0.8f, 2f, 1f), locker);
                        }
                        // parede com três vãos, cada um sob uma prensa
                        L.Wall("Parede das prensas", new Vector3(-W, 0f, z0 + 6f), new Vector3(-2.8f, 0f, z0 + 6f), H, 0.4f, wall);
                        L.Wall("Parede das prensas", new Vector3(-1.2f, 0f, z0 + 6f), new Vector3(-0.8f, 0f, z0 + 6f), H, 0.4f, wall);
                        L.Wall("Parede das prensas", new Vector3(0.8f, 0f, z0 + 6f), new Vector3(1.2f, 0f, z0 + 6f), H, 0.4f, wall);
                        L.Wall("Parede das prensas", new Vector3(2.8f, 0f, z0 + 6f), new Vector3(W, 0f, z0 + 6f), H, 0.4f, wall);
                        L.Kit.Press("Prensa", new Vector3(-2f, 0f, z0 + 6f), 1.8f, 0.9f, 0f);
                        L.Kit.Press("Prensa", new Vector3(0f, 0f, z0 + 6f), 1.8f, 0.9f, 0.9f);
                        L.Kit.Press("Prensa", new Vector3(2f, 0f, z0 + 6f), 1.8f, 0.9f, 1.8f);
                        break;
                    case 4: // carteiras empilhadas: subir e descer
                        float[] heights = { 0.6f, 1.2f, 1.8f, 1.2f, 0.6f };
                        for (int k = 0; k < heights.Length; k++)
                        {
                            L.Floor("Pilha de carteiras", new Vector3(0f, heights[k], z0 + 2f + k * 2f), new Vector3(W * 2f, heights[k], 1.4f), wood);
                        }
                        break;
                }

                // parede do fim com três portas numeradas
                float zw = z1;
                float[] dx = { -4f, 0f, 4f };
                L.Wall("Parede das portas", new Vector3(-W, 0f, zw), new Vector3(-5f, 0f, zw), H, 0.4f, wall);
                L.Wall("Parede das portas", new Vector3(-3f, 0f, zw), new Vector3(-1f, 0f, zw), H, 0.4f, wall);
                L.Wall("Parede das portas", new Vector3(1f, 0f, zw), new Vector3(3f, 0f, zw), H, 0.4f, wall);
                L.Wall("Parede das portas", new Vector3(5f, 0f, zw), new Vector3(W, 0f, zw), H, 0.4f, wall);
                for (int d = 0; d < 3; d++)
                {
                    float x = dx[d];
                    int number = Doors[h][d];
                    bool right = number == Order[h];
                    L.Solid(PrimitiveType.Cube, "Verga", new Vector3(x, 3.3f, zw), new Vector3(2.2f, 1.4f, 0.4f), wall);
                    L.Piece(PrimitiveType.Cube, "Placa da sala", new Vector3(x, 2.95f, zw - 0.22f), new Vector3(0.9f, 0.5f, 0.04f), band);
                    L.Sign(number.ToString(), new Vector3(x, 2.95f, zw - 0.25f), 180f, 0.4f, Color.white);
                    // passagem: igual nas três; só a certa é sólida
                    Vector3 top = new Vector3(x, 0f, zw + Pass / 2f);
                    Vector3 size = new Vector3(2f, 0.5f, Pass);
                    if (right) L.Floor("Passagem certa", top, size, floor);
                    else L.Fake("Passagem errada", top, size, floor, 0.35f);
                }
                foreach (float x in new[] { -2f, 2f })
                    L.Wall("Divisoria", new Vector3(x, 0f, zw), new Vector3(x, 0f, zw + Pass), H, 0.3f, wall);
                L.Wall("Divisoria", new Vector3(-5f, 0f, zw), new Vector3(-5f, 0f, zw + Pass), H, 0.3f, wall);
                L.Wall("Divisoria", new Vector3(5f, 0f, zw), new Vector3(5f, 0f, zw + Pass), H, 0.3f, wall);
                z = zw + Pass;
            }

            // saída: escada até a porta
            for (int s = 0; s < 6; s++)
                L.Floor("Degrau", new Vector3(0f, 0.4f * (s + 1), z + 0.6f + s * 0.9f), new Vector3(4f, 0.4f * (s + 1), 0.9f), floor);
            float zTop = z + 6f;
            L.Floor("Patamar", new Vector3(0f, 2.4f, zTop + 1f), new Vector3(6f, 2.4f, 3f), floor);
            L.Goal(new Vector3(0f, 2.4f, zTop + 2.2f), 0f);
            L.Sign("SAÍDA", new Vector3(0f, 5.4f, zTop + 2.9f), 180f, 0.4f, new Color(0.3f, 1f, 0.5f));
            L.FallZone(-10f);

            // por fora: o campus visto pelas janelas (prédios brancos e coqueiros ao longe)
            var white = L.Lit("Predio distante", new Color(0.95f, 0.95f, 0.92f), 0.3f);
            var green = L.Lit("Copa distante", new Color(0.25f, 0.5f, 0.2f), 0.2f);
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * L.R(20f, 45f), 0f, L.R(-10f, z + 20f));
                L.Piece(PrimitiveType.Cube, "Predio", p + Vector3.up * 5f, new Vector3(L.R(8f, 16f), 10f, L.R(6f, 12f)), white);
                L.Piece(PrimitiveType.Sphere, "Arvore", p + new Vector3(side * -6f, 6f, 4f), Vector3.one * L.R(3f, 5f), green);
            }

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.3f, 0.5f, 0.85f), Horizon = new Color(1f, 0.85f, 0.65f), Bottom = new Color(0.5f, 0.45f, 0.4f),
                Clouds = new Color(1f, 0.95f, 0.9f, 0.7f), SunColor = new Color(1f, 0.85f, 0.6f), SunGlow = 1.2f, SunDir = new Vector3(0.5f, 0.3f, 0.8f),
                Fog = new Color(0.85f, 0.8f, 0.72f), FogDensity = 0.008f,
                AmbSky = new Color(0.65f, 0.7f, 0.8f), AmbEq = new Color(0.6f, 0.58f, 0.55f), AmbGround = new Color(0.3f, 0.28f, 0.25f),
                Filter = Color.white, Exposure = 0.1f, Bloom = 0.5f, Vignette = 0.25f, Saturation = 5f,
            });
        }

        static void Desk(DreamLevel L, Vector3 ground, Material wood, Material steel)
        {
            L.Solid(PrimitiveType.Cube, "Carteira", ground + new Vector3(0f, 0.75f, 0f), new Vector3(1.2f, 0.06f, 0.7f), wood);
            foreach (var o in new[] { new Vector3(-0.55f, 0, -0.3f), new Vector3(0.55f, 0, -0.3f), new Vector3(-0.55f, 0, 0.3f), new Vector3(0.55f, 0, 0.3f) })
                L.Piece(PrimitiveType.Cube, "Pe", ground + o + Vector3.up * 0.37f, new Vector3(0.04f, 0.74f, 0.04f), steel);
            L.Solid(PrimitiveType.Cube, "Cadeira", ground + new Vector3(0f, 0.45f, -0.6f), new Vector3(0.45f, 0.9f, 0.45f), steel);
        }
    }
}
