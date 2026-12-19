using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace YellowFront.Core
{
    public enum Cmd
    {
        PanUp, PanDown, PanLeft, PanRight, RotateLeft, RotateRight,
        AttackMove, Evacuate, Deselect, Pause, JumpToEvent, SelectArmy, IdleDozer, Menu,
        Power1, Power2, Power3, ToggleFog, ToggleSkin, CycleQuality,
        Group1, Group2, Group3, Group4, Group5, Group6, Group7, Group8, Group9,
    }

    /// <summary>
    /// The one place that says which key does what. Everything else asks here (Pressed / Held / Label), so a
    /// remapping screen only has to edit <see cref="Map"/> and <see cref="GridKeys"/>.
    /// </summary>
    public static class Keybindings
    {
        public static readonly Dictionary<Cmd, Key> Map = new()
        {
            { Cmd.PanUp, Key.UpArrow }, { Cmd.PanDown, Key.DownArrow }, { Cmd.PanLeft, Key.LeftArrow }, { Cmd.PanRight, Key.RightArrow },
            { Cmd.RotateLeft, Key.Comma }, { Cmd.RotateRight, Key.Period },
            { Cmd.AttackMove, Key.A }, { Cmd.Evacuate, Key.E },
            { Cmd.Deselect, Key.Escape }, { Cmd.SelectArmy, Key.A }, { Cmd.IdleDozer, Key.Home }, { Cmd.Menu, Key.F10 }, { Cmd.Pause, Key.P }, { Cmd.JumpToEvent, Key.Space },
            { Cmd.Power1, Key.F1 }, { Cmd.Power2, Key.F2 }, { Cmd.Power3, Key.F3 }, { Cmd.ToggleFog, Key.F9 }, { Cmd.ToggleSkin, Key.F8 }, { Cmd.CycleQuality, Key.F7 },
            { Cmd.Group1, Key.Digit1 }, { Cmd.Group2, Key.Digit2 }, { Cmd.Group3, Key.Digit3 }, { Cmd.Group4, Key.Digit4 },
            { Cmd.Group5, Key.Digit5 }, { Cmd.Group6, Key.Digit6 }, { Cmd.Group7, Key.Digit7 }, { Cmd.Group8, Key.Digit8 },
            { Cmd.Group9, Key.Digit9 },
        };

        /// <summary>The 7x2 command grid, row by row. Only live while <see cref="GridActive"/>.</summary>
        public static readonly Key[] GridKeys =
        {
            Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U,
            Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J,
        };

        /// <summary>Set every frame by the HUD: true while a dozer or a production building is selected.</summary>
        public static bool GridActive { get; set; }

        public static Cmd Power(int i) => Cmd.Power1 + i;
        public static Cmd Group(int i) => Cmd.Group1 + i;

        public static bool Pressed(Cmd c)
        {
            if (Keyboard.current == null || !Keyboard.current[Map[c]].wasPressedThisFrame) return false;
            if (c == Cmd.SelectArmy) return Ctrl;        // Ctrl+A
            if (c == Cmd.AttackMove) return !Ctrl;       // plain A (Ctrl+A is select army)
            return true;
        }
        public static bool Held(Cmd c) => Keyboard.current != null && Keyboard.current[Map[c]].isPressed;
        public static bool GridPressed(int slot) => GridActive && !Ctrl && Keyboard.current != null && Keyboard.current[GridKeys[slot]].wasPressedThisFrame;

        public static bool Ctrl => Keyboard.current != null && (Keyboard.current.ctrlKey.isPressed || Keyboard.current.leftCommandKey.isPressed);
        public static bool Shift => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
        public static bool Alt => Keyboard.current != null && Keyboard.current.altKey.isPressed;

        public static string Label(Cmd c) => c == Cmd.SelectArmy ? "Ctrl+A" : KeyName(Map[c]);
        public static string GridLabel(int slot) => KeyName(GridKeys[slot]);

        public static string KeyName(Key k) => k switch
        {
            Key.Comma => ",", Key.Period => ".", Key.Space => "Space", Key.Escape => "Esc",
            Key.UpArrow => "Up", Key.DownArrow => "Down", Key.LeftArrow => "Left", Key.RightArrow => "Right",
            >= Key.Digit1 and <= Key.Digit9 => ((int)k - (int)Key.Digit1 + 1).ToString(),
            _ => k.ToString(),
        };
    }
}
