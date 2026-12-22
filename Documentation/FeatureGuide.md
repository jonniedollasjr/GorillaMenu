# Controls and feature status

## Wrist plate

| Control | Action |
| --- | --- |
| Left secondary face button | Open or close the plate. The physical button depends on the XR controller. |
| Right-hand aim and trigger | Points at a control. Press and release on the same control to activate it. Hold and drag over a slider's right-hand track to adjust it. |
| Left and right wings | Move between **Basic Movement & Physics**, **Basic Utility & Visuals**, and **Settings**. |
| Prev, Next, or right thumbstick | Turn pages within the category. |
| Home | Open the category chooser. |
| Back | Return from option selection or reset confirmation. |
| Disconnect | Shows **Unavailable** until the installed game's supported single-player transition can be verified. |

**Menu Button** changes the left binding. **Select Button** offers trigger or either right face button. Settings page two reads grip and trigger status for both hands. Choose a mapping that fits your game bindings. Unity XR reads these inputs independently, so overlapping game bindings may also respond. [Unity XR input](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/XR.CommonUsages.html)

## Implementation report

| Requested feature | Status | Behavior or technical dependency |
| --- | --- | --- |
| World-space wrist plate, category wings, Home, paging and sliders | Implemented and compiled. PCVR test pending. | uGUI and Unity XR source. Hover, deliberate release, and drag capture drive the controls. |
| Platforms | Blocked by missing game integration. | Needs verified player collision, tracking, respawn, and session interfaces before enabling colliders under either hand. |
| Fly | Blocked by missing game integration. | Needs verified body movement ownership, physics cleanup, and session authorization. |
| Speed Boost and reset | Blocked by missing game integration. | The installed `GorillaLocomotion.Player` implementation and the named `maxJumpSpeed` and `jumpMultiplier` members were unavailable to inspect. |
| Low Gravity | Blocked by missing game integration. | The player Rigidbody and its interaction with the installed locomotion loop were unavailable to inspect. |
| No Slip | Blocked by missing game integration. | Needs the installed build's verified hand-slide and surface handling. |
| High Jump | Blocked by missing game integration. | Needs the verified push-off path and safe composition with speed boost. |
| Long Arms | Blocked by missing game integration. | Needs the installed rig hierarchy, controller tracking, and a reversible, permitted reach API. |
| Checkpoint | Blocked by missing game integration. | Needs an authorized local-player position API, a respawn signal, and a verified session boundary. |
| Disconnect | Blocked by missing game integration. | `NetworkSystem.Instance.ReturnToSinglePlayer()` or a supported equivalent could not be checked against the installed game. |
| First-Person Camera | Implemented and compiled. Windows XR output test pending. | Opt-in, non-stereo camera follows the stereo camera's pose. **Spectator FOV** is 40–105° vertical. The desktop XR mirror mode is restored when the feature stops. |
| Time of Day | Implemented and compiled. Game scene test pending. | Opt-in Day, Evening, and Night presets tint and dim a local directional light using its original values as the baseline. |
| Modded-session verification | Fail-closed behavior implemented. Game integration blocked. | The plate reports **Session Unverified / Gameplay Locked**. No `GameModeString` assumption authorizes an action. Room changes within one Unity scene require a verified game session signal. |

## Camera and lighting

**First-Person Camera** uses a separate Unity camera with its stereo target set to **None**. It changes the desktop mirror output while active and applies FOV exclusively to the spectator camera. The feature needs a compatible stereo camera and XR backend. A game-managed desktop camera or XR backend may take priority on the monitor. [Unity camera stereo target](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/Camera-stereoTargetEye.html) · [Unity XR desktop mirror modes](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/XR.GameViewRenderMode.html)

Choose a **Lighting Preset** and turn on **Time of Day**. The lighting feature prefers the assigned sun and otherwise uses the strongest enabled directional light in the active scene. Evening and Night lower that light's intensity. The feature adjusts live lighting and depends on a light that affects the scene's materials. The sky texture and baked maps retain their existing appearance. If there is no eligible light, the switch stays off and the footer displays the reason. [Unity scene render settings](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/RenderSettings.html)

Both effects begin off at launch. The plugin stops them on a Unity active scene change, loss of focus, loss of tracked XR head pose, configuration reset, or plugin shutdown. The spectator also stops when its source camera changes. Lighting releases the preset if the game changes the light while it is active. Restoration applies only to values the plugin still owns. Same-scene respawn and room hooks require the installed game API.

## Extend the menu

Register entries in `FeatureRegistry`. Each entry supplies a category, title, description, and control kind. The plate and navigation already handle page counts, blocked states, options, toggles, sliders, and actions. Keep game-specific hooks and their restoration with the feature that owns the change. A game integration needs verified local-player and session boundaries before exposing gameplay actions.
