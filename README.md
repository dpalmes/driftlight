# Driftlight

A small top-down arcade game made in Unity 6 with C#. Your light is your health and it fades over time. Collect embers to keep it going, and dash through the shades that hunt you in the dark.

**Controls:** WASD or the arrow keys to move, Space to dash.

## Building

```bash
./build.sh
```

This finds the newest Unity installed through Unity Hub and runs it in batch mode. It creates the materials, config and scene, makes a WebGL build, then copies the build into `../gamedev-portfolio/public/builds/driftlight/`. You can also open the project in the Unity editor and use **Driftlight → Build WebGL**.

You need **Unity 6** installed with the **Web Build Support** module.

## Tests

```bash
./test.sh
```

This runs 14 edit-mode tests (Unity Test Framework / NUnit). They cover the difficulty curve, the light meter, and the object pool's guarantee that it never creates new objects during play. The game logic lives in its own assembly (`Driftlight.asmdef`) so the tests can reference it.

## CI

`.github/workflows/ci.yml` uses [GameCI](https://game.ci) to run the tests and then the WebGL build on every push to `main`. The build is uploaded as a downloadable artifact. Both jobs are skipped until the repository has `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` secrets.

## How it's put together

| File | What it shows |
| --- | --- |
| `Game.cs` | Builds the whole scene in code (no hand-wired Inspector references), runs the game states (title, playing, over), spawning and collisions, and draws the score display |
| `Player.cs` | Acceleration-based movement, a dash with cooldown and invulnerability, a circular arena boundary, and light that flickers |
| `Shade.cs` | Enemies that chase the player while keeping space between each other, so they read as a crowd |
| `ObjectPool.cs` | A fixed-size pool: nothing is created or garbage collected during play (on WebGL that would cause stutters) |
| `Rules.cs` | The difficulty curve and light meter, with no scene dependencies so they're easy to test |
| `GameConfig.cs` | All the tuning numbers in one data asset (`Assets/Resources/GameConfig.asset`), so designers can rebalance without touching code |
| `GameInput.cs` | Works with either of Unity's input systems |
| `Editor/DriftlightBuild.cs` | Builds from the command line, keeps the shader variants the game needs, and sets compression that works on any static host |
| `WebGLTemplates/Responsive` | A loading page that fills whatever frame it's embedded in, instead of Unity's fixed 960×600 |
