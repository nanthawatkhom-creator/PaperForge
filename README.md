# PAPERFORGE

<p align="center">
  <img src="docs/images/cover.png" alt="PAPERFORGE Cover" width="520" />
</p>

**PAPERFORGE** เป็นเกม Action Wave Roguelite สไตล์ไดโอรามากระดาษ (Paper-Diorama) พัฒนาด้วย **Unity 6 (URP)** และภาษา **C#** โดยประยุกต์ใช้หลักการ **Object-Oriented Programming (OOP)** และ **Data Structures** ในการขับเคลื่อนระบบเกมหลักทั้งหมด

- **Play on itch.io (WebGL):** https://nanthawatkhom-creator.itch.io/paperforge

---

## ข้อมูลผู้จัดทำ (Team Member)

| รายการ | ข้อมูล |
| --- | --- |
| **ชื่อ-นามสกุล** | นันธวัฒน์ คมคาย |
| **รหัสนักศึกษา** | 1680703905 |
| **Section** | GI161 / 229B |

---

## วิธีควบคุม (Controls)

| ปุ่มควบคุม | การทำงาน |
| --- | --- |
| `W A S D` | เดิน (Walk) |
| `Shift + W A S D` | วิ่ง (Run) |
| `Left Click` | ฟาดพู่กันคอมโบ 3 จังหวะ (3-Hit Ink Brush Blade + 3rd Hit Wave) |
| `Q` | **Ink Flash Slash** — พุ่งฟันผ่านศัตรูพร้อมร่างเงาและระเบิดหมึกย้อนหลัง |
| `E` | **Sumi-e Gravity Seal** — กางวงเวทหมึกรวบศัตรู ณ ตำแหน่งเมาส์และประทับตราครั่งจากฟ้า |
| `R` | **Grand Ink Eclipse** — ท่าไม้ตาย Anime Cut-In + อาณาเขตสุริยุปราคาและเสาพู่กัน |
| `Space` | พุ่งหลบ (Origami Dash) |
| `Z / C` | หมุนมุมกล้องซ้าย / ขวา |
| `Tab` | เปิด/ปิดหน้าต่าง Live OOP & Object Pool Monitor |
| `Esc` | หยุดเกมชั่วคราว (Pause) |

---

## แผนภาพคลาสไดอะแกรม (UML Class Diagram)

![PAPERFORGE UML Class Diagram](docs/images/class_diagram.png)

---

## สถาปัตยกรรม OOP และ Data Structures

โครงสร้างโค้ดหลักอยู่ในโฟลเดอร์ [`Assets/PaperForge3D/Scripts/`](Assets/PaperForge3D/Scripts/)

### 1. Abstraction & Interfaces
- `IDamageable` ([PaperForgeCoreOOP.cs](Assets/PaperForge3D/Scripts/PaperForgeCoreOOP.cs)) — กำหนดสัญญาการรับดาเมจและฟื้นฟูพลังชีวิต (`TakeDamage`, `Heal`, `CurrentHP`, `IsDead`)
- `IObstacleEffect` ([PaperForgeCoreOOP.cs](Assets/PaperForge3D/Scripts/PaperForgeCoreOOP.cs)) — กำหนดพฤติกรรมกับดักในสนาม (`OnEntityStay`, `OnEntityExit`)
- `ICollectible` ([PaperForgeCoreOOP.cs](Assets/PaperForge3D/Scripts/PaperForgeCoreOOP.cs)) — กำหนดพฤติกรรมไอเท็มที่เก็บได้ เช่น ดาวกระดาษและหัวใจ (`OrigamiStarPickup3D`)
- Abstract Base Classes: `EntityBase`, `EnemyBase3D`, และ `ObstacleBase3D`

### 2. Inheritance & Polymorphism
- `EntityBase` สืบทอดไปยังทั้งผู้เล่น (`SketcherPlayer3D`) และศัตรู (`EnemyBase3D`)
- `EnemyBase3D` ขยายเป็นศัตรู 5 ชนิดที่ Override `TickBehavior(float dt)` แตกต่างกัน:
  - `InkSpiderEnemy3D` — แมงมุมหมึกไล่ล่า (มีโหมด Sprinter)
  - `FountainSpitterEnemy3D` — ปากกาหมึกซึมยิงกระสุนกระจายระยะไกล
  - `StaplerBruteEnemy3D` — แม็กเย็บกระดาษมีเกราะ Override `TakeHit()` ลดดาเมจ 45%
  - `KamikazeBeetleEnemy3D` — ด้วงตั้งเวลาระเบิด AoE (`Detonate()`)
  - `GreatEraserBoss3D` — บอสยางลบ 2 เฟส (Phase 2 เมื่อ HP < 50% พร้อมท่า `PerformEraserSlam()`)
- `ObstacleBase3D` ขยายเป็น `GluePuddleObstacle3D` (ลดความเร็ว) และ `TornPaperRiftObstacle3D` (ดาเมจต่อเนื่อง)

### 3. Encapsulation
- `PlayerArsenal` ([PaperForgeCoreOOP.cs](Assets/PaperForge3D/Scripts/PaperForgeCoreOOP.cs)) — ซ่อนข้อมูล `PaperStars`, เลเวลอาวุธและสกิลด้วย `{ get; private set; }` บังคับซื้อ/อัปเกรดผ่านเมธอดตรวจสอบเงื่อนไข (`TryBuyOrUpgradeWeapon`, `TryUpgradeSkillQ/E/R`)

### 4. Data Structures
- `GenericObjectPool<T>` (`Queue<T>` + `HashSet<T>`) — ใช้จัดการการนำศัตรู กระสุน ดาวดรอป และ VFX กลับมาใช้ใหม่
- `StageProgressionQueue` (`Queue<StageWaveConfig>`) — จัดคิวเวฟศัตรูทั้ง 5 เวฟแบบ FIFO
- `Dictionary<string, int>` (`WeaponUseStats`) — เก็บสถิติการใช้การโจมตีและสกิลแต่ละชนิด
- `HashSet<ObstacleBase3D>` & `List<EnemyBase3D>` — ตรวจพื้นที่กับดักแบบ O(1) และจัดการศัตรูในฉาก

---

## ภาพหน้าจอภายในเกม (Screenshots)

| Main Menu | Gameplay & Active Skills |
| --- | --- |
| ![Main Menu](docs/images/shot_mainmenu.png) | ![Gameplay HUD](docs/images/shot_gameplay.png) |

| Papercraft Armory (Upgrade Shop) | How to Play (Visual Guide) |
| --- | --- |
| ![Papercraft Armory](docs/images/shot_armory.png) | ![How to Play](docs/images/shot_howtoplay.png) |

| Grand Ink Eclipse — Anime Ultimate Cut-In |
| --- |
| ![Anime Cut-In Ultimate](docs/images/shot_anime_ult.png) |
