# ไฟล์เสียงของเกม

เกมโหลดไฟล์ WAV ที่มีอยู่ในโฟลเดอร์นี้จาก JAR ใช้ชื่อไฟล์เดิมเมื่อเปลี่ยนเสียง แล้ว build เกมใหม่

| ไฟล์ | จังหวะที่เล่น |
|---|---|
| `ambience.wav` | เสียงบรรยากาศวนระหว่างเล่น |
| `bossfight.wav` | เพลงวนตั้งแต่เข้าห้องบอสจนจบการต่อสู้ |
| `step.wav` | ผู้เล่นเดินสำเร็จ |
| `sword.wav` | ฟันดาบ |
| `enemy-hit.wav` | ศัตรูได้รับความเสียหาย |
| `player-hurt.wav` | ผู้เล่นถูกโจมตี |
| `door.wav` | ไขประตู |
| `chest-unlock.wav` | เปิดหีบครั้งแรก รวมถึงหลังยืนยันจ่ายค่าคำสาป หากโหลดไม่ได้จะลอง `chest-open.wav` แล้วใช้ `door.wav` เป็นตัวสำรอง |
| `pickup.wav` | เก็บของ |
| `potion.wav` | ดื่มยาสำเร็จ |
| `surge.wav` | ใช้ Surge สำเร็จ หรือปาระเบิดสำเร็จ |
| `cleave.wav` | ใช้ Cleave สำเร็จ |
| `brace.wav` | ใช้ Brace สำเร็จ |
| `frost-bind.wav` | ใช้ Frost Bind สำเร็จ |
| `fire-bolt.wav` | ใช้ Fire Bolt สำเร็จ |
| `life-drain.wav` | ใช้ Life Drain สำเร็จ |
| `dragon-attack.wav` | เริ่มพ่นไฟ ทั้งเมื่อโดนผู้เล่นและเมื่อผู้เล่นหลบได้ |
| `dragon-hurt.wav` | มังกรได้รับความเสียหาย |
| `buy.wav` | ซื้อของสำเร็จ |
| `sell.wav` | ขายของสำเร็จ |
| `level-up.wav` | ขึ้นเลเวล |
| `victory.wav` | จบด่าน |
| `defeat.wav` | แพ้เกม |
| `ui-click.wav` | กดปุ่มทั่วไป |
| `ui-equip.wav` | สวมอุปกรณ์สำเร็จ |
| `ui-unequip.wav` | ถอดอุปกรณ์สำเร็จ |
| `ui-inventory.wav` | เปิดหรือปิดกระเป๋าด้วยปุ่ม Inventory |
| `ui-skill.wav` | เปิดหรือปิดหน้าสกิลด้วยปุ่ม Skill |

หากเปลี่ยนไฟล์ แนะนำ WAV แบบ PCM 16-bit mono ที่ 22,050 Hz สำหรับเสียงบรรยากาศควรใช้ไฟล์ที่จุดต้นและท้ายต่อกันได้เพื่อให้เล่นวนได้ลื่นไหล

รวมเข้ากับ Endless จาก main 4eab0cf: ActionSoundPolicy แยก cue ทันทีจาก animation impact/strike, รองรับ FLOOR_DESCENDED, poison, Bomb และ Cleave ที่ฆ่าเป้าด้านข้างโดยไม่เพิ่ม world turn หรือ damage
