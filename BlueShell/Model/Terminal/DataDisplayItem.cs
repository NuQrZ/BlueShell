using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media.Imaging;
using System.IO;

namespace BlueShell.Model.Terminal
{
    public sealed partial class DataDisplayItem : ObservableObject
    {
        [ObservableProperty]
        public partial string? Color { get; set; }
        [ObservableProperty]
        public partial BitmapImage? ItemIcon { get; set; }
        public int ImageSize { get; set; }

        public string? ItemName { get; set; }
        public string? ItemType { get; set; }
        public string? ItemSizeType { get; set; }

        public string? DriveFilePath { get; set; }
        public double UsedSpace { get; set; }
        public double FreeSpace { get; set; }
        public double TotalSize { get; set; }
        public double? ItemSize { get; set; }
        public bool IsTakenSpaceVisible { get; set; }
        public bool IsSizeVisible { get; set; }

        public DirectoryInfo? DirectoryInfo { get; set; }
        public FileInfo? FileInfo { get; set; }
    }
}
