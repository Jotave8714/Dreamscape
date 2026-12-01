using System.Collections.Generic;
using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 6 — Jardim das Entrelinhas. Um labirinto de cerca viva de verdade (8 x 10 células), gerado uma vez.
    /// Regra: SIGA AS FLORES AZUIS — em cada encruzilhada do caminho certo há flores azuis do lado da saída certa;
    /// as outras saídas têm flores vermelhas ou amarelas. Becos sem saída custam tempo e alguns têm grama falsa
    /// (buraco) logo na entrada. No fim, um lago: só as vitórias-régias com flor azul aguentam.
    /// </summary>
    public static class Fase06Jardim
    {
        public const string Scene = "Fase06_JardimDasEntrelinhas";
        const int Cols = 8, Rows = 10;
        const float Cell = 4f;

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho06", Floor = Color.green, Wall = Color.green, Accent = new Color(0.3f, 0.5f, 1f),
                Sky = new Color(0.5f, 0.7f, 1f), Equator = new Color(0.5f, 0.6f, 0.45f), Ground = new Color(0.2f, 0.25f, 0.15f),
                Fog = new Color(0.8f, 0.9f, 0.85f), FogDensity = 0.008f, Sun = new Color(1f, 0.95f, 0.8f), SunIntensity = 1.4f,
                SunEuler = new Vector3(55f, 40f, 0f), Bloom = 0.5f, Vignette = 0.2f
            };
            var L = new DreamLevel(Scene, theme);
            var grass = L.Tri("Grama", "grama", 0.6f, new Color(1f, 1.05f, 0.95f), 1f);
            var hedge = L.Tri("Cerca viva", "grama", 1.4f, new Color(0.55f, 0.85f, 0.5f), 1f);
            var stone = L.Tri("Pedra do caminho", "calcada", 0.8f, new Color(1f, 0.98f, 0.92f), 1f);
            var stem = L.Lit("Caule", new Color(0.2f, 0.5f, 0.2f), 0.2f);
            var blue = L.Lit("Flor azul", new Color(0.2f, 0.45f, 1f), 0.3f, 0f, new Color(0.05f, 0.15f, 0.5f));
            var red = L.Lit("Flor vermelha", new Color(1f, 0.25f, 0.25f), 0.3f);
            var yellow = L.Lit("Flor amarela", new Color(1f, 0.85f, 0.2f), 0.3f);
            var water = L.Lit("Agua do lago", new Color(0.2f, 0.5f, 0.6f), 0.95f, 0f, new Color(0.02f, 0.1f, 0.12f));
            var pad = L.Lit("Vitoria regia", new Color(0.3f, 0.65f, 0.25f), 0.4f);
            var bark = L.Lit("Tronco", new Color(0.4f, 0.28f, 0.2f), 0.2f);
            var leaves = L.Lit("Copa", new Color(0.3f, 0.6f, 0.25f), 0.2f);
            var white = L.Lit("Gazebo", new Color(0.95f, 0.95f, 0.92f), 0.4f);

            // labirinto perfeito por busca em profundidade (semente fixa)
            var rnd = new System.Random(7);
            bool[,] east = new bool[Cols, Rows], north = new bool[Cols, Rows], seen = new bool[Cols, Rows];
            var stack = new Stack<Vector2Int>();
            var start = new Vector2Int(3, 0);
            seen[start.x, start.y] = true; stack.Push(start);
            var dirs = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (stack.Count > 0)
            {
                var c = stack.Peek();
                var options = new List<Vector2Int>();
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (n.x >= 0 && n.x < Cols && n.y >= 0 && n.y < Rows && !seen[n.x, n.y]) options.Add(n);
                }
                if (options.Count == 0) { stack.Pop(); continue; }
                var next = options[rnd.Next(options.Count)];
                Open(c, next, east, north);
                seen[next.x, next.y] = true; stack.Push(next);
            }
            var exit = new Vector2Int(4, Rows - 1);

            // caminho certo (BFS)
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>(); queue.Enqueue(start); prev[start] = start;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c == exit) break;
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (n.x < 0 || n.x >= Cols || n.y < 0 || n.y >= Rows || prev.ContainsKey(n) || !Passable(c, n, east, north)) continue;
                    prev[n] = c; queue.Enqueue(n);
                }
            }
            var path = new List<Vector2Int>();
            for (var c = exit; ; c = prev[c]) { path.Add(c); if (c == start) break; }
            path.Reverse();
            var onPath = new HashSet<Vector2Int>(path);

            Vector3 Center(Vector2Int c) => new Vector3((c.x - (Cols - 1) / 2f) * Cell, 0f, 6f + c.y * Cell);

            // pisos: grama; algumas entradas de becos são grama falsa
            var trapCells = new HashSet<Vector2Int>();
            foreach (var c in path)
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (onPath.Contains(n) || n.x < 0 || n.x >= Cols || n.y < 0 || n.y >= Rows || !Passable(c, n, east, north)) continue;
                    if (rnd.NextDouble() < 0.55) trapCells.Add(n);
                }
            for (int x = 0; x < Cols; x++)
                for (int y = 0; y < Rows; y++)
                {
                    var c = new Vector2Int(x, y);
                    var size = new Vector3(Cell, 0.5f, Cell);
                    if (trapCells.Contains(c)) L.Fake("Grama", Center(c), size, grass, 0.3f);
                    else L.Floor("Grama", Center(c), size, grass);
                }
            // entrada
            L.Floor("Entrada", new Vector3(Center(start).x, 0f, 1.5f), new Vector3(8f, 0.5f, 5f), stone);
            L.Spawn(new Vector3(Center(start).x, 0f, 0.6f), 0f);
            L.Sign("SIGA AS FLORES AZUIS", new Vector3(Center(start).x, 3.6f, 3.6f), 180f, 0.32f, new Color(0.2f, 0.35f, 0.9f));

            // cercas vivas
            float h = 3f, t = 0.7f;
            float x0 = Center(new Vector2Int(0, 0)).x - Cell / 2f, z0 = 6f - Cell / 2f;
            for (int x = 0; x < Cols; x++)
                for (int y = 0; y < Rows; y++)
                {
                    var c = Center(new Vector2Int(x, y));
                    if (x == Cols - 1 || !east[x, y]) L.Wall("Cerca", c + new Vector3(Cell / 2f, 0f, -Cell / 2f), c + new Vector3(Cell / 2f, 0f, Cell / 2f), h, t, hedge);
                    if ((y == Rows - 1 && x != exit.x) || (y < Rows - 1 && !north[x, y])) L.Wall("Cerca", c + new Vector3(-Cell / 2f, 0f, Cell / 2f), c + new Vector3(Cell / 2f, 0f, Cell / 2f), h, t, hedge);
                    if (x == 0) L.Wall("Cerca", c + new Vector3(-Cell / 2f, 0f, -Cell / 2f), c + new Vector3(-Cell / 2f, 0f, Cell / 2f), h, t, hedge);
                    if (y == 0 && x != start.x) L.Wall("Cerca", c + new Vector3(-Cell / 2f, 0f, -Cell / 2f), c + new Vector3(Cell / 2f, 0f, -Cell / 2f), h, t, hedge);
                }

            // flores: azuis para a saída certa, vermelhas/amarelas nas outras saídas das encruzilhadas
            void Flowers(Vector3 at, Material petal, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = at + new Vector3(L.R(-0.5f, 0.5f), 0f, L.R(-0.5f, 0.5f));
                    float s = L.R(0.35f, 0.6f);
                    L.Piece(PrimitiveType.Cylinder, "Caule", p + Vector3.up * s / 2f, new Vector3(0.04f, s / 2f, 0.04f), stem);
                    L.Piece(PrimitiveType.Sphere, "Flor", p + Vector3.up * s, new Vector3(0.28f, 0.14f, 0.28f), petal);
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
            {
                var c = path[i];
                var go = path[i + 1] - c;
                int exits = 0;
                foreach (var d in dirs) if (InGrid(c + d) && Passable(c, c + d, east, north)) exits++;
                bool turn = i > 0 && (c - path[i - 1]) != go;
                if (exits <= 2 && !turn && i % 3 != 0) continue;
                Flowers(Center(c) + new Vector3(go.x, 0, go.y) * 1.4f, blue, 6);
                int k = 0;
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (d == go || (i > 0 && n == path[i - 1]) || !InGrid(n) || !Passable(c, n, east, north)) continue;
                    Flowers(Center(c) + new Vector3(d.x, 0, d.y) * 1.4f, (k++ % 2 == 0) ? red : yellow, 6);
                }
            }

            // lago com vitórias-régias depois da saída
            var exitTop = Center(exit) + new Vector3(0f, 0f, Cell);
            L.Floor("Margem", exitTop, new Vector3(8f, 0.5f, 4f), stone);
            float zl = exitTop.z + 2f;
            L.Piece(PrimitiveType.Cube, "Lago", new Vector3(exitTop.x, -0.9f, zl + 8f), new Vector3(30f, 0.1f, 18f), water);
            Vector2[] pads = { new Vector2(0f, 1.8f), new Vector2(-2.2f, 4f), new Vector2(0.2f, 6.6f), new Vector2(2.4f, 8.8f), new Vector2(0.4f, 11.2f), new Vector2(-1.8f, 13.4f) };
            for (int i = 0; i < pads.Length; i++)
            {
                Vector3 real = new Vector3(exitTop.x + pads[i].x, -0.4f, zl + pads[i].y);
                var r = L.Floor("Vitoria regia", real, new Vector3(1.6f, 0.2f, 1.6f), pad);
                L.Prim(PrimitiveType.Cylinder, r.transform, "Folha", real + Vector3.down * 0.05f, new Vector3(2f, 0.05f, 2f), pad);
                Flowers(real, blue, 3);
                // falsa ao lado, mesma folha, sem flor azul (às vezes com amarela)
                Vector3 fake = real + new Vector3(i % 2 == 0 ? 2.6f : -2.6f, 0f, 0.4f);
                var f = L.Fake("Vitoria regia", fake, new Vector3(1.6f, 0.2f, 1.6f), pad, 0.25f);
                L.Prim(PrimitiveType.Cylinder, f.transform, "Folha", fake + Vector3.down * 0.05f, new Vector3(2f, 0.05f, 2f), pad);
            }
            float zg = zl + 16f;
            L.Floor("Ilha do gazebo", new Vector3(exitTop.x, 0f, zg), new Vector3(8f, 0.6f, 6f), stone);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                L.Piece(PrimitiveType.Cylinder, "Coluna do gazebo", new Vector3(exitTop.x + Mathf.Cos(a) * 2.6f, 1.6f, zg + 0.5f + Mathf.Sin(a) * 2.6f), new Vector3(0.25f, 1.6f, 0.25f), white);
            }
            L.Piece(PrimitiveType.Cylinder, "Telhado do gazebo", new Vector3(exitTop.x, 3.3f, zg + 0.5f), new Vector3(6.4f, 0.15f, 6.4f), white);
            L.Goal(new Vector3(exitTop.x, 0f, zg + 0.5f), 0f);
            L.FallZone(-4f);

            // árvores grandes em volta
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * L.R(20f, 45f), 0f, L.R(-10f, zg + 25f));
                float th = L.R(6f, 12f);
                L.Piece(PrimitiveType.Cylinder, "Tronco", p + Vector3.up * th / 2f, new Vector3(0.9f, th / 2f, 0.9f), bark);
                for (int k = 0; k < 4; k++)
                    L.Piece(PrimitiveType.Sphere, "Copa", p + new Vector3(L.R(-2f, 2f), th + L.R(-1f, 2f), L.R(-2f, 2f)), Vector3.one * L.R(4f, 6.5f), leaves);
            }
            L.Piece(PrimitiveType.Cube, "Gramado em volta", new Vector3(0f, -0.75f, 40f), new Vector3(140f, 0.2f, 140f), grass);

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.25f, 0.5f, 0.95f), Horizon = new Color(0.85f, 0.93f, 1f), Bottom = new Color(0.3f, 0.45f, 0.25f),
                Clouds = new Color(1f, 1f, 1f, 0.7f), SunColor = new Color(1f, 0.95f, 0.75f), SunGlow = 1.4f, SunDir = new Vector3(0.4f, 0.55f, 0.7f),
                Fog = new Color(0.82f, 0.9f, 0.88f), FogDensity = 0.007f,
                AmbSky = new Color(0.6f, 0.75f, 0.95f), AmbEq = new Color(0.55f, 0.65f, 0.5f), AmbGround = new Color(0.25f, 0.3f, 0.18f),
                Filter = Color.white, Exposure = 0.05f, Bloom = 0.5f, Vignette = 0.2f, Saturation = 10f,
            });
        }

        static bool InGrid(Vector2Int c) => c.x >= 0 && c.x < Cols && c.y >= 0 && c.y < Rows;

        static void Open(Vector2Int a, Vector2Int b, bool[,] east, bool[,] north)
        {
            if (b.x == a.x + 1) east[a.x, a.y] = true;
            else if (b.x == a.x - 1) east[b.x, b.y] = true;
            else if (b.y == a.y + 1) north[a.x, a.y] = true;
            else north[b.x, b.y] = true;
        }

        static bool Passable(Vector2Int a, Vector2Int b, bool[,] east, bool[,] north)
        {
            if (b.x == a.x + 1) return east[a.x, a.y];
            if (b.x == a.x - 1) return east[b.x, b.y];
            if (b.y == a.y + 1) return north[a.x, a.y];
            if (b.y == a.y - 1) return north[b.x, b.y];
            return false;
        }
    }
}
