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
            GameObject.Find("Rota direta enganosa - termina em queda [DS09]")?.SetActive(false);
            LayoutApproach(station, metal, rug);
            Required("Portal de conclusao [DS13]").GetComponent<Renderer>().sharedMaterial = copper;
            var exitLight = Required("Luz - Portal de conclusao [DS13]").GetComponent<Light>();
            exitLight.color = new Color(0.66f, 0.81f, 1f);

            Piece(station, "Teto de madeira", new Vector3(0f, 8.6f, 8f), new Vector3(22f, 0.4f, 54f), metal);
            Piece(station, "Parede de fundo", new Vector3(0f, 3.4f, 33.7f), new Vector3(22f, 10.6f, 0.35f), tile, solid: true);
            Piece(station, "Parede de entrada", new Vector3(0f, 3.4f, -18.1f), new Vector3(22f, 10.6f, 0.35f), tile, solid: true);
            Piece(station, "Fundo escuro sob a ponte", new Vector3(0f, -22.5f, 16f),
                new Vector3(22f, 0.15f, 36f), dark);
            foreach (int side in new[] { -1, 1 })
            {
                Piece(station, "Parede de reboco", new Vector3(side * 10.65f, -6f, 8f),
                    new Vector3(0.35f, 29.5f, 53f), tile, solid: true);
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

            var fall = new SerializedObject(Required("Zona de queda [DS07]").GetComponent<PhaseFallZone>());
            fall.FindProperty("checkPlayerBelowHeight").boolValue = true;
            fall.FindProperty("fallbackHeight").floatValue = -23f;
            Required("Zona de queda [DS07]").transform.position = new Vector3(0f, -19f, 13f);
            fall.ApplyModifiedPropertiesWithoutUndo();

            var bridge = UnityEngine.Object.FindAnyObjectByType<TemporaryBridge>();
            if (bridge == null)
                throw new InvalidOperationException("Ponte temporária ausente na Fase 2.");
            var bridgeSettings = new SerializedObject(bridge);
            bridgeSettings.FindProperty("spawnDebris").boolValue = true;
            bridgeSettings.FindProperty("collapseDelay").floatValue = 1.98f;
            bridgeSettings.FindProperty("unpoweredDelay").floatValue = 0.95f;
            bridgeSettings.ApplyModifiedPropertiesWithoutUndo();
            DressRooms(station, tile, metal, copper, rug, amber, teal);
            DressBridge(station, metal, copper, amber);
            var portal = Required("Portal de conclusao [DS13]");
            portal.transform.SetPositionAndRotation(new Vector3(3.2f, 1.52f, 16.05f), Quaternion.identity);
            exitLight.transform.position = new Vector3(3.2f, 2.8f, 16.25f);
            foreach (var trigger in UnityEngine.Object.FindObjectsByType<PhaseTwoFeedbackTrigger>())
            {
                if (new SerializedObject(trigger).FindProperty("success").boolValue)
                {
                    trigger.transform.position = new Vector3(0.8f, 1f, 18.15f);
                    trigger.GetComponent<BoxCollider>().size = new Vector3(2.3f, 2f, 1f);
                }
                else
                    trigger.transform.position = new Vector3(0f, -19f, 13f);
            }
            var signals = new GameObject("Sinal de tempo da ponte", typeof(StationTimer));
            signals.transform.SetParent(station, false);
            Renderer[] lamps = new Renderer[5];
            Piece(signals.transform, "Caixa de sinais", new Vector3(-6f, 2.53f, 18.95f),
                new Vector3(2.2f, 0.43f, 0.16f), metal);
            for (int i = 0; i < lamps.Length; i++)
                lamps[i] = Piece(signals.transform, "Indicador da ponte", new Vector3(-6.78f + i * 0.39f, 2.53f, 18.85f),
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

        static void LayoutApproach(Transform house, Material wood, Material rug)
        {
            var west = Required("Desvio lateral seguro");
            west.transform.SetPositionAndRotation(new Vector3(-6f, -0.25f, 12f), Quaternion.identity);
            west.transform.localScale = new Vector3(3.25f, 0.5f, 6f);
            var approach = Required("Patamar de leitura e acionamento");
            approach.transform.SetPositionAndRotation(new Vector3(-6f, -0.25f, 17f), Quaternion.identity);
            approach.transform.localScale = new Vector3(3.25f, 0.5f, 4.02f);
            var final = Required("Patamar final");
            final.transform.SetPositionAndRotation(new Vector3(3f, -0.25f, 16.92f), Quaternion.identity);
            final.transform.localScale = new Vector3(6.98f, 0.5f, 4.2f);
            Piece(house, "Carpete do salão de entrada", new Vector3(0f, 0.012f, 3.8f),
                new Vector3(13.5f, 0.022f, 10.3f), rug);
            Piece(house, "Parede ao fim do salão", new Vector3(2.10f, 1.65f, 8.94f),
                new Vector3(11.85f, 3.4f, 0.20f), wood, solid: true);
            Piece(house, "Parede entre as alas", new Vector3(-2.6f, 0.93f, 16.94f),
                new Vector3(0.30f, 4.6f, 7.17f), wood, solid: true);
            Piece(house, "Carpete até a ponte", new Vector3(-6f, 0.013f, 14f),
                new Vector3(2.72f, 0.022f, 9.85f), rug);
            Piece(house, "Carpete da ala do portal", new Vector3(2.85f, 0.013f, 16.83f),
                new Vector3(5.8f, 0.022f, 3.5f), rug);
        }

        static Vector3 BridgePoint(float t) =>
            new Vector3(-2.6f - 3.4f * Mathf.Cos(t), -0.25f, 19f + 3.4f * Mathf.Sin(t));

        static void DressBridge(Transform house, Material wood, Material bronze, Material amber)
        {
            for (int i = 0; i < 4; i++)
            {
                float step = Mathf.PI / 4f;
                Vector3 a = BridgePoint(i * step);
                Vector3 b = BridgePoint((i + 1) * step);
                var deck = Required($"Piso temporario {i + 1} [DS09]").transform;
                foreach (Transform child in new System.Collections.Generic.List<Transform>(deck.GetComponentsInChildren<Transform>()))
                    if (child != deck && child.parent == deck)
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                deck.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(b - a));
                deck.localScale = new Vector3(2.38f, 0.5f, Vector3.Distance(a, b) + 0.78f);
                deck.GetComponent<Renderer>().sharedMaterial = wood;
                for (int plank = 0; plank < 6; plank++)
                {
                    var board = Piece(deck, "Tábua antiga", new Vector3(0f, 0.523f, -0.41f + plank * 0.164f),
                        new Vector3(0.985f, 0.045f, 0.145f), plank % 3 == 0 ? bronze : wood);
                    board.transform.localRotation = Quaternion.Euler(0f, plank % 2 == 0 ? 0.8f : -0.8f, 0f);
                }
                foreach (int side in new[] { -1, 1 })
                {
                    Piece(deck, "Corda antiga", new Vector3(side * 0.47f, 1.62f, 0f),
                        new Vector3(0.025f, 0.07f, 0.96f), bronze);
                    Piece(deck, "Estaca de madeira", new Vector3(side * 0.47f, 1.06f, 0f),
                        new Vector3(0.045f, 1.22f, 0.04f), wood);
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                Piece(house, "Pilar da soleira", new Vector3(-6f + side * 1.34f, 1.35f, 18.55f),
                    new Vector3(0.18f, 2.7f, 0.27f), wood);
                Lamp(house, new Vector3(-6f + side * 1.34f, 1.34f, 18.43f), amber);
            }
        }

        static void DressRooms(Transform house, Material wall, Material wood, Material brass,
            Material rug, Material amber, Material teal)
        {
            Piece(house, "Assoalho da ala dos quartos", new Vector3(0f, -0.25f, -9.05f),
                new Vector3(16f, 0.5f, 16.1f), wood, solid: true);
            Piece(house, "Carpete vermelho do corredor", new Vector3(0f, 0.014f, -9.05f),
                new Vector3(3.3f, 0.022f, 16.1f), rug);
            Piece(house, "Forro baixo do andar", new Vector3(0f, 3.42f, -9.05f),
                new Vector3(16f, 0.22f, 16.1f), wood);
            Piece(house, "Parede no fim do andar", new Vector3(0f, 1.67f, -17.05f),
                new Vector3(16f, 3.4f, 0.25f), wall, solid: true);
            foreach (int side in new[] { -1, 1 })
            {
                Piece(house, "Parede externa dos quartos", new Vector3(side * 7.95f, 1.65f, -9.1f),
                    new Vector3(0.24f, 3.4f, 16f), wall, solid: true);
                foreach (float z in new[] { -1.2f, -8.2f, -15.2f })
                {
                    Piece(house, "Divisória entre os cômodos", new Vector3(side * 4.8f, 1.65f, z),
                        new Vector3(6.3f, 3.4f, 0.22f), wall, solid: true);
                    Lamp(house, new Vector3(side * 1.46f, 1.44f, z - 0.65f), amber);
                }
            }

            string[] names = { "Sala de jantar", "Salão de música", "Sala de visitas", "Gabinete" };
            for (int i = 0; i < names.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float z = i < 2 ? -4.7f : -11.7f;
                var room = new GameObject(names[i]).transform;
                room.SetParent(house, false);
                room.localPosition = new Vector3(side * 4.74f, 0f, z);
                room.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
                foreach (int end in new[] { -1, 1 })
                {
                    Piece(room, "Parede com batente", new Vector3(-3.05f, 1.65f, end * 2.18f),
                        new Vector3(0.18f, 3.4f, 2.68f), wall, solid: true);
                    Piece(room, "Friso do batente", new Vector3(-3.16f, 1.28f, end * 0.81f),
                        new Vector3(0.12f, 2.56f, 0.1f), brass);
                }
                Piece(room, "Travessa da porta", new Vector3(-3.05f, 2.82f, 0f),
                    new Vector3(0.18f, 1.05f, 1.68f), wood, solid: true);
                var hinge = new GameObject("Porta", typeof(PhaseRoomDoor)).transform;
                hinge.SetParent(room, false);
                hinge.SetLocalPositionAndRotation(new Vector3(-3.05f, 0f, -0.79f), Quaternion.Euler(0f, -90f, 0f));
                var door = new SerializedObject(hinge.GetComponent<PhaseRoomDoor>());
                door.FindProperty("openAngle").floatValue = 82f;
                door.ApplyModifiedPropertiesWithoutUndo();
                var collider = hinge.GetComponent<BoxCollider>();
                collider.center = new Vector3(0.79f, 1.14f, 0f);
                collider.size = new Vector3(1.58f, 2.28f, 0.12f);
                Piece(hinge, "Folha da porta", collider.center, collider.size, wood);
                Piece(hinge, "Moldura da folha", new Vector3(0.78f, 1.14f, -0.073f),
                    new Vector3(1.32f, 1.95f, 0.03f), wall);
                Piece(hinge, "Maçaneta", new Vector3(1.41f, 1.01f, -0.13f),
                    new Vector3(0.10f, 0.08f, 0.16f), brass);

                Piece(room, "Tapete", new Vector3(0f, 0.014f, 0f), new Vector3(4.2f, 0.025f, 4.4f), rug);
                Frame(room, new Vector3(0.15f, 1.9f, 3.34f), brass, rug);
                Chandelier(room, new Vector3(0.15f, 2.63f, 0f), brass, amber);
                if (i == 0)
                {
                    Piece(room, "Mesa de jantar", new Vector3(0.3f, 0.85f, 0f),
                        new Vector3(2.35f, 0.18f, 1.06f), wood, solid: true);
                    foreach (int end in new[] { -1, 1 })
                    {
                        Piece(room, "Banco", new Vector3(0.3f, 0.44f, end * 1.05f),
                            new Vector3(1.80f, 0.22f, 0.43f), wood, solid: true);
                        Piece(room, "Pé da mesa", new Vector3(end * 0.68f, 0.39f, 0f),
                            new Vector3(0.24f, 0.77f, 0.32f), wood);
                    }
                }
                else if (i == 1)
                {
                    Piece(room, "Piano vertical", new Vector3(1.75f, 0.73f, 0f),
                        new Vector3(0.92f, 1.46f, 1.95f), wood, solid: true);
                    for (int key = 0; key < 15; key++)
                        Piece(room, "Tecla de piano", new Vector3(1.21f, 0.87f, -0.81f + key * 0.115f),
                            new Vector3(0.28f, 0.07f, 0.085f), key % 3 == 1 ? wood : brass);
                    Piece(room, "Banqueta", new Vector3(0.66f, 0.44f, 0f),
                        new Vector3(0.62f, 0.22f, 0.63f), rug);
                }
                else if (i == 2)
                {
                    foreach (int end in new[] { -1, 1 })
                    {
                        Piece(room, "Sofá", new Vector3(0.55f, 0.4f, end * 1.54f),
                            new Vector3(2.16f, 0.55f, 0.82f), rug, solid: true);
                        Piece(room, "Encosto", new Vector3(0.55f, 0.76f, end * 1.81f),
                            new Vector3(2.18f, 0.54f, 0.22f), rug);
                    }
                    Sideboard(room, new Vector3(2.04f, 0f, 0f), wood, brass);
                }
                else
                {
                    Sideboard(room, new Vector3(0.6f, 0f, -2.17f), wood, brass);
                    Piece(room, "Pedestal do raio", new Vector3(1.48f, 0.41f, 1.42f),
                        new Vector3(0.82f, 0.82f, 0.85f), wood);
                    Piece(room, "Aro do pedestal", new Vector3(1.48f, 0.82f, 1.42f),
                        new Vector3(0.86f, 0.07f, 0.89f), brass);
                    var pickup = Required("Coletavel de velocidade [DS11]");
                    pickup.transform.position = room.TransformPoint(new Vector3(1.48f, 1.19f, 1.42f));
                    PowerRelic.Dress(pickup, speed: true);
                    var light = Required("Luz - Coletavel de velocidade [DS11]").GetComponent<Light>();
                    light.transform.position = pickup.transform.position + Vector3.up * 0.25f;
                    light.color = new Color(0.26f, 0.85f, 1f);
                    light.range = 2.1f;
                    Piece(room, "Reflexo do raio", new Vector3(1.48f, 0.845f, 1.42f),
                        new Vector3(0.42f, 0.045f, 0.43f), teal);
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
            light.intensity = 1.2f;
            light.range = 4.2f;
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
