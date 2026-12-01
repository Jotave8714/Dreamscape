using Dreamscape.Hazards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Rampa falsa da Fase 1: cede só perto da chegada (60% da subida), rápido o bastante para não virar atalho.</summary>
    public static class RampTriggerSetup
    {
        public static string Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/DS07_Fase1_Jogavel.unity", OpenSceneMode.Single);
            var ramp = GameObject.Find("T0 - Chao falso - ceder ao pisar [DS08]");
            if (ramp == null) return "rampa ausente";
            var so = new SerializedObject(ramp.GetComponent<CrumblingFloor>());
            so.FindProperty("triggerFraction").floatValue = 0.6f;
            so.FindProperty("delay").floatValue = 0.35f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "rampa: cede a partir de 60% com 0,35 s";
        }
    }
}
