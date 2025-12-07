using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using ConsoleApp1;

class Program
{
    static string version = "1.0";
    
    static LocalSettings localSettings;

    static int circleCenterX;
    static int circleCenterY;
    static int circleDistance = 200; // valeur par défaut

    // Sensibilité du stick droit (pixels par tick à pleine inclinaison)
    static double rightStickSensitivity = 30.0; // valeur par défaut (modifiable via args)

    // Réglage lorsque l'on change la sensibilité via les triggers (par seconde)
    const double SensitivityDeltaPerSecond = 25.0;
    const double LoopIntervalSeconds = 0.05; // correspond à Thread.Sleep(50)

    // Constante pour le masque DPad
    const ushort DPAD_MASK = 0x000F;

    // Stop key triggered at when left stick reaches the deadzone
    static byte heroStopVk = 0x53; // 'S' par défaut
    static char heroStopKeyChar = 'S';

    static void Main(string[] args)
    {
        // initialisation du centre au centre de l'écran
        circleCenterX = GetSystemMetrics(SM_CXSCREEN) / 2;
        circleCenterY = GetSystemMetrics(SM_CYSCREEN) / 2;

        // load local settings
        localSettings = LocalSettings.Load(circleDistance, rightStickSensitivity, circleCenterX, circleCenterY);
        circleDistance = localSettings.CircleDistance;
        rightStickSensitivity = localSettings.RightStickSensitivity;
        circleCenterX = localSettings.CircleCenterX;
        circleCenterY = localSettings.CircleCenterY;
        // tenter de lire HeroStopKey depuis localSettings si la propriété existe
        var prop = localSettings.GetType().GetProperty("HeroStopKey");
        if (prop != null)
        {
            var val = prop.GetValue(localSettings) as string;
            if (!string.IsNullOrEmpty(val) && TrySetHeroStopKeyFromString(val))
            {
                Console.WriteLine($"{Timestamp()} Loaded HeroStopKey from localSettings: {heroStopKeyChar}");
            }
        }

        // Appliquer les arguments nommés (s'ils existent)
        ApplyNamedArgs(args);

        Console.WriteLine(
            $"Détection des gamepads v{version} (appuyez sur Echap pour quitter) - circleDistance={circleDistance} rightStickSensitivity={rightStickSensitivity}...");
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
                        // Simuler la touche clavier 'A' (si Warcraft III est au premier plan)
                        if (IsForegroundWindowNamed("Warcraft III"))
                        {
                            SimulateKey(0x41); // 'A'
                            Console.WriteLine($"{Timestamp()} Controller {index} A pressed - simulated 'A' key");
                        }
                    }

                    // Simulations clavier pour X, Y, B
                    if (kv.Value == "X" && now && IsForegroundWindowNamed("Warcraft III"))
                    {
                        SimulateKey(0x58); // 'X'
                        Console.WriteLine($"{Timestamp()} Controller {index} X pressed - simulated 'X' key");
                    }

                    if (kv.Value == "Y" && now && IsForegroundWindowNamed("Warcraft III"))
                    {
                        SimulateKey(0x59); // 'Y'
                        Console.WriteLine($"{Timestamp()} Controller {index} Y pressed - simulated 'Y' key");
                    }

                    if (kv.Value == "B" && now && IsForegroundWindowNamed("Warcraft III"))
                    {
                        SimulateKey(0x42); // 'B'
                        Console.WriteLine($"{Timestamp()} Controller {index} B pressed - simulated 'B' key");
                    }

                    // Le stick droit pressé simule un clic droit
                    if (kv.Value == "Right_Thumb" && now)
                    {
                        // Ne pas cliquer si la fenêtre au premier plan n'est pas nommée "Warcraft III"
                        if (IsForegroundWindowNamed("Warcraft III"))
                        {
                            PerformRightClick();
                            Console.WriteLine(
                                $"{Timestamp()} Controller {index} RightThumb pressed - performed right click");
                        }
                    }

                    // Left button (Left_Shoulder) diminue le rayon du cercle
                    if (kv.Value == "Left_Shoulder" && now)
                    {
                        circleDistance = Math.Max(10, circleDistance - 10);
                        Console.WriteLine(
                            $"{Timestamp()} Controller {index} Left_Shoulder pressed - circleDistance decreased to {circleDistance}");

                        localSettings.CircleDistance = circleDistance;
                        localSettings.Save();
                    }

                    // Right button (Right_Shoulder) augmente le rayon du cercle
                    if (kv.Value == "Right_Shoulder" && now)
                    {
                        circleDistance = Math.Min(2000, circleDistance + 10);
                        Console.WriteLine(
                            $"{Timestamp()} Controller {index} Right_Shoulder pressed - circleDistance increased to {circleDistance}");

                        localSettings.CircleDistance = circleDistance;
                        localSettings.Save();
                    }

                    // Start -> simuler la touche 'S' du clavier (si appuyé)
                    if (kv.Value == "Start" && now)
                    {
                        if (IsForegroundWindowNamed("Warcraft III"))
                        {
                            SimulateKey(0x53); // 'S'
                            Console.WriteLine($"{Timestamp()} Controller {index} Start pressed - simulated 'S' key");
                        }
                    }

                    // Back / Select -> définir le centre du cercle à la position actuelle du curseur
                    if ((kv.Value == "Back" || kv.Value == "Select") && now)
                    {
                        if (GetCursorPos(out POINT p))
                        {
                            circleCenterX = p.X;
                            circleCenterY = p.Y;
                            Console.WriteLine(
                                $"{Timestamp()} Controller {index} A pressed - circle center set to X:{circleCenterX} Y:{circleCenterY}");

                            localSettings.CircleCenterX = circleCenterX;
                            localSettings.CircleCenterY = circleCenterY;
                            localSettings.Save();
                        }
                        else
                        {
                            Console.WriteLine(
                                $"{Timestamp()} Controller {index} A pressed - impossible de lire la position du curseur");
                        }
                    }

                    // DPad -> simuler touches fléchées (conservé)
                    if (now)
                    {
                        if (kv.Value == "DPad_Up" && IsForegroundWindowNamed("Warcraft III"))
                        {
                            SimulateKey(0x26); // VK_UP
                            Console.WriteLine($"{Timestamp()} Controller {index} DPad_Up pressed - simulated Up arrow");
                        }
                        else if (kv.Value == "DPad_Down" && IsForegroundWindowNamed("Warcraft III"))
                        {
                            SimulateKey(0x28); // VK_DOWN
                            Console.WriteLine(
                                $"{Timestamp()} Controller {index} DPad_Down pressed - simulated Down arrow");
                        }
                        else if (kv.Value == "DPad_Left" && IsForegroundWindowNamed("Warcraft III"))
                        {
                            SimulateKey(0x25); // VK_LEFT
                            Console.WriteLine(
                                $"{Timestamp()} Controller {index} DPad_Left pressed - simulated Left arrow");
                        }
                        else if (kv.Value == "DPad_Right" && IsForegroundWindowNamed("Warcraft III"))
                        {
                            SimulateKey(0x27); // VK_RIGHT
                            Console.WriteLine(
                                $"{Timestamp()} Controller {index} DPad_Right pressed - simulated Right arrow");
                        }
                    }
                }
            }
        }

        // Triggers
        CheckTrigger(index, "LeftTrigger", prevPad.bLeftTrigger, curPad.bLeftTrigger);
        CheckTrigger(index, "RightTrigger", prevPad.bRightTrigger, curPad.bRightTrigger);

        // Ajuster la sensibilité du stick droit en fonction des triggers (tenus)
        AdjustRightStickSensitivity(curPad.bLeftTrigger, curPad.bRightTrigger);

        // Thumbsticks (report when moved beyond a small delta or process left stick activity)
        CheckThumb(index, "LeftThumb", prevPad.sThumbLX, prevPad.sThumbLY, curPad.sThumbLX, curPad.sThumbLY);
        CheckThumb(index, "RightThumb", prevPad.sThumbRX, prevPad.sThumbRY, curPad.sThumbRX, curPad.sThumbRY);

        // Détection de changement d'état DPad :
        ushort prevDPad = (ushort)(prevPad.wButtons & DPAD_MASK);
        ushort curDPad = (ushort)(curPad.wButtons & DPAD_MASK);
        if (prevDPad != curDPad)
        {
            HandleDPad(index, prevDPad, curDPad);
        }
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

    // Ajuste la sensibilité du stick droit en fonction des valeurs des triggers
    static void AdjustRightStickSensitivity(byte leftTrigger, byte rightTrigger)
    {
        const byte threshold = 10;
        if (leftTrigger > threshold)
        {
            // diminuer la sensibilité pendant que le trigger gauche est tenu
            double delta = (leftTrigger / 255.0) * SensitivityDeltaPerSecond * LoopIntervalSeconds;
            rightStickSensitivity = Math.Max(0.1, rightStickSensitivity - delta);

            localSettings.RightStickSensitivity = rightStickSensitivity;
            localSettings.Save();
        }

        if (rightTrigger > threshold)
        {
            // augmenter la sensibilité pendant que le trigger droit est tenu
            double delta = (rightTrigger / 255.0) * SensitivityDeltaPerSecond * LoopIntervalSeconds;
            rightStickSensitivity = Math.Min(1000.0, rightStickSensitivity + delta);

            localSettings.RightStickSensitivity = rightStickSensitivity;
            localSettings.Save();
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

                // Simuler la touche de stop quand la fenêtre au premier plan est "Warcraft III"
                if (IsForegroundWindowNamed("Warcraft III"))
                {
                    SimulateKey(heroStopVk);
                    Console.WriteLine($"{Timestamp()} Controller {index} LeftThumb centered - simulated '{heroStopKeyChar}' key");
                }
            }
        }

        // Si c'est le stick droit, déplacer la souris selon la sensibilité
        if (name == "RightThumb")
        {
            if (outsideDeadzone)
            {
                // déplacer la souris proportionnellement à l'inclinaison et à la sensibilité
                MoveMouseAccordingToRightStick(curX, curY, rightStickSensitivity);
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

    // Simule un appui complet sur une touche (KEYDOWN + KEYUP)
    static void SimulateKey(byte keyCode)
    {
        const uint KEYEVENTF_KEYUP = 0x0002;
        keybd_event(keyCode, 0, 0, UIntPtr.Zero);
        keybd_event(keyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    // Simule un KEYDOWN (ne fait pas KEYUP)
    static void SimulateKeyDown(byte vk)
    {
        const uint KEYEVENTF_KEYUP = 0x0002;
        // keybd_event avec dwFlags = 0 => keydown
        keybd_event(vk, 0, 0, UIntPtr.Zero);
    }

    // Simule un KEYUP (libération)
    static void SimulateKeyUp(byte vk)
    {
        const uint KEYEVENTF_KEYUP = 0x0002;
        keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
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

    // Déplace la souris selon l'inclinaison du stick droit et la sensibilité
    static void MoveMouseAccordingToRightStick(short stickX, short stickY, double sensitivity)
    {
        // Stick range: approximately -32768..32767
        double nx = Math.Max(-1.0, Math.Min(1.0, stickX / 32767.0));
        double ny = Math.Max(-1.0, Math.Min(1.0, stickY / 32767.0));

        // Inverser Y pour que pousser vers le haut déplace la souris vers le haut
        ny = -ny;

        if (!GetCursorPos(out POINT cur))
            return;

        int deltaX = (int)Math.Round(nx * sensitivity);
        int deltaY = (int)Math.Round(ny * sensitivity);

        int targetX = cur.X + deltaX;
        int targetY = cur.Y + deltaY;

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

    static void HandleDPad(uint index, ushort prevDPad, ushort curDPad)
    {
        // On ne fait pas de `return` immédiat pour pouvoir traiter les releases même si la fenêtre change de focus.
        // Bits DPad: Up=0x0001, Down=0x0002, Left=0x0004, Right=0x0008
        bool prevUp = (prevDPad & 0x0001) != 0;
        bool prevDown = (prevDPad & 0x0002) != 0;
        bool prevLeft = (prevDPad & 0x0004) != 0;
        bool prevRight = (prevDPad & 0x0008) != 0;

        bool curUp = (curDPad & 0x0001) != 0;
        bool curDown = (curDPad & 0x0002) != 0;
        bool curLeft = (curDPad & 0x0004) != 0;
        bool curRight = (curDPad & 0x0008) != 0;

        bool foreground = IsForegroundWindowNamed("Warcraft III");

        // Up
        if (prevUp != curUp)
        {
            if (curUp)
            {
                if (foreground)
                {
                    SimulateKeyDown(0x26);
                    Console.WriteLine($"{Timestamp()} Controller {index} DPad Up pressed - simulated Down");
                }
            }
            else
            {
                SimulateKeyUp(0x26);
                Console.WriteLine($"{Timestamp()} Controller {index} DPad Up released - simulated Up");
            }
        }

        // Down
        if (prevDown != curDown)
        {
            if (curDown)
            {
                if (foreground)
                {
                    SimulateKeyDown(0x28);
                    Console.WriteLine($"{Timestamp()} Controller {index} DPad Down pressed - simulated Down");
                }
            }
            else
            {
                SimulateKeyUp(0x28);
                Console.WriteLine($"{Timestamp()} Controller {index} DPad Down released - simulated Up");
            }
        }

        // Left
        if (prevLeft != curLeft)
        {
            if (curLeft)
            {
                if (foreground)
                {
                    SimulateKeyDown(0x25);
                    Console.WriteLine($"{Timestamp()} Controller {index} DPad Left pressed - simulated Left Down");
                }
            }
            else
            {
                SimulateKeyUp(0x25);
                Console.WriteLine($"{Timestamp()} Controller {index} DPad Left released - simulated Left Up");
            }
        }

        // Right
        if (prevRight != curRight)
        {
            if (curRight)
            {
                if (foreground)
                {
                    SimulateKeyDown(0x27);
                    Console.WriteLine($"{Timestamp()} Controller {index} DPad Right pressed - simulated Right Down");
                }
            }
            else
            {
                SimulateKeyUp(0x27);
                Console.WriteLine($"{Timestamp()} Controller {index} DPad Right released - simulated Right Up");
            }
        }
    }

    static void ApplyNamedArgs(string[] args)
    {
        if (args == null || args.Length == 0) return;

        bool changed = false;

        foreach (var raw in args)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            if (!raw.StartsWith("--")) continue;

            var pair = raw.Substring(2).Split(new[] { '=' }, 2);
            var key = pair[0].Trim().ToLowerInvariant();
            var value = pair.Length > 1 ? pair[1].Trim() : null;
            if (string.IsNullOrEmpty(value)) continue;

            switch (key)
            {
                case "rightsticksensitivity":
                    if (double.TryParse(value, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out var rs))
                    {
                        rightStickSensitivity = rs;
                        localSettings.RightStickSensitivity = rs;
                        changed = true;
                        Console.WriteLine($"{Timestamp()} Arg applied: rightStickSensitivity={rs}");
                    }
                    else
                    {
                        Console.WriteLine($"{Timestamp()} Ignored invalid value for --rightStickSensitivity: {value}");
                    }

                    break;

                case "circledistance":
                    if (int.TryParse(value, System.Globalization.NumberStyles.Integer,
                            System.Globalization.CultureInfo.InvariantCulture, out var cd) && cd > 0)
                    {
                        circleDistance = cd;
                        localSettings.CircleDistance = cd;
                        changed = true;
                        Console.WriteLine($"{Timestamp()} Arg applied: circleDistance={cd}");
                    }
                    else
                    {
                        Console.WriteLine($"{Timestamp()} Ignored invalid value for --circleDistance: {value}");
                    }

                    break;

                case "circlecenterx":
                    if (int.TryParse(value, System.Globalization.NumberStyles.Integer,
                            System.Globalization.CultureInfo.InvariantCulture, out var cx))
                    {
                        circleCenterX = cx;
                        localSettings.CircleCenterX = cx;
                        changed = true;
                        Console.WriteLine($"{Timestamp()} Arg applied: circleCenterX={cx}");
                    }
                    else
                    {
                        Console.WriteLine($"{Timestamp()} Ignored invalid value for --circleCenterX: {value}");
                    }

                    break;

                case "circlecentery":
                    if (int.TryParse(value, System.Globalization.NumberStyles.Integer,
                            System.Globalization.CultureInfo.InvariantCulture, out var cy))
                    {
                        circleCenterY = cy;
                        localSettings.CircleCenterY = cy;
                        changed = true;
                        Console.WriteLine($"{Timestamp()} Arg applied: circleCenterY={cy}");
                    }
                    else
                    {
                        Console.WriteLine($"{Timestamp()} Ignored invalid value for --circleCenterY: {value}");
                    }

                    break;

                case "herostopkey":
                    if (TrySetHeroStopKeyFromString(value))
                    {
                        // tenter de sauvegarder dans localSettings via réflexion si possible
                        if (localSettings != null)
                        {
                            var prop = localSettings.GetType().GetProperty("HeroStopKey");
                            if (prop != null && prop.CanWrite)
                            {
                                try
                                {
                                    prop.SetValue(localSettings, heroStopKeyChar.ToString());
                                    changed = true;
                                    Console.WriteLine($"{Timestamp()} Arg applied: herostopkey={heroStopKeyChar}");
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine(
                                        $"{Timestamp()} Failed setting localSettings.HeroStopKey: {ex.Message}");
                                }
                            }
                            else
                            {
                                // si pas de propriété, on considère quand même l'arg appliqué en mémoire
                                changed = true;
                                Console.WriteLine(
                                    $"{Timestamp()} Arg applied (in-memory): herostopkey={heroStopKeyChar}");
                            }
                        }
                        else
                        {
                            changed = true;
                            Console.WriteLine($"{Timestamp()} Arg applied (in-memory): herostopkey={heroStopKeyChar}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"{Timestamp()} Ignored invalid value for --herostopkey: {value}");
                    }

                    break;

                default:
                    // Option non reconnue : ignorer
                    Console.WriteLine($"{Timestamp()} Unknown arg: --{key}");
                    break;
            }
        }

        if (changed)
        {
            try
            {
                localSettings.Save();
                Console.WriteLine($"{Timestamp()} localSettings saved after applying args.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{Timestamp()} Failed saving localSettings: {ex.Message}");
            }
        }
    }

    static bool TrySetHeroStopKeyFromString(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        char c = char.ToUpperInvariant(value.Trim()[0]);
        if (char.IsLetterOrDigit(c))
        {
            heroStopKeyChar = c;
            heroStopVk = (byte)c; // VK for letters/digits = ASCII
            return true;
        }

        return false;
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