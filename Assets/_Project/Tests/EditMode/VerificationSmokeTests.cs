using NUnit.Framework;

namespace SupremeAgents.Template.Tests.EditMode
{
    public sealed class VerificationSmokeTests
    {
        [Test]
        public void TestRunnerExecutesProjectEditModeAssembly()
        {
            Assert.That(typeof(VerificationSmokeTests).Assembly.GetName().Name,
                Is.EqualTo("SupremeAgents.Template.Tests.EditMode"));
        }
    }
}
