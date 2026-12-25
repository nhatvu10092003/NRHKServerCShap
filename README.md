# Ngọc Rồng Hoàn Ký Server

> **Dự án:** Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
> **Tác giả:** Nhật Vũ
> **Điện thoại:** 0348253995
> **Email:** nhatvu.nvstudio@gmail.com
> **Thương hiệu:** Ngọc Rồng Hoàn Ký

Máy chủ game nhập vai Ngọc Rồng Hoàn Ký viết bằng C# trên nền .NET 10, giao tiếp với client Unity qua giao thức TCP nhị phân tương thích với dòng game Ngọc Rồng (NRO). Dữ liệu game và người chơi được nạp/lưu từ MySQL.

---

## 1. Tính năng chính

- **Mạng & phiên:** máy chủ TCP bất đồng bộ trên cổng `14445`, mã hóa luồng bằng key động, gói lô (batch), mã hóa Base64 cho gói thường, định dạng đặc biệt 28-bit cho một số lệnh.
- **Bảo mật:** thử thách ma trận (Matrix Challenge) kích thước 5, modulus `4294967291` cho cả PC và Mobile, tùy chọn ECC NIST P-256, kiểm tra DLL hợp lệ, BCrypt (tắt mặc định).
- **Tài khoản & nhân vật:** đăng nhập, tạo nhân vật, danh sách nhân vật, vào game, lưu dữ liệu tự động theo chu kỳ.
- **Thế giới:** bản đồ, khu vực (zone), NPC, quái (mob), boss, vật phẩm rơi trên đất, đổi khu vực, teleport.
- **Chiến đấu:** đánh quái, đánh boss, PK, tỉ thí, hiệu ứng chiến đấu, kỹ năng.
- **Nhiệm vụ & NPC:** hội thoại NPC, menu nhiệm vụ, nhiệm vụ bò mông, sự kiện.
- **Vật phẩm & trang bị:** túi đồ, rương, trang bị, vật phẩm thời hạn, đệ tử, đệ tử mini, item CMS.
- **Cửa hàng:** cửa hàng NPC, bán vật phẩm, ký gửi (consignment).
- **Chế tạo & nâng cấp:** ghép đá, nâng cấp trang bị, pha lê hóa, ủy thác, đổi đời VIP, nâng cấp Porata, linh thú, ấn linh thú, hủy diệt, kích hoạt, tách đồ, nhập đá, nhập ngọc...
- **Tính năng cộng đồng:** chat thế giới/bang hội, bang hội, bạn bè, giao dịch, cờ (flag), xếp hạng (top sức mạnh, top ngày, top tuần...), xuất top, thưởng top.
- **Sự kiện & minigame:** vòng quay may mắn, câu cá, kéo búa bao, nước mía, đập bóng, con số may mắn, quốc khánh, lồng đèn, lô tô...
- **Rồng thần & ngoại truyện:** gọi rồng thần (1–7 sao), rồng thần đen, Babidi, trứng Mabu, võ đài, đại hội võ thuật.
- **Thành tựu & bộ sưu tập:** hệ thống thành tựu, bộ sưu tập vật phẩm.
- **Tiện ích:** voice chat (cổng `14446`), thông báo Telegram (tuỳ chọn).

---

## 2. Công nghệ sử dụng

| Thành phần | Phiên bản / Ghi chú |
|---|---|
| Ngôn ngữ | C# (`LangVersion latest`) |
| Nền tảng | .NET 10 (`net10.0`) |
| Cơ sở dữ liệu | MySQL / MariaDB (`utf8mb4`) |
| Thư viện MySQL | `MySqlConnector` 3.0.0 |
| Băm mật khẩu | `BCrypt.Net-Next` 4.2.0 |
| Assembly | `NgocRongHoanKy.Server` |
| Namespace gốc | `NgocRongHoanKy` |

---

## 3. Cấu trúc thư mục

```
NgocRongHoanKy_Server_CShap/
├── Program.cs                      # Điểm vào: banner, vòng lặp console, dừng an toàn
├── NgocRongHoanKy_Server_CShap.csproj
├── Config/                         # Toàn bộ cấu hình JSON của máy chủ (copy ra thư mục build)
│   ├── server.json                 # Cổng, tên server, phiên bản dữ liệu, cụm server
│   ├── database.json               # Kết nối MySQL & tham số pool
│   ├── game.json                   # Thông số game, thông báo, tính năng
│   ├── rates.json                  # Tỉ lệ kinh nghiệm, rơi đồ, sao...
│   ├── rates.ini                   # Tỉ lệ dạng INI (tham khảo/tương thích)
│   ├── security.json               # Ma trận, ECC, xác thực DLL, BCrypt
│   └── telegram.json               # Gửi log/CCU qua Telegram (tuỳ chọn)
├── Constants/                      # Hằng số giao thức, tên NPC/quái/vật phẩm/bản đồ
├── Database/                       # Kết nối MySQL & hướng dẫn schema (SchemaGuide.md)
├── Models/                         # Mô hình dữ liệu người chơi / tài khoản
├── Network/                        # Tầng giao thức: Session, Message, Service, MessageHandler
├── Repositories/                   # Truy vấn MySQL (người chơi, game data, bang hội, cửa hàng...)
├── Security/                       # Ma trận thử thách & ECC
├── Server/                         # Khởi động máy chủ, cấu hình, nạp dữ liệu, đường dẫn
├── Game/
│   ├── Achievements/               # Thành tựu & bộ sưu tập
│   ├── Combat/                     # Chiến đấu, tỉ thí, giữ chỗ
│   ├── Combining/                  # Chế tạo, nâng cấp, pha lê, ủy thác...
│   ├── Effects/                    # Kho dữ liệu hiệu ứng
│   ├── Extras/                     # Rồng thần, Babidi, đệ tử, CMS, voice chat...
│   ├── Items/                      # Vật phẩm, sử dụng vật phẩm
│   ├── Minigames/                  # Các minigame & sự kiện
│   ├── Npcs/                       # Menu NPC
│   ├── Players/                    # Player (chia partial theo chức năng), User
│   ├── Rankings/                   # Bảng xếp hạng
│   ├── Shops/                      # Cửa hàng & ký gửi
│   ├── Skills/                     # Kỹ năng
│   ├── Social/                     # Bang hội, bạn bè, chat, giao dịch, cờ
│   ├── Tasks/                      # Nhiệm vụ
│   └── World/                      # Bản đồ, khu vực, quái, boss, vật phẩm đất
├── Utils/                          # Log, thời gian Java, tiện ích
├── Data/
│   ├── Database/                   # File SQL dump & SqlScripts
│   ├── GameData/                   # Dữ liệu game tĩnh (mob...)
│   └── Resources/                  # Tài nguyên gửi cho client (data, image, map...)
├── Logs/                           # Log máy chủ theo ngày: server-YYYYMMDD.log
├── bin/ , obj/                     # Thư mục build
└── .vs/                            # Thư mục Visual Studio
```

---

## 4. Yêu cầu môi trường

- **.NET SDK 10** trở lên (`dotnet --version`).
- **MySQL 8 / MariaDB 10.4+** đang chạy, có schema chứa dữ liệu game (mặc định `ngocrong`).
- Cấu hình kết nối MySQL khớp trong `Config/database.json`.
- Cổng `14445` (game) và `14446` (voice, nếu bật) chưa bị chiếm.
- Client tương thích: `Client_NRHoanKy_Unity6` / `HUNR_Client` với phiên bản client `0.0.7`.

---

## 5. Cài đặt & chạy

### 5.1. Lấy mã nguồn & build

```powershell
cd D:\NRO\NgocRongHoanKy_Server_CShap
dotnet restore
dotnet build
```

### 5.2. Chạy máy chủ

```powershell
dotnet run
```

Hoặc chạy trực tiếp file thực thi sau khi build:

```powershell
.\bin\Debug\net10.0\NgocRongHoanKy.Server.exe
```

Truyền thư mục cấu hình riêng (tham số đầu tiên):

```powershell
.\bin\Debug\net10.0\NgocRongHoanKy.Server.exe D:\NRO\NgocRongHoanKy_Server_CShap\Config
```

Khi khởi động thành công, bảng điều khiển hiển thị:

```
==============================================================
                 NGỌC RỒNG HOÀN KÝ SERVER
                 Nền tảng: C# / .NET 10
                 Tác giả: Nhật Vũ
                 Điện thoại: 0348253995
                 Email: nhatvu.nvstudio@gmail.com
==============================================================
[...] [INFO] Cấu hình ma trận: PC MOD=4294967291, Mobile MOD=4294967291
[...] [OK] Máy chủ TCP đang lắng nghe tại 0.0.0.0:14445
[...] [OK] Ngọc Rồng Hoàn Ký đã khởi động (phiên bản nv_1.0.0-beta).
```

### 5.3. Dừng máy chủ

- Gõ `stop` (hoặc `exit`) trong cửa sổ console, hoặc nhấn `Ctrl+C`.
- Máy chủ sẽ lưu dữ liệu người chơi và đóng kết nối an toàn.

---

## 6. Cấu hình chi tiết

Toàn bộ cấu hình nằm trong thư mục `Config/` và được copy vào thư mục output khi build (`CopyToOutputDirectory=PreserveNewest`).

### 6.1. `Config/server.json`

| Trường | Ý nghĩa | Giá trị mặc định |
|---|---|---|
| `server.id` | ID máy chủ | `1` |
| `server.name` | Tên máy chủ | `Ngọc Rồng Hoàn Ký` |
| `server.host` | Địa chỉ lắng nghe TCP | `0.0.0.0` |
| `server.port` | Cổng game TCP | `14445` |
| `server.voicePort` | Cổng voice chat | `14446` |
| `server.redirect` | Chuyển hướng cụm server | `false` |
| `server.backlog` | Hàng đợi kết nối TCP | `10000` |
| `server.maxSessionsPerIp` | Số phiên tối đa mỗi IP | `5` |
| `server.whitelistIp` | IP được ưu tiên / whitelist | `222.252.0.116` |
| `server.autoSaveDelayMs` | Chu kỳ tự động lưu dữ liệu (ms) | `300000` |
| `server.pingIntervalMs` | Chu kỳ ping (ms) | `600000` |
| `server.timeoutMs` | Thời gian timeout phiên (ms) | `600000` |
| `server.heartbeatIntervalSeconds` | Chu kỳ heartbeat (giây) | `5` |
| `server.sendQueueLimit` | Giới hạn hàng đợi gửi | `2048` |
| `server.sendBatchWindowMs` | Cửa sổ gom gói (ms) | `2` |
| `server.sendBatchMaxMessages` | Số gói tối đa mỗi lô | `50` |
| `versions.clientVersionPc` / `clientVersionMobile` | Phiên bản client yêu cầu | `0.0.7` |
| `versions.dataVersion` | Phiên bản dữ liệu game (gửi cho client để tải lại `NR_part`, `NR_skill`...) | `2` |
| `versions.itemVersion` / `mapVersion` / `skillVersion` | Phiên bản item / map / skill | `1` / `4` / `1` |
| `cluster.servers` | Danh sách cụm server gửi cho client | `127.0.0.1:14445` |

> **Lưu ý:** khi thay đổi dữ liệu game tĩnh (ví dụ bảng `nr_part`) nên tăng `versions.dataVersion` để client tải lại dữ liệu mới thay vì dùng cache.

### 6.2. `Config/database.json`

| Trường | Ý nghĩa |
|---|---|
| `host` / `port` | Địa chỉ MySQL (mặc định `127.0.0.1:3306`) |
| `database` | Tên schema chứa dữ liệu `nr_*` (mặc định `ngocrong`) |
| `user` / `password` | Tài khoản MySQL |
| `charset` | Bộ ký tự kết nối (`utf8mb4`) |
| `pool.minSize` / `maxSize` | Kích thước pool kết nối |
| `pool.connectionTimeoutMs` | Timeout lấy kết nối từ pool |
| `pool.idleTimeoutMs` / `maxLifetimeMs` | Thời gian sống của kết nối |

### 6.3. `Config/game.json`

Thông số hiển thị và tính năng: tỉ lệ kinh nghiệm, số lượng vật phẩm tối đa, phiên bản dữ liệu game, tên website (`nrhk.nvstudio.site`), khẩu hiệu, viết tắt (`NRHK`), các cờ tính năng (`maintenance`, `modeAdmin`, `modeComingSoon`, `npcBoMong`, `modeMapTet`, `modeMapNoel`, `guestLoginEnabled`...) và các thông báo hiển thị cho người chơi.

### 6.4. `Config/rates.json` và `Config/rates.ini`

- `experienceRate`: hệ số kinh nghiệm (`2500`).
- `mobRewardRate`: hệ số thưởng quái (`250`).
- `bossRewardRate`: hệ số thưởng boss (`100`).
- `starRates`: bảng tỉ lệ sao (số sao, tỉ lệ, giới hạn sức mạnh...).
- `SoSao`: cấu hình sao, thời gian hồi (`dothancold`, `huydietcold`, `docuoicold`).

### 6.5. `Config/security.json`

| Trường | Ý nghĩa |
|---|---|
| `matrixChallenge.enabled` | Bật thử thách ma trận |
| `matrixChallenge.matrixSize` | Kích thước ma trận (`5`) |
| `matrixChallenge.pcMod` / `mobileMod` | Modulus cho PC / Mobile (`4294967291`) |
| `matrixChallenge.pc` / `mobile` | Cấu hình deviceIds, keyFile/key riêng |
| `ecc.enabled` | Bật thử thách ECC (mặc định `false`) |
| `ecc.curve` | Đường cong ECC (`NIST P-256`) |
| `multiLayerCrypto` | Timeout và số lần sai tối đa của mã hóa nhiều lớp |
| `validDllCheck` | Kiểm tra danh sách DLL hợp lệ |
| `bcryptEnabled` | Bật băm mật khẩu BCrypt |

> Modulus ma trận trong `security.json` **phải khớp** với modulus trong client (`ModConfiguration` / ma trận trong Unity), nếu không client sẽ bị ngắt ở bước xác thực.

### 6.6. `Config/telegram.json`

Tuỳ chọn gửi thông báo qua Telegram (`enabled`, `botToken`, `chatId`, `logCcu`). Mặc định tắt.

---

## 7. Cơ sở dữ liệu

- Máy chủ đọc/ghi trực tiếp MySQL thông qua `MySqlConnector` (lớp `Database/Database.cs` và `Repositories/`).
- Dữ liệu game tĩnh được nạp từ các bảng `nr_*` (ví dụ `nr_part`, `nr_skill`, `nr_map`, `nr_map_template`, `nr_npc_template`, `nr_mob_template`, `nr_item_template`, `nr_item_option_template`, `nr_effect`, `nr_effect_data`, `nr_task_template`...).
- Dữ liệu người chơi: `nr_user`, `nr_player`, `nr_player_data`, bang hội, ký gửi, giao dịch...
- File dump tham khảo trong `Data/Database/` (`ssnr_1.11.2026.sql`, `nrobaby_1.05.2025.04.21.56.sql`).
- Hướng dẫn schema chi tiết: xem [`Database/SchemaGuide.md`](Database/SchemaGuide.md).

Ví dụ import nhanh (XAMPP/MySQL trên Windows):

```powershell
& "G:\xampp\mysql\bin\mysql.exe" -u root --default-character-set=utf8mb4 -e "CREATE DATABASE IF NOT EXISTS ngocrong CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;"
& "G:\xampp\mysql\bin\mysql.exe" -u root --default-character-set=utf8mb4 ngocrong -e "SOURCE D:/NRO/NgocRongHoanKy_Server_CShap/Data/Database/ssnr_1.11.2026.sql;"
```

> Nếu máy chủ khởi động mà báo `Không thể nạp dữ liệu game từ cơ sở dữ liệu`, hãy kiểm tra MySQL đang chạy và thông tin trong `Config/database.json`.

---

## 8. Giao thức & tương thích client

- Cổng TCP: `14445` (`Config/server.json`).
- Client mặc định kết nối `127.0.0.1:14445` (xem `Client_NRHoanKy_Unity6/Assets/Scripts/Mods/ModConfiguration.cs`, trường `ip = "Ngọc Rồng Hoàn Ký 1:127.0.0.1:14445:0,0,0"`).
- **Khung gói:**
  - Gói thường: `1 byte command + 3 byte độ dài big-endian + payload` (payload thường được mã hóa Base64 trước khi gửi).
  - Gói đặc biệt (`-32, -66, 11, -67, -74, -87, 66, 120, 59, 60`): `1 byte command + 4 byte độ dài 28-bit little-endian lệch 128 + payload`.
  - Gói batch `115`: `short count` + nhiều gói `(sbyte command, int length, bytes payload)`.
  - Luồng được XOR với key động (bắt đầu từ gói `-27` / KEY).
- **Luồng đăng nhập – chọn nhân vật:**
  1. Client kết nối → gửi `-27` → server trả key.
  2. Client gửi thông tin client (`-29/2`), server trả danh sách server, resource version, DLL hợp lệ.
  3. Server gửi thử thách ma trận `120` → client trả kết quả `120` → server gửi `121` (ECC/hoàn tất xác thực).
  4. Client đăng nhập `-29` (sub 0) → server trả `-28/4` (phiên bản dữ liệu), client yêu cầu dữ liệu (`-87`, `-28/6,7,8`).
  5. Client gửi `-38` (rỗng) → server trả `cmd 0` danh sách nhân vật; client gửi `-38` kèm `int playerID` → server nạp nhân vật và vào game.

---

## 9. Lệnh bảng điều khiển

Gõ lệnh trong cửa sổ console của máy chủ:

| Lệnh | Công dụng |
|---|---|
| `help` hoặc `?` | Hiển thị danh sách lệnh |
| `online` | Xem số người chơi online / số kết nối |
| `save` | Lưu dữ liệu toàn bộ người chơi ngay lập tức |
| `chat <nội dung>` | Gửi thông báo hệ thống đến người chơi |
| `big <nội dung>` | Gửi thông báo lớn (big message) toàn server |
| `confirm` | Gửi yêu cầu xác nhận phiên tới tất cả người chơi |
| `stop` hoặc `exit` | Dừng máy chủ an toàn |

---

## 10. Log & lưu dữ liệu

- Log ghi ra console và file `Logs/server-YYYYMMDD.log` (ví dụ `Logs/server-20261224.log`).
- Các mức log: `INFO`, `OK`, `WARN`, `DEBUG`, `ERROR` (lỗi trùng lặp được ghi file một lần kèm stack trace).
- Tự động lưu dữ liệu người chơi theo `server.autoSaveDelayMs` (mặc định 5 phút); gửi xác nhận phiên định kỳ mỗi 60 giây.
- Có thể lưu thủ công bằng lệnh `save`.

---

## 11. Xử lý sự cố thường gặp

| Hiện tượng | Nguyên nhân / Cách xử lý |
|---|---|
| `Khởi động máy chủ thất bại: Only one usage of each socket address...` | Cổng `14445` đang bị tiến trình khác chiếm (một server cũ hoặc instance test đang chạy). Tắt tiến trình cũ hoặc đổi cổng trong `Config/server.json`. |
| `Unable to connect to any of the specified MySQL hosts` | MySQL chưa chạy hoặc sai thông tin trong `Config/database.json`. |
| `Không thể nạp dữ liệu game từ cơ sở dữ liệu` | Thiếu bảng/dữ liệu `nr_*` hoặc sai tên schema; kiểm tra lại dump đã import. |
| Client báo `Xác thực thất bại` | Modulus ma trận trong `Config/security.json` không khớp client hoặc client gửi sai ma trận. |
| Client tải dữ liệu cũ (sai part, thiếu hình...) | Tăng `versions.dataVersion` trong `Config/server.json` rồi khởi động lại server để client tải lại dữ liệu. |
| Client không vào được cổng `14445` | Kiểm tra `server.host` (`0.0.0.0`), firewall và cấu hình IP trong client. |

---

## 12. Đóng góp & bản quyền

- Mã nguồn phục vụ dự án **Ngọc Rồng Hoàn Ký**.
- Tác giả: **Nhật Vũ** — Điện thoại: `0348253995` — Email: `nhatvu.nvstudio@gmail.com`.
- Mọi tệp mã nguồn trong dự án đều mang tiêu đề tác giả và thương hiệu Ngọc Rồng Hoàn Ký.
