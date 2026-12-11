# s1lly v1.5.7 - FIXED Multi-File Template

This is the blank GUI template, renamed to **s1lly** and fixed so you can actually tell if it started.

## What I fixed

The log kept saying `Loading [MyTemplate 1.0.0]` / `Loading [s1lly]` but never `[MyTemplate] LOADED` / `[s1lly] LOADED`.
`Debug.Log` can be filtered out of `LogOutput.log`, so Awake now logs with BepInEx's own Logger too:

```csharp
Logger.LogInfo("[s1lly] LOADED - s1lly v1.5.7 - press Y (left) or F1 to toggle");
```

That line shows up in `LogOutput.log` as `[Info : s1lly] [s1lly] LOADED - s1lly v1.5.7...`
If you see it, Awake ran and the plugin actually started.
If you still only see `Loading [s1lly 1.4.9]` and no LOADED line, the DLL in `BepInEx\plugins` is stale / in the wrong Gorilla Tag folder — check its date.

## Files

| File | What it does |
|---|---|
| `Plugin.cs` | Awake / Update / F1 / Y only. |
| `Gui.cs` | THE GUI FILE: menu, buttons, < PREV / NEXT >, purple + white theme. |
| `Mods.cs` | THE MOD LIST. Defines `ModEntry`. 10 mods. |
| `ModLogic.cs` | `ApplyMods()` + Player reflection. |
| `Movement.cs` | Speed Boost, Super Jump, Moon Jump, Long/Short Arms, Low/High Gravity, No Clip, Slide Boost. |
| `Visual.cs` | FOV Boost, Full Bright, Night Vision, Rainbow Hands, FPS Display, PC Overlay, Crosshair, Hide HUD. |
| `S1LLYMenu.csproj` | Compiles ALL 6 files above. Builds `s1lly.dll`. |

All 6 files are `partial class Plugin` in namespace `S1LLYMenu`, GUID `com.s1lly.publicmenu120`, version 1.5.7.
17 mods, all wired (9 Movement + 8 Visual). No OnGUI, no mouse-click code.

## Build

1. Copy all 6 `.cs` files + `S1LLYMenu.csproj` into ONE clean folder (not Downloads).
2. Delete `Class1.cs`, delete `bin` / `obj`.
3. Do NOT add the old 121-mod s1lly files, `Template.cs`, or a `(1)` copy.
4. Build, check `bin\Debug\s1lly.dll` is fresh (today's date), copy it to `Gorilla Tag\BepInEx\plugins` — delete any old `s1lly.dll` / `MyTemplate.dll` there first.
5. Delete `BepInEx\LogOutput.log` before you launch, so the next log is fresh.
6. Launch, join a Modded Casual lobby, press Y (left) or F1 to toggle, search the log for `s1lly`.
   - You should see: `Loading [s1lly 1.5.7]` AND `[Info : s1lly] [s1lly] LOADED - s1lly v1.5.7`

## v1.4.5 change

F1 was not reaching s1lly (no `F1 pressed` in the log, even though LOADED was there). The menu now auto-shows as soon as you are in a lobby — no F1 needed. Press F1 / hold Y to hide it.

## v1.4.6 change

You don't have to hold Y anymore. Y is a toggle: press Y once, menu shows and stays. Press Y again, it hides. Same for F1.

## v1.4.7 change

With WalkSim the menu was showing as just a circle, because there is no VR hand so it was built right at the camera. Now, with no VR hand, the menu is placed 0.8m in front of the camera so you see the full list.

## v1.4.8 diagnostic

Menu still didn't show in 1.4.7 even though Update runs and the room was joined. This version logs DIAG every 5 seconds (Tagger null / In lobby, menu exists?) and logs Building menu / DONE, so the log will show exactly where it stops.

## v1.4.9 change

Fixed the toggle bug: Y and F1 now toggle the same single menuVisible flag, so pressing Y once really hides the menu, pressing it again shows it. Also, a BuildMenu failure now logs with Logger.LogError, so it will actually appear in LogOutput.log.

## v1.5.0 change

DIAG never appeared even though Update running did, so Update() was throwing after the heartbeat and hiding it. Update() is now wrapped in try/catch and logs any exception as [s1lly] Update EXCEPTION, so the next log will show what is killing it.

## v1.5.1 change - THE ROOT CAUSE

Update EXCEPTION was: InvalidOperationException - you are trying to read Input using UnityEngine.Input, but you switched active Input handling to Input System package. Input.GetKeyDown(KeyCode.F1) threw every frame, killing Update() before DIAG / menu build, so the menu could never show. Fixed: F1 is now read from UnityEngine.InputSystem.Keyboard.current.f1Key, InputLegacyModule reference removed, Unity.InputSystem reference added. Legacy UnityEngine.Input must never be used in this project.

## v1.5.2 change - menu in your hand, AviatorGT layout

The menu was stuck in front of the camera even in VR, because the placement check had (!yHeld && Camera.main != null) and Y is a toggle now, so yHeld is false almost always. Fixed: in VR the menu now attaches to your left hand (0.15m above it, facing you). WalkSim/PC with no VR hand still gets the menu 0.8m in front of the camera. Layout is now like the AviatorGT screenshot, but purple/white: Disconnect button on top, FPS under the title, < > arrows on the sides instead of PREV/NEXT at the bottom.

## v1.5.3 change - pointer circle on your right hand

Press Y (toggle) and the menu is on your LEFT hand. Your RIGHT hand now has a small white circle on it - a normal local GameObject, not networked, so only you can see it. Touch buttons with that circle to press them (that is exactly where the press check reads your hand). The circle only shows in VR when the menu is visible, and hides when the menu is hidden or in WalkSim/PC with no VR hand.

## v1.5.4 change - medium menu, mods fixed, 12 more mods (29 total)

Menu was too big: the whole menu is now scaled to 0.7 (medium). Mods not working: Player reflection now tries fields AND properties, public AND non-public, and scans all loaded assemblies for GorillaLocomotion.Player instead of only Assembly-CSharp by name, so renamed / private fields no longer silently kill every movement mod. It also logs one '[s1lly] Player check: instance=..., maxJumpSpeed=...' line, so the log shows if Player / its fields exist. Jump mods were else-if (one blocked the others) - now they stack, strongest wins. New wired mods: Fly (hold right trigger to fly where you look), Super Speed, Giant Mode, Tiny Mode, No Gravity, Slow Motion, Fast Motion, Ice Physics, Dark Mode, Big Hands, Small Hands, Invisible Hands. Giant/Tiny, Slow/Fast, Dark Mode and the hand mods use Transform / Time / RenderSettings directly, not Player fields, so they work even if Player fields change.

## v1.5.5 change - header text was garbled

Your screenshot showed the top of the menu as tiny overlapping lines. Cause: Status, FPS and Page were 3 lines only 0.035 apart, but the text is ~0.10 tall, so they printed on top of each other. Fixed: Disconnect at the top, then ONE title line, then ONE combined 'FPS: 72 | PAGE 1/4 - Movement' line, with smaller header text and proper spacing. Side < > arrows also got much bigger labels so you can actually see them.

## v1.5.6 change - mods did nothing in the stump

Menu showed, buttons turned white, but nothing happened. Cause: Update() returned early when GorillaTagger was null (stump / main menu), before ApplyMods() ever ran - mods only applied after joining a room. Fixed: ApplyMods() now runs in the stump too, so FOV Boost, Full Bright, FPS Display, Crosshair etc. work right away, and movement mods work as soon as Player exists. Also: toggling a mod now logs '[s1lly] Speed Boost = ON' with Logger (not just Debug.Log), and if a movement mod is on but Player is null it logs '[s1lly] Movement mod ON but Player is null - join a Modded room first' once, instead of failing silently.

## v1.5.7 change - desktop mouse arrow

On desktop / WalkSim you could not click the buttons at all - pressing only worked with the VR right hand. Fixed: a little white arrow (two cubes in a > shape, no font needed) now follows your mouse on the menu. Press Esc in WalkSim first to unlock the mouse, move the arrow over a button, left-click to press it. The mouse is read with UnityEngine.InputSystem.Mouse (legacy Input throws in this game), the click is raycast onto the menu plane, and it uses the same CheckPresses as VR, so toggling works the same. The arrow only shows on desktop with no VR hand, when the menu is visible, and only you can see it.
