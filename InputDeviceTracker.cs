using Godot;

namespace InputRemapKit;

public enum ActiveInputDevice { KeyboardMouse = 0, Gamepad = 1 }

/// <summary>
/// Tracks which input device the player used last (keyboard/mouse vs gamepad) so UI can
/// swap prompt glyphs and gameplay code can decide when mouse aim should take over from
/// stick aim. Single source of truth — everything device-aware subscribes to
/// <c>DeviceChanged</c> rather than polling <see cref="Godot.Input"/> itself.
///
/// Portable addon copy: namespaced, dependency-free logging via the module's Log shim.
/// </summary>
public partial class InputDeviceTracker : Node
{
    private const string _moduleName = "InputDeviceTracker";

    // Below this, right-stick drift on a worn pad must not steal the active device from the mouse.
    private const float StickActivityThreshold = 0.3f;
    private const float MouseMotionThresholdSq = 4f;   // ignore sub-2px jitter

#nullable enable
    public static InputDeviceTracker? Instance { get; private set; }
#nullable restore

    [Signal] public delegate void DeviceChangedEventHandler(int device);

    public ActiveInputDevice ActiveDevice { get; private set; } = ActiveInputDevice.KeyboardMouse;

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public override void _Ready()
    {
        Log.RegisterModule(_moduleName, false);
        // Device detection must keep running while pause/menu overlays are up.
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true }:
            case InputEventMouseButton { Pressed: true }:
                _Set(ActiveInputDevice.KeyboardMouse);
                break;
            case InputEventMouseMotion motion when motion.Relative.LengthSquared() > MouseMotionThresholdSq:
                _Set(ActiveInputDevice.KeyboardMouse);
                break;
            case InputEventJoypadButton { Pressed: true }:
                _Set(ActiveInputDevice.Gamepad);
                break;
            case InputEventJoypadMotion joyMotion when Mathf.Abs(joyMotion.AxisValue) > StickActivityThreshold:
                _Set(ActiveInputDevice.Gamepad);
                break;
        }
    }

    private void _Set(ActiveInputDevice device)
    {
        if (device == ActiveDevice) return;
        ActiveDevice = device;
        EmitSignal(SignalName.DeviceChanged, (int)device);
        Log.Info(_moduleName, $"Active input device: {device}");
    }
}
