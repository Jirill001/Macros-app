using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;  
using System.Runtime.InteropServices;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroRecorder : IDisposable
    {
        private readonly List<MacroAction> _actions = new();
        private readonly Stopwatch _stopwatch = new();
        private long _lastEventMs;
        private bool _isRecording;
        private bool _stopRequested;
        private IntPtr _keyboardHook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;
        private LowLevelKeyboardProc? _keyboardProc;
        private LowLevelMouseProc? _mouseProc;

        public bool IsRecording => _isRecording;

        public event Action? StateChanged;
        public event Action<MacroAction>? ActionRecorded;
        public event Action<List<MacroAction>>? RecordingStopped;

        public void Start()
        {
            if (_isRecording) return;

            _actions.Clear();
            _lastEventMs = 0;
            _stopRequested = false;
            _stopwatch.Restart();

            _keyboardProc = KeyboardHookProc;
            _mouseProc = MouseHookProc;

            var hMod = GetModuleHandle(null);
            _keyboardHook = SetWindowsHookEx(WH_KEYBOARD_LL, _keyboardProc, hMod, 0);
            _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);

            if (_keyboardHook == IntPtr.Zero || _mouseHook == IntPtr.Zero)
            {
                StopHooks();
                _stopwatch.Stop();
                throw new InvalidOperationException(
                    "Не удалось установить глобальные хуки. " +
                    "Возможно, нужно запустить от администратора.");
            }

            _isRecording = true;
            StateChanged?.Invoke();
        }

        public List<MacroAction> Stop()
        {
            if (!_isRecording) return new List<MacroAction>();

            _isRecording = false;
            _stopRequested = false;
            StopHooks();
            _stopwatch.Stop();
            StateChanged?.Invoke();

            return new List<MacroAction>(_actions);
        }

        private void StopHooks()
        {
            if (_keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(_keyboardHook); _keyboardHook = IntPtr.Zero; }
            if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
            _keyboardProc = null;
            _mouseProc = null;
        }

        private void AddAction(MacroActionType type, int code, int x = 0, int y = 0)
        {
            var now = _stopwatch.ElapsedMilliseconds;
            var action = new MacroAction
            {
                Type = type,
                Code = code,
                X = x,
                Y = y,
                DelayMs = (int)(now - _lastEventMs)
            };
            _lastEventMs = now;
            _actions.Add(action);
            ActionRecorded?.Invoke(action);
        }

        private IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording)
            {
                var msg = wParam.ToInt32();
                int vkCode = Marshal.ReadInt32(lParam);

                if (vkCode == VK_F8)
                {
                    if (!_stopRequested && (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN))
                    {
                        _stopRequested = true;
                        Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (!_isRecording) return;
                            var actions = Stop();
                            RecordingStopped?.Invoke(actions);
                        }));
                    }
                    return (IntPtr)1;
                }

                if (_stopRequested)
                    return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);

                if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
                    AddAction(MacroActionType.KeyDown, vkCode);
                else if (msg == WM_KEYUP || msg == WM_SYSKEYUP)
                    AddAction(MacroActionType.KeyUp, vkCode);
            }
            return CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording)
            {
                var msg = wParam.ToInt32();
                var data = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                switch (msg)
                {
                    case WM_LBUTTONDOWN: AddAction(MacroActionType.MouseDown, 0, data.pt.x, data.pt.y); break;
                    case WM_LBUTTONUP: AddAction(MacroActionType.MouseUp, 0, data.pt.x, data.pt.y); break;
                    case WM_RBUTTONDOWN: AddAction(MacroActionType.MouseDown, 1, data.pt.x, data.pt.y); break;
                    case WM_RBUTTONUP: AddAction(MacroActionType.MouseUp, 1, data.pt.x, data.pt.y); break;
                    case WM_MBUTTONDOWN: AddAction(MacroActionType.MouseDown, 2, data.pt.x, data.pt.y); break;
                    case WM_MBUTTONUP: AddAction(MacroActionType.MouseUp, 2, data.pt.x, data.pt.y); break;
                    case WM_MOUSEWHEEL:
                        int delta = (short)((data.mouseData >> 16) & 0xFFFF);
                        AddAction(MacroActionType.MouseWheel, delta, data.pt.x, data.pt.y);
                        break;
                }
            }
            return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_isRecording) Stop();
            StopHooks();
        }

        private const int WH_KEYBOARD_LL = 13;
        private const int WH_MOUSE_LL = 14;
        private const int VK_F8 = 0x77;

        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_MOUSEWHEEL = 0x020A;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }
}