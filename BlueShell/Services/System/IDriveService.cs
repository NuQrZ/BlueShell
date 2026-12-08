using BlueShell.Services.Wrappers;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BlueShell.Services.System
{
    public interface IDriveService
    {
        int GetDriveCount();
        bool IsDrivePath(string filePath);
        List<string> GetDriveNames();
        Task<int> GetDriveIndex(string filePath);
        Task<List<DriveItem>> GetDrives();
        Task<List<DriveItem>> GetDrives(int firstIndex, int lastIndex);
        Task<DriveItem?> GetDrive(string filePath);
        Task<DriveItem?> GetDrive(int index);
    }
}
