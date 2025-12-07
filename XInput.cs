using System.Runtime.InteropServices;

namespace ConsoleApp1;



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