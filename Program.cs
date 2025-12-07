using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using ConsoleApp1;

class Program
{
    static int circleCenterX;
    static int circleCenterY;
    static int circleDistance = 300; // valeur par défaut

    static void Main(string[] args)
    {
        // lire la distance depuis les arguments (args[0])
        if (args.Length > 0 && int.TryParse(args[0], out var d) && d > 0)
            circleDistance = d;

        // initialisation du centre au centre de l'écran
        circleCenterX = GetSystemMetrics(SM_CXSCREEN) / 2;
        circleCenterY = GetSystemMetrics(SM_CYSCREEN) / 2;

        Console.WriteLine($"Détection des gamepads (appuyez sur Echap pour quitter) - circleDistance={circleDistance}...");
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

                    // Si bouton A pressé -> définir le centre du cercle à la position actuelle du curseur
                    if (kv.Value == "A" && now)
                    {
                        if (GetCursorPos(out POINT p))
                        {
                            circleCenterX = p.X;
                            circleCenterY = p.Y;
                            Console.WriteLine($"{Timestamp()} Controller {index} A pressed - circle center set to X:{circleCenterX} Y:{circleCenterY}");
                        }
                        else
                        {
                            Console.WriteLine($"{Timestamp()} Controller {index} A pressed - impossible de lire la position du curseur");
                        }
                    }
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
                // utiliser la distance configurée
                MoveMouseAccordingToLeftStick(curX, curY, circleDistance);
                // tenter un clic droit toutes les 0.1s (seulement si la fenêtre au premier plan est "Warcraft III")
                AttemptRightClick();
                rightClickActive = true;
            }
            else if (rightClickActive)
            {
                // stick revenu dans la deadzone : arrêter les clics répétés
                rightClickActive = false;
                rightClickStopwatch.Reset();

                // Simuler la touche C quand la fenêtre au premier plan est "Warcraft III"
                if (IsForegroundWindowNamed("Warcraft III"))
                {
                    SimulateKeyC();
                    Console.WriteLine($"{Timestamp()} Controller {index} LeftThumb centered - simulated 'C' key");
                }
            }
        }
    }

    static void AttemptRightClick()
    {
        // Ne pas cliquer si la fenêtre au premier plan n'est pas nommée "Warcraft III"
        if (!IsForegroundWindowNamed("Warcraft III"))
            return;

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

    static void SimulateKeyC()
    {
        const byte VK_C = 0x43; // 'C'
        const uint KEYEVENTF_KEYUP = 0x0002;
        keybd_event(VK_C, 0, 0, UIntPtr.Zero);
        keybd_event(VK_C, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    static void MoveMouseAccordingToLeftStick(short stickX, short stickY, int distance)
    {
        // Convertir les valeurs du stick en angle
        double angle = Math.Atan2(stickY, stickX); // angle en radians

        // Utiliser le centre configuré par le bouton A (ou le centre d'écran par défaut)
        int targetX = circleCenterX + (int)Math.Round(distance * Math.Cos(angle));
        int targetY = circleCenterY - (int)Math.Round(distance * Math.Sin(angle));

        // Constrain to screen bounds
        int screenW = GetSystemMetrics(SM_CXSCREEN);
        int screenH = GetSystemMetrics(SM_CYSCREEN);
        if (targetX < 0) targetX = 0;
        if (targetX >= screenW) targetX = screenW - 1;
        if (targetY < 0) targetY = 0;
        if (targetY >= screenH) targetY = screenH - 1;

        SetCursorPos(targetX, targetY);
    }

    static bool IsForegroundWindowNamed(string name)
    {
        IntPtr h = GetForegroundWindow();
        if (h == IntPtr.Zero) return false;
        int len = GetWindowTextLength(h);
        var sb = new StringBuilder(len + 1);
        GetWindowText(h, sb, sb.Capacity);
        return sb.ToString().Equals(name, StringComparison.Ordinal);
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

    // P/Invoke pour obtenir la fenêtre au premier plan et son titre
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowTextLength(IntPtr hWnd);

    // P/Invoke pour lire la position du curseur
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", SetLastError = true)]
    static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [StructLayout(LayoutKind.Sequential)]
    struct POINT
    {
        public int X;
        public int Y;
    }

    const int SM_CXSCREEN = 0;
    const int SM_CYSCREEN = 1;

    const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    const uint MOUSEEVENTF_RIGHTUP = 0x0010;
}
    