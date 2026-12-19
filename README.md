# Omar From Hell (CSC-317 Final Project)

3D stealth and prank game built in Unity 6.6 (`6000.6.10f1`) with URP and C#.

## Team (Omar from hell)
- **Ali Ahmed Ali Ali** (`320240193`) - 55%: 3D cutaway house map, lighting and shadows, URP materials, procedural 3D props (`BuildLathe`, `EscapeExitDoor`), character animations, dynamic 3D orbit camera, and final build integration.
- **Mohamed Ashraf** (`320240221`) - 45%: 7-state enemy AI (`EnemyAI` vision cone, raycast occlusion, hearing), player movement and click navigation, prank system and burst physics, Arabic HUD, and audio/video playback.

## Game Overview
You play as **Om Omar** sneaking around **Omar Farag's** 4-floor cutaway house (Basement, 1F, 2F, 3F). Collect 5 prank items scattered across the rooms, set up all 5 pranks without getting caught, hide in closets or move between floors to lose Omar, unlock the Dining Room exit door, and escape before the 5-minute timer runs out or you lose all 3 lives.

## Main Features
- **3D Cutaway House:** Four playable floors (`OmarFaragHouse.unity`) built from 3D primitives, imported character models, furniture props, and procedurally generated 3D lathe items.
- **Lighting & Materials:** Real-time Directional Light with soft shadows, per-room interior Point Lights, dynamic red/green exit light, and distinct URP materials per room (bathroom tiles, hallway floor tiles, basement brick, parquet wood, carpets).
- **Dynamic Camera (`CameraFollow`):** Perspective camera (`FOV 38`) that tracks the player, zooms/shakes on pranks, and supports user-controlled 3D orbit (Right-Click + Drag), zoom (Mouse Scroll), and reset (`R`).
- **Animations & Physics Effects:** Bobbing/rotating pickups, walk/sprint stride animation, prank setup and slip/hop reactions, 24 gravity-simulated 3D burst cubes, catch beat-up animation, and closet hide transitions.
- **Stealth AI (`EnemyAI`):** 7 states (`Patrol`, `Suspicious`, `Chase`, `InvestigateLKP`, `Search`, `InspectCloset`, `Return`) using FOV angle checks, `Physics.Raycast` line-of-sight occlusion, and floor-based hearing.
- **Arabic UI & Media:** Egyptian Arabic HUD using Unity 6 TextCore with `Almarai-Bold.ttf`, item silhouette slots, looping background music with volume ducking, voice clips, synthesized sound effects, and reaction/caught/ending videos.

## Controls
| Input | Action |
| :--- | :--- |
| `W / A / S / D` or Arrow Keys | Move in 3D (left/right and room depth) |
| `Left Shift` | Sprint (faster speed, louder footsteps) |
| Left-Click | Click-to-move, pick up items, set pranks, use closets/stairs/exit |
| `E` | Interact with nearby item, prank spot, closet, stairs, or exit door |
| Right-Click + Drag | Orbit the 3D camera |
| Mouse Scroll | Zoom camera in or out |
| `R` | Reset camera angle and zoom |
| `Space` | Skip current video |
| `Esc` | Pause / resume |

## Scripts (`Assets/Scripts/`)
- `GameManager.cs`: Scene bootstrap, timer, lives, score, prank count, closet intro, and respawns.
- `PlayerController.cs`: 3D keyboard movement, sprint, raycast click navigation, floor travel, and inventory.
- `EnemyAI.cs`: 7-state patrol/chase/search AI, vision raycasting, hearing, prank response, and catch logic.
- `PrankSystem.cs`: Definitions for the 5 pranks, setup/reaction routines, and 3D burst cube physics.
- `HouseInteractables.cs`: Pickup items, procedural `BuildLathe` meshes, floor portals, hiding closets, and exit door.
- `CharacterRig.cs`: Procedural character animations and `CameraFollow` 3D orbit/zoom camera.
- `GameHUD.cs`: Menus, Arabic HUD, task list, item silhouettes, exit sign, and hover cursor.
- `MediaManager.cs`: Background music ducking, voice audio, synthesized Foley effects, and MP4 video player.

## How to Run

### Unity Editor
1. Install **Unity Hub** and **Unity 6.6 (`6000.6.10f1`)** with Windows Build Support.
2. Clone the repository:
   ```bash
   git clone https://github.com/Ali-Kassem-AK/omarfromhell.git
   ```
3. In Unity Hub, click **Add -> Add project from disk** and select the cloned `omarfromhell` folder.
4. Open `Assets/Scenes/MainMenu.unity` (or `Assets/Scenes/OmarFaragHouse.unity`) and press **Play** (`Ctrl + P`).

### Windows Build
1. Open **File -> Build Profiles** in Unity.
2. Make sure all 4 scenes are included: `MainMenu`, `LevelSelection`, `CharacterInspection`, and `OmarFaragHouse`.
3. Select **Windows (x86_64)**, click **Build**, and run the generated `.exe`.
