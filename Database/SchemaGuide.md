# Cẩm nang Schema & Kết nối CSDL — Ngọc Rồng Hoàn Ký (C# / .NET 10)

> Tài liệu nghiên cứu schema phục vụ các agent triển khai gameplay và tầng repository.
> Nguồn sự thật: `D:\NRO\Database Cua TraiDep.sql` (Navicat export, schema `nrobaby`).
> Phạm vi: chỉ ghi tài liệu này; không sửa `.cs`, `.json`, `.sql` hay file cấu hình nào.

## 0. Tóm tắt nhanh (TL;DR)

- Dump nguồn: **99 bảng**, schema **`nrobaby`**, MySQL/MariaDB **10.4.32**, charset **utf8mb4**, **35.587 dòng** dữ liệu (mọi `INSERT` đều đơn dòng).
- Dump nguồn **giống hệt từng byte** với `Data\Database\ssnr_1.11.2026.sql` (cùng SHA-1 `9930efbc20e29bb227d89e77284dad60c423ed6a`, 5.004.912 bytes).
- `Config\database.json` hiện trỏ schema `ngocrong`. Dump nguồn xuất từ schema `nrobaby` nhưng không chứa `CREATE DATABASE`; có thể import vào schema `ngocrong` (hoặc đổi `database` trong `Config\database.json` cho khớp tên schema đã import). Kết nối: host `localhost`, port `3306`, charset `utf8mb4`; user/password do người vận hành tự cấu hình (không ghi vào tài liệu).
- Code C# hiện tại (`Repositories\*.cs`, `Models\*.cs`) **không thiếu bảng/cột nào** so với dump, nhưng có 1 lỗi đọc cột không tồn tại trong `Network\Service.cs` (`nr_effect_data.data`).
- Bản Java tham chiếu có 1 bảng không tồn tại trong dump: **`nr_dhvt_sieu_hang_reward`** (cùng 1 chỗ viết sai hoa/thường `nr_infoClient`).

---

## 1. Nguồn dữ liệu & thông tin kết nối

### 1.1. Thông tin dump nguồn

| Thuộc tính | Giá trị |
|---|---|
| File | `D:\NRO\Database Cua TraiDep.sql` |
| Kích thước | 5.004.912 bytes (~4,77 MiB) |
| SHA-1 | `9930efbc20e29bb227d89e77284dad60c423ed6a` |
| Schema | `nrobaby` |
| Hệ quản trị nguồn | MySQL (Source Server Version 100432 = MariaDB 10.4.32), file encoding 65001 |
| Engine / charset | InnoDB, `utf8mb4` / `utf8mb4_general_ci` (vài cột `varchar` dùng `utf8`/`utf8_general_ci`) |
| Số bảng | 99 |
| Tổng dòng `INSERT` | 35.587 (mỗi bảng dùng `INSERT INTO ... VALUES (...);` đơn dòng) |
| Thời điểm export | 11/01/2026 10:37:30 |
| Bảng chỉ liệt kê, không phân tích | `comments` (0 dòng), `history_receive_goldbar` (1 dòng), `posts` (1 dòng) |

### 1.2. Kết nối đề xuất

| Tham số | Giá trị |
|---|---|
| Host | `localhost` |
| Port | `3306` |
| Database / schema | `ngocrong` (schema đích trong `Config\database.json`; dump nguồn xuất từ `nrobaby`) |
| Charset | `utf8mb4` |
| User / Password | Do người vận hành cấu hình trong `Config\database.json` — **không lưu trong tài liệu** |

- `Config\database.json` hiện đặt `"database": "ngocrong"` (cùng host `localhost`, port `3306`, charset `utf8mb4`).
  **Khuyến nghị:** khi import `D:\NRO\Database Cua TraiDep.sql` (hoặc file tương đương `Data\Database\ssnr_1.11.2026.sql`) vào server MySQL, tạo schema `ngocrong` với `utf8mb4` rồi import vào đó (hoặc đổi `database` trong `Config\database.json` cho khớp schema đã import). Không cần đổi gì khác; chuỗi kết nối được dựng bởi `ServerConfig.DatabaseSection.BuildConnectionString()` trong `Server\ServerConfig.cs` (dạng `Server=...;Port=...;Database=...;User ID=...;Password=...;CharSet=utf8mb4;SslMode=Preferred;AllowUserVariables=true;Pooling=true;...`).
- `Data\Database\ssnr_1.11.2026.sql` trong repo **chính là** dump này (trùng SHA-1), nên có thể import file trong repo thay cho file ngoài ổ đĩa.
- Dump không tạo database (`CREATE DATABASE` không có trong file) — cần tạo schema `ngocrong` trước khi import.
- Dump có `SET FOREIGN_KEY_CHECKS = 0;` và không khai báo khóa ngoại (FK) nào; quan hệ giữa các bảng là quy ước ở tầng code.

> **Cảnh báo hoa/thường tên bảng:** bảng thật là `nr_infoclient` (chữ thường). Trên Windows MySQL thường không phân biệt hoa/thường tên bảng nên câu lệnh dùng `nr_infoClient` vẫn chạy; trên Linux (`lower_case_table_names=0`) sẽ báo lỗi "table doesn't exist". Trong C# luôn dùng đúng `nr_infoclient`.

---

## 2. So sánh 3 dump

| Tiêu chí | `Database Cua TraiDep.sql` (nguồn) | `Data\Database\ssnr_1.11.2026.sql` | `Data\Database\nrobaby_1.05.2025.04.21.56.sql` |
|---|---|---|---|
| Số bảng | 99 | 99 | 93 |
| SHA-1 | `9930efbc…d6a` | `9930efbc…d6a` (trùng tuyệt đối) | `4894ff00…842` |
| Quan hệ | — | **Giống hệt từng byte** với dump nguồn | Bản cũ hơn (tháng 4/2025) |
| DDL các bảng có ở cả hai | — | Giống hệt | Giống hệt (trừ các mục dưới đây) |
| Bảng thiếu ở bản cũ | — | — | 6 bảng `nr_bo_mong_*` (xem dưới) |
| Cột thiếu ở bản cũ | — | — | `nr_player`: 5 cột (xem dưới) |

**6 bảng chỉ có ở dump nguồn (và `ssnr`), thiếu ở bản `nrobaby_1.05...`:**

1. `nr_bo_mong_boss_config`
2. `nr_bo_mong_config`
3. `nr_bo_mong_history`
4. `nr_bo_mong_moc_diem`
5. `nr_bo_mong_nhiem_vu`
6. `nr_bo_mong_nhiem_vu_config`

**5 cột `nr_player` chỉ có ở dump nguồn (và `ssnr`), thiếu ở bản cũ:**

| Cột | Định nghĩa | Ý nghĩa |
|---|---|---|
| `point_bo_mong` | `int NULL DEFAULT 0` | Điểm tích lũy Bò Mộng |
| `count_nhiem_vu_bo_mong` | `int NULL DEFAULT 0` | Số nhiệm vụ Bò Mộng đã làm hôm nay |
| `last_reset_nv_bo_mong` | `bigint NULL DEFAULT 0` | Mốc thời gian reset nhiệm vụ (epoch ms) |
| `last_coin_value` | `int NULL DEFAULT 0` | Coin cũ để kiểm tra nạp tiền |
| `count_task_completed_today` | `int NULL DEFAULT 0` | Số task đã hoàn thành hôm nay |

**Chênh lệch số dòng dữ liệu (nguồn | ssnr | bản cũ):**

| Bảng | Nguồn | ssnr | nrobaby cũ |
|---|---|---|---|
| `nr_event_checkin` | 25.391 | 25.391 | 25.094 |
| `nr_infoclient` | 37 | 37 | 8 |
| `nr_player` | 3 | 3 | 2 |
| `nr_statistic` | 795 | 795 | 82 |
| `nr_statistic_server` | 3 | 3 | 2 |
| `nr_user` | 15 | 15 | 12 |
| `nr_whis` | 1 | 1 | 0 |
| `posts` | 1 | 1 | 0 |
| `history_receive_goldbar` | 1 | 1 | 0 |

Các bảng còn lại có cùng số dòng và cùng DDL giữa 3 dump.

**So với `Data\Database\SqlScripts\bo_mong_setup.sql`:** script này tạo 6 bảng `nr_bo_mong_*` (giống cột trong dump) nhưng có thêm ràng buộc duy nhất `UNIQUE KEY` (`uk_loai_do_kho`, `uk_diem`, `uk_key`). Trong dump nguồn các bảng này **không có** unique key đó (chỉ có `INDEX` thường: `idx_loai_nv`, `idx_do_kho`, `idx_sort`, `idx_player_id`, …). Vì script dùng `CREATE TABLE IF NOT EXISTS`, chạy script trên DB đã import dump sẽ không thêm được unique key. `nr_bo_mong_nhiem_vu` trong dump có `AUTO_INCREMENT=5471` (đã từng có dữ liệu rồi bị xóa) dù hiện 0 dòng.

---

## 3. Danh mục 99 bảng

Ký hiệu: **POP** = có dữ liệu, **EMPTY** = 0 dòng.

### 3.1. Cấu hình & dữ liệu tĩnh

| Bảng | Dòng | Trạng thái | Mục đích |
|---|---|---|---|
| `nr_others` | 5 | POP | Cấu hình tổng hợp dạng key/value JSON: `avatar`, `shop`, `tile_set`, `open_power`, `notification` |
| `nr_game_info` | 1 | POP | Thông báo/thông tin server (title, content) |
| `nr_caption` | 63 | POP | Danh hiệu/cấp bậc theo hành tinh |
| `nr_power` | 22 | POP | Các mốc sức mạnh (power) dùng cho bảng xếp hạng/đột phá |
| `nr_item` | 1.541 | POP | Template vật phẩm (id 0..2448, không liên tục) |
| `nr_item_option_template` | 248 | POP | Template dòng thuộc tính vật phẩm (`id` 0.., `type`, `name` chứa `#`) |
| `nr_skill` | 29 | POP | Template kỹ năng theo lớp nhân vật (`class` 0..6) |
| `nr_skill_option_template` | 63 | POP | Template mô tả thuộc tính kỹ năng |
| `nr_skill_paint` | 157 | POP | Hiệu ứng/hình ảnh kỹ năng theo `skill_id` toàn cục 0..155 |
| `nr_skill_disciple` | 4 | POP | Nhóm kỹ năng cho đệ tử (mốc sức mạnh + danh sách skill id) |
| `nr_map` | 185 | POP | Bản đồ (id 0..184), waypoint/mob/npc/bg item/effect dạng JSON |
| `nr_mob_template` | 82 | POP | Template quái (id 0..81) kèm ảnh/frame/run JSON |
| `nr_npc_template` | 76 | POP | Template NPC (id 0..75) kèm menu |
| `nr_part` | 2.150 | POP | Bộ phận hình ảnh nhân vật (id 0..2149), `type` 0/1/2 |
| `nr_effect` | 173 | POP | Định nghĩa hiệu ứng (id 1..173) |
| `nr_effect_data` | 59 | POP | Dữ liệu frame/run của hiệu ứng (id 0..86, không liên tục) |
| `nr_dart` | 64 | POP | Hình ảnh đạn (id 0..63) |
| `nr_arrow` | 1 | POP | Hình ảnh mũi tên (chỉ id 1) |
| `nr_image` | 2.997 | POP | Ảnh nhỏ (id 0..2996) |
| `nr_image_by_name` | 122 | POP | Ánh xạ tên file ảnh → số frame |
| `nr_background_item` | 475 | POP | Vật phẩm trang trí nền (id 0..474) |
| `nr_task` | 29 | POP | Template nhiệm vụ chính (id 0..28) |
| `nr_achievement` | 16 | POP | Thành tựu (id 1..16) |
| `nr_special_skill` | 23 | POP | Kỹ năng đặc biệt (id 1..23) |
| `nr_collection_book` | 17 | POP | Sách sưu tầm thẻ (id 828..842, 859, 956) |
| `nr_clan_image` | 114 | POP | Ảnh cờ bang hội (id 0..113) để mua |
| `nr_drop_rate` | 1 | POP | Cấu hình tỷ lệ rơi đồ (1 dòng id=1) |
| `nr_security` | 1 | POP | Phiên bản PC + mã kiểm tra (`versionPC`, `modPC`) |
| `nr_isvaliddll` | 1 | POP | Danh sách tên thư viện hợp lệ (1 dòng) |

### 3.2. Cửa hàng

| Bảng | Dòng | Trạng thái | Kiểu giá |
|---|---|---|---|
| `nr_shop_equipment` | 168 | POP | `buy_gold`, `buy_gem` |
| `nr_shop_uron` | 189 | POP | `buy_gold`, `buy_gem` |
| `nr_shop_santa` | 14 | POP | `buy_gold`, `buy_gem` |
| `nr_shop_amulet` | 10 | POP | `buy_gold`, `buy_gem` |
| `nr_shop_bulma` | 1 | POP | `buy_gold`, `buy_gem` |
| `nr_shop_ltn` | 10 | POP | `buy_gold`, `buy_gem` (mọi cột NULL được) |
| `nr_salon` | 9 | POP | `buy_gold`, `buy_gem` (tiệm hớt tóc) |
| `nr_shop_clan` | 0 | EMPTY | `icon_special`, `buy_special` |
| `nr_shop_tv` | 16 | POP | `icon_special`, `buy_special` |
| `nr_shop_bunma_tet` | 42 | POP | `icon_special`, `buy_special` |
| `nr_shop_food_pudding` | 3 | POP | `icon_special`, `buy_special` |
| `nr_shop_food_mily` | 3 | POP | `icon_special`, `buy_special` |
| `nr_shop_food_xucxich` | 3 | POP | `icon_special`, `buy_special` |
| `nr_shop_food_kemdau` | 3 | POP | `icon_special`, `buy_special` |
| `nr_shop_food_sushi` | 1 | POP | `icon_special`, `buy_special` |
| `nr_shop_whis` | 10 | POP | `icon_special`, `buy_special` |
| `nr_shop_itemdetu` | 1 | POP | `icon_special`, `buy_special` |
| `nr_shop_huy_diet` | 13 | POP | `icon_special`, `buy_special` (thứ tự cột khác) |
| `nr_shop_lytieunuong` | 14 | POP | `icon_special`, `buy_special` |
| `nr_shop_linhthu` | 5 | POP | `icon_special`, `buy_special` |
| `nr_shop_popo` | 3 | POP | `icon_special`, `buy_special` |
| `nr_shop_thientu` | 3 | POP | `icon_special`, `buy_special` |
| `nr_baisu` | 0 | EMPTY | Ghép cặp người chơi (tính năng Bái Sư) |

### 3.3. Tài khoản, nhân vật, bang hội, xã hội, thống kê

| Bảng | Dòng | Trạng thái | Mục đích |
|---|---|---|---|
| `nr_user` | 15 | POP | Tài khoản đăng nhập |
| `nr_player` | 3 | POP | Nhân vật (nhiều cột JSON) |
| `nr_clan` | 0 | EMPTY | Bang hội |
| `nr_clan_member` | 0 | EMPTY | Thành viên bang hội |
| `nr_history_trade` | 0 | EMPTY | Log giao dịch (C# `TradeService` có ghi) |
| `nr_infoclient` | 37 | POP | Log client/ping của người chơi |
| `nr_whis` | 1 | POP | Điểm Whis theo ngày của người chơi |
| `nr_whis_reward` | 0 | EMPTY | Phần thưởng Whis |
| `nr_goldbar_paid_daily` | 0 | EMPTY | Thống kê thỏi vàng nạp theo ngày |
| `nr_statistic` | 795 | POP | CCU theo thời điểm |
| `nr_statistic_server` | 3 | POP | Thống kê trang bị/tài nguyên theo người chơi |
| `history_receive_goldbar` | 1 | POP | (chỉ liệt kê) log nhận thỏi vàng |
| `comments` | 0 | EMPTY | (chỉ liệt kê) bình luận bài viết |
| `posts` | 1 | POP | (chỉ liệt kê) bài viết CMS |

### 3.4. Sự kiện, minigame, top, Bò Mộng

| Bảng | Dòng | Trạng thái | Mục đích |
|---|---|---|---|
| `nr_event_checkin` | 25.391 | POP | Điểm danh hằng ngày (bảng lớn nhất dump) |
| `nr_event_tet` | 6 | POP | Sự kiện Tết (point dạng mảng JSON text) |
| `nr_event_vqtd` | 2 | POP | Vòng quay Thượng Đế |
| `nr_event_open` | 0 | EMPTY | Sự kiện mở (player_name, point, reward) |
| `nr_event_capsule83` | 0 | EMPTY | Sự kiện Capsule 83 |
| `nr_event_hoahong83` | 0 | EMPTY | Sự kiện Hoa hồng 83 |
| `nr_event_duongtang` | 0 | EMPTY | Sự kiện Đường Tăng |
| `nr_event_exchange` | 0 | EMPTY | Sự kiện đổi vật phẩm |
| `nr_event_hopquabac` | 0 | EMPTY | Hộp quà bạc |
| `nr_event_hopquavang` | 0 | EMPTY | Hộp quà vàng |
| `nr_event_khobau` | 0 | EMPTY | Kho báu |
| `nr_event_noel` | 0 | EMPTY | Sự kiện Noel |
| `nr_lucky_wheel` | 35 | POP | Vòng quay may mắn (vật phẩm, tỷ lệ) |
| `nr_consignment_shop` | 0 | EMPTY | Chợ ký gửi |
| `nr_gift_code` | 10 | POP | Gift code |
| `nr_gift_code_history` | 0 | EMPTY | Lịch sử dùng gift code |
| `nr_mabu_egg` | 2 | POP | Trứng Mabư (mốc thời gian epoch ms) |
| `nr_disciple` | 0 | EMPTY | Đệ tử (id = -player_id theo bản Java) |
| `nr_skill_disciple` | 4 | POP | Nhóm kỹ năng đệ tử |
| `nr_bo_mong_boss_config` | 14 | POP | Danh sách boss Bò Mộng theo độ khó |
| `nr_bo_mong_config` | 10 | POP | Cấu hình Bò Mộng dạng key/value |
| `nr_bo_mong_history` | 0 | EMPTY | Lịch sử đổi điểm Bò Mộng |
| `nr_bo_mong_moc_diem` | 0 | EMPTY | Mốc điểm nổ hũ Bò Mộng |
| `nr_bo_mong_nhiem_vu` | 0 | EMPTY | Nhiệm vụ Bò Mộng của người chơi |
| `nr_bo_mong_nhiem_vu_config` | 21 | POP | Cấu hình nhiệm vụ Bò Mộng |
| `nr_rewardtop` | 0 | EMPTY | Hàng chờ phát thưởng top |
| `nr_items_cms` | 0 | EMPTY | Hàng chờ cấp vật phẩm từ CMS |
| `nr_super_rank` | 0 | EMPTY | BXH Siêu Hạng (rank, info, data) |
| `nr_top_boss` | 0 | EMPTY | Top boss |
| `nr_top_dhvt_sieu_hang_1` | 0 | EMPTY | Top Đại Hội Võ Thuật Siêu Hạng (server 1) |
| `nr_top_nap` | 0 | EMPTY | Top nạp (**`player_name` là `int`**) |
| `nr_top_nrsd` | 0 | EMPTY | Top Ngọc Rồng Sao Đỏ (**`player_name` là `int`**) |
| `nr_top_power` | 0 | EMPTY | Top sức mạnh (**`player_name` là `int`**) |
| `nr_top_superrank` | 0 | EMPTY | Top Siêu Hạng (player_id, rank, reward) |

---

## 4. Chi tiết bảng trọng yếu (cột + định dạng giá trị mẫu)

### 4.1. `nr_others` — 5 dòng, key/value JSON

Cột: `id INT NOT NULL AUTO_INCREMENT PK`, `key VARCHAR(100) NOT NULL`, `value TEXT NULL`.
**Bắt buộc backtick** khi truy vấn: ``SELECT `value` FROM nr_others WHERE `key` = @key LIMIT 1``.

| id | `key` | Độ dài `value` | Định dạng `value` | Mẫu (rút gọn) |
|---|---|---|---|---|
| 6 | `avatar` | 9.203 | JSON array 337 phần tử `{head, avatar}` (ánh xạ head id → avatar id) | `[{"head":0,"avatar":516},{"head":64,"avatar":734},{"head":30,"avatar":519}, …]` |
| 7 | `shop` | 2.559 | JSON array 24 phần tử `{table, npc, type, tabs:[{name, type}]}`; `\r\n` giữa các phần tử; tên tab chứa `\n` | `{"table":"nr_shop_equipment","npc":-1,"type":0,"tabs":[{"name":"Áo\nQuần","type":0}, …]}` |
| 8 | `tile_set` | 2.744 | JSON object 2 khóa: `tile_index` (mảng 33 bộ chỉ số tile), `tile_type` (mảng 33 số nguyên) | `{"tile_index":[[[28,29,30,39],[26], …], …], "tile_type":[8192,512,8,4,2, …]}` |
| 9 | `open_power` | 1.004 | JSON array 11 phần tử `{power, damage, hp, mp, defense, critical}` | `{"power":17999999999,"damage":11000,"hp":220000,"mp":220000,"defense":550,"critical":5}` |
| 10 | `notification` | 61 | JSON object `{avatar, text}` | `{"avatar":4545,"text":"Chào mừng tới với …"}` |

**24 định nghĩa cửa hàng trong `nr_others.shop`** (`npc` âm = NPC ảo/mở bằng menu đặc biệt; `type` 0 = shop thường, 3 = shop đặc biệt; `tabs[].type` 0 hoặc 1):

| `table` | `npc` | `type` | Tabs (`tên` : `type`) |
|---|---|---|---|
| `nr_shop_equipment` | -1 | 0 | Áo Quần:0, Phụ Kiện:0, Đặc Biệt:0 |
| `nr_shop_uron` | 16 | 0 | Sách Võ:0, Sách Chưởng:0, Sách Đặc Biệt:0, Hàng Độc:0 |
| `nr_shop_santa` | 39 | 0 | Đặc biệt:0 |
| `nr_salon` | -2 | 0 | Tiệm Hớt tóc:0 |
| `nr_shop_amulet` | 2000 | 0 | Bùa 1 giờ:0 |
| `nr_shop_amulet` | 2001 | 0 | Bùa 8 giờ:0 |
| `nr_shop_amulet` | 2002 | 0 | Bùa 1 tháng:0 |
| `nr_shop_bulma` | 37 | 0 | Vật Phẩm:0 |
| `nr_shop_clan` | 68 | 3 | Vật Phẩm:0 |
| `nr_shop_tv` | 54 | 3 | Vật Phẩm:0 |
| `nr_shop_ltn` | -3 | 0 | Đặc biệt:0 |
| `nr_shop_food_pudding` | -663 | 3 | Cửa hàng Hủy Diệt:1 |
| `nr_shop_food_mily` | -666 | 3 | Cửa hàng Hủy Diệt:1 |
| `nr_shop_food_xucxich` | -664 | 3 | Cửa hàng Hủy Diệt:1 |
| `nr_shop_food_kemdau` | -665 | 3 | Cửa hàng Hủy Diệt:1 |
| `nr_shop_food_sushi` | -667 | 3 | Cửa hàng Hủy Diệt:1 |
| `nr_shop_bunma_tet` | 70 | 3 | Vàng tươi:0, Thỏi vàng:0, Hồng ngọc:0, Sự kiện:0 |
| `nr_shop_whis` | -668 | 3 | Cửa hàng Whis:1, Đồ ăn vặt:1 |
| `nr_shop_itemdetu` | -669 | 3 | Cửa hàng:1 |
| `nr_shop_huy_diet` | -670 | 3 | Trái Đất:1, Namec:1, Xayda:1, Nhẫn Hủy diệt:1 |
| `nr_shop_lytieunuong` | -54 | 3 | Cửa hàng:1 |
| `nr_shop_linhthu` | -37 | 3 | Linh thú:1 |
| `nr_shop_popo` | 67 | 3 | Bùa đệ tử:1 |
| `nr_shop_thientu` | 21 | 3 | Thiên tử:1 |

Lưu ý: `nr_shop_amulet` xuất hiện 3 lần với 3 `npc` khác nhau (2000/2001/2002) — cùng bảng, tab lọc theo `nr_shop_amulet.tab` (0/1/2 tương ứng). `nr_shop_ltn` có `npc=-3`; `nr_salon` dùng `npc=-2`; nhiều shop mở qua menu NPC âm (`-663`…`-670`, `-54`, `-37`).

### 4.2. `nr_user` — 15 dòng

| Cột | Kiểu / ràng buộc | Ghi chú |
|---|---|---|
| `id` | `BIGINT UNSIGNED NOT NULL AUTO_INCREMENT PK` (AUTO_INCREMENT=23703) | C# `UserData.Id` là `int` — `ToInt` cắt bớt nếu vượt 2^31-1 |
| `username` | `VARCHAR(255) NOT NULL` | **Không có UNIQUE index**; không phân biệt hoa/thường theo collation |
| `password` | `VARCHAR(255) NOT NULL` | Lưu dạng text thô (không hash) |
| `status` | `TINYINT NOT NULL DEFAULT 0` | 0 = bình thường, 1 = bị khóa (theo `setBanAccount` của bản Java) |
| `gold_bar` | `INT NULL DEFAULT 0` | Thỏi vàng |
| `coin` | `INT NULL DEFAULT 0` | **INT**, tối đa 2.147.483.647; dữ liệu mẫu có `2049999908` (sát trần) |
| `lock_gold` | `TIMESTAMP NULL DEFAULT NULL` | Mốc khóa vàng |
| `lock_time` | `TIMESTAMP NULL DEFAULT NULL` | Mốc khóa tài khoản |
| `activated` | `INT NOT NULL DEFAULT 0` | 1 = đã kích hoạt |
| `role` | `INT NOT NULL DEFAULT 0` | `0: user, 1: admin` (comment trong DDL) |
| `create_time` | `TIMESTAMP NOT NULL DEFAULT current_timestamp` | |
| `ip` | `VARCHAR(255) NULL DEFAULT 'none'` | |
| `domain` | `VARCHAR(255) NULL DEFAULT 'none'` | |

Mẫu (đã ẩn danh vài giá trị): `id=23688, username='…', status=0, gold_bar=0, coin=2049999908, lock_gold=NULL, lock_time=NULL, activated=1, role=1, ip='none', domain='none'`.
C# `UserRepository.Insert` không truyền `id` (dựa vào AUTO_INCREMENT); bản Java thì tự tính `COALESCE(MAX(id),0)+1` rồi chèn `id` tường minh.

### 4.3. `nr_player` — 3 dòng (id 28538..28540), nhiều cột JSON

Cột (56 cột, đúng thứ tự): `id, user_id, server_id, name, gender, class_id, head, task, gold, gem, gem_lock, item_bag, item_body, item_box, box_crack_ball, map, skill, info, clan, shortcut, magic_tree, number_cell_bag, number_cell_box, friend, enemy, ship, fusion, porata, item_time, amulet, achievement, studying, time_played, type_trainning, online, time_at_split_fusion, head2, body, leg, collection_book, count_number_of_specialskill_changes, special_skill, total_gold_bar, reset_time, login_time, logout_time, create_time, base_name, dataDHVT23, thoivang, drop_item, point_bo_mong, count_nhiem_vu_bo_mong, last_reset_nv_bo_mong, last_coin_value, count_task_completed_today`.

Cột vô hướng quan trọng: `id INT AI PK`, `user_id INT NOT NULL`, `server_id BIGINT UNSIGNED NOT NULL`, `name VARCHAR(20) NOT NULL`, `gender INT`, `class_id INT` (0/1/2 = Trái Đất/Namec/Xayda theo `nr_skill.class`), `head INT`, `gold BIGINT NOT NULL DEFAULT 0`, `gem INT`, `gem_lock INT`, `clan INT NOT NULL DEFAULT -1` (-1 = không bang), `number_cell_bag INT DEFAULT 20`, `number_cell_box INT DEFAULT 20`, `ship INT`, `fusion INT DEFAULT 1`, `porata INT`, `time_played INT`, `type_trainning TINYINT`, `online TINYINT` (1 = đang online; 3 dòng mẫu có 1 dòng online=1), `time_at_split_fusion BIGINT`, `head2/body/leg INT DEFAULT -1`, `count_number_of_specialskill_changes INT`, `total_gold_bar INT NULL DEFAULT 0`, `thoivang INT DEFAULT 0`, `reset_time TIMESTAMP NOT NULL DEFAULT current_timestamp`, `login_time`/`logout_time` TIMESTAMP NULL, `create_time TIMESTAMP NOT NULL DEFAULT current_timestamp`, `base_name VARCHAR(45) NULL`, các cột Bò Mộng ở cuối (xem bảng mục 2).

**Định dạng các cột JSON/text (cột `LONGTEXT`/`TEXT`, đọc bằng `System.Text.Json`):**

| Cột | Kiểu cột | Định dạng | Mẫu rút gọn |
|---|---|---|---|
| `task` | `LONGTEXT NULL` | JSON object `{id, index, count, lastTask}`; `lastTask` epoch ms | `{"id":12,"index":0,"count":0,"lastTask":1768074606895}` |
| `item_bag`, `item_box`, `item_body`, `box_crack_ball` | `LONGTEXT NOT NULL` | JSON array vật phẩm `{index, id, quantity, options:[{id, param}]}`; rương đồ `index` = ô; `options` có thể `[]` | `[{"index":0,"id":194,"quantity":1,"options":[]},{"index":1,"id":12,"quantity":1,"options":[{"param":1,"id":14}]}]` |
| `map` | `VARCHAR(100) NOT NULL` | chuỗi JSON `[mapId, x, y]` | `[0,552,432]` |
| `skill` | `LONGTEXT NOT NULL` | JSON array `{id, level, last_time_use}`; `id` = `nr_skill.skill_id` (template id trong lớp của nhân vật), `level` = point, `last_time_use` epoch ms | `[{"level":1,"id":4,"last_time_use":1768098881765}]` |
| `info` | `LONGTEXT NOT NULL` | JSON object thuộc tính nhân vật | `{"hp_goc":100000000,"mp_goc":1000000000,"damage":100000005,"defense":0,"critical":0,"power":1936221375,"potential":432726375,"stamina":6694,"max_stamina":10000,"hp":100028350,"mp":349999743,"open_power":0,"active_point":0,"optionDamage":[1],"optionHp":[1],"optionMp":[1]}` |
| `shortcut` | `LONGTEXT NOT NULL` | JSON array 10 số nguyên (ô phím tắt) | `[4,-1,-1,-1,-1,-1,-1,-1,-1,-1]` |
| `magic_tree` | `LONGTEXT NOT NULL` | JSON object `{level, upgrade, upgrade_time, last_harvest}` (ms) | `{"level":10,"upgrade":false,"upgrade_time":0,"last_harvest":1767554665816}` |
| `friend`, `enemy` | `LONGTEXT NOT NULL` | JSON array (mẫu đều `[]`) | `[]` |
| `item_time`, `amulet` | `LONGTEXT NOT NULL` | JSON array (mẫu `[]`) | `[]` |
| `achievement` | `LONGTEXT NOT NULL` | JSON array 16 phần tử `{id, count, rewarded}`; `id` khớp `nr_achievement.id` (0-based trong mẫu) | `[{"id":0,"count":0,"rewarded":false}, …]` |
| `studying` | `LONGTEXT NULL` | `NULL` hoặc JSON (đang học kỹ năng) | `NULL` |
| `collection_book` | `LONGTEXT NOT NULL` | JSON array 17 phần tử `{id, amount, level, use}`; `id` = `nr_collection_book.id` | `[{"id":828,"amount":0,"level":0,"use":false}, …]` |
| `special_skill` | `TEXT NULL` | Chuỗi `"null"` (4 ký tự) khi chưa có, hoặc JSON | `null` (literal string) |
| `drop_item` | `LONGTEXT NOT NULL` | JSON object map itemId → số lượng rơi | `{"2306":0,"931":0,"933":0,"934":0,"2308":0,"2380":0}` hoặc `{}` |
| `dataDHVT23` | `TEXT NOT NULL` | JSON array 4 số | `[0,0,0,0]` |

Lưu ý parse: một số giá trị JSON chứa `\r\n` (ví dụ `nr_others.shop`, `nr_map.npc`) — `JsonDocument.Parse` xử lý bình thường; `special_skill` có thể là chuỗi `"null"` nên phải kiểm tra trước khi parse; `base_name`, `studying`, `task` có thể `NULL`.

### 4.4. Bang hội

**`nr_clan`** (0 dòng, AUTO_INCREMENT=43304):

```text
id INT NOT NULL AUTO_INCREMENT PK; name VARCHAR(30) NOT NULL; abbreviation VARCHAR(10) NOT NULL;
leader_id INT NOT NULL; leader_name VARCHAR(30) NOT NULL; slogan VARCHAR(255) NOT NULL;
image_id INT NOT NULL; level INT NOT NULL; clan_point INT NOT NULL; power_point BIGINT NOT NULL;
max_member INT NOT NULL; item_box TEXT NOT NULL; create_time TIMESTAMP NOT NULL DEFAULT current_timestamp
```

`image_id` tham chiếu `nr_clan_image.id` (0..113). `item_box` là text JSON (C# `ClanRepository.InsertClan` mặc định ghi `"[]"` khi rỗng). `clan_point`/`power_point`/`donate`/`receive_donate` là `INT`/`BIGINT` không âm theo code; không có UNIQUE trên `name`.

**`nr_clan_member`** (0 dòng, AUTO_INCREMENT=70720; PK `id BIGINT`):

```text
id BIGINT NOT NULL AUTO_INCREMENT PK; clan_id INT NOT NULL; player_id INT NOT NULL;
name VARCHAR(30) NOT NULL; role INT NOT NULL; head INT NOT NULL; body INT NOT NULL; leg INT NOT NULL;
power_point BIGINT NOT NULL; donate INT NOT NULL; receive_donate INT NOT NULL;
clan_point INT NOT NULL; current_point INT NOT NULL; clan_reward TEXT NOT NULL;
join_time TIMESTAMP NOT NULL DEFAULT current_timestamp
```

`clan_reward` là text JSON (C# mặc định `"[]"`). `role` theo bản Java: `Byte` (0 = trưởng? giá trị do code quy định; cột là `INT`).

**`nr_clan_image`** (114 dòng, id 0..113, **không** AUTO_INCREMENT):

```text
id INT NOT NULL PK; name VARCHAR(30) NOT NULL; images TEXT NULL; gold INT NOT NULL DEFAULT 0;
gem INT NOT NULL DEFAULT 0; is_sale INT NOT NULL DEFAULT 0
```

Mẫu: `id=0, name='Cờ xám', images='[1027,1017,1018]', gold=10000, gem=-1, is_sale=1` — `images` là mảng JSON các image id; `gem=-1` nghĩa là không bán bằng ngọc; `is_sale=1` đang bán.

### 4.5. `nr_history_trade` — 0 dòng (AUTO_INCREMENT=743)

```text
id INT NOT NULL AUTO_INCREMENT PK; item_bag_1_after LONGTEXT NULL; item_bag_1_before LONGTEXT NULL;
item_bag_2_after LONGTEXT NULL; item_bag_2_before LONGTEXT NULL; item_trade_1 LONGTEXT NULL;
item_trade_2 LONGTEXT NULL; player_name_1 VARCHAR(45) NULL; player_name_2 VARCHAR(45) NULL;
create_time TIMESTAMP NULL DEFAULT current_timestamp
```

C# `Game\Social\TradeService.cs` (`SaveHistoryTrade`) ghi đủ 9 cột (trừ `id`), dùng `Database.ExecuteInsert`. Bản Java chỉ đọc/ghi qua entity `HistoryTradeData`.

### 4.6. Vật phẩm

**`nr_item`** — 1.541 dòng, id 0..2448 (không liên tục), **không** AUTO_INCREMENT:

| Cột | Kiểu / mặc định | Ghi chú |
|---|---|---|
| `id` | `INT NOT NULL PK` | Khóa template, tham chiếu bởi `item_bag[].id`, shop `item_id`, … |
| `name` | `VARCHAR(100) NOT NULL` | |
| `type` | `INT NOT NULL` | Phân bố trong dump: 0..15, 17..38 (nhiều nhất: type 27 = 397 dòng, type 5 = 327, type 7 = 154, type 11 = 109) |
| `gender` | `INT NOT NULL` | 0/1/2 (0 = dùng cho cả? theo code: giới hạn theo hành tinh/nhân vật) |
| `description` | `VARCHAR(500) NOT NULL` | |
| `level` | `INT NOT NULL` | |
| `require` | `INT NOT NULL` | Sức mạnh yêu cầu |
| `resale_price` | `INT NOT NULL DEFAULT -1` | -1 = không bán lại |
| `icon` | `INT NOT NULL` | Icon id |
| `part` | `INT NOT NULL` | Part id (khi là trang bị) |
| `is_up_to_up` | `INT NOT NULL` | 1 = có thể nâng cấp |
| `head`/`body`/`leg` | `INT NOT NULL DEFAULT -1` | -1 nếu không phải trang bị |
| `options` | `LONGTEXT NULL` | JSON array `[{"param":2,"id":47}]` — `id` → `nr_item_option_template.id` |
| `mount_id` | `INT NOT NULL DEFAULT -1` | |
| `lock` | `TINYINT(1) NOT NULL DEFAULT 0` | |

Mẫu: `id=0, name='Áo vải đen', type=0, gender=0, level=1, require=1200, resale_price=125, icon=390, part=14, is_up_to_up=0, head=-1, body=-1, leg=-1, options='[{"param":2,"id":47}]', mount_id=-1, lock=0`.

**`nr_item_option_template`** — 248 dòng: `id INT NOT NULL PK; type INT NOT NULL; name VARCHAR(200) NOT NULL`.
`name` chứa ký tự `#` thay giá trị `param` (ví dụ `id=0, type=0, name='Tấn công+#'`; `id=1, type=0, name='Thời gian sử dụng # phút'`). Phân bố `type`: 0 (152), 9 (42), 2 (20), 10 (11), 1 (8), 7 (7), 6 (5), 5 (2), 4 (1).

### 4.7. Kỹ năng

**`nr_skill`** — 29 dòng, AUTO_INCREMENT=30:

```text
id INT NOT NULL AUTO_INCREMENT PK; skill_id INT NOT NULL; class INT NOT NULL; name VARCHAR(100) NOT NULL;
description VARCHAR(500) NOT NULL; max_point INT NOT NULL; mana_use_type INT NOT NULL; type INT NOT NULL;
icon INT NOT NULL; info VARCHAR(500) NOT NULL; skills LONGTEXT NOT NULL
```

- `class` 0..6 (0,1,2 = 3 lớp chính; 3..6 = lớp đệ tử / bổ trợ). `skill_id` là **id template trong lớp** (0..23) — chính là `id` trong `nr_player.skill[]`. `(class, skill_id)` không unique toàn cục nhưng là duy nhất trong từng lớp.
- `skills` là JSON array 7 phần tử (point 1..7) với khóa: `power_require, damage, dx, dy, price, max_fight, more_info, mana_use, cool_down, id, point`. Trong đó `id` là **id kỹ năng toàn cục 0..155** (dùng cho `nr_skill_paint.skill_id`).
- Mẫu: `skill_id=0, class=0, name='Chiêu đấm Dragon', max_point=7, type=1, icon=539, info='Tăng sức đánh: #%'`, `skills[0] = {"power_require":1000,"damage":100,"dx":32,"dy":18,"price":0,"max_fight":1,"more_info":"…","mana_use":1,"cool_down":500,"id":0,"point":1}`.

**`nr_skill_option_template`** — 63 dòng: `id INT NOT NULL PK; name VARCHAR(100) NOT NULL` — mẫu `id=0, name='Tấn công ngoại: +#%'`, `id=1, name='Tấn công nội: +#%'`.

**`nr_skill_paint`** — 157 dòng: `id INT NOT NULL AUTO_INCREMENT PK; skill_id INT NOT NULL; on_mob INT NOT NULL; num_eff INT NOT NULL; skill_stand LONGTEXT NOT NULL; skill_fly LONGTEXT NOT NULL`.
`skill_id` ∈ 0..155 (id kỹ năng toàn cục, khớp `nr_skill.skills[].id`). `skill_stand`/`skill_fly` là JSON array các phần tử `{e2dy, e0dy, e1dx, e1dy, e2dx, e0dx, adx, ady, effS2Id, effS1Id, effS0Id, arrowId, status}`. Mẫu: `id=1, skill_id=57, on_mob=0, num_eff=0, skill_stand='[{"e2dy":0,…,"arrowId":0,"status":24}, …]'`.

**`nr_skill_disciple`** — 4 dòng: `id INT NOT NULL AUTO_INCREMENT PK; name VARCHAR(100) NOT NULL; power_require BIGINT NOT NULL; skills LONGTEXT NOT NULL`.
Mẫu: `(1,'Đấm',0,'[0, 2, 4]')`, `(2,'Chưởng',150000000,'[1, 3, 5]')`, `(3,'Đặc biệt',1500000000,'[6, 8, 9]')`, `(4,'Đặc biệt 2',20000000000,'[12, 13, 19]')`. `skills` là mảng số (khoảng trắng sau dấu phẩy).

**`nr_special_skill`** — 23 dòng: `id INT NOT NULL AUTO_INCREMENT PK; info TEXT NOT NULL; icon INT NOT NULL; min INT NOT NULL; max INT NOT NULL; planet INT NOT NULL`.
Mẫu: `id=1, info='Chiêu đấm Galick +# sát thương', icon=569, min=5, max=25, planet=2`.

### 4.8. Thế giới / hình ảnh / hiệu ứng

**`nr_map`** — 185 dòng, id 0..184, **không** AUTO_INCREMENT:

```text
id INT NOT NULL PK; name VARCHAR(500) NOT NULL; planet INT NOT NULL DEFAULT 0; tile_id INT NOT NULL DEFAULT 0;
bg_id INT NOT NULL DEFAULT 0; type INT NOT NULL DEFAULT 0; waypoint LONGTEXT NULL; mob LONGTEXT NULL;
npc LONGTEXT NULL; position_bg_item LONGTEXT NULL; effect LONGTEXT NULL; effect_event LONGTEXT NULL;
bg_type INT NOT NULL DEFAULT 0; zone_number INT NOT NULL DEFAULT 15
```

- `planet`: 0 (62 map), 1 (15 map), 2 (108 map). `type`: toàn bộ 185 map = 0. `zone_number`: 25 (128 map), 0 (53), 30 (3), 100 (1).
- `waypoint` JSON array, khóa mỗi phần tử: `max_x, next, offline, max_y, name, x, y, min_x, enter, min_y`. Mẫu: `{"max_x":1248,"next":1,"offline":false,"max_y":432,"name":"Đồi hoa cúc","x":60,"y":384,"min_x":1224,"enter":false,"min_y":408}`.
- `mob` JSON array: `{x, y, id, hp}` (`id` → `nr_mob_template.id`; `hp` tùy chọn cho boss). Mẫu: `[{"x":780,"y":432,"id":0}, …]`.
- `npc` JSON array: `{x, y, id, avatar, status}` (`id` → `nr_npc_template.id`, `avatar` = head id hoặc -1). Mẫu: `[{"x":228,"y":432,"id":7,"avatar":562,"status":1}, …]`.
- `position_bg_item` JSON array: `{x, y, id}` (`id` → `nr_background_item.id`). Mẫu: `[{"x":42,"y":12,"id":0}, …]`.
- `effect` JSON array: `{value, key}` với `key='eff'`, `value` là chuỗi cấu hình `"0.2.174.437"`. Mẫu: `[{"value":"0.2.174.437","key":"eff"}, {"value":"1.2.457.440.-1.200.0.55.90","key":"eff"}, …]`.
- `effect_event`: **NULL ở tất cả 185 dòng** (chưa dùng).
- `npc` không NULL ở bất kỳ dòng nào (tối thiểu `[]`); `waypoint`/`mob`/`position_bg_item` có thể NULL ở một số map.

**`nr_mob_template`** — 82 dòng, id 0..81, không AI:

```text
id INT NOT NULL PK; name VARCHAR(100) NOT NULL; level INT NOT NULL DEFAULT 1; type INT NOT NULL;
new INT NOT NULL; hp INT NOT NULL; range_move INT NOT NULL; speed INT NOT NULL; dart_type INT NOT NULL;
image LONGTEXT NULL; frame LONGTEXT NULL; run LONGTEXT NULL; frame_boss LONGTEXT NULL
```

`image` = JSON array `{w, x, h, y, id}`; `frame` = JSON array các frame, mỗi frame là array `{dx, dy, image_id}`; `run` = mảng chỉ số frame (có thể `[]`); `frame_boss` = chuỗi rỗng `""` ở 81/82 dòng (chỉ 1 dòng có dữ liệu). Mẫu: `id=0, name='Mộc nhân', level=1, type=0, new=0, hp=100, range_move=0, speed=1, dart_type=25, image='[{"w":26,"x":0,"h":33,"y":0,"id":0}, …]', run='[0,1,2,3,4,5,6,7,8,9,10,11]', frame_boss=''`.

**`nr_npc_template`** — 76 dòng, id 0..75, không AI: `id INT PK; name VARCHAR(100) NOT NULL; head INT NOT NULL; body INT NOT NULL; leg INT NOT NULL; menu VARCHAR(500) NULL`.
`menu` ở toàn bộ 76 dòng đều là `[["Nói chuyện"]]` (JSON mảng 2 chiều). `head/body/leg` có thể -1 (NPC đặc biệt). Mẫu: `id=0, name='Ông Gôhan', head=18, body=19, leg=20, menu='[["Nói chuyện"]]'`.

**`nr_part`** — 2.150 dòng, id 0..2149, không AI: `id INT PK; type INT NOT NULL; part LONGTEXT NOT NULL; note TEXT NOT NULL`.
`type`: 0 (1.197 dòng), 1 (479), 2 (474). `part` = JSON array `{dx, dy, id}` (id là image id). `note` thường là chuỗi khoảng trắng. Mẫu: `id=0, type=0, part='[{"dx":0,"dy":0,"id":17},{"dx":0,"dy":0,"id":18},{"dx":0,"dy":0,"id":20}]'`.

**`nr_effect`** — 173 dòng, id 1..173, không AI: `id INT PK; info LONGTEXT NOT NULL`. `info` = JSON array `{dx, dy, id}` (id là image id). Mẫu: `id=1, info='[{"dx":-1,"dy":-25,"id":35},{"dx":0,"dy":-28,"id":36}, …]'`.

**`nr_effect_data`** — 59 dòng, id 0..86 (không liên tục), không AI:

```text
id INT NOT NULL PK; image LONGTEXT NULL; frame LONGTEXT NULL; run LONGTEXT NULL
```

- `image`: JSON array `{w, x, h, y, id}` — mẫu `[{"w":11,"x":12,"h":23,"y":0,"id":0}, …]`.
- `frame`: JSON mảng các frame, mỗi frame là array `{dx, dy, image_id}` — mẫu `[[{"dx":-5,"dy":-23,"image_id":0}], …]`.
- `run`: JSON array chỉ số frame — mẫu `[0,0,0,0,1,1,1,1,2,2,2,2, …]`.
- **Không có cột `data`** (dữ liệu nhị phân `data` của bản Java được tạo runtime từ `image/frame/run` bằng `createData()`).

**`nr_dart`** — 64 dòng, id 0..63: `id INT PK; n_update INT; va INT; xd_percent INT; tail LONGTEXT; tail_border LONGTEXT; xd1 LONGTEXT; xd2 LONGTEXT; head LONGTEXT; head_border LONGTEXT`. Các cột là mảng số JSON (`tail='[76,76,76]'`, `tail_border='[437,75,75]'`, `xd1='[288,0,290]'`, `xd2='[293,0,289]'`) hoặc ma trận (`head='[[62,62,62]]'`, `head_border='[[59,60,61]]'`). Mẫu: `id=0, n_update=2, va=1, xd_percent=50`.

**`nr_arrow`** — 1 dòng: `id INT PK; img LONGTEXT NOT NULL` — mẫu `id=1, img='[45,46,47]'`.

**`nr_image`** — 2.997 dòng, id 0..2996: `id INT PK; small_image LONGTEXT NOT NULL` — mỗi dòng là JSON object `{w, x, h, y, id}` (không phải array). Mẫu: `{"w":18,"x":116,"h":12,"y":0,"id":0}`.

**`nr_image_by_name`** — 122 dòng: `id INT NOT NULL AUTO_INCREMENT PK; filename TEXT NOT NULL; n_frame INT NOT NULL`. Mẫu: `id=1, filename='mount_1_0.png', n_frame=3`.

**`nr_background_item`** — 475 dòng, id 0..474: `id INT PK; image INT; layer INT; dx INT; dy INT; tile_x TEXT NULL; tile_y TEXT NULL`. `tile_x`/`tile_y` là text JSON; **toàn bộ 475 dòng trong dump đều `[]`**. Mẫu: `id=0, image=0, layer=1, dx=-17, dy=-3, tile_x='[]', tile_y='[]'`.

**`nr_caption`** — 63 dòng: `id INT NOT NULL AUTO_INCREMENT PK; name VARCHAR(100) NOT NULL; planet INT NOT NULL`. Mẫu: `id=1, name='Tân thủ', planet=0`.

**`nr_power`** — 22 dòng: `id INT NOT NULL AUTO_INCREMENT PK; power BIGINT NOT NULL`. Giá trị `power` tăng dần: `1000, 3000, 15000, 40000, 90000, 170000, 340000, 700000, 1500000, 15000000, 150000000, 1500000000, 5000000000, 10000000000, 40000000000, 50010000000, 60010000000, 70010000000, 80010000000, 100010000000, 110010000000, 120010000000`. C# đọc `ORDER BY power ASC`.

### 4.9. Nhiệm vụ, thành tựu, sưu tầm, thông tin server

**`nr_task`** — 29 dòng, id 0..28, không AI:

```text
id INT PK; name TEXT; details TEXT; subnames LONGTEXT; counts LONGTEXT; npcs LONGTEXT;
maps LONGTEXT; contents LONGTEXT; reward_power BIGINT DEFAULT 0; reward_potential INT DEFAULT 0;
reward_gold INT DEFAULT 0; reward_gem INT DEFAULT 0; reward_gem_lock INT DEFAULT 0
```

- `details`: JSON array chuỗi (mô tả) — `["Chi tiết nhiệm vụ", …]`.
- `subnames`: JSON mảng 2 chiều chuỗi (tên bước theo từng nhánh lớp) — `[["Hãy di chuyển nhân vật","Đi đến nhà Gôhan", …], …]`.
- `counts`: JSON array số nguyên (-1 = không yêu cầu) — `[-1,-1,-1,-1,-1,-1,-1]` hoặc `[5,-1]`.
- `npcs`: JSON mảng 2 chiều int (NPC id theo bước, -1 = không có) — `[[-1,-1,0,3,4,0,-1], …]`.
- `maps`: JSON mảng 2 chiều int (map id theo bước, -1 = không có) — `[[-1,21,-1,-1,-1,-1,-1], …]`.
- `contents`: JSON mảng 2 chiều chuỗi (hội thoại, ký tự `\n` bên trong) — `[["","","#Rương đồ đằng kia…", …], …]`.
- Mẫu: `id=1, name='Nhiệm vụ tập luyện (1)', reward_power=500, reward_potential=500, counts='[5,-1]', npcs='[[-1,0],[-1,2],[-1,1]]', maps='[[0,21],[7,22],[14,23]]'`.

**`nr_achievement`** — 16 dòng, id 1..16: `id INT AI PK; name TEXT; content TEXT; count INT DEFAULT 0; reward INT`. Mẫu: `(1,'Sức mạnh siêu cấp','Đạt cấp Siêu nhân',1500000,100)`.

**`nr_collection_book`** — 17 dòng, id 828..842, 859, 956, không AI:

```text
id INT PK; name TEXT; info TEXT; icon INT; rank INT; max_amount INT; type INT; template_id INT;
head INT; body INT; leg INT; bag INT; options TEXT; aura INT NOT NULL DEFAULT -1
```

Mẫu: `id=828, name='Thẻ Khủng long', icon=7467, rank=0, max_amount=100, type=0, template_id=1, head=-1, body=-1, leg=-1, bag=-1, options='[{"param":10,"active_card":0,"id":6},{"param":15,"active_card":1,"id":6},{"param":25,"active_card":2,"id":6}]', aura=-1`. `aura=-1` = không có hào quang; `options[].id` là option id, `active_card` là mốc kích hoạt.

**`nr_game_info`** — 1 dòng: `id INT AI PK; title TEXT; content TEXT` — mẫu `id=1, title='06/06/2025', content='…'`.

### 4.10. Cửa hàng: `nr_shop_*`, `nr_salon`, `nr_baisu`

- Mỗi bảng `nr_shop_*` là **danh sách vật phẩm của một cửa hàng**; việc gắn bảng nào với NPC/menu/tab nào nằm ở `nr_others` key `shop` (mục 4.1). `tab` trong bảng là chỉ số tab (0-based) khớp `tabs[].name` trong `nr_others.shop`. Không có bảng `nr_shop_*` nào chứa tên/tab.
- Cột chung: `id` (PK, hầu hết AUTO_INCREMENT; **không** AI ở `nr_shop_bunma_tet`, `nr_shop_itemdetu`, `nr_shop_lytieunuong`, `nr_shop_thientu`, `nr_shop_whis`), `item_id INT NOT NULL` (→ `nr_item.id`), `options TEXT` (JSON `[{"id":..,"param":..}]`, đa số `[]`), `expired INT NOT NULL DEFAULT -1` (-1 = không hết hạn), `new INT NOT NULL` (1 = hiện nhãn "Mới"), `preview INT NOT NULL` (1 = hiện xem trước), `tab INT NOT NULL` (chỉ số tab).
- **Bố cục giá A — vàng/ngọc:** `buy_gold INT NOT NULL`, `buy_gem INT NOT NULL`; 0 = không bán bằng loại tiền đó; `buy_gem > 0` = giá ngọc. Áp dụng cho: `nr_shop_equipment`, `nr_shop_uron`, `nr_shop_santa`, `nr_shop_amulet`, `nr_shop_bulma`, `nr_shop_ltn`, `nr_salon`.
  - `nr_shop_ltn` là biến thể đặc biệt: **mọi cột đều NULL được** (`item_id INT NULL`, `buy_gold INT NULL`, `buy_gem INT NULL`, `new INT NULL`, `options TEXT NULL`, `preview INT NULL`, `tab INT NULL`, `expired INT NULL`).
  - `nr_salon` (tiệm hớt tóc, 9 dòng): cùng bố cục A, mẫu `id=1, item_id=412, buy_gold=0, buy_gem=0, options='[]', expired=-1, new=0, preview=1, tab=0`.
- **Bố cục giá B — tiền tệ đặc biệt:** `icon_special INT NOT NULL` (id icon tiền tệ), `buy_special INT NOT NULL` (giá). Áp dụng cho: `nr_shop_clan` (rỗng), `nr_shop_tv`, `nr_shop_bunma_tet`, `nr_shop_whis`, `nr_shop_itemdetu`, `nr_shop_lytieunuong`, `nr_shop_linhthu`, `nr_shop_popo`, `nr_shop_thientu`, `nr_shop_food_pudding/mily/xucxich/kemdau/sushi`, `nr_shop_huy_diet`.
- **Ngoại lệ thứ tự cột:** `nr_shop_huy_diet` có thứ tự `id, item_id, new, icon_special, buy_special, options, expired, tab, preview` (khác `new` đứng trước `icon_special`, `preview` đứng cuối) — vì code C# đọc theo tên cột nên không ảnh hưởng, nhưng nếu viết `INSERT` không liệt kê cột thì phải cẩn thận.
- Mẫu bố cục A: `nr_shop_equipment` id=1: `item_id=0, buy_gold=500, buy_gem=0, options='[]', new=0, expired=-1, preview=1, tab=0`; `nr_shop_uron` id=1: `item_id=66, buy_gold=0, buy_gem=5`.
- Mẫu bố cục B: `nr_shop_bunma_tet` id=0: `item_id=2262, icon_special=930, buy_special=100000000, options='[]', ...`; `nr_shop_linhthu` id=1: `item_id=2364, icon_special=4028, buy_special=5`; `nr_shop_lytieunuong` id=0: `item_id=190, icon_special=9650, buy_special=5, options='[{"id":"31","param":"1000000000"}]'` (chú ý `id`/`param` dạng chuỗi trong options).
- **`nr_baisu`** (0 dòng, AUTO_INCREMENT=26): `id INT NOT NULL AUTO_INCREMENT PK; player1 INT NULL; player2 INT NULL` — ghép cặp 2 người chơi cho tính năng Bái Sư (bản Java `user/func/BaiSu.java` chèn `(player1, player2)` và `DELETE ... WHERE player1 = ? OR player2 = ?`). Không có UNIQUE, không có cột trạng thái.

### 4.11. Trạng thái người chơi / minigame / quà

| Bảng | Cột (rót gọn) | Dòng | Ghi chú định dạng |
|---|---|---|---|
| `nr_disciple` | `id INT PK; name VARCHAR(30); item_body LONGTEXT; skill LONGTEXT; info LONGTEXT; planet INT; status INT; skill_opened INT; type INT; bonus INT` | 0 | `id` = `-player_id` (bản Java join `e.id = -p.id`); `info` chứa JSON `power`; `type=2` là đệ tử Mabư |
| `nr_skill_disciple` | `id INT AI PK; name VARCHAR(100); power_require BIGINT; skills LONGTEXT` | 4 | `skills='[0, 2, 4]'` (mảng số) |
| `nr_lucky_wheel` | `id INT AI PK; name TEXT; type INT; item_id INT; quantity INT; rate DOUBLE; expire INT DEFAULT -1` | 35 | `expire=-1` không hết hạn; mẫu `id=107, name='Ngọc rồng 4 sao', type=0, item_id=17, quantity=1, rate=3, expire=-1` |
| `nr_consignment_shop` | `id INT AI PK; seller_id INT; status VARCHAR(255); item_id INT; quantity INT; options LONGTEXT; price INT; buyer_id INT DEFAULT -1; buy_time TIMESTAMP NULL; receive_time TIMESTAMP NULL; create_time TIMESTAMP NULL` | 0 | `status` là chuỗi trạng thái (không phải enum DB); `options` JSON; `buyer_id=-1` chưa bán |
| `nr_gift_code` | `id INT AI PK (188); server_id INT; code VARCHAR(255); is_activated INT DEFAULT 0; gold BIGINT DEFAULT 0; diamond INT; diamond_lock INT; items LONGTEXT; expires_at TIMESTAMP NOT NULL DEFAULT current_timestamp; created_at TIMESTAMP NOT NULL DEFAULT current_timestamp` | 10 | `items` JSON với `id`/`quantity` **dạng chuỗi**: `[{"id":"2314","quantity":"1000"},{"id":"457","quantity":"20","options":[{"id":30,"param":"0"}]}]`; 10 code đều `server_id=1, is_activated=1, gold=0, diamond=0`; `expires_at` NOT NULL nhưng có default `current_timestamp` |
| `nr_gift_code_history` | `id INT AI PK (5366); player_id INT NULL; gift_code_id INT NULL; created_at TIMESTAMP NULL DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP` | 0 | `created_at` tự cập nhật khi UPDATE |
| `nr_mabu_egg` | `id INT AI PK (11); player_id INT NULL; last_time_create BIGINT NULL; time_done BIGINT NULL` | 2 | cả 2 mốc là **epoch milliseconds**; mẫu `id=1, player_id=7, last_time_create=1753793715223, time_done=86400000` |
| `nr_whis` | `id INT AI PK (223); player_id INT NOT NULL; current_level INT NOT NULL; create_date DATE NOT NULL` | 1 | mẫu `id=222, player_id=28538, current_level=9, create_date='2026-01-05'` |
| `nr_whis_reward` | `id INT AI PK (853); player_id INT NOT NULL; point INT NOT NULL; reward INT NOT NULL; create_date TIMESTAMP; modify_date TIMESTAMP` | 0 | |
| `nr_goldbar_paid_daily` | `id INT AI PK (1); user_id INT NOT NULL; user_name TEXT NOT NULL; current_goldbar_paid INT NOT NULL; goldbar_paid INT NOT NULL; create_date TIMESTAMP NOT NULL DEFAULT current_timestamp` | 0 | |
| `nr_infoclient` | `id INT AI PK (38734); player_id INT NULL; infoClient VARCHAR(255) NULL; created_at TIMESTAMP NULL DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP; isConfirm TINYINT NULL; lastConfirm BIGINT NULL; player_name VARCHAR(255) NULL; ipLogin VARCHAR(255) NULL; countPing INT NULL` | 37 | Tên cột **camelCase** (`infoClient`, `isConfirm`, `lastConfirm`, `playerName`? — thực tế là `player_name`, `ipLogin`, `countPing`); mẫu `infoClient='myClient', isConfirm=0, lastConfirm=99777, countPing=97` |

### 4.12. Bảng sự kiện `nr_event_*` (12 bảng)

| Bảng | Cột | Dòng | Định dạng mẫu |
|---|---|---|---|
| `nr_event_checkin` | `id INT AI PK; player_id VARCHAR(255) NULL; checkin_date DATETIME NULL; rewarded TINYINT NULL; is_rewarded INT NOT NULL DEFAULT 0` | 25.391 | `player_id` là **chuỗi** (dòng cũ lưu `"-1"`, không có FK); `checkin_date` dạng `'2025-06-29 00:04:45'`; bản Java đếm theo `DATE(checkin_date) = CURDATE()`, lọc `is_rewarded < :count` |
| `nr_event_tet` | `id INT UNSIGNED AI PK (11); player_id INT NULL; point TEXT NULL; create_date TIMESTAMP; modify_date TIMESTAMP` | 6 | `point` là chuỗi JSON mảng số nguyên theo từng ô quà: `'[0,0,0,0,0,0,757,1448]'`, `'[0,0,4951,0,0,0,6,0,0,0,314,0,0,0]'` |
| `nr_event_vqtd` | `id INT AI PK (3); player_name VARCHAR(100) NULL; point INT DEFAULT 0; create_date DATETIME NULL; modify_date DATETIME NULL; reward INT DEFAULT 0` | 2 | `player_name` thực tế lưu **player id dạng chuỗi** (`'380'`, `'7'`); mẫu `point=3000, reward=3000` |
| `nr_event_open` | `id INT AI PK (1); player_name VARCHAR(100) NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date DATETIME NULL; modify_date DATETIME NULL` | 0 | Entity Java không map `reward` (cột thừa trong DB) |
| `nr_event_capsule83` | `id INT UNSIGNED AI PK (1); player_name VARCHAR(45) NULL; point INT NULL; reward INT DEFAULT 0; create_date TIMESTAMP DEFAULT current_timestamp; modify_date TIMESTAMP DEFAULT current_timestamp` | 0 | |
| `nr_event_hoahong83` | giống `nr_event_capsule83` (id `INT UNSIGNED`, `player_name VARCHAR(45)`) | 0 | |
| `nr_event_hopquabac`, `nr_event_hopquavang`, `nr_event_khobau` | `id INT AI PK (1); player_name VARCHAR(45) NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date TIMESTAMP; modify_date TIMESTAMP` | 0 | |
| `nr_event_exchange` | `id INT AI PK (1); player_name VARCHAR(100) NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date DATETIME NULL; modify_date DATETIME NULL` | 0 | |
| `nr_event_duongtang` | `id INT AI PK (1); player_name VARCHAR(100) NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date DATETIME NULL; modify_date DATETIME NULL` | 0 | |
| `nr_event_noel` | `id INT AI PK (1); player_name VARCHAR(100) NULL; point INT DEFAULT 0; create_date DATETIME NULL; modify_date DATETIME NULL; reward INT DEFAULT 0` (thứ tự cột `reward` ở cuối) | 0 | |

Lưu ý: các bảng sự kiện đều dùng chung mẫu `player_name` + `point` (+ `reward`), nhưng kiểu `player_name` khác nhau (45 vs 100) và kiểu thời gian khác nhau (`TIMESTAMP` vs `DATETIME`). Một số bảng (vqtd) đang lưu id người chơi vào `player_name`.

### 4.13. Bò Mộng — 6 bảng `nr_bo_mong_*` (chỉ có từ bản dump mới)

| Bảng | Cột | Dòng | Ghi chú |
|---|---|---|---|
| `nr_bo_mong_config` | `id INT AI PK; config_key VARCHAR(50) NOT NULL; config_value VARCHAR(255) NOT NULL; description TEXT NULL; updated_at TIMESTAMP NOT NULL DEFAULT current_timestamp ON UPDATE current_timestamp` | 10 | Cấu hình key/value: `ty_le_easy=50`, `ty_le_normal=35`, `ty_le_hard=15`, `max_nv_per_day=10`, `min_diem=1`, `max_diem=1000`, `max_task_id=26`, `max_retry_random=10`, `enable_huy_nv=1`, `max_huy_per_day=999` (`config_key`/`config_value` đều là chuỗi) |
| `nr_bo_mong_nhiem_vu_config` | `id INT AI PK; loai_nv TINYINT; do_kho TINYINT; yeu_cau_min INT; yeu_cau_max INT; diem_min INT; diem_max INT; active TINYINT NULL DEFAULT 1; created_at TIMESTAMP; updated_at TIMESTAMP ON UPDATE` | 21 | `loai_nv`: 1 Kill Mob, 2 Nạp tiền, 3 Đạt SM, 4 Kill Boss, 5 Nâng trang bị, 6 Train, 7 Làm Task; `do_kho`: 0 Easy, 1 Normal, 2 Hard; mẫu `loai_nv=1, do_kho=0, yeu_cau_min=100, yeu_cau_max=500, diem_min=1, diem_max=5` |
| `nr_bo_mong_boss_config` | `id INT AI PK; do_kho TINYINT NOT NULL; boss_class_name VARCHAR(100) NOT NULL; active TINYINT NULL DEFAULT 1; created_at TIMESTAMP NOT NULL DEFAULT current_timestamp` | 14 | `boss_class_name` là tên class Java của boss (mẫu: `XenCon`, `BlackGoku`, `KuKu`, `RamBo`, `MapDauDinh`, `TeamAndroid13`, `TeamAndroid19`, `TeamAndroid16`, `Chilled`, `Bardock_ThoiKhong`, `XenBoHung`, `SieuBoHung`, `SuperBroly`, `ZamasuFusion`) |
| `nr_bo_mong_nhiem_vu` | `id INT AI PK (5471); player_id INT NOT NULL; loai_nv TINYINT NOT NULL; do_kho TINYINT NOT NULL; yeu_cau INT NOT NULL; tien_do INT NULL DEFAULT 0; diem_thuong INT NOT NULL DEFAULT 0; trang_thai TINYINT NULL DEFAULT 0; created_at BIGINT NOT NULL` | 0 | `trang_thai`: 0 đang làm, 1 hoàn thành; `created_at` là epoch ms (bigint); có index `idx_player_id`, `idx_trang_thai` |
| `nr_bo_mong_history` | `id INT AI PK; player_id INT NOT NULL; diem_su_dung INT NOT NULL; item_id INT NOT NULL; quantity INT NOT NULL; created_at BIGINT NOT NULL` | 0 | `created_at` epoch ms; index `idx_player_id`, `idx_created_at` |
| `nr_bo_mong_moc_diem` | `id INT AI PK; diem_can_thiet INT NOT NULL; item_id_1..4 INT NOT NULL; quantity_1..4 INT NULL DEFAULT 1; active TINYINT NULL DEFAULT 1; sort_order INT NULL DEFAULT 0; created_at TIMESTAMP; updated_at TIMESTAMP ON UPDATE` | 0 | Mốc điểm nổ hũ: 4 phần thưởng/mốc; index `idx_sort` |

### 4.14. `nr_drop_rate` — 1 dòng (id=1)

Cột: `id, mob_rate, boss_rate, tilephoi_mob, tilephoi_boss, pet_final_4s, pet_final_5s, pet_final_6s, pet_final_7s, pet_final_8s, pet_divine, pet_destroy, dropratefish1, dropratefish2, dropratefish3, dropratefish4` (12 cột đầu `INT` — `id INT NOT NULL`, còn lại `INT NULL DEFAULT ...`; 4 cột cuối `TEXT NULL`).
Giá trị thực tế của dòng id=1: `mob_rate=30000, boss_rate=10, tilephoi_mob=90, tilephoi_boss=90, pet_final_4s=10000, pet_final_5s=30000, pet_final_6s=50000, pet_final_7s=100000, pet_final_8s=150000, pet_divine=150000, pet_destroy=150000, dropratefish1='25,50', dropratefish2='35,34,1,30', dropratefish3='70,30', dropratefish4='30,30,5,30,5'`. Bốn cột `dropratefish*` là chuỗi phân tách bằng dấu phẩy (không phải JSON, không phải mảng).

### 4.15. Top / bảng xếp hạng / CMS

| Bảng | Cột | Dòng | Ghi chú |
|---|---|---|---|
| `nr_super_rank` | `id INT AI PK (5187); player_id INT NOT NULL; rank INT NOT NULL; info TEXT NOT NULL; data TEXT NULL` | 0 | `rank` là từ khóa dạng hàm trong MySQL 8+ → nên backtick `` `rank` `` |
| `nr_top_dhvt_sieu_hang_1` | `id INT AI PK (1); player_id INT NOT NULL; top INT NOT NULL; is_reward INT NOT NULL; create_date TIMESTAMP NOT NULL DEFAULT current_timestamp; modify_date TIMESTAMP NOT NULL DEFAULT current_timestamp` | 0 | Bảng top cho server 1 (hậu tố `_1`) |
| `nr_top_superrank` | `id INT AI PK (2686); player_id INT NOT NULL; rank INT NULL DEFAULT 0; create_time BIGINT NULL DEFAULT 0; reward TINYINT NULL DEFAULT 0; create_date TIMESTAMP NULL DEFAULT NULL` | 0 | `create_time` epoch ms |
| `nr_top_boss` | `id INT AI PK (1467); player_name VARCHAR(100) NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date DATETIME NULL; modify_date DATETIME NULL` | 0 | |
| `nr_top_nap` | `id INT UNSIGNED AI PK (101); player_name INT NULL; point INT NULL; reward INT DEFAULT 0; create_date DATETIME DEFAULT current_timestamp; modify_date DATETIME DEFAULT current_timestamp` | 0 | **`player_name` kiểu `INT`** (lỗi thiết kế; muốn lưu tên phải `ALTER TABLE`) |
| `nr_top_nrsd` | `id INT AI PK (1); player_name INT NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date DATETIME DEFAULT current_timestamp; modify_date DATETIME DEFAULT current_timestamp` | 0 | **`player_name` kiểu `INT`** |
| `nr_top_power` | `id INT AI PK (1); player_name INT NULL; point INT DEFAULT 0; reward INT DEFAULT 0; create_date DATETIME DEFAULT current_timestamp; modify_date DATETIME DEFAULT current_timestamp` | 0 | **`player_name` kiểu `INT`** |
| `nr_rewardtop` | `id INT AI PK (1); player_name TEXT NOT NULL; item MEDIUMTEXT NOT NULL; isReward TINYINT NOT NULL; infoTop TEXT NOT NULL` | 0 | Tên cột camelCase `isReward`, `infoTop`; bản Java: `INSERT INTO nr_rewardtop (player_name, item, infoTop, isReward) VALUES (?,?,?,0)`, cập nhật `SET isReward = 1` |
| `nr_items_cms` | `id INT AI PK (28949); pId INT NOT NULL; itemid INT NOT NULL; quantity INT NOT NULL; status TINYINT(1) NOT NULL DEFAULT 1` | 0 | Tên cột `pId` (camelCase), `itemid` (chữ thường) |

### 4.16. Bảo mật & thống kê

- **`nr_security`** (1 dòng): `id INT AI PK; versionPC VARCHAR(255) NULL; modPC BIGINT NULL`. Mẫu: `id=1, versionPC='0.0.7', modPC=1247892793`. Tên cột camelCase `versionPC`, `modPC`.
- **`nr_isvaliddll`** (1 dòng): `id INT AI PK; nameDll VARCHAR(255) NULL`. Mẫu: `id=1, nameDll='360 auto'`. Cột camelCase `nameDll`.
- **`nr_statistic`** (795 dòng, AUTO_INCREMENT=91079): `id INT AI PK; ccu INT NULL DEFAULT 0; create_date DATETIME NULL`. Mẫu: `id=90284, ccu=0, create_date='2026-01-05 02:33:02'`; các dòng liên tiếp cách ~1 phút.
- **`nr_statistic_server`** (3 dòng, AUTO_INCREMENT=38): `id INT AI PK; player_id INT NULL; player_name VARCHAR(45) NULL; gold_bar INT DEFAULT 0; gold_bar_spent_today INT DEFAULT 0; ao_than_linh INT DEFAULT 0; quan_than_linh INT DEFAULT 0; gang_than_linh INT DEFAULT 0; giay_than_linh INT DEFAULT 0; nhan_than_linh INT DEFAULT 0; item_cap2 INT DEFAULT 0; nr_1s INT DEFAULT 0; nr_2s INT DEFAULT 0; nr_3s INT DEFAULT 0; has_set_thien_menh TINYINT(1) NULL DEFAULT 0; create_date DATETIME NULL DEFAULT current_timestamp`. Mẫu: `id=35, player_id=28538, gold_bar=11121, gold_bar_spent_today=0, …, create_date='2026-01-11 10:33:30'`.

### 4.17. Bảng chỉ liệt kê (không phân tích)

- `comments` (0 dòng): `id, post_id, user_id, content, created_at`.
- `history_receive_goldbar` (1 dòng): `id, username, player, gold_before, gold_after, number_gold, create_date, note`; mẫu `note='… vừa nhận 11111 thỏi vàng từ lệnh CMD'`.
- `posts` (1 dòng): `id, title, content, category, author_id, created_at, updated_at`; mẫu `category='Thông Báo'`, `content` là HTML.

---

## 5. Đối chiếu với bản Java tham chiếu và code C#

### 5.1. Bảng/cột Java tham chiếu nhưng dump thiếu hoặc lệch

| # | Đối tượng | Nơi tham chiếu | Hiện trạng trong dump nguồn | Mức độ |
|---|---|---|---|---|
| 1 | Bảng `nr_dhvt_sieu_hang_reward` | `com.ngocrong.data.DhvtSieuHangReward` (`@Table`), `com.ngocrong.repository.DhvtSieuHangRewardRepository` (`SELECT * from nr_dhvt_sieu_hang_reward where player_id = :playerId order by id desc limit 1`), `com.ngocrong.top.RewardTopDhvtSieuHang` | **Không tồn tại** trong cả 3 dump (dump chỉ có `nr_top_dhvt_sieu_hang_1`). Cột entity yêu cầu: `id, player_id, point, reward, create_date, modify_date` | Cao — nếu port tính năng thưởng ĐHVT Siêu Hạng phải tạo bảng này (hoặc bỏ qua) |
| 2 | Bảng `nr_infoClient` (viết hoa C) | `com.ngocrong.user.Player.java:19856` (`INSERT INTO \`nr_infoClient\` (player_id, infoClient,isConfirm,lastConfirm,player_name,ipLogin,countPing)`) | Bảng thật tên **`nr_infoclient`** (chữ thường); cột khớp 100% | Trung bình — chỉ lỗi trên Linux; C# dùng đúng `nr_infoclient` |
| 3 | `nr_event_open.reward` | Entity `EventOpen.java` không có cột `reward` | Dump **có** cột `reward INT DEFAULT 0` | Thấp — cột thừa, không lỗi khi đọc/ghi entity |
| 4 | `nr_gift_code.is_activated` | Entity `GiftCodeData.java` không map cột này | Dump có `is_activated INT NULL DEFAULT 0` | Thấp — entity không đọc/ghi cột này |
| 5 | `nr_top_superrank.create_time`, `reward` | Entity `TopSuperRankData.java` không map | Dump có `create_time BIGINT DEFAULT 0`, `reward TINYINT DEFAULT 0` | Thấp |
| 6 | `nr_user.lock_gold`, `ip`, `domain` | Entity `UserData.java` không map | Dump có 3 cột này | Thấp |
| 7 | `nr_player.total_gold_bar`, `base_name` | Entity `PlayerData.java` không map | Dump có 2 cột này | Thấp |

Không có ngược lại: mọi cột mà entity Java khai báo đều tồn tại trong dump (trừ bảng số 1). Không có bảng nào khác trong `repository/` hay `server/Server.java` bị thiếu. Các truy vấn native trong `server/SQLStatement.java` dùng `JSON_EXTRACT(info, "$.power")`, `JSON_EXTRACT(task, "$.id"/"$.index"/"$.count")`, `nr_player.server_id`, `nr_user` (`REGISTER` chèn 10 cột) — đều khớp dump.

### 5.2. Đối chiếu code C# hiện tại (`Repositories\*.cs`, `Models\*.cs`, `Network\Service.cs`, `Game\Social\TradeService.cs`)

- `GameDataRepository.cs`, `PlayerRepository.cs`, `UserRepository.cs`, `SecurityRepository.cs`, `ClanRepository.cs`, `ShopRepository.cs`: **mọi bảng và mọi tên cột đọc bằng `GetValueOrDefault` đều tồn tại trong dump** (đã kiểm tra tự động toàn bộ `.cs`: không có bảng/cột nào thiếu). Các câu `INSERT/UPDATE` vào `nr_user`, `nr_player`, `nr_clan`, `nr_clan_member`, `nr_history_trade`, `nr_security` khớp cột và ràng buộc `NOT NULL`.
- **Lỗi cột cần sửa:** `Network\Service.cs` → `RequestEffectData(int id)` (khoảng dòng 880) chạy `SELECT * FROM nr_effect_data WHERE id = @id LIMIT 1` rồi đọc `row.GetValueOrDefault("data")`. Bảng `nr_effect_data` **không có cột `data`** (chỉ có `id, image, frame, run`). Cần đổi sang đọc `image`/`frame`/`run` (JSON) và tự dựng gói nhị phân giống `EffectData.createData()` của bản Java.
- `Models\PlayerData.cs` ánh xạ đủ 56 cột `nr_player` (kể cả 5 cột Bò Mộng mới). `Models\UserData.cs` ánh xạ đủ 13 cột `nr_user`.
- Cảnh báo kiểu dữ liệu khi đọc bằng helper C#:
  - `nr_user.id` là `BIGINT UNSIGNED` nhưng `UserData.Id` là `int`; `nr_player.server_id` là `BIGINT UNSIGNED` nhưng `PlayerData.ServerId` là `int` — cùng với `UserData.ToInt` sẽ tràn nếu id > 2^31-1 (thực tế hiện tại ~23.700–28.500 nên an toàn; về lâu dài nên đổi sang `long`/`ulong`).
  - `nr_user.coin` là `INT` (trần 2.147.483.647) trong khi code Java khai báo `Long`; dữ liệu mẫu đã có `2049999908`. C# `UserData.Coin` là `int` — khớp DB nhưng dễ tràn khi cộng coin; cân nhắc `long` + đổi cột hoặc kiểm tra giới hạn trước khi ghi.
  - `nr_player.gold` là `BIGINT` — C# `long`: đúng.
  - `ToByte` dùng cho `image_id`, `level`, `max_member`, `role`, `type`… MySQL trả `sbyte`/`byte`/`int`/`long` tùy driver: `UserData.ToByte` gọi `ToInt` xử lý được mọi kiểu số. Riêng `nr_clan_image.gem = -1` (âm) phải đọc bằng `ToInt`, không dùng `ToByte`.
  - `ToDateTime` trả `DateTime?`; các cột `TIMESTAMP`/`DATETIME` MySQL trả về `DateTime` (Kind Unspecified). Không có cột nào lưu epoch dạng số trừ `last_time_create`, `time_done`, `time_at_split_fusion`, `last_reset_nv_bo_mong`, `created_at` (bảng Bò Mộng), `create_time` (`nr_top_superrank`) là `BIGINT` (epoch ms) — đừng nhầm với `create_time TIMESTAMP` của `nr_player`/`nr_user`/`nr_clan`.

### 5.3. Điểm cần lưu ý khi port từ bản Java sang C#

1. Bảng `nr_infoclient`: Java ghi `nr_infoClient`; C# phải dùng `nr_infoclient`.
2. Bảng `nr_dhvt_sieu_hang_reward` chưa có: hoặc tạo mới khi port tính năng thưởng top ĐHVT, hoặc tạm dùng `nr_top_dhvt_sieu_hang_1` (chỉ có `player_id, top, is_reward`) và bỏ phần thưởng.
3. Không dùng `SELECT ... FOR UPDATE`/transaction trong `Database.cs` (mỗi lệnh mở connection riêng). Nếu cần giao dịch nhiều bước (giao dịch, chợ ký gửi, Bò Mộng), phải tự mở `MySqlConnection` qua `Database.OpenConnection()` và dùng `MySqlTransaction`.
4. `Database.Query` trả `Dictionary<string,object?>` với comparer `OrdinalIgnoreCase` → tên cột không phân biệt hoa/thường khi tra cứu, nhưng câu SQL gửi MySQL vẫn phải viết đúng tên cột thực tế (như `infoClient`, `dataDHVT23`, `versionPC`).
5. `MySqlConnector` trả `TINYINT(1)`/`TINYINT` dưới dạng `sbyte`/`byte`; `ToBool` đã xử lý `byte`, `sbyte`, `int`, `long`, `string`.

---

## 6. Hướng dẫn kết nối và truy vấn chuẩn cho agent

### 6.1. API tầng Database (`Database\Database.cs`)

```csharp
namespace NgocRongHoanKy.Database;

public static class Database
{
    public static void Initialize(ServerConfig config);              // gọi 1 lần khi khởi động, dùng config.Database
    public static MySqlConnection OpenConnection();                   // mở kết nối mới (dùng cho transaction thủ công)
    public static List<Dictionary<string, object?>> Query(string sql, params MySqlParameter[] parameters);
    public static Dictionary<string, object?>? QueryFirst(string sql, params MySqlParameter[] parameters);
    public static int Execute(string sql, params MySqlParameter[] parameters);
    public static long ExecuteInsert(string sql, params MySqlParameter[] parameters); // trả LastInsertedId
    public static MySqlParameter Param(string name, object? value);   // value null -> DBNull.Value
}
```

Quy tắc sử dụng:
- Placeholder tham số là **`@tên`** (không dùng `?`). Tạo tham số bằng `Database.Database.Param("@name", value)`; tên trong `Param` phải trùng placeholder kể cả dấu `@`.
- Đọc dòng: `row.GetValueOrDefault("col")` (trả `null` nếu không có cột/`DBNull`), sau đó ép kiểu bằng helper trong `NgocRongHoanKy.Models.UserData`: `ToInt`, `ToLong`, `ToByte`, `ToBool`, `ToStr`, `ToDateTime` (internal — dùng được trong cùng assembly; nếu ở namespace khác chỉ cần `using NgocRongHoanKy.Models;` là truy cập được vì `internal` trong cùng project).
- Chuỗi kết nối: `Server=host;Port=3306;Database=ngocrong;User ID=…;Password=…;CharSet=utf8mb4;SslMode=Preferred;AllowUserVariables=true;Pooling=true;MinimumPoolSize=32;MaximumPoolSize=128;ConnectionTimeout=30;ConnectionIdleTimeout=600;ConnectionLifeTime=1800;` (dựng tự động bởi `ServerConfig.BuildConnectionString()`; `Config\database.json` hiện dùng `"database": "ngocrong"`).
- `Query`/`Execute` mở và đóng connection cho **từng lệnh** (dựa vào connection pool) — đừng gọi trong vòng lặp dày đặc nếu không cần; với đọc bảng tĩnh hãy cache vào bộ nhớ như `GameDataRepository`.
- `ExecuteInsert` trả `LastInsertedId` (`command.LastInsertedId`) — dùng cho `nr_player`, `nr_clan`, `nr_clan_member`, `nr_history_trade`.
- Muốn dùng transaction: `using var conn = Database.Database.OpenConnection(); using var tx = conn.BeginTransaction();` rồi tự tạo `MySqlCommand` gắn `conn` + `tx`.
- Khi viết câu SQL mới, ưu tiên tham số hóa; chỉ nội suy tên bảng/cột từ danh sách trắng (như `ShopRepository` làm với `table` lấy từ `nr_others.shop`) và luôn bọc backtick.

### 6.2. Quy ước viết SQL & xử lý dữ liệu

- **Backtick bắt buộc** với: `` `key` ``, `` `value` `` (bảng `nr_others`), `` `rank` `` (bảng `nr_super_rank`, `nr_top_superrank`), `` `type` ``, `` `name` ``, `` `status` `` (không bắt buộc nhưng nên bọc cho an toàn), `` `class` `` (`nr_skill`), `` `new` `` (bảng shop), `` `lock` `` (`nr_item`), `` `min` ``, `` `max` `` (`nr_special_skill`), `` `count` `` (`nr_achievement`), `` `range_move` `` không cần.
- **Cột camelCase** phải giữ đúng chữ hoa trong SQL: `nr_player.dataDHVT23`; `nr_infoclient.infoClient`, `isConfirm`, `lastConfirm`, `ipLogin`, `countPing`; `nr_security.versionPC`, `modPC`; `nr_isvaliddll.nameDll`; `nr_items_cms.pId`; `nr_rewardtop.isReward`, `infoTop`.
- **Charset:** luôn `utf8mb4`; không dùng tiếng Việt có dấu trong tên cột/bảng (tên cột đều ASCII). Khi ghi chuỗi tiếng Việt có dấu qua tham số `MySqlParameter` với `CharSet=utf8mb4` sẽ đúng; tránh nối chuỗi SQL thủ công.
- **JSON:** các cột `LONGTEXT`/`TEXT` chứa JSON đọc bằng `System.Text.Json` (`JsonDocument.Parse`, `JsonSerializer.Deserialize<T>`), không dùng `Newtonsoft`. Luôn bọc `try/catch (JsonException)` khi dữ liệu do người chơi/DB sinh (mẫu trong `GameDataRepository`). `nr_others.value` đôi khi có `\r\n`; chuỗi JSON chứa `\n` escape; cột `special_skill` có thể là chuỗi `"null"`; `frame_boss` có thể là `""`; `run` có thể `[]`; `options` có thể `NULL` (`nr_item.options TEXT NULL`).
- **DATETIME/TIMESTAMP:** dùng `DateTime` trong tham số (`Database.Param("@t", DateTime.Now)`); đọc bằng `UserData.ToDateTime`. Bảng dùng `TIMESTAMP` (tự động cập nhật theo timezone session) gồm `nr_user`, `nr_player` (`reset_time`, `login_time`, `logout_time`, `create_time`), `nr_clan`, `nr_clan_member`, `nr_history_trade`, `nr_gift_code*`, `nr_event_*` phần lớn, `nr_bo_mong_*`, `nr_security` không có. Bảng dùng `DATETIME` (không timezone) gồm `nr_event_vqtd`, `nr_event_noel`, `nr_event_open`, `nr_event_duongtang`, `nr_event_exchange`, `nr_statistic`, `nr_statistic_server`, `nr_top_boss`, `nr_top_nap`, `nr_top_nrsd`, `nr_top_power`, `nr_whis.create_date` (`DATE`). Không trộn `NOW()` (timezone session) với `DateTime.Now` nếu cần nhất quán; C# hiện tại dùng `NOW()` cho `login_time`/`logout_time` và `DateTime.Now` cho tham số.
- **Epoch ms:** `nr_mabu_egg.last_time_create`, `nr_mabu_egg.time_done`, `nr_player.time_at_split_fusion`, `nr_player.last_reset_nv_bo_mong`, `nr_player.task.lastTask`, `nr_player.skill[].last_time_use`, `nr_player.magic_tree.last_harvest`, `nr_bo_mong_*.created_at`, `nr_top_superrank.create_time` — tất cả là `long` milliseconds (`DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`).
- **`LIMIT`** dùng cú pháp MySQL `LIMIT 1`, không dùng `TOP`.
- **Không multi-statement:** `MySqlConnector` không bật `AllowBatch` mặc định cho `Query`; mỗi lệnh một câu.
- **Không có `UNIQUE`** trên `nr_user.username`, `nr_player.name`, `nr_clan.name`, `nr_event_checkin(player_id, checkin_date)` → mọi kiểm tra trùng phải làm ở tầng code hoặc cẩn thận khi chèn (dữ liệu mẫu đã có nhiều dòng checkin trùng ngày cho cùng player).
- **Không có khóa ngoại** → tự bảo đảm toàn vẹn bằng code.

### 6.3. Cheat sheet bảng → cột theo module

**A. Thế giới / map / quái / NPC / hình ảnh**

| Bảng | Cột cần dùng |
|---|---|
| `nr_others` | `` `key` ``, `` `value` `` (lấy `avatar`, `shop`, `tile_set`, `open_power`, `notification`) |
| `nr_map` | `id, name, planet, tile_id, bg_id, type, waypoint, mob, npc, position_bg_item, effect, effect_event, bg_type, zone_number` |
| `nr_mob_template` | `id, name, level, type, new, hp, range_move, speed, dart_type, image, frame, run, frame_boss` |
| `nr_npc_template` | `id, name, head, body, leg, menu` |
| `nr_part` | `id, type, part, note` |
| `nr_effect` | `id, info` |
| `nr_effect_data` | `id, image, frame, run` (**không có `data`**) |
| `nr_dart` | `id, n_update, va, xd_percent, tail, tail_border, xd1, xd2, head, head_border` |
| `nr_arrow` | `id, img` |
| `nr_image` | `id, small_image` |
| `nr_image_by_name` | `id, filename, n_frame` |
| `nr_background_item` | `id, image, layer, dx, dy, tile_x, tile_y` |
| `nr_caption` | `id, name, planet` |
| `nr_power` | `id, power` (`ORDER BY power ASC`) |
| `nr_drop_rate` | `id, mob_rate, boss_rate, tilephoi_mob, tilephoi_boss, pet_final_4s..8s, pet_divine, pet_destroy, dropratefish1..4` |
| `nr_game_info` | `id, title, content` |

**B. Vật phẩm / kỹ năng**

| Bảng | Cột cần dùng |
|---|---|
| `nr_item` | `id, name, type, gender, description, level, require, resale_price, icon, part, is_up_to_up, head, body, leg, options, mount_id, lock` |
| `nr_item_option_template` | `id, type, name` |
| `nr_skill` | `id, skill_id, class, name, description, max_point, mana_use_type, type, icon, info, skills` (lọc `WHERE \`class\` = @class`) |
| `nr_skill_option_template` | `id, name` |
| `nr_skill_paint` | `id, skill_id, on_mob, num_eff, skill_stand, skill_fly` |
| `nr_skill_disciple` | `id, name, power_require, skills` |
| `nr_special_skill` | `id, info, icon, min, max, planet` |
| `nr_collection_book` | `id, name, info, icon, rank, max_amount, type, template_id, head, body, leg, bag, options, aura` |

**C. Cửa hàng**

| Bảng | Cột cần dùng |
|---|---|
| `nr_others` (`key='shop'`) | `table, npc, type, tabs[].name, tabs[].type` |
| `nr_shop_*` bố cục A | `id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab` |
| `nr_shop_*` bố cục B | `id, item_id, icon_special, buy_special, options, expired, new, preview, tab` |
| `nr_shop_huy_diet` | `id, item_id, new, icon_special, buy_special, options, expired, tab, preview` |
| `nr_shop_ltn` | `id, item_id, buy_gold, buy_gem, new, options, preview, tab, expired` (nullable) |
| `nr_salon` | `id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab` |
| `nr_baisu` | `id, player1, player2` |

**D. NPC / nhiệm vụ / thành tựu**

| Bảng | Cột cần dùng |
|---|---|
| `nr_task` | `id, name, details, subnames, counts, npcs, maps, contents, reward_power, reward_potential, reward_gold, reward_gem, reward_gem_lock` |
| `nr_achievement` | `id, name, content, count, reward` |
| `nr_npc_template` | `id, name, head, body, leg, menu` |
| `nr_bo_mong_config` | `config_key, config_value` (đọc toàn bộ thành dictionary) |
| `nr_bo_mong_nhiem_vu_config` | `id, loai_nv, do_kho, yeu_cau_min, yeu_cau_max, diem_min, diem_max, active` |
| `nr_bo_mong_boss_config` | `id, do_kho, boss_class_name, active` |
| `nr_bo_mong_nhiem_vu` | `id, player_id, loai_nv, do_kho, yeu_cau, tien_do, diem_thuong, trang_thai, created_at` |
| `nr_bo_mong_history` | `id, player_id, diem_su_dung, item_id, quantity, created_at` |
| `nr_bo_mong_moc_diem` | `id, diem_can_thiet, item_id_1..4, quantity_1..4, active, sort_order` |

**E. Tài khoản / nhân vật / bang hội / xã hội**

| Bảng | Cột cần dùng |
|---|---|
| `nr_user` | `id, username, password, status, gold_bar, coin, lock_gold, lock_time, activated, role, create_time, ip, domain` |
| `nr_player` | Xem cột đầy đủ mục 4.3; cột vô hướng thường dùng: `id, user_id, server_id, name, gender, class_id, head, head2, body, leg, gold, gem, gem_lock, clan, online, time_played, type_trainning, reset_time, login_time, logout_time, create_time, thoivang, total_gold_bar`; JSON: `task, item_bag, item_body, item_box, box_crack_ball, map, skill, info, shortcut, magic_tree, friend, enemy, item_time, amulet, achievement, studying, collection_book, special_skill, drop_item, dataDHVT23`; Bò Mộng: `point_bo_mong, count_nhiem_vu_bo_mong, last_reset_nv_bo_mong, last_coin_value, count_task_completed_today` |
| `nr_clan` | `id, name, abbreviation, leader_id, leader_name, slogan, image_id, level, clan_point, power_point, max_member, item_box, create_time` |
| `nr_clan_member` | `id, clan_id, player_id, name, role, head, body, leg, power_point, donate, receive_donate, clan_point, current_point, clan_reward, join_time` |
| `nr_clan_image` | `id, name, images, gold, gem, is_sale` |
| `nr_history_trade` | `id, item_bag_1_after, item_bag_1_before, item_bag_2_after, item_bag_2_before, item_trade_1, item_trade_2, player_name_1, player_name_2, create_time` |
| `nr_infoclient` | `id, player_id, infoClient, created_at, isConfirm, lastConfirm, player_name, ipLogin, countPing` |
| `nr_whis` | `id, player_id, current_level, create_date` |
| `nr_whis_reward` | `id, player_id, point, reward, create_date, modify_date` |
| `nr_goldbar_paid_daily` | `id, user_id, user_name, current_goldbar_paid, goldbar_paid, create_date` |
| `nr_security` | `id, versionPC, modPC` |
| `nr_isvaliddll` | `id, nameDll` |

**F. Minigame / sự kiện / quà / top / thống kê**

| Bảng | Cột cần dùng |
|---|---|
| `nr_event_checkin` | `id, player_id, checkin_date, rewarded, is_rewarded` |
| `nr_event_tet` | `id, player_id, point, create_date, modify_date` |
| `nr_event_vqtd` | `id, player_name, point, create_date, modify_date, reward` |
| `nr_event_open` | `id, player_name, point, reward, create_date, modify_date` |
| `nr_event_capsule83`, `nr_event_hoahong83` | `id, player_name, point, reward, create_date, modify_date` |
| `nr_event_hopquabac`, `nr_event_hopquavang`, `nr_event_khobau` | `id, player_name, point, reward, create_date, modify_date` |
| `nr_event_exchange`, `nr_event_duongtang` | `id, player_name, point, reward, create_date, modify_date` |
| `nr_event_noel` | `id, player_name, point, create_date, modify_date, reward` |
| `nr_lucky_wheel` | `id, name, type, item_id, quantity, rate, expire` |
| `nr_consignment_shop` | `id, seller_id, status, item_id, quantity, options, price, buyer_id, buy_time, receive_time, create_time` |
| `nr_gift_code` | `id, server_id, code, is_activated, gold, diamond, diamond_lock, items, expires_at, created_at` |
| `nr_gift_code_history` | `id, player_id, gift_code_id, created_at` |
| `nr_mabu_egg` | `id, player_id, last_time_create, time_done` |
| `nr_disciple` | `id, name, item_body, skill, info, planet, status, skill_opened, type, bonus` |
| `nr_super_rank` | `id, player_id, \`rank\`, info, data` |
| `nr_top_superrank` | `id, player_id, \`rank\`, create_time, reward, create_date` |
| `nr_top_dhvt_sieu_hang_1` | `id, player_id, top, is_reward, create_date, modify_date` |
| `nr_top_boss` | `id, player_name, point, reward, create_date, modify_date` |
| `nr_top_nap`, `nr_top_nrsd`, `nr_top_power` | `id, player_name, point, reward, create_date, modify_date` (`player_name` đang là `INT`) |
| `nr_rewardtop` | `id, player_name, item, isReward, infoTop` |
| `nr_items_cms` | `id, pId, itemid, quantity, status` |
| `nr_statistic` | `id, ccu, create_date` |
| `nr_statistic_server` | `id, player_id, player_name, gold_bar, gold_bar_spent_today, ao_than_linh, quan_than_linh, gang_than_linh, giay_than_linh, nhan_than_linh, item_cap2, nr_1s, nr_2s, nr_3s, has_set_thien_menh, create_date` |

### 6.4. Câu truy vấn mẫu (copy-paste)

```csharp
// Lấy giá trị cấu hình trong nr_others (key/value là từ khóa -> bắt buộc backtick)
var row = Database.Database.QueryFirst(
    "SELECT `value` FROM nr_others WHERE `key` = @key LIMIT 1",
    Database.Database.Param("@key", "open_power"));

// Nhân vật theo tên / user
var p = Database.Database.QueryFirst(
    "SELECT * FROM nr_player WHERE name = @name LIMIT 1",
    Database.Database.Param("@name", name));

// Kỹ năng theo lớp (class là từ khóa -> backtick)
var skills = Database.Database.Query(
    "SELECT * FROM nr_skill WHERE `class` = @class ORDER BY skill_id",
    Database.Database.Param("@class", classId));

// Cửa hàng (tên bảng lấy từ whitelist nr_others.shop)
var items = Database.Database.Query($"SELECT * FROM `{table}` ORDER BY tab ASC, id DESC");

// Ghi log giao dịch
long id = Database.Database.ExecuteInsert(
    "INSERT INTO nr_history_trade (item_bag_1_before, item_bag_2_before, item_bag_1_after, item_bag_2_after, " +
    "item_trade_1, item_trade_2, player_name_1, player_name_2, create_time) " +
    "VALUES (@b1, @b2, @a1, @a2, @t1, @t2, @p1, @p2, @ct)",
    Database.Database.Param("@b1", before1), Database.Database.Param("@b2", before2),
    Database.Database.Param("@a1", after1),  Database.Database.Param("@a2", after2),
    Database.Database.Param("@t1", trade1),  Database.Database.Param("@t2", trade2),
    Database.Database.Param("@p1", name1),   Database.Database.Param("@p2", name2),
    Database.Database.Param("@ct", DateTime.Now));

// Đọc JSON an toàn
using var doc = System.Text.Json.JsonDocument.Parse(jsonString);
if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array) { /* ... */ }
```

### 6.5. Checklist trước khi viết repository mới

1. Đối chiếu tên bảng/cột với mục 3, 4 hoặc Phụ lục A (không đoán theo tên cột Java).
2. Bọc backtick các từ khóa (`key`, `value`, `rank`, `type`, `name`, `class`, `new`, `lock`).
3. Đọc số bằng helper (`ToInt/ToLong`), không `(int)row["col"]` trực tiếp vì giá trị có thể `null`/`DBNull`.
4. Với cột JSON: kiểm tra `null`/`""`/`"null"` trước khi parse; bọc `JsonException`.
5. Với cột NOT NULL: truyền giá trị mặc định hợp lý (`"[]"` cho các cột JSON tập hợp, `-1` cho `clan`, `DateTime.Now` cho timestamp bắt buộc).
6. Không ghi đè `online=1` của session khác khi `SetOfflineAll` (hàm hiện có trong `PlayerRepository`).
7. Không dùng lại dữ liệu thật trong `nr_user`/`nr_player` của dump để đăng nhập production — dump chứa tài khoản test.

---

## 7. Khuyến nghị cấu hình (không tự sửa)

| Hạng mục | Hiện tại (`Config\database.json`) | Khuyến nghị khi dùng dump này |
|---|---|---|
| `database` | `ngocrong` | tên schema đã tạo khi import |
| `host` / `port` / `charset` | `localhost` / `3306` / `utf8mb4` | Giữ nguyên |
| `user` / `password` | (do người vận hành cấu hình) | Giữ nguyên của môi trường triển khai; không ghi vào tài liệu/tài liệu nội bộ |
| Pool | min 32 / max 128 | Giữ nguyên |

Sau khi import dump vào schema `ngocrong` (hoặc schema tự chọn), đảm bảo `"database"` trong `Config\database.json` khớp tên schema rồi khởi động lại server.

---

# Phụ lục A — Từ điển cột đầy đủ 99 bảng

Trích trực tiếp từ `D:\NRO\Database Cua TraiDep.sql`. Thứ tự cột giữ đúng theo `CREATE TABLE`. Ký hiệu: `PK` = khóa chính, `AI` = AUTO_INCREMENT. Cột `NOT NULL` không có `DEFAULT` bắt buộc phải có giá trị khi `INSERT`.

## A.1. Danh sách cột copy-paste (tên cột, đúng thứ tự)

### A.1.1. Cấu hình, dữ liệu tĩnh (world / item / skill / map / effect)

```text
nr_others (5): id, key, value
nr_game_info (1): id, title, content
nr_caption (63): id, name, planet
nr_power (22): id, power
nr_item (1541): id, name, type, gender, description, level, require, resale_price, icon, part, is_up_to_up, head, body, leg, options, mount_id, lock
nr_item_option_template (248): id, type, name
nr_skill (29): id, skill_id, class, name, description, max_point, mana_use_type, type, icon, info, skills
nr_skill_option_template (63): id, name
nr_skill_paint (157): id, skill_id, on_mob, num_eff, skill_stand, skill_fly
nr_skill_disciple (4): id, name, power_require, skills
nr_map (185): id, name, planet, tile_id, bg_id, type, waypoint, mob, npc, position_bg_item, effect, effect_event, bg_type, zone_number
nr_mob_template (82): id, name, level, type, new, hp, range_move, speed, dart_type, image, frame, run, frame_boss
nr_npc_template (76): id, name, head, body, leg, menu
nr_part (2150): id, type, part, note
nr_effect (173): id, info
nr_effect_data (59): id, image, frame, run
nr_dart (64): id, n_update, va, xd_percent, tail, tail_border, xd1, xd2, head, head_border
nr_arrow (1): id, img
nr_image (2997): id, small_image
nr_image_by_name (122): id, filename, n_frame
nr_background_item (475): id, image, layer, dx, dy, tile_x, tile_y
nr_task (29): id, name, details, subnames, counts, npcs, maps, contents, reward_power, reward_potential, reward_gold, reward_gem, reward_gem_lock
nr_achievement (16): id, name, content, count, reward
nr_special_skill (23): id, info, icon, min, max, planet
nr_collection_book (17): id, name, info, icon, rank, max_amount, type, template_id, head, body, leg, bag, options, aura
nr_clan_image (114): id, name, images, gold, gem, is_sale
nr_drop_rate (1): id, mob_rate, boss_rate, tilephoi_mob, tilephoi_boss, pet_final_4s, pet_final_5s, pet_final_6s, pet_final_7s, pet_final_8s, pet_divine, pet_destroy, dropratefish1, dropratefish2, dropratefish3, dropratefish4
nr_security (1): id, versionPC, modPC
nr_isvaliddll (1): id, nameDll
```

### A.1.2. Cửa hàng (nr_shop_* / nr_salon / nr_baisu)

```text
nr_shop_equipment (168): id, item_id, buy_gold, buy_gem, options, new, expired, preview, tab
nr_shop_uron (189): id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab
nr_shop_santa (14): id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab
nr_shop_amulet (10): id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab
nr_shop_bulma (1): id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab
nr_shop_clan (0): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_tv (16): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_ltn (10): id, item_id, buy_gold, buy_gem, new, options, preview, tab, expired
nr_shop_food_pudding (3): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_food_mily (3): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_food_xucxich (3): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_food_kemdau (3): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_food_sushi (1): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_bunma_tet (42): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_whis (10): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_itemdetu (1): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_huy_diet (13): id, item_id, new, icon_special, buy_special, options, expired, tab, preview
nr_shop_lytieunuong (14): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_linhthu (5): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_popo (3): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_shop_thientu (3): id, item_id, icon_special, buy_special, options, expired, new, preview, tab
nr_salon (9): id, item_id, buy_gold, buy_gem, options, expired, new, preview, tab
nr_baisu (0): id, player1, player2
```

### A.1.3. Tài khoản, nhân vật, bang hội, xã hội, thống kê

```text
nr_user (15): id, username, password, status, gold_bar, coin, lock_gold, lock_time, activated, role, create_time, ip, domain
nr_player (3): id, user_id, server_id, name, gender, class_id, head, task, gold, gem, gem_lock, item_bag, item_body, item_box, box_crack_ball, map, skill, info, clan, shortcut, magic_tree, number_cell_bag, number_cell_box, friend, enemy, ship, fusion, porata, item_time, amulet, achievement, studying, time_played, type_trainning, online, time_at_split_fusion, head2, body, leg, collection_book, count_number_of_specialskill_changes, special_skill, total_gold_bar, reset_time, login_time, logout_time, create_time, base_name, dataDHVT23, thoivang, drop_item, point_bo_mong, count_nhiem_vu_bo_mong, last_reset_nv_bo_mong, last_coin_value, count_task_completed_today
nr_clan (0): id, name, abbreviation, leader_id, leader_name, slogan, image_id, level, clan_point, power_point, max_member, item_box, create_time
nr_clan_member (0): id, clan_id, player_id, name, role, head, body, leg, power_point, donate, receive_donate, clan_point, current_point, clan_reward, join_time
nr_history_trade (0): id, item_bag_1_after, item_bag_1_before, item_bag_2_after, item_bag_2_before, item_trade_1, item_trade_2, player_name_1, player_name_2, create_time
nr_infoclient (37): id, player_id, infoClient, created_at, isConfirm, lastConfirm, player_name, ipLogin, countPing
nr_whis (1): id, player_id, current_level, create_date
nr_whis_reward (0): id, player_id, point, reward, create_date, modify_date
nr_goldbar_paid_daily (0): id, user_id, user_name, current_goldbar_paid, goldbar_paid, create_date
nr_statistic (795): id, ccu, create_date
nr_statistic_server (3): id, player_id, player_name, gold_bar, gold_bar_spent_today, ao_than_linh, quan_than_linh, gang_than_linh, giay_than_linh, nhan_than_linh, item_cap2, nr_1s, nr_2s, nr_3s, has_set_thien_menh, create_date
history_receive_goldbar (1): id, username, player, gold_before, gold_after, number_gold, create_date, note
comments (0): id, post_id, user_id, content, created_at
posts (1): id, title, content, category, author_id, created_at, updated_at
```

### A.1.4. Sự kiện, minigame, top, Bò Mộng

```text
nr_event_capsule83 (0): id, player_name, point, reward, create_date, modify_date
nr_event_checkin (25391): id, player_id, checkin_date, rewarded, is_rewarded
nr_event_duongtang (0): id, player_name, point, reward, create_date, modify_date
nr_event_exchange (0): id, player_name, point, reward, create_date, modify_date
nr_event_hoahong83 (0): id, player_name, point, reward, create_date, modify_date
nr_event_hopquabac (0): id, player_name, point, reward, create_date, modify_date
nr_event_hopquavang (0): id, player_name, point, reward, create_date, modify_date
nr_event_khobau (0): id, player_name, point, reward, create_date, modify_date
nr_event_noel (0): id, player_name, point, create_date, modify_date, reward
nr_event_open (0): id, player_name, point, reward, create_date, modify_date
nr_event_tet (6): id, player_id, point, create_date, modify_date
nr_event_vqtd (2): id, player_name, point, create_date, modify_date, reward
nr_lucky_wheel (35): id, name, type, item_id, quantity, rate, expire
nr_consignment_shop (0): id, seller_id, status, item_id, quantity, options, price, buyer_id, buy_time, receive_time, create_time
nr_gift_code (10): id, server_id, code, is_activated, gold, diamond, diamond_lock, items, expires_at, created_at
nr_gift_code_history (0): id, player_id, gift_code_id, created_at
nr_mabu_egg (2): id, player_id, last_time_create, time_done
nr_disciple (0): id, name, item_body, skill, info, planet, status, skill_opened, type, bonus
nr_bo_mong_boss_config (14): id, do_kho, boss_class_name, active, created_at
nr_bo_mong_config (10): id, config_key, config_value, description, updated_at
nr_bo_mong_history (0): id, player_id, diem_su_dung, item_id, quantity, created_at
nr_bo_mong_moc_diem (0): id, diem_can_thiet, item_id_1, item_id_2, item_id_3, item_id_4, quantity_1, quantity_2, quantity_3, quantity_4, active, sort_order, created_at, updated_at
nr_bo_mong_nhiem_vu (0): id, player_id, loai_nv, do_kho, yeu_cau, tien_do, diem_thuong, trang_thai, created_at
nr_bo_mong_nhiem_vu_config (21): id, loai_nv, do_kho, yeu_cau_min, yeu_cau_max, diem_min, diem_max, active, created_at, updated_at
nr_rewardtop (0): id, player_name, item, isReward, infoTop
nr_items_cms (0): id, pId, itemid, quantity, status
nr_super_rank (0): id, player_id, rank, info, data
nr_top_boss (0): id, player_name, point, reward, create_date, modify_date
nr_top_dhvt_sieu_hang_1 (0): id, player_id, top, is_reward, create_date, modify_date
nr_top_nap (0): id, player_name, point, reward, create_date, modify_date
nr_top_nrsd (0): id, player_name, point, reward, create_date, modify_date
nr_top_power (0): id, player_name, point, reward, create_date, modify_date
nr_top_superrank (0): id, player_id, rank, create_time, reward, create_date
```

## A.2. Kiểu dữ liệu, ràng buộc, mặc định

### A.2.1. Cấu hình, dữ liệu tĩnh (world / item / skill / map / effect)

**`nr_others`** — 5 dòng, AUTO_INCREMENT=11, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  key VARCHAR(100) NOT NULL
  value TEXT
```

**`nr_game_info`** — 1 dòng, AUTO_INCREMENT=2, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  title TEXT NOT NULL
  content TEXT NOT NULL
```

**`nr_caption`** — 63 dòng, AUTO_INCREMENT=64, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  name VARCHAR(100) NOT NULL
  planet INT NOT NULL
```

**`nr_power`** — 22 dòng, AUTO_INCREMENT=23, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  power BIGINT NOT NULL
```

**`nr_item`** — 1541 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(100) NOT NULL
  type INT NOT NULL
  gender INT NOT NULL
  description VARCHAR(500) NOT NULL
  level INT NOT NULL
  require INT NOT NULL
  resale_price INT NOT NULL DEFAULT -1
  icon INT NOT NULL
  part INT NOT NULL
  is_up_to_up INT NOT NULL
  head INT NOT NULL DEFAULT -1
  body INT NOT NULL DEFAULT -1
  leg INT NOT NULL DEFAULT -1
  options LONGTEXT
  mount_id INT NOT NULL DEFAULT -1
  lock TINYINT(1) NOT NULL DEFAULT 0
```

**`nr_item_option_template`** — 248 dòng, PK=(id)

```text
  id INT NOT NULL PK
  type INT NOT NULL
  name VARCHAR(200) NOT NULL
```

**`nr_skill`** — 29 dòng, AUTO_INCREMENT=30, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  skill_id INT NOT NULL
  class INT NOT NULL
  name VARCHAR(100) NOT NULL
  description VARCHAR(500) NOT NULL
  max_point INT NOT NULL
  mana_use_type INT NOT NULL
  type INT NOT NULL
  icon INT NOT NULL
  info VARCHAR(500) NOT NULL
  skills LONGTEXT NOT NULL
```

**`nr_skill_option_template`** — 63 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(100) NOT NULL
```

**`nr_skill_paint`** — 157 dòng, AUTO_INCREMENT=158, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  skill_id INT NOT NULL
  on_mob INT NOT NULL
  num_eff INT NOT NULL
  skill_stand LONGTEXT NOT NULL
  skill_fly LONGTEXT NOT NULL
```

**`nr_skill_disciple`** — 4 dòng, AUTO_INCREMENT=5, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  name VARCHAR(100) NOT NULL
  power_require BIGINT NOT NULL
  skills LONGTEXT NOT NULL
```

**`nr_map`** — 185 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(500) NOT NULL
  planet INT NOT NULL DEFAULT 0
  tile_id INT NOT NULL DEFAULT 0
  bg_id INT NOT NULL DEFAULT 0
  type INT NOT NULL DEFAULT 0
  waypoint LONGTEXT
  mob LONGTEXT
  npc LONGTEXT
  position_bg_item LONGTEXT
  effect LONGTEXT
  effect_event LONGTEXT
  bg_type INT NOT NULL DEFAULT 0
  zone_number INT NOT NULL DEFAULT 15
```

**`nr_mob_template`** — 82 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(100) NOT NULL
  level INT NOT NULL DEFAULT 1
  type INT NOT NULL
  new INT NOT NULL
  hp INT NOT NULL
  range_move INT NOT NULL
  speed INT NOT NULL
  dart_type INT NOT NULL
  image LONGTEXT
  frame LONGTEXT
  run LONGTEXT
  frame_boss LONGTEXT
```

**`nr_npc_template`** — 76 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(100) NOT NULL
  head INT NOT NULL
  body INT NOT NULL
  leg INT NOT NULL
  menu VARCHAR(500) DEFAULT NULL
```

**`nr_part`** — 2150 dòng, PK=(id)

```text
  id INT NOT NULL PK
  type INT NOT NULL
  part LONGTEXT NOT NULL
  note TEXT NOT NULL
```

**`nr_effect`** — 173 dòng, PK=(id)

```text
  id INT NOT NULL PK
  info LONGTEXT NOT NULL
```

**`nr_effect_data`** — 59 dòng, PK=(id)

```text
  id INT NOT NULL PK
  image LONGTEXT
  frame LONGTEXT
  run LONGTEXT
```

**`nr_dart`** — 64 dòng, PK=(id)

```text
  id INT NOT NULL PK
  n_update INT NOT NULL
  va INT NOT NULL
  xd_percent INT NOT NULL
  tail LONGTEXT NOT NULL
  tail_border LONGTEXT NOT NULL
  xd1 LONGTEXT NOT NULL
  xd2 LONGTEXT NOT NULL
  head LONGTEXT NOT NULL
  head_border LONGTEXT NOT NULL
```

**`nr_arrow`** — 1 dòng, PK=(id)

```text
  id INT NOT NULL PK
  img LONGTEXT NOT NULL
```

**`nr_image`** — 2997 dòng, PK=(id)

```text
  id INT NOT NULL PK
  small_image LONGTEXT NOT NULL
```

**`nr_image_by_name`** — 122 dòng, AUTO_INCREMENT=124, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  filename TEXT NOT NULL
  n_frame INT NOT NULL
```

**`nr_background_item`** — 475 dòng, PK=(id)

```text
  id INT NOT NULL PK
  image INT NOT NULL
  layer INT NOT NULL
  dx INT NOT NULL
  dy INT NOT NULL
  tile_x TEXT
  tile_y TEXT
```

**`nr_task`** — 29 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name TEXT NOT NULL
  details TEXT NOT NULL
  subnames LONGTEXT NOT NULL
  counts LONGTEXT NOT NULL
  npcs LONGTEXT NOT NULL
  maps LONGTEXT NOT NULL
  contents LONGTEXT NOT NULL
  reward_power BIGINT NOT NULL DEFAULT 0
  reward_potential INT NOT NULL DEFAULT 0
  reward_gold INT NOT NULL DEFAULT 0
  reward_gem INT NOT NULL DEFAULT 0
  reward_gem_lock INT NOT NULL DEFAULT 0
```

**`nr_achievement`** — 16 dòng, AUTO_INCREMENT=17, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  name TEXT NOT NULL
  content TEXT NOT NULL
  count INT NOT NULL DEFAULT 0
  reward INT NOT NULL
```

**`nr_special_skill`** — 23 dòng, AUTO_INCREMENT=32, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  info TEXT NOT NULL
  icon INT NOT NULL
  min INT NOT NULL
  max INT NOT NULL
  planet INT NOT NULL
```

**`nr_collection_book`** — 17 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name TEXT NOT NULL
  info TEXT NOT NULL
  icon INT NOT NULL
  rank INT NOT NULL
  max_amount INT NOT NULL
  type INT NOT NULL
  template_id INT NOT NULL
  head INT NOT NULL
  body INT NOT NULL
  leg INT NOT NULL
  bag INT NOT NULL
  options TEXT NOT NULL
  aura INT NOT NULL DEFAULT -1
```

**`nr_clan_image`** — 114 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(30) NOT NULL
  images TEXT
  gold INT NOT NULL DEFAULT 0
  gem INT NOT NULL DEFAULT 0
  is_sale INT NOT NULL DEFAULT 0
```

**`nr_drop_rate`** — 1 dòng, PK=(id)

```text
  id INT NOT NULL PK
  mob_rate INT DEFAULT 100
  boss_rate INT DEFAULT 100
  tilephoi_mob INT DEFAULT NULL
  tilephoi_boss INT DEFAULT NULL
  pet_final_4s INT DEFAULT 2000
  pet_final_5s INT DEFAULT 5000
  pet_final_6s INT DEFAULT 10000
  pet_final_7s INT DEFAULT 30000
  pet_final_8s INT DEFAULT 50000
  pet_divine INT DEFAULT 50000
  pet_destroy INT DEFAULT 50000
  dropratefish1 TEXT
  dropratefish2 TEXT
  dropratefish3 TEXT
  dropratefish4 TEXT
```

**`nr_security`** — 1 dòng, AUTO_INCREMENT=2, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  versionPC VARCHAR(255) DEFAULT NULL
  modPC BIGINT DEFAULT NULL
```

**`nr_isvaliddll`** — 1 dòng, AUTO_INCREMENT=2, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  nameDll VARCHAR(255) DEFAULT NULL
```

### A.2.2. Cửa hàng (nr_shop_* / nr_salon / nr_baisu)

**`nr_shop_equipment`** — 168 dòng, AUTO_INCREMENT=169, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  buy_gold INT NOT NULL
  buy_gem INT NOT NULL
  options TEXT
  new INT NOT NULL
  expired INT NOT NULL DEFAULT -1
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_uron`** — 189 dòng, AUTO_INCREMENT=200, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  buy_gold INT NOT NULL
  buy_gem INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_santa`** — 14 dòng, AUTO_INCREMENT=115, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  buy_gold INT NOT NULL
  buy_gem INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_amulet`** — 10 dòng, AUTO_INCREMENT=12, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  buy_gold INT NOT NULL
  buy_gem INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_bulma`** — 1 dòng, AUTO_INCREMENT=3, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  buy_gold INT NOT NULL
  buy_gem INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_clan`** — 0 dòng, AUTO_INCREMENT=2, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_tv`** — 16 dòng, AUTO_INCREMENT=33, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_ltn`** — 10 dòng, AUTO_INCREMENT=14, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT DEFAULT NULL
  buy_gold INT DEFAULT NULL
  buy_gem INT DEFAULT NULL
  new INT DEFAULT NULL
  options TEXT
  preview INT DEFAULT NULL
  tab INT DEFAULT NULL
  expired INT DEFAULT NULL
```

**`nr_shop_food_pudding`** — 3 dòng, AUTO_INCREMENT=14, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_food_mily`** — 3 dòng, AUTO_INCREMENT=14, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_food_xucxich`** — 3 dòng, AUTO_INCREMENT=14, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_food_kemdau`** — 3 dòng, AUTO_INCREMENT=14, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_food_sushi`** — 1 dòng, AUTO_INCREMENT=14, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_bunma_tet`** — 42 dòng, PK=(id)

```text
  id INT NOT NULL PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_whis`** — 10 dòng, PK=(id)

```text
  id INT NOT NULL PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_itemdetu`** — 1 dòng, PK=(id)

```text
  id INT NOT NULL PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_huy_diet`** — 13 dòng, AUTO_INCREMENT=1003, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  new TINYINT DEFAULT 0
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT NOT NULL
  expired INT NOT NULL DEFAULT -1
  tab INT NOT NULL
  preview INT DEFAULT 0
```

**`nr_shop_lytieunuong`** — 14 dòng, PK=(id)

```text
  id INT NOT NULL PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_shop_linhthu`** — 5 dòng, AUTO_INCREMENT=36, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new TINYINT(1) NOT NULL DEFAULT 0
  preview TINYINT(1) NOT NULL DEFAULT 0
  tab INT NOT NULL
```

**`nr_shop_popo`** — 3 dòng, AUTO_INCREMENT=35, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new TINYINT(1) NOT NULL DEFAULT 0
  preview TINYINT(1) NOT NULL DEFAULT 0
  tab INT NOT NULL
```

**`nr_shop_thientu`** — 3 dòng, PK=(id)

```text
  id INT NOT NULL PK
  item_id INT NOT NULL
  icon_special INT NOT NULL
  buy_special INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_salon`** — 9 dòng, AUTO_INCREMENT=10, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_id INT NOT NULL
  buy_gold INT NOT NULL
  buy_gem INT NOT NULL
  options TEXT
  expired INT NOT NULL DEFAULT -1
  new INT NOT NULL
  preview INT NOT NULL
  tab INT NOT NULL
```

**`nr_baisu`** — 0 dòng, AUTO_INCREMENT=26, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player1 INT DEFAULT NULL
  player2 INT DEFAULT NULL
```

### A.2.3. Tài khoản, nhân vật, bang hội, xã hội, thống kê

**`nr_user`** — 15 dòng, AUTO_INCREMENT=23703, PK=(id)

```text
  id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT PK
  username VARCHAR(255) NOT NULL
  password VARCHAR(255) NOT NULL
  status TINYINT NOT NULL DEFAULT 0
  gold_bar INT DEFAULT 0
  coin INT DEFAULT 0
  lock_gold TIMESTAMP DEFAULT NULL
  lock_time TIMESTAMP DEFAULT NULL
  activated INT NOT NULL DEFAULT 0
  role INT NOT NULL DEFAULT 0
  create_time TIMESTAMP NOT NULL DEFAULT current_timestamp
  ip VARCHAR(255) DEFAULT 'none'
  domain VARCHAR(255) DEFAULT 'none'
```

**`nr_player`** — 3 dòng, AUTO_INCREMENT=28541, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  user_id INT NOT NULL
  server_id BIGINT UNSIGNED NOT NULL
  name VARCHAR(20) NOT NULL
  gender INT NOT NULL
  class_id INT NOT NULL
  head INT NOT NULL
  task LONGTEXT
  gold BIGINT NOT NULL DEFAULT 0
  gem INT NOT NULL DEFAULT 0
  gem_lock INT NOT NULL DEFAULT 0
  item_bag LONGTEXT NOT NULL
  item_body LONGTEXT NOT NULL
  item_box LONGTEXT NOT NULL
  box_crack_ball LONGTEXT NOT NULL
  map VARCHAR(100) NOT NULL
  skill LONGTEXT NOT NULL
  info LONGTEXT NOT NULL
  clan INT NOT NULL DEFAULT -1
  shortcut LONGTEXT NOT NULL
  magic_tree LONGTEXT NOT NULL
  number_cell_bag INT NOT NULL DEFAULT 20
  number_cell_box INT NOT NULL DEFAULT 20
  friend LONGTEXT NOT NULL
  enemy LONGTEXT NOT NULL
  ship INT NOT NULL DEFAULT 0
  fusion INT NOT NULL DEFAULT 1
  porata INT NOT NULL DEFAULT 0
  item_time LONGTEXT NOT NULL
  amulet LONGTEXT NOT NULL
  achievement LONGTEXT NOT NULL
  studying LONGTEXT
  time_played INT NOT NULL DEFAULT 0
  type_trainning TINYINT NOT NULL DEFAULT 0
  online TINYINT NOT NULL DEFAULT 0
  time_at_split_fusion BIGINT NOT NULL DEFAULT 0
  head2 INT NOT NULL DEFAULT -1
  body INT NOT NULL DEFAULT -1
  leg INT NOT NULL DEFAULT -1
  collection_book LONGTEXT NOT NULL
  count_number_of_specialskill_changes INT NOT NULL DEFAULT 0
  special_skill TEXT
  total_gold_bar INT DEFAULT 0
  reset_time TIMESTAMP NOT NULL DEFAULT current_timestamp
  login_time TIMESTAMP DEFAULT NULL
  logout_time TIMESTAMP DEFAULT NULL
  create_time TIMESTAMP NOT NULL DEFAULT current_timestamp
  base_name VARCHAR(45) DEFAULT NULL
  dataDHVT23 TEXT NOT NULL
  thoivang INT NOT NULL DEFAULT 0
  drop_item LONGTEXT NOT NULL
  point_bo_mong INT DEFAULT 0
  count_nhiem_vu_bo_mong INT DEFAULT 0
  last_reset_nv_bo_mong BIGINT DEFAULT 0
  last_coin_value INT DEFAULT 0
  count_task_completed_today INT DEFAULT 0
```

**`nr_clan`** — 0 dòng, AUTO_INCREMENT=43304, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  name VARCHAR(30) NOT NULL
  abbreviation VARCHAR(10) NOT NULL
  leader_id INT NOT NULL
  leader_name VARCHAR(30) NOT NULL
  slogan VARCHAR(255) NOT NULL
  image_id INT NOT NULL
  level INT NOT NULL
  clan_point INT NOT NULL
  power_point BIGINT NOT NULL
  max_member INT NOT NULL
  item_box TEXT NOT NULL
  create_time TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_clan_member`** — 0 dòng, AUTO_INCREMENT=70720, PK=(id)

```text
  id BIGINT NOT NULL AUTO_INCREMENT PK
  clan_id INT NOT NULL
  player_id INT NOT NULL
  name VARCHAR(30) NOT NULL
  role INT NOT NULL
  head INT NOT NULL
  body INT NOT NULL
  leg INT NOT NULL
  power_point BIGINT NOT NULL
  donate INT NOT NULL
  receive_donate INT NOT NULL
  clan_point INT NOT NULL
  current_point INT NOT NULL
  clan_reward TEXT NOT NULL
  join_time TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_history_trade`** — 0 dòng, AUTO_INCREMENT=743, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  item_bag_1_after LONGTEXT
  item_bag_1_before LONGTEXT
  item_bag_2_after LONGTEXT
  item_bag_2_before LONGTEXT
  item_trade_1 LONGTEXT
  item_trade_2 LONGTEXT
  player_name_1 VARCHAR(45) DEFAULT NULL
  player_name_2 VARCHAR(45) DEFAULT NULL
  create_time TIMESTAMP DEFAULT current_timestamp
```

**`nr_infoclient`** — 37 dòng, AUTO_INCREMENT=38734, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT DEFAULT NULL
  infoClient VARCHAR(255) DEFAULT NULL
  created_at TIMESTAMP DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP
  isConfirm TINYINT DEFAULT NULL
  lastConfirm BIGINT DEFAULT NULL
  player_name VARCHAR(255) DEFAULT NULL
  ipLogin VARCHAR(255) DEFAULT NULL
  countPing INT DEFAULT NULL
```

**`nr_whis`** — 1 dòng, AUTO_INCREMENT=223, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  current_level INT NOT NULL
  create_date DATE NOT NULL
```

**`nr_whis_reward`** — 0 dòng, AUTO_INCREMENT=853, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  point INT NOT NULL
  reward INT NOT NULL
  create_date TIMESTAMP NOT NULL DEFAULT current_timestamp
  modify_date TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_goldbar_paid_daily`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  user_id INT NOT NULL
  user_name TEXT NOT NULL
  current_goldbar_paid INT NOT NULL
  goldbar_paid INT NOT NULL
  create_date TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_statistic`** — 795 dòng, AUTO_INCREMENT=91079, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  ccu INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
```

**`nr_statistic_server`** — 3 dòng, AUTO_INCREMENT=38, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT DEFAULT NULL
  player_name VARCHAR(45) DEFAULT NULL
  gold_bar INT DEFAULT 0
  gold_bar_spent_today INT DEFAULT 0
  ao_than_linh INT DEFAULT 0
  quan_than_linh INT DEFAULT 0
  gang_than_linh INT DEFAULT 0
  giay_than_linh INT DEFAULT 0
  nhan_than_linh INT DEFAULT 0
  item_cap2 INT DEFAULT 0
  nr_1s INT DEFAULT 0
  nr_2s INT DEFAULT 0
  nr_3s INT DEFAULT 0
  has_set_thien_menh TINYINT(1) DEFAULT 0
  create_date DATETIME DEFAULT current_timestamp
```

**`history_receive_goldbar`** — 1 dòng, AUTO_INCREMENT=468, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  username VARCHAR(255) DEFAULT NULL
  player VARCHAR(100) NOT NULL
  gold_before INT NOT NULL
  gold_after INT NOT NULL
  number_gold INT NOT NULL
  create_date TIMESTAMP DEFAULT current_timestamp
  note VARCHAR(500) DEFAULT NULL
```

**`comments`** — 0 dòng, AUTO_INCREMENT=5, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  post_id INT NOT NULL
  user_id INT NOT NULL
  content TEXT NOT NULL
  created_at DATETIME NOT NULL
```

**`posts`** — 1 dòng, AUTO_INCREMENT=12, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  title VARCHAR(255) NOT NULL
  content TEXT NOT NULL
  category VARCHAR(50) DEFAULT 'Thông Báo'
  author_id INT NOT NULL
  created_at DATETIME NOT NULL
  updated_at DATETIME DEFAULT NULL
```

### A.2.4. Sự kiện, minigame, top, Bò Mộng

**`nr_event_capsule83`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT UNSIGNED NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(45) DEFAULT NULL
  point INT DEFAULT NULL
  reward INT DEFAULT 0
  create_date TIMESTAMP DEFAULT current_timestamp
  modify_date TIMESTAMP DEFAULT current_timestamp
```

**`nr_event_checkin`** — 25391 dòng, AUTO_INCREMENT=33902, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id VARCHAR(255) DEFAULT NULL
  checkin_date DATETIME DEFAULT NULL
  rewarded TINYINT DEFAULT NULL
  is_rewarded INT DEFAULT 0
```

**`nr_event_duongtang`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(100) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
  modify_date DATETIME DEFAULT NULL
```

**`nr_event_exchange`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(100) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
  modify_date DATETIME DEFAULT NULL
```

**`nr_event_hoahong83`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT UNSIGNED NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(45) DEFAULT NULL
  point INT DEFAULT NULL
  reward INT DEFAULT 0
  create_date TIMESTAMP DEFAULT current_timestamp
  modify_date TIMESTAMP DEFAULT current_timestamp
```

**`nr_event_hopquabac`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(45) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date TIMESTAMP DEFAULT current_timestamp
  modify_date TIMESTAMP DEFAULT current_timestamp
```

**`nr_event_hopquavang`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(45) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date TIMESTAMP DEFAULT current_timestamp
  modify_date TIMESTAMP DEFAULT current_timestamp
```

**`nr_event_khobau`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(45) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date TIMESTAMP DEFAULT current_timestamp
  modify_date TIMESTAMP DEFAULT current_timestamp
```

**`nr_event_noel`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(100) DEFAULT NULL
  point INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
  modify_date DATETIME DEFAULT NULL
  reward INT DEFAULT 0
```

**`nr_event_open`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(100) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
  modify_date DATETIME DEFAULT NULL
```

**`nr_event_tet`** — 6 dòng, AUTO_INCREMENT=11, PK=(id)

```text
  id INT UNSIGNED NOT NULL AUTO_INCREMENT PK
  player_id INT DEFAULT NULL
  point TEXT
  create_date TIMESTAMP DEFAULT current_timestamp
  modify_date TIMESTAMP DEFAULT current_timestamp
```

**`nr_event_vqtd`** — 2 dòng, AUTO_INCREMENT=3, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(100) DEFAULT NULL
  point INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
  modify_date DATETIME DEFAULT NULL
  reward INT DEFAULT 0
```

**`nr_lucky_wheel`** — 35 dòng, AUTO_INCREMENT=274, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  name TEXT NOT NULL
  type INT NOT NULL
  item_id INT NOT NULL
  quantity INT NOT NULL
  rate DOUBLE NOT NULL
  expire INT NOT NULL DEFAULT -1
```

**`nr_consignment_shop`** — 0 dòng, AUTO_INCREMENT=9415, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  seller_id INT NOT NULL
  status VARCHAR(255) NOT NULL
  item_id INT NOT NULL
  quantity INT NOT NULL
  options LONGTEXT NOT NULL
  price INT NOT NULL
  buyer_id INT NOT NULL DEFAULT -1
  buy_time TIMESTAMP DEFAULT NULL
  receive_time TIMESTAMP DEFAULT NULL
  create_time TIMESTAMP DEFAULT NULL
```

**`nr_gift_code`** — 10 dòng, AUTO_INCREMENT=188, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  server_id INT NOT NULL
  code VARCHAR(255) NOT NULL
  is_activated INT DEFAULT 0
  gold BIGINT NOT NULL DEFAULT 0
  diamond INT NOT NULL DEFAULT 0
  diamond_lock INT NOT NULL
  items LONGTEXT NOT NULL
  expires_at TIMESTAMP NOT NULL DEFAULT current_timestamp
  created_at TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_gift_code_history`** — 0 dòng, AUTO_INCREMENT=5366, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT DEFAULT NULL
  gift_code_id INT DEFAULT NULL
  created_at TIMESTAMP DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP
```

**`nr_mabu_egg`** — 2 dòng, AUTO_INCREMENT=11, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT DEFAULT NULL
  last_time_create BIGINT DEFAULT NULL
  time_done BIGINT DEFAULT NULL
```

**`nr_disciple`** — 0 dòng, PK=(id)

```text
  id INT NOT NULL PK
  name VARCHAR(30) NOT NULL
  item_body LONGTEXT NOT NULL
  skill LONGTEXT NOT NULL
  info LONGTEXT NOT NULL
  planet INT NOT NULL
  status INT NOT NULL
  skill_opened INT NOT NULL
  type INT NOT NULL
  bonus INT NOT NULL
```

**`nr_bo_mong_boss_config`** — 14 dòng, AUTO_INCREMENT=15, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  do_kho TINYINT NOT NULL
  boss_class_name VARCHAR(100) NOT NULL
  active TINYINT DEFAULT 1
  created_at TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_bo_mong_config`** — 10 dòng, AUTO_INCREMENT=11, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  config_key VARCHAR(50) NOT NULL
  config_value VARCHAR(255) NOT NULL
  description TEXT
  updated_at TIMESTAMP NOT NULL DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP
```

**`nr_bo_mong_history`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  diem_su_dung INT NOT NULL
  item_id INT NOT NULL
  quantity INT NOT NULL
  created_at BIGINT NOT NULL
```

**`nr_bo_mong_moc_diem`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  diem_can_thiet INT NOT NULL
  item_id_1 INT NOT NULL
  item_id_2 INT NOT NULL
  item_id_3 INT NOT NULL
  item_id_4 INT NOT NULL
  quantity_1 INT DEFAULT 1
  quantity_2 INT DEFAULT 1
  quantity_3 INT DEFAULT 1
  quantity_4 INT DEFAULT 1
  active TINYINT DEFAULT 1
  sort_order INT DEFAULT 0
  created_at TIMESTAMP NOT NULL DEFAULT current_timestamp
  updated_at TIMESTAMP NOT NULL DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP
```

**`nr_bo_mong_nhiem_vu`** — 0 dòng, AUTO_INCREMENT=5471, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  loai_nv TINYINT NOT NULL
  do_kho TINYINT NOT NULL
  yeu_cau INT NOT NULL
  tien_do INT DEFAULT 0
  diem_thuong INT NOT NULL DEFAULT 0
  trang_thai TINYINT DEFAULT 0
  created_at BIGINT NOT NULL
```

**`nr_bo_mong_nhiem_vu_config`** — 21 dòng, AUTO_INCREMENT=22, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  loai_nv TINYINT NOT NULL
  do_kho TINYINT NOT NULL
  yeu_cau_min INT NOT NULL
  yeu_cau_max INT NOT NULL
  diem_min INT NOT NULL
  diem_max INT NOT NULL
  active TINYINT DEFAULT 1
  created_at TIMESTAMP NOT NULL DEFAULT current_timestamp
  updated_at TIMESTAMP NOT NULL DEFAULT current_timestamp ON UPDATE CURRENT_TIMESTAMP
```

**`nr_rewardtop`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name TEXT NOT NULL
  item MEDIUMTEXT NOT NULL
  isReward TINYINT NOT NULL
  infoTop TEXT NOT NULL
```

**`nr_items_cms`** — 0 dòng, AUTO_INCREMENT=28949, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  pId INT NOT NULL
  itemid INT NOT NULL
  quantity INT NOT NULL
  status TINYINT(1) NOT NULL DEFAULT 1
```

**`nr_super_rank`** — 0 dòng, AUTO_INCREMENT=5187, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  rank INT NOT NULL
  info TEXT NOT NULL
  data TEXT
```

**`nr_top_boss`** — 0 dòng, AUTO_INCREMENT=1467, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name VARCHAR(100) DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT NULL
  modify_date DATETIME DEFAULT NULL
```

**`nr_top_dhvt_sieu_hang_1`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  top INT NOT NULL
  is_reward INT NOT NULL
  create_date TIMESTAMP NOT NULL DEFAULT current_timestamp
  modify_date TIMESTAMP NOT NULL DEFAULT current_timestamp
```

**`nr_top_nap`** — 0 dòng, AUTO_INCREMENT=101, PK=(id)

```text
  id INT UNSIGNED NOT NULL AUTO_INCREMENT PK
  player_name INT DEFAULT NULL
  point INT DEFAULT NULL
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT current_timestamp
  modify_date DATETIME DEFAULT current_timestamp
```

**`nr_top_nrsd`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name INT DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT current_timestamp
  modify_date DATETIME DEFAULT current_timestamp
```

**`nr_top_power`** — 0 dòng, AUTO_INCREMENT=1, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_name INT DEFAULT NULL
  point INT DEFAULT 0
  reward INT DEFAULT 0
  create_date DATETIME DEFAULT current_timestamp
  modify_date DATETIME DEFAULT current_timestamp
```

**`nr_top_superrank`** — 0 dòng, AUTO_INCREMENT=2686, PK=(id)

```text
  id INT NOT NULL AUTO_INCREMENT PK
  player_id INT NOT NULL
  rank INT DEFAULT 0
  create_time BIGINT DEFAULT 0
  reward TINYINT DEFAULT 0
  create_date TIMESTAMP DEFAULT NULL
```

