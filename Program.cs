using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

class Program
{
    static void Main()
    {
        Console.WriteLine("Détection des gamepads (appuyez sur Echap pour quitter)...");
        var prevStates = new XInput.XINPUT_STATE[4];
        var connected = new bool[4];

        while (true)
        {
            if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Escape)
                break;

            for (uint i = 0; i < 4; i++)
            {
                var res = XInput.XInputGetState(i, out var state);
                bool isConnected = res == 0;

                if (isConnected && !connected[i])
                {
                    connected[i] = true;
                    Console.WriteLine($"{Timestamp()} Controller {i} connected.");
                    prevStates[i] = state;
                }
                else if (!isConnected && connected[i])
                {
                    connected[i] = false;
                    Console.WriteLine($"{Timestamp()} Controller {i} disconnected.");
                }

                if (isConnected)
                    ProcessStateChanges(i, prevStates[i], state);

                prevStates[i] = state;
            }

            Thread.Sleep(50);
        }
    }

    static void ProcessStateChanges(uint index, XInput.XINPUT_STATE prev, XInput.XINPUT_STATE cur)
    {
        var prevPad = prev.Gamepad;
        var curPad = cur.Gamepad;

        // Buttons (press/release)
        ushort changed = (ushort)(prevPad.wButtons ^ curPad.wButtons);
        if (changed != 0)
        {
            foreach (var kv in buttonMap)
            {
                if ((changed & kv.Key) != 0)
                {
                    bool now = (curPad.wButtons & kv.Key) != 0;
                    Console.WriteLine(
                        $"{Timestamp()} Controller {index} Button {(now ? "Pressed " : "Released")} {kv.Value}");
                }
            }
        }

        // Triggers
        CheckTrigger(index, "LeftTrigger", prevPad.bLeftTrigger, curPad.bLeftTrigger);
        CheckTrigger(index, "RightTrigger", prevPad.bRightTrigger, curPad.bRightTrigger);

        // Thumbsticks (report when moved beyond a small delta or process left stick activity)
        CheckThumb(index, "LeftThumb", prevPad.sThumbLX, prevPad.sThumbLY, curPad.sThumbLX, curPad.sThumbLY);
        CheckThumb(index, "RightThumb", prevPad.sThumbRX, prevPad.sThumbRY, curPad.sThumbRX, curPad.sThumbRY);
    }

    static void CheckTrigger(uint index, string name, byte prev, byte cur)
    {
        const byte threshold = 30;
        bool prevActive = prev > threshold;
        bool curActive = cur > threshold;
        if (prevActive != curActive)
        {
            Console.WriteLine(
                $"{Timestamp()} Controller {index} {name} {(curActive ? "pressed" : "released")} ({cur})");
        }
        else if (curActive && Math.Abs(cur - prev) > 10)
        {
            Console.WriteLine($"{Timestamp()} Controller {index} {name} value: {cur}");
        }
    }

    static readonly TimeSpan RightClickInterval = TimeSpan.FromMilliseconds(100);
    static readonly Stopwatch rightClickStopwatch = new Stopwatch();
    static bool rightClickActive = false;

    static void CheckThumb(uint index, string name, short prevX, short prevY, short curX, short curY)
    {
        const int deadzone = 7849;
        int dx = Math.Abs(curX - prevX);
        int dy = Math.Abs(curY - prevY);

        bool moved = dx > 400 || dy > 400;
        bool outsideDeadzone = Math.Abs(curX) >= deadzone || Math.Abs(curY) >= deadzone;

        if (moved)
        {
            // Ignore tiny values inside deadzone
            if (!outsideDeadzone)
            {
                if (Math.Abs(prevX) >= deadzone || Math.Abs(prevY) >= deadzone)
                    Console.WriteLine($"{Timestamp()} Controller {index} {name} centered");
            }
            else
            {
                Console.WriteLine($"{Timestamp()} Controller {index} {name} X:{curX} Y:{curY}");
            }
        }

        // Si c'est le stick gauche, placer la souris et gérer les clics tant que hors deadzone
        if (name == "LeftThumb")
        {
            if (outsideDeadzone)
            {
                // mettre la souris selon l'angle quel que soit le mouvement (exigence)
                MoveMouseAccordingToLeftStick(curX, curY, 300);
                // tenter un clic droit toutes les 0.1s
                AttemptRightClick();
                rightClickActive = true;
            }
            else if (rightClickActive)
            {
                // stick revenu dans la deadzone : arrêter les clics répétés
                rightClickActive = false;
                rightClickStopwatch.Reset();
            }
        }
    }

    static void AttemptRightClick()
    {
        if (!rightClickStopwatch.IsRunning)
        {
            PerformRightClick();
            rightClickStopwatch.Restart();
            return;
        }

        if (rightClickStopwatch.Elapsed >= RightClickInterval)
        {
            PerformRightClick();
            rightClickStopwatch.Restart();
        }
    }

    static void PerformRightClick()
    {
        // Down + Up pour simuler un clic droit
        mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, UIntPtr.Zero);
        mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
    }

    static void MoveMouseAccordingToLeftStick(short stickX, short stickY, int distance)
    {
        // Convertir les valeurs du stick en angle
        // Note: sThumbLY est positif vers le haut ; écran Y positif vers le bas
        double angle = Math.Atan2(stickY, stickX); // angle en radians
        int centerX = GetSystemMetrics(SM_CXSCREEN) / 2;
        int centerY = GetSystemMetrics(SM_CYSCREEN) / 2;

        // Calculer position écran (inverser sin pour coordonnée écran)
        int targetX = centerX + (int)Math.Round(distance * Math.Cos(angle));
        int targetY = centerY - (int)Math.Round(distance * Math.Sin(angle));

        // Constrain to screen bounds
        int screenW = GetSystemMetrics(SM_CXSCREEN);
        int screenH = GetSystemMetrics(SM_CYSCREEN);
        if (targetX < 0) targetX = 0;
        if (targetX >= screenW) targetX = screenW - 1;
        if (targetY < 0) targetY = 0;
        if (targetY >= screenH) targetY = screenH - 1;

        SetCursorPos(targetX, targetY);
    }

    static string Timestamp() => DateTime.Now.ToString("HH:mm:ss.fff");

    // Button map (ushort -> name)
    static readonly System.Collections.Generic.Dictionary<ushort, string> buttonMap =
        new System.Collections.Generic.Dictionary<ushort, string>
        {
            { 0x0001, "DPad_Up" },
            { 0x0002, "DPad_Down" },
            { 0x0004, "DPad_Left" },
            { 0x0008, "DPad_Right" },
            { 0x0010, "Start" },
            { 0x0020, "Back" },
            { 0x0040, "Left_Thumb" },
            { 0x0080, "Right_Thumb" },
            { 0x0100, "Left_Shoulder" },
            { 0x0200, "Right_Shoulder" },
            { 0x1000, "A" },
            { 0x2000, "B" },
            { 0x4000, "X" },
            { 0x8000, "Y" }
        };

    // P/Invoke pour déplacer la souris et obtenir la taille de l'écran
    [DllImport("user32.dll")]
    static extern bool SetCursorPos(int X, int Y);

    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int nIndex);

    // P/Invoke pour simuler clic souris
    [DllImport("user32.dll", SetLastError = true)]
    static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

    const int SM_CXSCREEN = 0;
    const int SM_CYSCREEN = 1;

    const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    const uint MOUSEEVENTF_RIGHTUP = 0x0010;
}

static class XInput
{
    [StructLayout(LayoutKind.Sequential)]
    public struct XINPUT_GAMEPAD
    {
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX;
        public short sThumbLY;
        public short sThumbRX;
        public short sThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct XINPUT_STATE
    {
        public uint dwPacketNumber;
        public XINPUT_GAMEPAD Gamepad;
    }

    // Try the most common XInput DLL. On older systems you may need xinput1_3.dll or xinput9_1_0.dll.
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
    private static extern int XInputGetState_14(uint dwUserIndex, out XINPUT_STATE pState);

    public static int XInputGetState(uint userIndex, out XINPUT_STATE state)
    {
        try
        {
            return XInputGetState_14(userIndex, out state);
        }
        catch (DllNotFoundException)
        {
            // Fallbacks
            try
            {
                return XInputGetState_1_3(userIndex, out state);
            }
            catch
            {
                try
                {
                    return XInputGetState_9_1_0(userIndex, out state);
                }
                catch
                {
                    state = default;
                    return -1;
                }
            }
        }
    }

    [DllImport("xinput1_3.dll", EntryPoint = "XInputGetState", CallingConvention = CallingConvention.StdCall)]
    private static extern int XInputGetState_1_3(uint dwUserIndex, out XINPUT_STATE pState);

    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState", CallingConvention = CallingConvention.StdCall)]
    private static extern int XInputGetState_9_1_0(uint dwUserIndex, out XINPUT_STATE pState);
}
