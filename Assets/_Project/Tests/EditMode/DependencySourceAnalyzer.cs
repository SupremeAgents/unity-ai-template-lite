using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SupremeAgents.Template.Tests.EditMode
{
    // A source-level guard, not a C# semantic compiler. Keep its supported syntax documented.
    internal static class DependencySourceAnalyzer
    {
        private static readonly Regex Trivia = new Regex(
            @"//[^\r\n]*|/\*[\s\S]*?\*/|@""(?:""""|[^""])*""|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'",
            RegexOptions.Compiled);
        private static readonly Regex Namespaces = new Regex(
            @"\bnamespace\s+([\w.\s]+?)\s*[{;]", RegexOptions.Compiled);
        private static readonly Regex Chains = new Regex(
            @"\b[A-Za-z_]\w*(?:(?:\.|::)[A-Za-z_]\w*)*", RegexOptions.Compiled);

        // Paths are relative to Assets/_Project, including Runtime/Editor/Tests.
        public static IReadOnlyList<string> Analyze(string path, string source, IEnumerable<string> featureNames, string rootNamespace)
        {
            var errors = new List<string>();
            var parts = path.Replace('\\', '/').Split('/');
            var folders = parts.Take(parts.Length - 1).ToArray();
            var namespaceFolders = folders.FirstOrDefault() == "Runtime" ? folders.Skip(1) : folders;
            var expected = rootNamespace + "." + string.Join(".", namespaceFolders);
            var code = Trivia.Replace(source, " ");
            code = Regex.Replace(code, @"\s*(\.|::)\s*", "$1");
            var declarations = Namespaces.Matches(code).Cast<Match>()
                .Select(match => Regex.Replace(match.Groups[1].Value, @"\s", "")).ToArray();
            if (declarations.Length != 1 || declarations[0] != expected)
                errors.Add("Namespace: expected one declaration of " + expected);

            if (folders.FirstOrDefault() != "Runtime") return errors;
            var area = folders.ElementAtOrDefault(1);
            var ownFeature = area == "Features" ? folders.ElementAtOrDefault(2) : null;
            var isRule = ownFeature != null && folders.ElementAtOrDefault(3) == "Rules";
            if (area != "Bootstrap" && area != "Features" && area != "Shared")
                errors.Add("Namespace: Runtime sources must be in Bootstrap, Features/<Name>, or Shared.");
            if (area == "Features" && ownFeature == null)
                errors.Add("Namespace: a feature name is required.");

            var aliases = new Dictionary<string, string>();
            foreach (Match alias in Regex.Matches(code, @"\busing\s+(\w+)\s*=\s*([\w.:]+)\s*;"))
                aliases[alias.Groups[1].Value] = QualifyImport(alias.Groups[2].Value.Replace("global::", ""), featureNames, rootNamespace);

            // Relative names are resolved only in using directives or explicit aliases.
            // Inventory.Count / Features.Count in ordinary expressions may be variables.
            var candidates = new List<string>();
            foreach (Match directive in Regex.Matches(code, @"\busing\s+(?:static\s+)?(?:\w+\s*=\s*)?([\w.:]+)\s*;"))
            {
                var target = directive.Groups[1].Value.Replace("global::", "").Replace("::", ".");
                candidates.Add(QualifyImport(target, featureNames, rootNamespace));
            }
            foreach (Match match in Chains.Matches(code))
            {
                var chain = match.Value.Replace("global::", "").Replace("::", ".");
                var head = chain.Split('.')[0];
                if (aliases.TryGetValue(head, out var target))
                    chain = target + chain.Substring(head.Length);
                if (IsWithin(chain, rootNamespace) || IsWithin(chain, "UnityEngine") || IsWithin(chain, "UnityEditor"))
                    candidates.Add(chain);
            }
            foreach (var chain in candidates)
            {
                if (isRule && (IsWithin(chain, "UnityEngine") || IsWithin(chain, "UnityEditor")))
                    errors.Add("RuleUnity: rules must not reference " + chain);
                if (area == "Shared" && (IsWithin(chain, rootNamespace + ".Features") ||
                    IsWithin(chain, rootNamespace + ".Bootstrap")))
                    errors.Add("SharedDependency: forbidden reference " + chain);
                if (ownFeature != null && IsWithin(chain, rootNamespace + ".Bootstrap"))
                    errors.Add("FeatureDependency: features must not reference Bootstrap: " + chain);

                foreach (var feature in featureNames)
                {
                    var refersToFeature = IsWithin(chain, rootNamespace + ".Features." + feature);
                    if (!refersToFeature) continue;
                    if (area == "Shared") errors.Add("SharedDependency: forbidden feature reference " + chain);
                    if (ownFeature != null && ownFeature != feature)
                        errors.Add("FeatureDependency: forbidden cross-feature reference " + chain);
                }
            }
            return errors.Distinct().ToArray();
        }

        private static bool IsWithin(string value, string prefix)
        {
            return value == prefix || value.StartsWith(prefix + ".", StringComparison.Ordinal);
        }

        private static string QualifyImport(string value, IEnumerable<string> featureNames, string rootNamespace)
        {
            if (IsWithin(value, "Shared") || IsWithin(value, "Features") || IsWithin(value, "Bootstrap"))
                return rootNamespace + "." + value;
            return featureNames.Any(feature => IsWithin(value, feature)) ? rootNamespace + ".Features." + value : value;
        }
    }
}
