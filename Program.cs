using System;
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

        // Thumbsticks (report when moved beyond a small delta)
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

    static void CheckThumb(uint index, string name, short prevX, short prevY, short curX, short curY)
    {
        const int deadzone = 7849;
        int dx = Math.Abs(curX - prevX);
        int dy = Math.Abs(curY - prevY);

        bool moved = dx > 400 || dy > 400;
        if (moved)
        {
            // Ignore tiny values inside deadzone
            if (Math.Abs(curX) < deadzone && Math.Abs(curY) < deadzone)
            {
                if (Math.Abs(prevX) >= deadzone || Math.Abs(prevY) >= deadzone)
                    Console.WriteLine($"{Timestamp()} Controller {index} {name} centered");
            }
            else
            {
                Console.WriteLine($"{Timestamp()} Controller {index} {name} X:{curX} Y:{curY}");
            }
        }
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