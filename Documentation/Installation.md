# Build and installation

## Dependencies

| Dependency | Purpose |
| --- | --- |
| .NET 10 SDK | Builds the project and runs the checks. The plugin targets .NET Standard 2.1. |
| Windows x64 PCVR copy of Gorilla Tag with a Unity Mono player | Provides the game runtime and matching Unity assemblies. Verify the game has a populated `Gorilla Tag_Data/Managed` folder and a .NET Standard 2.1-capable Unity runtime. |
| BepInEx 5 for Windows x64 Unity Mono | Loads the plugin and manages preferences. The reference build used 5.4.23.6. Verify loader compatibility with your installed game version before deploying. |
| A PCVR headset and two tracked controllers | The active stereo camera and Unity XR head, left hand, and right hand devices supply poses. The right trigger is the default select input. The optional right thumbstick turns pages. |

Use the build SDK from Microsoft and the loader from the project's release page. [Microsoft .NET SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) · [BepInEx 5 releases](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) · [BepInEx installation guide](https://docs.bepinex.dev/articles/user_guide/installation/index.html)

The managed build references `BepInEx.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.UIModule.dll`, `UnityEngine.UI.dll`, `UnityEngine.TextRenderingModule.dll`, `UnityEngine.AudioModule.dll`, `UnityEngine.XRModule.dll`, and `UnityEngine.VRModule.dll`. Unity Editor and game scripting assemblies are unnecessary for this build. Game-specific features require separate verification against the installed game DLLs. The mod has no additional runtime assets to copy.

## Build against your installed game

Use the game install location shown by your storefront. From the source root in PowerShell, set the path and run the build.

```powershell
$gameDir = 'D:\SteamLibrary\steamapps\common\Gorilla Tag'
dotnet build GorillaMenu/GorillaMenu.csproj -c Release "-p:GorillaTagDir=$gameDir"
```

The build reads the assemblies and writes `GorillaMenu/bin/Release/netstandard2.1/GorillaMenu.dll` inside the source tree. If you have a separate directory of references, pass `-p:GameManagedDir=<path>` and `-p:BepInExCoreDir=<path>`. Set `-p:UnityUiDir=<path>` only if the uGUI assembly lives elsewhere. A missing reference produces an error with the expected file path. Keep the game's own Unity and loader assemblies in the game runtime.

On macOS, use the arm64 .NET SDK and point the same MSBuild properties at local copies of the matching Windows game's assemblies and loader core. The compiled DLL is managed .NET Standard 2.1 code. Game and XR testing require the Windows PCVR setup.

## Install later

1. Confirm your game build, loader, and use case are permitted. Private room access alone does not establish permission to use a mod. [Another Axiom Fan Content & Mod Policy](https://www.gorillatagvr.com/fan-content-mod-policy) · [Gorilla Tag Code of Conduct](https://www.gorillatagvr.com/contact)
2. Set up a game-compatible BepInEx 5 installation using its official instructions, then verify BepInEx starts with that game build. Close the game before copying the plugin. [BepInEx installation guide](https://docs.bepinex.dev/articles/user_guide/installation/index.html)
3. Create `BepInEx/plugins/GorillaMenu/` and copy `GorillaMenu.dll` there. Keep one copy of the plugin DLL in the loader's plugin directory tree.
4. Start the game with PCVR active. In `BepInEx/LogOutput.log`, look for `Gorilla Menu initialized on Unity`. Open the menu with the left controller's Unity XR secondary button. The menu starts closed by default.
5. Run the [headset checklist](Testing.md#headset-checklist) in a permitted environment.

Preferences are saved in `BepInEx/config/dev.spectral.gorillamenu.cfg`. To recover a binding or adjust initial aim, close the game and edit `[Input]`. `LeftOpenButton` accepts `SecondaryButton`, `PrimaryButton`, `GripButton`, or `StickClick`. `RightSelectButton` accepts `Trigger`, `PrimaryButton`, or `SecondaryButton`. `AimPitch` adjusts the pointer angle. Set `OpenOnStart = true` in `[Interface]` to show the panel when the left controller first tracks.

The redesign reuses supported wrist and input preferences. Older preview settings can remain in the file and have no effect on the wrist plate.

## Troubleshoot

- If the plugin never initializes, check the first loader error in `BepInEx/LogOutput.log`. A missing Unity assembly or missing method calls for checking the build against the actual game's Managed directory.
- If initialization succeeds and the panel stays hidden, check that the headset is producing stereo output, game focus is active, and the left-hand device reports a tracked pose. Hold the left controller in front of your face and try the configured button again.
- If the panel is visible but the cursor misses, aim the right controller at the panel, release the trigger, and re-press it after tracking is stable. Adjust **Pointer pitch** or the configuration entry if the controller's grip pose points too far up or down.
- If the loader fails before reaching the plugin, use the loader's troubleshooting instructions for the installed game version. [BepInEx installation guide](https://docs.bepinex.dev/articles/user_guide/installation/index.html)

## Remove

Quit the game and delete `BepInEx/plugins/GorillaMenu/GorillaMenu.dll`. Keep `BepInEx/config/dev.spectral.gorillamenu.cfg` to reuse settings later, or remove that file to start fresh. This removal is specific to Gorilla Menu.
