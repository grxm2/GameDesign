# Waygate Isles · Ruins V2

โมเดลด่าน Ancient Ruins รุ่นจัดผังใหม่ สร้างจากสคริปต์ Maya ชุดเดียวกับ Waygate_Isles_Biomes หน่วยเมตร +Y ขึ้น พื้นเดินที่ Y = 0 วัสดุตั้งชื่อ `M_RRGGBB` (`_emit` เรืองแสง, `_veil` โปร่งแสง)

| ไฟล์ | ขนาดโดยประมาณ (ม.) | ใช้ทำอะไร |
| --- | --- | --- |
| Ruins/Isle_Court_M_A | 20 × 15 | Entry: จุดเริ่ม, ลิฟต์ถ่วงน้ำหนัก, ขั้นหินที่ยกขึ้นจากทราย |
| Ruins/Isle_Hub_L | 26 × 20 | Terrace (สูง 3.6): สวิตช์ยกขั้นหิน, ห้องเลนส์, หัวสะพานสองเส้น |
| Ruins/Isle_Court_M_B | 20 × 15 | Sanctum: แผ่นกด Heavy, ม่านทอง, ประตูมิติ |
| Ruins/Path_Step_A/B/C | กว้าง ~2 | ทางเดินหินทรายแบบโค้ง |
| Ruins/IronGrille_2m | 2.0 × 2.7 | ลูกกรงเหล็กของห้องเลนส์ มองทะลุได้ |
| Ruins/IronGrille_Crawl | 2.0 × 2.7 | ลูกกรงที่ถูกงัด มีช่อง 1.0 × 1.1 ให้ Ember ตอนตัวเล็ก (Tiny) ลอด |
| Ruins/LensPedestal | 1.1 × 2.3 | แท่นเลนส์ sky-glass (`Lens_Glass` แยก mesh, pivot กลางเลนส์) |
| Ruins/LightBeam | ยาว 1 ม. ตาม +Z | ลำแสงจากเลนส์ไปหัวสะพานกระจก ยืดความยาวใน Unity |
| Ruins/Sunrail_Channel | 1.08 × 0.245 × 1.2 | รางหินทรายขอบบิ่น มีลูกศรทองเหลืองบอกทางลูกแก้ว |
| Ruins/Sunrail_Turntable | 2.02 × 0.473 × 1.92 | จุดพักและส่งต่อลูกแก้ว มี `Guide` แยกจุดหมุนแกน Y |
| Ruins/Sunrail_Seed | 0.9 × 0.93 × 0.86 | ลูกแก้วตะวันทรงเหลี่ยม ขอบทองเหลืองและแกนเรืองอำพัน กลิ้งรอบจุดกึ่งกลาง |

ไฟล์ manifest_ruins_v2.json เก็บขนาดและชื่อ mesh

ต้นฉบับรางลูกแก้วอยู่ใน [Maya](Maya/) รายละเอียดขนาดกับจุดหมุนอยู่ใน [manifest_sunrail.json](manifest_sunrail.json) สคริปต์ `sunrail_models.py` สร้างไฟล์ Maya และ [FBX ที่ใช้ใน Unity](../Final_Game/Assets/Game/Art/Biomes/Ruins/) พร้อมตรวจขนาด จุดหมุน UV และสีเวอร์เท็กซ์หลังนำ FBX กลับเข้า Maya
