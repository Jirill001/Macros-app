using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroPlayer
    {
        private CancellationTokenSource? _cts;
        public bool IsPlaying { get; private set; }

        public async Task PlayAsync(List<MacroAction> actions)
        {
            if (IsPlaying || actions == null || actions.Count == 0) return;

            IsPlaying = true;
            _cts = new CancellationTokenSource();

            try
            {
                foreach (var action in actions)
                {
                    _cts.Token.ThrowIfCancellationRequested();

                    if (action.DelayMs > 0)
                        await Task.Delay(action.DelayMs, _cts.Token);

                    ExecuteAction(action);
                }
            }
            catch (OperationCanceledException)
            {

            }
            finally
            {
                IsPlaying = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        public void Stop()
        {
            _cts?.Cancel();
        }

        private void ExecuteAction(MacroAction action)
        {
            switch (action.Type)
            {
                case MacroActionType.KeyDown:
                    SimulateKey(action.Code, true);
                    break;
                case MacroActionType.KeyUp:
                    SimulateKey(action.Code, false);
                    break;
                case MacroActionType.MouseDown:
                    SetCursorPos(action.X, action.Y);
                    SimulateMouse(action.Code, true);
                    break;
                case MacroActionType.MouseUp:
                    SetCursorPos(action.X, action.Y);
                    SimulateMouse(action.Code, false);
                    break;
                case MacroActionType.MouseWheel:
                    SetCursorPos(action.X, action.Y);
                    SimulateMouseWheel(action.Code);
                    break;
            }
        }

        private void SimulateKey(int vkCode, bool isDown)
        {
            var input = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = (ushort)vkCode,
                        dwFlags = isDown ? 0 : KEYEVENTF_KEYUP
                    }
                }
            };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        private void SimulateMouse(int button, bool isDown)
        {
            uint flag = 0;
            if (button == 0) flag = isDown ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP;
            else if (button == 1) flag = isDown ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_RIGHTUP;
            else if (button == 2) flag = isDown ? MOUSEEVENTF_MIDDLEDOWN : MOUSEEVENTF_MIDDLEUP;

            var input = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion { mi = new MOUSEINPUT { dwFlags = flag } }
            };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        private void SimulateMouseWheel(int delta)
        {
            var input = new INPUT
            {
                type = INPUT_MOUSE,
                u = new InputUnion { mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_WHEEL, mouseData = (uint)delta } }
            };
            SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        [DllImport("user32.dll")]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        private const int INPUT_MOUSE = 0;
        private const int INPUT_KEYBOARD = 1;

        private const uint KEYEVENTF_KEYUP = 0x0002;

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_WHEEL = 0x0800;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public int type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }
}