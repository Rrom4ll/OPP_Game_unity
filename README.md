# The Sunken Ward — Unity

เวอร์ชัน Unity ของเกม Java เดิม พอร์ตระบบเป็น C# โดยคงกติกา เนื้อหา ภาพ ASCII มุมมองบุคคลที่หนึ่ง เมนู และเสียงเดิมไว้

## เปิดเล่น

เปิดโปรเจกต์นี้ด้วย **Unity 6000.7.0f1** แล้วกด **Play** ในฉาก `Assets/unity.unity` เกมจะเปิดเมนูหลักอัตโนมัติ เลือก New Run และเลือก Vanguard, Duelist หรือ Arcanist

`SunkenWardBootstrap` สร้างตัวรันและ Canvas ระหว่าง Play Mode โดยเก็บวัตถุเดิมในฉากไว้ เมื่อ Unity รีโหลดสคริปต์ระหว่างเล่น เกมจะกลับมาเริ่มที่เมนูหลัก

## ปุ่มหลัก

| ปุ่ม | การทำงาน |
|---|---|
| W / A / D / S | เดินหรือโจมตีเป้าข้างหน้า / หันซ้าย / หันขวา / ถอย |
| 1–4 / E | ใช้สกิลที่ติดตั้ง / หน้าสกิล |
| I / P | กระเป๋า / ตัวละครและอุปกรณ์ |
| M / F3 | แผนที่ / บันทึกและ Seed |
| R / C | เปิดและโหลดปืนหรือโหลดหน้าไม้ / ปิดรังปืน |
| B / N / H | วนกระสุนอาวุธ / วนลูกดอก / ขว้างลูกดอก |
| G / Z / C | ท่าประจำอาชีพและการก้าวของ Duelist ตามสถานะ |
| T / F | ซื้อขาย / Fusion เมื่ออยู่ในระยะ |
| Enter / Esc | ยืนยัน / ปิดหน้าจอหรือ Pause ตามสถานะ |

## ระบบที่พอร์ต

ระบบเทิร์นและ AI, Seed และด่านต่อเนื่อง, ประตูและกุญแจ, หีบและการ์ดรางวัล, ความเสี่ยงและคำสาป, เลเวลและ Mastery, Mana/WP/สกิล/สถานะ, อุปกรณ์และเครื่องประดับทั้ง 12 แบบ, ปืน/ธนู/หน้าไม้/ลูกดอกและชนิดกระสุน, ความจุกระเป๋า, พ่อค้าและ Fusion, Warden/Dragon/Rootbound Grove/Hollow Treant รวมถึงฉากทดสอบเดิมทั้ง 23 ฉาก

ทรัพยากรอยู่ใน `Assets/SunkenWard/Resources` รวมภาพ ASCII เสียง WAV 34 ไฟล์ และ Pixelify Sans พร้อมใบอนุญาต OFL ภาพใช้ตัววาดของ Unity พร้อมค่าระยะตัวอักษรจาก Java; รูปร่างขอบตัวอักษรและการเกลี่ยสีอาจต่างเล็กน้อยระหว่างตัววาดสองระบบ

## โครงสร้าง

- `Assets/SunkenWard/Core` — กติกาเกม C# และตัวสุ่มที่เข้ากันได้กับ Java
- `Assets/SunkenWard/Presentation` — ภาพ ASCII, UI, อินพุตตามสถานะ และจังหวะแอนิเมชัน
- `Assets/SunkenWard/Runtime` — การเชื่อมกับ Unity, Canvas, Input System และเสียง
- `Assets/SunkenWard/Tests` — ชุดตรวจที่รวมเฉพาะ Editor หรือการทดสอบ headless
- `Tools/Parity` — ตัวตรวจเปรียบเทียบ Java/C# และสคริปต์ตรวจ Unity

โปรเจกต์ Java ต้นฉบับ `OOP_Game` เก็บไว้แยกจากโปรเจกต์นี้ การสร้างข้อมูลอ้างอิงใช้สำเนาภายใน `Temp/java-reference` เท่านั้น

## ตรวจสอบ

ผลตรวจและข้อจำกัดอยู่ใน [PORT_REVIEW.md](PORT_REVIEW.md)

```powershell
dotnet run --project Tools/Parity/RngParity.csproj
dotnet run --project Tools/Parity/CoreTests.csproj
dotnet run --project Tools/Parity/CoreParity.csproj -- Temp/parity/baselines
dotnet run --project Tools/Parity/PresentationSmoke.csproj
```

คำสั่งทดสอบเหล่านี้ใช้ .NET SDK และไฟล์อ้างอิงตามรายงาน; การเล่นใน Unity ใช้สคริปต์และทรัพยากรใน `Assets/SunkenWard` โดยตรง

Windows player รองรับ `--seed <code>`, `--scenario <id>`, `--fixed-map` และ `--map-size small|medium|large` เช่น `SunkenWard.exe --scenario ranged-gallery`

Windows build ที่ตรวจแล้ว: [SunkenWard.exe](Builds/SunkenWard/SunkenWard.exe) — เก็บไฟล์ข้อมูลข้างตัวเกมไว้ด้วย

