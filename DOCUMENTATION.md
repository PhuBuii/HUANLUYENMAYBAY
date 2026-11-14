# ỨNG DỤNG CNTT TRONG NHẬN DẠNG MÁY BAY

> Tài liệu kỹ thuật đã rà lại theo source code và cấu hình project hiện tại.
>
> Cập nhật: 2026-07-02  
> Unity: 2022.3.62f1  
> Product version: 2.0.0  
> Pipeline: Built-in Render Pipeline, có Shader Graph/Post Processing package trong project  
> Nền tảng chính: Windows/Editor và WebGL

---

## 1. Tổng Quan

Ứng dụng hỗ trợ học tập và kiểm tra nhận dạng máy bay bằng mô hình 3D. Người dùng đăng nhập, vào menu chính, xem tính năng/cấu tạo máy bay, hoặc làm bài kiểm tra nhận dạng theo hai hình thức: trắc nghiệm và nhập tên.

Các điểm chính của app:

- Dữ liệu trung tâm là `AircraftData` ScriptableObject.
- Mô hình máy bay được tách ra Addressables để nạp theo nhu cầu.
- Có 104 `AircraftData` và 104 entry Addressables trong group model.
- Hai chế độ kiểm tra dùng chung `AircraftGameplayController` cho timer, spawn model, tính điểm, bảng điểm chi tiết và popup kết quả.
- Scene `CauTaoMayBay` dùng `AircraftButtonList` để render danh sách, spawn model và mở mô tả chi tiết.
- Loading/chuyển scene dùng Loading Screen Studio thông qua `SceneTransitionLoader`.
- UI dùng TextMeshPro, Modern UI Pack và font Lato runtime override.

Thông tin Project Settings đáng chú ý:

| Mục | Giá trị hiện tại |
| --- | --- |
| `companyName` | `cTT.PTM.Lu77.QK7` |
| `productName` | `ỨNG DỤNG CNTT TRONG NHẬN DẠNG MÁY BAY` |
| `bundleVersion` | `2.0.0` |
| Default resolution | `1600 x 900` |
| Active color space | Linear |
| WebGL quality | `WebGL Optimized` |
| WebGL compression | Brotli/Gzip enum `1` trong ProjectSettings |
| WebGL max memory | `2048 MB` |
| Scripting define | `UNITY_POST_PROCESSING_STACK_V2` |

---

## 2. Scene Và Luồng Người Dùng

Build Settings đang bật 5 scene:

| Thứ tự | Scene | Vai trò |
| --- | --- | --- |
| 1 | `Assets/Scenes/Login.unity` | Đăng nhập cục bộ rồi chuyển vào menu |
| 2 | `Assets/Scenes/MainMenu.unity` | Menu chính, chọn chức năng, chọn độ khó |
| 3 | `Assets/Scenes/CauTaoMayBay.unity` | Xem danh sách, mô hình 3D và mô tả máy bay |
| 4 | `Assets/Scenes/Quiz.unity` | Nhận dạng bằng trắc nghiệm 4 đáp án |
| 5 | `Assets/Scenes/NhapTen.unity` | Nhận dạng bằng nhập tên máy bay |

Luồng tổng quát:

```mermaid
flowchart TD
    A["Mở app"] --> B["Login"]
    B --> C{"Tài khoản đúng?"}
    C -- "Sai" --> B
    C -- "Đúng" --> D["MainMenu"]
    D --> E["Cấu tạo máy bay"]
    D --> F["Nhận dạng máy bay"]
    F --> G{"Chọn hình thức"}
    G -- "Trắc nghiệm" --> H["Chọn độ khó"]
    G -- "Nhập tên" --> I["Chọn độ khó"]
    H --> J["Quiz"]
    I --> K["NhapTen"]
    J --> L["Bảng điểm chi tiết"]
    K --> L
    L --> D
```

---

## 3. Dữ Liệu Máy Bay

`AircraftData` nằm trong `Assets/Prefabs/MayBay/**`. Mỗi asset gồm:

| Field | Ý nghĩa |
| --- | --- |
| `aircraftName` | Tên hiển thị và đáp án đúng |
| `category` | Nhóm chức năng, dùng khi tạo đáp án sai trong Quiz |
| `address` | Addressables address ưu tiên khi load model |
| `prefab` | Reference model trong Editor/non-WebGL |
| `spawnEuler` | Góc xoay spawn mặc định |
| `description` | Nội dung mô tả/tính năng hiển thị ở `CauTaoMayBay` |

Số liệu hiện tại:

| Nhóm thư mục | AircraftData | Prefab/model |
| --- | ---: | ---: |
| `I. MAY BAY MY` | 31 | 31 |
| `II. MAY BAY TRUNG QUOC` | 14 | 14 |
| `III. MAY BAY NGA` | 22 | 22 |
| `IV. MAY BAY CUA MOT SO NUOC KHAC` | 11 | 11 |
| `V. MAY BAY DAN SU` | 5 | 4 prefab + 1 GLB |
| `VI. UAV MAY BAY KHONG NGUOI LAI` | 21 | 21 |
| **Tổng** | **104** | **104 Addressables entry** |

Phân loại theo `category`:

| Category | Số lượng |
| --- | ---: |
| `Chiến đấu` | 30 |
| `UAV` | 21 |
| `Vận tải` | 16 |
| `Trực thăng` | 15 |
| `Ném bom` | 9 |
| `Trinh sát` | 8 |
| `Dân sự` | 5 |

Ghi chú dữ liệu:

- `A-350` dùng model `Assets/Prefabs/MayBay/V. MAY BAY DAN SU/A-350.glb`, không phải `.prefab`, nhưng vẫn có `prefab` reference kiểu imported model và có Addressables entry.
- Khi thêm máy bay mới, cần điền `aircraftName`, `category`, `address`, `prefab/model`, `description`; sau đó chạy tool Addressables ở mục 11.

---

## 4. Addressables Và Model Loading

Group model chính:

- `Assets/AddressableAssetsData/AssetGroups/Aircraft Models WebGL - Pack Separately.asset`
- Số entry `m_Address`: 104
- Schema: `Aircraft Models WebGL - Pack Separately_BundledAssetGroupSchema.asset`
- `m_IncludeInBuild: 1`
- `m_BundleMode: 1` tương ứng Pack Separately
- `m_BundleNaming: 2` tương ứng OnlyHash

Quy tắc resolve address trong gameplay:

1. Ưu tiên `AircraftData.address` nếu không rỗng.
2. Nếu bật `tryGetAddressFromAircraftData`, thử reflection field/property `address` hoặc `Address`.
3. Nếu bật `addressByPrefabName`, fallback sang `prefab.name`.
4. Nếu không dùng Addressables, fallback `Instantiate(prefab)`.

Tool tự động:

- `AircraftWebGLOptimizer.PrepareSafe()`
- Menu: `Tools/Nhan Dang May Bay/WebGL Optimizer/Prepare 1-2-3 Safe`
- Khi build WebGL, `AircraftWebGLOptimizerBuildPreprocessor` tự chạy trước build.
- Tool điền lại `AircraftData.address`, chuyển từng prefab/model vào group Addressables, gắn label `aircraft-model` và label nhóm như `aircraft-my`, `aircraft-uav`.

---

## 5. Độ Khó Và Camera

`GameDifficulty` là static state được set từ `MainMenu`.

| Độ khó | Khoảng cách thực tế | Góc nhìn | Khóa điều khiển |
| --- | ---: | --- | --- |
| Dễ | 25 m | Ngẫu nhiên (xem dưới) | Cho xoay và zoom |
| Vừa | 50 m | Ngẫu nhiên | Cho xoay, khóa zoom |
| Khó | 100 m | Ngẫu nhiên | Khóa xoay và zoom |
| Luyện tập | 25 m (như Dễ) | Ngẫu nhiên | Cho xoay và zoom; **không tính giờ** |

Góc nhìn (`GameDifficulty.RandomView()`): nhìn trước (0°), nhìn ngang (90°), chếch phải/trái (±45°) và **nhìn ngửa** (yaw 20°, pitch −65°: người quan sát dưới đất nhìn lên bụng máy bay).

Chế độ Luyện tập: nút "LUYỆN TẬP" trong menu cấp độ gọi `MenuController.OnDifficulty_LuyenTap()` (đặt `GameDifficulty.Practice = true`); ba nút Dễ/Vừa/Khó đặt lại `Practice = false`. Trong Luyện tập đồng hồ hiện "--", không hết giờ, sai thì dừng để xem đáp án; popup kết quả xếp loại "LUYỆN TẬP" và số sao tính theo tỉ lệ câu đúng.

Trả lời sai hoặc hết giờ (mọi chế độ, khi `pauseOnWrongAnswer` bật): hiện đáp án đúng và dừng lại; bấm "Tiếp" hoặc Enter / Space / → để sang câu. Trả lời đúng thì tự chuyển sau `notificationDuration`.

Phím tắt Trắc nghiệm: 1–4 hoặc A–D chọn đáp án, Enter / Space / → câu tiếp, ← câu trước. Nhập tên: Enter để nộp, Enter lần nữa để sang câu khi đang dừng.

Responsive: mọi canvas gốc dùng `CanvasScaler` "Scale With Screen Size", tham chiếu 1920×1080, chế độ Expand. Đã kiểm tra ở 1024×768, 1280×1024, 1366×768, 1920×1080, 2560×1080, 2560×1440. Khi thêm UI mới, neo phần tử theo cạnh gần nhất (trên/dưới) thay vì giữa, để màn 4:3 và 5:4 không bị chồng.

`AutoFitCameraToSpawnedPlane`:

- Orbit bằng chuột trái.
- Pan bằng chuột phải.
- Zoom bằng scroll.
- Tự tính bounds renderer, pivot, radius và khoảng cách fit.
- Bỏ qua particle/trail/line renderer khi tính bounds.
- Chuyển mét thật sang Unity units bằng `RealMetersToUnits()`.
- Hỗ trợ `CenterInScreenRegion()` để dịch model khi mở popup mô tả.

---

## 6. Luật Kiểm Tra Và Chấm Điểm

Cấu hình scene hiện tại:

| Scene | `secondsPerQuestion` | `maxQuestionsPerRound` | `useAddressables` | `targetBoundsMagnitude` |
| --- | ---: | ---: | --- | ---: |
| `Quiz` | 10 | 10 | true | 60 |
| `NhapTen` | 10 | 10 | true | 60 |

Luật chung:

- Mỗi lượt random tối đa 10 câu từ pool máy bay.
- Mỗi câu có 10 giây (từ 7 giây trở lên đã 0 điểm theo chỉ tiêu).
- Đúng mới có điểm; sai, chưa chọn, chưa nhập hoặc hết giờ là 0 điểm.
- Header score (`txtScoreNumber`) hiển thị số câu đúng, không phải tổng điểm.
- Bảng điểm chi tiết và final popup dùng `_score` để xếp hạng.

Điểm theo **Chỉ tiêu nhận dạng máy bay** (cập nhật 2026-11-13, khớp màn "Chỉ tiêu nhận dạng" trong MainMenu). Thời gian tính từ lúc mô hình của câu hiện ra (`_modelReady`), không tính lúc tải:

| Thời gian trả lời đúng | Điểm |
| --- | ---: |
| `< 2,0 s` | 10 |
| `2,0 s` đến `< 3 s` | 9 |
| `3 s` đến `< 3,5 s` | 8 |
| `3,5 s` đến `< 4 s` | 7 |
| `4 s` đến `< 5 s` | 6 |
| `5 s` đến `< 6 s` | 5 |
| `6 s` đến `< 7 s` | 4 |
| `>= 7 s` | 0 — bảng điểm ghi `CHẬM` |
| Sai / bỏ qua / hết giờ | 0 |

Mốc 2,0 s và 3,5 s là giả định để tách khoảng "9–10" và "7–8"; sửa ở `ChiTieuMocGiay` / `ChiTieuDiem` trong `AircraftGameplayController.cs`.

Xếp loại theo **điểm trung bình** thang 10 (`_score / số câu`):

| Điểm TB | Sao | Xếp loại |
| --- | --- | --- |
| >= 9 | 3 | `GIỎI` |
| >= 7 | 2 | `KHÁ` |
| >= 5 | 1 | `ĐẠT` |
| < 5 | 0 | `KHÔNG ĐẠT` |

---

## 7. Quiz

Script chính:

- `Assets/Scripts/Quiz/QuizBootstrap.cs`
- `Assets/Scripts/Quiz/QuizUIController.cs`
- Class controller: `QuizUIController_TMP`

Luồng:

1. `QuizBootstrap.Awake()` tắt controller để giảm tải lúc mới vào scene.
2. `Start()` gọi `PreloadFirstAircraftAsync()` sau 1 frame.
3. Người dùng bấm bắt đầu, bootstrap bật controller và gọi `UI_Begin()`.
4. Controller build pool/order, load model đầu tiên, bật gameplay canvas.
5. Mỗi câu spawn model, tạo/restore 4 đáp án, bật timer.
6. Chọn đáp án thì lock input, tô màu đúng/sai, cộng điểm nếu đúng.
7. Sau `notificationDuration` mặc định 1.2 giây, tự chuyển câu.
8. Kết thúc hiện `BangDiemChiTiet`, sau xác nhận mới hiện final popup.

Sinh đáp án trắc nghiệm:

- 1 đáp án đúng là tên model hiện tại.
- 3 đáp án sai lấy từ `_pool`.
- Nếu độ khó là Dễ hoặc Vừa, ưu tiên chọn đáp án sai khác `category` với câu đúng để dễ phân biệt hơn.
- Nếu không đủ đáp án sau bước lọc, fallback sang các tên khác trong pool.
- Options được lưu trong `_optionsPerQuestion` để quay lại câu cũ không bị random lại.

Trạng thái lưu theo từng câu:

- `_chosen`
- `_wasCorrect`
- `_timePerQuestion`
- `_pointsPerQuestion`
- `_aircraftNamePerQuestion`
- `_selectedAnswerPerQuestion`
- `_correctAnswerPerQuestion`
- `_remainingTimePerQuestion`
- `_optionsPerQuestion`
- `_selectedOptionIndexPerQuestion`
- `_correctOptionIndexPerQuestion`

---

## 8. Nhập Tên

Script chính:

- `Assets/Scripts/NhapTen/NhapTenBootstrap.cs`
- `Assets/Scripts/NhapTen/NhapTenUIController.cs`

Luồng giống Quiz, nhưng UI câu trả lời là `TMP_InputField`.

Chấm đúng/sai:

```csharp
// Chỉ giữ chữ và số, bỏ dấu tiếng Việt/dấu phụ, đ -> d, chữ thường.
NormalizeAnswer("Su-30 MK2") == "su30mk2"
```

Ngoài tên chính, câu trả lời cũng đúng nếu khớp một phần tử của `AircraftData.aliases` (tên gọi khác, điền trong Inspector). Không dùng so khớp gần đúng vì "Su-30" và "Su-34" chỉ khác 1 ký tự.

Ví dụ các đáp án sau khớp nhau:

- `A-350`
- `A350`
- `A 350`
- `a.350`

Lưu ý:

- Input rỗng luôn sai.
- Sai hoặc hết giờ có thể hiện đáp án đúng nếu `showCorrectAnswerOnWrong` bật.
- Bấm Next khi chưa nhập sẽ commit câu hiện tại là sai.
- Bấm End Test sẽ điền các câu chưa làm là `Chưa nhập`, điểm 0.

---

## 9. Cấu Tạo Máy Bay

Script chính:

- `Assets/Scripts/Aircraft/CTMBBootstrap.cs`
- `Assets/Scripts/Aircraft/AircraftButtonList.cs`
- `Assets/Scripts/MainMenu/SettingsPopupController.cs`

Luồng:

1. `CTMBBootstrap.Awake()` chỉ bật UI start/loading, tắt camera, light, sky, canvas cấu tạo và các script nặng.
2. Bấm bắt đầu thì chạy fake loading theo các mốc: sky, light, camera, canvas, heavy scripts.
3. `AircraftButtonList` render danh sách nút từ `List<AircraftData>`.
4. Nếu scene chưa có model, list đầu tiên tự spawn máy bay đầu tiên.
5. Khi chọn máy bay, script dọn object cũ dưới `AircraftSpawner`, tạo wrapper `{aircraftName}_WRAPPER`, load model bằng Addressables hoặc prefab fallback.
6. Model được scale theo bounds, có boost cho model quá nhỏ, rồi camera auto-fit.
7. `SettingsPopupController.OpenAircraftFeaturesPopup()` tìm wrapper đang active dưới `AircraftSpawner`, strip `_WRAPPER`, match `AircraftData`, hiện `description`.

Ghi chú:

- `AircraftButtonList` có cơ chế pooling button để tránh instantiate lại nhiều lần.
- Loading slider bị khóa raycast/drag để người dùng không kéo nhầm.
- Khi popup mô tả mở, camera/model được pan sang vùng nhìn còn lại bằng `CenterInScreenRegion()`.

---

## 10. Login Và Main Menu

`LocalLoginController`:

- Username mặc định: `admin`
- Password mặc định: `123456`
- So sánh case-sensitive.
- Enter tương đương click login.
- "Ghi nhớ" chỉ lưu **tên đăng nhập** vào PlayerPrefs; mật khẩu không bao giờ được lưu (bản cũ bị xóa ở `Start()`).
- Không còn thông báo "Thành công" trước khi kiểm tra; sau khi đúng chờ `delayBeforeLoadScene` (1,2 s, đặt trong prefab `UI Canvas Login`).
- Login đúng thì đợi `delayBeforeLoadScene` rồi gọi `SceneTransitionLoader.Load("MainMenu")`.

`MenuController`:

- Quản lý 3 `CanvasGroup`: menu chính, nhóm nhận dạng, nhóm cấp độ.
- Chọn `Nhận dạng trắc nghiệm` hoặc `Nhận dạng tên gọi`, sau đó chọn `Dễ/Vừa/Khó`.
- Set `GameDifficulty.Current`, rồi load `Quiz` hoặc `NhapTen`.
- `GoCauTaoMayBay()` load scene cấu tạo.

`SceneTransitionLoader`:

- Prewarm prefab loading mặc định `Resources/Loading Screens/Standard`.
- Nếu Loading Screen Studio không load được prefab, fallback `SceneManager.LoadScene`.
- Ép `Time.timeScale = 1` và `Application.backgroundLoadingPriority = High` trước khi chuyển scene.

---

## 11. UI, Font, Quốc Kỳ, Phù Hiệu

UI chính:

- Text: TextMeshPro.
- Controls: Modern UI Pack.
- Loading scene transition: Loading Screen Studio.
- Settings/options package: Kamgam Settings Generator đang nằm trong project như third-party dependency.

Font:

- `GlobalFontOverride` tự tạo singleton trước khi scene load.
- Load legacy font từ `Resources/Fonts/Lato-Black`.
- Tạo `TMP_FontAsset` runtime dynamic tên `Runtime Lato-Bold`.
- Tự apply cho TMP và legacy `Text` khi scene load, và có API `GlobalFontOverride.Apply(root)` cho prefab sinh runtime.

Resources app:

| Tài nguyên | Đường dẫn | Số lượng hiện tại |
| --- | --- | ---: |
| Font runtime | `Assets/Assets/Resources/Fonts` | 2 font (`Lato-Black.ttf`, `Lato-Bold.ttf`) |
| Cờ quốc gia | `Assets/Assets/Resources/Flags` | 255 sprite file |
| Phù hiệu máy bay | `Assets/Assets/Resources/PhuHieuMayBay` | 28 sprite file |

`FlagsListRenderer_FromResources`:

- Nhận `countriesJson` dạng TextAsset.
- Load sprite từ `Resources/Flags/{code}`.
- Preload sprite theo batch `preloadPerFrame`.
- Render list theo batch `itemsPerFrame`.
- Có pool item UI.

`PhuHieuMayBayListRender`:

- Nhận `phuHieuJson` dạng TextAsset.
- Load sprite từ `Resources/PhuHieuMayBay/{code}`.
- Render/pool item tương tự flags.

---

## 12. Scripts Tự Viết

| Script | Vai trò |
| --- | --- |
| `Aircraft/AircraftData.cs` | ScriptableObject chứa tên, loại, address, prefab/model, góc spawn, mô tả |
| `Aircraft/AircraftButtonList.cs` | Render danh sách máy bay và spawn model ở scene cấu tạo |
| `Aircraft/CTMBBootstrap.cs` | Bootstrap scene cấu tạo, bật dần camera/light/canvas/script |
| `Aircraft/ThreePointLighting.cs` | Tạo fill/rim directional light runtime |
| `AircraftGameplayController.cs` | Base controller cho Quiz/Nhập tên: pool, order, Addressables, timer, score, popup |
| `Camera/AutoFitCameraToSpawnedPlane.cs` | Camera orbit/pan/zoom, auto-fit model và lock theo độ khó |
| `GameDifficulty.cs` | Static state độ khó và khoảng cách camera |
| `GlobalFontOverride.cs` | Ép font runtime toàn app |
| `SceneTransitionLoader.cs` | Wrapper chuyển scene qua Loading Screen Studio |
| `Login/LocalLoginController.cs` | Đăng nhập cục bộ, notification, chuyển MainMenu |
| `Login/AppVersionDisplay.cs` | Hiển thị `Application.version` |
| `MainMenu/MenuController.cs` | Điều hướng menu, chọn chế độ/độ khó |
| `MainMenu/SettingsPopupController.cs` | Popup settings, mô tả máy bay, notification lỗi |
| `MainMenu/AddressablePrewarm.cs` | Initialize Addressables catalog ở MainMenu |
| `MainMenu/Logo3DRotate.cs` | Xoay logo UI quanh trục Y mà giữ vị trí |
| `MainMenu/SceneReadySignal.cs` | Static set/check scene ready |
| `MainMenu/VFXRain.cs` | Spawn particle rain trước camera và scale theo frustum |
| `Quiz/QuizBootstrap.cs` | Tắt controller, preload model đầu tiên, bật Quiz khi start |
| `Quiz/QuizUIController.cs` | Gameplay trắc nghiệm |
| `NhapTen/NhapTenBootstrap.cs` | Tắt controller, preload model đầu tiên, bật Nhập tên khi start |
| `NhapTen/NhapTenUIController.cs` | Gameplay nhập tên |
| `QuocKy/FlagsListRenderer_FromResources.cs` | Render danh sách cờ quốc gia |
| `PhuHieu/PhuHieuListRender.cs` | Render danh sách phù hiệu máy bay |
| `LSSLoadingScreenManagerLegacy.cs` | Stub giữ serialized data prefab LSS cũ |
| `LSSLoadingScreenUILegacy.cs` | Stub giữ serialized data prefab LSS cũ |

Editor/tool scripts:

| Script | Menu/Chức năng |
| --- | --- |
| `Assets/Editor/TextToTMPConverter.cs` | `Tools/Convert Text to TMP in Current Scene` |
| `Assets/Editor/ScenesMenu_Generated.cs` | Menu mở scene, auto-generated |
| `Scripts/Editor/ScenesMenu.cs` | Generate menu `Scene/*` từ Build Settings |
| `Scripts/Editor/AircraftWebGLOptimizer.cs` | Chuẩn bị Addressables/WebGL cho model |
| `Scripts/Editor/BatchSetFontLatoBlack.cs` | Batch đổi font TMP trong scene/prefab UI |
| `Scripts/Editor/FixSkyboxSetup.cs` | Rebuild/gán skybox panoramic |
| `Scripts/Editor/SetupSkyboxReplaceSky3D.cs` | Tạo skybox material, thay Sky3D bằng skybox |

---

## 13. Third-Party Dependencies

`Packages/manifest.json` đang khai báo các dependency nổi bật:

- `com.unity.addressables: 1.22.3`
- `com.unity.textmeshpro: 3.0.7`
- `com.unity.ugui: 1.0.0`
- `com.unity.shadergraph: 14.0.12`
- `com.unity.postprocessing: 3.4.0`
- `com.unity.cloud.gltfast: file:com.unity.cloud.gltfast`
- `org.khronos.unitygltf: 2.19.5` qua registry Needle
- Modern UI Pack trong `Assets/Assets/GUI/Modern UI Pack`
- Loading Screen Studio trong `Assets/Assets/GUI/Loading Screen Studio`
- Kamgam Settings Generator trong `Assets/Assets/GUI/Kamgam/SettingsGenerator`

Không nên sửa trực tiếp source third-party nếu không cần. Logic app nằm chủ yếu ở `Assets/Scripts`, `Assets/Editor`, `Assets/Prefabs`, `Assets/Scenes`, `Assets/Prefabs/MayBay` và `Assets/AddressableAssetsData`.

---

## 14. Build Và Tối Ưu WebGL

Quality `WebGL Optimized`:

- `pixelLightCount: 1`
- `shadows: 1`, shadow resolution thấp, `shadowDistance: 25`
- `antiAliasing: 0`
- `vSyncCount: 0`
- `lodBias: 0.7`
- `streamingMipmapsActive: 1`
- `streamingMipmapsMemoryBudget: 256`
- `streamingMipmapsRenderersPerFrame: 256`
- `streamingMipmapsMaxFileIORequests: 512`
- `asyncUploadBufferSize: 16`

Build flow khuyến nghị:

1. Mở Unity 2022.3.62f1.
2. Chạy `Tools/Nhan Dang May Bay/WebGL Optimizer/Prepare 1-2-3 Safe`.
3. Build Addressables: Clean Build rồi New Build nếu vừa đổi model/address.
4. Build Player WebGL/Standalone theo mục tiêu.
5. Test các scene: Login, MainMenu, CauTaoMayBay, Quiz, NhapTen.

Khi build WebGL, preprocessor đã tự chạy `PrepareSafe(showDialog: false)`, nhưng vẫn nên chạy thủ công trước khi bàn giao để dễ thấy số entry/address được cập nhật.

---

## 15. Checklist Khi Thêm Máy Bay

1. Thêm model vào đúng nhóm dưới `Assets/Prefabs/MayBay`.
2. Tạo hoặc cập nhật `AircraftData`.
3. Điền `aircraftName` đúng format đáp án mong muốn.
4. Điền `category` theo nhóm đang dùng: `Chiến đấu`, `UAV`, `Vận tải`, `Trực thăng`, `Ném bom`, `Trinh sát`, `Dân sự`.
5. Gán `prefab` hoặc imported model.
6. Điền `description` để popup mô tả không rỗng.
7. Chạy `Prepare 1-2-3 Safe` để cập nhật `address` và Addressables group.
8. Gán `AircraftData` vào list tương ứng trong scene/prefab nếu chưa có.
9. Test ở `CauTaoMayBay`, `Quiz`, `NhapTen`.

---

## 16. Checklist Inspector Quan Trọng

Quiz/Nhập tên:

- `canvasStartRoot`
- `loadingRoot`, `loadingFill`, `loadingTextTMP`
- `aircraftSpawner`
- `orbitController`
- `aircraftList`
- Header text: `txtCurrentIndexGreen`, `txtTotalWhite`, `txtScoreNumber`
- Timer: `txtTime`, `imgProgressFill`
- Rules: `secondsPerQuestion=10`, `maxQuestionsPerRound=10`
- Final popup: `finalPopupRoot`, `txtFinalScoreRatio`, `txtFinalRank`, stars
- Detailed popup: `detailedPopupRoot` hoặc để script runtime tạo
- Final buttons: menu/restart/exit/end test
- Notification manager/object/icon/background

Quiz riêng:

- `canvasQuizRoot`
- `txtA`, `txtB`, `txtC`, `txtD`
- `btnA`, `btnB`, `btnC`, `btnD`

Nhập tên riêng:

- `inputAnswer`
- `imgAnswer`
- `imgAnswerCheck`
- `txtCorrectAnswer`
- `showCorrectAnswerOnWrong`

Cấu tạo máy bay:

- `CTMBBootstrap`: start/loading roots, camera/light/sky/canvas, heavy scripts
- `AircraftButtonList`: `aircrafts`, `contentList`, `aircraftButtonPrefab`, `loadingBarRoot`, `loadingSlider`, `loadingText`, `orbitController`
- `SettingsPopupController`: popup root, aircraft features popup, description TMP, `aircraftList`

Login:

- Username/password input
- Remember toggle
- Notification refs
- `fixedUsername`, `fixedPassword`
- `nextSceneName=MainMenu`

---

## 17. Lỗi Thường Gặp

**Model không load trong Quiz/Nhập tên**  
Kiểm tra `AircraftData.address`, Addressables group, build Addressables và `useAddressables`. Nếu address rỗng, controller fallback theo `prefab.name`, có thể không khớp group.

**Bảng điểm báo đúng nhưng điểm 0**  
Logic hiện tại đã sửa: điểm tính theo chỉ tiêu giây (mục 6). Nếu vẫn 0, kiểm tra build đang dùng đúng file `AircraftGameplayController.cs` mới và không có assembly/cache cũ.

**Header score không khớp tổng điểm**  
Đây là thiết kế hiện tại: header hiển thị số câu đúng (`_correctCount`). Tổng điểm nằm trong bảng chi tiết/final popup (`_score`).

**Popup mô tả không hiện nội dung**  
`SettingsPopupController` tìm object dưới `AircraftSpawner` có suffix `_WRAPPER`, strip tên rồi match với `AircraftData.aircraftName` hoặc `prefab.name`. Kiểm tra wrapper, `aircraftList` và `description`.

**Cờ/phù hiệu không render**  
Kiểm tra TextAsset JSON được gán trong Inspector, sprite nằm đúng dưới `Assets/Assets/Resources/Flags` hoặc `Assets/Assets/Resources/PhuHieuMayBay`, và code trong JSON khớp tên sprite.

**Font không đúng**  
Kiểm tra `Assets/Assets/Resources/Fonts/Lato-Black.ttf`. `GlobalFontOverride` cần font này để tạo TMP font runtime.

**Loading treo sau khi bấm bắt đầu**  
Kiểm tra `_firstSpawnReady`, Addressables load status, `aircraftSpawner`, model đầu tiên trong `_order`, và `safeTimeout=20s` trong `BeginFlowRoutine`.

**Memory tăng khi đổi nhiều model**  
Các controller có release Addressables handle trong `DestroyCurrentInstanceStrong()` và `ReleasePrefetchedModel()`. Nếu leak, kiểm tra object có bị instantiate ngoài controller hay không.

---

## 18. Ghi Chú Bảo Trì

- Không commit các thư mục sinh bởi Unity như `Library`, `Temp`, `Logs`, `UserSettings`.
- `.csproj` và `.sln` có thể được Unity sinh lại; nguồn thật là `Assets`, `Packages`, `ProjectSettings`.
- Khi sửa scene/prefab, kiểm tra dirty state kỹ vì Unity YAML rất dễ có thay đổi phụ.
- Khi sửa logic chấm điểm, cập nhật cả `AircraftGameplayController`, tài liệu này và test cả `Quiz` lẫn `NhapTen`.
- Khi sửa Addressables hoặc model, chạy lại optimizer và build Addressables trước khi build Player.
