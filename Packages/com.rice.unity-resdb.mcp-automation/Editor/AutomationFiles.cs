using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    internal static class AutomationFiles
    {
        internal static string Root(string root)
        {
            if (!Path.IsPathRooted(root)) throw new InvalidDataException("root_not_absolute");
            var full = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            NoReparse(full);
            if (!Directory.Exists(full)) throw new InvalidDataException("root_missing");
            return full;
        }
        internal static void NoReparse(string full)
        {
            var current = full;
            while (!string.IsNullOrEmpty(current))
            {
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("reparse_path");
                var parent = Path.GetDirectoryName(current);
                if (parent == current) break;
                current = parent;
            }
        }
        internal static string Under(string root, string relative)
        {
            Relative(relative);
            var full = Path.GetFullPath(Path.Combine(root,relative));
            if (!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("path_escape");
            NoReparse(full);
            return full;
        }
        private static void Relative(string relative)
        {
            if (string.IsNullOrEmpty(relative) || relative.Length > 512 || relative.IndexOf('\\') >= 0 || relative.IndexOf(':') >= 0 || Path.IsPathRooted(relative) ||
                relative.Split('/').Any(p => p.Length == 0 || p == "." || p == ".." || p.EndsWith(".") || p.EndsWith(" ") || IsDevice(p) || p.Any(c => c < 32 || "<>\"|?*".IndexOf(c)>=0)))
                throw new InvalidDataException("relative_path");
        }
        private static bool IsDevice(string part)
        {
            var stem=part.Split('.')[0].ToUpperInvariant();
            return new[]{"CON","PRN","AUX","NUL"}.Contains(stem) || (stem.Length==4 && (stem.StartsWith("COM")||stem.StartsWith("LPT")) && stem[3]>='0'&&stem[3]<='9');
        }
        internal static string Asset(string root, string relative, string extension)
        {
            AssetText(relative,extension);
            return Under(root,relative);
        }
        internal static void AssetText(string relative,string extension)
        {
            Relative(relative);
            if(!relative.StartsWith("Assets/",StringComparison.Ordinal)||!relative.EndsWith(extension,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("asset_path");
        }
        internal static byte[] Bytes(string path, long maximum)
        {
            NoReparse(path);
            using (var s = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            {
                if (s.Length > maximum) throw new InvalidDataException("file_bound");
                var bytes = new byte[(int)s.Length];
                int offset=0,n;
                while (offset<bytes.Length && (n=s.Read(bytes,offset,bytes.Length-offset))>0) offset+=n;
                if (offset!=bytes.Length || s.ReadByte()!=-1) throw new InvalidDataException("file_changed");
                return bytes;
            }
        }
        internal static string Hash(byte[] bytes)
        {
            using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
        internal static string Hash(string path, long maximum=8*1024*1024) { return Hash(Bytes(path,maximum)); }
        internal static JObject Record(string path) { return Contract.Parse(Encoding.UTF8.GetString(Bytes(path,32768))); }
        internal static void DurableNew(string path, JObject record)
        {
            NoReparse(path);
            var bytes=Encoding.UTF8.GetBytes(record.ToString(Formatting.None));
            if (bytes.Length>32768) throw new InvalidDataException("record_bound");
            using (var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                file.Write(bytes,0,bytes.Length);file.Flush(true);
            }
        }
    }
}
