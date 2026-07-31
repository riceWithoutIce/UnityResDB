#nullable disable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBProtocol
    {
        public const int LegacySchemaVersion = 1;
        public const int ReferenceTargetSchemaVersion = 2;
        public const int LegacySettingsSchemaVersion = 1;
        public const int ReferenceTargetSettingsSchemaVersion = 2;
        public const string LegacyCoveragePolicy = "unity_non_code_v1";
        public const string ReferenceTargetCoveragePolicy = "unity_non_code_refs_v1";

        // Existing protocol-bearing types remain on v1 until they explicitly select
        // a version from their settings or embedded coverage.
        public const int SchemaVersion = LegacySchemaVersion;
        public const long MaxSafeInteger = 9007199254740991L;
        public const int MaxProducerVersionLength = 128;
        public const int MaxErrorLength = 4096;

        private static readonly Regex UuidV4Pattern = new Regex(
            "^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$",
            RegexOptions.CultureInvariant);
        private static readonly Regex ExtensionPattern = new Regex(
            "^\\.[a-z0-9][a-z0-9._+-]*$",
            RegexOptions.CultureInvariant);

        public static int ResolveSchemaVersion(int settingsSchemaVersion, string policy)
        {
            if (settingsSchemaVersion == LegacySettingsSchemaVersion &&
                string.Equals(policy, LegacyCoveragePolicy, StringComparison.Ordinal))
            {
                return LegacySchemaVersion;
            }

            if (settingsSchemaVersion == ReferenceTargetSettingsSchemaVersion &&
                string.Equals(
                    policy,
                    ReferenceTargetCoveragePolicy,
                    StringComparison.Ordinal))
            {
                return ReferenceTargetSchemaVersion;
            }

            throw new InvalidDataException(
                "Unsupported settings schema and coverage policy pair: " +
                settingsSchemaVersion + ", '" + policy + "'.");
        }

        public static int RequireSupportedSchemaVersion(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var actual = UnityResDBJson.RequireInteger(value, name, context);
            if (actual < int.MinValue || actual > int.MaxValue)
            {
                throw new InvalidDataException(
                    context + "." + name + " is not a supported protocol schema version.");
            }

            return RequireSupportedSchemaVersion(
                checked((int)actual),
                context + "." + name);
        }

        public static int RequireSupportedSchemaVersion(int actual, string context)
        {
            if (actual != LegacySchemaVersion && actual != ReferenceTargetSchemaVersion)
            {
                throw new InvalidDataException(
                    context + " is not a supported protocol schema version.");
            }

            return actual;
        }

        public static IDictionary<string, object> ParseCanonicalObject(byte[] bytes, string context)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), context);
            var canonical = UnityResDBJson.Serialize(root, appendLf: true);
            if (!bytes.SequenceEqual(canonical))
            {
                throw new InvalidDataException(
                    context + " must be canonical UTF-8 JSON followed by one LF.");
            }

            return root;
        }

        public static long RequireSafeInteger(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var result = UnityResDBJson.RequireInteger(value, name, context);
            if (result < 0 || result > MaxSafeInteger)
            {
                throw new InvalidDataException(
                    context + "." + name + " is outside the protocol safe-integer range.");
            }

            return result;
        }

        public static string RequireSha256(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            return RequireSha256(
                UnityResDBJson.RequireString(value, name, context),
                context + "." + name);
        }

        public static string RequireSha256(string value, string context)
        {
            if (value == null || value.Length != 64 || value.Any(character =>
                (character < '0' || character > '9') &&
                (character < 'a' || character > 'f')))
            {
                throw new InvalidDataException(context + " must be lowercase SHA-256 hex.");
            }

            return value;
        }

        public static string RequireUuidV4(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            return RequireUuidV4(
                UnityResDBJson.RequireString(value, name, context),
                context + "." + name);
        }

        public static string RequireUuidV4(string value, string context)
        {
            if (value == null || !UuidV4Pattern.IsMatch(value))
            {
                throw new InvalidDataException(
                    context + " must be a lowercase RFC 4122 UUID version 4.");
            }

            return value;
        }

        public static string RequireVersion(string value, string context)
        {
            value = Normalize(value, context);
            if (value.Length == 0 || value.Length > MaxProducerVersionLength)
            {
                throw new InvalidDataException(
                    context + " must contain between 1 and " +
                    MaxProducerVersionLength + " characters.");
            }

            return value;
        }

        public static string RequireCreatedUtc(string value, string context)
        {
            value = Normalize(value, context);
            if (!DateTime.TryParseExact(
                    value,
                    "yyyy-MM-dd'T'HH:mm:ss'Z'",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var parsed) ||
                !string.Equals(
                    parsed.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                    value,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    context + " must be a real whole-second RFC 3339 UTC timestamp.");
            }

            return value;
        }

        public static string FormatCreatedUtc(DateTime value)
        {
            value = value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
            value = new DateTime(
                value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond),
                DateTimeKind.Utc);
            return value.ToString(
                "yyyy-MM-dd'T'HH:mm:ss'Z'",
                CultureInfo.InvariantCulture);
        }

        public static string Normalize(string value, string context)
        {
            if (value == null)
            {
                throw new InvalidDataException(context + " must be a string.");
            }

            return value.Normalize(NormalizationForm.FormC);
        }

        public static string[] RequireSortedStrings(
            IDictionary<string, object> value,
            string name,
            string context,
            Action<string, string> validateItem = null)
        {
            var result = UnityResDBJson.RequireStringArray(value, name, context);
            string previous = null;
            for (var index = 0; index < result.Length; index++)
            {
                var itemContext = context + "." + name + "[" + index + "]";
                validateItem?.Invoke(result[index], itemContext);
                if (index > 0 && string.CompareOrdinal(previous, result[index]) >= 0)
                {
                    throw new InvalidDataException(
                        context + "." + name +
                        " must be duplicate-free and ordinally sorted.");
                }

                previous = result[index];
            }

            return result;
        }

        public static void RequireAssetPath(string value, string context)
        {
            value = Normalize(value, context);
            if (value.Length < 6 || value.IndexOf('\\') >= 0 ||
                value.Any(character => character <= 0x1f ||
                    character == '"' || character == ':' || character == '*' ||
                    character == '?' || character == '<' || character == '>' ||
                    character == '|'))
            {
                throw new InvalidDataException(
                    context + " is not a canonical Unity asset path.");
            }

            var segments = value.Split('/');
            if (segments.Any(segment =>
                segment.Length == 0 || segment == "." || segment == ".."))
            {
                throw new InvalidDataException(
                    context + " is not a canonical Unity asset path.");
            }

            if (segments[0] == "Assets")
            {
                return;
            }

            if (segments[0] != "Packages" || segments.Length < 2 ||
                !IsPackageName(segments[1]))
            {
                throw new InvalidDataException(
                    context + " is not a canonical Unity asset path.");
            }
        }

        public static void RequireTypeId(string value, string context)
        {
            value = Normalize(value, context);
            var separator = value.IndexOf(':');
            if (separator <= 0 || separator != value.LastIndexOf(':') ||
                separator == value.Length - 1 || value.Any(char.IsWhiteSpace))
            {
                throw new InvalidDataException(
                    context + " is not a stable Unity type id.");
            }
        }

        public static void RequireExtension(string value, string context)
        {
            value = Normalize(value, context);
            if (!ExtensionPattern.IsMatch(value))
            {
                throw new InvalidDataException(
                    context + " is not a canonical configured extension.");
            }
        }

        public static void RequireConstant(
            IDictionary<string, object> value,
            string name,
            string expected,
            string context)
        {
            var actual = UnityResDBJson.RequireString(value, name, context);
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    context + "." + name + " must equal '" + expected + "'.");
            }
        }

        public static void RequireConstant(
            IDictionary<string, object> value,
            string name,
            long expected,
            string context)
        {
            var actual = UnityResDBJson.RequireInteger(value, name, context);
            if (actual != expected)
            {
                throw new InvalidDataException(
                    context + "." + name + " must equal " + expected + ".");
            }
        }

        private static bool IsPackageName(string value)
        {
            if (value.Length == 0 || !IsLowerAlphaNumeric(value[0]))
            {
                return false;
            }

            return value.All(character =>
                IsLowerAlphaNumeric(character) || character == '.' ||
                character == '_' || character == '-');
        }

        private static bool IsLowerAlphaNumeric(char value)
        {
            return (value >= 'a' && value <= 'z') ||
                (value >= '0' && value <= '9');
        }
    }
}
