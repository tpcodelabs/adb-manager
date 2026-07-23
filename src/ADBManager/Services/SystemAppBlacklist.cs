using System;
using System.Collections.Generic;

namespace ADBManager.Services
{
    public static class SystemAppBlacklist
    {
        private static readonly HashSet<string> ExactBlacklist = new(StringComparer.OrdinalIgnoreCase)
        {
            "android",
            "com.android.settings",
            "com.samsung.android.settings",
            "com.miui.securitycenter",
            "com.android.systemui",
            "com.miui.systemui",
            "com.samsung.android.incallui",
            "com.android.packageinstaller",
            "com.google.android.packageinstaller",
            "com.samsung.android.packageinstaller",
            "com.android.permissioncontroller",
            "com.google.android.permissioncontroller",
            "com.android.providers.settings",
            "com.android.providers.media",
            "com.android.providers.telephony",
            "com.android.providers.contacts",
            "com.android.keyguard",
            "com.android.phone",
            "com.android.server.telecom",
            "com.android.shell",
            "com.android.location.fused",
            "com.google.android.gms",
            "com.google.android.gsf",
            "com.android.vending",
            "com.google.android.gsf.login",
            "com.google.android.apps.nexuslauncher",
            "com.android.launcher3",
            "com.sec.android.app.launcher",
            "com.miui.home",
            "com.huawei.android.launcher",
            "com.oppo.launcher",
            "com.vivo.launcher",
            "com.oneplus.launcher"
        };

        private static readonly string[] SubstringBlacklist = new[]
        {
            "launcher",
            "systemui",
            "packageinstaller",
            "permissioncontroller",
            "providers.settings",
            "android.settings"
        };

        public static bool IsBlacklisted(string packageName, out string reason, ILocalizationService? loc = null)
        {
            if (string.IsNullOrWhiteSpace(packageName))
            {
                reason = loc != null ? loc["BlacklistInvalidName"] : "Tên package không hợp lệ";
                return true;
            }

            string pkgLower = packageName.Trim().ToLowerInvariant();

            if (ExactBlacklist.Contains(pkgLower))
            {
                reason = loc != null ? loc["BlacklistCoreSystemApp"] : "Ứng dụng hệ thống cốt lõi (Khóa bảo vệ để tránh hỏng thiết bị)";
                return true;
            }

            foreach (var sub in SubstringBlacklist)
            {
                if (pkgLower.Contains(sub))
                {
                    reason = loc != null 
                        ? loc.GetString("BlacklistKeywordMatch", sub)
                        : $"Gói quan trọng chứa từ khóa '{sub}' (Khóa bảo vệ hệ thống)";
                    return true;
                }
            }

            reason = string.Empty;
            return false;
        }
    }
}
