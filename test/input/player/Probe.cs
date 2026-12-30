// The Unity side of test/input.mjs, in a Linux player on a virtual X display. The legacy Input class of a player reads
// real X events, so this script sends them with XTest and writes what Unity reports. test/input/player/run builds it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

public class Probe : MonoBehaviour {
    [DllImport("libX11.so.6")] static extern IntPtr XOpenDisplay(string name);
    [DllImport("libX11.so.6")] static extern int XSync(IntPtr display, int discard);
    [DllImport("libX11.so.6")] static extern ulong XStringToKeysym(string name);
    [DllImport("libX11.so.6")] static extern byte XKeysymToKeycode(IntPtr display, ulong keysym);
    [DllImport("libXtst.so.6")] static extern int XTestFakeKeyEvent(IntPtr display, uint code, int press, ulong delay);
    [DllImport("libXtst.so.6")] static extern int XTestFakeButtonEvent(IntPtr display, uint button, int press, ulong delay);
    [DllImport("libXtst.so.6")] static extern int XTestFakeMotionEvent(IntPtr display, int screen, int x, int y, ulong delay);
    [DllImport("libXtst.so.6")] static extern int XTestFakeRelativeMotionEvent(IntPtr display, int x, int y, ulong delay);

    static readonly KeyCode[] Codes = Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>().Distinct().OrderBy(k => (int)k).ToArray();
    static readonly string[] Axes = { "Horizontal", "Vertical", "Fire1", "Jump", "Mouse X", "Mouse Y", "Mouse ScrollWheel", "Submit", "Cancel", "Nope" };
    static readonly string[] Buttons = { "Fire1", "Fire2", "Fire3", "Jump", "Submit", "Cancel", "Nope" };
    static readonly string[] Some = { "w", "left shift", "space", "mouse 0", "return" };

    static IntPtr display;
    readonly List<string> events = new List<string>();
    int asked;

    [RuntimeInitializeOnLoadMethod]
    static void Begin() { new GameObject("probe").AddComponent<Probe>(); }

    static string Arg(string name) {
        var a = Environment.GetCommandLineArgs();
        return a[Array.IndexOf(a, name) + 1];
    }
    static string Num(double v) => double.IsNaN(v) ? "\"NaN\"" : v.ToString("R", CultureInfo.InvariantCulture);
    static string Json(object v) {
        switch (v) {
            case null: return "null";
            case bool b: return b ? "true" : "false";
            case string s: return "\"" + string.Concat(s.Select(c => c < 32 || c == '"' || c == '\\' ? "\\u" + ((int)c).ToString("x4") : c.ToString())) + "\"";
            case float f: return f.ToString("R", CultureInfo.InvariantCulture);
            case double d: return Num(d);
            case Enum e: return Convert.ToInt64(e).ToString();
            case Vector2 a: return Json(new[] { a.x, a.y });
            case Vector3 a: return Json(new[] { a.x, a.y, a.z });
            case Rect r: return Json(new[] { r.x, r.y, r.width, r.height });
            case IDictionary map: return "{" + string.Join(",\n", map.Keys.Cast<object>().Select(k => Json(k.ToString()) + ":" + Json(map[k]))) + "}";
            case IEnumerable list: return "[" + string.Join(",", list.Cast<object>().Select(Json)) + "]";
            case IConvertible n: return Num(n.ToDouble(CultureInfo.InvariantCulture));
            default: return Json(v.ToString());
        }
    }

    static void Key(string sym, bool down) {
        var code = XKeysymToKeycode(display, XStringToKeysym(sym));
        if (code == 0) throw new Exception("no key " + sym);
        XTestFakeKeyEvent(display, code, down ? 1 : 0, 0);
        XSync(display, 0);
    }
    static void Button(uint button, bool down) { XTestFakeButtonEvent(display, button, down ? 1 : 0, 0); XSync(display, 0); }
    static void Move(int x, int y) { XTestFakeMotionEvent(display, -1, x, y, 0); XSync(display, 0); }

    // The same numbers in the same order as State of test/input/app/main.blood.
    static List<float> State() {
        var row = new List<float>();
        foreach (var test in new Func<KeyCode, bool>[] { Input.GetKey, Input.GetKeyDown, Input.GetKeyUp }) {
            var on = Codes.Where(k => k != KeyCode.None && test(k)).ToList();
            row.Add(on.Count);
            row.AddRange(on.Select(k => (float)(int)k));
        }
        foreach (var name in Axes) { row.Add(Input.GetAxis(name)); row.Add(Input.GetAxisRaw(name)); }
        Func<bool, float> bit = b => b ? 1 : 0;
        foreach (var name in Buttons) { row.Add(bit(Input.GetButton(name))); row.Add(bit(Input.GetButtonDown(name))); row.Add(bit(Input.GetButtonUp(name))); }
        for (var i = 0; i < 7; i++) { row.Add(bit(Input.GetMouseButton(i))); row.Add(bit(Input.GetMouseButtonDown(i))); row.Add(bit(Input.GetMouseButtonUp(i))); }
        var p = Input.mousePosition; var d = Input.mousePositionDelta; var s = Input.mouseScrollDelta;
        row.AddRange(new[] { p.x, p.y, d.x, d.y, s.x, s.y, bit(Input.anyKey), bit(Input.anyKeyDown), (float)(int)Cursor.lockState });
        foreach (var name in Some) { row.Add(bit(Input.GetKey(name))); row.Add(bit(Input.GetKeyDown(name))); row.Add(bit(Input.GetKeyUp(name))); }
        row.Add(Input.inputString.Length);
        row.AddRange(Input.inputString.Select(c => (float)c));
        return row;
    }

    void Mark(string name) { events.Add(name); }
    void LateUpdate() { if (asked > 0) Mark("LateUpdate"); }
    void OnApplicationQuit() { Mark("OnApplicationQuit"); }

    IEnumerator Start() {
        var output = Arg("-probeOut");
        Time.captureDeltaTime = 1f / 60;
        display = XOpenDisplay(null);
        var values = Values();
        for (var i = 0; i < 10; i++) yield return null;

        // The script: "frame op arguments" lines. The state of a frame is read, then its events go out.
        var script = File.ReadAllLines(Arg("-probeScript")).Select(l => l.Split(' ')).ToLookup(l => int.Parse(l[0]));
        var total = script.Max(g => g.Key) + 15;
        var frames = new List<List<float>>();
        for (var f = 0; f < total; f++) {
            frames.Add(State());
            foreach (var e in script[f]) switch (e[1]) {
                case "key": Key(e[2], e[3] == "1"); break;
                case "button": Button(uint.Parse(e[2]), e[3] == "1"); break;
                case "wheel": Button(uint.Parse(e[2]), true); Button(uint.Parse(e[2]), false); break;
                case "move": Move(int.Parse(e[2]), int.Parse(e[3])); break;
                // A locked cursor reads movement, and an absolute XTest move would arrive as movement too.
                case "rel": XTestFakeRelativeMotionEvent(display, int.Parse(e[2]), int.Parse(e[3]), 0); XSync(display, 0); break;
                case "reset": Input.ResetInputAxes(); break;
                case "scale": Time.timeScale = float.Parse(e[2], CultureInfo.InvariantCulture); break;
                case "lock": Cursor.lockState = (CursorLockMode)int.Parse(e[2]); break;
            }
            yield return null;
        }
        Time.timeScale = 1;
        Input.ResetInputAxes();
        yield return null;

        // Which names does GetKey take.
        var candidates = new List<string>();
        foreach (var k in Codes) candidates.Add(k.ToString().ToLowerInvariant());
        candidates.AddRange("abcdefghijklmnopqrstuvwxyzAQZ0123456789-=!@#$%^&*()_+[]{};':\",./<>?\\|`~".Select(c => c.ToString()));
        for (var i = 0; i <= 25; i++) { candidates.Add("mouse " + i); candidates.Add("joystick button " + i); candidates.Add("joystick 1 button " + i); candidates.Add("[" + i + "]"); candidates.Add("f" + i); }
        candidates.AddRange(new[] { "up", "down", "left", "right", "[+]", "[-]", "[*]", "[/]", "[.]", "enter", "equals", "[=]", "right shift", "left shift", "right ctrl",
            "left ctrl", "right alt", "left alt", "right cmd", "left cmd", "right super", "left super", "right meta", "left meta", "right windows", "alt gr",
            "page up", "page down", "numlock", "caps lock", "scroll lock", "menu", "print screen", "sys req", "break", "help", "power", "euro", "undo",
            "compose", "world 0", "world 95", "joystick 16 button 19", "joystick 17 button 0", "Space", "Escape", "esc", "control", "shift", "", "mouse", "f" });
        var valid = new Dictionary<string, bool>();
        foreach (var name in candidates.Distinct()) { try { Input.GetKey(name); valid[name] = true; } catch { valid[name] = false; } }

        // Which KeyCodes and names does one key give.
        var keys = new Dictionary<string, object>();
        var symbols = new List<string>();
        symbols.AddRange("abcdefghijklmnopqrstuvwxyz0123456789".Select(c => c.ToString()));
        for (var i = 1; i <= 12; i++) symbols.Add("F" + i);
        symbols.AddRange(new[] { "Up", "Down", "Left", "Right", "Shift_L", "Shift_R", "Control_L", "Control_R", "Alt_L", "Alt_R", "Super_L", "Super_R", "Menu",
            "KP_Enter", "KP_Add", "KP_Subtract", "KP_Multiply", "KP_Divide", "KP_Equal", "Num_Lock", "Caps_Lock", "Scroll_Lock", "Print", "Pause",
            "Insert", "Delete", "Home", "End", "Prior", "Next", "BackSpace", "Tab", "Return", "Escape", "space", "minus", "equal", "bracketleft",
            "bracketright", "backslash", "semicolon", "apostrophe", "grave", "comma", "period", "slash" });
        var pad = new[] { "KP_0", "KP_1", "KP_2", "KP_3", "KP_4", "KP_5", "KP_6", "KP_7", "KP_8", "KP_9", "KP_Decimal" };
        for (var numlock = 0; numlock < 2; numlock++) {
            foreach (var sym in numlock == 0 ? symbols.Concat(pad) : pad.AsEnumerable()) {
                Key(sym, true);
                yield return null;
                keys[(numlock == 0 ? "" : "numlock ") + sym] = new object[] {
                    Codes.Where(k => k != KeyCode.None && Input.GetKey(k)).Select(k => (int)k).ToArray(),
                    valid.Where(p => p.Value && Input.GetKey(p.Key)).Select(p => p.Key).ToArray() };
                Key(sym, false);
                yield return null;
                if (sym == "Num_Lock" || sym == "Caps_Lock") { Key(sym, true); Key(sym, false); yield return null; }
                Input.ResetInputAxes();
                yield return null;
            }
            Key("Num_Lock", true); Key("Num_Lock", false);
            yield return null; yield return null;
        }

        // Application events, the log callback and quitting. The first Quit is refused.
        Application.logMessageReceived += (condition, stack, type) => Mark("log " + type + " " + condition);
        Application.logMessageReceivedThreaded += (condition, stack, type) => Mark("threaded " + condition);
        Application.onBeforeRender += () => { if (asked > 0) Mark("onBeforeRender"); };
        Debug.Log("one"); Debug.LogWarning("two"); Debug.LogError("three");
        Application.wantsToQuit += () => { Mark("wantsToQuit"); return asked > 1; };
        Application.quitting += () => {
            Mark("quitting playing=" + Application.isPlaying);
            var text = new Dictionary<string, object> { ["values"] = values, ["frames"] = frames, ["valid"] = valid, ["keys"] = keys, ["events"] = events };
            File.WriteAllText(output, Json(text) + "\n");
        };
        asked = 1; Mark("Quit"); Application.Quit(); Mark("after Quit");
        yield return null; yield return null;
        asked = 2; Mark("Quit"); Application.Quit(); Mark("after Quit");
    }

    Dictionary<string, object> Values() {
        var v = new Dictionary<string, object> {
            ["Application.platform"] = Application.platform, ["Application.isEditor"] = Application.isEditor, ["Application.isPlaying"] = Application.isPlaying,
            ["Application.isFocused"] = Application.isFocused, ["Application.isBatchMode"] = Application.isBatchMode, ["Application.isMobilePlatform"] = Application.isMobilePlatform,
            ["Application.isConsolePlatform"] = Application.isConsolePlatform, ["Application.IsPlaying"] = Application.IsPlaying(gameObject),
            ["Application.unityVersion"] = Application.unityVersion, ["Application.version"] = Application.version, ["Application.companyName"] = Application.companyName,
            ["Application.productName"] = Application.productName, ["Application.identifier"] = Application.identifier, ["Application.cloudProjectId"] = Application.cloudProjectId,
            ["Application.absoluteURL"] = Application.absoluteURL, ["Application.installerName"] = Application.installerName, ["Application.installMode"] = Application.installMode,
            ["Application.sandboxType"] = Application.sandboxType, ["Application.genuine"] = Application.genuine, ["Application.genuineCheckAvailable"] = Application.genuineCheckAvailable,
            ["Application.HasProLicense"] = Application.HasProLicense(), ["Application.HasUserAuthorization"] = Application.HasUserAuthorization(UserAuthorization.WebCam),
            ["Application.dataPath"] = Application.dataPath, ["Application.streamingAssetsPath"] = Application.streamingAssetsPath,
            ["Application.persistentDataPath"] = Application.persistentDataPath, ["Application.temporaryCachePath"] = Application.temporaryCachePath,
            ["Application.systemLanguage"] = Application.systemLanguage, ["Application.runInBackground"] = Application.runInBackground,
            ["Application.targetFrameRate"] = Application.targetFrameRate, ["Application.backgroundLoadingPriority"] = Application.backgroundLoadingPriority,
            ["Application.backButtonLeavesApp"] = Application.backButtonLeavesApp,
            ["Application.internetReachability"] = Application.internetReachability,
            ["Application.GetStackTraceLogType"] = new[] { LogType.Error, LogType.Assert, LogType.Warning, LogType.Log, LogType.Exception }.Select(t => (object)Application.GetStackTraceLogType(t)).ToArray(),
            ["Application.CanStreamedLevelBeLoaded"] = new object[] { Application.CanStreamedLevelBeLoaded(0), Application.CanStreamedLevelBeLoaded(9), Application.CanStreamedLevelBeLoaded("Nope") },
            ["SystemInfo.operatingSystem"] = SystemInfo.operatingSystem, ["SystemInfo.operatingSystemFamily"] = SystemInfo.operatingSystemFamily,
            ["SystemInfo.deviceName"] = SystemInfo.deviceName, ["SystemInfo.deviceModel"] = SystemInfo.deviceModel, ["SystemInfo.deviceType"] = SystemInfo.deviceType,
            ["SystemInfo.deviceUniqueIdentifier"] = SystemInfo.deviceUniqueIdentifier, ["SystemInfo.unsupportedIdentifier"] = SystemInfo.unsupportedIdentifier,
            ["SystemInfo.processorType"] = SystemInfo.processorType, ["SystemInfo.processorModel"] = SystemInfo.processorModel,
            ["SystemInfo.processorManufacturer"] = SystemInfo.processorManufacturer, ["SystemInfo.processorCount"] = SystemInfo.processorCount,
            ["SystemInfo.systemMemorySize"] = SystemInfo.systemMemorySize, ["SystemInfo.supportsInstancing"] = SystemInfo.supportsInstancing,
            ["SystemInfo.supportsShadows"] = SystemInfo.supportsShadows, ["SystemInfo.supportsComputeShaders"] = SystemInfo.supportsComputeShaders,
            ["SystemInfo.supports2DArrayTextures"] = SystemInfo.supports2DArrayTextures, ["SystemInfo.supports3DTextures"] = SystemInfo.supports3DTextures,
            ["SystemInfo.npotSupport"] = SystemInfo.npotSupport, ["SystemInfo.graphicsUVStartsAtTop"] = SystemInfo.graphicsUVStartsAtTop,
            ["SystemInfo.supportsAudio"] = SystemInfo.supportsAudio, ["SystemInfo.supportsAccelerometer"] = SystemInfo.supportsAccelerometer,
            ["SystemInfo.supportsGyroscope"] = SystemInfo.supportsGyroscope, ["SystemInfo.supportsVibration"] = SystemInfo.supportsVibration,
            ["SystemInfo.supportsLocationService"] = SystemInfo.supportsLocationService,
            ["Screen.width"] = Screen.width, ["Screen.height"] = Screen.height, ["Screen.dpi"] = Screen.dpi, ["Screen.safeArea"] = Screen.safeArea,
            ["Screen.cutouts"] = Screen.cutouts.Length, ["Screen.msaaSamples"] = Screen.msaaSamples, ["Screen.currentBackbufferMSAASamples"] = Screen.currentBackbufferMSAASamples,
            ["Screen.brightness"] = Screen.brightness, ["Screen.orientation"] = Screen.orientation, ["Screen.sleepTimeout"] = Screen.sleepTimeout,
            ["Screen.autorotate"] = new[] { Screen.autorotateToPortrait, Screen.autorotateToPortraitUpsideDown, Screen.autorotateToLandscapeLeft, Screen.autorotateToLandscapeRight },
            ["SleepTimeout"] = new[] { SleepTimeout.NeverSleep, SleepTimeout.SystemSetting },
            ["Cursor.lockState"] = Cursor.lockState, ["Cursor.visible"] = Cursor.visible,
            ["Display"] = new object[] { Display.displays.Length, Display.main.active, Display.main.renderingWidth, Display.main.renderingHeight,
                Display.main.requiresBlitToBackbuffer, Display.main.requiresSrgbBlitToBackbuffer, Display.RelativeMouseAt(new Vector3(10, 20, 3)) },
            ["Input.mousePresent"] = Input.mousePresent, ["Input.touchSupported"] = Input.touchSupported, ["Input.touchPressureSupported"] = Input.touchPressureSupported,
            ["Input.stylusTouchSupported"] = Input.stylusTouchSupported, ["Input.multiTouchEnabled"] = Input.multiTouchEnabled,
            ["Input.simulateMouseWithTouches"] = Input.simulateMouseWithTouches, ["Input.touchCount"] = Input.touchCount, ["Input.touches"] = Input.touches.Length,
            ["Input.compositionString"] = Input.compositionString, ["Input.imeIsSelected"] = Input.imeIsSelected, ["Input.imeCompositionMode"] = Input.imeCompositionMode,
            ["Input.compositionCursorPos"] = Input.compositionCursorPos, ["Input.compensateSensors"] = Input.compensateSensors, ["Input.deviceOrientation"] = Input.deviceOrientation,
            ["Input.acceleration"] = Input.acceleration, ["Input.accelerationEventCount"] = Input.accelerationEventCount, ["Input.accelerationEvents"] = Input.accelerationEvents.Length,
            ["Input.penEventCount"] = Input.penEventCount, ["Input.GetLastPenContactEvent"] = new object[] { Input.GetLastPenContactEvent().contactType, Input.GetLastPenContactEvent().pressure },
            ["Input.GetJoystickNames"] = Input.GetJoystickNames().Length, ["Input.IsJoystickPreconfigured"] = Input.IsJoystickPreconfigured("x"),
        };
        Input.compass.enabled = true; Input.gyro.enabled = true; Input.gyro.updateInterval = 0.5f;
        v["Compass"] = new object[] { Input.compass.enabled, Input.compass.magneticHeading, Input.compass.trueHeading, Input.compass.headingAccuracy, Input.compass.rawVector, Input.compass.timestamp };
        var g = Input.gyro;
        v["Gyroscope"] = new object[] { g.enabled, new[] { g.attitude.x, g.attitude.y, g.attitude.z, g.attitude.w }, g.gravity, g.rotationRate, g.rotationRateUnbiased, g.userAcceleration, g.updateInterval };
        Input.location.Start();
        var l = Input.location.lastData;
        v["LocationService"] = new object[] { Input.location.status, Input.location.isEnabledByUser, l.latitude, l.longitude, l.altitude, l.horizontalAccuracy, l.verticalAccuracy, l.timestamp };
        Input.location.Stop();
        // With no pen, these change nothing. Display.main.Activate() stays out: it resized the window to the monitor.
        Input.ClearLastPenContactEvent();
        Input.ResetPenEvents();
        // The Editor raises nothing here, so the player records it.
        try { Input.GetAccelerationEvent(0); v["Input.GetAccelerationEvent"] = "no error"; } catch (Exception e) { v["Input.GetAccelerationEvent"] = e.Message.Split('\n')[0]; }
        v["after"] = new object[] { Input.penEventCount, Input.GetLastPenContactEvent().contactType };
        // What a setter keeps.
        Screen.orientation = ScreenOrientation.LandscapeLeft; Screen.sleepTimeout = SleepTimeout.SystemSetting; Screen.brightness = 0.5f; Screen.autorotateToPortrait = true;
        Cursor.visible = false;
        Input.multiTouchEnabled = false; Input.simulateMouseWithTouches = false; Input.compensateSensors = true; Input.imeCompositionMode = IMECompositionMode.On; Input.compositionCursorPos = new Vector2(3, 4);
        Application.targetFrameRate = 30; Application.backgroundLoadingPriority = ThreadPriority.High; Application.backButtonLeavesApp = true; Application.runInBackground = true;
        Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.Full);
        v["set"] = new object[] { Screen.orientation, Screen.sleepTimeout, Screen.brightness, Screen.autorotateToPortrait, Cursor.visible, Input.multiTouchEnabled,
            Input.simulateMouseWithTouches, Input.compensateSensors, Input.imeCompositionMode, Input.compositionCursorPos, Application.targetFrameRate,
            Application.backgroundLoadingPriority, Application.backButtonLeavesApp, Application.runInBackground, Application.GetStackTraceLogType(LogType.Warning) };
        Cursor.visible = true;
        Application.targetFrameRate = -1;
        Input.multiTouchEnabled = true; Input.simulateMouseWithTouches = true;
        Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.ScriptOnly);
        return v;
    }
}
