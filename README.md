# InputRemapKit (Godot C# addon)

Runtime input rebinding for Godot 4 / C#: rebind keyboard and mouse-button
actions, detect conflicts, reset to defaults, and persist overrides — all on top
of Godot's built-in `InputMap`. Also ships a last-used-device tracker (keyboard/
mouse vs gamepad) for prompt-glyph and aim-assist style logic. Dependency-free
(`GD.Print` logging, own config file).

## Files

| File | Role |
|------|------|
| `InputRemapManager.cs` | Autoload singleton with the rebinding API. |
| `InputDeviceTracker.cs` | Autoload singleton that tracks the last-used input device. |
| `Log.cs` | Internal `GD.Print` logging shim. |

## Install

The repository is private, so whoever installs it needs access to
`repo.billbert.co`.

As a submodule, if you want `git pull` to bring updates:

```bash
git submodule add git@repo.billbert.co:yalt/InputRemapKit.git addons/InputRemapKit
```

Or copy the folder into `res://addons/InputRemapKit/`. There is no build step and no
dependencies, so a plain copy works exactly as well and is easier to edit in
place — which the porting caveats below assume you may want to.

If you already committed the folder inline, `git rm -r --cached addons/InputRemapKit`
first; `git submodule add` refuses a path that is already in the index.

## Setup

1. Copy/clone this folder to `res://addons/InputRemapKit/`.
2. Register the autoload (Project Settings → Autoload):
   ```
   InputRemapManager = "*res://addons/InputRemapKit/InputRemapManager.cs"
   ```

That's it — it works out of the box. On startup it snapshots your current
`InputMap` as the defaults and applies any saved overrides from
`user://input_bindings.cfg`.

## Which actions are rebindable?

By default it **auto-discovers** every action in your project's Input Map, minus
the built-in `ui_*` actions. To curate the list, set either export on the autoload
node (in the scene, or from a subclass):

- `RebindableActionsOverride : string[]` — explicit list; overrides auto-discovery.
- `DisplayNameOverrides : Dictionary` — per-action labels (`"action" -> "Label"`).
  Actions not listed get a prettified name (`move_left` → `Move Left`).

## API

```csharp
using InputRemapKit;

var mgr = InputRemapManager.Instance;

foreach (string action in mgr.RebindableActions)
    GD.Print($"{mgr.GetDisplayName(action)} = {mgr.GetCurrentEvent(action)?.AsText()}");

// Apply a new binding (from a captured InputEvent in your rebind UI)
string conflict = mgr.GetConflictingAction(newEvent, excludeAction: action);
if (conflict == null)
    mgr.RemapAction(action, newEvent);   // saves + emits BindingChanged(action)

mgr.ResetAction("jump");
mgr.ResetAllActions();
```

`BindingChanged(string actionName)` fires whenever a binding changes — connect to
it to refresh your controls UI and any on-screen key hints.

## Device tracking

Register the second autoload to track whether the player last used keyboard/
mouse or a gamepad (Project Settings → Autoload):

```
InputDeviceTracker = "*res://addons/InputRemapKit/InputDeviceTracker.cs"
```

It listens on `_Input` and flips `ActiveDevice` on any keypress, mouse click,
mouse motion past a small dead zone, joypad button press, or joypad axis motion
past a dead zone — then emits `DeviceChanged`:

```csharp
using InputRemapKit;

var tracker = InputDeviceTracker.Instance;

tracker.DeviceChanged += device =>
{
    var active = (ActiveInputDevice)device;
    GD.Print($"Active device is now: {active}");
    // e.g. swap prompt glyphs, or let mouse aim override stick aim
};

if (tracker.ActiveDevice == ActiveInputDevice.Gamepad)
    ShowGamepadPrompts();
```

## Notes / scope

- Persists keyboard (`InputEventKey`, physical keycode preferred) and mouse-button
  (`InputEventMouseButton`) events. Joypad events aren't serialized (extend
  `SerializeEvent`/`DeserializeEvent` if you need them).
- No `[GlobalClass]`, so no host-project type collisions.

## Porting caveats

None beyond Godot's `InputMap` and `user://input_bindings.cfg`. Ships two
autoloads — `InputRemapManager` for rebinding and `InputDeviceTracker` for
last-used-device. They are independent; register either or both.
`DeviceChanged` passes the device as an `int` because Godot signals cannot
carry a C# enum — cast to `ActiveInputDevice` at the receiving end.

