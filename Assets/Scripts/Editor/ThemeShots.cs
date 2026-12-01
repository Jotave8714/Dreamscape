using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Duas fotos por fase: a vista do jogador e uma vista do alto olhando o caminho e o céu.</summary>
    public static class ThemeShots
    {
        public static string Run(string scenesCsv, string dir)
        {
            Directory.CreateDirectory(dir);
            int n = 0;
            foreach (string s in scenesCsv.Split(','))
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{s}.unity", OpenSceneMode.Single);
                Camera cam = Camera.main;
                if (cam == null) continue;
                Vector3 p = cam.transform.position, f = cam.transform.forward; f.y = 0; f.Normalize();
                PhaseShots.Shoot(cam, p, p + f * 10f, Path.Combine(dir, $"{s}_a.png"));
                PhaseShots.Shoot(cam, p - f * 6f + Vector3.up * 9f, p + f * 30f + Vector3.up * 6f, Path.Combine(dir, $"{s}_b.png"));
                n++;
            }
            return n + " fases";
        }
    }
}
