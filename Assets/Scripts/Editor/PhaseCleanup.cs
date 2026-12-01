using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Esconde os textos de desenvolvimento (rótulos 3D, placas de revisão) de uma fase. Os componentes continuam
    /// na cena, só sem renderizar: scripts que atualizam o texto e os testes que o leem seguem funcionando.
    /// </summary>
    public static class PhaseCleanup
    {
        public static string HideDevText(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            int hidden = 0;
            foreach (TextMesh label in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TextMesh>(true)))
                foreach (Renderer r in label.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) { r.enabled = false; hidden++; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"{hidden} renderizadores de texto escondidos";
        }
    }
}
