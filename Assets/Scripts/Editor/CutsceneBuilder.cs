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
    /// Monta as cutscenes com animações de captura de movimento (Quaternius UAL, CC0):
    /// Abertura — campus da UNIFOR ao entardecer, o aluno entra na biblioteca, senta no pufe e adormece no sonho.
    /// Final — acorda no chão da biblioteca, a Moema aparece e os dois saem para o campus ao amanhecer, com os créditos.
    /// O roteiro inteiro (planos, atuação, legendas, luz) está aqui em keyframes.
    /// </summary>
    public static class CutsceneBuilder
    {
        const string Folder = "Assets/Design/Cutscenes";
        const string Anim1 = "Assets/Art/Animations/Quaternius/UAL1_Standard.fbx";
        const string Anim2 = "Assets/Art/Animations/Quaternius/UAL2_Standard.fbx";
        const string LogoPath = "Assets/Art/UNIFOR/logo.png";
        static readonly Vector3 Pufe = new Vector3(1.5f, 0f, 2.5f);
        static readonly Vector3 Campus = new Vector3(100f, 0f, 0f);
        static float seatTop = 0.45f;
        // dormindo: deitado no tapete, cabeça apoiada no pufe (o corpo inclina para a cabeça subir até a almofada)
        const float BedDist = 1.38f, BedLift = 0.05f, BedTilt = 13f;
        static Vector3 Bed => Pufe + new Vector3(0f, BedLift, -BedDist);
        static Vector3 SleepFace => Pufe + new Vector3(0f, 0.36f, -0.52f);

        public static string BuildAll() => BuildIntro() + "\n" + BuildFinal() + "\n" + AddToBuild();

        // =================================================================== abertura

        public static string BuildIntro()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lamps = new List<Light>();
            CampusSet(dusk: true, lamps);
            var libraryLights = Library(evening: true);
            var cam = MakeCamera();
            var (_, dreamVol) = Volumes(evening: true);
            var student = Student();
            var notebook = Notebook();
            Vector3 nbSeat = Pufe + new Vector3(0.2f, seatTop + 0.012f, 0.12f);
            notebook.transform.SetPositionAndRotation(nbSeat, Quaternion.Euler(0, 20, 0));
            var dreamingBooks = DreamingBooks();

            var d = NewDirector(out var so, 54f, CutsceneExit.FirstPhase, cam);
            so.FindProperty("dreamVolume").objectReferenceValue = dreamVol;
            Lights(so, libraryLights);

            Vector3 C(float x, float y, float z) => Campus + new Vector3(x, y, z);
            Vector3 face = Pufe + new Vector3(0f, seatTop + 0.72f, -0.2f);
            Vector3 seat = Pufe + new Vector3(0f, 0f, -0.36f);
            Vector3 door = new Vector3(7.4f, 0f, -0.4f);

            Cams(so,
                // 1. praça da UNIFOR ao entardecer, passando por trás de um coqueiro até o letreiro
                K(0f, C(-8.5f, 1.3f, -15f), C(-2.5f, 1.6f, -2f), 44f, true),
                K(7f, C(-6.2f, 1.6f, -13.2f), C(-3f, 1.7f, -2f), 40f),
                // 2. travelling lateral acompanhando o aluno pela calçada
                K(7f, C(-2.4f, 1.45f, -11.5f), C(0.8f, 1.2f, -9.5f), 38f, true),
                K(14f, C(-2.4f, 1.45f, -2.2f), C(0.8f, 1.2f, -0.6f), 38f),
                // 3. o letreiro em primeiro plano, ele passa ao fundo rumo à biblioteca
                K(14f, C(-4.6f, 1.25f, -3.6f), C(-3f, 1.45f, -2f), 34f, true),
                K(17f, C(-4.3f, 1.3f, -3.1f), C(-2.4f, 1.5f, -1.6f), 32f),
                // 4. dentro da biblioteca: ele entra e atravessa a sala
                K(17f, new Vector3(-5.4f, 2.3f, -4.6f), new Vector3(3.5f, 1f, 0.8f), 46f, true),
                K(22.3f, new Vector3(-4.8f, 2.1f, -3.9f), Pufe + Vector3.up * 0.9f, 42f),
                // 5. senta no pufe
                K(22.3f, Pufe + new Vector3(-1.9f, 1.25f, -2.4f), Pufe + new Vector3(0f, 0.75f, 0f), 40f, true),
                K(27f, Pufe + new Vector3(-1.6f, 1.15f, -2.1f), Pufe + new Vector3(0f, 0.8f, 0f), 38f),
                // 6. espreguiça e boceja
                K(27f, Pufe + new Vector3(0.9f, 1.05f, -1.8f), face, 36f, true),
                K(32f, Pufe + new Vector3(0.75f, 1.0f, -1.55f), face, 34f),
                // 7. close: o sono vence
                K(32f, face + new Vector3(0.05f, 0.03f, -0.95f), face, 30f, true),
                K(36f, face + new Vector3(0.03f, 0.02f, -0.75f), face, 28f),
                // 7b. escorrega do pufe e deita no tapete, a cabeça na almofada
                K(36f, Pufe + new Vector3(2.1f, 0.95f, -1.6f), Pufe + new Vector3(0f, 0.4f, -0.7f), 40f, true),
                K(38f, Pufe + new Vector3(1.9f, 0.85f, -1.45f), Pufe + new Vector3(0f, 0.3f, -0.75f), 38f),
                // 8. o caderno escorrega para o chão
                K(38f, Pufe + new Vector3(1.4f, 0.32f, -1.3f), Pufe + new Vector3(0.6f, 0.2f, -0.2f), 40f, true),
                K(41f, Pufe + new Vector3(1.5f, 0.38f, -1.45f), Pufe + new Vector3(0.6f, 0.25f, -0.2f), 40f),
                // 9. a biblioteca começa a sonhar: câmera alta girando, livros subindo
                K(41f, Pufe + new Vector3(-2.2f, 2.6f, -2.6f), Pufe + Vector3.up * 0.8f, 48f, true),
                K(49f, Pufe + new Vector3(2.4f, 3.1f, -2.2f), Pufe + Vector3.up * 1.1f, 52f),
                // 10. mergulho no rosto dele, clarão e título
                K(49f, Pufe + new Vector3(1.7f, 2.3f, -2.6f), SleepFace + new Vector3(0f, -0.15f, -0.45f), 40f, true),
                K(53f, Pufe + new Vector3(0.8f, 1.35f, -1.7f), SleepFace + new Vector3(0f, -0.2f, -0.55f), 30f));

            float sitAt = 22.3f;
            ClipInfo enterClip = Anim(Anim1, "Sitting_Enter");
            Actors(so, new ActorSpec
            {
                anim = student, body = studentBody,
                clips = new[]
                {
                    CK(0f, Anim(Anim1, "Walk_Loop"), 0f, 0.85f), CK(sitAt - 0.7f, Anim(Anim1, "Idle_Loop"), 0.35f),
                    CK(sitAt, enterClip.clip, 0.25f, hold: true),
                    CK(sitAt + enterClip.length - 0.2f, Anim(Anim1, "Sitting_Idle_Loop").clip, 0.3f),
                    CK(36.2f, Anim(Anim2, "LayToIdle").clip, 1.7f, speed: 0f, hold: true),
                },
                poses = new[] { P(0, "Nenhum"), P(27.4f, "Bocejo", 1.1f), P(30.3f, "Nenhum", 1.2f), P(33f, "Cochilo", 2.6f),
                    P(35.8f, "Nenhum", 0.8f), P(38.2f, "Inclina", 1.6f) },
                moves = new[]
                {
                    // campus: anda pela calçada até a porta da biblioteca
                    M(0f, C(0.8f, 0f, -14f), 0f, true), M(17f, C(0.8f, 0f, 3.6f), 0f),
                    // biblioteca: entra pela porta leste e vai até o pufe
                    M(17f, door, 270f, true), M(21.3f, Pufe + new Vector3(0.9f, 0f, -0.9f), 300f),
                    M(22.1f, seat, 180f), M(36.2f, seat, 180f),
                    MR(37.9f, Bed, new Vector3(BedTilt, 180f, 0f)), MR(54f, Bed, new Vector3(BedTilt, 180f, 0f)),
                },
            }, new ActorSpec
            {
                body = notebook.transform,
                moves = new[] { M(0f, nbSeat, 20f), M(39.2f, nbSeat, 20f),
                    MR(39.55f, Pufe + new Vector3(0.5f, seatTop * 0.55f, -0.05f), new Vector3(0f, 45f, -70f)),
                    MR(39.8f, Pufe + new Vector3(0.68f, 0.012f, -0.3f), new Vector3(0f, 70f, -4f)),
                    MR(40.2f, Pufe + new Vector3(0.7f, 0.012f, -0.32f), new Vector3(0f, 72f, 0f)) },
            });

            Captions(so,
                Cap(1.2f, 6.2f, "Universidade de Fortaleza  ·  18h47", "University of Fortaleza  ·  6:47 PM"),
                Cap(8f, 13f, "Último dia de provas.", "Last day of exams."),
                Cap(27.6f, 31.6f, "Três provas num dia só...", "Three exams in one day..."),
                Cap(33.4f, 37.6f, "Só cinco minutinhos...", "Just five more minutes..."),
                Cap(46.8f, 49.2f, "Acorda... antes que ela te alcance.", "Wake up... before she catches you."),
                Cap(51.2f, 54f, "D R E A M S C A P E", "D R E A M S C A P E"));
            Floats(so, "blackFade", (0f, 1f), (1.4f, 0f), (16.7f, 0f), (17f, 1f), (17.35f, 0f), (35.9f, 0f), (36.3f, 1f), (37.7f, 1f), (38.2f, 0f), (53.3f, 0f), (53.9f, 1f), (54f, 1f));
            Floats(so, "whiteFlash", (0f, 0f), (49.3f, 0f), (50.1f, 1f), (51f, 0f));
            Floats(so, "dreamWeight", (0f, 0f), (41.5f, 0f), (47.5f, 1f), (54f, 1f));
            Floats(so, "lightScale", (0f, 1f), (41.2f, 1f), (41.45f, 0.15f), (41.7f, 1.1f), (42.1f, 0.1f), (42.5f, 0.9f),
                (43f, 0.05f), (44.5f, 0.7f), (54f, 0.7f));
            Activations(so, (43.2f, dreamingBooks));
            var cues = new List<(float, string, float)>();
            for (float t = 0.3f; t < 17f; t += 0.62f) cues.Add((t, "passo_" + ((int)(t * 10) % 4), 0.22f));
            for (float t = 17.2f; t < 21.3f; t += 0.55f) cues.Add((t, "passo_" + ((int)(t * 10) % 4), 0.32f));
            cues.Add((39.75f, "caderno", 0.7f));
            for (int i = 0; i < 6; i++) cues.Add((43.3f + i * 1.1f, "pagina_" + (i % 3), 0.35f));
            cues.Add((49.1f, "clarao", 0.6f));
            cues.Add((46.5f, "ema_grito", 0.35f));
            Sounds(so, cues);
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(scene, "Cutscene_Abertura");
        }

        // =================================================================== final

        public static string BuildFinal()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lamps = new List<Light>();
            CampusSet(dusk: false, lamps);
            Library(evening: false);
            var cam = MakeCamera();
            Volumes(evening: false);
            var student = Student();
            var moema = Moema();
            var notebook = Notebook();
            notebook.transform.SetPositionAndRotation(Pufe + new Vector3(0.7f, 0.012f, -0.32f), Quaternion.Euler(0, 72, 0));

            var d = NewDirector(out var so, 58f, CutsceneExit.Ending, cam);
            so.FindProperty("creditsStart").floatValue = 35f;

            Vector3 C(float x, float y, float z) => Campus + new Vector3(x, y, z);
            Vector3 floor = Bed - new Vector3(0f, BedLift, 0f);     // dormiu no tapete, cabeça no pufe
            Vector3 standFace = floor + new Vector3(0f, 1.62f, 0f);
            Vector3 moemaStop = floor + new Vector3(-1.55f, 0f, -0.35f);
            float toStudent = Quaternion.LookRotation(floor - moemaStop).eulerAngles.y;
            float toMoema = Quaternion.LookRotation(moemaStop - floor).eulerAngles.y;
            Vector3 door = new Vector3(7.4f, 0f, -0.4f);

            var getUp = Anim(Anim2, "LayToIdle");
            float upAt = 4f, upEnd = upAt + getUp.length;
            Cams(so,
                // 1. clarão; ele dormindo no tapete, visto de cima
                K(0f, SleepFace + new Vector3(0.6f, 2.5f, -1.9f), SleepFace + new Vector3(0f, -0.25f, -0.7f), 42f, true),
                K(upAt, SleepFace + new Vector3(0.45f, 2.0f, -1.5f), SleepFace + new Vector3(0f, -0.2f, -0.6f), 40f),
                // 2. levanta
                K(upAt, floor + new Vector3(2.2f, 1.1f, -2.4f), floor + new Vector3(0f, 0.8f, 0f), 42f, true),
                K(upEnd + 1f, floor + new Vector3(2f, 1.3f, -2.2f), floor + new Vector3(0f, 1.3f, 0f), 40f),
                // 3. close: confuso
                K(upEnd + 1f, standFace + new Vector3(0.25f, 0f, -1.1f), standFace, 32f, true),
                K(16f, standFace + new Vector3(0.2f, 0f, -0.95f), standFace, 30f),
                // 4. por cima do ombro: a Moema chega
                // (câmera fora do corpo dele: colada no ombro, a cabeça e o pescoço da Moema sumiam na tela)
                K(16f, floor + new Vector3(1.1f, 1.75f, 1.5f), moemaStop + new Vector3(-0.8f, 1.3f, 0.2f), 46f, true),
                K(21f, floor + new Vector3(1.0f, 1.7f, 1.3f), moemaStop + Vector3.up * 1.4f, 42f),
                // 5. susto
                K(21f, standFace + new Vector3(-0.2f, -0.02f, -1.0f), standFace, 30f, true),
                K(24f, standFace + new Vector3(-0.15f, -0.02f, -0.85f), standFace, 28f),
                // 6. os dois
                K(24f, (floor + moemaStop) * 0.5f + new Vector3(0.4f, 1.3f, -2.6f), (floor + moemaStop) * 0.5f + Vector3.up * 1.1f, 40f, true),
                K(28f, (floor + moemaStop) * 0.5f + new Vector3(0.6f, 1.35f, -2.4f), (floor + moemaStop) * 0.5f + Vector3.up * 1.1f, 38f),
                // 7. saem pela porta
                K(28f, new Vector3(-4.6f, 2f, -4f), new Vector3(3.5f, 1f, -0.3f), 44f, true),
                K(32f, new Vector3(-4f, 2f, -3.6f), door + Vector3.up, 40f),
                // 8. campus ao amanhecer: os dois voltam pela calçada e a câmera sobe; créditos por cima
                K(32f, C(-3.2f, 1.2f, -7f), C(0.8f, 1.2f, 2f), 40f, true),
                K(46f, C(-6f, 7.5f, -20f), C(0f, 1.5f, -6f), 46f),
                K(58f, C(-7f, 11f, -26f), C(0f, 2f, -6f), 48f));

            Actors(so, new ActorSpec
            {
                anim = student, body = studentBody,
                clips = new[]
                {
                    CK(0f, getUp.clip, 0f, speed: 0f, hold: true),
                    CK(upAt, getUp.clip, 0f, hold: true),
                    CK(upEnd - 0.3f, Anim(Anim1, "Idle_Loop").clip, 0.35f),
                    CK(12.6f, Anim(Anim2, "Idle_No_Loop").clip, 0.3f, hold: true),
                    CK(15.2f, Anim(Anim1, "Idle_Loop").clip, 0.4f),
                    CK(21.1f, Anim(Anim1, "Hit_Chest").clip, 0.12f, hold: true),
                    CK(22.4f, Anim(Anim1, "Idle_Loop").clip, 0.4f),
                    CK(24.6f, Anim(Anim2, "Yes").clip, 0.3f, hold: true),
                    CK(26.6f, Anim(Anim1, "Idle_Loop").clip, 0.3f),
                    CK(28f, Anim(Anim1, "Walk_Loop").clip, 0.35f),
                },
                poses = new[] { P(0f, "Nenhum"), P(16.3f, "OlharEsquerda", 0.9f), P(19.5f, "Nenhum", 0.6f) },
                moves = new[]
                {
                    MR(0f, Bed, new Vector3(BedTilt, 180f, 0f)), MR(upAt, Bed, new Vector3(BedTilt, 180f, 0f)), M(upAt + 1.1f, floor, 180f),
                    M(upEnd + 0.4f, floor, 180f), M(16.4f, floor, toMoema), M(28f, floor, toMoema),
                    M(28.1f, floor, 70f, true), M(32f, door, 100f),
                    M(32f, C(0.8f, 0f, 4f), 180f, true), M(48f, C(0.8f, 0f, -16f), 180f, true), M(58f, C(0.8f, 0f, -28f), 180f),
                },
            }, new ActorSpec
            {
                anim = moema, walk = true,
                moves = new[]
                {
                    M(0f, new Vector3(-7.6f, 0f, -1.2f), 90f), M(16f, new Vector3(-7.6f, 0f, -1.2f), 90f, true),
                    M(20.6f, moemaStop, toStudent), M(23.2f, moemaStop, toStudent - 20f), M(25f, moemaStop, toStudent + 10f),
                    M(28.6f, moemaStop, toStudent + 10f, true), M(32f, door + new Vector3(-0.9f, 0f, 0.6f), 100f),
                    M(32f, C(1.9f, 0f, 5.2f), 180f, true), M(48f, C(1.9f, 0f, -14.8f), 180f, true), M(58f, C(1.9f, 0f, -26.8f), 180f),
                },
            });

            Captions(so,
                Cap(13f, 15.8f, "Foi... só um sonho?", "Was it... just a dream?"),
                Cap(21.3f, 23.6f, "MOEMA?!", "MOEMA?!"),
                Cap(25f, 27.6f, "...bora pra casa.", "...let's go home."),
                Cap(32.5f, 35.5f, "Universidade de Fortaleza  ·  6h02", "University of Fortaleza  ·  6:02 AM"));
            Floats(so, "whiteFlash", (0f, 1f), (2.6f, 0f));
            var cues = new List<(float, string, float)> { (0.05f, "clarao", 0.5f), (20.9f, "ema_grito", 0.75f) };
            for (float t = 16.2f; t < 20.6f; t += 0.5f) cues.Add((t, "ema_passo_" + ((int)(t * 10) % 3), 0.4f));
            for (float t = 28.2f; t < 32f; t += 0.55f) cues.Add((t, "passo_" + ((int)(t * 10) % 4), 0.3f));
            for (float t = 32.2f; t < 40f; t += 0.6f) cues.Add((t, "passo_" + ((int)(t * 10) % 4), 0.18f));
            Sounds(so, cues);
            Floats(so, "blackFade", (0f, 0f), (31.6f, 0f), (31.85f, 1f), (32.2f, 0f), (34f, 0f), (36f, 0.45f), (55f, 0.45f), (57.5f, 1f), (58f, 1f));
            var lines = new[]
            {
                "D R E A M S C A P E", "", "", "Um jogo de", "", "João Victor Feijó", "Nelson Prado", "João Paulo Del Vecchio", "Lucas P. Magalhães", "", "",
                "Universidade de Fortaleza", "Ciência da Computação", "2026", "", "",
                "Animações de captura de movimento", "Quaternius — Universal Animation Library (CC0)", "", "",
                "Participação especial", "", "Moema, a ema", "", "", "", "Obrigado por jogar!",
            };
            var credits = so.FindProperty("credits");
            credits.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) credits.GetArrayElementAtIndex(i).stringValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(scene, "Cutscene_Final");
        }

        // =================================================================== campus da UNIFOR

        static void CampusSet(bool dusk, List<Light> lamps)
        {
            var root = new GameObject("Campus da UNIFOR").transform;
            root.position = Campus;
            var grass = Tri("Grama", "grama", 0.25f, new Color(1f, 1f, 1f));
            var walk = Tri("Calçada", "calcada", 0.45f, Color.white);
            var white = WallMaterial();
            var glass = Lit("Vidro do prédio", dusk ? new Color(0.25f, 0.32f, 0.42f) : new Color(0.45f, 0.55f, 0.68f), 0.92f, 0.6f,
                dusk ? new Color(1.1f, 0.75f, 0.4f) : Color.black);
            var shade = Lit("Sombra dos arcos", new Color(0.18f, 0.17f, 0.16f), 0.2f);
            var trunk = Lit("Tronco de coqueiro", new Color(0.42f, 0.34f, 0.26f), 0.15f);
            var leaf = Lit("Folha de coqueiro", new Color(0.16f, 0.36f, 0.12f), 0.35f);
            var metal = Mat("Assets/Design/DS02/Interior/Aço da estação.mat");
            var blue = Lit("Azul UNIFOR", new Color(0.05f, 0.24f, 0.62f), 0.55f);
            var lampGlow = Unlit("Luz do poste", dusk ? new Color(3f, 2.2f, 1.3f) : new Color(0.9f, 0.9f, 0.85f));

            Box(root, "Grama", new Vector3(0, -0.05f, 0), new Vector3(90f, 0.1f, 90f), grass);
            Box(root, "Calçada", new Vector3(0.8f, 0.01f, -6f), new Vector3(3.2f, 0.04f, 44f), walk);
            Box(root, "Praça do letreiro", new Vector3(-3f, 0.012f, -2f), new Vector3(6f, 0.04f, 5f), walk);
            Box(root, "Esplanada do prédio", new Vector3(0, 0.015f, 12.5f), new Vector3(44f, 0.04f, 7f), walk);

            // prédio com arcada (a nova identidade da UNIFOR fala em arcos)
            Box(root, "Prédio", new Vector3(0, 4.5f, 19f), new Vector3(44f, 9f, 8f), white);
            Box(root, "Laje", new Vector3(0, 9.15f, 18.6f), new Vector3(45f, 0.3f, 9f), white);
            for (float x = -20f; x <= 20.1f; x += 4f)
            {
                if (Mathf.Abs(x) < 0.1f) continue;
                Box(root, "Vão do arco", new Vector3(x, 1.6f, 14.97f), new Vector3(2.6f, 3.2f, 0.1f), shade);
                var arch = Cyl(root, "Arco", new Vector3(x, 3.2f, 14.97f), new Vector3(2.6f, 0.05f, 2.6f), shade);
                arch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Box(root, "Janela", new Vector3(x, 6.4f, 14.96f), new Vector3(3f, 1.8f, 0.1f), glass);
            }
            Box(root, "Entrada da biblioteca", new Vector3(0, 1.7f, 14.96f), new Vector3(3.4f, 3.4f, 0.1f), glass);
            Box(root, "Marquise", new Vector3(0, 3.6f, 14.2f), new Vector3(5f, 0.18f, 1.8f), white);
            var sign = new GameObject("Biblioteca - placa").transform;
            sign.SetParent(root, false);
            sign.localPosition = new Vector3(0, 4.1f, 14.9f);
            Letters(sign, "BIBLIOTECA", 0.32f, blue, new Color(0.05f, 0.24f, 0.62f));

            // letreiro da UNIFOR na praça
            var monument = new GameObject("Letreiro UNIFOR").transform;
            monument.SetParent(root, false);
            monument.localPosition = new Vector3(-3f, 0f, -2f);
            monument.localRotation = Quaternion.Euler(0f, 200f, 0f);
            Local(monument, "Base", new Vector3(0, 0.15f, 0), new Vector3(4.6f, 0.3f, 1.2f), walk);
            Local(monument, "Bloco", new Vector3(0, 1.05f, 0), new Vector3(4.2f, 1.5f, 0.7f), white);
            var logo = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
            if (logo != null)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetTexture("_BaseMap", logo);
                m.SetFloat("_Surface", 1f); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                AssetDatabase.CreateAsset(m, $"{Folder}/Logo UNIFOR.mat");
                float aspect = logo.width / (float)Mathf.Max(1, logo.height);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Logo";
                q.transform.SetParent(monument, false);
                q.transform.localPosition = new Vector3(0, 1.05f, -0.36f);
                float h = Mathf.Min(1.25f, 3.9f / aspect);
                q.transform.localScale = new Vector3(h * aspect, h, 1f);
                q.GetComponent<Renderer>().sharedMaterial = m;
            }
            else
            {
                var word = new GameObject("UNIFOR").transform;
                word.SetParent(monument, false);
                word.localPosition = new Vector3(0, 1.25f, -0.37f);
                word.localRotation = Quaternion.Euler(0, 180f, 0);
                Letters(word, "UNIFOR", 0.62f, blue, new Color(0.05f, 0.24f, 0.62f));
                var sub = new GameObject("Universidade de Fortaleza").transform;
                sub.SetParent(monument, false);
                sub.localPosition = new Vector3(0, 0.6f, -0.37f);
                sub.localRotation = Quaternion.Euler(0, 180f, 0);
                Letters(sub, "UNIVERSIDADE DE FORTALEZA", 0.16f, blue, new Color(0.05f, 0.24f, 0.62f));
            }

            // coqueiros e postes ao longo da calçada
            var rnd = new System.Random(5);
            for (float z = -24f; z <= 10f; z += 6.5f)
                foreach (float x in new[] { -2.2f, 3.8f })
                    Palm(root, new Vector3(x + (float)rnd.NextDouble() * 0.8f, 0f, z + (float)rnd.NextDouble() * 1.5f), rnd, trunk, leaf);
            foreach (var p in new[] { new Vector3(-9f, 0, 6f), new Vector3(-12f, 0, -8f), new Vector3(10f, 0, 4f), new Vector3(12f, 0, -12f), new Vector3(-7f, 0, -20f) })
                Palm(root, p, rnd, trunk, leaf);
            for (float z = -22f; z <= 10f; z += 8f)
            {
                Cyl(root, "Poste", new Vector3(2.7f, 1.9f, z), new Vector3(0.09f, 1.9f, 0.09f), metal);
                Sphere(root, "Lâmpada", new Vector3(2.7f, 3.9f, z), Vector3.one * 0.32f, lampGlow);
                var l = new GameObject("Luz do poste", typeof(Light)).GetComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.localPosition = new Vector3(2.7f, 3.7f, z);
                l.type = LightType.Point; l.range = 11f; l.color = new Color(1f, 0.78f, 0.5f);
                l.intensity = dusk ? 7f : 0f;
                lamps.Add(l);
            }

            // céu e sol: entardecer laranja ou manhã rosada
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_AtmosphereThickness", dusk ? 1.6f : 1.25f);
            sky.SetColor("_SkyTint", dusk ? new Color(0.6f, 0.45f, 0.55f) : new Color(0.55f, 0.6f, 0.7f));
            sky.SetColor("_GroundColor", new Color(0.35f, 0.33f, 0.3f));
            sky.SetFloat("_Exposure", dusk ? 1.15f : 1.35f);
            Folders();
            AssetDatabase.CreateAsset(sky, $"{Folder}/Ceu {(dusk ? "entardecer" : "amanhecer")}.mat");
            RenderSettings.skybox = sky;
        }

        static void Palm(Transform root, Vector3 at, System.Random rnd, Material trunk, Material leaf)
        {
            var palm = new GameObject("Coqueiro").transform;
            palm.SetParent(root, false);
            palm.localPosition = at;
            float h = 5.5f + (float)rnd.NextDouble() * 2.5f, lean = (float)rnd.NextDouble() * 8f + 3f, dir = (float)rnd.NextDouble() * 360f;
            Vector3 top = Vector3.zero;
            int segs = 8;
            for (int i = 0; i < segs; i++)
            {
                float k = i / (float)segs;
                Vector3 off = Quaternion.Euler(0, dir, 0) * new Vector3(Mathf.Sin(k * lean * Mathf.Deg2Rad * 6f) * 0.9f, 0, 0);
                var seg = Cyl(palm, "Tronco", off + Vector3.up * (h * (k + 0.5f / segs)), new Vector3(0.28f - k * 0.08f, h / segs / 2f * 1.02f, 0.28f - k * 0.08f), trunk);
                seg.transform.localRotation = Quaternion.Euler(0, dir, lean * k);
                top = off + Vector3.up * h;
            }
            for (int f = 0; f < 9; f++)
            {
                var frond = new GameObject("Folha").transform;
                frond.SetParent(palm, false);
                frond.localPosition = top;
                frond.localRotation = Quaternion.Euler(0, f * 40f + (float)rnd.NextDouble() * 15f, 0);
                for (int s = 0; s < 4; s++)
                {
                    var part = Local(frond, "Folíolo", new Vector3(0, -s * s * 0.07f, 0.45f + s * 0.75f),
                        new Vector3(0.75f - s * 0.12f, 0.03f, 0.85f), leaf);
                    part.transform.localRotation = Quaternion.Euler(14f + s * 16f, 0, 0);
                }
            }
            Sphere(palm, "Cocos", top + Vector3.down * 0.25f, Vector3.one * 0.38f, trunk);
        }

        static void Letters(Transform parent, string text, float height, Material mat, Color color)
        {
            var go = new GameObject("Texto", typeof(TextMesh));
            go.transform.SetParent(parent, false);
            var tm = go.GetComponent<TextMesh>();
            tm.text = text;
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 160;
            tm.characterSize = height / 16f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        }

        // =================================================================== biblioteca

        static Light[] Library(bool evening)
        {
            var root = new GameObject("Biblioteca da UNIFOR").transform;
            var floor = Mat("Assets/Design/Fases/Kit_PisoTabuas.mat");
            var wood = Mat("Assets/Design/Fases/Kit_Madeira.mat");
            var darkWood = Mat("Assets/Design/Fases/Kit_MadeiraEscura.mat");
            var steel = Mat("Assets/Design/DS02/Interior/Aço da estação.mat");
            var wall = WallMaterial();
            var ceiling = Mat("Assets/Design/DS02/Interior/Teto fumê.mat");
            var carpet = Mat("Assets/Design/DS02/Interior/Carpete de linho.mat");
            var plant = Lit("Folha de planta", new Color(0.14f, 0.32f, 0.12f), 0.3f);
            var pot = Lit("Vaso", new Color(0.62f, 0.38f, 0.26f), 0.25f);

            Box(root, "Piso", new Vector3(0, -0.1f, 0), new Vector3(16f, 0.2f, 12f), floor);
            Box(root, "Teto", new Vector3(0, 4.1f, 0), new Vector3(16f, 0.2f, 12f), ceiling);
            Box(root, "Parede oeste", new Vector3(-8f, 2f, 0), new Vector3(0.2f, 4.2f, 12f), wall);
            Box(root, "Parede leste norte", new Vector3(8f, 2f, 3.4f), new Vector3(0.2f, 4.2f, 5.2f), wall);
            Box(root, "Parede leste sul", new Vector3(8f, 2f, -4f), new Vector3(0.2f, 4.2f, 4f), wall);
            Box(root, "Verga da porta", new Vector3(8f, 3.3f, -0.6f), new Vector3(0.2f, 1.6f, 2.6f), wall);
            Box(root, "Batente", new Vector3(8f, 1.25f, -1.85f), new Vector3(0.24f, 2.5f, 0.1f), darkWood);
            Box(root, "Batente", new Vector3(8f, 1.25f, 0.65f), new Vector3(0.24f, 2.5f, 0.1f), darkWood);
            Box(root, "Corredor", new Vector3(10f, 2f, -0.6f), new Vector3(4f, 4.2f, 2.5f), wall).GetComponent<Renderer>().enabled = true;
            Box(root, "Parede sul", new Vector3(0, 2f, -6f), new Vector3(16f, 4.2f, 0.2f), wall);
            Box(root, "Tapete", new Vector3(0.8f, 0.012f, 1.2f), new Vector3(5.5f, 0.02f, 3.8f), carpet);

            var sky = SkyMaterial(evening);
            Box(root, "Céu", new Vector3(0, 2f, 7.5f), new Vector3(30f, 9f, 0.1f), sky);
            Box(root, "Peitoril", new Vector3(0, 0.45f, 5.95f), new Vector3(16f, 0.9f, 0.2f), wall);
            Box(root, "Verga", new Vector3(0, 3.75f, 5.95f), new Vector3(16f, 0.7f, 0.2f), wall);
            for (float x = -7.5f; x <= 7.6f; x += 2.5f)
                Box(root, "Montante da janela", new Vector3(x, 2.1f, 5.95f), new Vector3(0.12f, 2.6f, 0.22f), steel);
            Box(root, "Travessa da janela", new Vector3(0, 2.6f, 5.95f), new Vector3(16f, 0.07f, 0.18f), steel);

            var books = Enumerable.Range(0, 7).Select(k => Mat($"Assets/Design/Fases/Kit_Livro_{k}.mat")).ToArray();
            var rnd = new System.Random(7);
            var extraLights = new List<Light>();
            for (int i = 0; i < 5; i++) Shelf(root, new Vector3(-7.55f, 0, -4.2f + i * 1.9f), 270f, wood, books, rnd);
            for (int i = 0; i < 5; i++) Shelf(root, new Vector3(-5.6f + i * 1.9f, 0, -5.55f), 180f, wood, books, rnd);
            foreach (var p in new[] { new Vector3(-3.4f, 0, 0.4f), new Vector3(-3.4f, 0, -2.6f), new Vector3(4.6f, 0, -3.3f) })
            {
                Box(root, "Tampo", p + new Vector3(0, 0.75f, 0), new Vector3(2.2f, 0.05f, 1.0f), darkWood);
                foreach (var c in new[] { new Vector3(-1f, 0, -0.42f), new Vector3(1f, 0, -0.42f), new Vector3(-1f, 0, 0.42f), new Vector3(1f, 0, 0.42f) })
                    Box(root, "Pé", p + c + new Vector3(0, 0.37f, 0), new Vector3(0.05f, 0.74f, 0.05f), steel);
                foreach (var c in new[] { new Vector3(-0.6f, 0, -0.85f), new Vector3(0.6f, 0, -0.85f), new Vector3(-0.6f, 0, 0.85f), new Vector3(0.6f, 0, 0.85f) })
                {
                    Box(root, "Assento", p + c + new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.45f), wood);
                    Box(root, "Encosto", p + c + new Vector3(0, 0.75f, Mathf.Sign(c.z) * 0.2f), new Vector3(0.45f, 0.5f, 0.04f), wood);
                }
                Box(root, "Luminária de mesa", p + new Vector3(0.7f, 0.95f, 0.25f), new Vector3(0.08f, 0.4f, 0.08f), steel);
                for (int b = 0; b < 3; b++)
                    Box(root, "Livro na mesa", p + new Vector3(-0.5f + b * 0.06f, 0.8f + b * 0.045f, 0.1f), new Vector3(0.24f, 0.04f, 0.32f), books[(b + 2) % 7]);
            }
            foreach (var p in new[] { new Vector3(-7.2f, 0, 5.2f), new Vector3(6.9f, 0, 5.2f), new Vector3(6.9f, 0, -5.2f) })
            {
                Cyl(root, "Vaso", p + new Vector3(0, 0.25f, 0), new Vector3(0.45f, 0.25f, 0.45f), pot);
                for (int k = 0; k < 7; k++)
                {
                    var leafGo = Box(root, "Folha", p + new Vector3(0, 0.75f, 0), new Vector3(0.12f, 0.9f, 0.02f), plant);
                    leafGo.transform.localRotation = Quaternion.Euler(18f + k * 3f, k * 51f, 0f);
                }
            }
            seatTop = Pouf(root, Pufe);
            Cozy(root, evening, wood, darkWood, steel, books, rnd, extraLights);

            var sun = new GameObject("Sol", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.color = evening ? new Color(1f, 0.6f, 0.33f) : new Color(1f, 0.86f, 0.72f);
            sun.intensity = evening ? 2.2f : 2.4f;
            sun.transform.rotation = Quaternion.Euler(evening ? 9f : 14f, evening ? 200f : 165f, 0f);
            RenderSettings.sun = sun;
            var lights = new List<Light>(extraLights);
            foreach (var x in new[] { -4f, 0f, 4f })
                foreach (var z in new[] { -3f, 1.5f })
                {
                    Box(root, "Painel de luz", new Vector3(x, 3.98f, z), new Vector3(1.2f, 0.03f, 0.6f), PanelMaterial(evening));
                    var l = new GameObject("Luz do teto", typeof(Light)).GetComponent<Light>();
                    l.transform.SetParent(root, false);
                    l.transform.position = new Vector3(x, 3.7f, z);
                    l.type = LightType.Point;
                    l.range = 7.5f;
                    l.intensity = evening ? 3.4f : 0.9f;
                    l.color = new Color(1f, 0.93f, 0.82f);
                    lights.Add(l);
                }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = evening ? new Color(0.42f, 0.33f, 0.36f) : new Color(0.6f, 0.6f, 0.66f);
            RenderSettings.ambientEquatorColor = evening ? new Color(0.36f, 0.25f, 0.18f) : new Color(0.46f, 0.42f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.12f, 0.1f);
            RenderSettings.fog = false;
            foreach (var (pos, size) in new[] { (new Vector3(0, 2f, 0), new Vector3(16f, 4.4f, 12f)), (Campus + new Vector3(0, 4f, 0), new Vector3(60f, 14f, 60f)) })
            {
                var probe = new GameObject("Reflexos", typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                probe.size = size;
                probe.transform.position = pos;
            }
            return lights.ToArray();
        }

        /// <summary>Pufe redondo de tecido: base, almofada abaulada, vivo e botão.</summary>
        static float Pouf(Transform root, Vector3 at)
        {
            var fabric = Tri("Tecido do pufe", "carpete", 1.4f, new Color(1.25f, 0.85f, 0.32f));
            var piping = Lit("Vivo do pufe", new Color(0.42f, 0.25f, 0.1f), 0.25f);
            var p = new GameObject("Pufe").transform;
            p.SetParent(root, false);
            p.position = at;
            Sphere(p, "Corpo", new Vector3(0, 0.22f, 0), new Vector3(0.84f, 0.44f, 0.84f), fabric);
            Cyl(p, "Base", new Vector3(0, 0.09f, 0), new Vector3(0.74f, 0.09f, 0.74f), fabric);
            Sphere(p, "Almofada", new Vector3(0, 0.37f, 0), new Vector3(0.74f, 0.14f, 0.74f), fabric);
            Sphere(p, "Botão", new Vector3(0, 0.44f, 0), new Vector3(0.05f, 0.02f, 0.05f), piping);
            return 0.44f;
        }

        /// <summary>O canto de leitura onde ele dorme e o resto da sala: estantes na parede leste, teto de ripas,
        /// rodapé de madeira, luminária de piso quente ao lado do pufe, mesinha, almofadas, livros no chão e pendentes.</summary>
        static void Cozy(Transform root, bool evening, Material wood, Material darkWood, Material steel, Material[] books, System.Random rnd, List<Light> lights)
        {
            var slat = Tri("Ripas do teto", "madeira", 0.5f, new Color(1.05f, 0.92f, 0.78f));
            var shade = Lit("Cúpula da luminária", new Color(0.95f, 0.88f, 0.72f), 0.2f, 0f, evening ? new Color(1.6f, 1.15f, 0.6f) : new Color(0.3f, 0.25f, 0.18f));
            var cushionA = Lit("Almofada azul", new Color(0.12f, 0.28f, 0.6f), 0.15f);
            var cushionB = Lit("Almofada terracota", new Color(0.72f, 0.33f, 0.2f), 0.15f);
            var rug = Tri("Tapete redondo", "carpete", 1.2f, new Color(0.55f, 0.62f, 0.78f));
            var mug = Lit("Caneca", new Color(0.92f, 0.92f, 0.9f), 0.6f);
            var blue = Lit("Azul UNIFOR", new Color(0.05f, 0.24f, 0.62f), 0.55f);

            // teto de ripas de madeira por baixo da laje escura e rodapé alto
            for (float x = -7.7f; x <= 7.8f; x += 0.42f)
                Box(root, "Ripa", new Vector3(x, 3.93f, 0f), new Vector3(0.2f, 0.06f, 11.8f), slat);
            Box(root, "Rodapé sul", new Vector3(0, 0.45f, -5.88f), new Vector3(15.8f, 0.9f, 0.05f), darkWood);
            Box(root, "Rodapé oeste", new Vector3(-7.88f, 0.45f, 0), new Vector3(0.05f, 0.9f, 11.8f), darkWood);
            Box(root, "Rodapé leste", new Vector3(7.88f, 0.45f, 3.4f), new Vector3(0.05f, 0.9f, 5.2f), darkWood);

            // estantes na parede leste e no fim da parede sul
            Shelf(root, new Vector3(7.55f, 0, 2.0f), 90f, wood, books, rnd);
            Shelf(root, new Vector3(7.55f, 0, 3.9f), 90f, wood, books, rnd);
            Shelf(root, new Vector3(7.55f, 0, -3.3f), 90f, wood, books, rnd);
            Shelf(root, new Vector3(4.0f, 0, -5.55f), 180f, wood, books, rnd);
            Shelf(root, new Vector3(5.9f, 0, -5.55f), 180f, wood, books, rnd);

            // placa da biblioteca na parede leste, acima das estantes
            var sign = new GameObject("Placa Biblioteca UNIFOR").transform;
            sign.SetParent(root, false);
            sign.localPosition = new Vector3(7.86f, 3.05f, 2.95f);
            sign.localRotation = Quaternion.Euler(0f, 270f, 0f);
            Local(sign, "Fundo", new Vector3(0, 0, 0.02f), new Vector3(3.4f, 0.55f, 0.03f), mug);
            var txt = new GameObject("Letras").transform;
            txt.SetParent(sign, false);
            txt.localPosition = new Vector3(0, 0, -0.01f);
            Letters(txt, "BIBLIOTECA  ·  UNIFOR", 0.26f, blue, new Color(0.05f, 0.24f, 0.62f));

            // tapete redondo sob o pufe, almofadas e livros espalhados
            Cyl(root, "Tapete redondo", Pufe + new Vector3(0f, 0.016f, -0.7f), new Vector3(2.8f, 0.006f, 2.8f), rug);
            var c1 = Sphere(root, "Almofada", Pufe + new Vector3(-0.85f, 0.09f, -0.15f), new Vector3(0.5f, 0.18f, 0.48f), cushionA);
            c1.transform.localRotation = Quaternion.Euler(4f, 28f, 6f);
            var c2 = Sphere(root, "Almofada", Pufe + new Vector3(0.75f, 0.08f, 0.35f), new Vector3(0.44f, 0.16f, 0.42f), cushionB);
            c2.transform.localRotation = Quaternion.Euler(-5f, -20f, 3f);
            for (int i = 0; i < 4; i++)
            {
                var b = Box(root, "Livro no chão", Pufe + new Vector3(-0.95f + i * 0.05f, 0.03f + i * 0.045f, -1.05f), new Vector3(0.22f, 0.04f, 0.3f), books[(i + 3) % 7]);
                b.transform.localRotation = Quaternion.Euler(0f, 15f + i * 9f, 0f);
            }
            var open = Box(root, "Livro aberto", Pufe + new Vector3(-0.55f, 0.025f, -1.55f), new Vector3(0.42f, 0.02f, 0.3f), mug);
            open.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);

            // mesinha com abajur, livros e caneca
            Vector3 side = Pufe + new Vector3(-0.95f, 0f, 0.55f);
            Cyl(root, "Mesinha", side + new Vector3(0, 0.5f, 0), new Vector3(0.5f, 0.02f, 0.5f), darkWood);
            Cyl(root, "Pé da mesinha", side + new Vector3(0, 0.25f, 0), new Vector3(0.05f, 0.25f, 0.05f), steel);
            Cyl(root, "Base da mesinha", side + new Vector3(0, 0.01f, 0), new Vector3(0.32f, 0.01f, 0.32f), steel);
            Cyl(root, "Caneca", side + new Vector3(0.12f, 0.57f, -0.05f), new Vector3(0.08f, 0.05f, 0.08f), mug);
            for (int i = 0; i < 3; i++)
                Box(root, "Livro na mesinha", side + new Vector3(-0.08f, 0.53f + i * 0.04f, 0.04f), new Vector3(0.2f, 0.035f, 0.27f), books[(i + 1) % 7]);

            // luminária de piso: a luz quente do cantinho
            Vector3 lamp = Pufe + new Vector3(0.95f, 0f, 0.75f);
            Cyl(root, "Haste da luminária", lamp + new Vector3(0, 0.75f, 0), new Vector3(0.03f, 0.75f, 0.03f), steel);
            Cyl(root, "Base da luminária", lamp + new Vector3(0, 0.015f, 0), new Vector3(0.3f, 0.015f, 0.3f), steel);
            Cyl(root, "Cúpula", lamp + new Vector3(0, 1.55f, 0), new Vector3(0.42f, 0.14f, 0.42f), shade);
            var l = new GameObject("Luz da luminária", typeof(Light)).GetComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.position = lamp + new Vector3(0, 1.4f, 0);
            l.type = LightType.Point;
            l.range = 4.5f;
            l.intensity = evening ? 3.2f : 0.6f;
            l.color = new Color(1f, 0.72f, 0.42f);
            l.shadows = LightShadows.Soft;
            lights.Add(l);

            // pendentes sobre as mesas de estudo
            foreach (var p in new[] { new Vector3(-3.4f, 0, 0.4f), new Vector3(-3.4f, 0, -2.6f), new Vector3(4.6f, 0, -3.3f) })
            {
                Cyl(root, "Fio do pendente", p + new Vector3(0, 3.4f, 0), new Vector3(0.01f, 0.5f, 0.01f), steel);
                Sphere(root, "Pendente", p + new Vector3(0, 2.85f, 0), new Vector3(0.34f, 0.22f, 0.34f), shade);
                var pl = new GameObject("Luz do pendente", typeof(Light)).GetComponent<Light>();
                pl.transform.SetParent(root, false);
                pl.transform.position = p + new Vector3(0, 2.7f, 0);
                pl.type = LightType.Point;
                pl.range = 3.5f;
                pl.intensity = evening ? 1.8f : 0.3f;
                pl.color = new Color(1f, 0.78f, 0.5f);
                lights.Add(pl);
            }
        }

        static GameObject Notebook()
        {
            var nb = new GameObject("Caderno");
            var cover = Lit("Capa do caderno", new Color(0.08f, 0.16f, 0.36f), 0.35f);
            var paper = Lit("Folhas do caderno", new Color(0.92f, 0.9f, 0.84f), 0.1f);
            var wire = Mat("Assets/Design/DS02/Interior/Aço da estação.mat");
            Box(nb.transform, "Capa", new Vector3(0, 0.0215f, 0), new Vector3(0.21f, 0.003f, 0.28f), cover);
            Box(nb.transform, "Folhas", new Vector3(0.004f, 0.012f, 0), new Vector3(0.2f, 0.017f, 0.27f), paper);
            Box(nb.transform, "Contracapa", new Vector3(0, 0.0015f, 0), new Vector3(0.21f, 0.003f, 0.28f), cover);
            Cyl(nb.transform, "Espiral", new Vector3(-0.106f, 0.012f, 0), new Vector3(0.016f, 0.14f, 0.016f), wire).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return nb;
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
                    if (rnd.NextDouble() < 0.07) { x += 0.12f; continue; }
                    var b = Local(shelf, "Livro", new Vector3(x + w / 2, y + 0.015f + h / 2, 0.02f), new Vector3(w, h, 0.26f), books[rnd.Next(books.Length)]);
                    if (rnd.NextDouble() < 0.06) b.transform.localRotation = Quaternion.Euler(0, 0, 12f);
                    x += w + 0.004f;
                }
            }
        }

        static GameObject DreamingBooks()
        {
            var group = new GameObject("Livros sonhando");
            var books = Enumerable.Range(0, 7).Select(k => Mat($"Assets/Design/Fases/Kit_Livro_{k}.mat")).ToArray();
            var rnd = new System.Random(31);
            for (int i = 0; i < 22; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.name = "Livro sonhando";
                b.transform.SetParent(group.transform, false);
                b.transform.position = Pufe + new Vector3(-3f + (float)rnd.NextDouble() * 6f, 0.3f + (float)rnd.NextDouble() * 1.8f,
                    -3.2f + (float)rnd.NextDouble() * 4.2f);
                b.transform.localScale = new Vector3(0.22f, 0.05f, 0.3f);
                b.GetComponent<Renderer>().sharedMaterial = books[rnd.Next(books.Length)];
                b.AddComponent<DreamFloat>();
            }
            return group;
        }

        // =================================================================== atores e câmera

        static Transform studentBody;

        static Animator Student()
        {
            // o FBX do protagonista olha para -Z; o modelo fica virado dentro de um pai que a cutscene move
            studentBody = new GameObject("Aluno").transform;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Protagonist/Protagonist.fbx"));
            go.name = "Modelo do aluno";
            go.transform.SetParent(studentBody, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = null; // a cutscene toca as animações direto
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

        static Camera MakeCamera()
        {
            var go = new GameObject("Câmera da cutscene", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 220f;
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
                c.postExposure.Override(evening ? 0.3f : 0.4f);
                c.contrast.Override(14f);
                c.saturation.Override(evening ? 8f : 6f);
                p.Add<WhiteBalance>(true).temperature.Override(evening ? 14f : 4f);
                var smh = p.Add<ShadowsMidtonesHighlights>(true);
                smh.shadows.Override(new Vector4(0.92f, 0.96f, 1.06f, 0f));
                var b = p.Add<Bloom>(true);
                b.intensity.Override(0.7f); b.threshold.Override(0.95f); b.scatter.Override(0.72f);
                p.Add<Vignette>(true).intensity.Override(0.3f);
                var dof = p.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                dof.gaussianStart.Override(9f); dof.gaussianEnd.Override(40f); dof.gaussianMaxRadius.Override(1.1f);
                var g = p.Add<FilmGrain>(true);
                g.type.Override(FilmGrainLookup.Thin1); g.intensity.Override(0.18f);
                p.Add<ScreenSpaceLensFlare>(true).intensity.Override(0.5f);
            });
            var dream = Profile("Cutscene_Sonho", p =>
            {
                var c = p.Add<ColorAdjustments>(true);
                c.colorFilter.Override(new Color(0.74f, 0.62f, 1f));
                c.saturation.Override(25f); c.hueShift.Override(-12f); c.postExposure.Override(-0.2f);
                var b = p.Add<Bloom>(true);
                b.intensity.Override(2.4f); b.threshold.Override(0.65f); b.tint.Override(new Color(0.8f, 0.6f, 1f));
                p.Add<ChromaticAberration>(true).intensity.Override(0.75f);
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

        // =================================================================== roteiro (helpers)

        sealed class ActorSpec
        {
            public Animator anim; public Transform body; public bool walk;
            public ClipKey[] clips = new ClipKey[0]; public PoseKey[] poses = new PoseKey[0]; public MoveKey[] moves = new MoveKey[0];
        }

        struct ClipInfo { public AnimationClip clip; public float length; }

        static ClipInfo Anim(string fbx, string name)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                .FirstOrDefault(c => (c.name == name || c.name.EndsWith("|" + name)) && !c.name.StartsWith("__preview__"));
            if (clip == null) throw new System.InvalidOperationException($"Animação ausente: {name} em {fbx}");
            return new ClipInfo { clip = clip, length = clip.length };
        }

        static ClipKey CK(float t, AnimationClip clip, float fade = 0f, float speed = 1f, bool hold = false) =>
            new ClipKey { time = t, clip = clip, fade = fade, speed = speed, hold = hold };
        static ClipKey CK(float t, ClipInfo clip, float fade = 0f, float speed = 1f, bool hold = false) => CK(t, clip.clip, fade, speed, hold);
        static CamKey K(float t, Vector3 pos, Vector3 look, float fov, bool cut = false) =>
            new CamKey { time = t, position = pos, euler = Quaternion.LookRotation(look - pos).eulerAngles, fov = fov, cut = cut };
        static PoseKey P(float t, string pose, float blend = 0f) => new PoseKey { time = t, pose = pose, blendSeconds = blend };
        static MoveKey M(float t, Vector3 pos, float yaw, bool linear = false) => new MoveKey { time = t, position = pos, euler = new Vector3(0, yaw, 0), linear = linear };
        static MoveKey MR(float t, Vector3 pos, Vector3 euler) => new MoveKey { time = t, position = pos, euler = euler };
        static Caption Cap(float a, float b, string pt, string en) => new Caption { start = a, end = b, pt = pt, en = en };

        static CutsceneDirector NewDirector(out SerializedObject so, float duration, CutsceneExit exit, Camera cam)
        {
            var d = new GameObject("Diretor da cutscene").AddComponent<CutsceneDirector>();
            so = new SerializedObject(d);
            so.FindProperty("duration").floatValue = duration;
            so.FindProperty("exit").enumValueIndex = (int)exit;
            so.FindProperty("shotCamera").objectReferenceValue = cam;
            return d;
        }

        static void Cams(SerializedObject so, params CamKey[] keys)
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
                e.FindPropertyRelative("cut").boolValue = keys[i].cut;
            }
        }

        static void Actors(SerializedObject so, params ActorSpec[] list)
        {
            var p = so.FindProperty("actors");
            p.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++)
            {
                var e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("animator").objectReferenceValue = list[i].anim;
                e.FindPropertyRelative("body").objectReferenceValue = list[i].body;
                e.FindPropertyRelative("driveLocomotion").boolValue = list[i].walk;
                var clips = e.FindPropertyRelative("clips");
                clips.arraySize = list[i].clips.Length;
                for (int k = 0; k < list[i].clips.Length; k++)
                {
                    var q = clips.GetArrayElementAtIndex(k); var c = list[i].clips[k];
                    q.FindPropertyRelative("time").floatValue = c.time;
                    q.FindPropertyRelative("clip").objectReferenceValue = c.clip;
                    q.FindPropertyRelative("speed").floatValue = c.speed;
                    q.FindPropertyRelative("offset").floatValue = c.offset;
                    q.FindPropertyRelative("fade").floatValue = c.fade;
                    q.FindPropertyRelative("hold").boolValue = c.hold;
                }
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
                    q.FindPropertyRelative("linear").boolValue = list[i].moves[k].linear;
                }
            }
        }

        static void Captions(SerializedObject so, params Caption[] list)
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

        static void Sounds(SerializedObject so, List<(float t, string sound, float volume)> cues)
        {
            var p = so.FindProperty("sounds");
            p.arraySize = cues.Count;
            for (int i = 0; i < cues.Count; i++)
            {
                var e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("time").floatValue = cues[i].t;
                e.FindPropertyRelative("sound").stringValue = cues[i].sound;
                e.FindPropertyRelative("volume").floatValue = cues[i].volume;
            }
        }

        static void Lights(SerializedObject so, Light[] lights)
        {
            var p = so.FindProperty("animatedLights");
            p.arraySize = lights.Length;
            for (int i = 0; i < lights.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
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

        // =================================================================== materiais e utilitários

        static Material Tri(string name, string set, float tiling, Color tint)
        {
            Folders();
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Dreamscape/Triplanar Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/Biblioteca/{set}_albedo.png"));
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/Biblioteca/{set}_normal.png"));
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/Biblioteca/{set}_mask.png"));
            m.SetFloat("_Tiling", tiling); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 1f);
            m.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Lit(string name, Color color, float smooth, float metal = 0f, Color? emission = null)
        {
            Folders();
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emission.HasValue && emission.Value.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Unlit(string name, Color color)
        {
            Folders();
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material WallMaterial()
        {
            Folders();
            string path = $"{Folder}/Parede UNIFOR.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Mat("Assets/Design/DS02/Interior/Reboco ocre.mat")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", new Color(1.12f, 1.1f, 1.05f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material PanelMaterial(bool on) => Unlit($"Painel de luz {(on ? "aceso" : "apagado")}", on ? new Color(2.2f, 2.1f, 1.9f) : new Color(0.8f, 0.8f, 0.8f));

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
                Color low = evening ? new Color(1f, 0.72f, 0.38f) : new Color(0.98f, 0.9f, 0.82f);
                for (int y = 0; y < 256; y++)
                {
                    float t = y / 255f;
                    Color c = t < 0.45f ? Color.Lerp(low, mid, t / 0.45f) : Color.Lerp(mid, top, (t - 0.45f) / 0.55f);
                    for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
                }
                tex.Apply();
                AssetDatabase.CreateAsset(tex, texPath);
            }
            var m = Unlit(name, evening ? new Color(1.5f, 1.4f, 1.4f) : new Color(0.85f, 0.88f, 0.95f));
            m.SetTexture("_BaseMap", tex);
            return m;
        }

        static string Save(Scene scene, string name)
        {
            string path = $"Assets/Scenes/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return "salvo " + path;
        }

        static string AddToBuild()
        {
            var list = EditorBuildSettings.scenes.ToList();
            foreach (var name in new[] { "Cutscene_Abertura", "Cutscene_Final" })
            {
                string path = $"Assets/Scenes/{name}.unity";
                if (list.All(s => s.path != path)) list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
            return "build: " + list.Count + " cenas";
        }

        static void Folders()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Design", "Cutscenes");
        }

        static Material Mat(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject Prop(string path, string name, float width)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = asset != null ? (GameObject)PrefabUtility.InstantiatePrefab(asset) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = Bounds(go);
                float size = Mathf.Max(b.size.x, b.size.z);
                if (size > 0.001f) go.transform.localScale *= width / size;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return go;
        }

        static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 local, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        static GameObject Box(Transform parent, string name, Vector3 local, Vector3 size, Material m) => Prim(PrimitiveType.Cube, parent, name, local, size, m);
        static GameObject Local(Transform parent, string name, Vector3 local, Vector3 size, Material m) => Prim(PrimitiveType.Cube, parent, name, local, size, m);
        static GameObject Cyl(Transform parent, string name, Vector3 local, Vector3 size, Material m) => Prim(PrimitiveType.Cylinder, parent, name, local, size, m);
        static GameObject Sphere(Transform parent, string name, Vector3 local, Vector3 size, Material m) => Prim(PrimitiveType.Sphere, parent, name, local, size, m);
    }
}
