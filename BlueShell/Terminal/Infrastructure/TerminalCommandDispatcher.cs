using BlueShell.Services;
using BlueShell.Terminal.Abstractions;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Infrastructure
{
    public sealed class TerminalCommandDispatcher(IEnumerable<ITerminalCommand> allCommands, IPrintService printService)
    {
        private static readonly Regex CommandRegex = new(@"\A(?<command>(?:--)?[a-zA-Z]+)(?<arguments>.*)\z");

        private static readonly Regex ArgumentRegex = new("""\[[^\]]*\]|"[^"]*"|\S+""");

        private readonly Dictionary<string, ITerminalCommand> _allCommands = allCommands.ToDictionary(command => command.CommandName, command => command);

        private static (string, List<string>) ParseCommand(string commandLine)
        {
            Match match = CommandRegex.Match(commandLine);

            if (!match.Success)
            {
                return ("", []);
            }

            string commandName = match.Groups["command"].Value;
            string argumentsText = match.Groups["arguments"].Value;

            List<string> arguments =
            [
                .. ArgumentRegex
                    .Matches(argumentsText)
                    .Select(argument =>
                    {
                        string value = argument.Value;

                        return value.StartsWith('-')
                            ? value[1..]
                            : value;
                    })
            ];

            return (commandName, arguments);
        }

        public bool IsExitCommand(string commandLine)
        {
            (string, List<string>) result = ParseCommand(commandLine);

            string commandName = result.Item1;
            ITerminalCommand? terminalCommand = _allCommands.GetValueOrDefault(commandName);
            int argumentCount = result.Item2.Count;

            if (terminalCommand == null)
            {
                return false;
            }

            if (terminalCommand.CommandName != "Exit")
            {
                return false;
            }

            return argumentCount <= terminalCommand.MaxArguments;
        }

        public async Task ExecuteAsync(TerminalCommandContext context, string commandLine)
        {
            (string, List<string>) result = ParseCommand(commandLine);

            string commandName = result.Item1;
            ITerminalCommand? terminalCommand = _allCommands.GetValueOrDefault(commandName);
            List<string> arguments = result.Item2;

            if (terminalCommand == null)
            {
                printService.PrintMessage(context, $">> Unknown command: {commandName}", TerminalMessageKind.Error);
                return;
            }

            if (arguments.Count < terminalCommand.MinArguments)
            {
                printService.PrintMessage(context, $">> Expected at least one argument but {arguments.Count} was given!", TerminalMessageKind.Error);
                return;
            }

            if (arguments.Count > terminalCommand.MaxArguments)
            {
                printService.PrintMessage(context, $">> Command: {terminalCommand.CommandName} takes {terminalCommand.MaxArguments}, but {arguments.Count} was given!", TerminalMessageKind.Error);
                return;
            }

            await terminalCommand.ExecuteAsync(context, arguments);
        }
    }
}
