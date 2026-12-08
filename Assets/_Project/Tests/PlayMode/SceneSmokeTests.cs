using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SupremeAgents.Template.Tests.PlayMode
{
    /// <summary>
    /// Loads each scene that is enabled in Build Settings, plays it for 60 frames and fails on any Error, Exception or Assert log.
    /// The scenes come from Build Settings, so no scene is named here.
    /// </summary>
    public sealed class SceneSmokeTests
    {
        private const int FramesToPlay = 60;
        private const string NoScenes = "";

        private readonly List<string> problems = new List<string>();

        // The Test Runner adds its own temporary "InitTestScene" to Build Settings while it runs; it is not a project scene.
        private const string RunnerScenePrefix = "InitTestScene";

        // The test case argument is the scene name, so each scene shows up by name in the results.
        public static IEnumerable<string> EnabledScenes()
        {
            // sceneCountInBuildSettings counts only the scenes that are enabled in Build Settings.
            int count = SceneManager.sceneCountInBuildSettings;
            if (count == 0)
            {
                yield return NoScenes;
                yield break;
            }

            bool any = false;
            for (int i = 0; i < count; i++)
            {
                string name = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
                if (name.StartsWith(RunnerScenePrefix)) continue;
                any = true;
                yield return name;
            }

            if (!any) yield return NoScenes;
        }

        private static string PathOf(string sceneName)
        {
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (Path.GetFileNameWithoutExtension(path) == sceneName) return path;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator SceneLoadsAndPlaysWithoutErrors([ValueSource(nameof(EnabledScenes))] string sceneName)
        {
            if (sceneName == NoScenes)
            {
                Assert.Ignore("No scene is enabled in Build Settings, so there is nothing to play.");
            }

            string scenePath = PathOf(sceneName);
            Assert.That(scenePath, Is.Not.Null, "The scene is not in Build Settings: " + sceneName);
            Application.logMessageReceived += OnLog;
            try
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
                Assert.That(load, Is.Not.Null, "The scene could not be loaded: " + scenePath);
                yield return load;

                for (int frame = 0; frame < FramesToPlay; frame++)
                {
                    yield return null;
                }
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }

            Assert.That(problems, Is.Empty, "Error, Exception or Assert logged while playing " + scenePath + ":\n" + string.Join("\n", problems));
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                problems.Add("[" + type + "] " + message);
                // The error is reported by the assertion above; do not let the Test Runner fail the test twice.
            }
        }

        [SetUp]
        public void ClearProblems()
        {
            problems.Clear();
            LogAssert.ignoreFailingMessages = true; // OnLog collects them and the test asserts on them, with the scene name in the message.
        }

        [TearDown]
        public void RestoreLogChecks()
        {
            LogAssert.ignoreFailingMessages = false;
        }
    }
}
