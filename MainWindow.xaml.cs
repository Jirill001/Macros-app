using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using MacrosApp.ViewModels;

namespace MacrosApp
{
    public partial class MainWindow : Window
    {
        private const int HOTKEY_ID = 9000;
        private const uint VK_F9 = 0x78;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public MainWindow()
        {
            InitializeComponent();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            var helper = new WindowInteropHelper(this);
            var source = HwndSource.FromHwnd(helper.Handle);
            source.AddHook(HwndHook);

            RegisterHotKey(helper.Handle, HOTKEY_ID, 0, VK_F9);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;

            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                var vm = DataContext as MainViewModel;
                if (vm != null)
                {
                    if (vm.IsRecording)
                    {
                        vm.StopRecordingCommand.Execute(null);
                    }
                    else if (vm.IsPlaying)
                    {
                        vm.StopPlayCommand.Execute(null);
                    }
                }
                handled = true;
            }

            return IntPtr.Zero;
        }

        protected override void OnClosed(EventArgs e)
        {
            var helper = new WindowInteropHelper(this);
            UnregisterHotKey(helper.Handle, HOTKEY_ID);
            base.OnClosed(e);
        }
    }
}