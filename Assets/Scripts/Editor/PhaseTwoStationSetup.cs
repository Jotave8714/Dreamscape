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
        const string SetName = "Estação do sonho";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "Cenario biblioteca")
                    root.SetActive(false);
                if (root.name == SetName)
                    UnityEngine.Object.DestroyImmediate(root);
            }
            var station = new GameObject(SetName).transform;
            var metal = PhaseOneInterior.Finish("Aço da estação", new Color(0.10f, 0.17f, 0.22f),
                new Color(0.26f, 0.35f, 0.40f));
            var tile = PhaseOneInterior.Finish("Azulejo petróleo", new Color(0.10f, 0.26f, 0.29f),
                new Color(0.25f, 0.50f, 0.49f));
            var copper = PhaseOneInterior.Finish("Cobre da estação", new Color(0.42f, 0.22f, 0.13f),
                new Color(0.64f, 0.39f, 0.25f));
            var teal = PhaseOneInterior.Finish("Luz verde da estação", new Color(0.18f, 0.83f, 0.72f),
                Color.white, unlit: true);
            var amber = PhaseOneInterior.Finish("Luz dourada da estação", new Color(1f, 0.58f, 0.20f),
                Color.white, unlit: true);
            var dark = PhaseOneInterior.Finish("Sombra da estação", new Color(0.014f, 0.020f, 0.026f),
                Color.black, unlit: true);

            foreach (TextMesh label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                if (label.gameObject.scene == scene)
                    foreach (Renderer graphic in label.GetComponentsInChildren<Renderer>(true))
                        graphic.enabled = false;

            foreach (string name in new[] { "Entrada e checkpoint", "Bifurcacao", "Desvio lateral seguro",
                         "Patamar de leitura e acionamento", "Patamar final" })
                Required(name).GetComponent<Renderer>().sharedMaterial = tile;
            Required("Rota direta enganosa - termina em queda [DS09]").GetComponent<Renderer>().sharedMaterial = metal;
            Required("Portal de conclusao [DS13]").GetComponent<Renderer>().sharedMaterial = copper;
            var exitLight = Required("Luz - Portal de conclusao [DS13]").GetComponent<Light>();
            exitLight.color = new Color(0.66f, 0.81f, 1f);

            Piece(station, "Teto metálico", new Vector3(0f, 8.6f, 16f), new Vector3(22f, 0.4f, 36f), metal);
            Piece(station, "Parede de fundo", new Vector3(0f, 3.4f, 33.7f), new Vector3(22f, 10.6f, 0.35f), tile);
            Piece(station, "Parede de entrada", new Vector3(0f, 3.4f, -1.6f), new Vector3(22f, 10.6f, 0.35f), tile);
            Piece(station, "Fundo escuro dos trilhos", new Vector3(0f, -6.6f, 16f),
                new Vector3(22f, 0.15f, 36f), dark);
            foreach (int side in new[] { -1, 1 })
            {
                Piece(station, "Parede de azulejo", new Vector3(side * 10.65f, 3.4f, 16f),
                    new Vector3(0.35f, 10.6f, 36f), tile);
                Piece(station, "Faixa de cobre", new Vector3(side * 10.43f, 2.2f, 16f),
                    new Vector3(0.10f, 0.13f, 34f), copper);
                for (float z = 2f; z < 33f; z += 5f)
                {
                    Piece(station, "Coluna da estação", new Vector3(side * 10.39f, 3.2f, z),
                        new Vector3(0.32f, 10.4f, 0.34f), metal);
                    Lamp(station, new Vector3(side * 9.8f, 1.15f, z), amber);
                }
            }

            for (float z = 5f; z <= 29f; z += 6f)
            {
                Piece(station, "Viga suspensa", new Vector3(0f, 7.2f, z), new Vector3(21f, 0.24f, 0.42f), copper);
                Rotor(station, new Vector3(z % 4f < 2f ? -4f : 4f, 6.45f, z), metal, copper);
            }

            // A via principal parece convidativa. As marcas mais discretas apontam o desvio à esquerda.
            for (float z = 8f; z <= 15f; z += 1.5f)
                Piece(station, "Luz da via central", new Vector3(0f, 0.016f, z), new Vector3(0.20f, 0.025f, 0.6f), amber);
            for (float x = -1.5f; x >= -6f; x -= 1.1f)
                Piece(station, "Marcação do desvio", new Vector3(x, 0.018f, 7.15f), new Vector3(0.55f, 0.025f, 0.19f), teal);
            for (float z = 8.7f; z < 18f; z += 1.25f)
                Piece(station, "Borda do desvio", new Vector3(-6.72f, 0.02f, z), new Vector3(0.11f, 0.026f, 0.53f), teal);

            var bridge = UnityEngine.Object.FindAnyObjectByType<TemporaryBridge>();
            if (bridge == null)
                throw new InvalidOperationException("Ponte temporária ausente na Fase 2.");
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

        static void Rotor(Transform parent, Vector3 point, Material metal, Material copper)
        {
            var rotor = new GameObject("Ventilador suspenso", typeof(Spinner));
            rotor.transform.SetParent(parent, false);
            rotor.transform.position = point;
            Piece(rotor.transform, "Eixo", Vector3.zero, new Vector3(0.35f, 0.25f, 0.35f), copper);
            Piece(rotor.transform, "Pás", Vector3.zero, new Vector3(2.9f, 0.075f, 0.28f), metal);
            Piece(rotor.transform, "Pás", Vector3.zero, new Vector3(0.28f, 0.075f, 2.9f), metal);
            var motion = new SerializedObject(rotor.GetComponent<Spinner>());
            motion.FindProperty("degreesPerSecond").floatValue = 55f;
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

        static GameObject Piece(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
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
