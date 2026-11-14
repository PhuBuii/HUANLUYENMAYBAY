# Plan chỉnh sửa — Ứng dụng nhận dạng máy bay

Ngày lập: 2026-11-13. Dựa trên việc đọc source trong `Assets/Scripts`, `ProjectSettings`, `Packages` và `DOCUMENTATION.md`.
Chưa chạy được app (máy chưa cài xong Unity Editor), nên mọi nhận xét về hành vi là suy ra từ code, chưa kiểm chứng bằng mắt.

---

## Giai đoạn 0 — Cài đúng Unity 2022.3.62f1 (QUYẾT ĐỊNH MỚI: KHÔNG nâng cấp lên Unity 6)

Cập nhật 2026-11-13: người dùng chọn giữ bản gốc. Hủy tải 6000.6.9f1 trong Unity Hub, cài `2022.3.62f1` (changeset `4af31df58517`, link Hub: `unityhub://2022.3.62f1/4af31df58517`) kèm module Windows + WebGL Build Support. Toàn bộ bảng 0.4–0.8 bên dưới **không áp dụng nữa**, chỉ giữ 0.1–0.3 (sao lưu, chuyển khỏi OneDrive, Git LFS). Các cảnh báo API cũ (`FindObjectOfType`…) không phải vấn đề trên 2022.3.

(Bản ghi cũ, giữ để tham khảo) Hiện trạng lúc lập plan: project ghi `2022.3.62f1`; Unity Hub đang tải `6000.6.9f1` + WebGL, chưa có editor nào cài xong.

| # | Việc | Ghi chú |
|---|---|---|
| 0.1 | Sao lưu trước khi nâng cấp | Git hiện chỉ track `README.md`; toàn bộ `Assets/`, `Packages/`, `ProjectSettings/` chưa commit. Nâng cấp sẽ ghi đè scene/prefab/settings và không lùi lại được nếu không có bản lưu. |
| 0.2 | Chuyển project ra khỏi OneDrive | Ví dụ `D:\Projects\HUANLUYENMAYBAY` (ổ D còn 317 GB). OneDrive khóa file trong lúc Unity import `Library/`. |
| 0.3 | Thêm Git LFS cho `*.glb`, `*.fbx`, `*.png`, `*.ttf` | Assets nặng 593 MB, git-lfs 3.7 đã cài, chưa có `.gitattributes`. |
| 0.4 | Mở project bằng 6000.6.9f1, chấp nhận nâng cấp | Unity tự sửa `ProjectVersion.txt`, tự nâng các package lõi (`ugui`, `render-pipelines.core`). Lần import đầu sẽ lâu (~3.600 file, 115 file `.glb`). |
| 0.5 | Sửa package không tự nâng | `com.unity.addressables 1.22.3` → bản 2.x do Package Manager đề xuất; `com.unity.textmeshpro 3.0.7` đã gộp vào `ugui 2.x` nên gỡ khỏi manifest; `com.unity.postprocessing 3.4.0` → bản mới nhất; glTFast local `6.14.1` giữ nguyên trước, chỉ đổi nếu lỗi compile. |
| 0.6 | Sửa lỗi/cảnh báo compile trong script tự viết | Đã đếm sẵn: `FindObjectOfType` 7 chỗ, `enableWordWrapping` 7 chỗ, `GetInstanceID` 7 chỗ, `Input.*` cũ 12 chỗ. Mức độ (cảnh báo hay lỗi) phải xem Console sau khi mở. |
| 0.7 | Kiểm tra asset bên thứ ba | Modern UI Pack, Loading Screen Studio, Kamgam Settings Generator: nếu lỗi thì tải lại bản mới từ Asset Store. |
| 0.8 | Build lại Addressables, chạy thử đủ 5 scene | Nâng Addressables 1→2 bắt buộc Clean Build. |

Rủi ro cần biết trước: project dùng Built-in Render Pipeline và Input Manager cũ, cả hai đều thuộc diện Unity đang loại bỏ dần ở dòng 6.x. Nếu 6000.6 không còn hỗ trợ tốt, phương án lùi là cài 2022.3.62f1 (đúng bản gốc) và nâng cấp sau.

---

## Góc nhìn khách hàng khó tính

### Lỗi làm mất niềm tin (ưu tiên 1)

1. **Đồng hồ chạy khi mô hình chưa hiện.** `LoadQuestion` gọi `Spawn` (tải bất đồng bộ) rồi mở khóa và đếm giờ ngay. Điểm tính theo thời gian, nên máy chậm/WebGL bị trừ điểm oan. (`QuizUIController.cs:285`, `NhapTenUIController.cs:300`)
2. **"XUẤT SẮC" gần như không thể đạt.** Cần ≥99,9% điểm, tức cả 10 câu đều trả lời dưới 4,5 giây. Ở chế độ Nhập tên là bất khả thi. (`AircraftGameplayController.cs:560`)
3. **Đúng 10/10 vẫn có thể chỉ "ĐẠT".** Popup hiện số câu đúng nhưng xếp loại theo điểm tốc độ; header lại hiện số câu đúng dưới nhãn điểm. Ba con số, ba ý nghĩa.
4. **Nhập tên chấm quá cứng.** Chỉ bỏ `-`, khoảng trắng, `.`. Phải gõ đúng "BAYRAKTAR TB-2", "DJI Matrice 300 RTK"; "Su-30MK2" khác "Su-30". Không có tên gọi khác, không chấp nhận gõ gần đúng. (`NhapTenUIController.cs:538`)
5. **Nút "Ghi nhớ đăng nhập" là giả.** `Start()` xóa sạch dữ liệu ghi nhớ mỗi lần mở. (`LocalLoginController.cs:82`)
6. **Đăng nhập báo "THÀNH CÔNG – Đang đăng nhập…" rồi mới báo "SAI".** Sau đó bắt chờ 2,5 giây mới vào menu.
7. **Khoảng cách 25/50/100 m không thật.** Mọi máy bay bị ép về cùng kích thước (`targetBoundsMagnitude = 60`) và quy đổi bằng một hằng số 15 m. A-380 và DJI Mini trông to bằng nhau. (`AutoFitCameraToSpawnedPlane.cs:297`)

### Thiếu so với một app huấn luyện (ưu tiên 2)

8. **Không lưu kết quả.** Không tên học viên, không lịch sử, không xuất bảng điểm. Thoát popup là mất.
9. **Sai xong không học được gì.** Thông báo 1,2 giây rồi tự sang câu; không xem lại mô hình, không hiện đặc điểm nhận dạng dù dữ liệu `description` đã có sẵn.
10. **Chỉ có 4 góc nhìn ngang, pitch = 0.** Dữ liệu mô tả "nhìn ngửa" (từ dưới lên) nhưng bài kiểm tra không bao giờ cho góc đó. (`GameDifficulty.cs:21`)
11. **Mức Khó không khó đúng nghĩa.** Dễ/Vừa chọn đáp án nhiễu khác loại; Khó chỉ là ngẫu nhiên. Đáng ra phải cùng loại, cùng họ (F-15 / Su-27 / J-11).
12. **Không chọn được phạm vi ôn.** 104 máy bay, luôn rút ngẫu nhiên 10; không lọc theo nước, theo loại, không ưu tiên câu hay sai.
13. **"Cấu tạo máy bay" không có cấu tạo.** Chỉ là xem mô hình + đoạn văn. Không chú thích bộ phận, không tìm kiếm trong danh sách 104 mục.
14. **Không có âm thanh.** Không có `AudioSource` nào trong code tự viết.
15. **Lẫn tiếng Anh.** "LOADING 35%" giữa giao diện tiếng Việt.
16. **Không dùng được cảm ứng.** Camera chỉ đọc chuột; bản WebGL mở trên máy tính bảng/điện thoại không xoay được mô hình.

### Rủi ro pháp lý

17. **Nguồn mô hình.** Nhiều file `.glb` mang tên `..._war_thunder_...` (trích từ game). Dùng cho sản phẩm bàn giao chính thức cần xác nhận giấy phép từng mô hình.

---

## Góc nhìn chuyên gia Unity

### Kiến trúc và hiệu năng

A. ~~Addressables bị vô hiệu bởi tham chiếu trực tiếp.~~ **ĐÃ RÚT LẠI — nhận định này sai.** `AircraftData.cs` đã bọc `prefab` trong `#if UNITY_EDITOR` (build player để `[NonSerialized]`) và `AircraftWebGLOptimizer` điền `address` trước mỗi build, nên mô hình không bị kéo vào build chính. Việc đáng làm thật là mục A2.
A2. **Kiểm tra trùng lặp tài nguyên chung giữa 104 bundle (Pack Separately).** Chạy Addressables > Analyze > "Check Duplicate Bundle Dependencies" sau khi build; nếu shader/material của glTFast bị chép vào từng bundle thì gom vào một group dùng chung. Chưa xác nhận được vì chưa build.
B. **Define `ADDRESSABLES` đặt tay.** Chỉ có ở Standalone và WebGL; nền tảng khác sẽ âm thầm rơi về `Instantiate(prefab)`. Bỏ `#if`, phụ thuộc thẳng vào package.
C. **Không tải trước câu kế tiếp.** Mỗi câu `InstantiateAsync` từ đầu → khựng giữa các câu. Tải trước câu N+1 trong lúc làm câu N.
D. **`AircraftGameplayController.cs` dài 2.014 dòng**, trong đó ~600 dòng dựng bảng điểm bằng code. Chuyển bảng điểm thành prefab, mỗi hàng là một item; tách timer / chấm điểm / spawn thành lớp riêng.
E. **Trùng lặp lớn.** `BeginFlowRoutine`, thông báo, `FillUnanswered…` chép giữa Quiz và Nhập tên; `ResolveAddress`, `AutoScaleDown`, `TryInvokeMethod` chép sang `AircraftButtonList` và `LocalLoginController`.
F. **Gọi thông báo bằng reflection + `SendMessage` 4 lần liên tiếp** (`OpenNotificationManager_Strong`). Gọi thẳng `NotificationManager.OpenNotification()` của Modern UI Pack.
G. **`OnValidate` tạo GameObject trong Editor.** Làm bẩn scene mỗi lần chạm Inspector; bỏ hẳn.
H. **Xoay camera phụ thuộc FPS.** Nhân delta chuột với `Time.deltaTime`. (`AutoFitCameraToSpawnedPlane.cs:141`)
I. **Tìm object bằng tên/tag chuỗi** (`GameObject.Find("AircraftSpawner")`, tìm canvas tên "CanvasGameplay"). Gán qua Inspector.
J. **Không có asmdef, namespace, test.** Logic chấm điểm và chuẩn hóa tên là hàm thuần, viết test EditMode rất rẻ.

### Dọn dẹp

K. **Tài nguyên thừa:** `floating_castle(1).glb` (24 MB), các gói `Shooter User Interface Starter`, `HONETi`, `Flat Pack`, và bản `.glb` gốc trong `Assets/Assets/MayBay` nếu đã có prefab tương ứng. Kiểm tra tham chiếu trước khi xóa.
L. **Tài liệu lệch code:** `DOCUMENTATION.md` nhắc `shadergraph`, `unitygltf`, `FixSkyboxSetup.cs`, `SetupSkyboxReplaceSky3D.cs` — đều không có trong project.
M. **Tài khoản `admin/123456` nằm trong scene.** Trên WebGL ai cũng đọc được. Hoặc bỏ màn đăng nhập, hoặc thay bằng màn nhập tên học viên (phục vụ luôn mục 8).

---

## Thứ tự thực hiện đề xuất

| Giai đoạn | Nội dung | Mục | Kết quả kiểm chứng |
|---|---|---|---|
| 0 | Sao lưu, nâng cấp Unity, build chạy lại | 0.1–0.8 | 5 scene chạy được trên 6000.6.9f1, Console không lỗi |
| 1 | Sửa lỗi chấm điểm và đồng hồ | 1, 2, 3, 6, 15, H | Đồng hồ chỉ chạy khi mô hình đã hiện; 10/10 đúng luôn ra hạng cao nhất; có test cho `CalculatePointsByTime`, xếp hạng |
| 2 | Nhập tên dễ chịu hơn | 4, 5 | Thêm `aliases` vào `AircraftData`, chấm theo khoảng cách chỉnh sửa; có test |
| 3 | Addressables đúng cách | A, B, C | Build WebGL nhỏ hơn rõ rệt; không khựng giữa các câu |
| 4 | Giá trị huấn luyện | 7, 9, 10, 11, 12 | Thêm chiều dài thật vào `AircraftData`; góc nhìn có ngửa/bổ nhào; màn xem lại câu sai; lọc theo nước/loại |
| 5 | Lưu kết quả | 8, M | Nhập tên học viên, lưu lịch sử JSON, xuất CSV |
| 6 | Tái cấu trúc | D, E, F, G, I, J | Controller gốc dưới ~500 dòng; bảng điểm là prefab |
| 7 | Hoàn thiện | 13, 14, 16, K, L, 17 | Tìm kiếm danh sách, âm thanh, cảm ứng, dọn tài nguyên, cập nhật tài liệu |

Giai đoạn 1 và 2 nhỏ, sửa đúng những chỗ người dùng thấy ngay, nên làm liền sau khi nâng cấp xong. Giai đoạn 6 để sau cùng vì không đổi gì trên màn hình.

## Câu hỏi cần bạn quyết

1. Điểm có nên tính theo tốc độ nữa không, hay chỉ đúng/sai (tốc độ chỉ dùng phân hạng phụ)?
2. Nền tảng bàn giao chính: Windows, WebGL, hay cả hai? (Quyết định mức đầu tư cho mục A và 16.)
3. Có cần màn đăng nhập thật không, hay chỉ cần tên học viên?
