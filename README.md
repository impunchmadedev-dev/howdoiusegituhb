# Ctrl+Alt+T Launcher

`HotkeyLauncher.exe` is a .NET 10 tray app for Windows x64. In your signed-in desktop session, **Ctrl+Alt+T** starts the executable configured in `Program.cs`. Holding the shortcut down triggers it once. Right-click the tray icon and choose **Exit** to release the shortcut. The launcher and its target both run from files on disk.

## Set the target and build

1. Keep `Program.cs` and `HotkeyLauncher.csproj` together in the same directory.
2. Edit `TargetPath` near the top of `Program.cs`. The supplied executable opens Notepad via `%SystemRoot%\System32\notepad.exe`. To use your own application, set the value to its full executable path. Paths with spaces work inside the C# string.

   ```csharp
   private const string TargetPath = @"C:\Apps\MyTool\MyTool.exe";
   ```

3. Install the x64 .NET 10 SDK for Windows, open PowerShell in the project directory, and run the commands below. The published executable includes the .NET Desktop Runtime. [Download the .NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [Microsoft single-file documentation](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview)

   ```powershell
   dotnet --version
   dotnet publish .\HotkeyLauncher.csproj -c Release -r win-x64 --self-contained true `
     -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
     -p:EnableCompressionInSingleFile=true -warnaserror -o ..\HotkeyLauncher-publish
   ```

4. Run the command below, confirm the tray icon appears, and press **Ctrl+Alt+T**. Check the tray overflow if you do not see the icon. The application starts with its executable's folder as the working directory and with your user account's permissions. The target must already be installed at the compiled path on each machine.

   ```powershell
   Start-Process -FilePath '..\HotkeyLauncher-publish\HotkeyLauncher.exe'
   ```

## Host the executable on GitHub Releases

1. Open a repository where you can create releases. Select **Releases** → **Draft a new release**.
2. Choose or create a version tag such as `v1.0.0`. In the release notes, state that the build targets Windows x64 and list the exact executable path it expects.
3. Attach `HotkeyLauncher.exe` from the publish folder as a release asset. Optionally include its SHA-256 digest in the release notes. Run this command from the project directory to obtain the digest.

   ```powershell
   Get-FileHash -Algorithm SHA256 -LiteralPath '..\HotkeyLauncher-publish\HotkeyLauncher.exe'
   ```

4. Choose **Publish release**. Recipients open the release, download `HotkeyLauncher.exe` from **Assets**, and save it in a stable local folder, for example `%LOCALAPPDATA%\HotkeyLauncher`. If you provided a digest, recipients can run `Get-FileHash -Algorithm SHA256` against their saved executable and compare it with the release notes before running it. [GitHub release instructions](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)

## Start the launcher at Windows sign-in

1. Save `HotkeyLauncher.exe` somewhere you intend to keep it. Start it once and verify the shortcut, then choose **Exit** from its tray menu.
2. Press **Win+R**, enter `shell:startup`, and press **Enter**. This opens the Startup folder for your Windows account.
3. Right-click an empty area and choose **New** → **Shortcut**. Select **Browse**, choose the saved `HotkeyLauncher.exe`, and name the shortcut `HotkeyLauncher`.
4. Sign out and back in. Check for the tray icon and press **Ctrl+Alt+T**. Windows starts the launcher at sign-in so it can register the shortcut in your desktop session. The target application starts when you press the shortcut.
5. To stop starting it automatically, remove the `HotkeyLauncher` shortcut from `shell:startup`. To stop the current instance too, choose **Exit** from the tray menu. [Microsoft Startup folder instructions](https://support.microsoft.com/en-us/windows/experience/startup-boot/configure-startup-applications-in-windows)

## Troubleshooting

- **Ctrl+Alt+T is already assigned.** Close the other launcher instance or release the shortcut in the application using it, then start the launcher again. [Windows hotkey registration](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey)
- **The target fails to open.** Check the launcher's tray notification for the Windows error. Verify the file exists at `TargetPath` and runs when opened directly from File Explorer. If the path changed, update it in `Program.cs`, republish, and replace the saved launcher after exiting it.
- **The launcher is absent after sign-in.** Open `shell:startup` and double-click the shortcut. If Windows cannot resolve it, update the shortcut to point to the current location of `HotkeyLauncher.exe`.

## Verification

The supplied executable published successfully using .NET SDK 10.0.405 with warnings treated as errors. A Windows 11 x64 runtime check confirmed that the launcher reserved Ctrl+Alt+T, opened Notepad when the shortcut was sent, and released the shortcut on clean exit. GitHub publication and Windows sign-in startup were not performed.
