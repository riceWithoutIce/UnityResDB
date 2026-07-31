#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBExternalQueryOperation
    {
        Search,
        Get,
        Dependencies,
        References
    }

    internal static class UnityResDBExternalQueryOperations
    {
        public const string Search = "search";
        public const string Get = "get";
        public const string Dependencies = "dependencies";
        public const string References = "references";

        public static string ToWireName(UnityResDBExternalQueryOperation operation)
        {
            switch (operation)
            {
                case UnityResDBExternalQueryOperation.Search: return Search;
                case UnityResDBExternalQueryOperation.Get: return Get;
                case UnityResDBExternalQueryOperation.Dependencies: return Dependencies;
                case UnityResDBExternalQueryOperation.References: return References;
                default: throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        public static bool IsGraph(UnityResDBExternalQueryOperation operation)
        {
            return operation == UnityResDBExternalQueryOperation.Dependencies ||
                operation == UnityResDBExternalQueryOperation.References;
        }
    }

    internal sealed class UnityResDBExternalQueryBatch
    {
        public const int MaximumSearchMembers = 16;
        public const int MaximumGetMembers = 128;
        public const int MaximumGraphMembers = 8;
        public const int MaximumTotalResultLimit = 200;
        public const int MaximumDepth = 32;
        public const int MaximumSearchCharacters = 512;
        public const int MaximumInputCharacters = 64 * 1024;

        private readonly string[] members;
        private readonly int[] memberLimits;

        private UnityResDBExternalQueryBatch(
            UnityResDBExternalQueryOperation operation,
            string[] members,
            int[] memberLimits,
            int totalResultLimit,
            int maxDepth,
            bool requireFresh)
        {
            Operation = operation;
            this.members = members;
            this.memberLimits = memberLimits;
            TotalResultLimit = totalResultLimit;
            MaxDepth = maxDepth;
            RequireFresh = requireFresh;
        }

        public UnityResDBExternalQueryOperation Operation { get; }

        public string OperationName => UnityResDBExternalQueryOperations.ToWireName(Operation);

        public int MemberCount => members.Length;

        public int TotalResultLimit { get; }

        public int MaxDepth { get; }

        public bool RequireFresh { get; }

        public static UnityResDBExternalQueryBatch Create(
            UnityResDBExternalQueryOperation operation,
            string input,
            int totalResultLimit,
            int maxDepth,
            bool requireFresh)
        {
            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (input.Length > MaximumInputCharacters)
            {
                throw new InvalidDataException("Query member input exceeds its 64 KiB character bound.");
            }

            var members = input.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None)
                .Select(value => value.Trim().Normalize(NormalizationForm.FormC))
                .Where(value => value.Length != 0)
                .ToArray();
            var maximumMembers = GetMaximumMembers(operation);
            if (members.Length < 1 || members.Length > maximumMembers)
            {
                throw new InvalidDataException(
                    "Query batch member count must be between 1 and " + maximumMembers + ".");
            }

            var unique = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < members.Length; index++)
            {
                ValidateMember(operation, members[index]);
                if (!unique.Add(members[index]))
                {
                    throw new InvalidDataException("Query batch contains a duplicate normalized member.");
                }
            }

            if (operation == UnityResDBExternalQueryOperation.Get)
            {
                return new UnityResDBExternalQueryBatch(
                    operation,
                    members,
                    new int[members.Length],
                    members.Length,
                    0,
                    requireFresh);
            }

            if (totalResultLimit < members.Length ||
                totalResultLimit > MaximumTotalResultLimit)
            {
                throw new InvalidDataException(
                    "Total result limit must be between the member count and " +
                    MaximumTotalResultLimit + ".");
            }

            if (UnityResDBExternalQueryOperations.IsGraph(operation))
            {
                if (maxDepth < 1 || maxDepth > MaximumDepth)
                {
                    throw new InvalidDataException(
                        "Graph depth must be between 1 and " + MaximumDepth + ".");
                }
            }
            else
            {
                maxDepth = 0;
            }

            var limits = DistributeLimit(members.Length, totalResultLimit);
            return new UnityResDBExternalQueryBatch(
                operation,
                members,
                limits,
                totalResultLimit,
                maxDepth,
                requireFresh);
        }

        public string GetMember(int index)
        {
            return members[index];
        }

        public int GetMemberLimit(int index)
        {
            return memberLimits[index];
        }

        public IList<object> ToRequestMembers()
        {
            var result = new List<object>(members.Length);
            for (var index = 0; index < members.Length; index++)
            {
                switch (Operation)
                {
                    case UnityResDBExternalQueryOperation.Search:
                        result.Add(UnityResDBJson.Object(
                            UnityResDBJson.Member("cursor", null),
                            UnityResDBJson.Member("limit", memberLimits[index]),
                            UnityResDBJson.Member("query", members[index])));
                        break;
                    case UnityResDBExternalQueryOperation.Get:
                        result.Add(UnityResDBJson.Object(
                            UnityResDBJson.Member("guid", members[index])));
                        break;
                    case UnityResDBExternalQueryOperation.Dependencies:
                    case UnityResDBExternalQueryOperation.References:
                        result.Add(UnityResDBJson.Object(
                            UnityResDBJson.Member("cursor", null),
                            UnityResDBJson.Member("guid", members[index]),
                            UnityResDBJson.Member("limit", memberLimits[index]),
                            UnityResDBJson.Member("max_depth", MaxDepth)));
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            return result;
        }

        public IList<object> ToReportMembers()
        {
            var result = new List<object>(members.Length);
            for (var index = 0; index < members.Length; index++)
            {
                result.Add(UnityResDBJson.Object(
                    UnityResDBJson.Member("input", members[index]),
                    UnityResDBJson.Member(
                        "limit",
                        Operation == UnityResDBExternalQueryOperation.Get
                            ? (object)null
                            : memberLimits[index]),
                    UnityResDBJson.Member(
                        "max_depth",
                        UnityResDBExternalQueryOperations.IsGraph(Operation)
                            ? (object)MaxDepth
                            : null),
                    UnityResDBJson.Member("request_index", index)));
            }

            return result;
        }

        private static int GetMaximumMembers(UnityResDBExternalQueryOperation operation)
        {
            switch (operation)
            {
                case UnityResDBExternalQueryOperation.Search: return MaximumSearchMembers;
                case UnityResDBExternalQueryOperation.Get: return MaximumGetMembers;
                case UnityResDBExternalQueryOperation.Dependencies:
                case UnityResDBExternalQueryOperation.References:
                    return MaximumGraphMembers;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        private static void ValidateMember(
            UnityResDBExternalQueryOperation operation,
            string member)
        {
            if (member.IndexOf('\0') >= 0)
            {
                throw new InvalidDataException("Query member contains a null character.");
            }

            if (operation == UnityResDBExternalQueryOperation.Search)
            {
                if (string.IsNullOrWhiteSpace(member) ||
                    member.Length > MaximumSearchCharacters)
                {
                    throw new InvalidDataException(
                        "Search member must contain 1.." + MaximumSearchCharacters +
                        " characters.");
                }

                return;
            }

            if (!IsLowerHex(member, 32) || member.All(character => character == '0'))
            {
                throw new InvalidDataException(
                    "GUID member must be an exact 32-character lowercase non-zero GUID.");
            }
        }

        private static int[] DistributeLimit(int memberCount, int totalResultLimit)
        {
            var result = new int[memberCount];
            var quotient = totalResultLimit / memberCount;
            var remainder = totalResultLimit % memberCount;
            for (var index = 0; index < result.Length; index++)
            {
                result[index] = quotient + (index < remainder ? 1 : 0);
            }

            return result;
        }

        internal static bool IsLowerHex(string value, int length)
        {
            if (value == null || value.Length != length)
            {
                return false;
            }

            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                if ((character < '0' || character > '9') &&
                    (character < 'a' || character > 'f'))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
