using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Alonga as Fases 1 e 2 (feitas à mão) com um trecho novo de plataformas e armadilhas depois do antigo fim.
    /// Usa o <see cref="PhaseKit"/> em modo Dress sob uma raiz própria ("Extensão da Fase N"), leva a porta de
    /// conclusão para o fim do trecho novo e deixa uma placa onde ela ficava. Rodar de novo recria só a extensão.
    ///
    /// Pulo do jogador: 1,1 m de altura, corrida a 5 m/s (vão máximo ~2,9 m subindo 0,5 m). Os vãos aqui ficam
    /// entre 0,2 e 1,4 m e as subidas em 0,5 m: o desafio é o ritmo das armadilhas, não a distância do pulo.
    /// </summary>
    public static class PhaseExtensions
    {
        const string PhaseOnePath = "Assets/Scenes/DS07_Fase1_Jogavel.unity";
        const string PhaseTwoPath = "Assets/Scenes/DS09_Fase2_Jogavel.unity";
        const string PhaseOneRoot = "Extensão da Fase 1";
        const string PhaseTwoRoot = "Extensão da Fase 2";

        static readonly Color Warm = new Color(1f, 0.84f, 0.62f);
        static readonly Color Danger = new Color(1f, 0.38f, 0.28f);

        [MenuItem("Dreamscape/Fases/Alongar Fases 1 e 2")]
        static void ApplyMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Apply());
        }

        public static string Apply()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Extend(PhaseOnePath, PhaseTheme.Fase1, PhaseOneRoot, BuildPhaseOne));
            sb.AppendLine(Extend(PhaseTwoPath, PhaseTheme.Fase2, PhaseTwoRoot, BuildPhaseTwo));
            EditorSceneManager.OpenScene(PhaseOnePath, OpenSceneMode.Single);
            return sb.ToString();
        }

        static string Extend(string path, PhaseTheme theme, string rootName, System.Func<PhaseKit, Transform, string> build)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            PhaseKit kit = PhaseKit.Dress(scene, theme, rootName);
            Transform root = null;
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == rootName)
                    root = go.transform;
            string report = build(kit, root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return scene.name + ": " + report;
        }

        // ------------------------------------------------------------------ Fase 1: volta pelo alto

        // Depois do patamar final (N6, topo 3,6 m), a porta foge: o jogador volta sobre o vão pelo alto, de livro em
        // livro, até uma varanda acima da entrada. Cair no vão reinicia; cair sobre a entrada só custa a subida.
        static string BuildPhaseOne(PhaseKit kit, Transform root)
        {
            Transform lights = Group(root, "Luzes da extensão");

            // E1: degrau logo à frente do patamar final, coberto de espinhos em ciclo (pular quando recolhem)
            Platform(kit, lights, "E1 - Degrau dos espinhos", new Vector3(0.5f, 4.1f, 17.9f), new Vector2(2f, 2f));
            Hazard(lights, kit.Spikes("Espinhos do degrau", new Vector3(0.5f, 4.1f, 17.9f), true, 1.0f, 1.8f, 0f));

            // E2: ponte larga sobre o vão com um pêndulo cruzando e um laser no fim
            Platform(kit, lights, "E2 - Ponte do pendulo", new Vector3(0.5f, 4.1f, 12.9f), new Vector2(3f, 6f));
            Hazard(lights, kit.Pendulum("Pendulo da ponte", new Vector3(0.5f, 4.1f, 14.4f), 55f, 2.4f, 0f, 0f), 1.2f);
            Hazard(lights, kit.Laser("Laser da ponte", new Vector3(0.5f, 4.1f, 11.2f), 0f, 1.2f, 1.6f, 0.5f));

            // E3: patamar com uma serra indo e voltando no caminho para leste
            Platform(kit, lights, "E3 - Patamar da serra", new Vector3(0.5f, 4.6f, 7.6f), new Vector2(2.6f, 2.6f));
            Hazard(lights, kit.Saw("Serra do patamar", new Vector3(-0.5f, 4.6f, 7.3f), new Vector3(2f, 0f, 0f), 2.6f));

            // E4: livros que cedem (não dá para parar)
            Hazard(lights, kit.CrumblingPlatform("Livro que cede 1", new Vector3(3.1f, 4.6f, 7.6f), new Vector2(1.8f, 1.8f)), 0f, Warm);
            Hazard(lights, kit.CrumblingPlatform("Livro que cede 2", new Vector3(5.7f, 4.6f, 7.6f), new Vector2(1.8f, 1.8f)), 0f, Warm);
            Hazard(lights, kit.CrumblingPlatform("Livro que cede 3", new Vector3(8.0f, 5.1f, 6.9f), new Vector2(1.8f, 1.8f)), 0f, Warm);

            // E5 e E6: torre no canto leste e a passarela de volta para oeste, sobre a entrada
            Platform(kit, lights, "E5 - Torre leste", new Vector3(8.0f, 5.1f, 4.4f), new Vector2(1.8f, 2.6f));
            Platform(kit, lights, "E6 - Passarela das laminas", new Vector3(1.1f, 5.1f, 4.4f), new Vector2(12f, 1.6f), 3);
            Hazard(lights, kit.Press("Prensa da passarela", new Vector3(4.6f, 5.1f, 4.4f), 1.8f, 0.8f, 0f, 0f));
            Hazard(lights, kit.Pendulum("Pendulo da passarela", new Vector3(1.6f, 5.1f, 4.4f), 50f, 2.2f, 0.7f, 90f), 1.2f);
            Hazard(lights, kit.Spikes("Espinhos da passarela", new Vector3(-1.4f, 5.1f, 4.4f), true, 1.0f, 1.6f, 0.4f));
            Hazard(lights, kit.Laser("Laser da passarela", new Vector3(-3.6f, 5.1f, 4.4f), 90f, 1.2f, 1.6f, 1.0f));

            // E7: varanda da saída, acima da entrada (vista desde o começo da fase)
            Platform(kit, lights, "E7 - Varanda da saida", new Vector3(-6.4f, 5.6f, 4.4f), new Vector2(2.6f, 3f));
            string moved = MoveGoal(kit.Scene, new Vector3(-7.3f, 5.6f, 4.4f), -90f);

            // power-ups: supervelocidade no começo da rampa do piso falso (antes do ponto em que ela cede, a 60%)
            // e super pulo (Pluma, gravidade baixa) na primeira pedra voadora
            string ramp = RampPoint(new Vector3(4.8f, 3f, 8.6f), out Vector3 rampFloor);
            kit.Pickup(PickupKind.Speed, rampFloor);
            kit.Pickup(PickupKind.Gravity, new Vector3(-5.3f, 0.3f, 7.5f));

            string moema = PlaceMoema(kit.Scene, new Vector3(-11.8f, 3.9f, 1.2f), 90f);
            return "extensão com 9 plataformas e 9 armadilhas; " + moved + "; supervelocidade " + ramp + "; " + moema;
        }

        // ------------------------------------------------------------------ Fase 2: telhado das assombrações

        // Depois do patamar final (topo 0), a saída foge para o vão ao norte do casarão: degrau de espinhos, ponte do
        // laser e do pêndulo, serra, pisos que cedem, mirante e a passarela da prensa até o novo patamar da saída,
        // a oeste, alto demais para ser alcançado da ponte de pisos temporários.
        static string BuildPhaseTwo(PhaseKit kit, Transform root)
        {
            Transform lights = Group(root, "Luzes da extensão");

            Platform(kit, lights, "G1 - Degrau dos espinhos", new Vector3(4.6f, 0.5f, 21.4f), new Vector2(2f, 2f));
            Hazard(lights, kit.Spikes("Espinhos do degrau", new Vector3(4.6f, 0.5f, 21.4f), true, 1.0f, 1.8f, 0f));

            Platform(kit, lights, "G2 - Ponte do laser", new Vector3(4.6f, 0.5f, 26.4f), new Vector2(3f, 6f));
            Hazard(lights, kit.Laser("Laser da ponte", new Vector3(4.6f, 0.5f, 24.6f), 0f, 1.2f, 1.6f, 0.3f));
            Hazard(lights, kit.Pendulum("Pendulo da ponte", new Vector3(4.6f, 0.5f, 27.9f), 55f, 2.4f, 1.1f, 0f), 1.2f);

            Platform(kit, lights, "G3 - Patamar da serra", new Vector3(4.6f, 1.0f, 31.3f), new Vector2(2.6f, 2.6f));
            Hazard(lights, kit.Saw("Serra do patamar", new Vector3(3.6f, 1.0f, 31.0f), new Vector3(2f, 0f, 0f), 2.6f));

            Hazard(lights, kit.CrumblingPlatform("Piso que cede 1", new Vector3(1.8f, 1.0f, 31.3f), new Vector2(1.8f, 1.8f)), 0f, Warm);
            Hazard(lights, kit.CrumblingPlatform("Piso que cede 2", new Vector3(-0.8f, 1.0f, 31.3f), new Vector2(1.8f, 1.8f)), 0f, Warm);
            Hazard(lights, kit.CrumblingPlatform("Piso que cede 3", new Vector3(-3.4f, 1.0f, 31.3f), new Vector2(1.8f, 1.8f)), 0f, Warm);
            Hazard(lights, kit.CrumblingPlatform("Piso que cede 4", new Vector3(-5.8f, 1.0f, 31.3f), new Vector2(1.8f, 1.8f)), 0f, Warm);

            Platform(kit, lights, "G5 - Mirante", new Vector3(-8.4f, 1.5f, 31.3f), new Vector2(2.6f, 2.6f));

            Platform(kit, lights, "G6 - Passarela da prensa", new Vector3(-8.6f, 1.5f, 26.8f), new Vector2(1.6f, 6f), 2);
            Hazard(lights, kit.Press("Prensa da passarela", new Vector3(-8.6f, 1.5f, 28.2f), 1.8f, 0.8f, 0f, 0f));
            Hazard(lights, kit.Laser("Laser da passarela", new Vector3(-8.6f, 1.5f, 25.2f), 0f, 1.2f, 1.6f, 0.8f));

            Platform(kit, lights, "G7 - Patamar da saida", new Vector3(-8.8f, 2.0f, 21.6f), new Vector2(2.4f, 2.4f));
            string moved = MoveGoal(kit.Scene, new Vector3(-8.8f, 2.0f, 21.4f), 180f);
            // jaula da Moema na beira do chão do salão, entre as duas arandelas da parede leste
            moved += "; " + PlaceMoema(kit.Scene, new Vector3(7.1f, 0f, 4.5f), -90f);

            Sign(root, "A SAÍDA FUGIU!\nPULE PARA O NORTE", new Vector3(3.2f, 1.6f, 16.1f), 90f);
            string fall = EnsureFallFallback(kit.Scene);
            return "extensão com 10 plataformas e 8 armadilhas; " + moved + "; " + fall;
        }

        // ------------------------------------------------------------------ ajudantes

        static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Platform(PhaseKit kit, Transform lights, string name, Vector3 top, Vector2 size, int lamps = 1)
        {
            kit.Platform(name, top, size);
            // luz quente acima: as plataformas flutuam no escuro do salão
            for (int i = 0; i < lamps; i++)
            {
                float t = lamps == 1 ? 0.5f : i / (float)(lamps - 1);
                Vector3 along = size.x >= size.y
                    ? new Vector3(Mathf.Lerp(-size.x * 0.4f, size.x * 0.4f, t), 0f, 0f)
                    : new Vector3(0f, 0f, Mathf.Lerp(-size.y * 0.4f, size.y * 0.4f, t));
                Lamp(lights, "Luz - " + name, top + along + Vector3.up * 2.4f, Warm, 6.5f, 2.2f);
            }
        }

        static void Hazard(Transform lights, GameObject hazard, float height = 1.8f, Color? color = null)
        {
            if (hazard == null)
                return;
            Vector3 p = hazard.transform.position;
            // pêndulos têm o pivô no alto: a luz fica perto da bola
            if (hazard.name.Contains("Pendulo"))
                p += Vector3.down * 2.6f;
            Lamp(lights, "Luz - " + hazard.name, p + Vector3.up * height, color ?? Danger, 4.5f, 1.6f);
        }

        static void Lamp(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        // leva a porta de conclusão (e o visual do portal, se estiver separado dela) para o fim do trecho novo,
        // mantendo a mesma altura em relação ao piso
        static string MoveGoal(Scene scene, Vector3 floor, float yaw)
        {
            PhaseGoal goal = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                goal = go.GetComponentInChildren<PhaseGoal>(true);
                if (goal != null) break;
            }
            if (goal == null)
                return "SEM PORTA DE CONCLUSÃO";

            Transform door = goal.transform;
            Physics.SyncTransforms();
            float height = Physics.Raycast(door.position, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore)
                ? door.position.y - hit.point.y
                : 1.4f;
            // alguém já levou a porta (rodando de novo): mede pelo piso novo
            if (height > 3f || height < 0.5f) height = 1.4f;

            Vector3 oldPosition = door.position;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Inverse(door.rotation);
            Vector3 newPosition = floor + Vector3.up * height;

            // visuais do portal que não são filhos da porta mas estão colados nela
            var companions = new List<Transform>();
            // (DreamGateVisual é interno do assembly do jogo: procura pelo nome do tipo)
            foreach (var visual in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (visual.GetType().Name == "DreamGateVisual" && !visual.transform.IsChildOf(door) &&
                    Vector3.Distance(visual.transform.position, oldPosition) < 2f)
                    companions.Add(visual.transform);

            door.SetPositionAndRotation(newPosition, Quaternion.Euler(0f, yaw, 0f));
            foreach (Transform c in companions)
                c.SetPositionAndRotation(newPosition + turn * (c.position - oldPosition), turn * c.rotation);
            return $"porta levada de {oldPosition:F1} para {newPosition:F1} (+{companions.Count} visual)";
        }

        // ponto na superfície da rampa (raio de cima, ignorando gatilhos)
        static string RampPoint(Vector3 above, out Vector3 floor)
        {
            Physics.SyncTransforms();
            if (Physics.Raycast(above, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                floor = hit.point;
                return $"em {floor:F1} ({hit.collider.name})";
            }
            floor = above - Vector3.up * 7.7f;
            return "SEM RAMPA";
        }

        // posição inicial (jaula) da Moema colocada na cena
        static string PlaceMoema(Scene scene, Vector3 feet, float yaw)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == "Moema")
                {
                    go.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
                    return $"Moema em {feet:F1}";
                }
            return "SEM MOEMA NA CENA";
        }

        // a extensão da Fase 2 vai até z 33: garante que cair de lá também reinicia (o volume original acaba em z 32)
        static string EnsureFallFallback(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                foreach (var zone in go.GetComponentsInChildren<PhaseFallZone>(true))
                {
                    var so = new SerializedObject(zone);
                    SerializedProperty check = so.FindProperty("checkPlayerBelowHeight");
                    SerializedProperty height = so.FindProperty("fallbackHeight");
                    if (!check.boolValue)
                    {
                        check.boolValue = true;
                        height.floatValue = -10f;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        return "queda abaixo de y -10 agora reinicia";
                    }
                    return $"queda já reinicia abaixo de y {height.floatValue}";
                }
            return "sem zona de queda";
        }

        static void Sign(Transform parent, string text, Vector3 position, float yaw)
        {
            var go = new GameObject("Letreiro - " + text.Replace('\n', ' '));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.12f * 0.45f;
            tm.fontSize = 64;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            PhaseSignage.Mount(tm);
        }
    }
}
