# Windows Build

โปรเจกต์ต้นฉบับอยู่ใน `Final_Game/` และระบุ Unity `6000.6.7f1` ใน `ProjectSettings/ProjectVersion.txt`

1. เมื่อทีมเลือกรุ่นที่จะส่ง ให้เปิด **File → Build Profiles** เลือก **Windows** และสถาปัตยกรรม **Intel 64-bit** ใช้ Build ปกติโดยปิด **Development Build**
2. ตรวจรายการฉากของโปรไฟล์ให้มี MainMenu, Stage1_FloatingForest, Stage2_AncientRuins, Stage3_CrystalSanctuary, TrainingIsle, StoryIntro และ StoryEnding แล้ว Build เป็น `Sink and Soar.exe`
3. ตั้งชื่อโฟลเดอร์ผล Build และ ZIP ให้ตรงกัน ตัวอย่างรูปแบบชื่อ `รหัสสมาชิกคั่นด้วยขีดล่าง_GameProject_SinkAndSoar` ให้ใช้รหัสจริงและรูปแบบตามประกาศอาจารย์
4. ZIP ทั้งโฟลเดอร์ผล Build เพื่อเก็บ exe, โฟลเดอร์ `Sink and Soar_Data`, DLL และไฟล์ที่ Unity สร้างไว้ด้วยกัน แล้ววาง ZIP ในโฟลเดอร์นี้
5. แตก ZIP ไปยังโฟลเดอร์ใหม่แล้วเปิดไฟล์ exe ตรวจหน้าเมนู, How to Play, ปุ่มของผู้เล่นทั้งสอง, การผ่านด่าน 1–3, ฉากเปิด–จบ และเสียง

สถานะตอนเตรียมชุดส่งยังรอ Build รุ่นสุดท้ายและผลทดสอบไฟล์ที่แตกจาก ZIP
