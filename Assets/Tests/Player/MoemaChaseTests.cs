using System.Collections;
using Dreamscape.Characters;
using Dreamscape.Core;
using Dreamscape.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Dreamscape.Tests.Player
{
    public sealed class MoemaChaseTests
    {
        [UnityTearDown]
        public IEnumerator Restore()
        {
            MoemaChaser.SuppressedForTests = true;
            Time.timeScale = 1f;
            GamePause.Resume();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MoemaCatchesAStillPlayerCracksTheScreenAndRestartsThePhase()
        {
            MoemaChaser.SuppressedForTests = false;
            yield return SceneManager.LoadSceneAsync("DS07_Fase1_Jogavel");
            yield return null;
            var chaser = Object.FindAnyObjectByType<MoemaChaser>();
            Assert.That(chaser, Is.Not.Null, "A Fase 1 deve ter a Moema perseguidora.");
            var firstMotor = Object.FindAnyObjectByType<PlayerInputController>();

            // presa pelo tempo de jaula, depois salta e anda até o jogador
            float deadline = Time.realtimeSinceStartup + chaser.GraceSeconds + 12f;
            bool cracked = false;
            while (Time.realtimeSinceStartup < deadline && !cracked)
            {
                cracked |= ScreenCrack.IsPlaying;
                yield return null;
            }
            Assert.That(cracked, Is.True, "A Moema deve alcançar o jogador parado e rachar a tela.");
            Assert.That(Time.timeScale, Is.Zero, "O jogo congela enquanto a tela racha.");

            deadline = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < deadline && (firstMotor != null || ScreenCrack.IsPlaying))
                yield return null;
            Assert.That(firstMotor == null, Is.True, "A fase deve recomeçar depois dos cacos.");
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("DS07_Fase1_Jogavel"));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator MoemaWaitsTheGracePeriodBeforeAppearing()
        {
            MoemaChaser.SuppressedForTests = false;
            yield return SceneManager.LoadSceneAsync("DS07_Fase1_Jogavel");
            yield return new WaitForSeconds(2f);
            var chaser = Object.FindAnyObjectByType<MoemaChaser>();
            Assert.That(chaser.HasAppeared, Is.False);
            Assert.That(ScreenCrack.IsPlaying, Is.False);
        }
    }
}
