# PAPERFORGE

A 2D top-down hand-painted paper-collage action roguelite built in **Unity 6 (C#)** for the **OOP & Data Structures for Game Development** assignment.

## Core Gameplay
- **Goal:** Stand inside all **3 Golden Wax Seals** (`0% -> 100%`) before the `02:00` timer runs out to summon and defeat **THE GREAT ERASER** (2-phase final boss).
- **Unique Auto-Reel Build:** Instead of manually swapping guns, your **Sticker Tape Reel** cycles automatically through stickers in a circular `Queue`. Place **Modifier** stickers (`x2 Double Stamp`, `Ember Wax`, `Paperclip Bounce`) before **Attack** stickers (`Pushpin Dart`, `Scissor Slash`, `Origami Crane`, `Ink Bomb`) to trigger combos.
- **Obstacles & Rules:**
  - **Spilled Glue Puddles** slow walking movement by 50% (can be dashed over).
  - **Washi-Taped Rulers** act as solid physical cover blocking enemies and enemy ink projectiles.
  - **Torn Paper Rifts** damage on contact and spawn waves of enemies.
  - **Overclock Rule:** Standing inside an active Golden Wax Seal boosts Sticker Reel speed by `+50%`, while drawing enemies faster.

## Controls
- **PC:** `WASD` / Arrow Keys to move, `SPACE` Origami Dash, `ESC` Pause, `M` Mute, `TAB` OOP & Data Structure Monitor, `1/2/3` + `ENTER` during Level-Up.
- **Mobile / Touch:** Left Virtual Joystick + Right Golden Dash Button.

## OOP & Data Structures Architecture
| System | OOP / Data Structure | Script |
| :--- | :--- | :--- |
| Damage & Pickups | Interfaces `IDamageable`, `ICollectible`, `IStickerAction`, `IObstacleEffect` | `Assets/Scripts/Interfaces/` |
| Entities & Enemies | `EntityBase` -> `SketcherPlayer`, `EnemyBase` -> `InkSpiderEnemy`, `FountainSpitterEnemy`, `StaplerBruteEnemy`, `GreatEraserBoss` | `Assets/Scripts/Entities/` |
| Polymorphic Stickers | `StickerBase` -> 4 Attack & 3 Modifier subclasses sharing `StickerCastContext` | `Assets/Scripts/Stickers/` |
| Arena Obstacles | `ObstacleBase` -> `GluePuddleObstacle`, `RulerBarrierObstacle`, `TornPaperRiftObstacle` | `Assets/Scripts/Obstacles/` |
| Auto-Cycling Reel | Circular `Queue<StickerBase>`, `Stack<List<StickerBase>>` (Undo), `Dictionary<string, int>` (Cast Stats) | `Assets/Scripts/DataStructures/StickerReelQueue.cs` |
| Object Pooling | `GenericObjectPool<T>` backed by `Queue<T>` (Projectiles, Enemies, Pickups, Ink VFX) | `Assets/Scripts/DataStructures/GenericObjectPool.cs` |
| Stage Escalation | `StageProgressionQueue` backed by `Queue<StageWaveConfig>` | `Assets/Scripts/DataStructures/WaveQueueData.cs` |
