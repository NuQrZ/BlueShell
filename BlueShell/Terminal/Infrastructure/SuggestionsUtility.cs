using BlueShell.Terminal.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BlueShell.Terminal.Infrastructure
{
    public static class SuggestionsUtility
    {
        private static readonly Regex TokenRegex =
            new("""\[[^\]]*(?:\]|$)|"[^"]*(?:"|$)|\S+""");
        public static List<string> GetSuggestions(string input, int caretPosition)
        {
            string textBeforeCaret = input[..caretPosition];

            List<Match> tokens = TokenRegex.Matches(textBeforeCaret).ToList();

            if (tokens.Count == 0)
            {
                return
                [
                    ..
                    TerminalCommandRegistry.Commands
                        .Select(command => command.CommandName)
                ];
            }

            Match lastToken = tokens[^1];

            bool isNewArgument = lastToken.Index + lastToken.Length < textBeforeCaret.Length;

            int argumentIndex = isNewArgument
                ? tokens.Count
                : tokens.Count - 1;

            string prefix = isNewArgument
                ? string.Empty
                : lastToken.Value;

            if (argumentIndex == 0)
            {
                return
                [
                    .. TerminalCommandRegistry.Commands
                        .Select(command => command.CommandName)
                        .Where(name => name.StartsWith(
                            prefix,
                            StringComparison.OrdinalIgnoreCase))
                        .Where(name => !name.Equals(
                            prefix,
                            StringComparison.OrdinalIgnoreCase))
                ];
            }

            ITerminalCommand? command = TerminalCommandRegistry.Commands.FirstOrDefault(cmd =>
                cmd.CommandName.Equals(
                    tokens[0].Value,
                    StringComparison.OrdinalIgnoreCase));

            if (command is null)
            {
                return [];
            }

            IEnumerable<string> suggestions = argumentIndex switch
            {
                1 => command.FirstArguments,
                2 => command.SecondArguments,
                3 => command.ThirdArguments,
                _ => []
            };

            return
            [
                .. suggestions
                    .Where(argument => argument.StartsWith(
                        prefix,
                        StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
            ];
        }
    }
}
