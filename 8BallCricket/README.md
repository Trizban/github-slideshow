# 8 Ball Cricket

Portrait 3D cricket game for Android. Unity 6.3 LTS, C#, Built-in render pipeline.
**Status: Phase 1 (playable prototype).** You bat; the computer bowls; chase a target in 8 legal balls.

## Open and play

1. In Unity Hub choose **Add > Add project from disk** and pick this `8BallCricket` folder.
   The project names version `6000.3.0f1`. Any 6000.3 patch is fine: accept the version prompt.
   Include the **Android Build Support** module.
2. On first open, `ProjectConfigurator` sets portrait, IL2CPP, ARM64, the scene list and the input mode.
   If the Console asks for one Editor restart, do it.
3. Open `Assets/_Project/Scenes/Match.unity` (menu **8 Ball Cricket > Open Match Scene**).
4. In the Game view choose a **1080x1920** portrait size and press **Play**. The mouse acts as a finger.

To play on a phone: **File > Build Profiles > Android > Switch Platform**, connect the phone with USB
debugging on, then **Build And Run**.

## Controls

| Action | Result |
|---|---|
| Tap | Start, or play again |
| Hold and drag | Aim. Up = straight, right = off side, left = leg side, down = behind |
| Longer drag | More power. Past about half power the ball goes in the air, and the timing window shrinks |
| Lift finger | Swing. Ideal moment is 0.12 s before the ball reaches the bat |

Early shots drag to leg and go up; late shots slice to off and stay down.

## Folders

```
Assets/_Project/
  Scenes/Match.unity         one GameObject: GameManager
  Settings/                  GameSettings, Delivery_Fast, Lit.mat, Trail.mat
  Scripts/Simulation/        ball flight, delivery solver, shot rules, swipe maths (no scene access)
  Scripts/Core/              GameManager (builds and wires everything), GameSettings
  Scripts/Match/             MatchManager (ball-by-ball flow), ScoreManager (rules), MatchSettings
  Scripts/Batting/           BattingController, BatsmanView, PlaceholderBatsman
  Scripts/Bowling/           BowlingController, DeliveryProfile, BowlerView, PlaceholderBowler
  Scripts/Ball/              BallPhysicsController
  Scripts/Cameras/ Input/ UI/ World/
  Editor/                    ProjectConfigurator
  Tests/EditMode/            unit tests
Tools/HeadlessCheck/         runs the game code without Unity (see Testing)
Tools/PreviewApk/            builds the preview APK
```

## Scene hierarchy

Only `GameManager.cs` is attached by hand, and the scene already has it. Its Inspector slots are Settings,
Lit Material and Trail Material (all assigned), plus two optional character prefabs.
It creates the rest when you press Play:

```
GameManager
  Stadium                 StadiumManager
    Sun, Outfield, Pitch, Rope, Wall, StrikerStumps, BowlerStumps, PitchMarker
  Batsman (placeholder)   PlaceholderBatsman
  Bowler (placeholder)    PlaceholderBowler > BallSocket
  Ball                    BallPhysicsController, TrailRenderer
  InputManager, BowlingController, BattingController, CameraManager, MatchManager
  MatchCamera             Camera, AudioListener
  UIManager               Canvas, CanvasScaler (1080x1920, match width)
```

There are **no Rigidbodies or Colliders**, on purpose. A fast ball moves about half a metre per frame and
tunnels through thin colliders, and shot timing needs an exact, repeatable arrival time. `BallSimulator` steps
the ball at 240 Hz with gravity, drag, swing, bounce, friction, spin and roll; predictions run the same code.

## Tuning

Select `Settings/GameSettings.asset`. Most useful: Batting > *Perfect / Good / Contact Window*, *Swing Seconds*,
*Max Exit Speed*; Match > *Min / Max Target*. Pace, length and line are in `Delivery_Fast.asset`.

## Replacing the placeholder players

1. Import a rigged character and make a prefab of it.
2. Write a component deriving from `BatsmanView` (or `BowlerView`) and add it to the prefab. Implement its methods
   by driving your Animator. Two rules matter: `Swing` must have the bat at `contactPoint` after exactly
   `secondsToContact`, and the bowler must call `RaiseReleased()` on the release frame with `BallSocket` in the hand.
3. Drag the prefab into GameManager's **Batsman Prefab** or **Bowler Prefab** slot.

World layout: striker's stumps at the origin, bowler's stumps at z = 20.12, off side is +X.

## Testing

**In Unity:** Window > General > Test Runner > EditMode > Run All.

**Without Unity** (.NET 8 SDK), from `Tools/HeadlessCheck`:

```
dotnet run -c Release -- test
dotnet run -c Release -- play 100        # a bot plays whole matches by touch
```

This compiles the real game scripts against a small stand-in for the engine. It catches logic errors, stalls and
balance problems. It does not test Unity itself, rendering, or a device.

**By hand, on the first run:**

- [ ] Console has no errors; tapping starts the match
- [ ] The bat follows the drag direction before the ball arrives
- [ ] PERFECT, GOOD, EARLY, LATE and MISS all appear
- [ ] Ground shots score 0 to 4, long well-timed drags can go for 6
- [ ] Not swinging gets you bowled by some full, straight balls
- [ ] WIDE and NO BALL add a run without using up a ball
- [ ] The match ends on reaching the target, after 8 legal balls, or at 3 wickets
- [ ] On the phone: steady 60 fps, HUD clear of the notch

## Preview APK (no Unity needed)

`Tools/PreviewApk/build.sh` packages the same game scripts as an Android app, `Builds/8BallCricket-preview.apk`.
The C# runs as WebAssembly inside a WebView and three.js does the drawing. It is for trying the gameplay on a phone;
the real game is the Unity build. `node test.js <apk> <dir>` plays a match from the APK's files in Chromium.

## Known limits of Phase 1

- No fielders, so no catches or run-outs: runs come from how far the ball travels.
- One bowling style, right-handed batsman and right-arm bowler only, no LBW or free hits.
- Primitive characters, plain ground, no sound.

Next is Phase 2: named shots, eight bowling styles, left/right hands, and the player's own bowling innings.
