#nullable disable

using System;
using System.IO;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBServiceCommandOptions
    {
        public const string Command = "service";
        public const string ProjectRootOption = "--project-root";
        public const string RecoverPublishedCommandOption = "--recover-published-command";

        private UnityResDBServiceCommandOptions(
            string projectRoot,
            bool recoverPublishedCommand)
        {
            ProjectRoot = Path.GetFullPath(projectRoot);
            RecoverPublishedCommand = recoverPublishedCommand;
        }

        public string ProjectRoot { get; }

        public bool RecoverPublishedCommand { get; }

        public static UnityResDBServiceCommandOptions Create(
            string projectRoot,
            bool recoverPublishedCommand)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Service project root is required.", nameof(projectRoot));
            }

            return new UnityResDBServiceCommandOptions(projectRoot, recoverPublishedCommand);
        }

        public static UnityResDBServiceCommandOptions Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }
            if ((args.Length != 2 && args.Length != 3) ||
                !string.Equals(args[0], ProjectRootOption, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(args[1]) ||
                args.Length == 3 && !string.Equals(
                    args[2],
                    RecoverPublishedCommandOption,
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Service requires --project-root <path> and optional " +
                    "--recover-published-command.");
            }

            return new UnityResDBServiceCommandOptions(args[1], args.Length == 3);
        }

        public string ToCommandLine()
        {
            return Command + " " + ProjectRootOption + " " + QuoteArgument(ProjectRoot) +
                (RecoverPublishedCommand
                    ? " " + RecoverPublishedCommandOption
                    : string.Empty);
        }

        private static string QuoteArgument(string value)
        {
            var result = new StringBuilder(value.Length + 2);
            result.Append('"');
            var backslashes = 0;
            foreach (var character in value)
            {
                if (character == '\\')
                {
                    backslashes++;
                    continue;
                }
                if (character == '"')
                {
                    result.Append('\\', backslashes * 2 + 1);
                    result.Append('"');
                    backslashes = 0;
                    continue;
                }

                result.Append('\\', backslashes);
                backslashes = 0;
                result.Append(character);
            }

            result.Append('\\', backslashes * 2);
            result.Append('"');
            return result.ToString();
        }
    }
}
