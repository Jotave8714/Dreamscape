using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Dreamscape.EditorTools
{
    /// <summary>Configura os FBX de animação do Quaternius como Humanoid (avatar próprio) com loop nos clipes "_Loop".</summary>
    public static class AnimationImport
    {
        const string Folder = "Assets/Art/Animations/Quaternius";

        public static string Configure()
        {
            var sb = new StringBuilder();
            foreach (string name in new[] { "UAL1_Standard", "UAL2_Standard" })
            {
                string path = $"{Folder}/{name}.fbx";
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) { sb.AppendLine("ausente " + path); continue; }
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = true;
                imp.importBlendShapes = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.loopTime = c.name.EndsWith("_Loop");
                    c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = !c.name.EndsWith("_RM");
                    c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                sb.AppendLine($"{name}: {clips.Length} clipes, avatar humano válido={(avatar != null && avatar.isValid && avatar.isHuman)}\n  " + string.Join(", ", System.Array.ConvertAll(clips, c => c.name)));
            }
            return sb.ToString();
        }
    }
}
