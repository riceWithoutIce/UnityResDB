#nullable disable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBJson
    {
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        public static IDictionary<string, object> Object(params KeyValuePair<string, object>[] members)
        {
            var result = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var member in members)
            {
                if (!result.TryAdd(member.Key, member.Value))
                {
                    throw new InvalidDataException("Duplicate JSON member: " + member.Key);
                }
            }

            return result;
        }

        public static object OrderedObject(params KeyValuePair<string, object>[] members)
        {
            return new OrderedObjectValue(members);
        }

        public static KeyValuePair<string, object> Member(string name, object value)
        {
            return new KeyValuePair<string, object>(name, value);
        }

        public static IList<object> Array(IEnumerable<string> values)
        {
            return values.Select(value => (object)value).ToList();
        }

        public static byte[] Serialize(object value, bool appendLf = false)
        {
            var builder = new StringBuilder();
            WriteValue(builder, value);
            if (appendLf)
            {
                builder.Append('\n');
            }

            return StrictUtf8.GetBytes(builder.ToString());
        }

        public static string SerializeToString(object value)
        {
            return StrictUtf8.GetString(Serialize(value));
        }

        public static object ParseFile(string path)
        {
            return Parse(File.ReadAllBytes(path));
        }

        public static object Parse(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf)
            {
                throw new InvalidDataException("UTF-8 BOM is not allowed.");
            }

            return new Parser(StrictUtf8.GetString(bytes)).ParseDocument();
        }

        public static IDictionary<string, object> RequireObject(object value, string context)
        {
            if (value is IDictionary<string, object> result)
            {
                return result;
            }

            throw new InvalidDataException(context + " must be a JSON object.");
        }

        public static IList<object> RequireArray(object value, string context)
        {
            if (value is IList<object> result)
            {
                return result;
            }

            throw new InvalidDataException(context + " must be a JSON array.");
        }

        public static object RequireMember(IDictionary<string, object> value, string name, string context)
        {
            if (!value.TryGetValue(name, out var result))
            {
                throw new InvalidDataException(context + " is missing required member '" + name + "'.");
            }

            return result;
        }

        public static string RequireString(IDictionary<string, object> value, string name, string context)
        {
            var member = RequireMember(value, name, context);
            if (member is string result)
            {
                return result.Normalize(NormalizationForm.FormC);
            }

            throw new InvalidDataException(context + "." + name + " must be a string.");
        }

        public static long RequireInteger(IDictionary<string, object> value, string name, string context)
        {
            var member = RequireMember(value, name, context);
            if (member is long result)
            {
                return result;
            }

            throw new InvalidDataException(context + "." + name + " must be an integer.");
        }

        public static bool RequireBoolean(IDictionary<string, object> value, string name, string context)
        {
            var member = RequireMember(value, name, context);
            if (member is bool result)
            {
                return result;
            }

            throw new InvalidDataException(context + "." + name + " must be a boolean.");
        }

        public static string[] RequireStringArray(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var items = RequireArray(RequireMember(value, name, context), context + "." + name);
            var result = new string[items.Count];
            for (var index = 0; index < items.Count; index++)
            {
                if (!(items[index] is string item))
                {
                    throw new InvalidDataException(
                        context + "." + name + "[" + index + "] must be a string.");
                }

                result[index] = item.Normalize(NormalizationForm.FormC);
            }

            return result;
        }

        public static void RequireExactMembers(
            IDictionary<string, object> value,
            string context,
            params string[] expectedMembers)
        {
            var expected = new HashSet<string>(expectedMembers, StringComparer.Ordinal);
            foreach (var member in value.Keys)
            {
                if (!expected.Contains(member))
                {
                    throw new InvalidDataException(context + " has unknown member '" + member + "'.");
                }
            }

            foreach (var member in expected)
            {
                if (!value.ContainsKey(member))
                {
                    throw new InvalidDataException(context + " is missing required member '" + member + "'.");
                }
            }
        }

        public static string Sha256Hex(byte[] bytes)
        {
            using (var sha256 = SHA256.Create())
            {
                return ToLowerHex(sha256.ComputeHash(bytes));
            }
        }

        public static string Sha256Hex(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha256 = SHA256.Create())
            {
                return ToLowerHex(sha256.ComputeHash(stream));
            }
        }

        private static string ToLowerHex(byte[] bytes)
        {
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (var value in bytes)
            {
                builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        private static void WriteValue(StringBuilder builder, object value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            if (value is string text)
            {
                WriteString(builder, text.Normalize(NormalizationForm.FormC));
                return;
            }

            if (value is bool boolean)
            {
                builder.Append(boolean ? "true" : "false");
                return;
            }

            if (value is int integer)
            {
                builder.Append(integer.ToString(CultureInfo.InvariantCulture));
                return;
            }

            if (value is long longInteger)
            {
                builder.Append(longInteger.ToString(CultureInfo.InvariantCulture));
                return;
            }

            if (value is OrderedObjectValue orderedObject)
            {
                WriteObject(builder, orderedObject.Members);
                return;
            }

            if (value is IDictionary<string, object> objectValue)
            {
                var normalizedMembers = new List<KeyValuePair<string, object>>(objectValue.Count);
                var normalizedNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (var member in objectValue)
                {
                    var normalizedName = member.Key.Normalize(NormalizationForm.FormC);
                    if (!normalizedNames.Add(normalizedName))
                    {
                        throw new InvalidDataException(
                            "JSON object has duplicate member names after NFC normalization: " +
                            normalizedName);
                    }

                    normalizedMembers.Add(new KeyValuePair<string, object>(normalizedName, member.Value));
                }

                WriteObject(
                    builder,
                    normalizedMembers.OrderBy(
                    pair => pair.Key,
                    StringComparer.Ordinal));
                return;
            }

            if (value is IList<object> arrayValue)
            {
                builder.Append('[');
                for (var index = 0; index < arrayValue.Count; index++)
                {
                    if (index > 0)
                    {
                        builder.Append(',');
                    }

                    WriteValue(builder, arrayValue[index]);
                }

                builder.Append(']');
                return;
            }

            throw new InvalidDataException("Unsupported JSON value type: " + value.GetType().FullName);
        }

        private static void WriteObject(
            StringBuilder builder,
            IEnumerable<KeyValuePair<string, object>> members)
        {
            builder.Append('{');
            var first = true;
            foreach (var member in members)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                WriteString(builder, member.Key);
                builder.Append(':');
                WriteValue(builder, member.Value);
                first = false;
            }

            builder.Append('}');
        }

        private static void WriteString(StringBuilder builder, string value)
        {
            builder.Append('"');
            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                switch (character)
                {
                    case '"':
                        builder.Append("\\\"");
                        break;
                    case '\\':
                        builder.Append("\\\\");
                        break;
                    case '\b':
                        builder.Append("\\b");
                        break;
                    case '\t':
                        builder.Append("\\t");
                        break;
                    case '\n':
                        builder.Append("\\n");
                        break;
                    case '\f':
                        builder.Append("\\f");
                        break;
                    case '\r':
                        builder.Append("\\r");
                        break;
                    default:
                        if (character < 0x20)
                        {
                            builder.Append("\\u");
                            builder.Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else if (char.IsHighSurrogate(character))
                        {
                            if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]))
                            {
                                throw new InvalidDataException("JSON string contains an unpaired high surrogate.");
                            }

                            builder.Append(character);
                            builder.Append(value[++index]);
                        }
                        else if (char.IsLowSurrogate(character))
                        {
                            throw new InvalidDataException("JSON string contains an unpaired low surrogate.");
                        }
                        else
                        {
                            builder.Append(character);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        private sealed class OrderedObjectValue
        {
            public OrderedObjectValue(IEnumerable<KeyValuePair<string, object>> members)
            {
                if (members == null)
                {
                    throw new ArgumentNullException(nameof(members));
                }

                var normalizedMembers = new List<KeyValuePair<string, object>>();
                var normalizedNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (var member in members)
                {
                    if (member.Key == null)
                    {
                        throw new InvalidDataException("JSON member name cannot be null.");
                    }

                    var normalizedName = member.Key.Normalize(NormalizationForm.FormC);
                    if (!normalizedNames.Add(normalizedName))
                    {
                        throw new InvalidDataException(
                            "Duplicate ordered JSON member after NFC normalization: " +
                            normalizedName);
                    }

                    normalizedMembers.Add(
                        new KeyValuePair<string, object>(normalizedName, member.Value));
                }

                Members = normalizedMembers.AsReadOnly();
            }

            public IReadOnlyList<KeyValuePair<string, object>> Members { get; }
        }

        private sealed class Parser
        {
            private readonly string source;
            private int position;

            public Parser(string source)
            {
                this.source = source ?? throw new ArgumentNullException(nameof(source));
            }

            public object ParseDocument()
            {
                SkipWhitespace();
                var value = ParseValue();
                SkipWhitespace();
                if (position != source.Length)
                {
                    throw Error("Unexpected trailing content.");
                }

                return value;
            }

            private object ParseValue()
            {
                if (position >= source.Length)
                {
                    throw Error("Unexpected end of JSON input.");
                }

                switch (source[position])
                {
                    case '{':
                        return ParseObject();
                    case '[':
                        return ParseArray();
                    case '"':
                        return ParseString();
                    case 't':
                        ConsumeLiteral("true");
                        return true;
                    case 'f':
                        ConsumeLiteral("false");
                        return false;
                    case 'n':
                        ConsumeLiteral("null");
                        return null;
                    default:
                        if (source[position] == '-' ||
                            (source[position] >= '0' && source[position] <= '9'))
                        {
                            return ParseInteger();
                        }

                        throw Error("Unexpected JSON token.");
                }
            }

            private IDictionary<string, object> ParseObject()
            {
                position++;
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipWhitespace();
                if (TryConsume('}'))
                {
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (position >= source.Length || source[position] != '"')
                    {
                        throw Error("JSON object member name must be a string.");
                    }

                    var name = ParseString();
                    SkipWhitespace();
                    Require(':');
                    SkipWhitespace();
                    var value = ParseValue();
                    if (!result.TryAdd(name, value))
                    {
                        throw Error("Duplicate JSON object member '" + name + "'.");
                    }

                    SkipWhitespace();
                    if (TryConsume('}'))
                    {
                        return result;
                    }

                    Require(',');
                }
            }

            private IList<object> ParseArray()
            {
                position++;
                var result = new List<object>();
                SkipWhitespace();
                if (TryConsume(']'))
                {
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    result.Add(ParseValue());
                    SkipWhitespace();
                    if (TryConsume(']'))
                    {
                        return result;
                    }

                    Require(',');
                }
            }

            private string ParseString()
            {
                Require('"');
                var builder = new StringBuilder();
                while (position < source.Length)
                {
                    var character = source[position++];
                    if (character == '"')
                    {
                        return builder.ToString();
                    }

                    if (character < 0x20)
                    {
                        throw Error("Unescaped control character in JSON string.");
                    }

                    if (character != '\\')
                    {
                        if (char.IsHighSurrogate(character))
                        {
                            if (position >= source.Length || !char.IsLowSurrogate(source[position]))
                            {
                                throw Error("Unpaired high surrogate in JSON string.");
                            }

                            builder.Append(character);
                            builder.Append(source[position++]);
                        }
                        else if (char.IsLowSurrogate(character))
                        {
                            throw Error("Unpaired low surrogate in JSON string.");
                        }
                        else
                        {
                            builder.Append(character);
                        }

                        continue;
                    }

                    if (position >= source.Length)
                    {
                        throw Error("Incomplete JSON string escape.");
                    }

                    switch (source[position++])
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            AppendUnicodeEscape(builder);
                            break;
                        default:
                            throw Error("Invalid JSON string escape.");
                    }
                }

                throw Error("Unterminated JSON string.");
            }

            private void AppendUnicodeEscape(StringBuilder builder)
            {
                var first = ReadHexCodeUnit();
                if (char.IsHighSurrogate(first))
                {
                    if (position + 2 > source.Length || source[position] != '\\' || source[position + 1] != 'u')
                    {
                        throw Error("High surrogate must be followed by a low surrogate escape.");
                    }

                    position += 2;
                    var second = ReadHexCodeUnit();
                    if (!char.IsLowSurrogate(second))
                    {
                        throw Error("High surrogate must be followed by a low surrogate escape.");
                    }

                    builder.Append(first);
                    builder.Append(second);
                }
                else if (char.IsLowSurrogate(first))
                {
                    throw Error("Unpaired low surrogate escape in JSON string.");
                }
                else
                {
                    builder.Append(first);
                }
            }

            private char ReadHexCodeUnit()
            {
                if (position + 4 > source.Length)
                {
                    throw Error("Incomplete Unicode escape.");
                }

                var value = 0;
                for (var index = 0; index < 4; index++)
                {
                    var character = source[position++];
                    value <<= 4;
                    if (character >= '0' && character <= '9')
                    {
                        value += character - '0';
                    }
                    else if (character >= 'a' && character <= 'f')
                    {
                        value += character - 'a' + 10;
                    }
                    else if (character >= 'A' && character <= 'F')
                    {
                        value += character - 'A' + 10;
                    }
                    else
                    {
                        throw Error("Invalid Unicode escape.");
                    }
                }

                return (char)value;
            }

            private long ParseInteger()
            {
                var start = position;
                if (source[position] == '-')
                {
                    position++;
                    if (position >= source.Length)
                    {
                        throw Error("Incomplete JSON number.");
                    }
                }

                if (source[position] == '0')
                {
                    position++;
                    if (position < source.Length && source[position] >= '0' && source[position] <= '9')
                    {
                        throw Error("JSON number has a leading zero.");
                    }
                }
                else
                {
                    if (source[position] < '1' || source[position] > '9')
                    {
                        throw Error("Invalid JSON number.");
                    }

                    while (position < source.Length &&
                        source[position] >= '0' && source[position] <= '9')
                    {
                        position++;
                    }
                }

                if (position < source.Length &&
                    (source[position] == '.' || source[position] == 'e' || source[position] == 'E'))
                {
                    throw Error("Only integer JSON numbers are supported by this protocol implementation.");
                }

                var token = source.Substring(start, position - start);
                if (!long.TryParse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result))
                {
                    throw Error("JSON integer is outside Int64 range.");
                }

                return result;
            }

            private void ConsumeLiteral(string literal)
            {
                if (position + literal.Length > source.Length ||
                    !string.Equals(source.Substring(position, literal.Length), literal, StringComparison.Ordinal))
                {
                    throw Error("Invalid JSON literal.");
                }

                position += literal.Length;
            }

            private void SkipWhitespace()
            {
                while (position < source.Length)
                {
                    var character = source[position];
                    if (character != ' ' && character != '\t' && character != '\r' && character != '\n')
                    {
                        return;
                    }

                    position++;
                }
            }

            private bool TryConsume(char character)
            {
                if (position >= source.Length || source[position] != character)
                {
                    return false;
                }

                position++;
                return true;
            }

            private void Require(char character)
            {
                if (!TryConsume(character))
                {
                    throw Error("Expected '" + character + "'.");
                }
            }

            private InvalidDataException Error(string message)
            {
                return new InvalidDataException(message + " Position: " + position + ".");
            }
        }
    }
}
