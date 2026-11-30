using System.Linq;
using Dreamscape.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Liga a Moema perseguidora numa fase: ativa o objeto "Moema" da cena e põe o <see cref="MoemaChaser"/>.</summary>
    public static class MoemaChaseSetup
    {
        public static string Apply(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject moema = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).FirstOrDefault(g => g.name == "Moema");
            if (moema == null) return "sem Moema em " + scenePath;
            moema.SetActive(true);
            if (!moema.TryGetComponent<MoemaChaser>(out _)) moema.AddComponent<MoemaChaser>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "Moema perseguidora em " + scenePath;
        }
    }
}
