# Waygate Isles · ชุดเริ่มพัฒนาต่อ

เกมปริศนาสำหรับผู้เล่นสองคนบนคีย์บอร์ดเดียว (ไม่มีโหมดเล่นคนเดียว) ด่านแรกคือ **Floating Forest** ที่จัดผังใหม่บนเกาะ Forest V2

เอกสารออกแบบ (เป้าหมายเกม ธีม สไตล์ปั้น 3D ผังด่าน และกลไกปริศนา) อยู่ใน [Docs](Docs/README_TH.md)

## เปิดเกมใน Unity

1. ใน Unity Hub เลือก **Add → Add project from disk** แล้วเลือกโฟลเดอร์ [Final_Game](Final_Game/) เปิดด้วย **Unity 6000.6.7f1**
2. เปิด [MainMenu.unity](Final_Game/Assets/Game/Scenes/MainMenu.unity) แล้วกด **Play** และเลือก **Play Co-op** หรือเปิดฉากด่านใน [Assets/Game/Scenes](Final_Game/Assets/Game/Scenes/) แล้วกด **Play** เพื่อเริ่มด่านนั้นทันที
3. ฉากด่านสร้างจากสคริปต์ใน [Assets/Game/Editor](Final_Game/Assets/Game/Editor/) เมนู **Tools → Puzzle Game → Generate ...** สร้างฉากใหม่และเขียนทับฉากเดิม

## ปุ่มควบคุม

| ผู้เล่น | เดิน | กระโดด | ลดขนาด/น้ำหนัก | เพิ่มขนาด/น้ำหนัก |
| --- | --- | --- | --- | --- |
| P1 · Ember (ขนาดตัว) | WASD | Space | Q → Tiny | E → Giant |
| P2 · Tide (น้ำหนัก) | ปุ่มลูกศร | Ctrl ขวา | `,` → Feather | `.` → Heavy |

R เริ่มด่านใหม่ และ Esc พักเกม ทั้งสองคนต้องเข้าประตูมิติท้ายด่านพร้อมกัน

## สามด่าน

| ด่าน | ปริศนา |
| --- | --- |
| Floating Forest | Tide (Heavy) ค้างแผ่นสีฟ้าให้ประตูหัวสะพานเปิด → Ember (Tiny) ลอดพุ่มไม้กดสวิตช์ สะพานเถาวัลย์งอกให้ Tide → Ember (Giant) ปีนขั้นหินกดสวิตช์ลม Tide (Feather) ลอยตามลมขึ้นไป → นั่งที่นั่งสีฟ้า (Tide Heavy) และสีอำพัน (Ember Giant) บน Team Arch พร้อมกัน |
| Ancient Ruins | Ember (Giant) ถ่วงลิฟต์ส่ง Tide (Feather) ขึ้นระเบียง → Tide เหยียบสวิตช์ให้ขั้นหินยกขึ้นสำหรับ Ember → Ember (Tiny) ลอดลูกกรงไปเปิดสะพานกระจก → Tide (Feather) ข้ามกระจก แล้วเป็น Heavy บนแผ่นฝั่งปลายทางเพื่อสลายพายุทรายและลดม่านทองให้ Ember → Tide แตะจุดสีฟ้าให้แท่นไม้ปล่อยลูกแก้วตะวัน และ Ember แตะรางหมุนสีอำพันเพื่อส่งลูกแก้วไปจุดประตูทอง |
| Crystal Sanctuary (Starlight Observatory) | Tide (Heavy) เดินฝ่าลมไปค้างแผ่นพิณลมให้ลมสงบ → Ember (Giant) เดินบนสันเงา เงาของเขาทำให้แผ่นสะพานแข็งพอให้ Tide เดินตาม → หมุนกระจก 3 บานให้แสงจันทร์ถึงแท่นรับแสง: Crescent ใช้ Tide (Heavy), Star ใช้ Ember (Giant), Sun ต้องให้ Ember (Giant) ค้างแผ่นช่องลมก่อน แล้ว Tide (Feather) ขึ้นลมไปกด สะพานแสงจึงเกิด → คนหนึ่งยืนอ่านแผนที่ดาว อีกคนเหยียบแผ่นสัญลักษณ์ตามลำดับ ดาว 4 ดวงติด แล้วเข้าประตูดาวพร้อมกัน |

ทดสอบอัตโนมัติได้จาก **Tools → Puzzle Game → Forest V2 → Run co-op playtest** (ด่าน 1) , **Run Ruins co-op playtest** (ด่าน 2) และ **Run Sanctuary co-op playtest** (ด่าน 3) ผลอยู่ใน [Reports/Forest_V2](Final_Game/Reports/Forest_V2/PlaytestReport.md), [Reports/Ruins_V2](Final_Game/Reports/Ruins_V2/PlaytestReport.md) และ [Reports/Sanctuary_V2](Final_Game/Reports/Sanctuary_V2/PlaytestReport.md) โมเดลต้นฉบับอยู่ใน [Waygate_Isles_Forest_V2](Waygate_Isles_Forest_V2/README_TH.md), [Waygate_Isles_Ruins_V2](Waygate_Isles_Ruins_V2/README_TH.md) และ [Waygate_Isles_Sanctuary_V2](Waygate_Isles_Sanctuary_V2/README_TH.md)

Build Settings เปิดใช้สี่ฉากตามลำดับ MainMenu → Floating Forest → Ancient Ruins → Crystal Sanctuary ตรวจฉากด้วย [รายงานตรวจฉาก](Final_Game/Reports/ValidationReport.md)
## แพ็กเกจจากคลาส

ไฟล์ต้นฉบับทั้งสามอยู่ใน [Course_Reference](Course_Reference/) ข้างโปรเจกต์ พร้อม [ภาพโจทย์อาจารย์](Course_Reference/CMM310_Assignment.png) เก็บโฟลเดอร์นี้ไว้ในเครื่องและตั้งให้ Git ข้ามเพราะมีแพ็กเกจขนาดใหญ่ หากต้องการ Import ทั้งแพ็กเกจเพื่อดูฉากสอน ให้เปิดในโปรเจกต์ทดลองแยก

| แพ็กเกจ | ผลเทียบ path, GUID และเนื้อหาไฟล์ |
| --- | --- |
| `01.unitypackage` | มีทั้ง 2 ไฟล์ในโปรเจกต์แล้ว และตรงกับต้นฉบับ ได้แก่ `Spin.anim` และ `Fly.cs` |
| `grant_life.unitypackage` | มีครบ 32 ไฟล์ โดย 28 ไฟล์ตรงกับต้นฉบับ และ 4 สคริปต์ใช้ GUID เดิมแต่มีการแก้โค้ด ได้แก่ `BallController.cs`, `CanJump.cs`, `CameraFollow.cs` และ `HitAndClone.cs` การ Import ทับอาจย้อนการแก้ของทีม |
| `create_world.unitypackage` | พบ `CameraFacing.cs` ในโปรเจกต์โดยใช้ GUID และเนื้อหาเดิม อยู่ที่ `Assets/Game/Scripts/CameraFacing.cs` แพ็กเกจฉบับเต็มมีฉากและโมเดลตัวอย่าง รวมถึงสคริปต์ UnityScript รุ่นเก่า |

[เอกสารกลไกที่ใช้จากแพ็กเกจ](Final_Game/INSTRUCTOR_MECHANICS.md) แสดงว่าฉากเกมนำสคริปต์ใดไปใช้และตั้งค่าอย่างไร

## สถานะไฟล์ตามโจทย์อาจารย์

| รายการ | สถานะของชุดนี้และงานที่เหลือ |
| --- | --- |
| ZIP จาก Build Game | ใน ZIP ต้นฉบับที่ได้รับมีโปรเจกต์สำหรับแก้ไข เมื่อเลือกรุ่นที่จะส่ง ให้ Build เกมแล้วตั้งชื่อโฟลเดอร์ Build และ ZIP ให้ตรงกันโดยใช้รหัสจริงของสมาชิกทุกคน |
| วัตถุดิบ 3D | จัดสำเนา [Meshes และ Albedo](Submission_Preparation/3D_Assets/) ไว้แล้ว มี OBJ 145 ไฟล์ พร้อม MTL และภาพ Albedo ของทีม |
| Sketch Idea | มี [Concept and Level Design](Submission_Preparation/Sketch_Idea/Concept_and_Level_Design.html) พร้อมแผนผังทั้งสามด่านและภาพอ้างอิงจากรุ่นก่อนเพิ่มกลไก |
| Trailer | มี [Trailer.mp4](Final_Game/Documentation/Trailer.mp4) จากรุ่นก่อนปรับปริศนา ใช้เป็นตัวอย่างสำหรับอัดคลิปให้ตรงกับเกมรุ่นที่จะส่ง |
| Tutorial | มี [Tutorial.mp4](Final_Game/Documentation/Tutorial.mp4) จากรุ่นก่อนปรับปริศนา ควรอัดวิธียกและวางของด้วย E พร้อมวิธีผ่านด่านตามเกมรุ่นที่จะส่ง |

โจทย์กำหนดเกมปริศนา 3 ด่าน ใช้กลไกจากแพ็กเกจในคลาส และกำหนดให้สร้างพร็อพเพิ่มเติมจากโปรแกรมสามมิติโดยงดใช้ Asset Store เอกสาร [MERGE_REPORT.md](Final_Game/MERGE_REPORT.md) มีรายละเอียดที่มาของโมเดล รวมถึง 5 ชิ้นที่ดึงคืนจาก Build ของทีม ให้ทีมตรวจยืนยันเครดิตก่อนส่ง
