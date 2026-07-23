using System.Threading.Tasks;

namespace ADBManager.Services
{
    public interface IAdbDetector
    {
        Task<string?> DetectAdbPathAsync(string? savedPath = null);
        Task<bool> ValidateAdbPathAsync(string adbPath);
    }
}
