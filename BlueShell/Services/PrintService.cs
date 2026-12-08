using BlueShell.Helpers;
using BlueShell.Services.Wrappers;
using BlueShell.Terminal.Abstractions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BlueShell.Services
{
    public sealed class PrintService : IPrintService
    {
        public void PrintMessage(TerminalCommandContext context, string message, TerminalMessageKind terminalMessageKind)
        {
            context.TerminalOutput.WriteLine();
            context.TerminalOutput.WriteLine(message, terminalMessageKind);
            context.TerminalOutput.WriteLine();
        }

        public void PrintTable(TerminalCommandContext context, string[] table, TerminalMessageKind terminalMessageKind)
        {
            foreach (string line in table)
            {
                context.TerminalOutput.WriteLine(line, terminalMessageKind);
            }
        }

        private static string[] GenerateTable(List<string> headers, List<List<string>> rows)
        {
            StringBuilder stringBuilder = new();

            const char vertical = '|';
            const string separator = "   ";

            int columnCount = headers.Count;

            int[] widths = new int[columnCount];

            for (int i = 0; i < columnCount; i++)
            {
                int headerWidth = headers[i].Length;
                int contentWidth = rows
                    .Select(r => r[i].Length)
                    .DefaultIfEmpty(0)
                    .Max();

                widths[i] = Math.Max(headerWidth, contentWidth);
            }

            int totalWidth =
                widths.Sum() +
                separator.Length * (columnCount - 1) +
                1 * 2;

            stringBuilder.AppendLine("+" + new string('-', totalWidth - 2) + "+");

            stringBuilder.Append(vertical);
            for (int i = 0; i < columnCount; i++)
            {
                stringBuilder.Append(headers[i].PadRight(widths[i]));
                if (i < columnCount - 1)
                {
                    stringBuilder.Append(separator);
                }
            }

            stringBuilder.Append(vertical);
            stringBuilder.AppendLine();

            stringBuilder.AppendLine("+" + new string('-', totalWidth - 2) + "+");

            foreach (var row in rows)
            {
                stringBuilder.Append(vertical);
                for (int i = 0; i < columnCount; i++)
                {
                    stringBuilder.Append(row[i].PadRight(widths[i]));
                    if (i < columnCount - 1)
                    {
                        stringBuilder.Append(separator);
                    }
                }

                stringBuilder.Append(vertical);
                stringBuilder.AppendLine();
            }

            stringBuilder.AppendLine("+" + new string('-', totalWidth - 2) + "+");

            return stringBuilder.ToString()
                .Replace("\r\n", "\n")
                .Split('\n');
        }

        public string[] PrintDrives(List<DriveItem> drives)
        {
            List<string> headers =
            [
                "Display Name",
                "Drive Root",
                "Drive Type",
                "Drive Format",
                "Total Size",
                "Used Space",
                "Free Space",
                "Used Percent"
            ];

            List<List<string>> rows =
            [
                .. drives.Select(d => new List<string>
                {
                    d.VolumeLabel,
                    d.RootPath,
                    d.DriveType,
                    d.DriveFormat,
                    SizeUtilities.ReturnSizeUnit(d.TotalBytes),
                    SizeUtilities.ReturnSizeUnit(d.UsedBytes),
                    SizeUtilities.ReturnSizeUnit(d.FreeBytes),
                    Math.Round(d.UsedPrecent).ToString(CultureInfo.InvariantCulture) + " %"
                })
            ];

            return GenerateTable(headers, rows);
        }

        public string[] PrintFolderContents(List<FileSystemItem>? folders)
        {
            List<string> headers =
            [
                "Item Name",
                "Item Size",
                "Item Type"
            ];

            List<List<string>> rows =
            [
                .. (folders ?? [])
                .Select(folder => new List<string>
                {
                    folder.ItemName ?? "",
                    (folder.ItemSize + " " + (folder.ItemSizeType ?? "")).Trim(),
                    folder.ItemType ?? ""
                })
            ];

            return GenerateTable(headers, rows);
        }
    }
}
