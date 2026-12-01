using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 3 — Corredor das Luzes. Salão de mármore negro suspenso no escuro.
    /// Regra: ONDE HÁ LUZ, HÁ CHÃO — só os ladrilhos com um feixe de luz em cima são de verdade; os escuros cedem.
    /// 1) três fileiras para aprender a regra; 2) labirinto escuro de ladrilhos; 3) ponte das luzes que piscam
    /// (o ladrilho some quando a luz apaga, em onda); 4) a armadilha: uma ponte larga e reta até a porta, toda
    /// escura (falsa), enquanto o caminho certo sobe por pilares iluminados pela direita.
    /// </summary>
    public static class Fase03Luzes
    {
        public const string Scene = "Fase03_CorredorDasLuzes";
        static readonly Color Warm = new Color(1f, 0.82f, 0.55f);

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho03", Floor = new Color(0.1f, 0.1f, 0.12f), Wall = new Color(0.1f, 0.1f, 0.12f), Accent = Warm,
                Sky = new Color(0.01f, 0.01f, 0.02f), Equator = new Color(0.01f, 0.01f, 0.02f), Ground = Color.black,
                Fog = Color.black, FogDensity = 0.04f, Sun = new Color(0.4f, 0.45f, 0.6f), SunIntensity = 0.03f,
                Bloom = 1f, Vignette = 0.45f, Saturation = 0f, PostExposure = 0.2f
            };
            var L = new DreamLevel(Scene, theme);
            var marble = L.Tri("Marmore negro", "pedra", 0.55f, new Color(0.42f, 0.4f, 0.44f), 1f);
            var gold = L.Lit("Ouro", new Color(0.75f, 0.58f, 0.25f), 0.7f, 1f);
            var bulb = L.Lit("Lampada", new Color(1f, 0.9f, 0.7f), 0.2f, 0f, new Color(4f, 3f, 1.8f));
            var wire = L.Lit("Fio", new Color(0.05f, 0.05f, 0.05f), 0.3f, 0.8f);

            // um ladrilho: piso + filete dourado (iguais no verdadeiro e no falso); o verdadeiro ganha a lâmpada
            GameObject Tile(Vector3 top, bool real, float lift = 0f, bool lamp = true)
            {
                var size = new Vector3(2f, 0.4f, 2f);
                var t = real ? L.Floor("Ladrilho", top, size, marble) : L.Fake("Ladrilho", top, size, marble, 0.25f);
                L.Prim(PrimitiveType.Cube, t.transform, "Filete", top + Vector3.up * 0.005f, new Vector3(1.6f, 0.01f, 0.06f), gold);
                L.Prim(PrimitiveType.Cube, t.transform, "Filete", top + Vector3.up * 0.005f, new Vector3(0.06f, 0.01f, 1.6f), gold);
                if (real && lamp) Lamp(top, t.transform);
                return t;
            }

            void Lamp(Vector3 top, Transform parent)
            {
                Vector3 b = top + Vector3.up * 3.1f;
                L.Prim(PrimitiveType.Cylinder, parent, "Fio", b + Vector3.up * 2.5f, new Vector3(0.02f, 2.4f, 0.02f), wire);
                L.Prim(PrimitiveType.Sphere, parent, "Lampada", b, Vector3.one * 0.22f, bulb);
                L.Spot(b - Vector3.up * 0.15f, Warm, 28f, 5.5f, 46f, parent);
            }

            // 0) entrada
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 0; z++)
                    Tile(new Vector3(x * 2f, 0f, z * 2f), true, 0f, x == 0);
            L.Spawn(new Vector3(0f, 0f, -1.6f), 0f);
            L.Sign("ONDE HÁ LUZ, HÁ CHÃO", new Vector3(0f, 2.6f, 3.2f), 180f, 0.32f, Warm);

            // 1) aprender: três fileiras, uma luz por fileira
            string[] learn = { ".#.", "##.", "#..", "##.", ".##", "..#", ".##", ".#." };
            float z0 = 2f;
            for (int r = 0; r < learn.Length; r++)
                for (int c = 0; c < 3; c++)
                    Tile(new Vector3((c - 1) * 2f, 0f, z0 + r * 2f), learn[r][c] == '#');
            // 2) labirinto escuro (5 colunas): # = luz, . = falso, espaço = vazio
            string[] maze =
            {
                "  #  ",
                " .#. ",
                ".##..",
                ".#...",
                ".###.",
                "...#.",
                "..##.",
                "..#..",
                ".##..",
                ".#...",
                ".####",
                "....#",
                "...##",
                "...#.",
                "  ##.",
                "  #  ",
            };
            float zm = z0 + learn.Length * 2f;
            for (int r = 0; r < maze.Length; r++)
                for (int c = 0; c < 5; c++)
                {
                    char k = maze[r][c];
                    if (k == ' ') continue;
                    Tile(new Vector3((c - 2) * 2f, 0f, zm + r * 2f), k == '#');
                }
            float zEnd = zm + maze.Length * 2f;

            // descanso
            for (int x = -1; x <= 1; x++) Tile(new Vector3(x * 2f, 0f, zEnd), true, 0f, x == 0);
            L.Sign("A LUZ TAMBÉM CANSA", new Vector3(0f, 2.6f, zEnd + 1.2f), 180f, 0.26f, Warm);

            // 3) ponte das luzes que piscam: trechos de 3 ladrilhos acendem juntos; ilhas fixas entre eles
            float zb = zEnd + 2f;
            for (int i = 0; i < 10; i++)
            {
                Vector3 top = new Vector3(0f, 0f, zb + i * 2f);
                Tile(top + Vector3.left * 2f, false);
                Tile(top + Vector3.right * 2f, false);
                if (i % 4 == 3) { Tile(top, true); continue; }
                int group = i / 4;
                var t = L.Blink("Ladrilho que pisca", top, new Vector3(2f, 0.4f, 2f), marble, 3f, 1.6f, group * 1.7f);
                L.Prim(PrimitiveType.Cube, t.transform, "Filete", top + Vector3.up * 0.005f, new Vector3(1.6f, 0.01f, 0.06f), gold);
                Lamp(top, t.transform);
            }
            float zc = zb + 20f;
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z <= 1; z++)
                    Tile(new Vector3(x * 2f, 0f, zc + z * 2f), true, 0f, x == 0 && z == 0);

            // 4) a porta à vista no fim de uma ponte larga e escura (falsa) — o certo sobe pelos pilares da direita
            float zGoal = zc + 26f;
            for (int z = 0; z < 11; z++)
                for (int x = -1; x <= 0; x++)
                    Tile(new Vector3(x * 2f, 0f, zc + 4f + z * 2f), false);
            Vector3[] pillars =
            {
                new Vector3(4.2f, 0.5f, zc + 3.5f), new Vector3(6.6f, 1.1f, zc + 5.8f), new Vector3(6.8f, 1.8f, zc + 8.6f),
                new Vector3(8.8f, 2.4f, zc + 10.8f), new Vector3(8.6f, 2.9f, zc + 13.8f), new Vector3(6.4f, 3.3f, zc + 16f),
                new Vector3(6.2f, 3.0f, zc + 18.9f), new Vector3(4.0f, 2.4f, zc + 21f), new Vector3(2.2f, 1.6f, zc + 22.8f),
            };
            foreach (var p in pillars)
            {
                var col = L.Floor("Pilar iluminado", p, new Vector3(1.8f, p.y + 12f, 1.8f), marble);
                L.Prim(PrimitiveType.Cube, col.transform, "Capitel", p + Vector3.down * 0.15f, new Vector3(2f, 0.3f, 2f), gold);
                Lamp(p, col.transform);
            }
            // armadilha extra: um pilar escuro "atalho" no meio do caminho
            L.Fake("Pilar escuro", new Vector3(8.8f, 3.3f, zc + 16.4f), new Vector3(1.8f, 15f, 1.8f), marble, 0.3f);
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z <= 1; z++)
                    Tile(new Vector3(x * 2f, 0.8f, zGoal + z * 2f), true, 0f, x == 0 && z == 0);
            // degrau de chegada vindo do último pilar
            Tile(new Vector3(1.6f, 1.2f, zGoal - 2.2f), true);
            L.Goal(new Vector3(0f, 0.8f, zGoal + 2.4f), 0f);

            // cenário: colunatas ao longe, candelabros flutuando, poeira dourada
            var dark = L.Lit("Coluna distante", new Color(0.05f, 0.05f, 0.06f), 0.5f);
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * L.R(16f, 30f), -20f, L.R(-10f, zGoal + 20f));
                L.Piece(PrimitiveType.Cylinder, "Coluna", p + Vector3.up * 20f, new Vector3(2.4f, 26f, 2.4f), dark);
                L.Piece(PrimitiveType.Cube, "Capitel", p + Vector3.up * 46f, new Vector3(3.4f, 0.8f, 3.4f), gold);
            }
            var candle = L.Lit("Vela distante", new Color(1f, 0.8f, 0.5f), 0f, 0f, new Color(3f, 1.8f, 0.6f));
            for (int i = 0; i < 40; i++)
            {
                var c = L.Piece(PrimitiveType.Sphere, "Chama", new Vector3(L.R(-30f, 30f), L.R(6f, 22f), L.R(-10f, zGoal + 20f)), new Vector3(0.12f, 0.22f, 0.12f), candle);
                if (Mathf.Abs(c.transform.position.x) < 12f) c.transform.position += Vector3.up * 8f;
                L.Drift(c, Vector3.up, 0f, L.R(0.2f, 0.6f), L.R(0.3f, 0.7f));
            }
            L.FallZone(-14f);

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.01f, 0.01f, 0.025f), Horizon = new Color(0.03f, 0.025f, 0.05f), Bottom = Color.black, Stars = 0.7f,
                Fog = new Color(0.005f, 0.005f, 0.01f), FogDensity = 0.035f,
                AmbSky = new Color(0.03f, 0.03f, 0.05f), AmbEq = new Color(0.02f, 0.02f, 0.03f), AmbGround = Color.black,
                Filter = new Color(1.02f, 0.98f, 0.94f), Exposure = 0.3f, Bloom = 1.1f, Vignette = 0.45f,
            });
        }
    }
}
