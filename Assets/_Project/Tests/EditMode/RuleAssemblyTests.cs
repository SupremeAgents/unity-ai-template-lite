using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace SupremeAgents.Template.Tests.EditMode
{
    public sealed class RuleAssemblyTests
    {
        [Test]
        public void ProjectRulesAndPureSharedHaveClosedReferenceBoundaries()
        {
            const string runtime = "Assets/_Project/Runtime/";
            var rules = Read(runtime + "Rules/Template.Rules.asmdef");
            var pure = Read(runtime + "Shared/Pure/Template.Shared.Pure.asmdef");
            Assert.That(RuleAssemblyBoundary.CheckDefinition(pure, Array.Empty<string>(), Resolve), Is.Empty);
            Assert.That(RuleAssemblyBoundary.CheckDefinition(rules, new[] { pure.name }, Resolve), Is.Empty);
            foreach (var file in Directory.GetFiles(runtime, "*.cs", SearchOption.AllDirectories))
            {
                var assetPath = file.Replace('\\', '/');
                var assembly = CompilationPipeline.GetAssemblyNameFromScriptPath(assetPath);
                var error = RuleAssemblyBoundary.CheckMembership(assetPath.Substring(runtime.Length),
                    assembly == null ? null : Path.GetFileNameWithoutExtension(assembly), rules.name, pure.name);
                Assert.That(error, Is.Null, error);
            }
        }

        [TestCase("SameFeatureUnityWrapper")]
        [TestCase("SharedUnityConfig")]
        public void RejectsRuleReferencesToUnityDependentBridges(string bridge)
        {
            var rules = PureDefinition();
            rules.references = new[] { "Pure", bridge };
            Assert.That(RuleAssemblyBoundary.CheckDefinition(rules, new[] { "Pure" }, value => value), Is.Not.Empty);
        }

        [Test]
        public void RejectsIndirectBridgeThroughPureShared()
        {
            var pure = PureDefinition();
            pure.references = new[] { "SharedUnityConfig" };
            Assert.That(RuleAssemblyBoundary.CheckDefinition(pure, Array.Empty<string>(), value => value), Is.Not.Empty);
        }

        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        public void RejectsEngineOrPluginReferenceBypasses(bool noEngine, bool overridePlugins, bool plugin)
        {
            var definition = PureDefinition();
            definition.noEngineReferences = noEngine;
            definition.overrideReferences = overridePlugins;
            definition.precompiledReferences = plugin ? new[] { "UnityBridge.dll" } : Array.Empty<string>();
            Assert.That(RuleAssemblyBoundary.CheckDefinition(definition, Array.Empty<string>(), value => value), Is.Not.Empty);
        }

        [TestCase("Features/Combat/Rules/R.cs", "Runtime")]
        [TestCase("Shared/Pure/P.cs", "Runtime")]
        [TestCase("Features/Combat/Controller.cs", "Rules")]
        public void RejectsMissingAsmrefOrMisplacedSource(string path, string assembly)
        {
            Assert.That(RuleAssemblyBoundary.CheckMembership(path, assembly, "Rules", "Pure"), Is.Not.Null);
        }

        [Test]
        public void AcceptsRulesWithOnlyPureSharedAndCorrectSourceMembership()
        {
            var rules = PureDefinition();
            rules.references = new[] { "Pure" };
            Assert.That(RuleAssemblyBoundary.CheckDefinition(rules, new[] { "Pure" }, value => value), Is.Empty);
            Assert.That(RuleAssemblyBoundary.CheckMembership("Features/Combat/Rules/R.cs", "Rules", "Rules", "Pure"), Is.Null);
            Assert.That(RuleAssemblyBoundary.CheckMembership("Shared/Pure/P.cs", "Pure", "Rules", "Pure"), Is.Null);
        }

        private static RuleAssemblyDefinition PureDefinition()
        {
            return new RuleAssemblyDefinition { noEngineReferences = true, overrideReferences = true, references = Array.Empty<string>() };
        }

        private static RuleAssemblyDefinition Read(string path)
        {
            return JsonUtility.FromJson<RuleAssemblyDefinition>(File.ReadAllText(path));
        }

        private static string Resolve(string reference)
        {
            if (!reference.StartsWith("GUID:", StringComparison.Ordinal)) return reference;
            var path = AssetDatabase.GUIDToAssetPath(reference.Substring(5));
            return File.Exists(path) ? Read(path).name : null;
        }
    }
}
