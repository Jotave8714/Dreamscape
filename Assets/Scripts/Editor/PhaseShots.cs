using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Dreamscape.Routes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Fotos de revisão ao longo do percurso: uma na visão do jogador e uma por ponto do grafo, olhando para o
    /// próximo ponto, na altura dos olhos. Usa a câmera do jogador (com pós-processamento) para ver o que ele vê.
    /// </summary>
    public static class PhaseShots
    {
        const int Width = 1280, Height = 720;

        public static string Capture(string scenePath, string dir)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(dir);
            Camera main = Camera.main;
            if (main == null) return "sem câmera";
            string name = Path.GetFileNameWithoutExtension(scenePath);
            Shoot(main, main.transform.position, main.transform.position + main.transform.forward, Path.Combine(dir, $"{name}_00_jogador.png"));

            var points = new List<Vector3>();
            var graph = Object.FindAnyObjectByType<PhaseRouteGraph>();
            if (graph != null)
            {
                var field = typeof(PhaseRouteGraph).GetField("points", BindingFlags.NonPublic | BindingFlags.Instance);
                if (field?.GetValue(graph) is PhaseRouteGraph.Point[] list)
                    foreach (var p in list)
                        if (p.marker != null) points.Add(p.marker.position);
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 eye = points[i] + Vector3.up * 1.65f;
                Vector3 look = points[i + 1] + Vector3.up * 1.2f;
                Shoot(main, eye - (look - eye).normalized * 1.5f, look, Path.Combine(dir, $"{name}_{i + 1:00}.png"));
            }
            return $"{points.Count} pontos";
        }

        /// <summary>Fotos ao longo de pontos dados "x,y,z_x,y,z_..." (ex.: o percurso dos testes), olhando para o seguinte.</summary>
        public static string CapturePath(string scenePath, string dir, string path)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(dir);
            Camera main = Camera.main;
            if (main == null) return "sem câmera";
            string name = Path.GetFileNameWithoutExtension(scenePath);
            var pts = new List<Vector3>();
            foreach (string p in path.Split('_'))
            {
                var c = p.Split(',');
                pts.Add(new Vector3(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture),
                    float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture)));
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 eye = pts[i] + Vector3.up * 1.65f, look = pts[i + 1] + Vector3.up * 1.4f;
                Shoot(main, eye - (look - eye).normalized * 1.2f, look, Path.Combine(dir, $"{name}_{i + 1:00}.png"));
            }
            return $"{pts.Count - 1} fotos";
        }

        // fotografa com uma cópia da câmera do jogador (mesmos ajustes de URP)
        public static void Shoot(Camera source, Vector3 eye, Vector3 look, string file)
        {
            var go = new GameObject("Foto de revisão", typeof(Camera));
            Camera cam = go.GetComponent<Camera>();
            cam.CopyFrom(source);
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.fieldOfView = 70f;
            cam.transform.position = eye;
            cam.transform.LookAt(look);
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
