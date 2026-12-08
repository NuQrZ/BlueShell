using BlueShell.Helpers;
using BlueShell.Model.Terminal;
using BlueShell.Services;
using BlueShell.Services.System;
using BlueShell.Services.Wrappers;
using BlueShell.Terminal.Abstractions;
using BlueShell.Terminal.Commands.Validators;
using Microsoft.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.UI;

namespace BlueShell.Terminal.Commands
{
    internal class DriveCommand(
        IDriveService driveService,
        IPrintService printService,
        ISystemManagementService systemManagementService) : ITerminalCommand
    {
        public string CommandName => "Drive";
        public int MinArguments => 1;
        public int MaxArguments => 3;

        public IEnumerable<string> GetSuggestions(IReadOnlyList<string> previousArguments)
        {
            return previousArguments switch
            {
                [] => ["-GetDrives", .. driveService.GetDriveNames().Select(drive => $"\"{drive}\"")],
                ["-GetDrives"] => ["-Print"],
                [{ } filePath] when driveService.IsDrivePath(filePath) => ["-Open"],
                [{ } filePath, "-Open"] when driveService.IsDrivePath(filePath) => ["-Print"],
                _ => []
            };
        }

        public Color? GetArgumentColor(string argument, int argumentIndex, bool isDark)
        {
            return argumentIndex switch
            {
                0 when argument.StartsWith('"') || argument.StartsWith('[') => isDark
                    ? Colors.LightGreen
                    : Colors.DarkGreen,
                0 when argument == "-GetDrives" => isDark ? Colors.DeepSkyBlue : Colors.DarkBlue,
                1 when argument == "-Open" => isDark ? Colors.DeepSkyBlue : Colors.DarkBlue,
                1 or 2 when argument == "-Print" => isDark ? Colors.Plum : Colors.DarkMagenta,
                _ => null
            };
        }

        public async Task ExecuteAsync(TerminalCommandContext context, List<string> arguments)
        {
            DriveCommandValidator driveCommandValidator = new(driveService);

            List<ValidatorResult> errorMessages = await driveCommandValidator.Validate(arguments);

            bool isValid = errorMessages.Count == 0;

            if (!isValid)
            {
                foreach (ValidatorResult validatorResult in errorMessages)
                {
                    printService.PrintMessage(context, validatorResult.Message, validatorResult.MessageKind);
                }

                return;
            }

            await HandleOperation(context, arguments);
        }

        private async Task HandleOperation(TerminalCommandContext context, List<string> arguments)
        {
            string filePath = "";
            string operation = "";
            string option = "";
            switch (arguments.Count)
            {
                case 1:
                    await HandleGetDriveOperation(context, "");
                    return;
                case 2:
                    filePath = arguments[0];
                    operation = arguments[1];
                    break;
                case 3:
                    filePath = arguments[0];
                    operation = arguments[1];
                    option = arguments[2];
                    break;
            }

            if (filePath == "GetDrives")
            {
                await HandleGetDriveOperation(context, operation);
            }
            else
            {
                await HandleOpenDriveOperation(context, filePath, option);
            }
        }

        private async Task HandleGetDriveOperation(TerminalCommandContext context, string option)
        {
            List<DriveItem> drives = await driveService.GetDrives();

            printService.PrintMessage(context, ">> Displaying all available drives!", TerminalMessageKind.Success);

            context.TerminalDisplay.Clear();
            context.TerminalDisplay.SetHeader(DisplayUtilities.CreateDriveDisplayHeader());

            List<DataDisplayItem> displayItems = [];

            foreach (DriveItem driveItem in drives)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                DataDisplayItem dataDisplayItem = DisplayUtilities.CreateDriveDisplayItem(driveItem);
                await DisplayUtilities.ConfigureDriveDisplayItem(dataDisplayItem);

                context.CancellationToken.ThrowIfCancellationRequested();

                displayItems.Add(dataDisplayItem);
            }

            if (option == "")
            {
                foreach (DataDisplayItem dataDisplayItem in displayItems)
                {
                    context.TerminalDisplay.AddItem(dataDisplayItem);
                }
            }
            else
            {
                string[] table = printService.PrintDrives(drives);

                printService.PrintTable(context, table, TerminalMessageKind.Output);
            }
        }

        private async Task HandleOpenDriveOperation(TerminalCommandContext context, string filePath, string option)
        {
            Regex collectionRegex = new(@"\[(?<first>\d)\.\.(?<last>\d)\]");
            Regex listRegex = new(@"\[(\d+(?:\s*,\s*\d+)*)\]");

            context.TerminalDisplay.Clear();

            if (collectionRegex.IsMatch(filePath))
            {
                Match match = collectionRegex.Match(filePath);
                _ = int.TryParse(match.Groups["first"].Value, out int firstIndex);
                _ = int.TryParse(match.Groups["last"].Value, out int lastIndex);

                List<DriveItem> drives = await driveService.GetDrives(firstIndex, lastIndex);

                string driveFilePaths = "";

                for (int i = 0; i < drives.Count; i++)
                {
                    DriveItem driveItem = drives[i];
                    if (i == drives.Count - 1)
                    {
                        driveFilePaths += driveItem.RootPath;
                    }
                    else
                    {
                        driveFilePaths += driveItem.RootPath + ", ";
                    }
                }

                printService.PrintMessage(context, $">> Opening drives: [\"{driveFilePaths}\"].", TerminalMessageKind.Success);

                context.TerminalDisplay.BeginGroup();
                context.TerminalDisplay.SetHeader(DisplayUtilities.CreateFileSystemHeader());

                foreach (DriveItem driveItem in drives)
                {
                    await DisplayGroup(context, driveItem.RootPath);
                }
            }
            else if (listRegex.IsMatch(filePath))
            {
                Match match = listRegex.Match(filePath);

                string value = match.Value;
                List<int> indexes =
                [
                    .. value
                        .Replace("[", "").Replace("]", "")
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(stringIndex => int.TryParse(stringIndex, out int index) ? index : (int?)null)
                        .OfType<int>()
                ];

                List<DriveItem> driveItems = [];
                foreach (int index in indexes)
                {
                    DriveItem? driveItem = await driveService.GetDrive(index);

                    if (driveItem != null)
                    {
                        driveItems.Add(driveItem);
                    }
                }

                string driveFilePaths = "";

                for (int i = 0; i < driveItems.Count; i++)
                {
                    DriveItem driveItem = driveItems[i];
                    if (i == driveItems.Count - 1)
                    {
                        driveFilePaths += driveItem.RootPath;
                    }
                    else
                    {
                        driveFilePaths += driveItem.RootPath + ", ";
                    }
                }

                printService.PrintMessage(context, $">> Opening drives: [\"{driveFilePaths}\"].", TerminalMessageKind.Success);

                context.TerminalDisplay.BeginGroup();
                context.TerminalDisplay.SetHeader(DisplayUtilities.CreateFileSystemHeader());

                foreach (DriveItem driveItem in driveItems)
                {
                    await DisplayGroup(context, driveItem.RootPath);
                }
            }
            else
            {
                printService.PrintMessage(context, $">> Opening drive: [{filePath}].", TerminalMessageKind.Success);
                context.TerminalDisplay.SetHeader(DisplayUtilities.CreateFileSystemHeader());

                await DisplayFolder(context, filePath, option != "");
            }
        }

        private async Task<List<FileSystemItem>> GetFolderContents(TerminalCommandContext context, string filePath)
        {
            List<FileSystemItem> folders = await systemManagementService.LoadFolders(filePath, context.CancellationToken);
            List<FileSystemItem> files = await systemManagementService.LoadFiles(filePath, context.CancellationToken);

            List<FileSystemItem> items = [.. folders, .. files];

            return items;
        }

        private async Task DisplayGroup(TerminalCommandContext context, string filePath)
        {
            List<FileSystemItem> items = await GetFolderContents(context, filePath);

            DataDisplayGroup dataDisplayGroup = new()
            {
                Header = filePath
            };

            foreach (FileSystemItem item in items)
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                DataDisplayItem dataDisplayItem = DisplayUtilities.CreateFileSystemItem(item);

                await DisplayUtilities.ConfigureFileSystemDataItem(dataDisplayItem);

                context.CancellationToken.ThrowIfCancellationRequested();

                dataDisplayGroup.Items.Add(dataDisplayItem);
            }

            context.TerminalDisplay.AddGroup(dataDisplayGroup);
        }

        private async Task DisplayFolder(TerminalCommandContext context, string filePath, bool forPrinting = false)
        {
            List<FileSystemItem> items = await GetFolderContents(context, filePath);

            if (forPrinting)
            {
                string[] table = printService.PrintFolderContents(items);

                printService.PrintTable(context, table, TerminalMessageKind.Output);
            }
            else
            {
                foreach (FileSystemItem item in items)
                {
                    context.CancellationToken.ThrowIfCancellationRequested();

                    DataDisplayItem dataDisplayItem = DisplayUtilities.CreateFileSystemItem(item);

                    await DisplayUtilities.ConfigureFileSystemDataItem(dataDisplayItem);

                    context.CancellationToken.ThrowIfCancellationRequested();

                    context.TerminalDisplay.AddItem(dataDisplayItem);
                }
            }
        }
    }
}
