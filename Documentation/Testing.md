# Verification

## Environment and build

Development was on Apple Silicon macOS. The configured Steam library contained no Gorilla Tag install. The workspace and normal Unity locations supplied no game assemblies, Unity Editor, or game mod loader. The player's Unity version, locomotion members, network calls, rig hierarchy, and headset input bindings could therefore not be verified against a real installation.

The Release build used .NET SDK 10.0.405, the BepInEx 5.4.23.6 Windows x64 release, Unity 6000.2.9 reference modules from the BepInEx feed, and Unity's com.unity.ugui 3.0.0-exp.4 runtime source compiled as a reference. This checked public Unity camera, light, UI, and input API calls at compile time. Game output and native XR behavior remain pending. [BepInEx release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) · [Unity reference modules feed](https://nuget.bepinex.dev/packages/UnityEngine.Modules) · [Unity uGUI package metadata](https://packages.unity.com/com.unity.ugui)

| Check | Result |
| --- | --- |
| Release compile | Passed with zero warnings and errors. |
| Missing reference diagnostics | Passed. The project reports required paths and missing references. |
| Input edges, held button reconnect, stick dead zone and repeat | Passed in the portable checks. |
| Category arrows, Home, feature and options pagination, confirm and back | Passed in the portable checks. |
| Restoration after preset edits and concurrent value changes | Passed in the portable ownership checks. |
| Real BepInEx save, reload, debounce, reset, and legacy config retention | Passed against the loader reference in a temporary directory. |
| Gorilla Tag load, rendering, input, respawn and session changes | Pending a compatible Windows PCVR setup. |

Run the seven portable checks from the source root.

```text
dotnet run --project Tests/GorillaMenu.Checks.csproj -c Release
```

Pass `-p:BepInExCoreDir=<path>` to add the eighth check against the loader configuration API.

## Headset checklist

Use a compatible game build and a permitted test environment. Check the BepInEx log at the end of each group.

- [ ] **Initialization.** Start the game with the headset active. Confirm the log reports Gorilla Menu initialization once. Check that no startup exceptions appear.
- [ ] **Wrist plate and input.** Open with the default left binding. Check that the top Disconnect switch shows **Unavailable**, the cyan frame stays aligned, and the pink-bordered rows are readable as you turn your wrist. Check pointer hover, press and release, dragging a slider, releasing outside a button, and holding the trigger through controller reconnection.
- [ ] **Navigation.** Cycle all three categories with the wings. Browse both Settings pages with the stick and the visible controls. Confirm Home opens the category chooser. Cancel an option and cancel the reset confirmation. Change both bindings and check grip and trigger readings.
- [ ] **Session safety.** In a permitted test setup, check the session warning and each unavailable gameplay row, including Platforms, Fly, Speed Boost, Low Gravity, No Slip, High Jump, Long Arms, and Checkpoint. Verify activation attempts leave locomotion, colliders, and player transforms untouched. Check after respawn, scene change, and room change. The Disconnect switch should remain unavailable.
- [ ] **First-Person Camera.** Record the original desktop mirror mode. Enable the camera and compare the monitor with the headset. Set FOV to 40°, 70°, and 105° and confirm only the desktop view changes. Toggle off, then repeat while losing focus, changing scenes, and replacing the source camera. Confirm the desktop camera stops and the previous mirror mode returns. Check the game after same-scene respawn and room changes.
- [ ] **Time of Day.** Record the eligible light's color and intensity. Enable Day and switch to Evening and Night. Disable and compare both properties with their original values. Repeat after changing scenes, losing XR tracking, losing focus, disabling the plugin, and resetting settings. Check same-scene respawn, room changes, and a scene without an eligible light. If the game controls the same light, verify the mod yields when it detects the game's update.
- [ ] **Persistence.** Change bindings, FOV, preferred lighting preset, and wrist pose settings. Close and relaunch. Confirm values persist and both effects start off. Reset settings and check the next launch again.
- [ ] **Performance and cleanup.** Compare frame timing with the plate closed, open, and with the extra desktop camera active. Repeat enable and disable cycles and scene changes. Confirm there is one plate and at most one spectator camera. Remove the plugin and confirm the game and loader still initialize.

## Verify game integrations before changing the lock

Use the Managed directory from the exact Windows game build under test. Record the game build and Unity version from the loader log. Inspect the shipped game DLLs for the local locomotion component, its player-owned Rigidbody and push-off and slide behavior, the rig and controller components, the supported single-player transition, and a trustworthy modded-session classification. Confirm how the session and local rig change during joining, leaving, and respawning before enabling any feature that writes game state. A mode label containing `MODDED` is insufficient evidence by itself.
