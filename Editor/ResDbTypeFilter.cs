using System;
using System.Collections.Generic;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Groups stored extensions for browsing without changing indexed asset types.</summary>
    internal static class ResDbTypeFilter
    {
        private const string GroupPrefix = "group:";
        private const string OtherPrefix = "other:";
        // Group positions are persisted keys; changing their order requires a state migration.
        private static readonly string[] Names =
        {
            "Scene", "Prefab", "Material", "Texture", "Model", "Animation", "Animator Controller",
            "Shader", "ScriptableObject & Asset", "Audio", "Font", "Timeline", "Sprite Atlas", "Video", "Other"
        };
        private static readonly string[][] Extensions =
        {
            new[] { "unity" }, new[] { "prefab" }, new[] { "mat" },
            new[] { "png", "jpg", "jpeg", "tga", "tif", "tiff", "psd", "psb", "exr", "hdr", "bmp", "gif", "dds", "cubemap", "rendertexture" },
            new[] { "fbx", "obj", "max", "blend", "dae", "3ds", "dxf", "mb", "ma", "mesh" },
            new[] { "anim" }, new[] { "controller", "overridecontroller" },
            new[] { "shader", "compute", "shadervariants" }, new[] { "asset" },
            new[] { "wav", "mp3", "ogg", "aif", "aiff", "flac", "mod", "it", "s3m", "xm" },
            new[] { "ttf", "otf", "fontsettings" }, new[] { "playable" }, new[] { "spriteatlas", "spriteatlasv2" },
            new[] { "mp4", "mov", "avi", "webm", "mpeg", "mpg", "m4v", "ogv", "asf", "wmv" }
        };

        private static int FindGroup(string extension)
        {
            for (int group = 0; group < Extensions.Length; group++)
                foreach (string item in Extensions[group])
                    if (string.Equals(item, extension, StringComparison.OrdinalIgnoreCase)) return group;
            return Names.Length - 1;
        }

        public static string Normalize(string filter)
        {
            if (string.IsNullOrEmpty(filter)) return string.Empty;
            if (filter.StartsWith(OtherPrefix, StringComparison.Ordinal)) return filter;
            if (filter.StartsWith(GroupPrefix, StringComparison.Ordinal))
            {
                if (int.TryParse(filter.Substring(GroupPrefix.Length), out int index) && index >= 0 && index < Names.Length)
                    return filter;
                return string.Empty;
            }
            // Restore old window snapshots by mapping their raw extension to its group.
            int group = FindGroup(filter);
            return group == Names.Length - 1 ? OtherPrefix + filter : GroupPrefix + group;
        }

        public static void BuildOptions(IReadOnlyList<string> indexedTypes, out string[] labels, out string[] keys)
        {
            var optionLabels = new List<string> { "All types" };
            var optionKeys = new List<string> { string.Empty };
            for (int index = 0; index < Names.Length; index++)
            {
                optionLabels.Add(index == Names.Length - 1 ? "Other/All other types" : Names[index]);
                optionKeys.Add(GroupPrefix + index);
            }
            foreach (string extension in indexedTypes)
            {
                if (FindGroup(extension) != Names.Length - 1) continue;
                optionLabels.Add("Other/" + extension.Replace('/', '_'));
                optionKeys.Add(OtherPrefix + extension);
            }
            labels = optionLabels.ToArray();
            keys = optionKeys.ToArray();
        }

        /// <summary>Null means all types; an empty set means no matching types.</summary>
        public static IReadOnlyList<string> Resolve(string filter, IReadOnlyList<string> indexedTypes)
        {
            filter = Normalize(filter);
            if (filter.Length == 0) return null;
            if (filter.StartsWith(OtherPrefix, StringComparison.Ordinal))
                return new[] { filter.Substring(OtherPrefix.Length) };
            int group = int.Parse(filter.Substring(GroupPrefix.Length));
            if (group < Extensions.Length) return Extensions[group];
            var other = new List<string>();
            foreach (string extension in indexedTypes)
                if (FindGroup(extension) == group) other.Add(extension);
            return other;
        }
    }
}
