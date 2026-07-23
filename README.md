# ADB Manager - Android Debug Bridge Manager

[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/Platform-WPF-0078D4?logo=windows)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![Language](https://img.shields.io/badge/i18n-Tiếng%20Việt%20%7C%20English-0EA5E9)](#-tiếng-việt)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

**ADB Manager** là ứng dụng Windows desktop hiện đại, an toàn và trực quan dùng để quản lý Android Debug Bridge (ADB), được xây dựng trên nền tảng **.NET 8 + WPF** theo mô hình MVVM.

**ADB Manager** is a modern, secure, and intuitive Windows desktop application for managing the Android Debug Bridge (ADB), built with **.NET 8 + WPF** following the MVVM architecture.

---

📌 **Chuyển sang ngôn ngữ / Jump to Language:**
- [🇻🇳 Tiếng Việt](#-tiếng-việt)
- [🇬🇧 English](#-english)

---

### 📸 Hình ảnh giao diện / Screenshots

| Giao diện chính (Main Dashboard) | Kết nối Wi-Fi (Wi-Fi mDNS Scanner) | Thông tin thiết bị (Device Info) |
| :---: | :---: | :---: |
| ![ADB Manager Home](docs/screenshots/home.png) | ![Wi-Fi Discovery](docs/screenshots/wifi.png) | ![Device Info](docs/screenshots/device_info.png) |

---

## 🇻🇳 Tiếng Việt

### 🌟 Tính năng nổi bật

- 🔍 **Tự động phát hiện `adb.exe`**: Tự động tìm kiếm theo thứ tự ưu tiên (Đường dẫn đã lưu $\rightarrow$ `ANDROID_HOME`/`ANDROID_SDK_ROOT` $\rightarrow$ Thư mục SDK mặc định $\rightarrow$ Lệnh system `where adb`).
- 🛡️ **Xác minh ADB an toàn**: Kiểm tra `adb version` trước khi ghi nhận đường dẫn.
- 📶 **Kết nối ADB qua Wi-Fi & mDNS**:
  - Auto-discover thiết bị Android trong mạng LAN qua mDNS (`_adb-tls-connect._tcp`, `_adb-tls-pairing._tcp`, `_adb._tcp`).
  - Hỗ trợ ghép nối 6 chữ số (Pairing Code) trực tiếp trong giao diện dialog.
  - Tự động lưu **Lịch sử IP** gần nhất (lên tới 15 IP) với ComboBox gõ & chọn linh hoạt.
- 📁 **Trình duyệt Tệp tin (File Explorer)**: Duyệt cây thư mục Android, nhấp chuột phải để **Lưu tệp về PC/Laptop** (`adb pull`).
- 📱 **Quản lý thiết bị**: Hiển thị danh sách thiết bị kết nối, serial, model và trạng thái (`Đã kết nối`, `Chưa xác thực`, `Ngoại tuyến`). Tự động hiển thị hướng dẫn khi thiết bị rơi vào trạng thái `unauthorized`.
- 📦 **Quản lý & Tìm kiếm ứng dụng**:
  - Tìm kiếm ứng dụng theo tên package tức thì.
  - Phân loại bộ lọc gọn gàng: **Tất cả ứng dụng**, **Ứng dụng người dùng**, **Ứng dụng hệ thống**.
  - Hiển thị chi tiết Tên package, loại app (`User`/`System`), phiên bản (`versionName`, `versionCode`), và đường dẫn file APK (`pm path`).
  - **Khóa ứng dụng hệ thống (System Apps)**: Tự động vô hiệu hóa checkbox và tùy chọn gỡ đối với ứng dụng hệ thống để bảo vệ an toàn.
- 📦 **Cài đặt file APK**: Chọn file `.apk` từ máy tính để cài đặt trực tiếp vào thiết bị (`adb install -r`).
- ⚠️ **Gỡ ứng dụng an toàn (Safe Uninstall)**:
  - *Ứng dụng người dùng*: Hộp thoại xác nhận hoặc chuột phải trước khi chạy `adb uninstall`.
  - *Khóa ứng dụng cốt lõi (Blacklist)*: Tự động khóa nút gỡ đối với các gói thiết yếu (SystemUI, Settings, Launcher, Package Installer, Core Framework, Google Play Services...) để tránh làm hỏng thiết bị.
  - *Khôi phục ứng dụng hệ thống*: Cung cấp nút khôi phục (`cmd package install-existing`) cho các ứng dụng hệ thống đã gỡ.
- 🌐 **Hỗ trợ Đa ngôn ngữ (i18n)**: Chuyển đổi linh hoạt giữa **Tiếng Việt 🇻🇳** và **English 🇬🇧** với icon lá cờ PNG tùy chỉnh (`vi_flag.png`, `en_flag.png`), tự động lưu cấu hình người dùng.
- 🎨 **Giao diện Gradient Xanh Mềm Mại**: Tone màu Cyan-Blue sáng dịu, hiện đại (`#E0F2FE` $\rightarrow$ `#F0F9FF`), cố định khung layout không bị nhảy hay lệch khi thao tác.
- 📋 **Nhật ký thời gian thực (Logs)**: Ghi lại mốc thời gian, lệnh ADB chi tiết, `stdout`, `stderr` và `exit code`.

---

### 📖 Hướng dẫn sử dụng

#### 1. Cấu hình ADB
- Khi khởi chạy, ứng dụng tự động tìm kiếm `adb.exe`.
- Nếu tìm thấy, biểu tượng trạng thái hiển thị **ADB sẵn sàng** (màu xanh).
- Nếu không tìm thấy, bạn có thể nhấn **Chọn adb.exe** để chọn file thủ công hoặc nhấn **Tìm lại tự động**.

#### 2. Kết nối thiết bị
- **Kết nối USB**: Cắm cáp USB, bật **USB Debugging** trên điện thoại và nhấn **Tải lại**.
- **Kết nối Wi-Fi**: Nhập `IP:port` vào ô kết nối (vd: `192.168.1.25:5555`) và nhấn **Kết nối**.

#### 3. Gỡ & Khôi phục ứng dụng
- **Gỡ app người dùng**: Chọn package $\rightarrow$ Chọn **Gỡ ứng dụng** $\rightarrow$ Xác nhận.
- **Gỡ app hệ thống**: Chọn package hệ thống $\rightarrow$ Đọc cảnh báo $\rightarrow$ Tích **"Tôi hiểu rủi ro khi gỡ ứng dụng hệ thống này"** $\rightarrow$ Nhấn **Gỡ ứng dụng**.
- **Gỡ nhiều app cùng lúc**: Tích chọn các ô CheckBox $\rightarrow$ Nhấn **Gỡ ứng dụng đã chọn (N)**.
- **Khôi phục app hệ thống**: Chọn app hệ thống bị ẩn/gỡ $\rightarrow$ Nhấn **Khôi phục**.

---

### 🔒 Danh sách bảo vệ cốt lõi (Blacklist)

Các gói ứng dụng sau bị **khóa hoàn toàn tính năng gỡ** để bảo vệ thiết bị:
- **System UI**: `com.android.systemui`, `com.samsung.android.incallui`, `com.miui.systemui`, ...
- **Cài đặt**: `com.android.settings`, `com.samsung.android.settings`, `com.miui.securitycenter`, ...
- **Màn hình chính (Launcher)**: `com.google.android.apps.nexuslauncher`, `com.android.launcher3`, `com.sec.android.app.launcher`, `com.miui.home`, ...
- **Trình cài đặt gói & Quyền**: `com.android.packageinstaller`, `com.google.android.packageinstaller`, `com.android.permissioncontroller`, ...
- **Cốt lõi Android & Play Services**: `android`, `com.android.providers.settings`, `com.google.android.gms`, `com.android.vending`, ...

---

## 🇬🇧 English

### 🌟 Key Features

- 🔍 **Auto-Detect `adb.exe`**: Automatically scans for ADB binary in order of priority (Saved Path $\rightarrow$ `ANDROID_HOME`/`ANDROID_SDK_ROOT` $\rightarrow$ Default SDK installation paths $\rightarrow$ System PATH command `where adb`).
- 🛡️ **ADB Verification**: Verifies `adb version` output before registering the path.
- 📶 **Connect via Wi-Fi IP:port**: Wirelessly connect and disconnect Android devices over Wi-Fi (e.g., `192.168.1.25:5555`).
- 📱 **Device Management**: Lists connected devices, serial numbers, models, and status (`Connected`, `Unauthorized`, `Offline`). Automatically displays authorization banners when USB Debugging requires approval.
- 📦 **Package Management & Search**:
  - Real-time search filter by package name.
  - Category filters: **All Applications**, **User Applications**, **System Applications**.
  - Package details inspector showing Package Name, Type (`User`/`System`), Version (`versionName`, `versionCode`), and APK path (`pm path`).
- 📦 **APK Installation**: Select `.apk` files from PC and install directly to target device (`adb install -r`).
- ⚠️ **Safe Uninstallation**:
  - *User Applications*: Confirmation dialog before executing `adb uninstall`.
  - *System Applications*: Safely uninstalls for user 0 (`pm uninstall --user 0`), requiring safety warning acknowledgement and checkbox verification.
  - *Core System Protection (Blacklist)*: Automatically disables uninstall action for critical packages (SystemUI, Settings, Launcher, Package Installer, Core Framework, Google Play Services...) to prevent soft-bricking.
  - *System App Restore*: One-click restore (`cmd package install-existing`) for previously removed system packages.
- 🌐 **Multi-Language Support (i18n)**: Seamlessly toggle between **Vietnamese 🇻🇳** and **English 🇬🇧** with custom PNG flag icons (`vi_flag.png`, `en_flag.png`), preserving language preferences across sessions.
- 🎨 **Soft Cyan-Blue Gradient Theme**: Airy, modern HSL-tailored palette (`#E0F2FE` $\rightarrow$ `#F0F9FF`) with zero layout shifts during interactions.
- 📋 **Real-Time Command Logs**: Timestamps, full ADB commands, `stdout`, `stderr`, and `exit code` logging.

---

### 📖 Usage Guide

#### 1. ADB Configuration
- Upon launch, ADB Manager automatically scans for `adb.exe`.
- When found, the status indicator displays **ADB Ready** (Green).
- If not detected, click **Select adb.exe** to specify your custom binary location or click **Auto-Detect**.

#### 2. Connecting Devices
- **USB Connection**: Connect your phone via USB cable, enable **USB Debugging**, and click **Refresh**.
- **Wi-Fi Connection**: Enter `IP:port` (e.g. `192.168.1.25:5555`) into the connection box and click **Connect**.

#### 3. Application Uninstall & Restore
- **User Apps**: Select package $\rightarrow$ Click **Uninstall Package** $\rightarrow$ Confirm prompt.
- **System Apps**: Select system package $\rightarrow$ Read safety warning $\rightarrow$ Check **"I understand the risks"** $\rightarrow$ Click **Uninstall**.
- **Batch Uninstall**: Check multiple app checkboxes $\rightarrow$ Click **Uninstall Selected (N)**.
- **Restore System App**: Select hidden/removed system app $\rightarrow$ Click **Restore App**.

---

## 🛠️ Building & Running from Source

### Prerequisites
- Windows 10 / 11
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or higher

### Build & Run
```powershell
# Clone repository
git clone https://github.com/tpcodelabs/adb-manager.git
cd adb-manager

# Run Unit Tests (27/27 Test Cases)
dotnet test

# Build and Run Application (Window size: 1280x720)
dotnet run --project src/ADBManager/ADBManager.csproj

# Publish Executable
dotnet publish src/ADBManager/ADBManager.csproj -c Release -o publish
```

---

## 🏛️ Architecture & Clean Code

- **MVVM Architecture**: Strict separation of concerns between `Views`, `ViewModels`, `Models`, and `Services`.
- **Command Injection Security**: All ADB commands execute via `ProcessStartInfo.ArgumentList` to guarantee safety against command injection vulnerabilities.
- **Async I/O Non-Blocking**: Async/await throughout the entire execution pipeline, ensuring smooth 60fps UI responsiveness.

---

## 📄 License

Distributed under the **MIT License**. See `LICENSE` for more information.

Developed with ❤️ by **tpcodelabs**.
