using Dreamscape.Characters;
using NUnit.Framework;

/// <summary>Os testes de percurso medem só o jogador: a Moema perseguidora fica desligada neste conjunto.</summary>
[SetUpFixture]
public sealed class MoemaChaseOffDuringTests
{
    [OneTimeSetUp] public void Off() => MoemaChaser.SuppressedForTests = true;
    [OneTimeTearDown] public void On() => MoemaChaser.SuppressedForTests = false;
}
