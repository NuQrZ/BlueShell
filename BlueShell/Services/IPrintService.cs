using BlueShell.Terminal.Abstractions;

namespace BlueShell.Services
{
    public interface IPrintService
    {
        public void PrintMessage(TerminalCommandContext context, string message, TerminalMessageKind terminalMessageKind);
    }
}
