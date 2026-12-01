using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dreamscape.EditorTools
{
    public static class PhaseSignage
    {
        const string GeneratedPrefix = "Letreiro - ";
        const string PanelName = "Placa - painel";
        const string FrameName = "Placa - moldura";

        // Pistas que revelam uma regra invisível, distinguem rotas ou fazem parte da narrativa.
        static readonly Dictionary<string, string> Clues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ONDE HÁ LUZ, HÁ CHÃO"] = "Onde há luz, há chão",
            ["ONDE HA LUZ, HA CHAO"] = "Onde há luz, há chão",
            ["PISO QUE TREME CAI - CORRA"] = "O piso cede",
            ["ESCUDO = 1 TOQUE"] = "Escudo · protege uma vez",
            ["4  ESCUDO = 1 TOQUE"] = "Escudo · protege uma vez",
            ["Procure o poder no fundo"] = "Só com pulo duplo\nPoder no fundo da oficina",
            ["ROTA ALTA: SO COM PULO DUPLO"] = "Rota alta · pulo duplo",
            ["3  RAPIDO E FRAGIL"] = "Caminho curto · piso frágil",
            ["OU LONGO E FIRME"] = "Caminho longo · piso firme",
            ["ACORDOU?"] = "Acordou?",
            ["onde ha tapete, da para parar"] = "Tapetes marcam áreas seguras",
            ["siga os abajures verdes"] = "Siga os abajures verdes",
            ["a pluma leva ao oeste"] = "Oeste · rota da pluma",
            ["PLUMA: PELO VAZIO"] = "Rota da pluma",
            ["MESAS: PELO PENDULO"] = "Rota das mesas",
            ["ficha escura se apaga"] = "Fichas escuras cedem",
            ["CORRA: AS FICHAS SE APAGAM"] = "As fichas cedem · atravesse correndo",
            ["VELOCIDADE: SALTE E NAO PARE"] = "Poder de velocidade",
            ["OS FEIXES ANDAM EM ONDA"] = "Feixes em sequência",
            ["ATALHO: SO COM A PLUMA"] = "Atalho · só com a pluma",
            ["ROTA DAS PRENSAS"] = "Rota das prensas",
            ["TETO BAIXO: SO PASSA NO RITMO"] = "Teto baixo",
            ["ULTIMO DEGRAU: PULO DUPLO"] = "Último degrau · pulo duplo",
            ["PONTE DOS FEIXES"] = "Ponte dos feixes",
            ["ESCADA DE PAGINAS"] = "Escada de páginas",
            ["SO A PLUMA ALCANCA O FAROL"] = "Farol · só com a pluma",
            ["AS ESTRELAS MARCAM O CHAO"] = "Estrelas marcam o chão",
            ["PASSE LOGO DEPOIS DO COMETA"] = "Passe depois do cometa",
            ["A PLUMA LEVA AS ILHAS"] = "Ilhas · rota da pluma",
            ["TETO BAIXO: SIGA A ONDA"] = "Teto baixo",
            ["PULO DUPLO: SUBA A LUNETA"] = "Luneta · pulo duplo",
            ["SALTE A SERRA"] = "Serra · pulo duplo",
            ["CORRA: AS CARTEIRAS CEDEM"] = "As carteiras cedem",
            ["4,4 M: SO COM PRESSA"] = "Poder de velocidade",
            ["MAR DE PAGINAS: PLUMA"] = "Mar de páginas · pluma",
            ["PULO DUPLO: SUBA E SALTE"] = "Escada · pulo duplo",
            ["SALTE QUANDO ELA VIER"] = "Salte quando a serra vier",
            ["BOM DIA"] = "Bom dia",
            ["ATALHO"] = "Atalho",
            ["SIGA AS MARGENS AZUIS"] = "Siga as margens azuis",
            ["ESPACO + ESPACO: SUBA OS LIVROS"] = "Subida · pulo duplo"
        };

        internal static bool TryGetClue(string text, out string clue) => Clues.TryGetValue(text, out clue);

        // Usado também pelos geradores, para que recriar uma fase mantenha a sinalização.
        internal static void Mount(TextMesh label)
        {
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(1f, 0.94f, 0.79f);
            Renderer textRenderer = label.GetComponent<Renderer>();
            Bounds bounds = textRenderer.localBounds;
            var panelSize = new Vector2(Mathf.Max(0.75f, bounds.size.x + 0.34f),
                Mathf.Max(0.32f, bounds.size.y + 0.23f));

            Transform legacyPanel = label.transform.Find("Fundo DS09");
            if (legacyPanel != null)
                UnityEngine.Object.DestroyImmediate(legacyPanel.gameObject);

            PutPanel(label.transform, PanelName, bounds.center + Vector3.forward * 0.030f,
                new Vector3(panelSize.x, panelSize.y, 0.030f), "Assets/Design/DS09/SignBackground.mat");
            PutPanel(label.transform, FrameName, bounds.center + Vector3.forward * 0.053f,
                new Vector3(panelSize.x + 0.06f, panelSize.y + 0.06f, 0.030f),
                "Assets/Design/Fases/Kit_Latao.mat");

            float height = label.transform.position.y - panelSize.y * 0.5f;
            if (height > 0.05f && (label.text == "Atalho" || label.text == "Siga as margens azuis" || label.text == "Velocidade"))
            {
                PutPanel(label.transform, "Placa - suporte", new Vector3(0f, -label.transform.position.y + height * 0.5f, 0.062f),
                    new Vector3(0.075f, height, 0.075f), "Assets/Design/Fases/Kit_MadeiraEscura.mat");
            }
        }

        static void PutPanel(Transform sign, string name, Vector3 position, Vector3 size, string materialPath)
        {
            Transform child = sign.Find(name);
            if (child == null)
            {
                GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                panel.name = name;
                UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
                child = panel.transform;
                child.SetParent(sign, false);
            }
            child.localPosition = position;
            child.localScale = size;
            var renderer = child.GetComponent<Renderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public static void ApplyToCampaign()
        {
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var entry in EditorBuildSettings.scenes.Where(entry => entry.enabled))
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(entry.path);
                    bool first = name == "DS07_Fase1_Jogavel";
                    bool second = name == "DS09_Fase2_Jogavel";
                    if (!first && !second && !name.StartsWith("Fase", StringComparison.Ordinal))
                        continue;

                    var scene = EditorSceneManager.OpenScene(entry.path);
                    foreach (TextMesh label in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TextMesh>(true)))
                    {
                        if (label.name.StartsWith(GeneratedPrefix, StringComparison.Ordinal))
                        {
                            string original = label.name.Substring(GeneratedPrefix.Length);
                            if (!TryGetClue(original, out string clue))
                                UnityEngine.Object.DestroyImmediate(label.gameObject);
                            else
                            {
                                label.text = clue;
                                Mount(label);
                            }
                        }
                        else if ((first || second) && label.gameObject.activeInHierarchy)
                            UpdateOpeningSign(label, first);
                    }
                    if (!EditorSceneManager.SaveScene(scene))
                        throw new InvalidOperationException($"Falha ao salvar a sinalização em {entry.path}.");
                }
            }
            finally
            {
                if (previous.Length > 0 && previous.All(entry => !string.IsNullOrEmpty(entry.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        static void UpdateOpeningSign(TextMesh label, bool first)
        {
            string text = label.text.Trim();
            if (first && (text.StartsWith("PISTA:", StringComparison.Ordinal) || text == "Marcas azuis indicam chão firme"))
                label.text = "Marcas azuis indicam chão firme";
            else if (first && (text.StartsWith("N4 / SALTO DUPLO", StringComparison.Ordinal) || text == "Pulo duplo"))
                label.text = "Pulo duplo";
            else if (!first && (text.StartsWith("PEGUE A VELOCIDADE", StringComparison.OrdinalIgnoreCase) || text == "Velocidade"))
            {
                label.text = "Velocidade";
                label.characterSize = 0.024f;
                Vector3 position = label.transform.position;
                label.transform.position = new Vector3(position.x, 0.8f, position.z);
            }
            else if (!first && (text.StartsWith("CORRA RETO", StringComparison.Ordinal) ||
                     text.StartsWith("OLHE PARA O LADO", StringComparison.Ordinal) ||
                     text.StartsWith("PONTE TEMPORARIA", StringComparison.Ordinal) ||
                     text == "CRUZE A FAIXA" || text == "DESVIO"))
            {
                // Pegadinha, pista de desvio e aviso dinâmico da ponte permanecem na cena.
            }
            else
            {
                label.gameObject.SetActive(false);
                return;
            }
            Mount(label);
        }
    }
}
