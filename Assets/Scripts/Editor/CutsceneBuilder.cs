using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dreamscape.Cutscenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Monta as cutscenes de abertura (o aluno cochila no pufe da biblioteca da UNIFOR) e de final (acorda e dá de
    /// cara com a Moema, a ema) e as põe no fim da lista de build. O roteiro inteiro está aqui, em keyframes.
    /// </summary>
    public static class CutsceneBuilder
    {
        const string Folder = "Assets/Design/Cutscenes";
        static readonly Vector3 Pufe = new Vector3(1.5f, 0f, 2.5f);
        static float seatTop = 0.45f;

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // altura em que o aluno fica (raiz) para o quadril sentado cair no topo do pufe, e a altura do rosto sentado
        static (float rootY, float faceY) Seat(Animator student)
        {
            student.Rebind();
            student.Update(0f);
            float hip = student.GetBoneTransform(HumanBodyBones.Hips).position.y - student.transform.position.y;
            float head = student.GetBoneTransform(HumanBodyBones.Head).position.y - student.transform.position.y;
            const float drop = HumanPoses.SitDrop;
            float rootY = seatTop + 0.06f - (hip - drop);
            return (rootY, seatTop + 0.06f + (head - hip) * 0.95f);
        }

        public static string BuildAll() => BuildIntro() + "\n" + BuildFinal() + "\n" + AddToBuild();

        // ------------------------------------------------------------------ abertura

        public static string BuildIntro()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var set = Library(evening: true);
            var cam = MakeCamera();
            var (realVol, dreamVol) = Volumes(evening: true);
            var student = Student();
            var (rootY, faceY) = Seat(student);
            var notebook = Prop("Assets/Art/Characters/Protagonist/Notebook.fbx", "Caderno", 0.32f);
            notebook.transform.SetPositionAndRotation(Pufe + new Vector3(0.45f, seatTop + 0.02f, 0.05f), Quaternion.Euler(0, 20, 0));
            var dreamingBooks = DreamingBooks(set);

            var d = new GameObject("Diretor da cutscene").AddComponent<CutsceneDirector>();
            var so = new SerializedObject(d);
            so.FindProperty("duration").floatValue = 31f;
            so.FindProperty("exit").enumValueIndex = (int)CutsceneExit.FirstPhase;
            so.FindProperty("shotCamera").objectReferenceValue = cam;
            so.FindProperty("dreamVolume").objectReferenceValue = dreamVol;

            Vector3 face = Pufe + new Vector3(0f, faceY, 0f);
            Vector3 seat = Pufe + new Vector3(0f, rootY, 0.05f);
            Cams(so, new[]
            {
                Cam(0f, new Vector3(-5.5f, 2.4f, -4.2f), Pufe + Vector3.up * 0.8f, 50f),
                Cam(6f, new Vector3(-4.3f, 2.0f, -3.0f), Pufe + Vector3.up * 0.8f, 46f),
                Cam(6.02f, new Vector3(-0.7f, 1.25f, 1.1f), face, 42f),
                Cam(11f, new Vector3(-0.45f, 1.15f, 1.55f), face, 40f),
                Cam(11.02f, Pufe + new Vector3(0.05f, 1.05f, -1.15f), face, 34f),
                Cam(16f, Pufe + new Vector3(0.02f, 1.0f, -0.85f), face, 30f),
                Cam(16.02f, Pufe + new Vector3(1.15f, 0.35f, -1.05f), Pufe + new Vector3(0.45f, 0.15f, 0f), 42f),
                Cam(20f, Pufe + new Vector3(1.3f, 0.45f, -1.25f), Pufe + new Vector3(0.4f, 0.2f, 0f), 40f),
                Cam(20.02f, Pufe + new Vector3(0.1f, 3.1f, -0.4f), Pufe + new Vector3(0f, 0.5f, 0.05f), 48f),
                Cam(27f, Pufe + new Vector3(-0.4f, 2.4f, 0.4f), Pufe + new Vector3(0f, 0.5f, 0.05f), 40f),
                Cam(27.02f, new Vector3(-3.2f, 3.0f, -2.8f), Pufe + Vector3.up * 0.6f, 50f),
                Cam(31f, new Vector3(-4.2f, 3.6f, -3.8f), Pufe + Vector3.up * 0.6f, 50f),
            });

            Actors(so, new[]
            {
                (student, (Transform)null, new[] { P(0, "Sentado"), P(7f, "Bocejo", 1.2f), P(9.6f, "Sentado", 1.2f),
                    P(12f, "Cochilando", 3f), P(17.2f, "Deitado", 2.2f) },
                    new[] { M(0, seat, 180f) }, false),
                ((Animator)null, notebook.transform, new PoseKey[0],
                    new[] { M(0, notebook.transform.position, 20f), M(16.6f, notebook.transform.position, 20f),
                        M(17.4f, Pufe + new Vector3(0.75f, 0.02f, -0.35f), 70f, 0f, 0f) }, false),
            });

            Captions(so, new[]
            {
                C(1.2f, 5.6f, "UNIFOR  ·  Biblioteca  ·  18h47", "UNIFOR  ·  Library  ·  6:47 PM"),
                C(7.2f, 10.4f, "Três provas na mesma semana...", "Three exams in the same week..."),
                C(12.6f, 15.8f, "Só cinco minutinhos...", "Just five more minutes..."),
                C(28.6f, 31f, "DREAMSCAPE", "DREAMSCAPE"),
            });
            Floats(so, "blackFade", (0f, 1f), (1.3f, 0f), (27.6f, 0f), (29.6f, 1f), (31f, 1f));
            Floats(so, "dreamWeight", (0f, 0f), (18.5f, 0f), (25.5f, 1f), (31f, 1f));
            Activations(so, (20.5f, dreamingBooks));
            so.ApplyModifiedPropertiesWithoutUndo();

            return Save(scene, GameFlowNames.Intro);
        }

        // ------------------------------------------------------------------ final

        public static string BuildFinal()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Library(evening: false);
            var cam = MakeCamera();
            Volumes(evening: false);
            var student = Student();
            var (rootY, faceY) = Seat(student);
            var moema = Moema();
            var notebook = Prop("Assets/Art/Characters/Protagonist/Notebook.fbx", "Caderno", 0.32f);
            notebook.transform.SetPositionAndRotation(Pufe + new Vector3(0.75f, 0.02f, -0.35f), Quaternion.Euler(0, 70, 0));

            var d = new GameObject("Diretor da cutscene").AddComponent<CutsceneDirector>();
            var so = new SerializedObject(d);
            so.FindProperty("duration").floatValue = 47f;
            so.FindProperty("exit").enumValueIndex = (int)CutsceneExit.Ending;
            so.FindProperty("shotCamera").objectReferenceValue = cam;
            so.FindProperty("creditsStart").floatValue = 31f;

            Vector3 face = Pufe + new Vector3(0f, faceY, 0f);
            Vector3 seat = Pufe + new Vector3(0f, rootY, 0.05f);
            Vector3 moemaStop = new Vector3(0.0f, 0f, 1.15f);
            Cams(so, new[]
            {
                Cam(0f, Pufe + new Vector3(0.05f, 2.4f, -0.3f), Pufe + new Vector3(0f, 0.55f, 0.15f), 44f),
                Cam(5f, Pufe + new Vector3(0.05f, 2.1f, -0.45f), Pufe + new Vector3(0f, 0.55f, 0.15f), 40f),
                Cam(5.02f, Pufe + new Vector3(0f, 1.2f, -1.9f), face, 44f),
                Cam(9f, Pufe + new Vector3(0f, 1.15f, -1.6f), face, 42f),
                Cam(9.02f, Pufe + new Vector3(0.05f, 1.05f, -1.05f), face, 34f),
                Cam(13f, Pufe + new Vector3(0.05f, 1.05f, -0.95f), face, 32f),
                Cam(13.02f, Pufe + new Vector3(0.75f, 1.45f, 0.75f), moemaStop + Vector3.up * 0.9f + Vector3.left * 1.5f, 50f),
                Cam(19f, Pufe + new Vector3(0.7f, 1.4f, 0.6f), moemaStop + Vector3.up * 1.0f, 46f),
                Cam(19.02f, Pufe + new Vector3(0.02f, 1.05f, -0.95f), face, 32f),
                Cam(23f, Pufe + new Vector3(0.02f, 1.05f, -0.85f), face, 30f),
                Cam(23.02f, moemaStop + new Vector3(1.5f, 1.75f, -1.1f), moemaStop + Vector3.up * 1.65f, 40f),
                Cam(26.5f, moemaStop + new Vector3(1.3f, 1.75f, -0.95f), moemaStop + Vector3.up * 1.65f, 36f),
                Cam(26.52f, new Vector3(-3.4f, 2.1f, -2.6f), (Pufe + moemaStop) * 0.5f + Vector3.up * 0.8f, 46f),
                Cam(31f, new Vector3(-4.6f, 2.8f, -3.8f), (Pufe + moemaStop) * 0.5f + Vector3.up * 0.8f, 46f),
            });

            float toStudent = Quaternion.LookRotation(Pufe - moemaStop).eulerAngles.y;
            Actors(so, new[]
            {
                (student, (Transform)null, new[] { P(0, "Deitado"), P(5f, "Acordando", 2.5f), P(8.4f, "Sentado", 1f),
                    P(9.6f, "OlharEsquerda", 0.8f), P(11.2f, "OlharDireita", 1f), P(12.8f, "Sentado", 0.8f),
                    P(19.1f, "Susto", 0.35f), P(23.2f, "Sorriso", 1.6f) },
                    new[] { M(0, seat, 180f) }, false),
                (moema, (Transform)null, new PoseKey[0],
                    new[] { M(0, new Vector3(-7.5f, 0f, 0.6f), 90f), M(13.5f, new Vector3(-7.5f, 0f, 0.6f), 90f),
                        M(18.6f, moemaStop, toStudent), M(21f, moemaStop, toStudent - 22f), M(23f, moemaStop, toStudent + 12f),
                        M(25f, moemaStop, toStudent) }, true),
            });

            Captions(so, new[]
            {
                C(6.2f, 8.6f, "...", "..."),
                C(10f, 12.8f, "Foi... só um sonho?", "Was it... just a dream?"),
                C(19.6f, 22.6f, "MOEMA?!", "MOEMA?!"),
            });
            Floats(so, "whiteFlash", (0f, 1f), (2.2f, 0f));
            Floats(so, "blackFade", (0f, 0f), (29.2f, 0f), (30.8f, 1f), (47f, 1f));
            var lines = new[]
            {
                "DREAMSCAPE", "", "", "Um jogo de", "", "João Victor Feijó", "Nelson Prado", "João Paulo Del Vecchio", "", "",
                "Universidade de Fortaleza", "Ciência da Computação", "2026", "", "",
                "Participação especial", "", "Moema, a ema", "", "", "", "Obrigado por jogar!",
            };
            var credits = so.FindProperty("credits");
            credits.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) credits.GetArrayElementAtIndex(i).stringValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return Save(scene, GameFlowNames.Final);
        }

        static class GameFlowNames
        {
            public const string Intro = "Cutscene_Abertura";
            public const string Final = "Cutscene_Final";
        }

        // ------------------------------------------------------------------ cenário

        static Transform Library(bool evening)
        {
            var root = new GameObject("Biblioteca da UNIFOR").transform;
            var floor = Mat("Assets/Design/Fases/Kit_PisoTabuas.mat");
            var wood = Mat("Assets/Design/Fases/Kit_Madeira.mat");
            var darkWood = Mat("Assets/Design/Fases/Kit_MadeiraEscura.mat");
            var steel = Mat("Assets/Design/DS02/Interior/Aço da estação.mat");
            var wall = WallMaterial();
            var ceiling = Mat("Assets/Design/DS02/Interior/Teto fumê.mat");
            var carpet = Mat("Assets/Design/DS02/Interior/Carpete de linho.mat");

            Box(root, "Piso", new Vector3(0, -0.1f, 0), new Vector3(16f, 0.2f, 12f), floor);
            Box(root, "Teto", new Vector3(0, 4.1f, 0), new Vector3(16f, 0.2f, 12f), ceiling);
            Box(root, "Parede oeste", new Vector3(-8f, 2f, 0), new Vector3(0.2f, 4.2f, 12f), wall);
            Box(root, "Parede leste", new Vector3(8f, 2f, 0), new Vector3(0.2f, 4.2f, 12f), wall);
            Box(root, "Parede sul", new Vector3(0, 2f, -6f), new Vector3(16f, 4.2f, 0.2f), wall);
            Box(root, "Tapete", new Vector3(0.8f, 0.012f, 1.6f), new Vector3(5.5f, 0.02f, 3.6f), carpet);

            // parede de janelas (norte) com o céu do horário
            var sky = SkyMaterial(evening);
            Box(root, "Céu", new Vector3(0, 2f, 7.5f), new Vector3(30f, 9f, 0.1f), sky);
            Box(root, "Peitoril", new Vector3(0, 0.45f, 5.95f), new Vector3(16f, 0.9f, 0.2f), wall);
            Box(root, "Verga", new Vector3(0, 3.75f, 5.95f), new Vector3(16f, 0.7f, 0.2f), wall);
            for (float x = -7.5f; x <= 7.6f; x += 2.5f)
                Box(root, "Montante da janela", new Vector3(x, 2.1f, 5.95f), new Vector3(0.14f, 2.6f, 0.22f), steel);
            Box(root, "Travessa da janela", new Vector3(0, 2.6f, 5.95f), new Vector3(16f, 0.08f, 0.18f), steel);

            // estantes reais (2,2 m) nas paredes oeste e sul, com livros
            var books = Enumerable.Range(0, 7).Select(k => Mat($"Assets/Design/Fases/Kit_Livro_{k}.mat")).ToArray();
            var rnd = new System.Random(7);
            for (int i = 0; i < 5; i++) Shelf(root, new Vector3(-7.55f, 0, -4.2f + i * 1.9f), 90f, wood, books, rnd);
            for (int i = 0; i < 5; i++) Shelf(root, new Vector3(-5.6f + i * 1.9f, 0, -5.55f), 0f, wood, books, rnd);
            // mesas de estudo
            foreach (var p in new[] { new Vector3(-3.2f, 0, 0.2f), new Vector3(-3.2f, 0, -2.6f), new Vector3(4.6f, 0, -2.2f) })
            {
                Box(root, "Tampo", p + new Vector3(0, 0.75f, 0), new Vector3(2.2f, 0.05f, 1.0f), darkWood);
                foreach (var c in new[] { new Vector3(-1f, 0, -0.42f), new Vector3(1f, 0, -0.42f), new Vector3(-1f, 0, 0.42f), new Vector3(1f, 0, 0.42f) })
                    Box(root, "Pé", p + c + new Vector3(0, 0.37f, 0), new Vector3(0.05f, 0.74f, 0.05f), steel);
                Box(root, "Luminária de mesa", p + new Vector3(0.7f, 0.95f, 0.25f), new Vector3(0.08f, 0.4f, 0.08f), steel);
                for (int b = 0; b < 3; b++)
                    Box(root, "Livro na mesa", p + new Vector3(-0.5f + b * 0.06f, 0.82f + b * 0.045f, 0.1f), new Vector3(0.24f, 0.04f, 0.32f), books[(b + 2) % 7]);
            }
            var pufe = Prop("Assets/Art/Environment/Checkpoint_Pufe.fbx", "Pufe", 1.15f);
            pufe.transform.SetParent(root, true);
            pufe.transform.position = Pufe;
            Bounds pb = Bounds(pufe);
            pufe.transform.position += new Vector3(Pufe.x - pb.center.x, -pb.min.y, Pufe.z - pb.center.z);
            seatTop = Bounds(pufe).max.y;

            // luz: sol baixo de fim de tarde (laranja) ou manhã clara, e luminárias de teto
            var sun = new GameObject("Sol", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = evening ? new Color(1f, 0.6f, 0.33f) : new Color(1f, 0.95f, 0.86f);
            sun.intensity = evening ? 2.3f : 2.8f;
            sun.transform.rotation = Quaternion.Euler(evening ? 9f : 28f, evening ? 200f : 160f, 0f);
            RenderSettings.sun = sun;
            foreach (var x in new[] { -4f, 0f, 4f })
                foreach (var z in new[] { -3f, 1.5f })
                {
                    Box(root, "Painel de luz", new Vector3(x, 3.98f, z), new Vector3(1.2f, 0.03f, 0.6f), PanelMaterial(evening));
                    var l = new GameObject("Luz do teto", typeof(Light)).GetComponent<Light>();
                    l.transform.SetParent(root, false);
                    l.transform.position = new Vector3(x, 3.7f, z);
                    l.type = LightType.Point;
                    l.range = 7.5f;
                    l.intensity = evening ? 3.2f : 1.2f;
                    l.color = new Color(1f, 0.93f, 0.82f);
                }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = evening ? new Color(0.36f, 0.28f, 0.30f) : new Color(0.55f, 0.6f, 0.68f);
            RenderSettings.ambientEquatorColor = evening ? new Color(0.32f, 0.22f, 0.16f) : new Color(0.42f, 0.4f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.08f);
            RenderSettings.fog = false;
            var probe = new GameObject("Reflexos", typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(16f, 4.4f, 12f);
            probe.transform.position = new Vector3(0, 2f, 0);
            return root;
        }

        static void Shelf(Transform root, Vector3 at, float yaw, Material wood, Material[] books, System.Random rnd)
        {
            var shelf = new GameObject("Estante").transform;
            shelf.SetParent(root, false);
            shelf.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            Local(shelf, "Fundo", new Vector3(0, 1.1f, 0.17f), new Vector3(1.8f, 2.2f, 0.04f), wood);
            foreach (int side in new[] { -1, 1 }) Local(shelf, "Lateral", new Vector3(side * 0.9f, 1.1f, 0), new Vector3(0.04f, 2.2f, 0.38f), wood);
            for (int s = 0; s < 5; s++)
            {
                float y = 0.08f + s * 0.48f;
                Local(shelf, "Prateleira", new Vector3(0, y, 0), new Vector3(1.8f, 0.03f, 0.38f), wood);
                if (s == 4) continue;
                float x = -0.84f;
                while (x < 0.8f)
                {
                    float w = 0.035f + (float)rnd.NextDouble() * 0.04f, h = 0.24f + (float)rnd.NextDouble() * 0.14f;
                    if (rnd.NextDouble() < 0.07) { x += 0.12f; continue; } // vão: parece usado
                    var b = Local(shelf, "Livro", new Vector3(x + w / 2, y + 0.015f + h / 2, 0.02f), new Vector3(w, h, 0.26f), books[rnd.Next(books.Length)]);
                    if (rnd.NextDouble() < 0.06) b.transform.localRotation = Quaternion.Euler(0, 0, 12f);
                    x += w + 0.004f;
                }
            }
        }

        static GameObject DreamingBooks(Transform set)
        {
            var group = new GameObject("Livros sonhando");
            var books = Enumerable.Range(0, 7).Select(k => Mat($"Assets/Design/Fases/Kit_Livro_{k}.mat")).ToArray();
            var rnd = new System.Random(31);
            for (int i = 0; i < 16; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.name = "Livro sonhando";
                b.transform.SetParent(group.transform, false);
                b.transform.position = Pufe + new Vector3(-2.5f + (float)rnd.NextDouble() * 5f, 0.4f + (float)rnd.NextDouble() * 1.6f,
                    -2.5f + (float)rnd.NextDouble() * 3.5f);
                b.transform.localScale = new Vector3(0.22f, 0.05f, 0.3f);
                b.GetComponent<Renderer>().sharedMaterial = books[rnd.Next(books.Length)];
                b.AddComponent<DreamFloat>();
            }
            return group;
        }

        static Animator Student()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Protagonist/Protagonist.fbx"));
            go.name = "Aluno";
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/ProtagonistAnimator.controller");
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return anim;
        }

        static Animator Moema()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Moema/Moema.fbx"));
            go.name = "Moema";
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/MoemaAnimator.controller");
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            go.AddComponent<Dreamscape.Characters.HairSpring>();
            return anim;
        }

        static GameObject Prop(string path, string name, float width)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = asset != null ? (GameObject)PrefabUtility.InstantiatePrefab(asset) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float size = Mathf.Max(b.size.x, b.size.z);
                if (size > 0.001f) go.transform.localScale *= width / size;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return go;
        }

        static Camera MakeCamera()
        {
            var go = new GameObject("Câmera da cutscene", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            return cam;
        }

        static (Volume, Volume) Volumes(bool evening)
        {
            var real = Profile(evening ? "Cutscene_Tarde" : "Cutscene_Manha", p =>
            {
                p.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
                var c = p.Add<ColorAdjustments>(true);
                c.postExposure.Override(evening ? 0.35f : 0.45f);
                c.contrast.Override(12f);
                c.saturation.Override(evening ? 6f : 4f);
                var wb = p.Add<WhiteBalance>(true);
                wb.temperature.Override(evening ? 12f : -4f);
                var b = p.Add<Bloom>(true);
                b.intensity.Override(0.6f); b.threshold.Override(1f);
                p.Add<Vignette>(true).intensity.Override(0.28f);
                var dof = p.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(4f); dof.gaussianEnd.Override(14f); dof.gaussianMaxRadius.Override(1.2f);
                var g = p.Add<FilmGrain>(true);
                g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.15f);
            });
            var dream = Profile("Cutscene_Sonho", p =>
            {
                var c = p.Add<ColorAdjustments>(true);
                c.colorFilter.Override(new Color(0.72f, 0.62f, 1f));
                c.saturation.Override(25f);
                c.hueShift.Override(-12f);
                c.postExposure.Override(-0.3f);
                var b = p.Add<Bloom>(true);
                b.intensity.Override(2.2f); b.threshold.Override(0.7f); b.tint.Override(new Color(0.8f, 0.6f, 1f));
                p.Add<ChromaticAberration>(true).intensity.Override(0.7f);
                p.Add<LensDistortion>(true).intensity.Override(-0.35f);
                var v = p.Add<Vignette>(true);
                v.intensity.Override(0.55f); v.color.Override(new Color(0.12f, 0.03f, 0.2f));
            });
            var a = new GameObject("Pós-processamento", typeof(Volume)).GetComponent<Volume>();
            a.isGlobal = true; a.priority = 1; a.sharedProfile = real;
            var d = new GameObject("Volume de sonho", typeof(Volume)).GetComponent<Volume>();
            d.isGlobal = true; d.priority = 2; d.sharedProfile = dream; d.weight = 0f;
            return (a, d);
        }

        static VolumeProfile Profile(string name, System.Action<VolumeProfile> fill)
        {
            Folders();
            string path = $"{Folder}/{name}.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            foreach (var c in p.components.ToArray()) Object.DestroyImmediate(c, true);
            p.components.Clear();
            fill(p);
            foreach (var c in p.components) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; if (!AssetDatabase.Contains(c)) AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        static Material WallMaterial()
        {
            Folders();
            string path = $"{Folder}/Parede UNIFOR.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Mat("Assets/Design/DS02/Interior/Reboco ocre.mat"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(1.05f, 1.03f, 0.98f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material PanelMaterial(bool on)
        {
            Folders();
            string path = $"{Folder}/Painel de luz {(on ? "aceso" : "apagado")}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", on ? new Color(2.2f, 2.1f, 1.9f) : new Color(0.7f, 0.7f, 0.7f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material SkyMaterial(bool evening)
        {
            Folders();
            string name = evening ? "Ceu de fim de tarde" : "Ceu da manha";
            string texPath = $"{Folder}/{name}.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = new Texture2D(4, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
                Color top = evening ? new Color(0.22f, 0.2f, 0.45f) : new Color(0.42f, 0.65f, 0.95f);
                Color mid = evening ? new Color(0.95f, 0.45f, 0.38f) : new Color(0.78f, 0.88f, 0.98f);
                Color low = evening ? new Color(1f, 0.72f, 0.38f) : new Color(0.98f, 0.95f, 0.86f);
                for (int y = 0; y < 256; y++)
                {
                    float t = y / 255f;
                    Color c = t < 0.45f ? Color.Lerp(low, mid, t / 0.45f) : Color.Lerp(mid, top, (t - 0.45f) / 0.55f);
                    for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
                }
                tex.Apply();
                AssetDatabase.CreateAsset(tex, texPath);
            }
            string matPath = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, matPath); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", evening ? new Color(1.6f, 1.5f, 1.5f) : new Color(1.4f, 1.4f, 1.4f));
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ roteiro

        static CamKey Cam(float t, Vector3 pos, Vector3 look, float fov) =>
            new CamKey { time = t, position = pos, euler = Quaternion.LookRotation(look - pos).eulerAngles, fov = fov };
        static PoseKey P(float t, string pose, float blend = 0f) => new PoseKey { time = t, pose = pose, blendSeconds = blend };
        static MoveKey M(float t, Vector3 pos, float yaw, float pitch = 0f, float roll = 0f) =>
            new MoveKey { time = t, position = pos, euler = new Vector3(pitch, yaw, roll) };
        static Caption C(float a, float b, string pt, string en) => new Caption { start = a, end = b, pt = pt, en = en };

        static void Cams(SerializedObject so, CamKey[] keys)
        {
            var p = so.FindProperty("cameraKeys");
            p.arraySize = keys.Length;
            for (int i = 0; i < keys.Length; i++)
            {
                var e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("time").floatValue = keys[i].time;
                e.FindPropertyRelative("position").vector3Value = keys[i].position;
                e.FindPropertyRelative("euler").vector3Value = keys[i].euler;
                e.FindPropertyRelative("fov").floatValue = keys[i].fov;
            }
        }

        static void Actors(SerializedObject so, (Animator anim, Transform body, PoseKey[] poses, MoveKey[] moves, bool walk)[] list)
        {
            var p = so.FindProperty("actors");
            p.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++)
            {
                var e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("animator").objectReferenceValue = list[i].anim;
                e.FindPropertyRelative("body").objectReferenceValue = list[i].body;
                e.FindPropertyRelative("usePoses").boolValue = list[i].poses.Length > 0;
                e.FindPropertyRelative("driveLocomotion").boolValue = list[i].walk;
                var poses = e.FindPropertyRelative("poses");
                poses.arraySize = list[i].poses.Length;
                for (int k = 0; k < list[i].poses.Length; k++)
                {
                    var q = poses.GetArrayElementAtIndex(k);
                    q.FindPropertyRelative("time").floatValue = list[i].poses[k].time;
                    q.FindPropertyRelative("pose").stringValue = list[i].poses[k].pose;
                    q.FindPropertyRelative("blendSeconds").floatValue = list[i].poses[k].blendSeconds;
                }
                var moves = e.FindPropertyRelative("moves");
                moves.arraySize = list[i].moves.Length;
                for (int k = 0; k < list[i].moves.Length; k++)
                {
                    var q = moves.GetArrayElementAtIndex(k);
                    q.FindPropertyRelative("time").floatValue = list[i].moves[k].time;
                    q.FindPropertyRelative("position").vector3Value = list[i].moves[k].position;
                    q.FindPropertyRelative("euler").vector3Value = list[i].moves[k].euler;
                }
            }
        }

        static void Captions(SerializedObject so, Caption[] list)
        {
            var p = so.FindProperty("captions");
            p.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++)
            {
                var e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("start").floatValue = list[i].start;
                e.FindPropertyRelative("end").floatValue = list[i].end;
                e.FindPropertyRelative("pt").stringValue = list[i].pt;
                e.FindPropertyRelative("en").stringValue = list[i].en;
            }
        }

        static void Floats(SerializedObject so, string field, params (float t, float v)[] keys)
        {
            var p = so.FindProperty(field);
            p.arraySize = keys.Length;
            for (int i = 0; i < keys.Length; i++)
            {
                p.GetArrayElementAtIndex(i).FindPropertyRelative("time").floatValue = keys[i].t;
                p.GetArrayElementAtIndex(i).FindPropertyRelative("value").floatValue = keys[i].v;
            }
        }

        static void Activations(SerializedObject so, params (float t, GameObject go)[] list)
        {
            var p = so.FindProperty("activations");
            p.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++)
            {
                p.GetArrayElementAtIndex(i).FindPropertyRelative("time").floatValue = list[i].t;
                p.GetArrayElementAtIndex(i).FindPropertyRelative("target").objectReferenceValue = list[i].go;
            }
        }

        // ------------------------------------------------------------------ utilitários

        static string Save(Scene scene, string name)
        {
            string path = $"Assets/Scenes/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return "salvo " + path;
        }

        static string AddToBuild()
        {
            var list = EditorBuildSettings.scenes.ToList();
            foreach (var name in new[] { GameFlowNames.Intro, GameFlowNames.Final })
            {
                string path = $"Assets/Scenes/{name}.unity";
                if (list.All(s => s.path != path)) list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
            return "build: " + list.Count + " cenas";
        }

        static void Folders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Design/Cutscenes")) AssetDatabase.CreateFolder("Assets/Design", "Cutscenes");
        }

        static Material Mat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static GameObject Local(Transform parent, string name, Vector3 local, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }
    }
}
