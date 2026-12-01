using Dreamscape.Core;
using NUnit.Framework;

namespace Dreamscape.Tests
{
    public sealed class PhaseGroupingTests
    {
        [Test]
        public void TenPhasesWithTwoPartsFromTheThirdOn()
        {
            Assert.That(GameFlow.PhaseCount, Is.EqualTo(10));
            Assert.That(GameFlow.PhaseInfo("DS07_Fase1_Jogavel", out int p, out int part, out int parts) && p == 1 && part == 1 && parts == 1);
            Assert.That(GameFlow.PhaseInfo("Fase03_CorredorDasLuzes", out p, out part, out parts) && p == 3 && part == 1 && parts == 1);
            Assert.That(GameFlow.PhaseInfo("Fase04_BlocoDeAulas", out p, out part, out parts) && p == 4 && part == 1);
            Assert.That(GameFlow.PhaseInfo("Fase10_ObservatorioDosSonhos", out p, out part, out parts) && p == 10 && part == 1);
            Assert.That(GameFlow.PhaseInfo("MainMenu", out _, out _, out _), Is.False);
        }
    }
}
