using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Abstractions
{
    public interface ITerminalCommand
    {
        public string CommandName { get; }
        public int MinArguments { get; }
        public int MaxArguments { get; }
        public Task ExecuteAsync(TerminalCommandContext context, List<string> arguments);
    }
}
