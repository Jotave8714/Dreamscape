using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Lista materiais, shaders, luzes e textos da cena aberta, para revisar o visual de uma fase.</summary>
    public static class SceneDiagnostics
    {
        public static string Dump()
        {
            var sb = new StringBuilder();
            var byMat = new Dictionary<string, (int count, string shader, string example)>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    string key = m == null ? "<null>" : m.name + " @" + AssetDatabase.GetAssetPath(m);
                    string shader = m == null || m.shader == null ? "<none>" : m.shader.name;
                    if (byMat.TryGetValue(key, out var v)) byMat[key] = (v.count + 1, shader, v.example);
                    else byMat[key] = (1, shader, Path(r.transform));
                }
            }
            sb.AppendLine("MATERIAIS:");
            foreach (var kv in byMat.OrderByDescending(k => k.Value.count))
                sb.AppendLine($"  {kv.Value.count,4}  {kv.Key}  [{kv.Value.shader}]  ex: {kv.Value.example}");
            sb.AppendLine("LUZES:");
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                sb.AppendLine($"  {l.type} {l.intensity:0.##} r={l.range:0.#} {ColorUtility.ToHtmlStringRGB(l.color)} sh={l.shadows} {Path(l.transform)}");
            sb.AppendLine("TEXTOS:");
            foreach (TextMesh t in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                sb.AppendLine($"  active={t.gameObject.activeInHierarchy} '{t.text.Replace("\n", " / ")}' {Path(t.transform)}");
            sb.AppendLine($"AMBIENT {RenderSettings.ambientMode} sky={ColorUtility.ToHtmlStringRGB(RenderSettings.ambientSkyColor)} fog={RenderSettings.fog} {RenderSettings.fogDensity}");
            System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../claude-bridge/diag.txt"), sb.ToString());
            return "diag written";
        }

        public static string Bounds(string rootNames)
        {
            var sb = new StringBuilder();
            foreach (string rootName in rootNames.Split(','))
            {
                var go = GameObject.Find(rootName);
                if (go == null) { sb.AppendLine("nao achou " + rootName); continue; }
                foreach (Transform child in go.transform)
                {
                    var rs = child.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    var mr = child.GetComponent<Renderer>();
                    sb.AppendLine($"{child.name}: min={b.min} max={b.max} mat={(mr ? mr.sharedMaterial?.name : "-")}");
                }
            }
            System.IO.File.WriteAllText(System.IO.Path.GetFullPath("../claude-bridge/bounds.txt"), sb.ToString());
            return "ok";
        }

        static string Path(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
