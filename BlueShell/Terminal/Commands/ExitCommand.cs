using BlueShell.Terminal.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Commands
{
    public sealed class ExitCommand : ITerminalCommand
    {
        public string CommandName => "Exit";
        public int MinArguments => 0;
        public int MaxArguments => 0;
        public List<string> FirstArguments => [];
        public List<string> SecondArguments => [];
        public List<string> ThirdArguments => [];

        public async Task ExecuteAsync(TerminalCommandContext context, List<string> arguments)
        {
            context.TerminalOutput.WriteLine();
            context.TerminalOutput.WriteLine("Exiting BlueShell...", TerminalMessageKind.Error);
            await Task.Delay(1000);
            Environment.Exit(0);
        }
    }
}
