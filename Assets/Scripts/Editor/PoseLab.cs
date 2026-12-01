using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using Dreamscape.Cutscenes;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>
    /// Laboratório de poses: lado a lado, vários alunos com ajustes de músculo diferentes, um cubo vermelho
    /// marcando a raiz de cada um. Poses pelo nome, separadas por "|".
    /// </summary>
    public static class PoseLab
    {
        /// <summary>Diagnóstico: para cada instante, a direção do braço direito do aluno numa cena de cutscene.</summary>
        public static string Probe(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var d = Object.FindAnyObjectByType<Dreamscape.Cutscenes.CutsceneDirector>();
            var student = GameObject.Find("Aluno").GetComponent<Animator>();
            var sb = new System.Text.StringBuilder();
            student.Rebind(); student.Update(0f);
            var rest = new System.Collections.Generic.List<(Transform t, Vector3 p, Quaternion r)>();
            foreach (var tr in student.GetComponentsInChildren<Transform>(true)) if (tr != student.transform) rest.Add((tr, tr.localPosition, tr.localRotation));
            foreach (float t in new[] { 0f, 4f, 6f, 8f, 10f, 14f, 20f, 25f })
            {
                foreach (var (tr, p, r) in rest) { tr.localPosition = p; tr.localRotation = r; }
                d.Evaluate(t);
                Vector3 before = student.GetBoneTransform(HumanBodyBones.RightLowerArm).position - student.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
                d.ApplyPosesAt(t);
                Vector3 after = student.GetBoneTransform(HumanBodyBones.RightLowerArm).position - student.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
                sb.AppendLine($"t={t} braço antes={before.normalized} depois={after.normalized} raiz={student.transform.eulerAngles}");
            }
            return sb.ToString();
        }

        public static string Render(string file, string variants)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Protagonist/Protagonist.fbx");
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/ProtagonistAnimator.controller");
            string[] list = variants.Split('|');
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 3f;
            for (int i = 0; i < list.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
                go.transform.SetPositionAndRotation(new Vector3(i * 1.3f, 0f, 0f), Quaternion.Euler(0f, 150f, 0f));
                var anim = go.GetComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.Rebind(); anim.Update(0f);
                HumanPoses.Apply(anim, HumanPoses.Get("EmPe"), HumanPoses.Get(list[i].Trim()), 1f);
                var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mark.transform.position = go.transform.position;
                mark.transform.localScale = Vector3.one * 0.08f;
                var red = new Material(Shader.Find("Universal Render Pipeline/Unlit")); red.SetColor("_BaseColor", Color.red);
                mark.GetComponent<Renderer>().sharedMaterial = red;
                var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seat.transform.position = go.transform.position + new Vector3(0, 0.22f, 0);
                seat.transform.localScale = new Vector3(0.5f, 0.44f, 0.5f);
            }
            var cam = Camera.main;
            float mid = (list.Length - 1) * 0.65f;
            cam.transform.position = new Vector3(mid - 1.2f, 1.1f, -3.6f - list.Length * 0.35f);
            cam.transform.LookAt(new Vector3(mid, 0.75f, 0f));
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            return "ok " + list.Length;
        }
    }
}
