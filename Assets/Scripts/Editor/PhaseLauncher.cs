using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Janela para testar o jogo: lista as cenas do build, abre qualquer uma já em Play e, durante o Play,
    /// pula para a fase anterior/seguinte sem precisar completar a atual. Só existe no Editor.
    /// </summary>
    public sealed class PhaseLauncher : EditorWindow
    {
        Vector2 scroll;

        [MenuItem("Dreamscape/Testar fases %#j")]
        static void Open() => GetWindow<PhaseLauncher>("Testar fases");

        void OnGUI()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;

            if (EditorApplication.isPlaying)
            {
                Scene active = SceneManager.GetActiveScene();
                EditorGUILayout.LabelField("Rodando agora", active.name, EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(active.buildIndex <= 0))
                        if (GUILayout.Button("<< Fase anterior")) Jump(active.buildIndex - 1);
                    if (GUILayout.Button("Reiniciar")) Jump(active.buildIndex);
                    using (new EditorGUI.DisabledScope(active.buildIndex < 0 || active.buildIndex + 1 >= SceneManager.sceneCountInBuildSettings))
                        if (GUILayout.Button("Próxima fase >>")) Jump(active.buildIndex + 1);
                }
                if (GUILayout.Button("Parar")) EditorApplication.isPlaying = false;
                EditorGUILayout.Space();
            }

            EditorGUILayout.LabelField("Cenas do build (clique para jogar)", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            int index = 0;
            foreach (EditorBuildSettingsScene s in scenes)
            {
                if (!s.enabled) continue;
                string label = index + "  " + Path.GetFileNameWithoutExtension(s.path);
                int buildIndex = index++;
                if (GUILayout.Button(label, EditorStyles.miniButtonLeft))
                {
                    if (EditorApplication.isPlaying) Jump(buildIndex);
                    else PlayFrom(s.path);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        void OnInspectorUpdate() => Repaint();

        static void Jump(int buildIndex)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex, LoadSceneMode.Single);
        }

        static void PlayFrom(string path)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
    }
}
