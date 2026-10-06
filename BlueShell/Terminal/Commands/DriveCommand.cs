using BlueShell.Helpers;
using BlueShell.Model.Terminal;
using BlueShell.Services;
using BlueShell.Services.System;
using BlueShell.Services.Wrappers;
using BlueShell.Terminal.Abstractions;
using BlueShell.Terminal.Commands.Validators;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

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
            if (arguments.Count == 1)
            {
                await HandleGetDriveOperation(context, "");
            }

            if (arguments.Count == 2)
            {
                string filePath = arguments[0];
                string operation = arguments[1];

                if (filePath == "GetDrives")
                {
                    await HandleGetDriveOperation(context, operation);
                }
                else
                {
                    await HandleOpenDriveOperation(context, filePath);
                }
            }
        }

        private async Task HandleGetDriveOperation(TerminalCommandContext context, string option)
        {
            List<DriveItem> drives = await driveService.GetDrives();

            printService.PrintMessage(context, ">> Displaying all available drives!", TerminalMessageKind.Success);

            context.TerminalDisplay.Clear();
            context.TerminalDisplay.SetHeader(DisplayUtilities.CreateDriveDisplayHeader());

            if (option == "")
            {
                foreach (DataDisplayItem dataDisplayItem in drives.Select(DisplayUtilities.CreateDriveDisplayItem))
                {
                    await DisplayUtilities.ConfigureDriveDisplayItem(dataDisplayItem);
                    context.TerminalDisplay.AddItem(dataDisplayItem);
                }
            }
        }

        private async Task HandleOpenDriveOperation(TerminalCommandContext context, string filePath)
        {
            if (!filePath.Contains('['))
            {
                context.TerminalDisplay.Clear();

                context.TerminalDisplay.SetHeader(DisplayUtilities.CreateFileSystemHeader());

                await OpenFolder(context, filePath);
            }
            else if (filePath.Contains('['))
            {
                string[] driveIndexes = filePath.Split(',', StringSplitOptions.RemoveEmptyEntries);

                if (driveIndexes.Length == 1)
                {
                    int index = Convert.ToInt32(driveIndexes[0]);
                    DriveItem? driveItem = await driveService.GetDrive(index);

                    await OpenFolder(context, driveItem!.RootPath);
                }
            }
        }

        private async Task OpenFolder(TerminalCommandContext context, string filePath)
        {
            string clearedFilePath = systemManagementService.ClearFilePath(filePath);

            List<FileSystemItem> folders = systemManagementService.LoadFolders(clearedFilePath);
            List<FileSystemItem> files = systemManagementService.LoadFiles(clearedFilePath);

            List<FileSystemItem> items = [.. folders, .. files];

            foreach (DataDisplayItem dataDisplayItem in items.Select(DisplayUtilities.CreateFileSystemItem))
            {
                await DisplayUtilities.ConfigureFileSystemDataItem(dataDisplayItem);
                context.TerminalDisplay.AddItem(dataDisplayItem);
            }
        }
    }
}
