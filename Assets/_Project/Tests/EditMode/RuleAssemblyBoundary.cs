using System;
using System.Collections.Generic;
using System.Linq;

namespace SupremeAgents.Template.Tests.EditMode
{
    [Serializable]
    internal sealed class RuleAssemblyDefinition
    {
        public string name;
        public string rootNamespace;
        public string[] references;
        public bool noEngineReferences;
        public bool overrideReferences;
        public string[] precompiledReferences;
        public string[] optionalUnityReferences;
    }

    internal static class RuleAssemblyBoundary
    {
        public static IReadOnlyList<string> CheckDefinition(RuleAssemblyDefinition definition,
            string[] allowedReferences, Func<string, string> resolveReference)
        {
            var errors = new List<string>();
            if (!definition.noEngineReferences) errors.Add("Engine references must be disabled.");
            if (!definition.overrideReferences) errors.Add("Automatic precompiled references must be disabled.");
            if ((definition.precompiledReferences ?? Array.Empty<string>()).Length != 0 ||
                (definition.optionalUnityReferences ?? Array.Empty<string>()).Length != 0)
                errors.Add("Precompiled and optional Unity references are forbidden.");
            foreach (var reference in definition.references ?? Array.Empty<string>())
            {
                var resolved = resolveReference(reference);
                if (resolved == null || !allowedReferences.Contains(resolved))
                    errors.Add("Forbidden assembly reference: " + reference);
            }
            return errors;
        }

        public static string CheckMembership(string relativePath, string assembly, string rulesAssembly, string pureAssembly)
        {
            var path = relativePath.Replace('\\', '/').Split('/');
            var isRules = path.Length >= 4 && path[0] == "Features" && path[2] == "Rules";
            var isPure = path.Length >= 3 && path[0] == "Shared" && path[1] == "Pure";
            var expected = isRules ? rulesAssembly : isPure ? pureAssembly : null;
            if (expected != null && assembly != expected) return "Source is outside its isolated assembly: " + relativePath;
            if (expected == null && (assembly == rulesAssembly || assembly == pureAssembly))
                return "Only Rules and Shared/Pure may join isolated assemblies: " + relativePath;
            return null;
        }
    }
}
