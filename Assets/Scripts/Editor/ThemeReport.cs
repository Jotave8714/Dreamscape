using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    public static class ThemeReport
    {
        public static string Run(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var sb = new StringBuilder();
            sb.AppendLine("roots: " + string.Join(", ", scene.GetRootGameObjects().Select(g => g.name + "(" + g.GetComponentsInChildren<Renderer>(true).Length + ")")));
            foreach (var root in scene.GetRootGameObjects())
            {
                var mats = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null)
                    .GroupBy(m => m.name).OrderByDescending(g => g.Count()).Take(14).Select(g => g.Key + ":" + g.Count());
                sb.AppendLine("[" + root.name + "] " + string.Join(" ", mats));
            }
            var cols = Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).Where(c => !c.isTrigger && c.bounds.size.y < 2f && c.bounds.size.x * c.bounds.size.z >= 2f).ToArray();
            if (cols.Length > 0) { var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds); sb.AppendLine("area " + b.min + " " + b.max); }
            var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
            if (all.Length > 0) { var b = all[0].bounds; foreach (var r in all) b.Encapsulate(r.bounds); sb.AppendLine("render " + b.min + " " + b.max); }
            var cam = Camera.main; if (cam != null) sb.AppendLine("cam " + cam.clearFlags + " far " + cam.farClipPlane);
            return sb.ToString();
        }
    }
}
