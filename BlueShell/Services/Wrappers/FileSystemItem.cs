using System.IO;

namespace BlueShell.Services.Wrappers
{
    public class FileSystemItem
    {
        public string? ItemName { get; init; }
        public string? ItemType { get; init; }
        public string? ItemSizeType { get; init; }
        public double? ItemSize { get; init; }
        public int? SubFolders { get; init; }
        public DriveInfo? DriveInfo { get; init; }
        public DirectoryInfo? DirectoryInfo { get; init; } = null;
        public FileInfo? FileInfo { get; init; } = null;
    }
}
