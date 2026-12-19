# Apex Peaks — Unity 6 Project

Complete, ready-to-run 3D off-road hill-climbing game built in C# for **Unity 6 (`6000.0.75f1`)**.
Zero external assets or manual Inspector wiring required — `AutoBootstrap.cs` automatically builds the scene, camera, lighting, vehicle, terrain, weather, audio, and UI when you press **Play**.

## How to Open & Run Tomorrow
1. Open **Unity Hub** → **Add** → **Add project from disk** → select `d:\MyWork\rev-eng\ApexPeaksUnity`.
2. Open the project in **Unity 6 (`6000.0.75f1`)** (or any Unity 6.0 LTS version).
3. Press the **Play** button (works in any empty scene!).

## Controls
- **Gas:** `W` / `D` / `→` (or on-screen **GAS** pedal)
- **Brake / Reverse:** `S` / `A` / `←` (or on-screen **BRAKE** pedal)
- **Nitro:** `Shift` / `Space` (or **NITRO** button)
- **Air Pitch:** `Q` / `E` or `↑` / `↓`
- **Camera Switch:** `C` (Side Chase / Dynamic 3/4 / Low Follow)
- **Restart:** `R` | **Pause:** `Esc`

## Project Structure
- `Assets/Scripts/Core/AutoBootstrap.cs` — Auto-spawns the entire game on Play
- `Assets/Scripts/Core/GameManager.cs` — Game state machine & run lifecycle
- `Assets/Scripts/Core/SaveManager.cs` — `PlayerPrefs` JSON save system
- `Assets/Scripts/Data/GameData.cs` — 6 Worlds, 6 Vehicles, Surfaces, Upgrades, Paints
- `Assets/Scripts/Vehicle/VehicleBuilder.cs` — Procedural 3D vehicle meshes
- `Assets/Scripts/Vehicle/VehicleController.cs` — Suspension, grip, slope gravity, nitro, fuel, flip detection
- `Assets/Scripts/World/TerrainGenerator.cs` — Procedural terrain, props, coins, fuel cans, checkpoints, finish arch
- `Assets/Scripts/World/WeatherSystem.cs` — Particle-based Snow, Rain, Sandstorm & Ash Fall
- `Assets/Scripts/Camera/CameraFollow.cs` — 3 camera modes + Home/Garage turntable
- `Assets/Scripts/Audio/ProceduralAudio.cs` — Procedural RPM engine sound & SFX
- `Assets/Scripts/UI/UIManager.cs` — Full UI (Home, Worlds, Garage, Settings, HUD, Pause, Result)
