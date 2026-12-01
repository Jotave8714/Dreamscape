using System;
using System.Linq;
using Dreamscape.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace Dreamscape.Tests
{
    public sealed class CandidateSceneTests
    {
        static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        [Test]
        public void FullCampaignIncludesGardenBeforeEnding()
        {
            string[] scenes = CandidateBuild.SelectScenes(Scenes, "full");
            Assert.That(scenes.Length, Is.EqualTo(14));
            Assert.That(scenes[10], Is.EqualTo("Assets/Scenes/Fase10_ObservatorioDosSonhos.unity"));
            Assert.That(scenes[11], Is.EqualTo("Assets/Scenes/PrototypeEnding.unity"));
            Assert.That(scenes.Skip(12), Is.EqualTo(new[] { "Assets/Scenes/Cutscene_Abertura.unity", "Assets/Scenes/Cutscene_Final.unity" }),
                "As cutscenes vão no fim da lista, sem mudar a ordem das fases.");
        }

        [Test]
        public void PrototypePreservesTheOriginalTwoPhaseDelivery()
        {
            var scenes = CandidateBuild.SelectScenes(Scenes, "prototype");
            Assert.That(scenes, Is.EqualTo(new[]
            {
                "Assets/Scenes/MainMenu.unity", "Assets/Scenes/DS07_Fase1_Jogavel.unity",
                "Assets/Scenes/DS09_Fase2_Jogavel.unity", "Assets/Scenes/PrototypeEnding.unity",
                "Assets/Scenes/Cutscene_Abertura.unity", "Assets/Scenes/Cutscene_Final.unity"
            }));
        }

        [Test]
        public void GardenDemoStartsTheNewPhaseDirectly()
        {
            Assert.That(CandidateBuild.SelectScenes(Scenes, "phase18"), Is.EqualTo(new[]
            {
                "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Fase10_ObservatorioDosSonhos.unity",
                "Assets/Scenes/PrototypeEnding.unity"
            }));
        }

        [Test]
        public void MissingEndingIsRejectedBeforeBuilding()
        {
            Assert.Throws<InvalidOperationException>(() => CandidateBuild.SelectScenes(Scenes.Where(p => !p.EndsWith("PrototypeEnding.unity")).ToArray(), "full"));
        }

        [Test]
        public void MissingMiddlePhaseIsRejectedBeforeBuilding()
        {
            Assert.Throws<InvalidOperationException>(() => CandidateBuild.SelectScenes(Scenes.Where(p => !p.Contains("Fase08_")).ToArray(), "full"));
        }

        [Test]
        public void DuplicatePhaseAndUnknownScopeAreRejected()
        {
            var scenes = Scenes;
            scenes[4] = scenes[3];
            Assert.Throws<InvalidOperationException>(() => CandidateBuild.SelectScenes(scenes, "full"));
            Assert.Throws<ArgumentException>(() => CandidateBuild.SelectScenes(Scenes, "unknown"));
        }
    }
}
