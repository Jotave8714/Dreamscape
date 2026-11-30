using System;
using Dreamscape.Phases;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    public static class PhaseTwoStationSetup
    {
        const string ScenePath = "Assets/Scenes/DS09_Fase2_Jogavel.unity";
        const string SetName = "Casarão assombrado";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Cenario biblioteca")
                    root.SetActive(false);
                if (root.name == SetName || root.name == "Estação do sonho")
                    UnityEngine.Object.DestroyImmediate(root);
            }
            var station = new GameObject(SetName).transform;
            var metal = PhaseOneInterior.Finish("Carvalho do casarão", new Color(0.14f, 0.065f, 0.035f),
                new Color(0.32f, 0.16f, 0.085f));
            var tile = PhaseOneInterior.Finish("Reboco do casarão", new Color(0.18f, 0.135f, 0.18f),
                new Color(0.37f, 0.26f, 0.31f));
            var copper = PhaseOneInterior.Finish("Bronze do casarão", new Color(0.31f, 0.18f, 0.08f),
                new Color(0.59f, 0.41f, 0.19f));
            var teal = PhaseOneInterior.Finish("Reflexo espectral", new Color(0.24f, 0.62f, 0.64f),
                Color.white, unlit: true);
            var amber = PhaseOneInterior.Finish("Chama de vela", new Color(0.95f, 0.56f, 0.21f),
                Color.white, unlit: true);
            var dark = PhaseOneInterior.Finish("Preto do vão", Color.black, Color.black, unlit: true);
            var rug = PhaseOneInterior.Finish("Veludo vinho", new Color(0.20f, 0.035f, 0.09f),
                new Color(0.47f, 0.16f, 0.19f), woven: true);

            foreach (TextMesh label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                if (label.gameObject.scene == scene)
                    foreach (Renderer graphic in label.GetComponentsInChildren<Renderer>(true))
                        graphic.enabled = false;

            foreach (string name in new[] { "Entrada e checkpoint", "Bifurcacao", "Desvio lateral seguro",
                         "Patamar de leitura e acionamento", "Patamar final" })
                Required(name).GetComponent<Renderer>().sharedMaterial = metal;
            Required("Rota direta enganosa - termina em queda [DS09]").GetComponent<Renderer>().sharedMaterial = metal;
            Required("Portal de conclusao [DS13]").GetComponent<Renderer>().sharedMaterial = copper;
            var exitLight = Required("Luz - Portal de conclusao [DS13]").GetComponent<Light>();
            exitLight.color = new Color(0.66f, 0.81f, 1f);

            Piece(station, "Teto de madeira", new Vector3(0f, 8.6f, 16f), new Vector3(22f, 0.4f, 36f), metal);
            Piece(station, "Parede de fundo", new Vector3(0f, 3.4f, 33.7f), new Vector3(22f, 10.6f, 0.35f), tile, solid: true);
            Piece(station, "Parede de entrada", new Vector3(0f, 3.4f, -1.6f), new Vector3(22f, 10.6f, 0.35f), tile, solid: true);
            Piece(station, "Fundo escuro sob a ponte", new Vector3(0f, -6.6f, 16f),
                new Vector3(22f, 0.15f, 36f), dark);
            foreach (int side in new[] { -1, 1 })
            {
                Piece(station, "Parede de reboco", new Vector3(side * 10.65f, 3.4f, 16f),
                    new Vector3(0.35f, 10.6f, 36f), tile, solid: true);
                Piece(station, "Faixa de cobre", new Vector3(side * 10.43f, 2.2f, 16f),
                    new Vector3(0.10f, 0.13f, 34f), copper);
                for (float z = 2f; z < 33f; z += 5f)
                {
                    Piece(station, "Pilastro do casarão", new Vector3(side * 10.39f, 3.2f, z),
                        new Vector3(0.32f, 10.4f, 0.34f), metal);
                    Lamp(station, new Vector3(side * 9.8f, 1.15f, z), amber);
                }
            }

            for (float z = 4f; z <= 29f; z += 6f)
            {
                Piece(station, "Viga suspensa", new Vector3(0f, 7.2f, z), new Vector3(21f, 0.24f, 0.42f), copper);
                Chandelier(station, new Vector3(z > 12f ? -6f : -0.2f, 4.05f, z), copper, amber);
            }

            // A via principal parece convidativa. As marcas mais discretas apontam o desvio à esquerda.
            for (float z = 8f; z <= 15f; z += 1.5f)
                Piece(station, "Luz da via central", new Vector3(0f, 0.016f, z), new Vector3(0.20f, 0.025f, 0.6f), amber);
            for (float x = -1.5f; x >= -6f; x -= 1.1f)
                Piece(station, "Marcação do desvio", new Vector3(x, 0.018f, 7.15f), new Vector3(0.55f, 0.025f, 0.19f), teal);
            for (float z = 8.7f; z < 18f; z += 1.25f)
                Piece(station, "Borda do desvio", new Vector3(-6.72f, 0.02f, z), new Vector3(0.11f, 0.026f, 0.53f), teal);

            var fall = new SerializedObject(Required("Zona de queda [DS07]").GetComponent<PhaseFallZone>());
            fall.FindProperty("checkPlayerBelowHeight").boolValue = true;
            fall.ApplyModifiedPropertiesWithoutUndo();

            var bridge = UnityEngine.Object.FindAnyObjectByType<TemporaryBridge>();
            if (bridge == null)
                throw new InvalidOperationException("Ponte temporária ausente na Fase 2.");
            var bridgeSettings = new SerializedObject(bridge);
            bridgeSettings.FindProperty("spawnDebris").boolValue = true;
            bridgeSettings.FindProperty("collapseDelay").floatValue = 1.4f;
            bridgeSettings.ApplyModifiedPropertiesWithoutUndo();
            DressRooms(station, tile, metal, copper, rug, amber);
            DressServiceBay(station, tile, metal, copper, teal, amber);
            Piece(station, "Passadeira do gabinete", new Vector3(-8.7f, 0.012f, 12.48f),
                new Vector3(1.25f, 0.02f, 1.65f), rug);
            Sideboard(station, new Vector3(-9.62f, 0f, 13.64f), metal, copper);
            Frame(station, new Vector3(-9.63f, 1.9f, 14.12f), copper, rug);
            DressBridge(station, metal, copper, amber);
            var signals = new GameObject("Sinal de tempo da ponte", typeof(StationTimer));
            signals.transform.SetParent(station, false);
            Renderer[] lamps = new Renderer[5];
            Piece(signals.transform, "Caixa de sinais", new Vector3(-6f, 1.93f, 19.4f),
                new Vector3(2.2f, 0.43f, 0.16f), metal);
            for (int i = 0; i < lamps.Length; i++)
                lamps[i] = Piece(signals.transform, "Indicador da ponte", new Vector3(-6.78f + i * 0.39f, 1.93f, 19.30f),
                    new Vector3(0.22f, 0.22f, 0.06f), amber).GetComponent<Renderer>();
            var timer = new SerializedObject(signals.GetComponent<StationTimer>());
            timer.FindProperty("bridge").objectReferenceValue = bridge;
            var references = timer.FindProperty("lamps");
            references.arraySize = lamps.Length;
            for (int i = 0; i < lamps.Length; i++)
                references.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            timer.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Não foi possível salvar a estação da Fase 2.");
            AssetDatabase.SaveAssets();
        }

        static void DressServiceBay(Transform station, Material tile, Material metal, Material copper,
            Material teal, Material amber)
        {
            var pickup = Required("Coletavel de velocidade [DS11]");
            pickup.transform.position = new Vector3(-9.16f, 1.07f, 12.48f);
            PowerRelic.Dress(pickup, speed: true);
            Light light = Required("Luz - Coletavel de velocidade [DS11]").GetComponent<Light>();
            light.transform.position = new Vector3(-9.23f, 1.55f, 12.5f);
            light.color = new Color(0.26f, 0.85f, 1f);
            light.range = 2.9f;

            Piece(station, "Piso do gabinete", new Vector3(-9.325f, -0.25f, 12.38f),
                new Vector3(2.65f, 0.5f, 4.05f), tile, solid: true);
            Piece(station, "Parede sul do gabinete", new Vector3(-9.05f, 1.35f, 10.68f),
                new Vector3(2.7f, 2.7f, 0.25f), metal, solid: true);
            Piece(station, "Parede norte do gabinete", new Vector3(-9.05f, 1.35f, 14.29f),
                new Vector3(2.7f, 2.7f, 0.25f), metal, solid: true);
            Piece(station, "Forro do gabinete", new Vector3(-9.04f, 2.77f, 12.49f),
                new Vector3(2.7f, 0.16f, 3.75f), metal);
            Piece(station, "Pedestal da relíquia", new Vector3(-9.28f, 0.36f, 12.49f),
                new Vector3(0.77f, 0.72f, 0.96f), metal);
            Piece(station, "Moldura do pedestal", new Vector3(-9.28f, 0.75f, 12.49f),
                new Vector3(0.87f, 0.09f, 1.04f), copper);
            Piece(station, "Filete espectral", new Vector3(-8.84f, 0.72f, 12.49f),
                new Vector3(0.045f, 0.105f, 0.56f), teal);
            Lamp(station, new Vector3(-8.13f, 0.67f, 11.46f), amber);
            for (int i = 0; i < 3; i++)
                Piece(station, "Marcas da baia", new Vector3(-7.2f - i * 0.49f, 0.017f, 12.48f),
                    new Vector3(0.25f, 0.021f, 0.13f), teal);
        }

        static void DressBridge(Transform station, Material metal, Material copper, Material amber)
        {
            for (int i = 1; i <= 4; i++)
            {
                var deck = Required($"Piso temporario {i} [DS09]").transform;
                deck.GetComponent<Renderer>().sharedMaterial = metal;
                for (int side = -1; side <= 1; side += 2)
                {
                    string rail = $"Trilho luminoso {side}";
                    Transform old = deck.Find(rail);
                    if (old != null)
                        UnityEngine.Object.DestroyImmediate(old.gameObject);
                    Piece(deck, rail, new Vector3(side * 0.44f, 0.56f, 0f),
                        new Vector3(0.025f, 0.17f, 0.94f), copper);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                Piece(station, "Coluna do portão de carga", new Vector3(-6f + side * 2.13f, 1.42f, 18.67f),
                    new Vector3(0.26f, 2.85f, 0.32f), metal);
                Piece(station, "Faixa do portão", new Vector3(-6f + side * 2.13f, 1.46f, 18.48f),
                    new Vector3(0.12f, 1.90f, 0.09f), amber);
            }
            Piece(station, "Viga da ponte de carga", new Vector3(-6f, 3f, 18.67f),
                new Vector3(4.50f, 0.28f, 0.32f), copper);
        }

        static void DressRooms(Transform house, Material wall, Material wood, Material brass, Material rug, Material amber)
        {
            Piece(house, "Piso da ala leste", new Vector3(6.12f, -0.25f, 12.48f),
                new Vector3(7.65f, 0.5f, 6.96f), wood, solid: true);
            Piece(house, "Extensão do piso junto à parede leste", new Vector3(8.97f, -0.25f, 4f),
                new Vector3(1.94f, 0.5f, 10f), wood, solid: true);
            Piece(house, "Parede do corredor leste", new Vector3(2.29f, 1.7f, 12.5f),
                new Vector3(0.17f, 3.4f, 7.0f), wall, solid: true);
            Piece(house, "Parede no fim do corredor", new Vector3(6.12f, 1.7f, 15.88f),
                new Vector3(7.65f, 3.4f, 0.22f), wall, solid: true);
            Piece(house, "Passadeira do corredor leste", new Vector3(3.31f, 0.013f, 8.42f),
                new Vector3(1.10f, 0.022f, 13.0f), rug);

            string[] rooms = { "Sala de jantar", "Salão de música", "Sala de visitas" };
            for (int i = 0; i < rooms.Length; i++)
            {
                float z = 3.25f + i * 4.95f;
                var room = new GameObject(rooms[i]).transform;
                room.SetParent(house, false);
                room.localPosition = new Vector3(7.05f, 0f, z);

                Piece(room, "Parede do fundo", new Vector3(2.82f, 1.66f, 0f),
                    new Vector3(0.18f, 3.33f, 4.82f), wall, solid: true);
                for (int side = -1; side <= 1; side += 2)
                {
                    Piece(room, "Parede lateral", new Vector3(0f, 1.66f, side * 2.45f),
                        new Vector3(5.65f, 3.33f, 0.18f), wall, solid: true);
                    Piece(room, "Batente", new Vector3(-2.82f, 1.66f, side * 1.69f),
                        new Vector3(0.18f, 3.33f, 1.62f), wood, solid: true);
                    Piece(room, "Friso do batente", new Vector3(-2.94f, 1.35f, side * 0.89f),
                        new Vector3(0.13f, 2.70f, 0.11f), brass);
                }
                Piece(room, "Travessa", new Vector3(-2.82f, 2.94f, 0f),
                    new Vector3(0.18f, 0.81f, 1.8f), wood);
                Piece(room, "Forro", new Vector3(0f, 3.4f, 0f), new Vector3(5.65f, 0.16f, 4.95f), wood);
                Piece(room, "Tapete", new Vector3(0.10f, 0.014f, 0.08f),
                    new Vector3(3.3f, 0.025f, 3.42f), rug);
                Frame(room, new Vector3(0.05f, 1.85f, 2.34f), brass, rug);
                Chandelier(room, new Vector3(0f, 2.67f, 0f), brass, amber);

                if (i == 0)
                {
                    Piece(room, "Mesa de jantar", new Vector3(0.18f, 0.82f, 0f),
                        new Vector3(2.27f, 0.17f, 0.96f), wood, solid: true);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Piece(room, "Pé da mesa", new Vector3(side * 0.58f, 0.38f, 0f),
                            new Vector3(0.20f, 0.76f, 0.29f), wood);
                        Piece(room, "Banco de jantar", new Vector3(0.18f, 0.45f, side * 0.89f),
                            new Vector3(1.75f, 0.22f, 0.32f), wood);
                    }
                }
                else if (i == 1)
                {
                    Piece(room, "Corpo do piano", new Vector3(1.41f, 0.71f, 0f),
                        new Vector3(0.89f, 1.42f, 1.83f), wood, solid: true);
                    Piece(room, "Tampa do teclado", new Vector3(0.91f, 0.83f, 0f),
                        new Vector3(0.30f, 0.11f, 1.75f), brass);
                    for (int key = 0; key < 13; key++)
                        Piece(room, "Tecla", new Vector3(0.85f, 0.90f, -0.72f + key * 0.12f),
                            new Vector3(0.24f, 0.032f, 0.094f), key % 3 == 1 ? wood : brass);
                    Piece(room, "Banqueta", new Vector3(0.35f, 0.43f, 0f),
                        new Vector3(0.60f, 0.21f, 0.74f), rug);
                }
                else
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Piece(room, "Assento estofado", new Vector3(0.95f, 0.4f, side * 1.3f),
                            new Vector3(1.65f, 0.52f, 0.75f), rug, solid: true);
                        Piece(room, "Encosto", new Vector3(0.95f, 0.82f, side * 1.57f),
                            new Vector3(1.69f, 0.57f, 0.22f), rug);
                    }
                    Sideboard(room, new Vector3(1.93f, 0f, 0f), wood, brass);
                }
            }
        }

        static void Sideboard(Transform parent, Vector3 position, Material wood, Material brass)
        {
            Piece(parent, "Aparador", position + Vector3.up * 0.34f,
                new Vector3(0.96f, 0.68f, 0.48f), wood);
            Piece(parent, "Tampo", position + Vector3.up * 0.72f,
                new Vector3(1.06f, 0.10f, 0.56f), wood);
            Piece(parent, "Puxador", position + new Vector3(0f, 0.45f, -0.255f),
                new Vector3(0.26f, 0.045f, 0.040f), brass);
        }

        static void Frame(Transform parent, Vector3 position, Material brass, Material canvas)
        {
            Piece(parent, "Moldura antiga", position, new Vector3(1.56f, 0.95f, 0.12f), brass);
            Piece(parent, "Retrato desbotado", position + Vector3.back * 0.067f,
                new Vector3(1.33f, 0.75f, 0.028f), canvas);
            Piece(parent, "Silhueta do retrato", position + new Vector3(0f, -0.11f, -0.094f),
                new Vector3(0.25f, 0.43f, 0.024f), brass);
        }

        static void Chandelier(Transform parent, Vector3 position, Material brass, Material amber)
        {
            var light = new GameObject("Lustre antigo", typeof(Spinner)).transform;
            light.SetParent(parent, false);
            light.localPosition = position;
            Piece(light, "Haste", new Vector3(0f, 0.30f, 0f), new Vector3(0.08f, 0.63f, 0.08f), brass);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                var vector = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var arm = Piece(light, "Braço do lustre", vector * 0.24f, new Vector3(0.55f, 0.055f, 0.067f), brass);
                arm.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                Piece(light, "Vela", vector * 0.48f + Vector3.up * 0.09f,
                    new Vector3(0.065f, 0.18f, 0.065f), amber);
            }
            var glow = light.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.66f, 0.38f);
            glow.intensity = 3.2f;
            glow.range = 7.2f;
            var motion = new SerializedObject(light.GetComponent<Spinner>());
            motion.FindProperty("degreesPerSecond").floatValue = 12f;
            motion.FindProperty("bobHeight").floatValue = 0f;
            motion.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Lamp(Transform parent, Vector3 point, Material amber)
        {
            GameObject lamp = Piece(parent, "Arandela baixa", point, new Vector3(0.14f, 0.21f, 0.4f), amber);
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.36f);
            light.intensity = 2f;
            light.range = 7f;
        }

        static GameObject Piece(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (!solid)
                UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            return piece;
        }

        static GameObject Required(string name) =>
            GameObject.Find(name) ?? throw new InvalidOperationException($"Objeto da Fase 2 ausente: {name}");
    }
}
