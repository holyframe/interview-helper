using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace InterviewHelper
{
    public partial class MainWindow : Form
    {
        [DllImport("user32")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_TOGGLE = 1;
        private const int HOTKEY_EXIT   = 2;

        private const uint MOD_CONTROL       = 0x0002;
        private const uint MOD_SHIFT         = 0x0004;
        private const uint MOD_CONTROL_SHIFT = MOD_CONTROL | MOD_SHIFT;
        private const uint VK_SLASH          = 0xBF;
        private const int  WM_HOTKEY         = 0x0312;

        private static readonly string[] TargetProcesses = { "AnyDesk", "dnplayer", "MEmu", "MEmuHeadless", "Cursor" };
        private static readonly string[] TargetWindowTitleKeywords = { "(MEmu", "Cursor" };

        private NotifyIcon trayIcon;
        private ToolStripMenuItem toggleMenuItem;
        private bool windowsHidden = false;

        public MainWindow()
        {
            InitializeComponent();
            SetupTrayIcon();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!IsHandleCreated)
            {
                CreateHandle();
                RegisterHotKey(Handle, HOTKEY_TOGGLE, MOD_CONTROL, VK_SLASH);
                RegisterHotKey(Handle, HOTKEY_EXIT, MOD_CONTROL_SHIFT, VK_SLASH);
            }
            base.SetVisibleCore(false);
        }

        private void SetupTrayIcon()
        {
            trayIcon = new NotifyIcon();
            trayIcon.Icon = SystemIcons.Shield;
            trayIcon.Text = "Interview Helper";
            trayIcon.Visible = true;

            var menu = new ContextMenuStrip();
            toggleMenuItem = new ToolStripMenuItem("Hide Target Windows", null, (s, e) => ToggleWindows());
            menu.Items.Add(toggleMenuItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => Application.Exit());
            trayIcon.ContextMenuStrip = menu;
            UpdateTrayUiState();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_TOGGLE) ToggleWindows();
                else if (id == HOTKEY_EXIT) Application.Exit();
            }
            base.WndProc(ref m);
        }

        private void ToggleWindows()
        {
            var target = !windowsHidden;
            var allWindows = new HashSet<IntPtr>();

            foreach (var name in TargetProcesses)
                foreach (var hwnd in WindowHandler.GetWindowsByProcessName(name))
                    allWindows.Add(hwnd);

            foreach (var hwnd in WindowHandler.GetWindowsByTitleContains(TargetWindowTitleKeywords))
                allWindows.Add(hwnd);

            foreach (var hwnd in WindowHandler.GetExplorerWindows())
                allWindows.Add(hwnd);

            if (allWindows.Count == 0)
                return;

            foreach (var hwnd in allWindows)
                WindowHandler.SetWindowDisplayAffinity(hwnd, target ? 0x11 : 0x0);

            windowsHidden = target;
            UpdateTrayUiState();
        }

        private void UpdateTrayUiState()
        {
            trayIcon.Text = windowsHidden ? "Interview Helper [Hidden]" : "Interview Helper";
            if (toggleMenuItem != null)
                toggleMenuItem.Text = windowsHidden ? "Show Target Windows" : "Hide Target Windows";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            UnregisterHotKey(Handle, HOTKEY_TOGGLE);
            UnregisterHotKey(Handle, HOTKEY_EXIT);
            trayIcon.Visible = false;
            trayIcon.Dispose();
            base.OnFormClosed(e);
        }
    }
}
