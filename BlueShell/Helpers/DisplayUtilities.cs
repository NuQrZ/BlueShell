using BlueShell.Model.Terminal;
using BlueShell.Services.Wrappers;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Threading.Tasks;

namespace BlueShell.Helpers
{
    public static class DisplayUtilities
    {
        public static DataDisplayHeader CreateDriveDisplayHeader()
        {
            return new DataDisplayHeader
            {
                FirstHeader = "Drive Name",
                SecondHeader = "Taken Space",
                ThirdHeader = "Type",
                FourthHeader = "",
            };
        }

        public static DataDisplayHeader CreateFileSystemHeader()
        {
            return new DataDisplayHeader()
            {
                FirstHeader = "Item Name",
                SecondHeader = "Item Size",
                ThirdHeader = "Item Type",
                FourthHeader = "",
            };
        }

        public static DataDisplayItem CreateDriveDisplayItem(DriveItem driveItem)
        {
            return new DataDisplayItem()
            {
                ItemName = driveItem.VolumeLabel,
                ItemType = driveItem.DriveType + " Drive",
                UsedSpace = (double)driveItem.UsedBytes / 1073741824,
                FreeSpace = (double)driveItem.FreeBytes / 1073741824,
                TotalSize = (double)driveItem.TotalBytes / 1073741824,
                DriveFilePath = driveItem.RootPath
            };
        }

        public static DataDisplayItem CreateFileSystemItem(FileSystemItem fileSystemItem)
        {
            return new DataDisplayItem()
            {
                ItemName = fileSystemItem.ItemName,
                ItemType = fileSystemItem.ItemType,
                ItemSizeType = fileSystemItem.ItemSizeType,
                ItemSize = fileSystemItem.ItemSize,
                DirectoryInfo = fileSystemItem.DirectoryInfo,
                FileInfo = fileSystemItem.FileInfo,
            };
        }

        public static async Task ConfigureDriveDisplayItem(DataDisplayItem dataDisplayItem)
        {
            string? filePath = dataDisplayItem.DriveFilePath;
            BitmapImage? itemIcon = await IconUtilities.GetItemIcon(filePath);

            dataDisplayItem.ItemIcon = itemIcon;
            dataDisplayItem.ImageSize = 40;
            dataDisplayItem.IsTakenSpaceVisible = true;
            dataDisplayItem.IsSizeVisible = false;

            double usedPercent = dataDisplayItem.UsedSpace / dataDisplayItem.TotalSize;

            dataDisplayItem.Color = usedPercent > 0.92 ? "Red" : "CornflowerBlue";
        }

        public static async Task ConfigureFileSystemDataItem(DataDisplayItem dataDisplayItem)
        {
            string? filePath = dataDisplayItem.DirectoryInfo != null
                ? dataDisplayItem.DirectoryInfo?.FullName
                : dataDisplayItem.FileInfo?.FullName;
            BitmapImage? itemIcon = await IconUtilities.GetItemIcon(filePath);

            dataDisplayItem.ItemIcon = itemIcon;
            dataDisplayItem.ImageSize = 40;
            dataDisplayItem.IsTakenSpaceVisible = false;
            dataDisplayItem.IsSizeVisible = true;
            dataDisplayItem.Color = "Transparent";
        }
    }
}
