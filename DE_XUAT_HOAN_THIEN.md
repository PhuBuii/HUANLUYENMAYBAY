# Đề xuất hoàn thiện app Nhận dạng máy bay

Ngày: 2026-11-13. Căn cứ: đọc toàn bộ script tự viết, nội dung chữ trong 5 scene và các prefab UI, đo trực tiếp 115 mô hình, biên dịch thử bằng Unity 2022.3.62f1 (bản sao ở `D:\UnityCheck`).
**Chưa nhìn thấy giao diện chạy thật** (batch mode không hiển thị), nên mục Giao diện dựa trên cấu trúc và nội dung chữ; gửi ảnh chụp màn hình sẽ giúp đánh giá chính xác hơn.

---

## A. Đã làm trong đợt này

| Hạng mục | Thay đổi | Trạng thái |
|---|---|---|
| Chấm điểm | Đồng hồ chỉ chạy khi mô hình đã hiện; không cho chọn đáp án hay bấm "Tiếp" khi đang tải | Đã biên dịch |
| Chấm điểm | Xếp hạng theo số câu đúng (10/10 = Xuất sắc) thay vì điểm tốc độ | Đã biên dịch — **xem quyết định D1** |
| Nhập tên | Bỏ dấu và mọi ký tự phân cách khi so; thêm `AircraftData.aliases` cho tên gọi khác | Đã biên dịch |
| Đăng nhập | "Ghi nhớ" lưu tên đăng nhập (không lưu mật khẩu); bỏ báo "thành công" trước khi kiểm tra; chờ 1,2 s thay vì 2,5 s | Đã biên dịch |
| Camera | Tốc độ xoay không phụ thuộc FPS | Đã biên dịch |
| Hiệu năng | Tải trước mô hình câu kế; giải phóng bundle khi rời scene Cấu tạo; khởi tạo Addressables ở menu; đồng hồ không tạo chuỗi mỗi khung hình | Đã biên dịch |
| Hiệu năng | **Nén texture DXT1/DXT5 + tạo mipmap** khi nhập `.glb` (sửa importer glTFast nhúng trong `Packages/`) | Đang đo — xem mục E |
| Đồ họa | Tắt HDR ở 5 camera; bản Windows dùng mức "Very High" (có vSync) thay vì Ultra | Cần nhìn lại hình |
| Chữ | "LOADING" → "ĐANG TẢI" | Đã biên dịch |

### Đợt 2026-11-14: việc nhỏ, giao diện, responsive

| Hạng mục | Thay đổi | Trạng thái |
|---|---|---|
| B1 | Thông báo ở Login, Cài đặt, Quiz, Nhập tên gọi thẳng `NotificationManager.OpenNotification()` một lần | Đã biên dịch |
| B2 | Trả lời sai / hết giờ: hiện đáp án đúng và **dừng lại**; bấm "Tiếp" hoặc Enter / Space / → để sang câu. Đúng thì vẫn tự chuyển | Đã biên dịch (cả Quiz và Nhập tên) |
| B3 | Chữ mẫu "Tree/Cloud/Red/WINDOW 1" nằm trong object đang tắt, không hiện ra màn hình | Bỏ qua |
| B4 | Khó: ưu tiên đáp án nhiễu cùng loại; Dễ: khác loại; Vừa: ngẫu nhiên | Đã biên dịch |
| B5 | Thêm góc **nhìn ngửa** (từ dưới lên −65°) bên cạnh nhìn trước / ngang / chếch | Đã biên dịch |
| B7 | Sửa nội dung cảnh báo font (Lato-Black) | Đã biên dịch |
| C1 | Nút **LUYỆN TẬP** trong menu cấp độ: không tính giờ, xoay/zoom tự do, sai thì dừng xem đáp án; bảng kết quả ghi "LUYỆN TẬP" | Đã biên dịch, đã chụp kiểm tra |
| C6 | Phím tắt Trắc nghiệm: 1–4 hoặc A–D chọn đáp án, Enter/Space/→ câu tiếp, ← câu trước | Đã biên dịch |
| Responsive | 9 canvas chuyển sang "Scale With Screen Size" 1920×1080 (Expand); Cấu tạo bỏ độ phân giải tham chiếu dọc 1080×1920; Login neo lại logo, ô ghi nhớ và nút để 4:3 / 5:4 không chồng chữ | Đã chụp kiểm tra ở 6 độ phân giải (1024×768 → 2560×1440, 21:9) |
| Việt hoá | Login: "Tên đăng nhập", "Mật khẩu", gợi ý "Nhập …", "Phiên bản x.y.z" | Đã chụp kiểm tra |
| Ảnh UI bị vỡ/mờ | 334 ảnh (`GUI/Sprite`, cờ, phù hiệu, nền Login): nén **CompressedHQ (BC7)** thay DXT1; không ép nhỏ hơn ảnh gốc (`background1` 1024→2048, icon 128→256, `vignette` 128→2048); cờ và phù hiệu 128/256→512; ảnh nền ≥1000 px bật mipmap | Đã nhập lại, đã chụp kiểm tra |
| Ảnh nền responsive | Component mới `CoverRootCanvas`: ảnh nền luôn phủ kín màn hình, giữ đúng tỉ lệ (không méo, không viền xám ở 4:3/5:4/21:9). Gắn cho nền Login, MainMenu và màn bắt đầu Quiz/Nhập tên/Cấu tạo | Đã chụp kiểm tra |
| Texture mô hình 3D | Importer glTFast: bản Windows nén **BC7** (trước là DXT1/DXT5 chất lượng Normal, bị vỡ khối ở chữ số hiệu, quốc huy). WebGL vẫn DXT nhưng chất lượng Best. A-10: 137 MB gốc → 54 MB | Đã nhập lại 115 mô hình |
| Còn lại | Ảnh gốc `background1.png` (1065×608) và `1.png` (1536×1024) nhỏ hơn màn hình Full HD nên vẫn hơi mềm khi phóng to; cần ảnh gốc ≥ 1920×1080 (tốt nhất 2560×1440) để nét hoàn toàn | Cần bạn cung cấp ảnh |

---

## B. Sửa lỗi còn lại (nên làm)

| # | Lỗi | Cách sửa | Công |
|---|---|---|---|
| B1 | `SettingsPopupController.OpenNotificationManager_Strong` gọi lần lượt `OpenNotification`, `MakeItVisible`, `Show`, `Open`, `Play`… bằng reflection **và** `SendMessage` lên cùng GameObject. Bất kỳ component nào khác trên object đó có hàm tên `Open`/`Play`/`Show` cũng bị gọi nhầm; thông báo có thể bật 2 lần. (Quiz/NhapTen/Login cũng có bản rút gọn của hàm này.) | Gọi thẳng `NotificationManager.OpenNotification()` của Modern UI Pack, bỏ reflection | Nhỏ |
| B2 | Sai một câu thì 1,2 giây sau tự chuyển câu; người học không kịp xem lại mô hình và đáp án đúng | Khi sai: dừng lại, hiện đáp án đúng + nút "Câu tiếp"; khi đúng mới tự chuyển | Nhỏ |
| B3 | Còn chữ mẫu của bộ UI mua về trong prefab: "Tree", "Cloud", "Money", "Book" (UI Canvas Quiz), "Red", "WINDOW 1", "Lorem ipsum" (_cards), "Username/Password/LOGIN" | Kiểm tra trong Editor xem có hiển thị không; xóa hoặc dịch | Nhỏ |
| B4 | Mức Khó chỉ chọn đáp án nhiễu ngẫu nhiên, còn Dễ/Vừa lại chọn khác loại — nghĩa là Khó đôi khi **dễ hơn** Vừa | Khó: ưu tiên đáp án nhiễu **cùng loại**, cùng nước | Nhỏ |
| B5 | Góc nhìn chỉ xoay ngang (pitch = 0), trong khi tài liệu nhận dạng của app mô tả theo 3 hướng "nhìn trước / nhìn ngửa / nhìn ngang" | Thêm góc nhìn ngửa (từ dưới lên, pitch −60° đến −85°) — đây là góc thực tế của người quan sát mặt đất | Nhỏ |
| B6 | Mọi máy bay bị ép về cùng kích thước (A-380 to bằng DJI Mini), khoảng cách 25/50/100 m quy đổi bằng một hằng số 15 m | Thêm trường chiều dài thật (m) vào `AircraftData`; camera đặt theo khoảng cách thật | Vừa (cần nhập 104 số liệu) |
| B7 | Lưu cảnh báo "Lato-Bold.ttf" nhưng thực tế nạp `Lato-Black` (`GlobalFontOverride`) | Sửa thông báo | Rất nhỏ |
| B8 | Tài liệu `DOCUMENTATION.md` còn nhắc `shadergraph`, `unitygltf`, `FixSkyboxSetup.cs` không có trong project | Dọn tài liệu | Nhỏ |

---

## C. Tính năng đề xuất (xếp theo giá trị huấn luyện)

### C1. Chấm điểm theo "Chỉ tiêu nhận dạng" của chính app ⭐ quan trọng nhất
Màn hình "Chỉ tiêu nhận dạng máy bay" trong menu ghi: **< 3 giây: 9–10 điểm; < 4 giây: 7–8; < 5 giây: 6; < 6 giây: 5; < 7 giây: 4**. Bài kiểm tra hiện cho 45 giây/câu và chia 10 mốc 4,5 giây — lệch hẳn với chỉ tiêu. Đề xuất:
- Chế độ **Kiểm tra**: chấm đúng thang trên; quá 7 giây = không đạt câu đó; tổng kết là điểm trung bình thang 10.
- Chế độ **Luyện tập**: không tính giờ, xem lại thoải mái, hiện mô tả sau mỗi câu.
- Bảng điểm hiển thị cột "Thời gian" và "Điểm theo chỉ tiêu".

### C2. Mức độ theo **độ cao quan sát** thay vì Dễ/Vừa/Khó trừu tượng
Màn hình "Ước lượng bằng mắt" của app mô tả rõ: 400–500 m thấy bộ phận dưới cánh; 800–1000 m thấy bộ phận lớn; 1500–2000 m chỉ thấy vài bộ phận lớn; 3000 m chỉ thấy hình thù chung. Đề xuất 3–4 mức theo đúng các độ cao này, góc nhìn từ dưới lên, kích thước hiển thị theo chiều dài thật (cần B6), thêm sương mù/độ mờ khí quyển theo độ cao. Đây là tính năng làm app khác hẳn một bộ câu hỏi trắc nghiệm.

### C3. Hồ sơ học viên và lịch sử kết quả
Hiện kết quả mất ngay khi đóng popup. Đề xuất: nhập họ tên + đơn vị ở đầu bài (thay màn đăng nhập admin/123456 dùng chung), lưu mỗi lượt (ngày, chế độ, mức, từng câu) vào file JSON trong `Application.persistentDataPath`, màn "Lịch sử" xem lại, nút **xuất CSV** cho cán bộ tổng hợp.

### C4. Ôn tập thông minh
- **Ôn câu sai**: lượt mới chỉ gồm các máy bay đã nhận sai trước đó.
- **Chọn phạm vi**: theo nước (Mỹ / Trung Quốc / Nga / khác), theo loại (chiến đấu, ném bom, trực thăng, UAV…) — scene Cấu tạo đã có sẵn các nút lọc này, chỉ cần dùng lại cho bài kiểm tra.
- **Số câu tùy chọn**: 10 / 20 / 30.

### C5. Cấu tạo máy bay có tìm kiếm và so sánh
- Ô tìm kiếm trong danh sách 104 máy bay.
- **So sánh 2 máy bay cạnh nhau** (F-15 vs Su-27, MiG-29 vs Su-27) — cặp dễ nhầm là thứ học viên cần nhất.
- 3 nút góc nhìn nhanh: Trước / Ngửa / Ngang, khớp với cấu trúc mô tả "Đặc điểm nhận dạng".

### C6. Âm thanh và phím tắt
- Âm báo đúng/sai/hết giờ (hiện chưa có âm thanh nào).
- Trắc nghiệm: phím 1–4 hoặc A–D để chọn, Enter để qua câu.

### C7. Điều khiển cảm ứng
Camera chỉ đọc chuột; bản WebGL mở trên máy tính bảng không xoay được mô hình. Thêm xoay 1 ngón, zoom 2 ngón.

---

## D. Quyết định cần bạn chọn

| # | Câu hỏi | Gợi ý |
|---|---|---|
| D1 | ~~Thang điểm~~ | **Đã chọn: theo chỉ tiêu** (2026-11-13). Đã làm: điểm 10/9/8/7/6/5/4/0 theo mốc 2 / 3 / 3,5 / 4 / 5 / 6 / 7 giây, xếp loại Giỏi/Khá/Đạt theo điểm TB. Còn lại của C1: tách chế độ Luyện tập không tính giờ. |
| D2 | Nền tảng bàn giao: Windows, WebGL, hay cả hai? | Quyết định mức đầu tư cho C7 và bộ nhớ |
| D3 | Giữ đăng nhập admin/123456 hay thay bằng nhập tên học viên (C3)? | Nhập tên học viên |
| D4 | Có số liệu chiều dài thật của 104 máy bay không (cho B6, C2)? | Mình có thể soạn sẵn bảng để bạn đối chiếu |

---

## E. Nén texture mô hình (đang làm)

Đo trong Editor trước khi sửa: texture trong `.glb` là **RGB24/ARGB32 không nén, không có mipmap**. A-10: 170 texture, 137 MB RAM; B-747: 32 MB; Su-30: 27 MB. Không có mipmap còn làm bề mặt **nhấp nháy, răng cưa khi nhìn xa** (đúng mức Khó 100 m).
Đã sửa importer glTFast (nhúng trong `Packages/com.unity.cloud.gltfast`, chỉ thêm, có đánh dấu `[HUANLUYENMAYBAY]`): luôn tạo mipmap, nén DXT1 (không alpha) / DXT5 (có alpha), tăng version importer để Unity tự nhập lại 115 mô hình.

Đo lại sau khi nhập lại (Unity 2022.3.62f1, `Profiler.GetRuntimeMemorySizeLong`):

| Mô hình | Trước | Sau (đã gồm mipmap) |
|---|---:|---:|
| A-10 (170 texture) | 137 MB | 37 MB |
| Su-30 (48 texture) | 27 MB | 6 MB |
| B-747 (3 texture 1–2K) | 32 MB | 9 MB |

Chất lượng hình chưa được so bằng mắt; DXT có thể làm texture pháp lý/số hiệu nhỏ hơi mờ.

Lưu ý: lần mở project đầu tiên sau thay đổi này sẽ nhập lại toàn bộ mô hình (vài phút). Nhớ chạy lại `Tools > Nhan Dang May Bay > WebGL Optimizer > Prepare 1-2-3 Safe` và build lại Addressables trước khi build.

---

## F. Thứ tự đề xuất

1. Bạn trả lời D1–D4.
2. Làm B1–B5, B7 (nhỏ, sửa ngay được) + C1 hoặc giữ thang hiện tại theo D1.
3. C3 (hồ sơ, lịch sử, xuất CSV) — giá trị lớn cho đơn vị.
4. C4, C5, C6.
5. B6 + C2 (cần số liệu chiều dài).
6. C7 nếu bàn giao WebGL cho máy tính bảng.
