using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace ADBManager.Services
{
    public class AdbDetector : IAdbDetector
    {
        public async Task<string?> DetectAdbPathAsync(string? savedPath = null)
        {
            // 1. Saved path from previous selection
            if (!string.IsNullOrWhiteSpace(savedPath) && File.Exists(savedPath))
            {
                if (await ValidateAdbPathAsync(savedPath))
                {
                    return savedPath;
                }
            }

            // 2. ANDROID_HOME and ANDROID_SDK_ROOT
            var envVars = new[] { "ANDROID_HOME", "ANDROID_SDK_ROOT" };
            foreach (var envVar in envVars)
            {
                string? envPath = Environment.GetEnvironmentVariable(envVar);
                if (!string.IsNullOrWhiteSpace(envPath))
                {
                    string candidate = Path.Combine(envPath, "platform-tools", "adb.exe");
                    if (File.Exists(candidate) && await ValidateAdbPathAsync(candidate))
                    {
                        return candidate;
                    }
                }
            }

            // 3. Popular locations
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            var popularCandidates = new List<string>
            {
                Path.Combine(localAppData, "Android", "Sdk", "platform-tools", "adb.exe"),
                Path.Combine(programFiles, "Android", "platform-tools", "adb.exe"),
                Path.Combine(programFiles, "Android", "Android Studio", "platform-tools", "adb.exe"),
                Path.Combine(programFilesX86, "Android", "platform-tools", "adb.exe")
            };

            foreach (var candidate in popularCandidates)
            {
                if (File.Exists(candidate) && await ValidateAdbPathAsync(candidate))
                {
                    return candidate;
                }
            }

            // 4. `where adb`
            string? whereAdb = await FindFromWhereCommandAsync();
            if (!string.IsNullOrWhiteSpace(whereAdb) && File.Exists(whereAdb))
            {
                if (await ValidateAdbPathAsync(whereAdb))
                {
                    return whereAdb;
                }
            }

            return null;
        }

        public async Task<bool> ValidateAdbPathAsync(string adbPath)
        {
            if (string.IsNullOrWhiteSpace(adbPath) || !File.Exists(adbPath))
            {
                return false;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = adbPath,
                    Arguments = "version",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = psi };
                process.Start();

                string stdout = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();

                return process.ExitCode == 0 && (stdout.Contains("Android Debug Bridge") || stdout.Contains("version"));
            }
            catch
            {
                return false;
            }
        }

        private static async Task<string?> FindFromWhereCommandAsync()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "where",
                    Arguments = "adb",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = psi };
                process.Start();

                string stdout = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(stdout))
                {
                    string[] lines = stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        string trimmed = line.Trim();
                        if (File.Exists(trimmed))
                        {
                            return trimmed;
                        }
                    }
                }
            }
            catch
            {
                // Ignore failure
            }

            return null;
        }
    }
}
