# Gorilla Menu

Gorilla Menu 0.2 is a world-space wrist plate for Windows PCVR builds of Gorilla Tag that support Unity Mono and BepInEx 5. The plate has a charcoal face, cyan frame, neon-pink buttons, side arrows, and dedicated Home and Disconnect positions. Its three categories use six rows per page.

The build includes a desktop-only first-person camera with adjustable FOV and reversible Day, Evening, and Night lighting for a local scene light. Gameplay controls are locked because the installed game APIs and a permitted session signal could not be verified. The Disconnect switch displays its unavailable state.

## Project

- [Build on macOS or Windows, install later, and remove](Documentation/Installation.md)
- [Controls and feature status](Documentation/FeatureGuide.md)
- [Verification results and Windows PCVR checklist](Documentation/Testing.md)
- [Plugin source](GorillaMenu/GorillaMenu.csproj)
- [Automated checks](Tests/GorillaMenu.Checks.csproj)

The Release DLL was compiled against reference assemblies. Game loading, headset positioning, desktop mirror output, and lighting still need validation on the installed Windows build.
