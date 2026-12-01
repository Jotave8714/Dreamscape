using Dreamscape.Characters;
using Dreamscape.Core;
using NUnit.Framework;

/// <summary>
/// Os testes automáticos medem só o jogador e o fluxo: Moema perseguidora desligada e cutscenes puladas
/// neste conjunto (cada teste que precisa delas liga de novo).
/// </summary>
[SetUpFixture]
public sealed class MoemaChaseOffDuringTests
{
    [OneTimeSetUp] public void Off() { MoemaChaser.SuppressedForTests = true; GameFlow.SkipCutscenes = true; }
    [OneTimeTearDown] public void On() { MoemaChaser.SuppressedForTests = false; GameFlow.SkipCutscenes = false; }
}
