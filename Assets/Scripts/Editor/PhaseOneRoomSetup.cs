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
            var step = MaterialAt("Assets/Design/DS02/Seguro.mat");
            var frame = MaterialAt(FramePath);
            Transform layout = Required("N0 - Entrada e checkpoint").transform.parent;

            Surface("N0 - Entrada e checkpoint", 3f, 6f, 18f, 0f, floor);
            Surface("N2 - Aproximacao da falsa saida", 6.5f, 1f, 3.6f, 0f, floor, 4.75f);
            Surface("N3 - Plataforma A", 7.5f, 3f, 4f, 0.25f, step, -5.5f);
            var falseFloor = Ramp("T0 - Chao falso - ceder ao pisar [DS08]", 4.75f, 7f, 20f, floor);
            if (!falseFloor.TryGetComponent(out CrumblingFloor trap))
                trap = falseFloor.AddComponent<CrumblingFloor>();
            var crumble = new SerializedObject(trap);
            crumble.FindProperty("delay").floatValue = 0.24f;
            crumble.FindProperty("shake").floatValue = 0f;
            crumble.FindProperty("reactToAirbornePlayers").boolValue = true;
            crumble.ApplyModifiedPropertiesWithoutUndo();
            Surface("N4 - Plataforma B [exige pulo duplo - calibrar]", 11f, 4f, 4f, 1.90f, step, -5.5f);
            Surface("N5 - Plataforma C", 16.5f, 7f, 4f, 3.55f, step, -5.5f);
            Surface("N6 - Patamar final", 24.5f, 9f, 18f, 3.55f, floor);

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
            exitLight.transform.position = new Vector3(0f, 7.35f, 28f);
            var portal = Required("N7 - Porta de conclusao [transicao DS13]");
            portal.transform.position = new Vector3(0f, 5.05f, 28f);
            portal.GetComponent<Renderer>().sharedMaterial = frame;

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
            Marker("N2 Isca", 4.75f, 0f, 6.5f);
            Marker("T0 Chao falso", 4.75f, 1.775f, 13.5f);
            Marker("N3 Plataforma A", -5.5f, 0.25f, 7.5f);
            Marker("N4 Plataforma B", -5.5f, 1.90f, 11f);
            Marker("N5 Plataforma C", -5.5f, 3.55f, 16.5f);
            Marker("N6 Patamar final", 0f, 3.55f, 26f);
            Marker("N7 Conclusao", 0f, 3.55f, 28f);
            PhaseOneGraphSetup.SetupActiveScene();

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Não foi possível salvar a Fase 1.");
        }

        static GameObject Surface(string name, float z, float length, float width, float y, Material material, float x = 0f)
        {
            var surface = Required(name);
            surface.transform.SetPositionAndRotation(new Vector3(x, y - 0.25f, z), Quaternion.identity);
            surface.transform.localScale = new Vector3(width, 0.5f, length);
            surface.GetComponent<Renderer>().sharedMaterial = material;
            return surface;
        }

        static GameObject Ramp(string name, float x, float start, float end, Material material)
        {
            var ramp = Required(name);
            Vector3 a = new Vector3(x, 0f, start);
            Vector3 b = new Vector3(x, 3.55f, end);
            Vector3 rise = b - a;
            Quaternion slope = Quaternion.Euler(-Mathf.Atan2(rise.y, rise.z) * Mathf.Rad2Deg, 0f, 0f);
            ramp.transform.SetPositionAndRotation((a + b) * 0.5f - slope * Vector3.up * 0.25f, slope);
            ramp.transform.localScale = new Vector3(3.6f, 0.5f, rise.magnitude);
            ramp.GetComponent<Renderer>().sharedMaterial = material;
            return ramp;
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
