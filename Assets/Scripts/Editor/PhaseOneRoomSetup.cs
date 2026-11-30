using System;
using System.Linq;
using Dreamscape.Hazards;
using Dreamscape.Phases;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    public static class PhaseOneRoomSetup
    {
        const string FloorPath = "Assets/Design/Fases/Kit_MadeiraEscura.mat";
        const string FramePath = "Assets/Design/Fases/Kit_Madeira.mat";
        const string HandlePath = "Assets/Design/Fases/Kit_Latao.mat";
        const string RoomName = "Sala de manutenção";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(PhaseOneGraphSetup.ScenePath);
            var floor = MaterialAt(FloorPath);
            var frame = MaterialAt(FramePath);
            Transform layout = Required("N0 - Entrada e checkpoint").transform.parent;

            Surface("N0 - Entrada e checkpoint", 3f, 6f, 18f, 0f, floor);
            Surface("N2 - Aproximacao da falsa saida", 7.5f, 3f, 7f, 0f, floor);
            Surface("N3 - Plataforma A", 10.5f, 3f, 7f, 0f, floor);
            var falseFloor = Surface("T0 - Chao falso - ceder ao pisar [DS08]", 14.5f, 5f, 7f, 0f, floor);
            if (!falseFloor.TryGetComponent(out CrumblingFloor trap))
                trap = falseFloor.AddComponent<CrumblingFloor>();
            var crumble = new SerializedObject(trap);
            crumble.FindProperty("delay").floatValue = 0.1f;
            crumble.FindProperty("shake").floatValue = 0f;
            crumble.FindProperty("reactToAirbornePlayers").boolValue = true;
            crumble.ApplyModifiedPropertiesWithoutUndo();
            Ramp("N4 - Plataforma B [exige pulo duplo - calibrar]", 17f, 18.35f, floor);
            Ramp("N5 - Plataforma C", 18.35f, 23f, floor);
            Surface("N6 - Patamar final", 26f, 6f, 18f, 2f, floor);

            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                if (label.gameObject.scene == scene)
                    label.gameObject.SetActive(false);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name.StartsWith("Pista azul - mesma marca", StringComparison.Ordinal))
                        child.gameObject.SetActive(false);

            Required("Luz - T0 - Chao falso - ceder ao pisar [DS08]").SetActive(false);
            var exitLight = Required("Luz - N7 - Porta de conclusao [transicao DS13]").GetComponent<Light>();
            exitLight.color = new Color(0.45f, 0.62f, 0.95f);
            exitLight.intensity = 0.8f;
            Required("N7 - Porta de conclusao [transicao DS13]").GetComponent<Renderer>().sharedMaterial = frame;

            var existingRoom = layout.Find(RoomName);
            if (existingRoom != null)
                UnityEngine.Object.DestroyImmediate(existingRoom.gameObject);
            Transform room = new GameObject(RoomName).transform;
            room.SetParent(layout, false);
            BuildRoom(room, frame, MaterialAt(HandlePath));
            ConfigureBoundaries(layout);

            Required("N1 - Coletavel pulo duplo [DS10]").transform.position = new Vector3(-8.05f, 0.85f, 5.1f);
            var pickupLight = Required("Luz - N1 - Coletavel pulo duplo [DS10]").GetComponent<Light>();
            pickupLight.transform.position = new Vector3(-8f, 1.8f, 4.9f);
            pickupLight.range = 2f;
            pickupLight.shadows = LightShadows.Hard;

            Marker("N1 Coletavel", -8.05f, 0f, 5.1f);
            Marker("N2 Isca", 0f, 0f, 7.5f);
            Marker("T0 Chao falso", 0f, 0f, 14.5f);
            Marker("N3 Plataforma A", 0f, 0f, 10.5f);
            Marker("N4 Plataforma B", 0f, RampHeight(17.6f), 17.6f);
            Marker("N5 Plataforma C", 0f, RampHeight(20.6f), 20.6f);

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Não foi possível salvar a Fase 1.");
        }

        static GameObject Surface(string name, float z, float length, float width, float y, Material material)
        {
            var surface = Required(name);
            surface.transform.SetPositionAndRotation(new Vector3(0f, y - 0.25f, z), Quaternion.identity);
            surface.transform.localScale = new Vector3(width, 0.5f, length);
            surface.GetComponent<Renderer>().sharedMaterial = material;
            return surface;
        }

        static float RampHeight(float z) => Mathf.Lerp(0f, 2f, (z - 17f) / 6f);

        static void Ramp(string name, float start, float end, Material material)
        {
            var ramp = Required(name);
            Vector3 a = new Vector3(0f, RampHeight(start), start);
            Vector3 b = new Vector3(0f, RampHeight(end), end);
            Vector3 rise = b - a;
            Quaternion slope = Quaternion.Euler(-Mathf.Atan2(rise.y, rise.z) * Mathf.Rad2Deg, 0f, 0f);
            ramp.transform.SetPositionAndRotation((a + b) * 0.5f - slope * Vector3.up * 0.25f, slope);
            ramp.transform.localScale = new Vector3(7f, 0.5f, rise.magnitude);
            ramp.GetComponent<Renderer>().sharedMaterial = material;
        }

        static void ConfigureBoundaries(Transform layout)
        {
            const string name = "Limites invisíveis da Fase 1";
            Transform old = layout.Find(name);
            if (old != null)
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            var bounds = new GameObject(name).transform;
            bounds.SetParent(layout, false);
            Boundary(bounds, "Oeste", new Vector3(-9.25f, 2f, 14.5f), new Vector3(0.5f, 12f, 29.5f));
            Boundary(bounds, "Leste", new Vector3(9.25f, 2f, 14.5f), new Vector3(0.5f, 12f, 29.5f));
            Boundary(bounds, "Atrás", new Vector3(0f, 2f, -0.25f), new Vector3(18f, 12f, 0.5f));
            Boundary(bounds, "Fundo", new Vector3(0f, 2f, 29.25f), new Vector3(18f, 12f, 0.5f));

            var zone = Required("Zona de queda [DS07 - restaurar mundo e poder]");
            var settings = new SerializedObject(zone.GetComponent<PhaseFallZone>());
            settings.FindProperty("checkPlayerBelowHeight").boolValue = true;
            settings.FindProperty("fallbackHeight").floatValue = -6f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Boundary(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var boundary = new GameObject(name);
            boundary.transform.SetParent(parent, false);
            boundary.transform.position = position;
            boundary.AddComponent<BoxCollider>().size = size;
        }

        static void BuildRoom(Transform room, Material wood, Material brass)
        {
            Block(room, "Parede oeste", new Vector3(-8.7f, 1.25f, 4.05f), new Vector3(0.16f, 2.5f, 3.7f), wood);
            Block(room, "Parede leste", new Vector3(-4.8f, 1.25f, 4.05f), new Vector3(0.16f, 2.5f, 3.7f), wood);
            Block(room, "Parede do fundo", new Vector3(-6.75f, 1.25f, 5.85f), new Vector3(4.06f, 2.5f, 0.16f), wood);
            Block(room, "Teto", new Vector3(-6.75f, 2.55f, 4.04f), new Vector3(4.06f, 0.2f, 3.76f), wood);
            Block(room, "Batente esquerdo", new Vector3(-8.23f, 1.25f, 2.28f), new Vector3(1.1f, 2.5f, 0.2f), wood);
            Block(room, "Batente direito", new Vector3(-5.65f, 1.25f, 2.28f), new Vector3(1.84f, 2.5f, 0.2f), wood);
            Block(room, "Travessa", new Vector3(-7.13f, 2.37f, 2.28f), new Vector3(1.35f, 0.26f, 0.2f), wood);

            var hinge = new GameObject("Porta entreaberta").transform;
            hinge.SetParent(room, false);
            hinge.position = new Vector3(-7.66f, 0f, 2.3f);
            hinge.rotation = Quaternion.Euler(0f, -8f, 0f);
            var hitbox = hinge.gameObject.AddComponent<BoxCollider>();
            hitbox.center = new Vector3(0.55f, 1.11f, 0f);
            hitbox.size = new Vector3(1.1f, 2.12f, 0.12f);
            hinge.gameObject.AddComponent<PhaseRoomDoor>();
            Block(hinge, "Folha de madeira", hitbox.center, hitbox.size, wood, false);
            Block(hinge, "Maçaneta", new Vector3(0.96f, 1.05f, -0.10f), new Vector3(0.15f, 0.08f, 0.13f), brass, false);

            Block(hinge, "Placa de interação", new Vector3(0.83f, 1.38f, -0.077f), new Vector3(0.23f, 0.25f, 0.035f), brass, false);
            var hint = new GameObject("Tecla E");
            hint.transform.SetParent(hinge, false);
            hint.transform.localPosition = new Vector3(0.83f, 1.38f, -0.102f);
            var label = hint.AddComponent<TextMesh>();
            label.text = "E";
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 48;
            label.characterSize = 0.038f;
            label.color = new Color(0.12f, 0.08f, 0.04f);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.GetComponent<Renderer>().sharedMaterial = label.font.material;
        }

        static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = true)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid)
                UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
        }

        static void Marker(string name, float x, float y, float z) =>
            Required(name).transform.position = new Vector3(x, y, z);

        static GameObject Required(string name) => UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .FirstOrDefault(item => item.name == name)?.gameObject ??
            throw new InvalidOperationException($"Objeto da Fase 1 ausente: {name}");

        static Material MaterialAt(string path) => AssetDatabase.LoadAssetAtPath<Material>(path) ??
            throw new InvalidOperationException($"Material da Fase 1 ausente: {path}");
    }
}
