using BlueShell.Terminal.Abstractions;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Commands
{
    public sealed class VersionCommand : ITerminalCommand
    {
        public string CommandName => "--Version";
        public int MinArguments => 0;
        public int MaxArguments => 0;

        public Task ExecuteAsync(TerminalCommandContext context, List<string> arguments)
        {
            context.TerminalOutput.WriteLine();
            context.TerminalOutput.WriteLine(">> Currently installed version: [3.0.3.0].", TerminalMessageKind.Info);
            context.TerminalOutput.WriteLine();
            return Task.FromResult(0);
        }
    }
}
