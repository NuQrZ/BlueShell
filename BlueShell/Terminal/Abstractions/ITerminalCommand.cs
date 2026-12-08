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
        public Color? GetArgumentColor(
            string argument,
            int argumentIndex,
            bool isDark) => null;

        public IEnumerable<string>? GetSuggestions(
            IReadOnlyList<string> previousArguments) => null;
        public Task ExecuteAsync(TerminalCommandContext context, List<string> arguments);
    }
}
