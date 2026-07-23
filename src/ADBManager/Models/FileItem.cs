using System;

namespace ADBManager.Models
{
    public class FileItem
    {
        public string Name { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public bool IsDirectory { get; set; }
        public long SizeBytes { get; set; }
        public string Permissions { get; set; } = string.Empty;
        public string DateModified { get; set; } = string.Empty;

        public string DisplaySize => IsDirectory ? "--" : DeviceInfoData.FormatBytes(SizeBytes);

        public string Icon
        {
            get
            {
                if (IsDirectory) return "📁";
                string ext = System.IO.Path.GetExtension(Name).ToLowerInvariant();
                return ext switch
                {
                    ".apk" => "📦",
                    ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" => "🖼️",
                    ".mp4" or ".mkv" or ".avi" or ".mov" or ".webm" => "🎬",
                    ".mp3" or ".flac" or ".wav" or ".ogg" or ".m4a" => "🎵",
                    ".txt" or ".pdf" or ".doc" or ".docx" or ".log" or ".json" or ".xml" => "📄",
                    ".zip" or ".tar" or ".gz" or ".7z" or ".rar" => "🗜️",
                    ".sh" or ".prop" or ".conf" or ".cfg" => "⚙️",
                    _ => "📄"
                };
            }
        }
    }
}
