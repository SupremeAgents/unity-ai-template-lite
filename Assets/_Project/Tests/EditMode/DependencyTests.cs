using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SupremeAgents.Template.Tests.EditMode
{
    public sealed class DependencyTests
    {
        [Test]
        public void ProjectSourcesFollowArchitecture()
        {
            var root = Path.Combine(Application.dataPath, "_Project");
            var rootNamespace = JsonUtility.FromJson<RuleAssemblyDefinition>(File.ReadAllText(Directory.GetFiles(Path.Combine(root, "Runtime"), "*.asmdef", SearchOption.TopDirectoryOnly).Single())).rootNamespace;
            var featureRoot = Path.Combine(root, "Runtime/Features");
            var features = Directory.GetDirectories(featureRoot).Select(Path.GetFileName).ToArray();
            var errors = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                .SelectMany(file => DependencySourceAnalyzer.Analyze(
                    file.Substring(root.Length + 1), File.ReadAllText(file), features, rootNamespace)
                    .Select(error => file + ": " + error)).ToArray();
            Assert.That(errors, Is.Empty, string.Join(Environment.NewLine, errors));
        }

        [TestCase("Shared/S.cs", "using Example.Game.Features.Inventory; namespace Example.Game.Shared { class S {} }", "SharedDependency")]
        [TestCase("Shared/S.cs", "namespace Example.Game.Shared { class S { Example.Game.Bootstrap.Start x; } }", "SharedDependency")]
        [TestCase("Features/Combat/C.cs", "using Example.Game.Features.Inventory; namespace Example.Game.Features.Combat { class C {} }", "FeatureDependency")]
        [TestCase("Features/Combat/C.cs", "namespace Example.Game.Features.Combat { class C { Example.Game.Features.Inventory.Item x; } }", "FeatureDependency")]
        [TestCase("Features/Combat/C.cs", "using F = Example.Game.Features; namespace Example.Game.Features.Combat { class C { F.Inventory.Item x; } }", "FeatureDependency")]
        [TestCase("Features/Combat/Rules/R.cs", "using UnityEngine; namespace Example.Game.Features.Combat.Rules { class R {} }", "RuleUnity")]
        [TestCase("Features/Combat/Rules/R.cs", "namespace Example.Game.Features.Combat.Rules { class R { global::UnityEditor.Editor x; } }", "RuleUnity")]
        [TestCase("Features/Combat/Rules/R.cs", "namespace Example.Game.Features.Combat { class R {} }", "Namespace")]
        [TestCase("Shared/S.cs", "class S {}", "Namespace")]
        [TestCase("Features/Combat/C.cs", "using Example.Game.Bootstrap; namespace Example.Game.Features.Combat { class C {} }", "FeatureDependency")]
        public void DetectsForbiddenSource(string path, string source, string diagnostic)
        {
            var errors = DependencySourceAnalyzer.Analyze("Runtime/" + path, source, new[] { "Combat", "Inventory" }, "Example.Game");
            Assert.That(errors.Any(error => error.StartsWith(diagnostic + ":", StringComparison.Ordinal)), Is.True,
                string.Join(Environment.NewLine, errors));
        }

        [TestCase("Runtime/Features/Combat/Rules/R.cs", "using System; namespace Example.Game.Features.Combat.Rules { class R {} }")]
        [TestCase("Runtime/Features/Combat/C.cs", "using Example.Game.Shared; namespace Example.Game.Features.Combat { class C {} }")]
        [TestCase("Runtime/Bootstrap/B.cs", "using Example.Game.Features.Inventory; namespace Example.Game.Bootstrap { class B {} }")]
        [TestCase("Runtime/Shared/S.cs", "namespace Example.Game.Shared; class S {}")]
        [TestCase("Editor/E.cs", "namespace Example.Game.Editor { class E {} }")]
        [TestCase("Tests/PlayMode/P.cs", "namespace Example.Game.Tests.PlayMode { class P {} }")]
        [TestCase("Runtime/Features/Combat/Rules/R.cs", "// using UnityEditor;\n/* UnityEngine.Object */ namespace Example.Game.Features.Combat.Rules { class R { string x = \"UnityEngine.Object\"; } }")]
        [TestCase("Runtime/Features/Combat/C.cs", "using Example.Game.Features.Combat.Rules; namespace Example.Game.Features.Combat { class C {} }")]
        public void AcceptsAllowedSource(string path, string source)
        {
            Assert.That(DependencySourceAnalyzer.Analyze(path, source, new[] { "Combat", "Inventory" }, "Example.Game"), Is.Empty);
        }

        [TestCase("Runtime/Features/Combat/C.cs", "namespace Example.Game.Features.Combat { class C { void M() { var Inventory = new object(); Inventory.ToString(); } } }")]
        [TestCase("Runtime/Shared/S.cs", "namespace Example.Game.Shared { class S { object Features; object Bootstrap; void M() { Features.ToString(); Bootstrap.ToString(); } } }")]
        [TestCase("Runtime/Shared/S.cs", "namespace Example.Game.Shared { class Features {} class Bootstrap {} }")]
        public void DoesNotTreatOrdinaryIdentifiersAsNamespaceDependencies(string path, string source)
        {
            Assert.That(DependencySourceAnalyzer.Analyze(path, source, new[] { "Combat", "Inventory" }, "Example.Game"), Is.Empty);
        }

        [TestCase("using Inventory;", "FeatureDependency")]
        [TestCase("using static Example.Game.Features.Inventory.Item;", "FeatureDependency")]
        [TestCase("using B = Example.Game.Bootstrap;", "FeatureDependency")]
        [TestCase("using B = Bootstrap;", "FeatureDependency")]
        public void StillChecksExplicitImports(string directive, string diagnostic)
        {
            var source = directive + " namespace Example.Game.Features.Combat { class C {} }";
            Assert.That(DependencySourceAnalyzer.Analyze("Runtime/Features/Combat/C.cs", source,
                new[] { "Combat", "Inventory" }, "Example.Game").Any(error => error.StartsWith(diagnostic + ":", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void ChecksRelativeNamespaceAliasesAtUseSite()
        {
            const string source = "using F = Features; namespace Example.Game.Features.Combat { class C { F.Inventory.Item item; } }";
            Assert.That(DependencySourceAnalyzer.Analyze("Runtime/Features/Combat/C.cs", source,
                new[] { "Combat", "Inventory" }, "Example.Game").Any(error => error.StartsWith("FeatureDependency:", StringComparison.Ordinal)), Is.True);
        }
    }
}
