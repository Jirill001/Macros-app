using System;
using System.Collections.Generic;
using System.Text;

namespace MacrosApp
{
    public class MacroAction
    {
        public MacroActionType Type { get; set; }
        public int VirtualKeyCode { get; set; }
        public int MouseButton { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int MouseWheelDelta { get; set; }
        public int DelayMs { get; set; }
    }
}
