using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Fase 2: o jogador nasce no fundo do corredor dos quartos, olhando para o salão e a ponte. Assim os quartos
    /// (com o raio no Gabinete) ficam à frente e antes da ponte. Geometria e percurso continuam os mesmos.
    /// </summary>
    public static class PhaseTwoSpawnMove
    {
        static readonly Vector3 Spawn = new Vector3(0f, 0f, -15.4f);

        public static string Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/DS09_Fase2_Jogavel.unity", OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            if (player == null) return "Player ausente";
            float y = player.transform.position.y;
            player.transform.SetPositionAndRotation(new Vector3(Spawn.x, y, Spawn.z), Quaternion.identity);
            var marker = GameObject.Find("Spawn - inicio Fase 2");
            if (marker != null)
                marker.transform.position = new Vector3(Spawn.x, marker.transform.position.y, Spawn.z);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"jogador nasce em {player.transform.position} olhando para +Z";
        }
    }
}
