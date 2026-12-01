# Waygate Isles · Layout V2

ชุดโมเดลใหม่ 99 ไฟล์จากรายการ 37 ข้อ แบ่งเป็น P1 73 ไฟล์, P2 21 ไฟล์ และ P3 5 ไฟล์ มีฉากจัดวางครบทั้ง Floating Forest, Ancient Ruins และ Crystal Sanctuary

รอบปรับธีมอ้างอิงภาพและพาเลตวัสดุจาก GramG Biomes โดยตรง เกาะใช้แนวหน้าผาหยักและชั้นหินถี่แบบต้นฉบับ พื้นทางเดินใช้แผ่นหินบิ่นวางเหลื่อม สะพานป่าใช้ไม้ตอกหมุดกับเชือกผูกเสา หน้าผาซากวิหารมีสายทรายร่วง และผลึกใต้เกาะ Sanctuary ฝังตัวอยู่ในชั้นหิน

| ด่าน | ฉากแก้ไขใน Maya 2027 | FBX สำหรับเทียบตำแหน่งใน Unity | พรีวิว |
| --- | --- | --- | --- |
| Floating Forest | [Forest_Layout_V2.ma](Maya/Forest_Layout_V2.ma) | [Forest_Layout_V2.fbx](Layouts_FBX/Forest_Layout_V2.fbx) | [ภาพรวม](Previews/Forest_Overview.png) · [Seed Court](Previews/Forest_Detail.png) · [โมเดล](Previews/Forest_Models.png) |
| Ancient Ruins | [Ruins_Layout_V2.ma](Maya/Ruins_Layout_V2.ma) | [Ruins_Layout_V2.fbx](Layouts_FBX/Ruins_Layout_V2.fbx) | [ภาพรวม](Previews/Ruins_Overview.png) · [Weigh House](Previews/Ruins_Detail.png) · [โมเดล](Previews/Ruins_Models.png) |
| Crystal Sanctuary | [Sanctuary_Layout_V2.ma](Maya/Sanctuary_Layout_V2.ma) | [Sanctuary_Layout_V2.fbx](Layouts_FBX/Sanctuary_Layout_V2.fbx) | [ภาพรวม](Previews/Sanctuary_Overview.png) · [Night Observatory](Previews/Sanctuary_Detail.png) · [โมเดล](Previews/Sanctuary_Models.png) |

## เปิดไฟล์และนำไปวาง

- `Shared`, `Forest`, `Ruins` และ `Sanctuary` มี FBX รายชิ้นจากรายการ Layout V2 ส่วนไฟล์ `*_Asset_Masters.ma` ใน `Maya` จัดโมเดลรายชิ้นเป็นชุดตามด่าน
- [manifest.json](manifest.json) จับคู่ไฟล์กับหมายเลขในรายการ ระบุขนาดจริงเป็นเมตร ชื่อ mesh จุดหมุน แกนการเคลื่อนไหว พิกัดโซน และตำแหน่งหัวสะพาน
- เปิดฉาก `.ma` แล้วเลือก `Layout_Overview_Camera` เพื่อดูผังจากมุมไอโซเมตริก ภายใต้ `Zones` แยกพื้น ทางเดิน และกลไกของแต่ละโซนตามชื่อในรายการ ชื่อเดิมที่ใช้เทียบใน Unity อยู่ใน `unityZoneName` และใน manifest
- เมื่อนำโมเดลเข้า Unity ใช้ขนาดนำเข้าจากหน่วยใน FBX และเลือก `Normals > Import` ชิ้นอย่าง `Sails`, `Beam`, `Deck_01..03`, `Mirror` และ `Top` มี Transform แยกพร้อม pivot ไฟล์รวมต่อท้ายชื่อชิ้นที่ซ้ำด้วยชื่อโซนหรือทางเชื่อมเพื่อให้ Unity จับคู่ mesh ได้เมื่อ Reimport
- เปิด `Import Lights` สำหรับไฟจุดใน Sanctuary หากต้องการใช้ไฟจากฉากจัดวาง ฉากนี้มี `Fireflies_Anchor_01` ถึง `Fireflies_Anchor_07` สำหรับอ้างตำแหน่งก่อนประกอบเอฟเฟกต์และกลไกใน `Final_Game`

## การตีความรายการ

- ยึดจำนวนโซนตามแถวที่ระบุชื่อ ใช้ Canopy Relay 3 ลาน, Counterweight Court 3 ลาน และ Signal Observatory 2 ลาน พร้อม islet ที่ระบุในแต่ละด่าน Counterweight Court วางสะพานคู่จากลาน Near ไปฝั่ง Far Plate และ Release ตามโครงของ Prefab เดิม
- เกาะ L/M/S ปั้นใหม่ด้วยพื้นเดิน Y = 0 หน่วยเมตร แกน +Y ขึ้น และด้านหน้า +Z ขนาด 26×20, 20×15 และ 12×9 ม. วัดที่พื้นบน ผาหยักแต่ละเกาะมีขนาดรวมตาม manifest เกาะ Court และ Terrace ใช้ชื่อท้าย `_A` / `_B` เพื่อแยกทรงขอบ กังหันมีฐานกว้าง 2.93 ม. และใบกังหันกว้างรวมประมาณ 5.32 ม.
- พอร์ทัล ต้นไม้ พุ่ม ดอกไม้บางชุด กรอบช่อง Tiny Ember และ islet ใช้พร็อพจาก `Waygate_Isles_Biomes` ของ GramG พาเลตของพร็อพเหล่านี้อ้างจากรหัสสีต้นฉบับเพื่อให้สีสอดคล้องกับวัสดุชุดใหม่ รายชื่อไฟล์ที่นำมาใช้ระบุใน manifest ส่วน `Windmill_Tower` และ `BalanceScale` ปั้นใหม่สำหรับชุดนี้

## ตรวจไฟล์

- Maya 2027 นำ FBX ทั้ง 102 ไฟล์กลับเข้าและตรวจขนาด ลำดับชิ้น จุดหมุน และวัสดุ ตรวจระยะสะพาน 6–8 ม. ช่อง Tiny Ember 1.0×1.1 ม. และพื้นรองรับหัวสะพานไปเกาะคริสตัลที่ Night Observatory
- Unity 6000.6.7f1 นำเข้าครบ 102 ไฟล์ในโปรเจกต์ทดสอบ ตรวจขนาดพื้นเดิน Hub และตรวจ mesh ที่นำเข้ารวมถึงชื่อของ mesh ในทุกไฟล์ การตรวจนี้ครอบคลุมการนำเข้าโมเดลและผัง
- `Maya/Source` มีสคริปต์สร้างโมเดล ส่งออก ตรวจ FBX หลังนำกลับเข้า และสร้างภาพพรีวิวจากฉากจริง
