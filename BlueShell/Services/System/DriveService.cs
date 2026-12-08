using BlueShell.Services.Wrappers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;

namespace BlueShell.Services.System
{
    public sealed class DriveService : IDriveService
    {
        private static async Task<string> GetVolumeLabel(string rootFilePath)
        {
            StorageFolder drive = await StorageFolder.GetFolderFromPathAsync(rootFilePath);

            return drive.DisplayName;
        }

        public int GetDriveCount()
        {
            return DriveInfo.GetDrives().Length;
        }

        public bool IsDrivePath(string filePath)
        {
            DriveInfo[] drives = DriveInfo.GetDrives();

            filePath = filePath.Replace("\"", "");

            return drives.Select(driveInfo => driveInfo.RootDirectory.FullName).Any(rootPath => filePath == rootPath);
        }

        public List<string> GetDriveNames()
        {
            DriveInfo[] drives = DriveInfo.GetDrives();

            List<string> driveLetters =
            [
                .. from driveInfo in drives where driveInfo.IsReady select driveInfo.RootDirectory.FullName
            ];

            return driveLetters;
        }

        public async Task<int> GetDriveIndex(string filePath)
        {
            DriveItem? driveItem = await GetDrive(filePath);

            List<DriveItem> drives = await GetDrives();
            return drives.IndexOf(driveItem!);
        }

        public async Task<List<DriveItem>> GetDrives()
        {
            DriveInfo[] drives = DriveInfo.GetDrives();
            List<DriveItem> driveItems = [];

            foreach (DriveInfo driveInfo in drives)
            {
                if (!driveInfo.IsReady)
                {
                    continue;
                }

                long totalBytes = driveInfo.TotalSize;
                long freeBytes = driveInfo.TotalFreeSpace;
                long usedBytes = totalBytes - freeBytes;

                double usedPercent = totalBytes > 0
                    ? ((double)usedBytes / totalBytes) * 100
                    : 0;

                bool isSystemDrive = string.Equals(
                        driveInfo.Name,
                        Environment.GetFolderPath(Environment.SpecialFolder.Windows)[..3],
                        StringComparison.OrdinalIgnoreCase);

                DriveItem driveItem = new()
                {
                    RootPath = driveInfo.RootDirectory.FullName,
                    VolumeLabel = await GetVolumeLabel(driveInfo.RootDirectory.FullName),
                    DriveType = driveInfo.DriveType.ToString(),
                    DriveFormat = driveInfo.DriveFormat,
                    TotalBytes = totalBytes,
                    FreeBytes = freeBytes,
                    UsedBytes = usedBytes,
                    UsedPrecent = usedPercent,
                    IsReady = driveInfo.IsReady,
                    IsSystemDrive = isSystemDrive
                };

                driveItems.Add(driveItem);
            }

            return driveItems;
        }

        public async Task<List<DriveItem>> GetDrives(int firstIndex, int lastIndex)
        {
            List<DriveItem> driveItems = await GetDrives();
            return [.. driveItems.GetRange(firstIndex, lastIndex - firstIndex + 1)];
        }

        public async Task<DriveItem?> GetDrive(string filePath)
        {
            List<DriveItem> driveItems = await GetDrives();

            foreach (DriveItem driveItem in driveItems)
            {
                if (!driveItem.IsReady)
                {
                    return null;
                }

                if (driveItem.RootPath == filePath)
                {
                    return driveItem;
                }
            }

            return null;
        }

        public async Task<DriveItem?> GetDrive(int index)
        {
            List<DriveItem> driveItems = await GetDrives();

            for (int i = 0; i < driveItems.Count; i++)
            {
                DriveItem driveItem = driveItems[i];

                if (!driveItem.IsReady)
                {
                    return null;
                }

                if (i == index)
                {
                    return driveItem;
                }
            }

            return null;
        }
    }
}
