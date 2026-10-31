using BlueShell.Services.Wrappers;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace BlueShell.Services.System
{
    public interface ISystemManagementService
    {
        string CleanFilePath(string filePath);
        Task<List<FileSystemItem>> LoadFiles(string filePath, CancellationToken cancellationToken);
        Task<List<FileSystemItem>> LoadFolders(string filePath, CancellationToken cancellationToken);
    }
}
