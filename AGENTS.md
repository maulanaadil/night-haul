# Night Haul — agent notes

Unity **6000.3.31f1**, URP (mobile), Input System, Test Framework. One scene: `Assets/NightHaul/Scenes/Game.unity`.
Design brief: `docs/game-brief.md`.

## Layout

- `Assets/NightHaul/Core` — plain C# rules (round, scoring, damage, ghost brain). No `UnityEngine` references; keep it that way so Fusion can drive it later.
- `Assets/NightHaul/Game` — MonoBehaviours: input, player, items, ghosts, world, UI.
- `Assets/NightHaul/Editor` — project setup, scene baker (materials, mesh merging, light bake), art import, build scripts.
- `Assets/NightHaul/Art/ThirdParty` — downloaded CC0/MIT art and fonts. `Art/Generated` and `Scenes/Game/` — bake output. Don't hand-edit any of them.
- `Assets/StreamingAssets/ThirdPartyNotices.txt` — sources and licences of all third-party art; ships in the build.
- `Assets/NightHaul/Tests/EditMode` / `PlayMode` — tests.

There is one scene. `GameSession` opens on the main menu (`RoundPhase.Waiting`); `BeginRound` starts the clock. Play again skips the menu.
Set `GameSession.OpenMenu = false` before loading to go straight into a round, and `WithStandIn = true` for the computer-controlled teammate (tests do both). A solo round is played alone.

- `Game/World/MenuStage.cs` the view behind the menu · `Game/UI/MainMenu.cs`, `PauseMenu.cs`, `ResultsScreen.cs`, `SettingsPanel.cs`, `Hud.cs` one file per screen
- `Game/UI/UiTheme.cs` colours, fonts, panels · `UiIcons.cs` icons drawn in code · `UiFactory.cs` buttons and labels
- Create room and Join with code are switched off until Photon is connected.

The scene is generated. Change it in code, then re-bake. Don't hand-edit `Game.unity`.

- `Game/World/HousePlan.cs` the floor plan: three storeys (basement −1, ground 0, upstairs 1), 16 rooms, the stairwell. Everything else reads it
- `HouseShell.cs` floors, walls, windows · `HouseStairs.cs` both flights and their rails · `HouseExterior.cs` roof, chimney, porch · `HouseYard.cs` garden, street, van
- `HouseFurniture.cs` ground floor · `HouseUpstairs.cs` · `HouseBasement.cs` · `FurniturePieces.cs` the pieces they share, hiding spots included
- `Game/World/HouseDecay.cs` what makes it abandoned: dust sheets, rubble, webs, blood, candles, dead trees
- `Game/World/HouseRot.cs` what the damp did: stained ceilings, puddles, peeling paper, fungus, roots, hair, the covered guest. Tables of places at the top; nothing has a collider
- `HouseLighting.cs` lamps · `HouseDecay.Candles` where the candles stand, `BurntOut` the ones that give no light · `LootVisuals.cs` item models · `HouseBuilder.cs` item places, player, teammate
- `Editor/PaletteBuilder.cs` materials and tints · `Editor/LightingBaker.cs` sky, post-processing, probes, bake quality, occlusion culling
- `Editor/WallpaperPainter.cs` printed wallpaper, `PaintedWoodPainter.cs` trim and outside boards; each covers a fixed number of metres
- `Editor/MouldPainter.cs` mould, ceiling stains, puddles, scratches, loose hair

Characters are generated too, during the bake, into `Art/Generated`:

- `Editor/MoverFigureBuilder.cs` the players' body, plus the first-person hands; sculpted with `SoftSculpt.cs`. Moved by `Game/Players/MoverFigure.cs`
- `Editor/GhostFigureBuilder.cs` the kuntilanak: Rocketbox head and hands, generated gown and hair. Moved by `Game/Ghosts/GhostFigure.cs`
- `Editor/GhostPainter.cs`, `DecayPainter.cs` textures painted in code (skin, gown, hair, webs, damp, blood)
- `Core/GhostKind.cs` the three kuntilanak (Putih, Merah, Hitam), their speeds and senses; `PaletteBuilder.GhostLooks` dyes the gown for each
- `Core/PlayerColors.cs` the 12 player colours and who wears which; `Game/UI/ColorPicker.cs` the picker in the main menu and pause menu

What the house does by itself is in `Game/World/Haunting.cs` (steps overhead, knocks, falls, whispers, lamps that die, the figure in `Apparition.cs`); `Core/HauntDeck.cs` picks what and when.
It keeps quiet while a real ghost is near, never hurts anyone and never makes a noise ghosts hear. Keep it that way.
`LightFlicker.cs` lamps fail near a ghost, `FlashlightBeam.cs` cuts out in danger (at most about three times a second, for photosensitive players), `Rat.cs`, `RockingChair.cs`, `Restless.cs` (fan, chandelier), `DustInBeam.cs`.
`GameSession.Haunted = false` before loading switches it all off; tests do, except `HauntingTests`.
Things that move must not be static: keep them out of `World`, or skip them in `LightingBaker.MarkStatic` like the rocking chair.

First-person hands are on the `FirstPerson` layer with their own light, so the flashlight doesn't burn them out.
Menu **Night Haul > Preview Characters** takes studio shots of both characters without a bake.

The ghosts' voices are real CC0 recordings, made into `Art/ThirdParty/FSD50K` by `Tools/make_voices.py`. It lists several takes per voice; the first is used. Run it, then re-bake.
Footsteps and the front door are real CC0 recordings too, cut by `Tools/make_steps.py` from the same collection. Several cuts per floor (`StepWood-1`, `-2`...); add or remove numbers freely, the bake picks up what is there.
`Game/Players/Footsteps.cs` chooses them with `HousePlan.SurfaceAt`, and makes each step a noise for the ghosts. A new hard-floored room must be listed there.
Knocks, falls, whispers, rats and creaks are cut the same way by `Tools/make_haunts.py`.
The heartbeat and wind are synthesised during the bake into `Art/Generated/Audio`: `Editor/Audio/HauntSounds.cs` has the recipes, `SoundTrack.cs` the instrument, `AudioBaker.cs` the import settings.
`Game/Ghosts/GhostVoice.cs` decides when a ghost speaks, `DangerSense.cs` plays the heartbeat. Small effects (grabs, clicks) are made at run time in `SoundBank.cs`.

Mould is part of the surfaces: `PaletteBuilder.GrowMould` puts it in each material's detail map with a strength per material. It adds no draw calls, so change those numbers before adding stain cards.
Wall mould climbs from the floor and hangs from the ceiling, so its texture is exactly one storey high. Pass `place` to `HouseParts.Box` for pieces of a wall, or the pattern restarts at every door.
New see-through marks and small props belong in the material list in `LightingBaker.LimitFlashlightShadows`.

How ghosts think is in `Core/GhostBrain.cs`, their numbers in `GhostTuning.cs` and `GhostKind.cs`: they stay in a room and wander around it before they move on (`PatrolRoute.cs`, `StaySeconds`), keep mostly to their own storey (`GhostKinds.HomeStorey`), follow sounds, guess where you were heading, stare at hiding places near a clue and come back to it later. Someone hidden is never seen or touched; the HUD promises that, so keep it.
What they hear is in `NoiseRules` (walking 3.5 m, running 7.5 m, crouching nothing; a floor in between counts 2.5 times). A ghost that starts a chase calls the others.
Nobody dies without a warning: a ghost kills only during a chase, and a chase starts with a gasp and `NoticeSeconds` of staring, except when she finds someone she has just lost. Bumping into her in the dark is survivable. Keep it that way; without it most deaths feel random.
When a ghost arrives on schedule and someone is inside, `Game/Ghosts/GhostArrival.cs` lets her in at the front door. She stands still for `ArrivalPauseSeconds`, then looks in a room near theirs. The door slams and holds players for `FrontDoorShutSeconds` (`Game/World/FrontDoor.cs`). `SpawnGhost` alone, as tests use it, never touches the door.
The front door is not under `World`: it moves, so it is neither static nor in the nav mesh, and ghosts pass through it.

Round tuning (time, target, ghost timing) is in `Core/RoundConfig.cs`. To move the first ghost, change `FirstGhostDelaySeconds` there; no re-bake needed.
The flashlight decides how dark the game feels: its reach and falloff are in `FlashlightBeam.cs`, its width in `HouseBuilder.BuildPlayer`. Change those before the lamps.
How dark the house is: ambient, candles, moon and fog in `HouseLighting.cs`; contrast, tint and vignette in `LightingBaker.AddVolume`. Don't darken with `postExposure`: it dims the flashlight too.
Players can shift the brightness (`GameSettings.Brightness`, applied by `Game/World/ScreenBrightness.cs`). 0 is the baked look, untouched; judge the light at 0.
After any change to the light, run the screenshots. With the flashlight on, loot, doorways and hiding spots must be easy to see; with it off (the `*-dark` pictures), doorways must still show.
Light: `Game/Players/FlashlightBeam.cs` dims the flashlight up close, `DarkAdaptedEyes.cs` brightens the view under the bed.
What the local player carries moves to the `FirstPerson` layer, so the hands' light shows it instead of the flashlight.

Furniture models have no colliders. Each is paired with an invisible `Solid` box, which is what the nav mesh, sight checks and physics use.
Candles are baked. Only the hall, kitchen and landing ceiling lights, flashlights, ghost glows and the faint light under the bed (`DarkAdaptedEyes.cs`) are real-time.
Keep every baked light at least 15 cm from walls and furniture. `HouseLighting.ClearOfWalls` moves candle lights off the walls by itself, but not off furniture. One that almost touches a surface throws stray bright patches around the room, in new places on each bake.
Speed on phones: occlusion culling hides the rooms and storeys out of view, with walls, floors, ceilings and stairs as the things that hide. It needs `com.unity.modules.umbra` in `Packages/manifest.json`; without it the Editor still culls but builds silently don't.
`LightingBaker.LimitFlashlightShadows` stops small and finely modelled things from casting flashlight shadows; the shadow distance is in `ProjectSetup.cs`.
The visible steps have no colliders; an invisible ramp over each flight carries players, loot and the nav mesh.
Hanging cloth (`ProceduralMesh.Curtain`) has its own back. Don't use `_Cull 0` for cloth: the back side would be lit wrongly and look black.
Tests find rooms and hiding spots from the plan and the scene (`Hideout("Pantry")`, `InFrontOf(spot)`), not from fixed positions. `StoreyTests` covers the stairs and ghosts on other floors.

## Commands

Close the Editor first; batch mode can't open a project that is already open.

```sh
U=/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity

# Re-bake the scene, materials, project settings and light (about 2 minutes). Needs graphics: no -nographics.
$U -batchmode -quit -projectPath . -executeMethod NightHaul.EditorTools.SceneBaker.Rebuild -logFile -

# The same without baked light, for trying out a layout (about 15 s). Bake properly before committing.
$U -batchmode -quit -projectPath . -executeMethod NightHaul.EditorTools.SceneBaker.RebuildUnlit -logFile -

# Tests (no -quit with -runTests). Exit code 0 = all passed.
$U -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
$U -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml -logFile Logs/playmode.log

# Screenshots (2400x1080) to .context/screenshots. Needs graphics: no -nographics.
$U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter NightHaul.Tests.ScreenshotTour -testResults Logs/shots.xml -logFile Logs/shots.log

# Make the ghosts' voices again (needs ffmpeg). With --all DIR it writes every take to listen to.
python3 Tools/make_voices.py

# Cut the footsteps and the front door again (needs ffmpeg). Give it a folder to write there and listen first.
python3 Tools/make_steps.py

# Cut the knocks, whispers and other house sounds again (needs ffmpeg). Same options.
python3 Tools/make_haunts.py

# Download the Poly Haven models and textures again (needs ffmpeg; skips files that exist)
python3 Tools/fetch_assets.py

# After moving walls or changing the occlusion settings: checks that culling never hides anything in view. Needs graphics.
$U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter NightHaul.Tests.OcclusionTests -testResults Logs/occlusion.xml -logFile Logs/occlusion.log

# Android APK -> Builds/Android/NightHaul.apk
$U -batchmode -nographics -quit -projectPath . -buildTarget Android -executeMethod NightHaul.EditorTools.BuildScripts.BuildAndroid -logFile Logs/android.log
adb install -r Builds/Android/NightHaul.apk
adb shell monkey -p com.example.nighthaul -c android.intent.category.LAUNCHER 1

# iOS Simulator: Unity writes an Xcode project to Builds/iOS-Simulator, then xcodebuild builds it unsigned
$U -batchmode -nographics -quit -projectPath . -buildTarget iOS -executeMethod NightHaul.EditorTools.BuildScripts.BuildIOSSimulator -logFile Logs/ios.log
xcodebuild -project Builds/iOS-Simulator/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Debug \
  -sdk iphonesimulator -derivedDataPath Builds/xcdd CODE_SIGNING_ALLOWED=NO build
xcrun simctl install booted Builds/xcdd/Build/Products/Debug-iphonesimulator/NightHaul.app
xcrun simctl launch booted com.example.nighthaul
```

`BuildIOSDevice` writes a device Xcode project to `Builds/iOS-Device`. Signing is left empty on purpose.

```sh
# Web -> Builds/Web. Needs Web Build Support for this Unity version.
$U -batchmode -nographics -quit -projectPath . -buildTarget WebGL -executeMethod NightHaul.EditorTools.BuildScripts.BuildWeb -logFile Logs/web.log

# Serve it to this computer and to phones on the same Wi-Fi; prints both links. A plain file server won't do: the files are gzipped.
python3 Tools/serve_web.py
```

The web build has its own page, `Assets/WebGLTemplates/NightHaul/index.html`: loading bar, error messages, and a "turn your phone" notice, because iPhones don't let a page lock the rotation.
Its textures are ASTC like the phone apps', but smaller, to keep the download near 85 MB (`ArtImporter.ForDownload`). Computers without ASTC support unpack them, which takes more memory.
For itch.io, zip the contents of `Builds/Web` with `index.html` at the top level. The page text and settings are in `docs/itch-page.md`, the cover in `docs/images/cover.png`.
On the web `Touchscreen.current` is always set; use `Application.isMobilePlatform` to tell phones from computers. Browsers have no low-pass filter, so ghosts don't sound muffled behind walls.

## Play in the Editor

Open `Assets/NightHaul/Scenes/Game.unity` and press Play. Click the Game view to capture the mouse.

| Key | Action |
|---|---|
| WASD, mouse | move, look |
| Shift | run |
| C / Ctrl | crouch: slow, but ghosts can't hear you |
| E / right-click | grab, drop, deliver, hide, come out |
| Q / left-click | shove, or throw what you carry |
| F | flashlight |
| L | leave in the van |
| Tab | next view while spectating |
| Esc | free the cursor |

To use the touch controls, switch them on in the pause menu, or use the Device Simulator.

## Rules

- Commits and PR titles follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/): `feat:`, `fix:`, `docs:`, `test:`, `chore:`. No attribution lines.
- The repository is public. No personal details, local paths or keys in files, commits or PRs; commit with a GitHub no-reply address.
- Baked files are large. Commit them once, when the look is final, not after every bake.
- Downloaded art must be free for commercial use without sign-in (CC0 or public domain first, MIT if needed). Add it to `Tools/fetch_assets.py` and `ThirdPartyNotices.txt`. No Asset Store. Voices, footsteps and doors are recordings under the same licences (voices of adults only, list all of them in the notices); other sounds are synthesised.
- No Fusion, Vivox or accounts yet. Don't add a networking abstraction in advance.
- Bundle ID stays `com.example.nighthaul`. Never commit `Library/`, `Temp/`, `Builds/`, licences or signing details.
- Don't write `.cs` files into `Assets/` while a batch Unity process is running; it compiles half-written files.
