# Waygate Isles · ด่าน 1 · กระดานหกเห็ด (Mushroom Seesaw)

ปริศนาใหม่แทนสะพานเชือกระหว่าง Summit กับลานซุ้ม Team Arch
โค้ด: `Scripts/Coop/MushroomSeesaw.cs`, `Scripts/Coop/MushroomJiggle.cs`, ตัวสร้าง `Editor/MushroomSeesawKit.cs` (เรียกจาก `ForestV2Stage.cs` ช่วง 3b)

## วิธีเล่น

กฎข้อเดียว: **คนที่กระแทกต้องหนักกว่าคนที่บินอย่างน้อย 4 เท่า** (Feather 0.1 · Tiny 0.5 · Normal 1 · Giant 2 · Heavy 3)

1. บน Summit: คนหนึ่งยืนปลายต่ำ (ปลายที่มีลูกศรฟ้าชี้ขึ้น) อีกคนกระโดดลงปลายสูง (ลูกศรส้มชี้ลง)
   - Giant Ember (2) กระแทก → Feather Tide (0.1) บินข้ามเหวไปลงแท่นมอสเรืองแสงบนลาน
2. บนลาน: เห็ดระฆังผูกเถาวัลย์ไว้กับปลายกระแทก เหยียบหรือเปลี่ยนเป็นตัวหนักบนเห็ด = กระชากกระดาน
   - Heavy Tide (3) บนเห็ดระฆัง → Tiny Ember (0.5) บินข้ามมา
3. แรงไม่พอ → เด้ง "ดึ๋ง" กลับลงกระดานพร้อมคำใบ้ ไม่ตกเหว

ทำสลับลำดับได้ (Heavy Tide กระแทก Tiny Ember ก่อน แล้ว Giant Ember กดเห็ดระฆังส่ง Feather Tide ก็ได้)
การโตเป็นยักษ์หรือเปลี่ยนเป็นตัวหนักขณะยืนบนปลายสูงก็นับเป็นการกระแทก

## อนิเมชันที่มีอยู่แล้ว (ขับด้วยโค้ด ไม่ต้องมีคลิปใน FBX)

| ชิ้น | อนิเมชัน |
| --- | --- |
| กระดาน | เอียงตามน้ำหนักแบบสปริง ส่ายแล้วนิ่ง · กระแทกแล้วฟาดลงแรงตามน้ำหนัก |
| เห็ดเสาค้ำ · เห็ดรอบ ๆ · เห็ดบนเสาเถา | หายใจช้า ๆ ตลอดเวลา · ยุบแล้วเด้งกลับทุกครั้งที่กระแทก (ใกล้ยุบมาก ไกลยุบน้อย) |
| เถาวัลย์ | ห้อยแกว่งเบา ๆ · ตอนกระชากจะตึงทันทีและมีคลื่นวิ่งไปตามเส้น |
| เห็ดระฆัง | ยุบตามน้ำหนัก เด้งตอนเหยียบ |
| แท่นลงจอด | วงแสงหายใจ · ยุบตอนมีคนลง |
| ตัวละครที่บิน | ภาพหยุดสั้น ๆ ตอนดีด (hit-stop) · ตีลังกา 1 รอบกลางอากาศ · Feather ร่อนลงช้า · ฝุ่นสปอร์ตอนดีดและตอนลง |
| แสง | ไฟบนกระดานกะพริบเมื่อพร้อมยิง · ไฟเห็ดใหญ่เต้นตามจังหวะหายใจ |

## โมเดลตอนนี้ และรายการไฟล์ FBX สำหรับสั่ง Codex

ตอนนี้ทุกชิ้นสร้างด้วย `MeshBuilder` (low-poly เหลี่ยมตามสไตล์เกม) ใช้เล่นได้ทันที
ถ้าต้องการโมเดลสวยกว่านี้ ให้สั่งทำตามรายการด้านล่าง แล้วผมจะต่อให้ตัวสร้างใช้ FBX แทน (อนิเมชันยังขับด้วยโค้ดเหมือนเดิม)

**ข้อกำหนดร่วมทุกไฟล์**
- หน่วยเมตร แกน Y ขึ้น ด้านหน้า (ปลายยิง) = +Z, low-poly flat shading ไม่ใช้ texture
- ตั้งชื่อวัสดุเป็นสีตรง ๆ `M_RRGGBB` (เรืองแสงใช้ `M_RRGGBB_emit`) ตามระบบ `BiomeImport`
- วางไฟล์ที่ `Final_Game/Assets/Game/Art/Biomes/Forest/`
- **จุด pivot สำคัญมาก** เพราะโค้ดหมุน/ย่อขยายรอบจุดนี้ ห้ามใส่ animation clip
- แยกชิ้นส่วนตามชื่อ node ด้านล่าง (โค้ดหา node ตามชื่อ)

| ไฟล์ | ขนาดโดยประมาณ | Pivot | Node ที่ต้องมี | สีอ้างอิง |
| --- | --- | --- | --- | --- |
| `Seesaw_Plank.fbx` | กว้าง 1.3 · หนา 0.2 · ยาว 3.8 ม. (ไม้สองแผ่นติดกัน + คานรองใต้ 3 อัน) | **กึ่งกลางแผ่น** (จุดหมุน) | `Boards`, `Battens`, `Arrow_Launch` (ปลาย +Z), `Arrow_Slam` (ปลาย −Z) | ไม้ `C08A56`, ไม้เข้ม `8A5A36`, ลูกศรฟ้า `9FE6F2_emit`, ลูกศรส้ม `F6B25E_emit` |
| `Seesaw_Axle.fbx` | ท่อนไม้ยาว 2.1 ม. Ø 0.16 ตามแกน X | กึ่งกลาง | `Axle` | `8A5A36` |
| `Mushroom_Post.fbx` | สูง 0.65 หมวก Ø 0.85 (เสาค้ำแกน ใช้ 2 ต้น) | **โคนก้าน (พื้น)** | `Stem`, `Cap`, `Spots` | ก้าน `F3E3C6`, หมวก `E2674F`, จุด `FFF4DE_emit` |
| `Mushroom_Tall_A.fbx` | สูง 2.9 หมวก Ø 2.1 (ก้านโค้งนิด ๆ) | โคนก้าน | `Stem`, `Cap`, `Spots` | หมวกแดงอมส้ม `E2674F` |
| `Mushroom_Tall_B.fbx` | สูง 2.1 หมวก Ø 1.6 | โคนก้าน | `Stem`, `Cap`, `Spots` | หมวกเขียวน้ำทะเล `5FB8B4` |
| `Mushroom_Small.fbx` | สูง 0.35–0.5 (3 แบบในไฟล์เดียว: `Small_A/B/C`) | โคนก้านของแต่ละตัว | `Small_A`, `Small_B`, `Small_C` | สลับแดง/เขียว |
| `VinePost.fbx` | ท่อนไม้สูง 1.6–2.0 มีปมเถาวัลย์รอบยอด + เห็ดเล็กบนหัว | โคนเสา | `Log`, `Knot`, `Cap` และ empty `VineTie` ตรงปม | ไม้ `8A5A36`, เถา `5E8F38` |
| `BellMushroom.fbx` | หมวกแบนเตี้ย Ø 2.0 สูง 0.16 (เหยียบได้) มีจุดขาว | **ใต้หมวก (พื้น)** | `Pad`, `Spots` | `5FB8B4`, จุด `FFF4DE_emit` |
| `LandingPad.fbx` | แผ่นมอสกลม Ø 2.5 สูง 0.06 + วงแหวนเรืองแสง Ø 2.1 | กึ่งกลางพื้น | `Moss`, `GlowRing` | มอส `86B451`, วง `A8EEF6_emit` |

**ประโยคสำหรับสั่ง Codex (คัดลอกได้)**

> Create low-poly, flat-shaded FBX models (meters, Y-up, +Z forward, no textures, no animation clips) for a cozy floating-forest puzzle game, following the table in Docs/06_MUSHROOM_SEESAW_TH.md: exact file names, sizes, pivot positions and node names as listed. Name every material by its colour as M_RRGGBB (M_RRGGBB_emit for glowing parts). Chunky, rounded, toy-like shapes with slight hand-made irregularity, matching the existing models in Final_Game/Assets/Game/Art/Biomes/Forest/.

## การทดสอบ

`Tools → Puzzle Game → Forest V2 → Run co-op playtest` มีขั้นตอนใหม่ในช่วง 3b:
เดินข้ามเหวไม่ได้ · Giant กระแทก Normal Tide แล้วเด้งกลับ · Giant กระแทก Feather Tide บินถึงลาน ·
Normal/Heavy Tide บนเห็ดระฆังส่ง Normal Ember ไม่ได้ · Heavy Tide ส่ง Tiny Ember ข้ามได้
