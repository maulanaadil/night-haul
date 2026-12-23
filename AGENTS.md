# Night Haul — agent notes

Unity **6000.3.31f1**, URP (mobile), Input System, Test Framework. One scene: `Assets/NightHaul/Scenes/Game.unity`.
Design brief: `docs/game-brief.md`.

## Layout

- `Assets/NightHaul/Core` — plain C# rules (round, scoring, damage, ghost brain). No `UnityEngine` references; keep it that way so Fusion can drive it later.
- `Assets/NightHaul/Game` — MonoBehaviours: input, player, items, ghosts, world, UI.
- `Assets/NightHaul/Editor` — project setup, scene baker, build scripts.
- `Assets/NightHaul/Tests/EditMode` / `PlayMode` — tests.

The scene is generated. Change `Game/World/HouseBuilder.cs` (or `Editor/SceneBaker.cs` for materials), then re-bake. Don't hand-edit `Game.unity`.

## Commands

Close the Editor first; batch mode can't open a project that is already open.

```sh
U=/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/MacOS/Unity

# Re-bake the scene, materials and project settings
$U -batchmode -nographics -quit -projectPath . -executeMethod NightHaul.EditorTools.SceneBaker.Rebuild -logFile -

# Tests (no -quit with -runTests). Exit code 0 = all passed.
$U -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
$U -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml -logFile Logs/playmode.log

# Screenshots (2400x1080) to .context/screenshots. Needs graphics: no -nographics.
$U -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter NightHaul.Tests.ScreenshotTour -testResults Logs/shots.xml -logFile Logs/shots.log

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

## Play in the Editor

Open `Assets/NightHaul/Scenes/Game.unity` and press Play. Click the Game view to capture the mouse.

| Key | Action |
|---|---|
| WASD, mouse | move, look |
| Shift | run |
| C / Ctrl | crouch |
| E / right-click | grab, drop, deliver, hide, come out |
| Q / left-click | shove, or throw what you carry |
| F | flashlight |
| L | leave in the van |
| Tab | next view while spectating |
| Esc | free the cursor |

To use the touch controls, switch them on in the pause menu, or use the Device Simulator.

## Rules

- No Asset Store or downloaded assets. Placeholder shapes and synthesised sounds only.
- No Fusion, Vivox or accounts yet. Don't add a networking abstraction in advance.
- Bundle ID stays `com.example.nighthaul`. Never commit `Library/`, `Temp/`, `Builds/`, licences or signing details.
- Don't write `.cs` files into `Assets/` while a batch Unity process is running; it compiles half-written files.
