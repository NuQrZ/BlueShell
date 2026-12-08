using BlueShell.Services.Wrappers;
using BlueShell.Terminal.Abstractions;
using System.Collections.Generic;

namespace BlueShell.Services
{
    public interface IPrintService
    {
        public void PrintMessage(TerminalCommandContext context, string message, TerminalMessageKind terminalMessageKind);
        public void PrintTable(TerminalCommandContext context, string[] table, TerminalMessageKind terminalMessageKind);
        string[] PrintDrives(List<DriveItem> drives);
        string[] PrintFolderContents(List<FileSystemItem> folders);
    }
}
