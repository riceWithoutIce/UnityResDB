using System;
using System.Collections.Generic;
using System.IO;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Shared file collection rules, compiled by both the Editor and standalone scanner.</summary>
    internal static class ResDbAssetPolicy
    {
        public const int Version = 2;
        private static readonly HashSet<string> CodeExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".cs", ".js", ".boo", ".dll", ".asmdef", ".asmref", ".lua", ".rsp", ".hlsl", ".cginc"
        };

        public static bool IsExcludedCodeExtension(string extension) => CodeExtensions.Contains(extension);

        public static bool IsExcludedCode(string path) => IsExcludedCodeExtension(Path.GetExtension(path));

        public static bool IsIgnoredName(string name) => name.StartsWith(".", StringComparison.Ordinal) || name.EndsWith("~", StringComparison.Ordinal);

        public static bool IsIndexableAsset(string path)
        {
            return !IsIgnoredName(Path.GetFileName(path)) &&
                !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) && !IsExcludedCode(path);
        }

        /// <summary>Directory events remain observable; only explicitly excluded paths are ignored.</summary>
        public static bool ShouldObservePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string normalized = path.Replace('\\', '/');
            foreach (string segment in normalized.Split('/'))
                if (IsIgnoredName(segment)) return false;
            return IsIndexableAsset(normalized);
        }
    }
}
