using BlueShell.Services.Wrappers;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BlueShell.Services.System
{
    public sealed class SystemManagementService : ISystemManagementService
    {
        private static readonly Dictionary<string, long> SizeUnits = new()
        {
            { "B", 1 },
            { "KB", 1024 },
            { "MB", 1_048_576 },
            { "GB", 1_073_741_824 },
            { "TB", 1_099_511_627_776 },
            { "PB", 1_125_899_906_842_624 },
        };

        private static string GetSizeType(long fileSize)
        {
            foreach (var unit in SizeUnits.Reverse())
            {
                if (fileSize >= unit.Value)
                {
                    return unit.Key;
                }
            }

            return "B";
        }

        public string ClearFilePath(string filePath)
        {
            return filePath.Replace("\"", "");
        }

        public List<FileSystemItem> LoadFiles(string filePath)
        {
            List<FileSystemItem> files = [];

            DirectoryInfo directoryInfo = new(filePath);

            files.AddRange(directoryInfo.EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Select(file => new FileSystemItem
            {
                ItemName = file.Name,
                ItemType = $"{file.Extension} File",
                ItemSizeType = GetSizeType(file.Length),
                ItemSize = file.Length,
                FileInfo = file
            }));

            return files;
        }

        public List<FileSystemItem> LoadFolders(string filePath)
        {
            List<FileSystemItem> folders = [];

            DirectoryInfo directoryInfo = new(filePath);

            folders.AddRange(directoryInfo.EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = false })
            .Select(directory => new FileSystemItem
            {
                ItemName = directory.Name,
                ItemType = "Folder",
                ItemSizeType = "",
                ItemSize = null,
                DirectoryInfo = directory
            }));

            return folders;
        }
    }
}
