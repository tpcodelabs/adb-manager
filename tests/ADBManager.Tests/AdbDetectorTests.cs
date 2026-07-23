using System.IO;
using System.Threading.Tasks;
using ADBManager.Services;
using Xunit;

namespace ADBManager.Tests
{
    public class AdbDetectorTests
    {
        [Fact]
        public async Task ValidateAdbPathAsync_InvalidPath_ReturnsFalse()
        {
            // Arrange
            var detector = new AdbDetector();
            string nonExistentPath = Path.Combine(Path.GetTempPath(), "non_existent_adb.exe");

            // Act
            bool result = await detector.ValidateAdbPathAsync(nonExistentPath);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task ValidateAdbPathAsync_EmptyPath_ReturnsFalse()
        {
            // Arrange
            var detector = new AdbDetector();

            // Act
            bool result = await detector.ValidateAdbPathAsync(string.Empty);

            // Assert
            Assert.False(result);
        }
    }
}
