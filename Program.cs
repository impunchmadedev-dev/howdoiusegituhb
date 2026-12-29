using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HotkeyLauncher;

internal static class Program
{
    private const string TargetPath = @"%SystemRoot%\System32\notepad.exe";
    private const string AppName = "Ctrl+Alt+T Launcher";

    [STAThread]
    private static int Main()
    {
        ApplicationConfiguration.Initialize();

        string target = Environment.ExpandEnvironmentVariables(TargetPath);
        if (!Path.IsPathFullyQualified(target) ||
            !Path.GetExtension(target).Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("TargetPath must resolve to an absolute path to an .exe file.",
                AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        using var menu = new ContextMenuStrip();
        menu.Items.Add("Exit", null, (_, _) => Application.ExitThread());
        using var tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = AppName,
            ContextMenuStrip = menu
        };

        try
        {
            using var window = new HotkeyWindow(() => LaunchTarget(target, tray));
            tray.Visible = true;
            Application.Run();
            return 0;
        }
        catch (Win32Exception error)
        {
            MessageBox.Show(error.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static void LaunchTarget(string target, NotifyIcon tray)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo
            {
                FileName = target,
                WorkingDirectory = Path.GetDirectoryName(target)!,
                UseShellExecute = false
            });
        }
        catch (Win32Exception error)
        {
            tray.ShowBalloonTip(5000, AppName,
                $"Could not launch {target}\n{error.Message} (Windows error {error.NativeErrorCode}).",
                ToolTipIcon.Error);
        }
    }

    private sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int HotkeyId = 1;
        private const int WmHotkey = 0x0312;
        private const uint ModAlt = 0x0001;
        private const uint ModControl = 0x0002;
        private const uint ModNoRepeat = 0x4000;
        private const int ErrorHotkeyAlreadyRegistered = 1409;

        private readonly Action onHotkey;

        internal HotkeyWindow(Action onHotkey)
        {
            this.onHotkey = onHotkey;
            CreateHandle(new CreateParams { Caption = AppName });

            if (!RegisterHotKey(Handle, HotkeyId, ModControl | ModAlt | ModNoRepeat, (uint)Keys.T))
            {
                int code = Marshal.GetLastWin32Error();
                DestroyHandle();
                string detail = code == ErrorHotkeyAlreadyRegistered
                    ? "Ctrl+Alt+T is already assigned. Close the other launcher instance or release that shortcut."
                    : $"Could not register Ctrl+Alt+T. {new Win32Exception(code).Message} (Windows error {code}).";
                throw new Win32Exception(code, detail);
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmHotkey && message.WParam == HotkeyId)
            {
                onHotkey();
                return;
            }

            base.WndProc(ref message);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                UnregisterHotKey(Handle, HotkeyId);
                DestroyHandle();
            }
        }

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

        [DllImport("user32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr window, int id);
    }
}
