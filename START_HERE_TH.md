# Waygate Isles · ชุดเริ่มพัฒนาต่อ

## ลองลานปริศนาใหม่ทันที

เมื่อเปิด `Final_Game` ใน Unity ให้หยุด Play ก่อน แล้วเลือก **Tools → Puzzle Game → Preview Co-op Court** เลือก **1. Canopy Relay**, **2. Counterweight Court** หรือ **3. Signal Observatory** Unity จะเริ่ม Play และวาง Ember กับ Tide ที่ต้นลานนั้นทันที ใช้ **R** เริ่มลานที่กำลังลองใหม่

## เปิดเกมใน Unity

1. ใน Unity Hub เลือก **Add → Add project from disk** แล้วเลือกโฟลเดอร์ [Final_Game](Final_Game/) โปรเจกต์ที่ได้รับบันทึกด้วย **Unity 6000.6.7f1** ใช้รุ่นนี้เมื่อต้องการเปิดด้วย Editor รุ่นเดียวกับต้นฉบับ
2. เปิด [MainMenu.unity](Final_Game/Assets/Game/Scenes/MainMenu.unity) จากหน้าต่าง Project ใน Unity แล้วกด **Play** จากเมนูเกมเลือก **Play Co-op** หรือเลือกด่านเพื่อทดสอบ ถ้าเปิดฉากด่านไว้แล้ว กด **Play** ใน Unity เพื่อเล่นสองคนได้ทันที
3. ฉากอยู่ใน [Assets/Game/Scenes](Final_Game/Assets/Game/Scenes/) สคริปต์เกมอยู่ใน [Assets/Game/Scripts](Final_Game/Assets/Game/Scripts/) และกลไกช่วงหลังจุดเซฟของแต่ละด่านอยู่ใน [Assets/Game/Prefabs/Waygates](Final_Game/Assets/Game/Prefabs/Waygates/) แก้ฉากและ Prefab ที่บันทึกไว้ได้โดยตรง เมนู Generate มีไว้สร้างและบันทึกฉากใหม่

ถ้าจะเล่นคนเดียว ให้เลือก **Switch to Solo** แล้วกด **Play Solo** ใช้ WASD หรือปุ่มลูกศรเดิน, Space กระโดด, E หยิบ วาง หรือหมุนกลไก, Q รีเซ็ตปริศนาช่วงหลังจุดเซฟ, R เริ่มด่านใหม่ และ Esc พักเกม ที่แท่นหน่วยใช้ E เปลี่ยนหน่วยและ F ทดสอบ

## เล่นสองคนบนเครื่องเดียว

Ember สีอำพันและ Tide สีฟ้าออกมาคู่กันตั้งแต่ต้นด่าน ทั้งสองคนใช้คีย์บอร์ดและจอเดียวกัน หลังแก้กลไกเดิมและตั้งหน่วยถูกต้อง ให้พาทั้งสองคนไปที่ **Team Arch** เพื่อเข้าลานปริศนาของด่าน เมื่อแก้สำเร็จ ทั้งคู่จะกลับมาที่ทางเดินเดิมและต้องเข้าประตูท้ายด่านพร้อมกัน

| ลานปริศนา | วิธีเริ่ม |
| --- | --- |
| Canopy Relay | Ember ค้างตราด้านซ้ายให้ Tide ข้ามไปกดสลัก จากนั้น Ember ข้ามไปยืนตราปลายทางคู่กับ Tide |
| Counterweight Court | Tide ค้างแผ่นต้นทางให้ Ember ข้าม พอ Ember กดสลักแล้วให้ไปค้างแผ่นถ่วงฝั่งไกล Tide จึงข้ามไปกดปลดล็อกได้ |
| Signal Observatory | Ember ส่ง Tide ข้ามไปเปิดแผ่นส่งสัญญาณ ให้ Tide ค้างแผ่นและบอกลำดับสัญลักษณ์แก่ Ember ที่หน้าปัด Ember กด E เพื่อเลือกและ F เพื่อยืนยันทีละตัว |

| ผู้เล่น | เดิน | กระโดด | ใช้กลไกหรือเปลี่ยนหน่วย | ทดสอบหน่วย |
| --- | --- | --- | --- | --- |
| P1 · Ember | WASD | Space | E | F |
| P2 · Tide | ปุ่มลูกศร | Ctrl ขวา | Shift ขวา | / |

ใช้ Q เพื่อรีเซ็ตปริศนาปัจจุบัน, R เริ่มด่านใหม่ และ Esc พักเกมร่วมกัน

## เส้นทางสามด่าน

| ด่าน | เส้นทางและกลไก |
| --- | --- |
| Floating Forest | ดันลูกบอลรูนลงเบ้าแล้วจับคู่ทิศกังหันกับลูกศรสลัก จากนั้นกลับไปสอบเทียบแกนรูนที่กังหันกลาง โดยเลือกจาก mm, cm และ m ให้พอดีช่อง 120 mm |
| Ancient Ruins | ยกสะพานและวางกล่องบนแผ่นน้ำหนัก แล้ววางตุ้มให้ได้ 5 กก. พร้อมรักษาสมดุล จากนั้นไปที่ Copper Court เพื่อเลือกหน่วย g, kg หรือ t ให้ได้ 5,000 g |
| Crystal Sanctuary | เก็บคริสตัล 3 อันแล้วส่งแสงสีทองผ่าน Crescent → Star → Sun → แท่นรับ จากนั้นเลือกหน่วย cm, m หรือ km ให้สะพานพอดีกับระยะ 600 cm ที่ Sun Garden |

ดูเหตุผลที่ออกแบบแต่ละด่านและวิธีทำทรัพยากรในทีมได้จาก [บันทึกออกแบบปริศนา](Submission_Preparation/Sketch_Idea/PUZZLE_DESIGN_TH.md)

ฉากปัจจุบันใช้สกายโดมไล่สีและเมฆบาง พื้นและต้นไม้เป็นเขียวหม่น หินอมม่วง ทางเดินสีครีมอมชมพู และเงาวัตถุนุ่มลง ถ้า Unity เปิดฉากไว้ก่อนอัปเดต ให้หยุด Play แล้วเปิดฉากนั้นจาก **Assets/Game/Scenes** อีกครั้ง ดู [ภาพจาก Unity ทั้งสามด่าน](Final_Game/Reports/Garden_Look/) และ [ผลทดสอบการยืนตราของทั้งสามด่าน](Final_Game/Reports/Guardians/PlaytestReport.md)

Build Settings ของต้นฉบับเปิดใช้สี่ฉากตามลำดับ MainMenu → Floating Forest → Ancient Ruins → Crystal Sanctuary ดูผลทดสอบจากทีมเดิมได้ใน [รายงานตรวจฉาก](Final_Game/Reports/ValidationReport.md) และ [รายงาน Playtest](Final_Game/Reports/PlaytestReport.md)

ตรวจฉากรุ่นเพิ่มแท่นหน่วยบน Windows ด้วย Unity **6000.6.7f1** ผ่านทั้งเมนูหลักและสามด่านโดยพบ 0 ข้อผิดพลาดและ 0 คำเตือน ส่วน Playtest อัตโนมัติผ่านครบ 101 รายการ ดู [รายงานตรวจฉาก](Final_Game/Reports/Campaign_Units/ValidationReport.md) และ [รายงาน Playtest](Final_Game/Reports/Campaign_Units/PlaytestReport.md)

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
