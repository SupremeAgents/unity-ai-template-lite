using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SupremeAgents.Template.Tests.PlayMode
{
    public sealed class FrameLifetimeTests
    {
        private GameObject instance;

        [UnityTest]
        public IEnumerator DestroyRemovesObjectAfterFrame()
        {
            instance = new GameObject("FrameLifetimeSample");

            Object.Destroy(instance);
            Assert.That(instance == null, Is.False, "Destroy is deferred until the frame ends.");

            yield return null;

            Assert.That(instance == null, Is.True, "The object must be destroyed by the next frame.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (instance != null)
            {
                Object.Destroy(instance);
                yield return null;
            }
            instance = null;
        }
    }
}
