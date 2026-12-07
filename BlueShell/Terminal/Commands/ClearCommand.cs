using BlueShell.Terminal.Abstractions;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Commands
{
    public sealed class ClearCommand : ITerminalCommand
    {
        public string CommandName => "Clear";
        public int MinArguments => 0;
        public int MaxArguments => 0;
        public List<string> FirstArguments => [];
        public List<string> SecondArguments => [];
        public List<string> ThirdArguments => [];

        public Task ExecuteAsync(TerminalCommandContext context, List<string> arguments)
        {
            context.TerminalOutput.Clear();
            return Task.FromResult(0);
        }
    }
}
