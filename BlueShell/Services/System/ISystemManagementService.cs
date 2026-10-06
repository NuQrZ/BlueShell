using BlueShell.Services.Wrappers;
using System.Collections.Generic;

namespace BlueShell.Services.System
{
    public interface ISystemManagementService
    {
        string ClearFilePath(string filePath);
        List<FileSystemItem> LoadFiles(string filePath);
        List<FileSystemItem> LoadFolders(string filePath);
    }
}
