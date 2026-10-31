using BlueShell.Services.Wrappers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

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


        public string CleanFilePath(string filePath)
        {
            return filePath.Replace("\"", "");
        }

        public Task<List<FileSystemItem>> LoadFolders(string filePath, CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                List<FileSystemItem> folders = [];

                string cleanedPath = CleanFilePath(filePath);
                DirectoryInfo directoryInfo = new(cleanedPath);
                EnumerationOptions enumerationOptions = new()
                {
                    IgnoreInaccessible = false
                };

                foreach (DirectoryInfo directory in directoryInfo.EnumerateDirectories("*", enumerationOptions))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    FileSystemItem fileSystemItem = new()
                    {
                        ItemName = directory.Name,
                        ItemType = "Folder",
                        ItemSizeType = "",
                        ItemSize = null,
                        DirectoryInfo = directory,
                        SubFolders = 0
                    };

                    folders.Add(fileSystemItem);
                }

                return folders;
            }, cancellationToken);
        }

        public Task<List<FileSystemItem>> LoadFiles(string filePath, CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                List<FileSystemItem> files = [];

                string cleanedPath = CleanFilePath(filePath);
                DirectoryInfo directoryInfo = new(cleanedPath);
                EnumerationOptions enumerationOptions = new()
                {
                    IgnoreInaccessible = false
                };
                foreach (FileInfo file in directoryInfo.EnumerateFiles("*", enumerationOptions))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    FileSystemItem fileSystemItem = new()
                    {
                        ItemName = file.Name,
                        ItemType = $"{file.Extension} File",
                        ItemSizeType = GetSizeType(file.Length),
                        ItemSize = file.Length,
                        FileInfo = file
                    };

                    files.Add(fileSystemItem);
                }

                return files;
            }, cancellationToken);
        }
    }
}
