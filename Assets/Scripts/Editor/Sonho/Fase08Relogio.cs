using UnityEngine;

namespace Dreamscape.EditorTools.Sonho
{
    /// <summary>
    /// Fase 8 — Torre do Relógio. Salão alto de pedra com engrenagens; sobe-se em ziguezague por três andares.
    /// Regra: O PONTEIRO APONTA A SAÍDA — em cada patamar há duas escadas de degraus suspensos; o relógio na parede
    /// mostra qual é a certa, a outra cede. Desafio próprio: andar 2 com degraus que somem no tique (em onda),
    /// andar 3 com pêndulos cruzando a escada.
    /// </summary>
    public static class Fase08Relogio
    {
        public const string Scene = "Fase08_TorreDoRelogio";

        public static string Build()
        {
            var theme = new PhaseTheme
            {
                Name = "Sonho08", Floor = new Color(0.4f, 0.3f, 0.2f), Wall = new Color(0.4f, 0.35f, 0.3f), Accent = new Color(1f, 0.75f, 0.35f),
                Sky = new Color(0.2f, 0.15f, 0.3f), Equator = new Color(0.3f, 0.22f, 0.2f), Ground = new Color(0.08f, 0.06f, 0.05f),
                Fog = new Color(0.35f, 0.22f, 0.2f), FogDensity = 0.015f, Sun = new Color(1f, 0.6f, 0.35f), SunIntensity = 1.1f,
                SunEuler = new Vector3(25f, -60f, 0f), Bloom = 0.8f, Vignette = 0.32f
            };
            var L = new DreamLevel(Scene, theme);
            var stone = L.Tri("Pedra da torre", "pedra", 0.45f, new Color(0.95f, 0.85f, 0.75f), 1f);
            var wood = L.Tri("Madeira da torre", "madeira_escura", 0.9f, new Color(1f, 0.9f, 0.8f), 1f);
            var brass = L.Lit("Latao", new Color(0.82f, 0.62f, 0.3f), 0.65f, 1f);
            var face = L.Lit("Mostrador", new Color(0.95f, 0.9f, 0.78f), 0.3f, 0f, new Color(0.35f, 0.3f, 0.2f));
            var ink = L.Lit("Ponteiro", new Color(0.05f, 0.04f, 0.03f), 0.4f);
            var lamp = L.Lit("Lampiao", new Color(1f, 0.8f, 0.5f), 0f, 0f, new Color(3f, 2f, 0.9f));

            const int Levels = 3, Steps = 10;
            const float Rise = 0.6f, Gap = 2.6f, LevelH = Steps * Rise;
            float zNear = 2f, zFar = 32f;
            // lados certos por andar: +1 = direita, -1 = esquerda
            int[] right = { 1, -1, 1 };
            float[] laneX = { 6f, 3f, 6f };

            for (int k = 0; k <= Levels; k++)
            {
                float y = k * LevelH;
                float zc = k % 2 == 0 ? zNear : zFar;
                L.Floor("Patamar", new Vector3(0f, y, zc), new Vector3(16f, 0.5f, 4f), wood);
                for (int s = -1; s <= 1; s += 2)
                {
                    L.Piece(PrimitiveType.Sphere, "Lampiao", new Vector3(s * 7.5f, y + 2.2f, zc), Vector3.one * 0.3f, lamp);
                    L.Point(new Vector3(s * 7f, y + 2.2f, zc), new Color(1f, 0.75f, 0.45f), 2.5f, 8f);
                }
                if (k == Levels) break;

                // relógio pendurado à frente do patamar, ponteiro apontando (no mundo) para a escada certa
                float front = k % 2 == 0 ? zc + 2.4f : zc - 2.4f;
                float facing = k % 2 == 0 ? 0f : 180f;
                Vector3 c = new Vector3(0f, y + 4.6f, front);
                L.Piece(PrimitiveType.Cylinder, "Moldura", c, new Vector3(3.4f, 0.12f, 3.4f), brass, new Vector3(90f, 0f, 0f));
                L.Piece(PrimitiveType.Cylinder, "Mostrador", c, new Vector3(3f, 0.16f, 3f), face, new Vector3(90f, 0f, 0f));
                var hand = L.Piece(PrimitiveType.Cube, "Ponteiro", c, new Vector3(0.16f, 1.3f, 0.3f), ink);
                hand.transform.rotation = Quaternion.Euler(0f, 0f, -70f * right[k]);
                hand.transform.position = c + hand.transform.up * 0.6f;
                L.Sign(k == 0 ? "O PONTEIRO APONTA A SAÍDA" : $"{k + 1}º ANDAR", new Vector3(0f, y + 6.8f, front), facing, 0.3f, new Color(1f, 0.85f, 0.55f));

                // duas escadas de degraus suspensos
                for (int side = -1; side <= 1; side += 2)
                {
                    bool real = side == right[k];
                    for (int i = 0; i < Steps; i++)
                    {
                        float z = k % 2 == 0 ? zNear + 3.5f + i * Gap : zFar - 3.5f - i * Gap;
                        Vector3 top = new Vector3(side * laneX[k], y + (i + 1) * Rise, z);
                        Vector3 size = new Vector3(1.8f, 0.35f, 1.8f);
                        if (!real) { L.Fake("Degrau", top, size, wood, 0.3f); continue; }
                        if (k == 1 && i % 3 != 2) L.Blink("Degrau do tique", top, size, wood, 1.8f, 1.1f, -i * 0.32f);
                        else L.Floor("Degrau", top, size, wood);
                        if (k == 2 && i % 3 == 1) L.Kit.Pendulum("Pendulo", top, 50f, 2.6f, i * 0.4f, 90f);
                    }
                }
            }
            float yTop = Levels * LevelH;
            float zTop = Levels % 2 == 0 ? zNear : zFar;
            L.Goal(new Vector3(0f, yTop, zTop), Levels % 2 == 0 ? 180f : 0f);
            L.Spawn(new Vector3(0f, 0f, zNear - 0.8f), 0f);

            // paredes da torre, engrenagens girando, janelas com o céu do entardecer
            L.Wall("Parede", new Vector3(-9f, -2f, -2f), new Vector3(-9f, -2f, 36f), yTop + 12f, 1f, stone);
            L.Wall("Parede", new Vector3(9f, -2f, -2f), new Vector3(9f, -2f, 36f), yTop + 12f, 1f, stone);
            L.Wall("Parede", new Vector3(-9f, -2f, -0.4f), new Vector3(9f, -2f, -0.4f), yTop + 12f, 1f, stone);
            L.Wall("Parede", new Vector3(-9f, -2f, 34.4f), new Vector3(9f, -2f, 34.4f), yTop + 12f, 1f, stone);
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var p = new Vector3(side * 8.3f, L.R(2f, yTop + 6f), L.R(4f, 30f));
                float r = L.R(1.5f, 3.5f);
                var g = new GameObject("Engrenagem").transform;
                g.SetParent(L.Deco, false);
                g.position = p;
                g.rotation = Quaternion.Euler(0f, 0f, 90f);
                L.Piece(PrimitiveType.Cylinder, "Disco", p, new Vector3(r * 2f, 0.15f, r * 2f), brass, new Vector3(0f, 0f, 90f), g);
                for (int t = 0; t < 12; t++)
                {
                    float a = t * 30f;
                    var dir = Quaternion.Euler(a, 0f, 0f) * Vector3.up;
                    L.Piece(PrimitiveType.Cube, "Dente", p + dir * (r + 0.15f), new Vector3(0.2f, 0.4f, 0.45f), brass, new Vector3(a, 0f, 0f), g);
                }
                L.Drift(g.gameObject, Vector3.up, L.R(10f, 25f) * side, 0f, 0f);
            }
            for (float wy = 4f; wy < yTop + 8f; wy += 7f)
                foreach (float s in new[] { -1f, 1f })
                    L.Piece(PrimitiveType.Cube, "Janela", new Vector3(s * 8.45f, wy, 17f), new Vector3(0.1f, 3f, 2f), L.Lit("Vidro do entardecer", new Color(1f, 0.6f, 0.35f), 0.9f, 0f, new Color(1.2f, 0.6f, 0.3f)));
            L.FallZone(-6f);

            return L.Finish(new DreamLevel.Mood
            {
                Top = new Color(0.1f, 0.08f, 0.25f), Horizon = new Color(0.95f, 0.45f, 0.25f), Bottom = new Color(0.15f, 0.08f, 0.1f),
                Clouds = new Color(0.95f, 0.55f, 0.45f, 0.5f), SunColor = new Color(1f, 0.55f, 0.3f), SunGlow = 2f, SunDir = new Vector3(-0.6f, 0.1f, 0.8f),
                Fog = new Color(0.35f, 0.22f, 0.22f), FogDensity = 0.012f,
                AmbSky = new Color(0.45f, 0.35f, 0.5f), AmbEq = new Color(0.5f, 0.32f, 0.25f), AmbGround = new Color(0.1f, 0.07f, 0.06f),
                Filter = new Color(1.04f, 0.98f, 0.94f), Exposure = 0.15f, Bloom = 0.8f, Vignette = 0.32f,
            });
        }
    }
}
