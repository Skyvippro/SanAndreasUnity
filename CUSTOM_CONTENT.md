# Custom Vehicle & Custom Weapon

Hệ thống nội dung tự chế (xe + vũ khí) cho San Andreas Unity, viết thêm hoàn toàn bằng code C# mới,
không sửa vào các hệ thống gốc (Vehicle/Weapon của game). Xe và súng được dựng từ các khối nguyên thủy
(Cube/Cylinder) theo thông số trong asset định nghĩa, nên **không cần file model GTA gốc** cho phần custom.

## File đã thêm

| File | Vai trò |
|---|---|
| `Assets/Scripts/CustomContent/CustomVehicleDefinition.cs` | Asset định nghĩa xe: tốc độ tối đa, tăng tốc, phanh, kích thước thân/bánh, màu sắc, spoiler. Có hàm dựng xe từ khối nguyên thủy. |
| `Assets/Scripts/CustomContent/CustomVehicleController.cs` | Điều khiển xe arcade: ga/phanh/lùi, đánh lái theo tốc độ, bánh trước bẻ lái + quay bánh, phanh tay. |
| `Assets/Scripts/CustomContent/CustomWeaponDefinition.cs` | Asset định nghĩa vũ khí: sát thương, tốc độ bắn, tầm bắn, độ tán, băng đạn, nạp đạn, tự động/bán tự động, màu sắc. Có hàm dựng view-model gắn camera. |
| `Assets/Scripts/CustomContent/CustomWeapon.cs` | Bắn hitscan từ tâm camera, tia đạn, chớp nòng, giật súng, nạp đạn (R), gửi `TakeDamage` tới object trúng đạn. |
| `Assets/Scripts/CustomContent/CustomContentManager.cs` | Trình quản lý: phím tắt spawn xe, đổi xe đang lái, trang bị/cất vũ khí, camera đuổi theo xe, người chơi ngồi vào xe. Tự tạo trong scene nếu chưa có. |
| `Assets/Scripts/Editor/CustomContentEditor.cs` | Menu Editor tạo asset định nghĩa + gắn Manager vào scene. |

## Chạy thử trong Unity Editor

1. Mở project bằng Unity **2020.3.26f1** (đúng phiên bản ghi trong `ProjectSettings/ProjectVersion.txt`).
2. Mở scene `Assets/Scenes/Startup.unity` và bấm **Play**.
3. Game sẽ hỏi đường dẫn tới thư mục GTA San Andreas của bạn (cần bản GTA SA bạn sở hữu để nạp map/model gốc của game).
4. Khi đã vào được gameplay, dùng các phím:

| Phím | Tác dụng |
|---|---|
| `F1` | Spawn xe custom tiếp theo trước mặt camera và lái luôn |
| `W A S D` | Lái xe (S phanh khi đang tiến, lùi khi đã dừng) |
| `Space` | Phanh tay |
| `Tab` | Đổi sang xe custom khác đang có trong scene |
| `X` | Xuống xe (xe vẫn còn đó) |
| `F4` | Xoá xe đang lái |
| `G` | Trang bị vũ khí custom tiếp theo |
| `H` | Cất vũ khí |
| Chuột trái | Bắn |
| `R` | Nạp đạn |

Manager tự tạo sẵn 2 xe mẫu (Test Sportscar, Test Pickup) và 2 vũ khí mẫu (Test Rifle, Test MG) bằng code
để thử ngay, không cần tạo asset trước.

## Thêm xe mới

1. Menu: **SanAndreasUnity > Custom Content > Create Vehicle Definition**
   → tạo asset tại `Assets/CustomContent/VehicleDefinitions/`.
2. Chọn asset vừa tạo trong cửa sổ Project và chỉnh thông số:
   tốc độ tối đa (km/h), gia tốc, lực phanh, vận tốc lùi, tốc độ đánh lái,
   kích thước thân xe và bánh, màu thân/màu phụ/màu kính, bật spoiler cho xe thể thao.
3. Đưa asset vào danh sách lái thử: vào scene đặt sẵn một GameObject có component
   **CustomContentManager** (menu **SanAndreasUnity > Custom Content > Add Manager To Scene**),
   kéo các asset definition vào hai danh sách `Vehicle Definitions` / `Weapon Definitions` trong Inspector.
   (Nếu scene chưa có Manager đặt tay, lúc chạy game sẽ tự tạo một Manager dùng 2 xe + 2 vũ khí mẫu trong code.)

## Thêm vũ khí mới

1. Menu: **SanAndreasUnity > Custom Content > Create Weapon Definition**
   → asset tại `Assets/CustomContent/WeaponDefinitions/`.
2. Chỉnh: sát thương mỗi viên, phát/giây, tầm bắn, độ tán (độ), cỡ băng đạn, thời gian nạp lại,
   chế độ tự động hay bán tự động, màu thân súng / đường viền / tia đạn.
3. Gán asset vào danh sách `Weapon Definitions` của CustomContentManager như bước xe ở trên.

## Build APK / bản chạy

### Trên máy tính (Unity Editor)

1. Unity Hub → cài **2020.3.26f1** kèm module **Android Build Support**.
2. Mở project này, mở `Assets/Scenes/Startup.unity`.
3. **File > Build Settings > Android > Switch Platform > Build**.
   Lưu ý: lúc chạy bản build, game vẫn hỏi đường dẫn dữ liệu GTA SA của bạn (trên Android cần copy
   dữ liệu GTA SA sang máy đích theo hướng dẫn trên wiki của project gốc).

### Trên GitHub Actions (không cần máy tính mạnh)

File `.github/workflows/build-android-unity.yml` đã có sẵn (chạy tay bằng nút *Run workflow*).
Unity build trên CI cần license: đăng nhập Unity Hub trên máy cá nhân, kích hoạt một license,
xuất file `.ulf`, mã hoá base64 rồi thêm vào repo tại **Settings > Secrets and variables > Actions**
với tên `UNITY_LICENSE`. Sau đó chạy workflow và tải APK ở mục Artifacts của lượt chạy.

## Lệnh admin trong game (chat)

Mở khung chat trong game và gõ các lệnh sau (chỉ chạy với quyền server — người chơi chính/host và admin):

| Lệnh | Tác dụng |
|---|---|
| `/cveh` | Spawn xe custom tiếp theo trước mặt nhân vật và lái luôn (tối đa 3 xe custom mỗi người) |
| `/cveh <tên\|số thứ tự>` | Spawn đúng xe đó, ví dụ `/cveh 1` hoặc `/cveh Test Pickup` (tên viết đầy đủ cả khoảng trắng) |
| `/cvehlist` | Liệt kê các xe custom cùng số thứ tự của chúng |
| `/cdveh` | Xoá toàn bộ xe custom đã spawn |
| `/cgun` | Trang bị súng custom tiếp theo |
| `/cgun <tên\|số thứ tự>` | Trang bị đúng khẩu đó, ví dụ `/cgun 0` hoặc `/cgun Test MG` |
| `/cgunlist` | Liệt kê các súng custom cùng số thứ tự |

Các lệnh này đi qua hệ thống lệnh chat sẵn có của game (`Assets/Scripts/Commands/`),
nên cũng toggle bằng phím tắt như mục trên (`F1`/`G`...) khi cần thử nhanh trong Editor.
Lưu ý: xe/súng custom spawn bằng lệnh hiện là nội dung **cục bộ trên máy** (chưa đồng bộ qua mạng
cho nhiều người cùng thấy) — phần đồng bộ sẽ làm khi gắn vào hệ thống Vehicle/Weapon gốc.

## Model custom dạng .dff + .txd (RenderWare gốc)

Thư mục `Assets/CustomContent/Models/` chứa các model xe/súng xuất sang đúng định dạng của GTA San Andreas
(đọc được bởi parser RenderWareStream của chính project này):

| File | Nội dung |
|---|---|
| `sportscar.dff` / `sportscar.txd` | Xe thể thao thấp, cánh gió sau, đèn trước/sau (936 đỉnh, 408 tam giác) |
| `pickup.dff` / `pickup.txd` | Xe bán tải thùng hở (840 đỉnh, 372 tam giác) |
| `customrifle.dff` / `customrifle.txd` | Súng trường (384 đỉnh, 168 tam giác) |

Mỗi `.txd` chứa một texture atlas 256×256 (BGRA8, không nén) gồm các ô màu thân xe/kính/lốp/viền nòng…
trong khi `.dff` dùng chung một material theo từng ô màu đó. Muốn đổi màu xe chỉ cần sửa ô màu trong atlas
rồi xuất lại bằng `tools/export_custom_models.py` (chạy: `python3 tools/export_custom_models.py`,
script tự kiểm tra đọc lại file theo đúng cấu trúc parser của project rồi mới ghi file).

Để các model này xuất hiện trong game qua hệ thống gốc (spawn như xe GTA bình thường),
bước tiếp theo là đăng ký thêm dòng định nghĩa mới (`VehicleDef`/`WeaponDef` với model id riêng)
và đưa cặp file `.dff/.txd` vào dữ liệu mà importer của project đọc (theo quy trình trên wiki của upstream);
phần khung code spawn/lái/bắn ở trên đã có sẵn để nối vào khi đăng ký xong.

## Giới hạn hiện tại và hướng phát triển tiếp

- Xe custom đang lái theo kiểu arcade độc lập: chưa dùng hệ thống `Vehicle` gốc
  (chưa có vào/ra xe chuẩn theo Ped state, chưa đồng bộ mạng Mirror, chưa hệ thống hư hỏng).
  Bước tiếp hợp lý: đăng ký mỗi `CustomVehicleDefinition` thành một `VehicleDef` với model id riêng
  (model tự dựng xuất thành prefab/importer theo quy trình của project) để dùng chung
  `VehicleManager`, vật lý, đèn còi và đồng bộ mạng sẵn có.
- Vũ khí custom gắn theo kiểu view-model camera cho tiện thử nghiệm: chưa gắn theo xương tay nhân vật,
  chưa có animation cầm súng/nạp đạn, sát thương mới gửi thông điệp `TakeDamage`.
  Bước tiếp: tạo model id + dòng dữ liệu vũ khí mới trong hệ thống vũ khí gốc
  (`WeaponDef`/`WeaponsData`) và tái dùng `Weapon`/`WeaponsManager` hiện có.
- Chưa kiểm chứng bằng Unity Editor trên môi trường không có Unity (máy điện thoại Termux):
  code viết theo API đã đối chiếu trực tiếp trong source hiện có và chỉ dùng UnityEngine cơ bản.
  Lần đầu mở project, Unity sẽ import và biên dịch — nếu báo lỗi dòng nào, gửi log để sửa đúng dòng đó.
