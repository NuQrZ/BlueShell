using BlueShell.Services.System;
using BlueShell.Services.Wrappers;
using BlueShell.Terminal.Abstractions;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BlueShell.Terminal.Commands.Validators
{
    internal class DriveCommandValidator(IDriveService driveService) : ICommandValidator
    {
        private static readonly Regex DriveIndexRegex = new("""\A\[(?<first_index>\d+)(?:(?<separator>\.\.|,)\s*(?<second_index>\d+))?\]\z""");
        private static readonly Regex DriveLetterRegex = new("""\A\["(?<first_string>[A-Za-z]:\\)"(?:(?<separator>\.\.|,)\s*"(?<second_string>[A-Za-z]:\\)")?\]\z""");
        private static readonly Regex NoFilePathRegex = new("""\A(?<operation>-[a-zA-Z]+)\z""");
        private static readonly List<string> AllowedOperations =
        [
            "-GetDrives",
            "-Open"
        ];

        private static readonly List<string> AllowedOptions =
        [
            "-Print"
        ];
        public async Task<List<ValidatorResult>> Validate(List<string> arguments)
        {
            string target = arguments[0];
            string operation = "";
            string option = "";

            List<ValidatorResult> validatorResults = [];

            Match driveIndexMatch = DriveIndexRegex.Match(target);
            Match driveLetterMatch = DriveLetterRegex.Match(target);
            Match noFilePathMatch = NoFilePathRegex.Match(target);

            if (driveIndexMatch.Success)
            {
                switch (arguments.Count)
                {
                    case 2:
                        operation = arguments[1];
                        break;
                    case 3:
                        operation = arguments[1];
                        option = arguments[2];
                        break;
                }
                await ValidateDriveIndexes(driveIndexMatch, validatorResults);
            }
            else if (driveLetterMatch.Success)
            {
                switch (arguments.Count)
                {
                    case 2:
                        operation = arguments[1];
                        break;
                    case 3:
                        operation = arguments[1];
                        option = arguments[2];
                        break;
                }
                await ValidateDriveLetters(driveLetterMatch, validatorResults);
            }
            else if (noFilePathMatch.Success)
            {
                operation = arguments[0];
                if (arguments.Count == 2)
                {
                    option = arguments[1];
                }
                ValidateNoFilePathInput(validatorResults, operation, option);

                return validatorResults;
            }
            else
            {
                target = arguments[0];
                string cleanPath = target.Replace("\"", "");
                if (!Directory.Exists(cleanPath))
                {
                    validatorResults.Add(new ValidatorResult()
                    {
                        Message = $">> Filepath: \"{cleanPath}\" does not exist!",
                        MessageKind = TerminalMessageKind.Error
                    });
                }

                switch (arguments.Count)
                {
                    case 2:
                        operation = arguments[1];
                        break;
                    case 3:
                        operation = arguments[1];
                        option = arguments[2];
                        break;
                }
            }

            CheckOperationAndOption(validatorResults, operation, option);

            return validatorResults;
        }

        private static void CheckOperationAndOption(List<ValidatorResult> validatorResults, string operation, string option)
        {
            if (operation != "" && !AllowedOperations.Contains(operation))
            {
                validatorResults.Add(new ValidatorResult()
                {
                    Message = $">> Unknown operation: {operation}",
                    MessageKind = TerminalMessageKind.Error
                });
            }

            if (operation == "" || string.IsNullOrWhiteSpace(operation))
            {
                validatorResults.Add(new ValidatorResult()
                {
                    Message = ">> No operation was specified!",
                    MessageKind = TerminalMessageKind.Error
                });
            }

            if (option == "" || AllowedOptions.Contains(option))
            {
                return;
            }

            validatorResults.Add(new ValidatorResult()
            {
                Message = $">> Unknown option: {option}",
                MessageKind = TerminalMessageKind.Error
            });
        }

        private async Task ValidateDriveIndexes(Match driveIndexMatch, List<ValidatorResult> validatorResults)
        {
            string separator = driveIndexMatch.Groups["separator"].Value.Trim();

            bool ok = int.TryParse(driveIndexMatch.Groups["first_index"].Value, out int firstIndex);

            if (!ok)
            {
                validatorResults.Add(new ValidatorResult()
                {
                    Message = ">> First Index Int32 overflow",
                    MessageKind = TerminalMessageKind.Warning
                });

                return;
            }

            if (!driveIndexMatch.Groups["second_index"].Success)
            {
                DriveItem? driveItem = await driveService.GetDrive(firstIndex);

                if (driveItem == null)
                {
                    validatorResults.Add(new ValidatorResult()
                    {
                        Message = $">> Drive with index {firstIndex} does not exist!",
                        MessageKind = TerminalMessageKind.Error
                    });
                }
            }
            else
            {
                ok = int.TryParse(driveIndexMatch.Groups["second_index"].Value, out int secondIndex);

                if (!ok)
                {
                    validatorResults.Add(new ValidatorResult()
                    {
                        Message = ">> Second Index Int32 overflow",
                        MessageKind = TerminalMessageKind.Warning
                    });

                    return;
                }

                switch (separator)
                {
                    case ",":
                        await CheckDriveIndexes(validatorResults, firstIndex, secondIndex);
                        break;

                    case "..":
                        await CheckListExpression(validatorResults, firstIndex, secondIndex);
                        break;
                }
            }
        }

        private async Task ValidateDriveLetters(Match driveLetterMatch, List<ValidatorResult> validatorResults)
        {
            string separator = driveLetterMatch.Groups["separator"].Value;

            string firstDriveLetter = driveLetterMatch.Groups["first_string"].Value;

            if (!driveLetterMatch.Groups["second_string"].Success)
            {
                DriveItem? firstDriveItem = await driveService.GetDrive(firstDriveLetter);

                if (firstDriveItem == null)
                {
                    validatorResults.Add(new ValidatorResult()
                    {
                        Message = $">> Drive with filepath: {firstDriveLetter} does not exist!",
                        MessageKind = TerminalMessageKind.Error
                    });
                }
            }
            else
            {
                string secondDriveLetter = driveLetterMatch.Groups["second_string"].Value;

                switch (separator)
                {
                    case ",":
                        await CheckDriveLetters(validatorResults, firstDriveLetter, secondDriveLetter);
                        break;
                    case "..":
                        bool ok = await CheckDriveLetters(validatorResults, firstDriveLetter, secondDriveLetter);

                        if (!ok)
                        {
                            return;
                        }

                        int firstIndex = await driveService.GetDriveIndex(firstDriveLetter);
                        int secondIndex = await driveService.GetDriveIndex(secondDriveLetter);

                        await CheckListExpression(validatorResults, firstIndex, secondIndex);

                        break;
                }
            }
        }

        private static void ValidateNoFilePathInput(List<ValidatorResult> validatorResults, string operation, string option)
        {
            if (operation != "" && !AllowedOperations.Contains(operation))
            {
                validatorResults.Add(new ValidatorResult()
                {
                    Message = $">> Unknown operation: {operation}",
                    MessageKind = TerminalMessageKind.Error
                });
            }

            if (option != "" && !AllowedOptions.Contains(option))
            {
                validatorResults.Add(new ValidatorResult()
                {
                    Message = $">> Unknown option: {option}",
                    MessageKind = TerminalMessageKind.Error
                });
            }
        }

        private async Task CheckDriveIndexes(List<ValidatorResult> validatorResults, int firstIndex, int secondIndex)
        {
            DriveItem? firstDrive = await driveService.GetDrive(firstIndex);
            DriveItem? secondDrive = await driveService.GetDrive(secondIndex);

            if (firstDrive == null)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Drive with index {firstIndex} does not exist!",
                    MessageKind = TerminalMessageKind.Error
                });
            }

            if (secondDrive == null)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Drive with index {secondIndex} does not exist!",
                    MessageKind = TerminalMessageKind.Error
                });
            }
        }

        private async Task<bool> CheckDriveLetters(List<ValidatorResult> validatorResults, string firstDriveLetter, string secondDriveLetter)
        {
            DriveItem? firstDriveItem = await driveService.GetDrive(firstDriveLetter);
            DriveItem? secondDriveItem = await driveService.GetDrive(secondDriveLetter);

            if (firstDriveItem == null)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Drive with filepath: {firstDriveLetter.Replace("[", "").Replace("]", "")} does not exist!",
                    MessageKind = TerminalMessageKind.Error
                });
            }

            if (secondDriveItem == null)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Drive with filepath: {secondDriveLetter.Replace("[", "").Replace("]", "")} does not exist!",
                    MessageKind = TerminalMessageKind.Error
                });
            }

            return firstDriveItem != null && secondDriveItem != null;
        }

        private async Task CheckListExpression(List<ValidatorResult> validatorResults, int firstIndex, int secondIndex)
        {
            int driveCount = driveService.GetDriveCount();

            if (firstIndex > secondIndex)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Invalid index range: {firstIndex}..{secondIndex}!",
                    MessageKind = TerminalMessageKind.Error
                });

                validatorResults.Add(new ValidatorResult
                {
                    Message = ">> First index cannot be greater than second index!",
                    MessageKind = TerminalMessageKind.Warning
                });

                return;
            }

            if (firstIndex >= driveCount && secondIndex >= driveCount)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Invalid index range: {firstIndex}..{secondIndex}!",
                    MessageKind = TerminalMessageKind.Error
                });

                return;
            }

            if (firstIndex >= driveCount)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Invalid index: {firstIndex}!",
                    MessageKind = TerminalMessageKind.Error
                });

                return;
            }

            if (secondIndex >= driveCount)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> Invalid index: {secondIndex}!",
                    MessageKind = TerminalMessageKind.Error
                });

                return;
            }

            List<DriveItem> drives = await driveService.GetDrives(firstIndex, secondIndex);

            if (drives.Count == 0)
            {
                validatorResults.Add(new ValidatorResult
                {
                    Message = $">> There are no drives between indexes: {firstIndex} and {secondIndex}!",
                    MessageKind = TerminalMessageKind.Error
                });
            }
        }
    }
}
