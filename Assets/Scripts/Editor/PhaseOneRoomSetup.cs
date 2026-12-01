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
        static readonly Vector3 GalleryOffset = Vector3.left * 8.95f;
        static readonly Vector3 GalleryDoorway = new Vector3(-7.2f, 0f, 1f) + GalleryOffset;

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(PhaseOneGraphSetup.ScenePath);
            var floor = MaterialAt(FloorPath);
            var frame = MaterialAt(FramePath);
            Transform layout = Required("N0 - Entrada e checkpoint").transform.parent;
            var carpet = PhaseOneInterior.Finish("Carpete de linho", new Color(0.57f, 0.43f, 0.28f),
                new Color(0.90f, 0.78f, 0.57f), woven: true);
            var stone = PhaseOneInterior.Finish("Ardósia", new Color(0.16f, 0.21f, 0.21f),
                new Color(0.37f, 0.40f, 0.34f));
            var moss = PhaseOneInterior.Finish("Musgo", new Color(0.20f, 0.28f, 0.13f),
                new Color(0.53f, 0.55f, 0.24f));

            Surface("N0 - Entrada e checkpoint", 2.5f, 7f, 29.75f, 0f, floor, -5.875f);
            Surface("N2 - Aproximacao da falsa saida", 6.5f, 1f, 3.6f, 0f, carpet, 4.75f);
            var stepA = Surface("N3 - Plataforma A", 7.5f, 3f, 3.2f, 0.25f, stone, -5.25f);
            var falseFloor = Ramp("T0 - Chao falso - ceder ao pisar [DS08]", 4.75f, 7f, 20f, carpet);
            if (!falseFloor.TryGetComponent(out CrumblingFloor trap))
                trap = falseFloor.AddComponent<CrumblingFloor>();
            var crumble = new SerializedObject(trap);
            crumble.FindProperty("delay").floatValue = 0.24f;
            crumble.FindProperty("shake").floatValue = 0f;
            crumble.FindProperty("reactToAirbornePlayers").boolValue = true;
            crumble.ApplyModifiedPropertiesWithoutUndo();
            var stepB = Surface("N4 - Plataforma B [exige pulo duplo - calibrar]", 11f, 4f, 3.2f, 1.90f, stone, -5.25f);
            var stepC = Surface("N5 - Plataforma C", 15.55f, 5.1f, 3.2f, 3.55f, stone, -5.25f);
            Surface("N6 - Patamar final", 24.5f, 9f, 18f, 3.55f, floor);
            Transform interior = BuildInterior(layout, frame);
            RehangLibraryDecor();
            Marker("Estante - Fundo oeste 2", -10.9f, 0.15f, 5.3f);
            Marker("Estante - Fundo oeste 3", -14.6f, 0.15f, 5.3f);
            Marker("Estante - Balcao oeste z3", -18.3f, 0.15f, 5.3f);
            PhaseOneInterior.AddStone(stepA, interior, stone, moss, 1);
            PhaseOneInterior.AddStone(stepB, interior, stone, moss, 2);
            PhaseOneInterior.AddStone(stepC, interior, stone, moss, 3);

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
            portal.transform.SetPositionAndRotation(new Vector3(0f, 4.95f, 27.65f), Quaternion.identity);
            portal.transform.localScale = new Vector3(2.4f, 3.4f, 0.4f);
            portal.GetComponent<Renderer>().sharedMaterial = frame;

            var brass = MaterialAt(HandlePath);
            var existingRoom = layout.Find(RoomName);
            if (existingRoom != null)
                UnityEngine.Object.DestroyImmediate(existingRoom.gameObject);
            Transform room = new GameObject(RoomName).transform;
            room.SetParent(layout, false);
            BuildRoom(room, frame, brass);
            FurnishRoom(room, floor, frame, brass, carpet);
            room.rotation = Quaternion.Euler(0f, -90f, 0f);
            room.position = GalleryDoorway - room.rotation * new Vector3(-7.11f, 0f, 2.28f);
            DressCorridor(interior, frame, brass, carpet);
            ConfigureBoundaries(layout);

            var pickup = Required("N1 - Coletavel pulo duplo [DS10]");
            pickup.transform.position = room.TransformPoint(new Vector3(-8.05f, 1.27f, 5.21f));
            pickup.GetComponent<SphereCollider>().radius = 0.76f;
            PowerRelic.Dress(pickup, speed: false);
            var pickupLight = Required("Luz - N1 - Coletavel pulo duplo [DS10]").GetComponent<Light>();
            pickupLight.transform.position = room.TransformPoint(new Vector3(-8f, 1.8f, 4.9f));
            pickupLight.range = 2f;
            pickupLight.shadows = LightShadows.Hard;

            Required("N1 Coletavel").transform.position = room.TransformPoint(new Vector3(-8.05f, 0f, 4.58f));
            Marker("N2 Isca", 4.75f, 0f, 6.5f);
            Marker("T0 Chao falso", 4.75f, 1.775f, 13.5f);
            Marker("N3 Plataforma A", -5.25f, 0.25f, 7.5f);
            Marker("N4 Plataforma B", -5.25f, 1.90f, 11f);
            Marker("N5 Plataforma C", -5.25f, 3.55f, 15.55f);
            Marker("N6 Patamar final", 0f, 3.55f, 26f);
            Marker("N7 Conclusao", 0f, 3.55f, 27.65f);
            Physics.SyncTransforms();
            PhaseOneGraphSetup.SetupActiveScene();

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Não foi possível salvar a Fase 1.");
            AssetDatabase.SaveAssets();
        }

        static GameObject Surface(string name, float z, float length, float width, float y, Material material, float x = 0f)
        {
            var surface = Required(name);
            surface.transform.SetPositionAndRotation(new Vector3(x, y - 0.25f, z), Quaternion.identity);
            surface.transform.localScale = new Vector3(width, 0.5f, length);
            surface.GetComponent<Renderer>().sharedMaterial = material;
            return surface;
        }

        static Transform BuildInterior(Transform layout, Material trim)
        {
            const string name = "Interior da biblioteca";
            Transform old = layout.Find(name);
            if (old != null)
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            var inside = new GameObject(name).transform;
            inside.SetParent(layout, false);
            var plaster = PhaseOneInterior.Finish("Reboco ocre", new Color(0.36f, 0.24f, 0.11f),
                new Color(0.61f, 0.45f, 0.23f));
            var ceiling = PhaseOneInterior.Finish("Teto fumê", new Color(0.13f, 0.095f, 0.067f),
                new Color(0.26f, 0.18f, 0.11f));
            var darkness = PhaseOneInterior.Finish("Preto do vão", Color.black,
                Color.black, unlit: true);
            var lamp = PhaseOneInterior.Finish("Vidro âmbar", new Color(0.82f, 0.49f, 0.21f),
                Color.white, unlit: true);

            Wall("Limite inicial", new Vector3(-4.25f, 4.6f, -1.15f), new Vector3(33.5f, 9.7f, 0.4f), plaster);
            foreach (int side in new[] { -1, 1 })
            {
                Wall(side < 0 ? "Limite esquerdo" : "Limite direito", new Vector3(side < 0 ? -13.4f : 12.15f, 4.6f, side < 0 ? 17.65f : 14.1f),
                    new Vector3(0.4f, 9.7f, side < 0 ? 23.5f : 30.5f), plaster);
                Block(inside, "Rodapé", new Vector3(side * 11.9f, 0.15f, 9.5f), new Vector3(0.10f, 0.3f, 39f), trim, false);
                Block(inside, "Painel do vão", new Vector3(side * 9f, -2.8f, 17.65f),
                    new Vector3(0.15f, 5.4f, 23.3f), darkness, false);
                for (float z = 2f; z < 29f; z += 6.5f)
                {
                    Block(inside, "Pilastro", new Vector3(side * 11.9f, 4.65f, z),
                        new Vector3(0.13f, 9.3f, 0.25f), trim, false);
                    LowLight(inside, new Vector3(side * 11.85f, 0.92f, z + 0.65f), lamp);
                }
            }

            Block(inside, "Teto fechado", new Vector3(0f, 9.48f, 4.5f), new Vector3(27f, 0.35f, 50f), ceiling, false);
            Block(inside, "Parede do portal", new Vector3(0f, 4.65f, 29.38f), new Vector3(25f, 9.3f, 0.3f), plaster, false);
            Block(inside, "Escuridão sob as rotas", new Vector3(0f, -1.25f, 17.65f), new Vector3(18.15f, 0.15f, 23.3f), darkness, false);
            Block(inside, "Parede externa da galeria", new Vector3(-20.9f, 1.9f, 2.5f),
                new Vector3(0.25f, 3.8f, 7.3f), plaster);
            Block(inside, "Parede atrás das estantes", new Vector3(-15.15f, 1.9f, 6.1f),
                new Vector3(11.5f, 3.8f, 0.25f), plaster);
            Block(inside, "Fechamento do vão", new Vector3(0f, -0.7f, 29.25f),
                new Vector3(18.2f, 1.4f, 0.2f), darkness, false);
            return inside;
        }

        static void DressCorridor(Transform parent, Material wood, Material brass, Material carpet)
        {
            var plaster = PhaseOneInterior.Finish("Reboco ocre", Color.black, Color.white);
            var ceiling = PhaseOneInterior.Finish("Teto fumê", Color.black, Color.white);
            var lamp = PhaseOneInterior.Finish("Vidro âmbar", Color.white, Color.white, unlit: true);
            var canvas = PhaseOneInterior.Finish("Óleo azul da galeria", new Color(0.13f, 0.28f, 0.35f),
                new Color(0.32f, 0.55f, 0.61f), unlit: true);
            var detail = PhaseOneInterior.Finish("Óleo dourado da galeria", new Color(0.84f, 0.60f, 0.34f),
                Color.white, unlit: true);

            var gallery = new GameObject("Galeria lateral").transform;
            gallery.SetParent(parent, false);
            Block(gallery, "Parede da galeria", new Vector3(-6.8f, 1.85f, 3.45f),
                new Vector3(10.2f, 3.7f, 0.2f), plaster);
            Block(gallery, "Forro da galeria", new Vector3(-6.8f, 3.77f, 1.2f),
                new Vector3(10.2f, 0.18f, 4.5f), ceiling, false);
            Block(gallery, "Rodapé da galeria", new Vector3(-6.8f, 0.15f, 3.28f),
                new Vector3(10.2f, 0.28f, 0.15f), wood, false);
            Block(gallery, "Passadeira da galeria", new Vector3(-4.36f, 0.007f, 1f),
                new Vector3(5.5f, 0.016f, 1.12f), carpet, false);
            Block(gallery, "Fechamento junto à sala", new Vector3(-9.46f, 1.85f, -0.72f),
                new Vector3(4.5f, 3.7f, 0.14f), wood);
            Block(gallery, "Fechamento acima da sala", new Vector3(-7.18f, 3.15f, 1.2f),
                new Vector3(0.16f, 1.17f, 4.5f), plaster);
            Block(gallery, "Fechamento junto ao batente", new Vector3(-7.18f, 1.29f, 3.32f),
                new Vector3(0.16f, 2.58f, 0.33f), wood);

            for (int i = 0; i < 3; i++)
            {
                float x = -2.35f - i * 1.82f;
                Block(gallery, "Moldura da galeria", new Vector3(x, 1.85f, -0.91f),
                    new Vector3(1.35f, 0.96f, 0.10f), wood, false);
                Block(gallery, "Tela a óleo", new Vector3(x, 1.85f, -0.847f),
                    new Vector3(1.17f, 0.77f, 0.04f), canvas, false);
                Block(gallery, "Horizonte da pintura", new Vector3(x, 1.67f, -0.817f),
                    new Vector3(0.95f, 0.14f, 0.022f), detail, false);
                var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                UnityEngine.Object.DestroyImmediate(moon.GetComponent<Collider>());
                moon.name = "Lua pintada";
                moon.transform.SetParent(gallery, false);
                moon.transform.localPosition = new Vector3(x + (i - 1) * 0.26f, 1.97f, -0.812f);
                moon.transform.localScale = new Vector3(0.22f, 0.22f, 0.025f);
                moon.GetComponent<Renderer>().sharedMaterial = detail;
                LowLight(gallery, new Vector3(x, 1.08f, -0.75f), lamp);
                LowLight(gallery, new Vector3(x, 0.62f, 3.15f), lamp);
            }
            Block(gallery, "Travessa junto às estantes", new Vector3(-1.7f, 3.53f, 1.2f),
                new Vector3(0.28f, 0.45f, 4.4f), wood, false);
            Block(gallery, "Moldura junto às estantes", new Vector3(-1.7f, 1.76f, 3.34f),
                new Vector3(0.26f, 3.52f, 0.23f), wood, false);
            gallery.localPosition = GalleryOffset;
            Block(parent, "Alizar da sala", GalleryDoorway + new Vector3(0.14f, 2.48f, 0f),
                new Vector3(0.14f, 0.24f, 1.65f), wood, false);
            Block(parent, "Friso de latão da sala", GalleryDoorway + new Vector3(0.22f, 2.46f, 0f),
                new Vector3(0.04f, 0.045f, 1.46f), brass, false);
            LowLight(parent, GalleryDoorway + new Vector3(0.25f, 2.72f, 0f), lamp);
        }

        static void RehangLibraryDecor()
        {
            // Move os grupos inteiros para conservar as instâncias, rotações e animações originais.
            Marker("Livros flutuantes - Fase 1 oeste", -6.5f, 5.1f, 8.2f);
            Marker("Livros flutuantes - Fase 1 leste", 7.2f, 5.2f, 10f);
            Marker("Livros flutuantes - Fase 1 patamar oeste", -7f, 6.25f, 21.3f);
            Marker("Livros flutuantes - Fase 1 alem da porta oeste", -4.8f, 6.6f, 26.2f);
            Marker("Livros flutuantes - Fase 1 alem da porta leste", 5.7f, 6.4f, 26.8f);
            var clock = Required("Relogio - Fase 1 horizonte");
            clock.transform.SetPositionAndRotation(new Vector3(-4.45f, 7.27f, 28.1f), Quaternion.identity);
            var clockMotion = new SerializedObject(clock.GetComponent<Spinner>());
            clockMotion.FindProperty("degreesPerSecond").floatValue = 0f;
            clockMotion.ApplyModifiedPropertiesWithoutUndo();
            Marker("Relogio - Fase 1 oeste", -8.2f, 5.6f, 15.5f);
            Marker("Paginas flutuantes - Fase 1 relogio", -4.45f, 7.27f, 27.15f);
            Marker("Particulas de sonho - Fase 1 oeste", -7f, 3.6f, 13.8f);
            Marker("Particulas de sonho - Fase 1 fundo", 0f, 5f, 26.8f);
            Marker("Particulas de sonho - Fase 1 ceu", 0f, 7.6f, 14.5f);

            foreach (var shelf in UnityEngine.Object.FindObjectsByType<Transform>())
            {
                if (!shelf.name.StartsWith("Estante - ", StringComparison.Ordinal))
                    continue;
                Vector3 p = shelf.position;
                if (Mathf.Abs(p.x) < 11f)
                    continue;
                shelf.position = new Vector3(Mathf.Sign(p.x) * 10.8f, Mathf.Max(0.15f, p.y), Mathf.Min(28.6f, p.z));
            }
        }

        static void Wall(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject wall = Required(name);
            wall.transform.SetPositionAndRotation(position, Quaternion.identity);
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = material;
        }

        static void LowLight(Transform parent, Vector3 position, Material material)
        {
            Block(parent, "Arandela baixa", position, new Vector3(0.14f, 0.12f, 0.5f), material, false);
            var source = new GameObject("Luz baixa âmbar", typeof(Light));
            source.transform.SetParent(parent, false);
            source.transform.position = new Vector3(position.x * 0.94f, position.y, position.z);
            var light = source.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.36f);
            light.range = 5.2f;
            light.intensity = 1.75f;
            light.shadows = LightShadows.None;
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
            Boundary(bounds, "Oeste da galeria", new Vector3(-11.5f, 2f, 2.25f) + GalleryOffset, new Vector3(0.5f, 12f, 7.5f));
            Boundary(bounds, "Oeste", new Vector3(-9.25f, 2f, 17.75f), new Vector3(0.5f, 12f, 23.5f));
            Boundary(bounds, "Leste", new Vector3(9.25f, 2f, 14f), new Vector3(0.5f, 12f, 31f));
            Boundary(bounds, "Atrás", new Vector3(-4.25f, 2f, -1.25f), new Vector3(33.5f, 12f, 0.5f));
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

        static void FurnishRoom(Transform room, Material darkWood, Material wood, Material brass, Material carpet)
        {
            Block(room, "Tapete da sala", new Vector3(-6.97f, 0.008f, 3.98f),
                new Vector3(1.65f, 0.02f, 2.3f), carpet, false);
            Block(room, "Tampo do aparador", new Vector3(-8.04f, 0.82f, 5.35f),
                new Vector3(1.12f, 0.12f, 0.77f), wood);
            Block(room, "Corpo do aparador", new Vector3(-8.04f, 0.49f, 5.35f),
                new Vector3(1.02f, 0.55f, 0.66f), darkWood);
            foreach (float x in new[] { -8.43f, -7.64f })
                foreach (float z in new[] { 5.08f, 5.62f })
                    Block(room, "Pé do aparador", new Vector3(x, 0.13f, z),
                        new Vector3(0.09f, 0.26f, 0.09f), wood, false);
            foreach (float y in new[] { 0.38f, 0.64f })
            {
                Block(room, "Frente da gaveta", new Vector3(-8.04f, y, 5.011f),
                    new Vector3(0.93f, 0.20f, 0.04f), wood, false);
                Block(room, "Puxador de latão", new Vector3(-8.04f, y, 4.976f),
                    new Vector3(0.23f, 0.041f, 0.043f), brass, false);
            }
            Block(room, "Suporte do coletável", new Vector3(-8.05f, 0.90f, 5.21f),
                new Vector3(0.53f, 0.045f, 0.46f), brass, false);

            Block(room, "Armário baixo", new Vector3(-5.45f, 0.45f, 5.37f),
                new Vector3(1.07f, 0.90f, 0.74f), darkWood);
            Block(room, "Tampo do armário", new Vector3(-5.45f, 0.93f, 5.37f),
                new Vector3(1.16f, 0.075f, 0.81f), wood, false);
            Block(room, "Portinhola do armário", new Vector3(-5.45f, 0.51f, 4.98f),
                new Vector3(0.87f, 0.65f, 0.056f), wood, false);
            Block(room, "Puxador do armário", new Vector3(-5.27f, 0.54f, 4.93f),
                new Vector3(0.062f, 0.18f, 0.05f), brass, false);
            for (int i = 0; i < 3; i++)
                Block(room, "Caixa de arquivo", new Vector3(-5.76f + i * 0.31f, 1.15f, 5.43f),
                    new Vector3(0.24f, 0.35f + i * 0.035f, 0.39f), i == 1 ? darkWood : wood, false);

            var amber = PhaseOneInterior.Finish("Vidro âmbar", Color.white, Color.white, unlit: true);
            Block(room, "Base do abajur", new Vector3(-6.03f, 1.01f, 5.68f),
                new Vector3(0.20f, 0.077f, 0.14f), brass, false);
            Block(room, "Haste do abajur", new Vector3(-6.03f, 1.19f, 5.68f),
                new Vector3(0.037f, 0.34f, 0.04f), brass, false);
            Block(room, "Cúpula do abajur", new Vector3(-6.03f, 1.40f, 5.68f),
                new Vector3(0.26f, 0.17f, 0.22f), amber, false);
            var light = new GameObject("Luz do abajur", typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(room, false);
            light.transform.localPosition = new Vector3(-6.03f, 1.34f, 5.59f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.46f);
            light.intensity = 1.5f;
            light.range = 3.6f;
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
