# Lộ trình phát triển — Ngọc Rồng Hoàn Ký Server

> **Dự án:** Ngọc Rồng Hoàn Ký Server (C# / .NET 10)  
> **Tác giả:** Nhật Vũ  
> **Điện thoại:** 0348253995  
> **Email:** nhatvu.nvstudio@gmail.com  
> **Cập nhật:** 2026-12-30

Tài liệu này ghi lại chức năng đã triển khai, phần còn thiếu so với bản Java tham chiếu và trạng thái xác minh build/runtime.

**Chú thích trạng thái**

- **Đã triển khai:** mã nguồn đã được viết/bổ sung trong dự án C#. *Chưa đồng nghĩa đã build hoặc chạy kiểm chứng bản mới nhất* (xem mục 5).
- **Đã xác minh (trước đó):** từng chạy thực tế qua client hoặc có log chứng minh trước lần tạm ngưng build.
- **Chưa có:** chưa có mã tương ứng trong bản C#.
- **Cần rà soát:** có cấu hình hoặc một phần mã nhưng chưa được nối vào luồng thực thi.

---

## 1. Tổng quan hiện trạng

| Hạng mục | Trạng thái | Ghi chú |
|---|---|---|
| Nền tảng C# / .NET 10, cấu trúc thư mục, header tác giả | Đã triển khai | Toàn bộ tệp `.cs` dùng thương hiệu Ngọc Rồng Hoàn Ký |
| Giao thức TCP, khung gói, khóa động, batch, Base64 | Đã triển khai | Cổng `14445`, tương thích client Unity |
| Ổn định phiên/kết nối (Session_ME phía client + Session phía server) | Đã triển khai | Đã vá hàng đợi gửi, ownership gói tin, generation cách ly phiên; cần chạy smoke test lại |
| Gói tài nguyên x4 và downscale phía client | Đã triển khai | Server luôn phục vụ `data/4`, `image/4`, `mob/x4` |
| RMS subcommand 60/61 | Đã triển khai | Lưu/đọc `nr_player_rms`; đã sửa xung đột command 60 với Multi-Layer |
| Xác thực đa lớp 59/60 | Đã triển khai | Chưa build/chạy thử bản mới nhất |
| Thông báo Telegram (CCU định kỳ + `sendtele`) | Đã triển khai | Chưa build/chạy thử bản mới nhất |
| Đăng nhập, tạo nhân vật, dữ liệu người chơi | Đã triển khai | Có log chạy trước đó |
| Thế giới, bản đồ, zone, NPC, mob, boss, rơi đồ | Đã triển khai | Có log chạy trước đó |
| Chiến đấu, kỹ năng, PK, tỉ thí, võ đài | Đã triển khai | Có log chạy trước đó |
| Vật phẩm, trang bị, rương, vật phẩm thời hạn | Đã triển khai | Có log chạy trước đó |
| Cửa hàng, ký gửi | Đã triển khai | Có log chạy trước đó |
| Chế tạo / nâng cấp / Porata / linh thú / hủy diệt... | Đã triển khai | Đầy đủ các lớp combining chính |
| Bang hội, bạn bè, kẻ thù, chat, giao dịch, cờ | Đã triển khai | Có log chạy trước đó |
| Thành tựu, bộ sưu tập | Đã triển khai | Có log chạy trước đó |
| Bảng xếp hạng, xuất top, thưởng top | Đã triển khai | Timer cập nhật nhanh/chậm trong `DragonBallServer` |
| Minigame/sự kiện: vòng quay, câu cá, kéo búa bao, nước mía, đập bóng, con số may mắn, quốc khánh, lồng đèn, lô tô, Osin, Babidi, Mabu | Đã triển khai | Xem thêm mục 4 về các sự kiện theo mùa còn thiếu |
| Gọi rồng thần, rồng thần đen, DHVT23, CMS | Đã triển khai | Có log chạy trước đó |
| Voice chat qua kênh chính (subcommand `-99`) | Đã triển khai | Client hiện dùng subcommand `-99` type 10/11/12/13 |
| Voice server riêng cổng `14446` / command `-58` | Chưa có | Xem mục 4 |
| Đệ tử: nạp DB, thông tin, trang bị, kỹ năng, tạo/xóa, trạng thái cơ bản | Đã triển khai | `DiscipleService` + `MiniDiscipleService` |
| Đệ tử: hành vi bot trong thế giới (AI, triệu hồi/rút, hợp thể Porata) | Chưa đầy đủ | Xem mục 4 |
| Sự kiện theo mùa (SummerBeach, Tết 2025, TamThangBa, DaNangCap) | Chưa có | Xem mục 4 |
| Trò chơi "Chọn Ai Đây" tại Lý Tiểu Nương | Chưa có | Chỉ còn cửa hàng tích điểm; bản Java cũng chưa gắn menu game này |

---

## 2. Các hạng mục đã hoàn thiện gần đây

### 2.1. Xác thực đa lớp 59/60

- Thêm `Security/MultiLayerCryptoSystem.cs`: sinh challenge gồm VRF, Commitment, ECC, Pairing, Zero-Knowledge; xác minh phản hồi client theo đúng công thức và thứ tự trường mà `MultiLayerService` / `MultiLayerCryptoClient` phía Unity đọc.
- Thêm `Security/MultiLayerMessageHandler.cs`: trả challenge cho command `59`, đọc phản hồi command `60`, xác minh và ghi log thành công/thất bại.
- `Constants/Command.cs`: thêm `MULTI_LAYER_CHALLENGE = 59`, `MULTI_LAYER_RESPONSE = 60`.
- `Network/MessageHandler.cs`: định tuyến `59/60` lên đầu bảng switch, trước các handler khác.
- `Network/MessageHandler.Social.cs`: bỏ xử lý `SAVE_RMS` ở cấp lệnh gốc để command `60` không bị nuốt như lệnh xã hội; `SAVE_RMS`/`LOAD_RMS` vẫn hoạt động trong `SUB_COMMAND`.
- `Server/DragonBallServer.cs`: gọi `MultiLayerCryptoSystem.BeginInitialize()` khi `security.json` bật `multiLayerCrypto.enabled`.
- Áp dụng `multiLayerCrypto.challengeTimeoutSeconds` (challenge hết hạn bị tạo lại và phản hồi cũ bị từ chối) và `multiLayerCrypto.maxFailures` (sau số lần thất bại tối đa, ngắt phiên).
- Phạm vi hiện tại giống bản Java: xác minh và ghi log, chưa gửi gói kết quả xác minh và chưa ngắt phiên khi thất bại.
- **Chưa build/chạy thử** sau khi thêm; cần kiểm tra thời gian sinh safe prime 512-bit và đối chiếu log client với log server.

### 2.2. Thông báo Telegram

- Thêm `Server/TelegramNotifier.cs`: gửi message qua Bot API, đọc `enabled`, `botToken`, `chatId`, `logCcu` từ `Config/telegram.json`; không hardcode credentials và không ghi token vào log.
- Timer gửi CCU mỗi 5 phút khi bật `enabled` + `logCcu` và có đủ token/chatId.
- `Server/DragonBallServer.cs`: gọi `TelegramNotifier.Start(Config)` khi khởi động, `TelegramNotifier.Stop()` khi dừng.
- `Program.cs`: thêm lệnh console `sendtele`; cập nhật dòng `help`.
- **Chưa build/chạy thử** với bot thật; cần kiểm tra thủ công bằng cấu hình riêng.

### 2.3. Ổn định kết nối & gói RMS

- Server: `Session.SendMessage` sao chép payload trước khi xếp hàng đợi, tránh lỗi gói bị dispose; giới hạn hàng đợi gửi; heartbeat/ping/timeout rõ ràng.
- Client Unity (`NRHKClientUnity6`, `HUNR_Client`): đã vá `Session_ME` để cách ly phiên cũ/mới, tránh callback của kết nối cũ làm hỏng trạng thái kết nối mới.
- RMS: xác nhận `RmsService` phía server khớp định dạng subcommand `60/61` của client; đã tách khỏi xung đột command 60.
- **Cần chạy lại** kịch bản kết nối local, đổi nhân vật, rớt mạng và vào lại để xác nhận trên bản build mới nhất.

### 2.4. Tài nguyên x4

- Server luôn phục vụ gói x4 (`Session.ResourceZoomLevel = 4`), không thay đổi zoom hiển thị phía client.
- Các điểm phục vụ: `GET_IMAGE_SOURCE` (`data/4`), `REQUEST_ICON` (`image/4/small`), `BACKGROUND_TEMPLATE` (`image/4/background*`), `GET_EFFDATA`, `REQUEST_NPCTEMPLATE` (`GameData/mob/x4`), `GET_IMG_BY_NAME`, `REQUEST_MAPTEMPLATE`.
- **Cần kiểm tra** đầy đủ tệp x4 cho toàn bộ bản đồ/ảnh client sử dụng; tệp thiếu hiện được bỏ qua im lặng.

---

## 3. Trạng thái build & xác minh

- **Build đang tạm ngưng** theo yêu cầu trước đó. Các tệp mới thêm (`MultiLayerCryptoSystem.cs`, `MultiLayerMessageHandler.cs`, `TelegramNotifier.cs`) và các chỉnh sửa gần đây **chưa được biên dịch lại**.
- Đã rà soát tĩnh: bổ sung `using NgocRongHoanKy.Security;` còn thiếu trong `MultiLayerMessageHandler.cs`; kiểm tra tên trường cấu hình, chữ ký `Session.SendMessage`, `Message` disposal và định dạng gói 59/60 theo client.
- **Không được coi là hoàn thành đã kiểm chứng** cho tới khi chạy lại build và smoke test.

### Danh sách kiểm tra khi cho phép build lại

1. `dotnet build -nologo` — không lỗi biên dịch/cảnh báo nghiêm trọng.
2. Khởi động server với MySQL có schema đã import; xác nhận log `Máy chủ TCP đang lắng nghe tại 0.0.0.0:14445`.
3. Kết nối client local (`NRHKClientUnity6`), xác nhận tải tài nguyên x4 và vào game.
4. Gửi command `59` từ client, xác nhận server trả challenge đầy đủ (không lỗi parse phía client) và log `Xác thực đa lớp thành công` (không có `thất bại`).
5. Đăng nhập → tạo/chọn nhân vật → vào map → di chuyển → đánh quái → đổi map → thoát → vào lại; không treo kết nối, không mất dữ liệu sau `save`.
6. Kiểm tra log không có `lệnh chưa được hỗ trợ 59` lặp lại.
7. Bật `Config/telegram.json` bằng bot test riêng, chạy `sendtele`, xác nhận nhận được tin nhắn và log không lộ token.
8. Kiểm tra `SAVE_RMS`/`LOAD_RMS` nếu client gọi (subcommand 60/61) và bảng `nr_player_rms`.

---

## 4. Khoảng trống đã biết so với bản Java

### P1 — Cần xác minh trước khi phát hành

- **Build & smoke test** các thay đổi mới (mục 3).
- **Đối chiếu Multi-Layer trên client thật**: đảm bảo chữ ký/định dạng challenge 59 khớp `MultiLayerService.ParseChallenge`, không tràn timeout do sinh safe prime.
- **Rà soát cấu hình bảo mật**: `ecc.enabled`, `validDllCheck`, `bcryptEnabled` hiện mới là trường cấu hình, chưa có luồng thực thi tương ứng trong C#; `matrixChallenge.pc.keyFile`/`key`/`pcSecret`/`mobileSecret` chưa được đọc (ma trận khóa sinh xác định trong `MatrixChallengeManager`). Cần hoặc triển khai, hoặc ghi rõ là dự phòng để tránh hiểu nhầm.
- **Kiểm tra đầy đủ gói tài nguyên x4** cho tất cả bản đồ/ảnh/mob client dùng; thêm log cảnh báo khi thiếu tệp thay vì bỏ qua im lặng.

### P2 — Chức năng gameplay còn thiếu

- **Đệ tử/bot trong thế giới**: `DiscipleService` đã có nạp DB, thông tin, trang bị, kỹ năng, tạo/xóa, trạng thái; còn thiếu hành vi bot đầy đủ như bản Java `bot/Disciple.java` (triệu hồi/rút khỏi khu vực, AI theo sư phụ, chiến đấu, hiệu ứng khi đổi trạng thái 3/4, hợp thể Porata). Trạng thái 4 hiện chỉ báo "Không thể thực hiện".
- **Sự kiện theo mùa** (bản Java có nhưng C# chưa có):
  - `SummerBeachEvent.java` (thưởng khi diệt quái, dùng vật phẩm).
  - `EventTet2025.java`, `VongQuayTet.java`, `BossTet1.java`, `BossTet2.java`.
  - `Event1.java`, `NuThan.java`, `TachVatPham.java`, `newVQTD.java`.
  - `EventDaNangCap.java`.
  - Ghi chú: `CauCa`, `LuaThanEvent`, `NuocMiaEvent`, `QuocKhanh`, Osin, DHVT23, CMS đã có bản C#.
- **Mabu14H / Cumber / DHVT siêu hạng**: cần đối chiếu thêm từng phần nếu client mở các sự kiện này.

### P3 — Tùy chọn / phụ thuộc client

- **Voice server riêng cổng `14446` và command `-58`**: bản Java có `server/voice/VoiceServer`, `VoiceSession`, `VoiceMessageService`. Client Unity hiện tại dùng voice qua subcommand `-99` trên cổng chính và chưa kết nối cổng 14446, nên C# đang phục vụ theo hướng client hiện tại. Nếu client tương lai dùng cổng riêng, cần port thêm listener.
- **Trò chơi "Chọn Ai Đây" (Lý Tiểu Nương)**: bản Java có package `lucky/*` nhưng menu NPC Lý Tiểu Nương không gọi `Lucky.menu` (bị comment), nên thực tế chưa hoạt động. Bản C# chỉ có cửa hàng tích điểm; chỉ triển khai nếu muốn bật tính năng mới.

### P3 — Chất lượng & công cụ

- **Kiểm thử tự động**: chưa có project unit/integration test cho xác minh ma trận, Multi-Layer và protocol; đề xuất thêm test cho `MultiLayerCryptoSystem.VerifyResponse` và kiểm tra gói tin.
- **SchemaGuide.md**: có đoạn còn ghi tên schema cũ; cấu hình thực tế dùng `ngocrong`. Nên cập nhật đồng bộ khi có thời gian.
- **`rates.ini`**: giữ để tham khảo; nguồn nạp chính là `rates.json`.

---

## 5. Mốc phát hành đề xuất

- **Mốc 1 — Ổn định bản build** (ưu tiên cao):
  - Build lại toàn bộ, sửa lỗi biên dịch (nếu có).
  - Smoke test kết nối, đăng nhập, multi-layer 59/60, tài nguyên x4.
  - Xác nhận lưu dữ liệu và RMS.
- **Mốc 2 — Hoàn thiện đệ tử & sự kiện**:
  - Bổ sung hành vi bot/đệ tử còn thiếu (P2).
  - Port các sự kiện mùa nếu muốn tương đương Java đầy đủ (P2).
- **Mốc 3 — Bảo mật & vận hành**:
  - Nối `ecc.enabled` / `validDllCheck` / `bcryptEnabled` hoặc dọn cấu hình dự phòng.
  - Bổ sung test tự động và giám sát log thiếu tài nguyên.
- **Mốc 4 — Mở rộng tùy chọn**:
  - Voice server cổng riêng 14446 nếu client hỗ trợ.
  - Lý Tiểu Nương "Chọn Ai Đây" nếu muốn bật.

---

## 6. Lịch sử thay đổi gần đây

- **2027-01-01**
  - Điều chỉnh trạng thái ban đầu của nhân vật mới: cây đậu thần (MagicTree) phải ở level 1 khi tạo tài khoản/nhân vật mới (`User.CreateChar`), đồng bộ `user/User.java` của bản Java.
  - Task mặc định về trạng thái nhiệm vụ đầu tiên (task id 0, index 2, count 0) khi dữ liệu task chưa lưu được hoặc parse lỗi (`TaskState.Initial`), thay vì mặc định index 0 khiến nhiệm vụ kẹt.
- **2026-12-30**
  - Triển khai xác thực đa lớp 59/60 (`MultiLayerCryptoSystem`, `MultiLayerMessageHandler`), sửa xung đột command 60 với RMS.
  - Áp dụng `multiLayerCrypto.challengeTimeoutSeconds` và `maxFailures` cho xác thực đa lớp (hết hạn challenge, ngắt phiên khi vượt số lần thất bại).
  - Triển khai `TelegramNotifier` + cấu hình `Config/telegram.json` + lệnh console `sendtele`.
  - Đồng bộ giá trị mặc định trong `ServerConfig.cs` với cấu hình an toàn (bỏ IP whitelist cá nhân mặc định, cập nhật tên/phiên bản hiển thị).
  - Đồng bộ `Database/SchemaGuide.md` theo schema thực tế `ngocrong` trong `Config/database.json`.
  - Viết lại `README.md` và tạo `ROADMAP.md`.
