using ADBManager.Services;
using Xunit;

namespace ADBManager.Tests
{
    public class BlacklistTests
    {
        [Theory]
        [InlineData("com.android.settings")]
        [InlineData("com.android.systemui")]
        [InlineData("com.google.android.gms")]
        [InlineData("com.android.packageinstaller")]
        [InlineData("com.google.android.apps.nexuslauncher")]
        [InlineData("com.sec.android.app.launcher")]
        [InlineData("android")]
        public void IsBlacklisted_CorePackages_ShouldBeProtected(string packageName)
        {
            // Act
            bool isBlacklisted = SystemAppBlacklist.IsBlacklisted(packageName, out string reason);

            // Assert
            Assert.True(isBlacklisted);
            Assert.False(string.IsNullOrWhiteSpace(reason));
        }

        [Theory]
        [InlineData("com.spotify.music")]
        [InlineData("com.facebook.katana")]
        [InlineData("com.zalo.chat")]
        [InlineData("org.videolan.vlc")]
        public void IsBlacklisted_UserApps_ShouldNotBeBlacklisted(string packageName)
        {
            // Act
            bool isBlacklisted = SystemAppBlacklist.IsBlacklisted(packageName, out string reason);

            // Assert
            Assert.False(isBlacklisted);
            Assert.True(string.IsNullOrWhiteSpace(reason));
        }
    }
}
