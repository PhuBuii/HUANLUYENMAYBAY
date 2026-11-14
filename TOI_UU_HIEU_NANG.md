# Báo cáo tối ưu hiệu năng

Ngày: 2026-11-13. Unity 2022.3.62f1, Built-in Render Pipeline, IL2CPP (Standalone và WebGL), Linear, incremental GC bật.
**Chưa chạy được app lần nào** (máy chưa cài Unity 2022.3.62f1), nên mọi kết luận về thời gian khung hình là suy ra từ code và file, **cần Profiler trên máy mục tiêu xác nhận**. Con số về tam giác, texture, số draw call là đo trực tiếp từ 115 file `.glb`.

Bản sao lưu script và `QualitySettings.asset` trước khi sửa: thư mục `scratchpad\backup_2026-11-13` (nằm trong thư mục tạm của phiên làm việc này).

## 1. Điều đáng lo nhất: trọng lượng của mô hình

Đây là chỗ quyết định thời gian tải và bộ nhớ, lớn hơn mọi thứ trong script.

| Số đo (115 file .glb, 428 MB) | Giá trị |
|---|---|
| Tổng số tam giác | 9,17 triệu; trung vị 32 nghìn/mô hình |
| Mô hình > 150 nghìn tam giác | 25 (cao nhất 514 nghìn: DJI Inspire 3) |
| Số texture | 1.544 (755 PNG, 789 JPG), 127 MB đã mã hóa |
| Dung lượng nếu giữ RGBA32 không nén, chưa tính mipmap | 1.271 MB tổng; A-10 một mình 163 MB (170 texture 512²) |
| Mô hình nhiều draw call nhất | DJI Inspire 3: 345 mesh/5 vật liệu; DJI Air 3: 341/5; B-747: 179 |

Các điểm cần xác minh trong Editor (đang là nghi vấn mạnh, chưa chắc):

1. **Texture trong `.glb` có đang không được nén không?** Importer glTFast bật `GenerateMipMaps` và trong toàn bộ package chỉ có code *xuất* mới đụng đến `TextureFormat`; không thấy bước nén khi *nhập*. Nếu đúng thì A-10 tốn ~217 MB (kể cả mip) khi tải một câu, và mỗi bundle to gấp 3–4 lần cần thiết. Cách kiểm: mở Unity, chọn một texture con trong `a-10_thunderbolt_ii.glb`, xem Format ở Inspector (RGBA32 = chưa nén). Cách sửa nếu đúng: bước hậu xử lý nén texture con sang DXT/BC7 (Standalone) và DXT (WebGL) trước khi build Addressables. Đây là thay đổi lớn nhất về bộ nhớ và dung lượng tải, mức thay đổi: cấu trúc, cần bạn đồng ý.
2. **Trùng shader/vật liệu giữa 104 bundle** (đang Pack Separately). Chạy Addressables > Analyze > "Check Duplicate Bundle Dependencies" sau lần build đầu. Shader của glTFast ở Built-in là shader viết tay (`glTFPbrMetallicRoughness.shader` …) nên không cần Shader Graph.
3. **345 draw call cho một mô hình drone** là nhiều trên WebGL. Gộp mesh theo vật liệu khi nhập sẽ đưa về ~5. Chỉ đáng làm cho vài mô hình đầu bảng ở trên.
4. Mô hình > 300 nghìn tam giác (8 cái): giảm số mặt nếu thấy giật trên máy yếu.

## 2. Đã sửa (chắc chắn có lợi, không đổi hành vi)

| # | Sửa | Vì sao |
|---|---|---|
| 1 | `ProjectSettings/QualitySettings.asset`: mức chất lượng mặc định của Standalone từ 5 (Ultra) về 4 (Very High) | Ultra có `vSyncCount: 0` và không có `targetFrameRate` nào trong code, nên bản Windows chạy hết công suất GPU, nóng máy mà không đẹp hơn. Very High giữ MSAA 2x, bật vSync, giảm 4 cascade bóng xuống 2, bóng 150 m xuống 70 m. WebGL không đổi (đã dùng mức "WebGL Optimized"). |
| 2 | `AircraftGameplayController.cs` `UpdateTimerUI`: chỉ gán `txtTime.text` khi số giây đổi | Trước đây mỗi khung hình tạo một chuỗi mới (`int.ToString()`). Giờ 1 lần/giây. Lợi ích nhỏ, nhưng là hot path nên theo tiêu chuẩn zero-GC. |
| 3 | `AircraftButtonList.cs`: thêm `OnDestroy` gọi `DestroyCurrentStrong()` | Rời scene Cấu tạo máy bay mà không `ReleaseInstance`, Addressables vẫn giữ bundle của máy bay cuối cùng (hủy GameObject không giảm ref-count). Mỗi lần ghé thăm một máy bay khác thì rò thêm một bundle. Quiz/NhapTen đã làm đúng việc này trong `ReleasePrefetchedModel`, chỉ scene này thiếu. |
| 4 | `MenuController.cs`: gọi `Addressables.InitializeAsync()` ở `Start` | `AddressablePrewarm.cs` làm đúng việc này nhưng không gắn vào scene/prefab nào, nên catalog được khởi tạo muộn, ngay lúc bắt đầu câu đầu tiên. Hàm gọi nhiều lần vẫn an toàn. |

Chưa biên dịch được các thay đổi này (chưa có Editor). Chúng nhỏ và dùng API có sẵn, nhưng khi mở project hãy xem Console có lỗi biên dịch không.

## 3. Nên làm tiếp (cần Editor để kiểm hoặc cần quyết định)

| Ưu tiên | Việc | Mức thay đổi |
|---|---|---|
| Cao | Tải trước mô hình câu kế tiếp: lúc vào câu N gọi `Addressables.LoadAssetAsync` cho câu N+1, giữ handle, trả lại khi qua câu. `InstantiateAsync` trên asset đã nạp gần như tức thì. Đổi lại giữ 2 mô hình trong RAM (cần cân với A-10 ~200 MB nếu chưa nén texture). | Cấu trúc |
| Cao | Đồng hồ chỉ chạy khi mô hình đã hiện. Hiện `LoadQuestion` mở khóa ngay nên 45 giây trừ vào thời gian tải. Đây là lỗi đúng/sai điểm số hơn là hiệu năng, đã ghi trong `PLAN_CHINH_SUA.md` mục 1. | Nhỏ |
| Trung | Tắt HDR trên camera của cả 5 scene. `m_HDR: 1` ở mọi camera, Built-in Forward, **không có Post Processing trong scene nào** (đã grep `PostProcess`, `sharedProfile`: 0 kết quả) nên buffer 16-bit chỉ tốn thêm. Cần nhìn lại hình ảnh sau khi tắt. | Nhỏ (Inspector) |
| Trung | Nạp trước ký tự tiếng Việt cho font động: `GlobalFontOverride` tạo `TMP_FontAsset` kiểu Dynamic (atlas 1024², mẫu 90pt, SDFAA). Mỗi ký tự có dấu lần đầu xuất hiện bị rasterize ngay trên luồng chính, dễ giật trên WebGL. Gọi `TryAddCharacters` với bộ ký tự tiếng Việt ngay lúc khởi động (che bởi màn loading). | Nhỏ |
| Trung | Thanh thời gian (`imgProgressFill.fillAmount` gán mỗi khung hình) làm bẩn cả Canvas gameplay mỗi khung hình. Tách thanh này ra Canvas con riêng. Cần Profiler (Canvas.BuildBatch) xác nhận. | Scene |
| Thấp | Danh sách quốc kỳ: dựng 255 mục (mỗi mục có Image + TMP) không ảo hóa, và `Resources.Load` 255 sprite đồng bộ lúc vào MainMenu dù người dùng có thể không mở tab. Mỗi sprite chỉ 128 px, tổng 4,1 MB nên chưa cấp bách; nếu thấy giật khi mở tab thì dùng danh sách ảo. | Cấu trúc |
| Thấp | Far clip 50.000 / near 0,1 ở Quiz và NhapTen. Với mô hình cỡ 60 đơn vị thì chưa gây lỗi hiển thị; hạ far xuống ~2.000 cho gọn. | Scene |
| Thấp | `Assets/Assets/floating_castle(1).glb` (24 MB) và 6 file `.glb` ngoài thư mục máy bay (drone, pháo, sân bay trực thăng…) nằm ngoài Addressables và Resources, nên **không vào build**, chỉ làm project nặng. Kiểm tra GUID trước khi xóa. | Dọn dẹp |

## 4. Mô hình hóa thuật toán

Không có vấn đề độ phức tạp đáng kể. Số lượng nhỏ cố định: n = 104 máy bay, 10 câu/lượt, 4 đáp án. Các vòng lặp đáng chú ý (`GenerateOptionsFor` xáo trộn 103 phần tử mỗi câu, `ClearList` dùng `List.Contains` trên 255 mục) đều chạy theo sự kiện (một lần mỗi câu/mỗi lần mở tab), chi phí vài micro giây, **không đáng sửa**.

## 5. Đã đạt yêu cầu, giữ nguyên

- Chuyển scene đã dọn đúng: `SceneTransitionLoader` đặt sẵn prefab loading; `ReleasePrefetchedModel` của Quiz/NhapTen trả handle Addressables đối xứng với lúc nạp.
- Danh sách nút máy bay dùng pooling; `AircraftData.prefab` đã bọc `#if UNITY_EDITOR` nên mô hình **không** bị kéo vào build chính (nhận định ngược lại trong bản plan đầu của mình là sai, đã rút lại).
- `GlobalFontOverride.Apply(root)` gọi chủ động khi tạo mục, không quét mỗi frame.
- `ThreePointLighting` tắt bóng cho 2 đèn phụ; `WebGL Optimized` có streaming mipmap, shadow distance 25, không MSAA.
- Texture UI: 1.671/1.959 texture đã giới hạn 2048, chỉ 255 ở 128 (quốc kỳ), không có texture bật Read/Write.

## 6. Điểm đúng/sai nên xem (không phải tối ưu)

- Đồng hồ chạy lúc mô hình chưa hiện (xem mục 3).
- WebGL: `webGLCompressionFormat: 1` là Gzip, `decompressionFallback: 0`. Máy chủ phải gửi đúng header `Content-Encoding`, nếu không bản build không chạy. Chưa kiểm tra nơi triển khai.
- `GlobalFontOverride` cảnh báo "Lato-Bold.ttf" nhưng thật sự nạp `Lato-Black`.

## 7. Tự kiểm tra

| Lớp / toán tử | Kết quả |
|---|---|
| Code: allocation, thuật toán | Đã kiểm tra, 1 phát hiện (timer) đã sửa |
| Đối xứng vòng đời | Có phát hiện (`AircraftButtonList`), đã sửa |
| Chi phí tầng dưới (TMP, Addressables, glTFast) | Đã đọc importer glTFast; **chưa đọc** mã nguồn Modern UI Pack và Loading Screen Studio |
| Mô phỏng theo thời gian (câu, lượt, 1 giờ) | Đã làm; kết quả là các mục 3 (prefetch, timer) |
| Reachability | `VFXRain`, `AddressablePrewarm` không thấy gắn trong scene/prefab (chưa kiểm `AddComponent`); các script còn lại có tham chiếu |
| Prefab / scene | Đã đếm component; **chưa kiểm** các thành phần được base class `AddComponent` lúc chạy |
| Import texture/âm thanh | Đã kiểm `.meta`; **chưa xác minh** định dạng nén của texture bên trong `.glb` (cần Editor) |
| ProjectSettings | Đã kiểm; backend IL2CPP, GC tăng dần, stripping, bộ nhớ WebGL |
| Build / Addressables | Đã đọc cấu hình; **chưa build** nên chưa biết kích thước bundle thực |
| Trên thiết bị thật (PerfDog, FPS, nhiệt) | **Không làm được** |
