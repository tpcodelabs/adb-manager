using System.Threading.Tasks;
using ADBManager.Models;

namespace ADBManager.Services
{
    public interface ISettingsService
    {
        AppSettings LoadSettings();
        Task SaveSettingsAsync(AppSettings settings);
        Task AddIpHistoryAsync(string ipPort);
    }
}
