# ADB Manager - System Architecture & Technical Documentation

## 🏗️ Architecture Overview
**ADB Manager** is built on **.NET 8.0 WPF** following clean **MVVM Architecture** patterns.

```mermaid
graph TD
    App[App.xaml / App.xaml.cs] --> MainVm[MainViewModel]
    MainVm --> HeaderVm[HeaderView & SettingsViewModel]
    MainVm --> DeviceVm[DeviceListView & DeviceViewModel]
    MainVm --> AppMgrVm[AppManagerView & AppManagerViewModel]
    MainVm --> LogVm[LogView & LogViewModel]
    
    AppMgrVm --> AdbSvc[AdbService]
    DeviceVm --> AdbSvc
    HeaderVm --> AdbDet[AdbDetector]
    
    AdbSvc --> LocSvc[LocalizationService]
    MainVm --> LocSvc
```

---

## 🧩 Core Components & Services

### 1. `IAdbDetector` & `AdbDetector`
- Scans system environment variables (`ANDROID_HOME`, `ANDROID_SDK_ROOT`), common SDK paths, and system `PATH` for `adb.exe`.
- Verifies binary validity by executing `adb version`.

### 2. `IAdbService` & `AdbService`
- Encapsulates all ADB process executions using `ProcessStartInfo.ArgumentList` to guarantee command injection protection.
- Supports listing devices (`adb devices -l`), package listing (`adb shell pm list packages`), version code batch resolution (`adb shell pm list packages --show-versioncode`), package details (`adb shell dumpsys package`), user uninstall (`adb uninstall`), system uninstall (`pm uninstall --user 0`), system app restore (`cmd package install-existing`), and APK installation (`adb install -r`).

### 3. `ILocalizationService` & `LocalizationService`
- Manages dual-language strings (Vietnamese `vi` & English `en`).
- Emits `OnLanguageChanged` event on language toggle.
- Integrates with `BindingProxy` for WPF `DataGridColumnHeader` bindings.

### 4. `SystemAppBlacklist`
- Contains protected system packages (System UI, Settings, Launcher, Package Installer, Core Framework, Play Services) to prevent accidental soft-bricking of connected Android devices.

---

## 🎨 UI/UX Specifications
- **Dimensions**: Default window size `1280x720` (Centered), Min size `950x600`.
- **Title**: `ADB Manager - Android Debug Bridge Manager`.
- **Loading Overlay**: Glassmorphic modal overlay (`Panel.ZIndex="99"`) triggered by `IsLoading == true` with animated indeterminate progress bar and real-time status text.
- **Header Language Switcher**: Custom PNG flag icons (`vi_flag.png` & `en_flag.png`).
- **DataGrid Binding Proxy**: Uses `BindingProxy` (`Freezable`) to pass `DataContext` to `DataGridColumn` headers for reactive localization updates.
