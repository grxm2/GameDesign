# Waygate Isles · Sanctuary V2

โมเดลด่าน 3 สร้างจากสคริปต์ Maya ชุดเดียวกับ Waygate_Isles_Biomes หน่วยเป็นเมตร +Y ขึ้น พื้นเดินที่ Y = 0 วัสดุตั้งชื่อ `M_RRGGBB` (`_emit` = เรืองแสง, `_veil` = โปร่งแสงเรือง)

ด่านนี้ใช้ผัง **Starlight Observatory** ดูรายละเอียดได้ใน [Docs/05_STAGE3_STARLIGHT_TH.md](../Docs/05_STAGE3_STARLIGHT_TH.md)

## เกาะและทางเดิน

| ไฟล์ | ขนาดโดยประมาณ (ม.) | ใช้ทำอะไร |
| --- | --- | --- |
| Sanctuary/Isle_Terrace_S_A | 12 × 9 | จุดเริ่ม และหัวทางลม |
| Sanctuary/Isle_Hub_L | 26 × 20 | Hub: แผ่นพิณลม, หัวสะพานเงา, สันเงา |
| Sanctuary/Isle_Court_M_A | 20 × 15 | ลานกระจกแสงดาว และแผนที่ดาว |
| Sanctuary/Isle_Terrace_S_B | 12 × 9 | แผ่นสัญลักษณ์ และประตูดาว |
| Sanctuary/Path_Step_A/B/C | กว้าง ~1.9 | ทางเดินหินรูน มีเส้นรูนเรืองจางๆ |
| Sanctuary/RuneLantern | 0.4 × 1.8 | โคมรูนส่องทางตอนกลางคืน |

## ชิ้นของ Starlight Observatory (โมเดลชั่วคราว ปั้นจริงทับได้)

| ไฟล์ | ขนาด (ม.) | ชิ้นแยก / pivot |
| --- | --- | --- |
| MoonCrystal | 3 × 5.8 × 3 | `Base`, `Crystal` (หมุน), `Halo` (หมุน) |
| ShadeTile | 2 × 0.22 × 0.94 | `Tile_Solid`, `Tile_Ghost` |
| MoonLedge_Segment_A/B/C | 2.4 × 2.42 × 2 | `Ledge_Stone`, `Ledge_Top` (ยอดเรียบ 2.42) Unity ต่อเป็นแถวตามความยาวสัน |
| MoonPlate | 2.1 × 0.37 | `Base`, `Top` แผ่นกดหกเหลี่ยมของด่านนี้ (แผ่นพิณลม, แผ่นช่องลม) |
| MirrorBase_Heavy / MirrorBase_Giant | 2.4 / 2.6 × 0.45 | `Base`, `Top` (pivot ที่ผิวฐาน) |
| MirrorPerch_Feather | 4.7 × 1.8 × 3.5 | `Perch`, `Top` (แผ่นกดครึ่งหน้า −z) ผิวบนที่ Y = 0.19 |
| LightBridge | 2 × 0.34 × 6 | `Segment_01..06` (ผิวบนที่ Y = 0) |
| StarChart | 2.5 × 3.1 × 2.9 | `Frame`, `ReadPlate_Base`, `Top` (แผ่นอ่านอยู่ +z 1.7) |
| Glyph_Crescent/Star/Sun/Wave | 0.35 | `Icon` ไอคอนบนแผนที่ดาว |
| GlyphTile_Crescent/Star/Sun/Wave | 1.6 × 0.25 × 1.4 | `Base`, `Top` |
| StarWaygate | 3.9 × 5.2 × 0.9 | `Frame`, `Star_1..4`, `StarLit_1..4`, `Surface` (ใช้เป็นประตูขาเข้าตอนเริ่มด่านด้วย ดาวติดครบ) |
| WindHarp | 1.6 × 2.85 × 0.5 | `Frame`, `Strings` |

แปลงจากโมเดลใน `Waygate_Isles_Objects_FBX/Sanctuary` (เปลี่ยนจากหน่วยซม. เป็นเมตร และเปลี่ยนชื่อวัสดุเป็น `M_`): Mirror_Crescent, Mirror_Star, Mirror_Sun, BeamReceiver, StarlightEmitter และ StarBeam (จาก LightBeam)

ชิ้นของผังเดิมที่ยังเก็บไว้แต่ด่านไม่ได้ใช้แล้ว: CrystalGrille_2m, CrystalGrille_Crawl, GardenLedge_Rock

ฉาก Maya ที่แก้ต่อได้: Maya/Sanctuary_V2_Pieces.ma, ขนาดและชื่อ mesh: manifest_sanctuary_v2.json
