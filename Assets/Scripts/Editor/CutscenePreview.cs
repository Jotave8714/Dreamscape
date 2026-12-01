using System.IO;
using System.Reflection;
using Dreamscape.Cutscenes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Renderiza quadros de uma cutscene no editor (sem dar Play) para revisar câmera e poses.</summary>
    public static class CutscenePreview
    {
        public static string Render(string scenePath, string dir, string fpsText, string fromText, string toText)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            float fps = float.Parse(fpsText, inv), from = float.Parse(fromText, inv), to = float.Parse(toText, inv);
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var director = Object.FindAnyObjectByType<CutsceneDirector>();
            if (director == null) return "sem diretor";
            Directory.CreateDirectory(dir);
            var cam = Camera.main;
            var activations = (Activation[])typeof(CutsceneDirector).GetField("activations", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(director);
            var animators = Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude);
            int frame = 0;
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            foreach (var a in activations) if (a.target != null) a.target.SetActive(false);
            // no editor a malha com esqueleto não se recalcula sozinha entre renderizações manuais
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude))
                smr.forceMatrixRecalculationPerRender = true;
            // pose base (Idle) de cada personagem, restaurada a cada quadro para as poses não acumularem
            var rest = new System.Collections.Generic.List<(Transform t, Vector3 p, Quaternion r)>();
            foreach (var an in animators)
            {
                an.Rebind(); an.Update(0f);
                foreach (var tr in an.GetComponentsInChildren<Transform>(true))
                    if (tr != an.transform) rest.Add((tr, tr.localPosition, tr.localRotation));
            }
            for (float t = from; t <= to + 1e-4f; t += 1f / fps, frame++)
            {
                foreach (var a in activations)
                    if (a.target != null && t >= a.time)
                    {
                        a.target.SetActive(true);
                        foreach (var f in a.target.GetComponentsInChildren<DreamFloat>()) f.Evaluate(t - a.time);
                    }
                foreach (var (tr, p, r) in rest) { tr.localPosition = p; tr.localRotation = r; }
                director.Evaluate(t);
                director.ApplyPosesAt(t);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"f{frame:0000}.png"), tex.EncodeToPNG());
                cam.targetTexture = null;
                RenderTexture.active = null;
            }
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            director.ReleaseGraphs();
            return frame + " quadros";
        }
    }
}
