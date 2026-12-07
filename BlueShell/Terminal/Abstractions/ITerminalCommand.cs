using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.UI;

namespace BlueShell.Terminal.Abstractions
{
    public interface ITerminalCommand
    {
        public string CommandName { get; }
        public int MinArguments { get; }
        public int MaxArguments { get; }
        public List<string> FirstArguments { get; }
        public List<string> SecondArguments { get; }
        public List<string> ThirdArguments { get; }
        public Color? GetArgumentColor(
            string argument,
            int argumentIndex,
            bool isDark) => null;
        public Task ExecuteAsync(TerminalCommandContext context, List<string> arguments);
    }
}
