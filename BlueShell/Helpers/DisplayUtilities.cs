using BlueShell.Model.Terminal;
using BlueShell.Services.Wrappers;
using Microsoft.UI.Xaml;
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
                NameHeader = "Drive Name",
                SizeHeader = "Taken Space",
                TypeHeader = "Type",
                SubFoldersHeader = "",
                NameMargin = new Thickness(110, 10, 0, 10),
                SizeMargin = new Thickness(255, 10, 0, 10),
                TypeMargin = new Thickness(200, 10, 0, 10),
                SubFoldersMargin = new Thickness(0, 0, 0, 0)
            };
        }

        public static DataDisplayHeader CreateFileSystemHeader()
        {
            return new DataDisplayHeader()
            {
                NameHeader = "Item Name",
                TypeHeader = "Item type",
                SizeHeader = "Item Size",
                SubFoldersHeader = "Subfolders",
                NameMargin = new Thickness(110, 10, 0, 10),
                SizeMargin = new Thickness(355, 10, 0, 10),
                TypeMargin = new Thickness(85, 10, 0, 10),
                SubFoldersMargin = new Thickness(200, 10, 0, 10)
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
            dataDisplayItem.TextPadding = new Thickness(50, 0, 0, 0);
            dataDisplayItem.ImageMargin = new Thickness(0, 10, 0, 5);
            dataDisplayItem.ProgressMargin = new Thickness(400, 0, 0, 0);
            dataDisplayItem.ItemTypeMargin = new Thickness(710, 0, 0, 0);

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
            dataDisplayItem.TextPadding = new Thickness(50, 0, 0, 0);
            dataDisplayItem.ImageMargin = new Thickness(0, 10, 0, 5);
            dataDisplayItem.ProgressMargin = new Thickness(400, 0, 0, 0);
            dataDisplayItem.ItemTypeMargin = new Thickness(680, 0, 0, 0);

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
