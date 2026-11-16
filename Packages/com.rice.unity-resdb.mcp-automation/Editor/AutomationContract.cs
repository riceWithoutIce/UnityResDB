using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    // Unity calls alone are substituted by the offline host. All parsing, admission,
    // paths, actual files, hashes, journal and result handling stay in AutomationEngine.
    public interface IAutomationHost
    {
        EditorIdentity Identity();
        long UtcMilliseconds { get; }
        long MonotonicMilliseconds { get; }
        void RequireEditorContext();
        AssetView ReadAsset(string path, string sampleProperty);
        bool CatalogContains(string path);
        bool CopyMaterial(string source, string destination);
    }
    public sealed class EditorIdentity
    {
        public string Root, Version, Domain;
        public int ProcessId;
        public long ProcessStart;
        public bool Busy;
    }
    public sealed class AssetView
    {
        public string Kind, Guid;
        public long FileId;
        public bool Dirty;
        public float SampleValue;
        public bool HasSampleProperty;
        public EventView[] Events;
    }
    public sealed class EventView
    {
        public float Time, FloatParameter;
        public string Function, StringParameter, ReferenceGuid;
        public int IntParameter, MessageOptions;
    }
    internal static class Contract
    {
        internal const string Schema = "resdb-automation-request-v1";
        internal static JObject Parse(string text)
        {
            if (text == null || text.Length == 0 || text.Length > 32768 || Encoding.UTF8.GetByteCount(text)>32768) throw new InvalidDataException("request_size");
            using(var scan=new JsonTextReader(new StringReader(text)) {MaxDepth=12,DateParseHandling=DateParseHandling.None})
                while(scan.Read())
                    if(scan.TokenType==JsonToken.Comment || ((scan.TokenType==JsonToken.String || scan.TokenType==JsonToken.PropertyName) && scan.QuoteChar!='"'))
                        throw new InvalidDataException("request_comment_or_non_json_quote");
            using (var sr = new StringReader(text))
            using (var reader = new JsonTextReader(sr) { MaxDepth = 12, DateParseHandling = DateParseHandling.None })
            {
                var value = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error, CommentHandling = CommentHandling.Load });
                if (reader.Read() || value.Descendants().Any(t => t.Type == JTokenType.Comment)) throw new InvalidDataException("request_trailing_or_comment");
                return value;
            }
        }
        internal static void Keys(JObject obj, params string[] names)
        {
            if (obj == null || obj.Properties().Any(p => !names.Contains(p.Name)) || names.Any(n => obj[n] == null)) throw new InvalidDataException("fields");
        }
        internal static JObject Obj(JObject obj, string key) { return obj[key] as JObject ?? throw new InvalidDataException("object_"+key); }
        internal static string Str(JObject obj, string key, int max = 512)
        {
            if (obj[key]?.Type != JTokenType.String) throw new InvalidDataException("string_"+key);
            var value = (string)obj[key];
            if (string.IsNullOrEmpty(value) || value.Length > max || value.IndexOf('\0') >= 0) throw new InvalidDataException("string_"+key);
            return value;
        }
        internal static long Int(JObject obj, string key)
        {
            if (obj[key]?.Type != JTokenType.Integer) throw new InvalidDataException("integer_"+key);
            return (long)obj[key];
        }
        internal static float Number(JObject obj, string key)
        {
            if (obj[key]?.Type != JTokenType.Float && obj[key]?.Type != JTokenType.Integer) throw new InvalidDataException("number_"+key);
            var value = (float)obj[key];
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("finite_"+key);
            return value;
        }
        internal static void Hex(string text, int length)
        {
            if (text.Length != length || text.Any(c => !(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f'))) throw new InvalidDataException("hex");
        }
        internal static void Uuid(string text)
        {
            Guid value;
            if (!Guid.TryParseExact(text,"D",out value) || value.ToString("D") != text) throw new InvalidDataException("uuid");
        }
        internal static void Id(string text)
        {
            if (text.Length > 64 || text.Any(c => !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-')) throw new InvalidDataException("operation_id");
        }
        internal static void Equal(object a, object b, string code) { if (!Equals(a,b)) throw new InvalidDataException(code); }
    }
}
