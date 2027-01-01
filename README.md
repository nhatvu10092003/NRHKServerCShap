# Ngọc Rồng Hoàn Ký Server

> **Dự án:** Ngọc Rồng Hoàn Ký Server (C# / .NET 10)  
> **Tác giả:** Nhật Vũ  
> **Điện thoại:** 0348253995  
> **Email:** nhatvu.nvstudio@gmail.com  
> **Thương hiệu:** Ngọc Rồng Hoàn Ký (NRHK)

Máy chủ game nhập vai Ngọc Rồng Hoàn Ký viết bằng C# trên nền .NET 10, giao tiếp với client Unity qua giao thức TCP nhị phân tương thích dòng game Ngọc Rồng (NRO). Dữ liệu game và người chơi được nạp/lưu từ MySQL/MariaDB.

> **Tài liệu liên quan:** xem [`ROADMAP.md`](ROADMAP.md) để biết chức năng đã triển khai, các phần còn thiếu so với bản Java và trạng thái xác minh build/runtime.

---

## 1. Tính năng chính

- **Mạng & phiên:** TCP bất đồng bộ trên cổng game `14445`, khóa luồng động (XOR key), mã hóa Base64 cho gói thường, khung 28-bit cho gói đặc biệt, gói lô (batch `115`), hàng đợi gửi có giới hạn và cơ chế heartbeat/ping/timeout.
- **Tài khoản & nhân vật:** đăng nhập, đăng ký/kích hoạt, tạo nhân vật, danh sách nhân vật, vào game, lưu dữ liệu tự động theo chu kỳ.
- **Bảo mật:**
  - Thử thách ma trận (`MATRIX_CHALLENGE`): kích thước 5, modulus `4294967291` cho PC/Mobile, deviceIds và khóa cấu hình riêng trong `Config/security.json`.
  - Xác thực đa lớp (`MULTI_LAYER_CHALLENGE = 59`, `MULTI_LAYER_RESPONSE = 60`): sinh challenge gồm VRF, Commitment, ECC, Pairing, Zero-Knowledge; xác minh phản hồi của client và ghi log kết quả. Challenge được khởi tạo nền khi bật cấu hình để giảm độ trễ phản hồi đầu tiên; challenge hết hạn theo `challengeTimeoutSeconds`, và phiên bị ngắt khi số lần xác thực thất bại đạt `maxFailures`.
  - Tùy chọn ECC, kiểm tra DLL hợp lệ, BCrypt: có trường cấu hình trong `security.json` (xem bảng cấu hình để biết trạng thái áp dụng hiện tại).
- **Thế giới:** bản đồ, khu vực (zone), NPC, quái (mob), boss, vật phẩm rơi trên đất, đổi khu vực, teleport, võ đài/đại hội võ thuật.
- **Chiến đấu:** đánh quái, đánh boss, PK, tỉ thí, hiệu ứng chiến đấu, kỹ năng.
- **Nhiệm vụ & NPC:** hội thoại NPC, menu nhiệm vụ, nhiệm vụ bò mông, sự kiện.
- **Vật phẩm & trang bị:** túi đồ, rương, trang bị, vật phẩm thời hạn, đệ tử (nạp/xem thông tin/trạng thái cơ bản), đệ tử mini, item CMS.
- **Cửa hàng:** cửa hàng NPC, bán vật phẩm, ký gửi (consignment).
- **Chế tạo & nâng cấp:** ghép đá, nâng cấp trang bị, pha lê hóa, ủy thác, đổi đời VIP, nâng cấp Porata, linh thú, ấn linh thú, hủy diệt, kích hoạt, tách đồ, nhập đá, nhập ngọc, nâng cấp đệ tử...
- **Cộng đồng:** chat thế giới/bang hội/khu vực/riêng tư, bang hội, bạn bè, kẻ thù, giao dịch, cờ (flag), xếp hạng, xuất top, thưởng top.
- **Sự kiện & minigame:** vòng quay may mắn, câu cá, kéo búa bao, nước mía, đập bóng, con số may mắn, quốc khánh, lồng đèn, lô tô, check-in Osin, Babidi, trứng Mabu...
- **Rồng thần:** gọi rồng thần (1–7 sao), rồng thần đen, rồng thần đen mở rộng.
- **Thành tựu & bộ sưu tập:** hệ thống thành tựu, bộ sưu tập vật phẩm.
- **Voice chat:** chat thoại bang hội/khu vực/toàn máy chủ và tin nhắn thoại toàn cầu qua kênh chính (subcommand `-99`), cấu hình nhận thoại.
- **Thông báo Telegram (tuỳ chọn):** gửi thống kê CCU định kỳ mỗi 5 phút và gửi thủ công bằng lệnh `sendtele`, đọc thông tin xác thực hoàn toàn từ `Config/telegram.json`.
- **RMS:** lưu/khôi phục dữ liệu RMS của client qua subcommand (`SAVE_RMS = 60`, `LOAD_RMS = 61`), đọc/ghi bảng `nr_player_rms`.
- **Tài nguyên x4:** máy chủ luôn phục vụ gói tài nguyên mức `x4` (`Data/Resources/data/4`, `Data/Resources/image/4`, `Data/GameData/mob/x4`) bất kể mức zoom hiển thị của client.

---

## 2. Công nghệ sử dụng

| Thành phần | Phiên bản / Ghi chú |
|---|---|
| Ngôn ngữ | C# (`LangVersion latest`) |
| Nền tảng | .NET 10 (`net10.0`) |
| Cơ sở dữ liệu | MySQL 8 / MariaDB 10.4+ (`utf8mb4`) |
| Thư viện MySQL | `MySqlConnector` 3.0.0 |
| Băm mật khẩu | `BCrypt.Net-Next` 4.2.0 |
| Assembly | `NgocRongHoanKy.Server` |
| Namespace gốc | `NgocRongHoanKy` |
| Project | `NgocRongHoanKy_Server_CShap.csproj` |

---

## 3. Cấu trúc thư mục

```
NgocRongHoanKy_Server_CShap/
├── Program.cs                      # Điểm vào: banner, vòng lặp console, dừng an toàn
├── NgocRongHoanKy_Server_CShap.csproj
├── README.md
├── ROADMAP.md                      # Trạng thái chức năng, khoảng trống và kế hoạch
├── Config/                         # Cấu hình JSON (copy ra thư mục build)
│   ├── server.json                 # Cổng, tên server, phiên bản, cụm server
│   ├── database.json               # Kết nối MySQL & tham số pool (không commit mật khẩu)
│   ├── game.json                   # Thông số game, cờ tính năng, thông báo
│   ├── rates.json                  # Tỉ lệ kinh nghiệm, rơi đồ, sao...
│   ├── rates.ini                   # Tỉ lệ dạng INI (tương thích/tham khảo)
│   ├── security.json               # Ma trận, ECC, xác thực đa lớp, DLL, BCrypt
│   └── telegram.json               # Thông báo CCU qua Telegram (tuỳ chọn)
├── Constants/                      # Hằng số giao thức, tên NPC/quái/vật phẩm/bản đồ
├── Database/                       # Kết nối MySQL & SchemaGuide.md
├── Models/                         # Mô hình dữ liệu người chơi / tài khoản
├── Network/                        # Session, Message, Service, MessageHandler (partial theo chức năng)
├── Repositories/                   # Truy vấn MySQL (người chơi, game data, bang hội, cửa hàng...)
├── Security/                       # MatrixChallengeManager, ECC, MultiLayerCryptoSystem, MultiLayerMessageHandler
├── Server/                         # DragonBallServer, GameServer, ServerConfig, ServerData, TelegramNotifier
├── Game/
│   ├── Achievements/               # Thành tựu & bộ sưu tập
│   ├── Combat/                     # Chiến đấu, tỉ thí, giữ chỗ
│   ├── Combining/                  # Chế tạo, nâng cấp, pha lê, ủy thác...
│   ├── Effects/                    # Kho dữ liệu hiệu ứng
│   ├── Extras/                     # Rồng thần, Babidi, đệ tử, CMS, RMS, voice chat...
│   ├── Items/                      # Vật phẩm, sử dụng vật phẩm
│   ├── Minigames/                  # Các minigame & sự kiện
│   ├── Npcs/                       # Menu NPC
│   ├── Players/                    # Player (partial theo chức năng), User
│   ├── Rankings/                   # Bảng xếp hạng
│   ├── Shops/                      # Cửa hàng & ký gửi
│   ├── Skills/                     # Kỹ năng
│   ├── Social/                     # Bang hội, bạn bè, chat, giao dịch, cờ
│   ├── Tasks/                      # Nhiệm vụ
│   └── World/                      # Bản đồ, khu vực, quái, boss, vật phẩm đất
├── Utils/                          # Log, thời gian Java, tiện ích
├── Data/
│   ├── Database/                   # Dump SQL tham khảo + SqlScripts
│   ├── GameData/mob/x4/            # Dữ liệu chuyển động/hình ảnh quái x4
│   ├── Resources/data/4/           # Gói tài nguyên x4 gửi qua GET_IMAGE_SOURCE
│   ├── Resources/image/4/          # Ảnh nhỏ, nền, hiệu ứng, mob, imgbyname x4
│   ├── Resources/map/              # Dữ liệu bản đồ gửi cho client
│   └── Templates/                  # Dữ liệu mẫu JSON bổ trợ
├── Logs/                           # Log máy chủ theo ngày: server-YYYYMMDD.log
├── bin/ , obj/                     # Thư mục build
└── .vs/                            # Thư mục Visual Studio
```

---

## 4. Yêu cầu môi trường

- **.NET SDK 10** trở lên (`dotnet --version`).
- **MySQL 8 / MariaDB 10.4+** đang chạy, có schema chứa dữ liệu game (cấu hình hiện tại dùng schema `ngocrong`).
- Thông tin kết nối MySQL khớp trong `Config/database.json`.
- Cổng `14445` chưa bị chiếm. (`server.voicePort = 14446` hiện được gửi trong handshake như thông tin dự phòng; máy chủ chưa mở listener riêng trên cổng này, voice chat đang đi qua kết nối TCP chính.)
- Client tương thích:
  - `D:\NRO\NRHKClientUnity6` (Unity 6, đang dùng chính).
  - `D:\NRO\HUNR_Client` (Unity 2022).
  - Địa chỉ server trong client: `Assets/Scripts/Core/GameMidlet.cs` (`PORT = 14445`) và danh sách server trong `Assets/Scripts/Screens/ServerListScreen.cs` (có sẵn `Local:127.0.0.1:14445`).

---

## 5. Cài đặt & chạy

### 5.1. Build

```powershell
cd D:\NRO\NgocRongHoanKy_Server_CShap
dotnet restore
dotnet build
```

> Trạng thái xác minh build gần nhất: xem mục "Xác minh" trong [`ROADMAP.md`](ROADMAP.md).

### 5.2. Chạy máy chủ

```powershell
dotnet run
```

Hoặc chạy file thực thi sau khi build:

```powershell
.\bin\Debug\net10.0\NgocRongHoanKy.Server.exe
```

Truyền thư mục cấu hình riêng (tham số đầu tiên):

```powershell
.\bin\Debug\net10.0\NgocRongHoanKy.Server.exe D:\NRO\NgocRongHoanKy_Server_CShap\Config
```

Khi khởi động thành công, console hiển thị banner và các dòng tương tự:

```
==============================================================
                 NGỌC RỒNG HOÀN KÝ SERVER
                 Nền tảng: C# / .NET 10
                 Tác giả: Nhật Vũ
                 Điện thoại: 0348253995
                 Email: nhatvu.nvstudio@gmail.com
==============================================================
[INFO] Cấu hình ma trận: PC MOD=4294967291, Mobile MOD=4294967291
[OK] Máy chủ TCP đang lắng nghe tại 0.0.0.0:14445
[OK] Ngọc Rồng Hoàn Ký đã khởi động (phiên bản nv_1.0.0-beta).
```

### 5.3. Dừng máy chủ

- Gõ `stop` (hoặc `exit`) trong console, hoặc nhấn `Ctrl+C`.
- Máy chủ lưu dữ liệu người chơi, lưu bang hội và đóng kết nối an toàn.

---

## 6. Cấu hình chi tiết

Toàn bộ cấu hình nằm trong `Config/`. Project copy các tệp `Config/*.*` ra thư mục output khi build (`PreserveNewest`), nhưng `ServerPaths` luôn ưu tiên thư mục gốc dự án có `Config/server.json` và `Data/`.

### 6.1. `Config/server.json`

| Trường | Ý nghĩa | Giá trị hiện tại |
|---|---|---|
| `server.id` | ID máy chủ | `1` |
| `server.name` | Tên máy chủ | `Ngọc Rồng Hoàn Ký` |
| `server.host` | Địa chỉ lắng nghe TCP | `0.0.0.0` |
| `server.port` | Cổng game TCP | `14445` |
| `server.voicePort` | Cổng voice gửi trong handshake (dự phòng) | `14446` |
| `server.redirect` | Cờ chuyển hướng cụm server | `false` |
| `server.backlog` | Hàng đợi kết nối TCP | `10000` |
| `server.maxSessionsPerIp` | Số phiên tối đa mỗi IP (`0` = không giới hạn) | `50` |
| `server.whitelistIp` | Danh sách IP (phân tách bằng dấu phẩy) được bỏ qua giới hạn `maxSessionsPerIp` | `""` |
| `server.autoSaveDelayMs` | Chu kỳ tự động lưu dữ liệu (ms, tối thiểu 30000) | `300000` |
| `server.pingIntervalMs` | Chu kỳ gửi ping (ms) | `600000` |
| `server.timeoutMs` | Thời gian timeout phiên (ms) | `600000` |
| `server.heartbeatIntervalSeconds` | Chu kỳ heartbeat kiểm tra phiên (giây) | `5` |
| `server.sendQueueLimit` | Giới hạn hàng đợi gửi mỗi phiên | `4096` |
| `server.sendBatchWindowMs` | Cửa sổ gom gói (ms) | `2` |
| `server.sendBatchMaxMessages` | Số gói tối đa mỗi lô | `50` |
| `versions.clientVersionPc` / `clientVersionMobile` | Phiên bản client yêu cầu | `0.0.7` |
| `versions.dataVersion` | Phiên bản dữ liệu game gửi trong `UPDATE_VERSION` / `UPDATE_DATA` | `4` |
| `versions.itemVersion` / `mapVersion` / `skillVersion` | Phiên bản item / map / skill | `1` / `4` / `1` |
| `cluster.servers` | Danh sách cụm server gửi cho client | `Ngọc Rồng Hoàn Ký 1` tại `127.0.0.1:14445` |

> **Lưu ý:** khi thay đổi dữ liệu game tĩnh, tăng `versions.dataVersion` trong `server.json` để client tải lại dữ liệu mới thay vì dùng cache.

### 6.2. `Config/database.json`

| Trường | Ý nghĩa |
|---|---|
| `host` / `port` | Địa chỉ MySQL (`127.0.0.1:3306` trong cấu hình hiện tại) |
| `database` | Tên schema chứa dữ liệu `nr_*` (`ngocrong`) |
| `user` / `password` | Tài khoản MySQL — tự điền trong môi trường riêng, không chia sẻ/commit |
| `charset` | Bộ ký tự kết nối (`utf8mb4`) |
| `pool.minSize` / `maxSize` | Kích thước pool kết nối (`32` / `128`) |
| `pool.connectionTimeoutMs` | Timeout lấy kết nối (ms) |
| `pool.idleTimeoutMs` / `maxLifetimeMs` | Thời gian sống của kết nối |

Chuỗi kết nối được dựng trong `ServerConfig.DatabaseSection.BuildConnectionString()` với `SslMode=Preferred`, `AllowUserVariables=true`, `Pooling=true`.

### 6.3. `Config/game.json`

Thông số hiển thị và tính năng hiện tại:

- `exp = 5`, `itemQuantityMax = 1000000`.
- `displayServerVersion = "nv_1.0.0-beta"`, `websiteUrl = "nrhk.nvstudio.site"`, `abbreviation = "NRHK"`.
- `slogan = "Chào mừng bạn đến với Ngọc Rồng Hoàn Ký"`.
- `features`: `maintenance=false`, `modeAdmin=false`, `modeComingSoon=false` (mốc 31/08/2025 17:30), `npcBoMong=true`, `modeMapTet=true`, `modeMapNoel=false`, `guestLoginEnabled=true` kèm `guestLoginMessage`.
- `messages`: các thông báo đăng ký website, nạp thẻ, quản trị, sắp ra mắt, đăng nhập khách (`login2`).
- Các trường `dataVersion` / `itemVersion` / `mapVersion` / `skillVersion` trong `game.json` hiện không được dùng để trả cho client; phiên bản giao thức lấy từ khối `versions` trong `server.json`.

### 6.4. `Config/rates.json` và `Config/rates.ini`

- `experienceRate` (hiện `2500`): hệ số kinh nghiệm khi diệt quái.
- `mobRewardRate` (hiện `250`), `bossRewardRate` (hiện `100`): hệ số thưởng quái/boss.
- `starRates`: bảng tỉ lệ sao (số sao, tỉ lệ, giới hạn sức mạnh).
- `coldRates`: `doThanCold`, `huyDietCold`, `doCuoiCold`.
- `rates.ini`: giữ cho mục đích tương thích/tham khảo; mã nguồn hiện nạp tỉ lệ từ `rates.json`.

### 6.5. `Config/security.json`

| Trường | Ý nghĩa | Giá trị hiện tại |
|---|---|---|
| `matrixChallenge.enabled` | Bật thử thách ma trận | `true` |
| `matrixChallenge.matrixSize` | Kích thước ma trận | `5` |
| `matrixChallenge.pcMod` / `mobileMod` | Modulus cho PC / Mobile | `4294967291` / `4294967291` |
| `matrixChallenge.pc.deviceIds` | DeviceId PC áp dụng ma trận | `[0]` |
| `matrixChallenge.mobile.deviceIds` | DeviceId Mobile áp dụng ma trận | `[1, 2]` |
| `matrixChallenge.pc.keyFile` / `key` | Trường cấu hình dự phòng cho khóa ma trận PC | Mã hiện tại sinh ma trận khóa theo thuật toán cố định trong `MatrixChallengeManager`, chưa đọc `keyFile`/`key` |
| `matrixChallenge.mobile.keyFile` / `key` | Trường cấu hình dự phòng cho khóa ma trận Mobile | Tương tự PC; không đưa giá trị thật vào tài liệu |
| `matrixChallenge.pcSecret` / `mobileSecret` | Chuỗi bí mật bổ sung (dự phòng) | Chưa được đọc trong mã hiện tại; để trống nếu không dùng |
| `ecc.enabled` | Bật thử thách ECC | `false` |
| `ecc.curve` | Đường cong ECC | `NIST P-256` |
| `multiLayerCrypto.enabled` | Bật xử lý thử thách/phản hồi xác thực đa lớp 59/60 | `true` |
| `multiLayerCrypto.challengeTimeoutSeconds` | Thời gian sống của challenge đa lớp (giây); challenge hết hạn sẽ bị tạo mới và phản hồi cũ bị từ chối | `30` |
| `multiLayerCrypto.maxFailures` | Số lần xác thực thất bại tối đa mỗi phiên trước khi server ngắt kết nối (`<= 0` để tắt) | `5` |
| `validDllCheck` | Cờ cấu hình kiểm tra DLL hợp lệ | `true` |
| `bcryptEnabled` | Cờ cấu hình băm mật khẩu BCrypt | `false` |

> **Quan trọng:**
> - Modulus ma trận trong `security.json` **phải khớp** với modulus phía client Unity; nếu không, client sẽ bị ngắt ở bước xác thực ma trận. Ma trận khóa hiện được sinh xác định trong `MatrixChallengeManager` (không đọc `keyFile`/`key`/`pcSecret`/`mobileSecret`), nên khi đổi thuật toán phải đồng bộ cả client và server.
> - Không đưa khóa/bí mật thật vào mã nguồn hay tài liệu; mọi thông tin xác thực chỉ nằm trong `Config/` của môi trường chạy và không commit lên git.
> - `multiLayerCrypto.enabled` bật luồng challenge/verification 59/60; máy chủ xác minh, ghi log kết quả và chưa gửi gói kết quả xác minh về client (tương đương luồng bản Java hiện tại). Challenge quá `challengeTimeoutSeconds` bị từ chối và được tạo mới; phiên bị ngắt khi số lần thất bại đạt `maxFailures` (nếu `maxFailures > 0`).
> - Các trường `ecc.enabled`, `validDllCheck`, `bcryptEnabled` hiện mới ở mức cấu hình, chưa thấy luồng thực thi tương ứng trong mã C# (xem `ROADMAP.md`).

### 6.6. `Config/telegram.json`

```json
{
  "enabled": false,
  "botToken": "",
  "chatId": "",
  "logCcu": false
}
```

- Mặc định tắt. Điền `botToken` và `chatId` trong file cấu hình riêng của môi trường chạy, **không commit** giá trị thật.
- Khi `enabled = true` và `logCcu = true` (có đủ token/chatId), máy chủ tự gửi thống kê CCU mỗi 5 phút:
  ```
  Ngọc Rồng Hoàn Ký #1 - dd-MM-yyyy HH:mm:ss
  Tổng CCU: <số phiên> phiên
  - <số người chơi online> người chơi online
  ```
- Lệnh console `sendtele` gửi ngay thông báo CCU (vẫn cần `enabled = true` cùng token/chatId hợp lệ).
- Log chỉ ghi mã trạng thái HTTP hoặc thông điệp lỗi, không ghi token.

---

## 7. Tài nguyên x4 & tương thích client

- Máy chủ luôn phục vụ **gói tài nguyên x4**: `Session.ResourceZoomLevel = 4`. Mức zoom hiển thị của client không làm thay đổi phiên bản tài nguyên được tải.
- Các đường dẫn phục vụ chính:
  - `GET_IMAGE_SOURCE`: gửi toàn bộ tệp trong `Data/Resources/data/4` (không mã hóa Base64 cho gói này), sau đó gửi `map` qua `RequestMapTemplate2` và gói hoàn tất kèm `ResVersions[3]`.
  - `REQUEST_ICON`: `Data/Resources/image/4/small/Small<id>.png`.
  - `BACKGROUND_TEMPLATE`: `Data/Resources/image/4/<background|background_newyear|background_noel>/<id>.png` (fallback `background`).
  - `GET_EFFDATA`: dữ liệu hiệu ứng + `Data/Resources/image/4/effect/<id>.png`.
  - `REQUEST_NPCTEMPLATE` / mob đặc biệt: `Data/GameData/mob/x4/<id>` (fallback `Data/Resources/data/mob/x4/<id>`).
  - `GET_IMG_BY_NAME`: `Data/Resources/image/4/imgbyname/<tên>.png`.
  - `REQUEST_MAPTEMPLATE` / `11`: `Data/Resources/map/<mapId>`.
- Client Unity phụ trách hiển thị và co giãn theo mức zoom hiện tại; máy chủ không thay đổi zoom.
- Nếu thiếu tệp x4, gói tương ứng được bỏ qua và client có thể hiển thị thiếu hình — kiểm tra đầy đủ thư mục `Data/Resources` và `Data/GameData/mob/x4`.

---

## 8. Giao thức & luồng kết nối

- Cổng TCP: `14445` (`Config/server.json`).
- **Khung gói:**
  - Gói thường: `1 byte command + 3 byte độ dài big-endian + payload` (payload thường được mã hóa Base64).
  - Gói đặc biệt (`BACKGROUND_TEMPLATE`, `GET_EFFDATA`, `REQUEST_NPCTEMPLATE`, `REQUEST_ICON`, `UPDATE_DATA`, `GET_IMG_BY_NAME`, `MATRIX_CHALLENGE`, `GET_IMAGE_SOURCE`, `59`, `60`): `1 byte command + 4 byte độ dài 28-bit little-endian lệch 128 + payload`.
  - Gói batch `115`: `short count` + nhiều gói `(sbyte command, int length, bytes payload)`.
  - Luồng sau khi kết nối được XOR với key động bắt đầu từ gói `-27` / KEY.
  - `GET_IMAGE_SOURCE` không mã hóa Base64 (gửi dữ liệu nhị phân thô).
- **Luồng chính:**
  1. Client kết nối → gửi `-27` → server trả key.
  2. Client gửi thông tin client (`-29/2`), server trả danh sách server, phiên bản tài nguyên, DLL hợp lệ.
  3. Server gửi thử thách ma trận `120` → client trả kết quả `120` → server gửi `121`.
  4. Xác thực đa lớp (khi bật): client gửi `59` → server trả challenge `59` → client tính VRF/Commitment/ECC/Pairing/ZK và gửi `60` → server xác minh, ghi log.
  5. Client đăng nhập `-29` (sub 0) → server trả `-28/4` (phiên bản dữ liệu), client yêu cầu dữ liệu (`-87`, `-28/6,7,8`) và tải tài nguyên x4.
  6. Client gửi `-38` (rỗng) → server trả danh sách nhân vật; client gửi `-38` kèm `int playerID` → server nạp nhân vật và vào game.

---

## 9. Lệnh bảng điều khiển

Gõ lệnh trong console máy chủ:

| Lệnh | Công dụng |
|---|---|
| `help` hoặc `?` | Hiển thị danh sách lệnh |
| `online` | Xem số người chơi online / số kết nối |
| `ping` | Kiểm tra phản hồi máy chủ và số phiên hoạt động |
| `test` | Hiển thị nhanh trạng thái session/người chơi/cổng |
| `save` | Lưu dữ liệu toàn bộ người chơi ngay lập tức |
| `reloadmaps` | Nạp lại dữ liệu bản đồ từ cơ sở dữ liệu |
| `chat <nội dung>` | Gửi thông báo hệ thống đến người chơi |
| `big <nội dung>` | Gửi thông báo lớn (big message) toàn server |
| `confirm` | Gửi yêu cầu xác nhận phiên tới tất cả người chơi |
| `sendtele` | Gửi thông báo CCU tới Telegram (nếu đã cấu hình) |
| `stop` hoặc `exit` | Dừng máy chủ an toàn |

---

## 10. Cơ sở dữ liệu

- Máy chủ đọc/ghi trực tiếp MySQL qua `MySqlConnector` (`Database/Database.cs`, `Repositories/`).
- Dữ liệu game tĩnh: các bảng `nr_*` như `nr_part`, `nr_skill`, `nr_map`, `nr_map_template`, `nr_npc_template`, `nr_mob_template`, `nr_item`, `nr_item_option_template`, `nr_effect`, `nr_effect_data`, `nr_task`, `nr_achievement`, `nr_bo_mong_*`...
- Dữ liệu người chơi: `nr_user`, `nr_player`, `nr_infoclient`, bang hội, ký gửi, đệ tử (`nr_disciple`), sự kiện...
- Dump tham khảo trong `Data/Database/`:
  - `ssnr_1.11.2026.sql` (99 bảng, cùng nguồn với `Database Cua TraiDep.sql`).
  - `nrobaby_1.05.2025.04.21.56.sql` (bản cũ hơn, thiếu 6 bảng `nr_bo_mong_*`).
  - `SqlScripts/bo_mong_setup.sql` (bổ sung bảng bò mông nếu cần).
- Hướng dẫn schema chi tiết: [`Database/SchemaGuide.md`](Database/SchemaGuide.md). Lưu ý tài liệu schema có thể còn ghi tên schema cũ; **cấu hình hiện tại dùng `ngocrong`** trong `Config/database.json`.

Ví dụ import (thay đường dẫn `mysql.exe` theo máy và nhập mật khẩu khi được hỏi):

```powershell
mysql -u root -p --default-character-set=utf8mb4 -e "CREATE DATABASE IF NOT EXISTS ngocrong CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;"
mysql -u root -p --default-character-set=utf8mb4 ngocrong < "D:\NRO\NgocRongHoanKy_Server_CShap\Data\Database\ssnr_1.11.2026.sql"
```

> Nếu máy chủ khởi động mà báo `Không thể nạp dữ liệu game từ cơ sở dữ liệu`, kiểm tra MySQL đang chạy, thông tin `Config/database.json` và đã import đủ schema `ngocrong`.

---

## 11. Log & lưu dữ liệu

- Log ghi ra console và file `Logs/server-YYYYMMDD.log`.
- Các mức log: `INFO`, `OK`, `WARN`, `DEBUG`, `ERROR`.
- Tự động lưu dữ liệu người chơi theo `server.autoSaveDelayMs` (mặc định 5 phút); gửi xác nhận phiên định kỳ mỗi 60 giây; dừng server sẽ lưu thêm dữ liệu.
- Có thể lưu thủ công bằng lệnh `save`.
- Log xác thực đa lớp: `Xác thực đa lớp thành công cho phiên ...` hoặc `Xác thực đa lớp thất bại cho phiên ...: <lý do>`.

---

## 12. Xử lý sự cố thường gặp

| Hiện tượng | Nguyên nhân / Cách xử lý |
|---|---|
| `Khởi động máy chủ thất bại: Only one usage of each socket address...` | Cổng `14445` đang bị tiến trình khác chiếm. Tắt tiến trình cũ hoặc đổi `server.port`. |
| `Unable to connect to any of the specified MySQL hosts` | MySQL chưa chạy hoặc sai thông tin trong `Config/database.json`. |
| `Không thể nạp dữ liệu game từ cơ sở dữ liệu` | Thiếu bảng/dữ liệu `nr_*` hoặc sai schema; kiểm tra lại dump đã import vào `ngocrong`. |
| Client báo xác thực thất bại | Modulus/kích thước ma trận trong `Config/security.json` không khớp client, hoặc log có `Xác thực đa lớp thất bại` (kiểm tra `challengeId`, phép tính VRF/Commitment/ECC/Pairing/ZK). |
| Client tải dữ liệu cũ / thiếu hình | Tăng `versions.dataVersion` trong `Config/server.json` rồi khởi động lại; kiểm tra đầy đủ tệp x4 trong `Data/Resources` và `Data/GameData`. |
| Client không kết nối được `14445` | Kiểm tra `server.host`, firewall, địa chỉ trong `ServerListScreen.cs` / `GameMidlet.cs`. |
| `sendtele` báo không gửi được | Kiểm tra `Config/telegram.json` đã bật `enabled`, có `botToken`/`chatId` hợp lệ và mạng ra `api.telegram.org`; xem log cảnh báo HTTP. |

---

## 13. Bảo mật & đóng góp

- Không hardcode hoặc commit mật khẩu MySQL, token Telegram, khóa ma trận thật vào mã nguồn/tài liệu; chỉ cấu hình trong `Config/` của môi trường chạy và giới hạn quyền truy cập file.
- Khi chia sẻ log, che thông tin xác thực; `TelegramNotifier` không ghi token.
- Mã nguồn phục vụ dự án **Ngọc Rồng Hoàn Ký**.
- Tác giả: **Nhật Vũ** — Điện thoại: `0348253995` — Email: `nhatvu.nvstudio@gmail.com`.
- Mọi tệp mã nguồn trong dự án đều mang tiêu đề tác giả và thương hiệu Ngọc Rồng Hoàn Ký.
