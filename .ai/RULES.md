# AI Rules & Development Guidelines for ADB Manager

> [!IMPORTANT]
> **CORE GIT RULE**:
> **DO NOT AUTOMATICALLY EXECUTE `git commit` OR `git push` AFTER MAKING CODE CHANGES.**
> - ONLY run `git commit` or `git push` when explicitly instructed or commanded by the user.
> - After making code edits, running unit tests, and verifying local builds, present the results to the user and wait for explicit confirmation/command before committing or pushing.

---

## 🛠️ Development & Refactoring Workflow

### 1. Code Edits & Verification
- Use **.NET 8.0 SDK** CLI (`dotnet test`) to verify all 20 unit test cases pass cleanly.
- Build and publish local binaries via `dotnet publish` ensuring zero build warnings or broken contracts.
- Default window configuration: `1280x720` (Windowed, Centered) with responsive layout rules.

### 2. UI/UX Excellence Standards
- **Color Palette**: Maintain modern HSL-tailored Cyan-Blue gradient aesthetics (`#E0F2FE` $\rightarrow$ `#F0F9FF`).
- **Zero Layout Shift Policy**: Always render action buttons with fixed width bounds or `IsEnabled` state bindings to prevent UI jumps during interaction.
- **Visual Feedback**: Real-time Glassmorphic Modal Loading Overlay (`Panel.ZIndex="99"`) with indeterminate progress bar for long-running ADB operations.
- **i18n Localization**: Support seamless switching between **Vietnamese 🇻🇳** and **English 🇬🇧** using custom PNG flag icons (`vi_flag.png`, `en_flag.png`) and `BindingProxy` for `DataGridColumnHeader` bindings.

### 3. Git Version Control Policy
- **NO Automatic Commits**: Do NOT automatically execute `git commit` or `git push`.
- Present build/test status to the user first, and await explicit instructions to commit and push.

### 4. Pre-Commit Documentation Policy
- **CRITICAL RULE**: Before executing any `git commit`, ALWAYS update the project documentation (such as `README.md` or relevant markdown docs) to accurately reflect all new features, API changes, bug fixes, and UI/behavioral updates made during the session.
