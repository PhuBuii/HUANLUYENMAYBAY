# HƯỚNG DẪN CHI TIẾT UNITY - APP NHẬN DẠNG MÁY BAY

> Tài liệu dành cho PO, lập trình viên Unity và người bảo trì dự án.  
> Được rà soát theo source code hiện tại ngày 20/07/2026.  
> Unity: 2022.3.62f1. Product version: 2.0.0.  
> Phạm vi: logic app tự viết trong `Assets/Scripts`, editor tools trong `Assets/Editor` và `Assets/Scripts/Editor`, các scene/prefab/Addressables liên quan.

## 1. Mục Tiêu Của Ứng Dụng

App "Ứng dụng CNTT trong nhận dạng máy bay" là ứng dụng Unity dùng để học tập, quan sát và kiểm tra khả năng nhận dạng máy bay bằng mô hình 3D.

Người dùng có thể:

- Đăng nhập cục bộ.
- Vào menu chính để chọn chức năng.
- Xem danh sách máy bay, spawn mô hình 3D và đọc mô tả/tính năng.
- Làm bài nhận dạng theo hình thức trắc nghiệm.
- Làm bài nhận dạng theo hình thức nhập tên.
- Xem bảng điểm chi tiết và popup tổng kết.
- Xem danh sách quốc kỳ/phù hiệu từ tài nguyên `Resources`.

Về mặt kỹ thuật, app được tổ chức quanh 4 trục chính:

- `AircraftData`: dữ liệu trung tâm cho từng máy bay.
- Addressables: nạp model máy bay theo nhu cầu, đặc biệt quan trọng với WebGL.
- `AircraftGameplayController`: controller base dùng chung cho Quiz và Nhập Tên.
- `AutoFitCameraToSpawnedPlane`: camera orbit/pan/zoom và auto-fit model 3D.

## 2. Cấu Trúc Project Đáng Chú Ý

| Khu vực | Vai trò |
| --- | --- |
| `Assets/Scenes` | 5 scene build: Login, MainMenu, CauTaoMayBay, Quiz, NhapTen |
| `Assets/Scripts` | Toàn bộ script gameplay/app tự viết |
| `Assets/Scripts/Editor` | Tool editor riêng của dự án |
| `Assets/Editor` | Tool editor tạo menu scene và convert Text sang TMP |
| `Assets/Prefabs/MayBay` | `AircraftData` và prefab/model máy bay |
| `Assets/AddressableAssetsData` | Cấu hình Addressables, group model WebGL |
| `Assets/Assets/Resources` | Font, flags, phù hiệu và loading resources |
| `Assets/Assets/GUI` | Third-party UI packages: Modern UI Pack, Loading Screen Studio, Kamgam Settings |
| `Packages/manifest.json` | Unity packages: Addressables, TMP, UGUI, ShaderGraph, PostProcessing, glTFast |
| `ProjectSettings` | Product name, build scenes, quality, WebGL settings |

Không nên sửa trực tiếp source third-party trong `Assets/Assets/GUI` nếu không bắt buộc. Logic của app nằm chủ yếu trong `Assets/Scripts`, `Assets/Prefabs/MayBay`, `Assets/Scenes` và `Assets/AddressableAssetsData`.

## 3. Thông Tin Project Settings

| Mục | Giá trị hiện tại |
| --- | --- |
| Unity Editor | `2022.3.62f1` |
| Company name | `cTT.PTM.Lu77.QK7` |
| Product name | `ỨNG DỤNG CNTT TRONG NHẬN DẠNG MÁY BAY` |
| Bundle version | `2.0.0` |
| Default screen | `1600 x 900` |
| Web default screen | `960 x 600` |
| WebGL compression format | `1` |
| Quality chính cho WebGL | `WebGL Optimized` |
| Addressables model group | `Aircraft Models WebGL - Pack Separately` |
| Số `m_Address` trong model group | `104` |

Build Settings đang bật 5 scene:

| Thứ tự | Scene | Đường dẫn | Vai trò |
| --- | --- | --- | --- |
| 1 | Login | `Assets/Scenes/Login.unity` | Đăng nhập cục bộ |
| 2 | MainMenu | `Assets/Scenes/MainMenu.unity` | Menu chính và chọn chế độ |
| 3 | CauTaoMayBay | `Assets/Scenes/CauTaoMayBay.unity` | Xem tính năng, cấu tạo, mô tả máy bay |
| 4 | Quiz | `Assets/Scenes/Quiz.unity` | Kiểm tra trắc nghiệm |
| 5 | NhapTen | `Assets/Scenes/NhapTen.unity` | Kiểm tra bằng cách nhập tên |

## 4. Luồng Người Dùng Tổng Quát

```mermaid
flowchart TD
    A["Mở app"] --> B["Login"]
    B --> C{"Đúng tài khoản?"}
    C -- "Sai" --> B
    C -- "Đúng" --> D["MainMenu"]
    D --> E["Cấu Tạo Máy Bay"]
    D --> F["Nhận Dạng Máy Bay"]
    F --> G{"Chọn hình thức"}
    G -- "Trắc nghiệm" --> H["Chọn độ khó"]
    G -- "Nhập tên" --> I["Chọn độ khó"]
    H --> J["Quiz"]
    I --> K["NhapTen"]
    J --> L["Bảng điểm chi tiết"]
    K --> L
    L --> M["Final popup"]
    M --> D
```

## 5. Dữ Liệu Máy Bay - `AircraftData`

File script: `Assets/Scripts/Aircraft/AircraftData.cs`

`AircraftData` là `ScriptableObject` trung tâm. Mỗi máy bay trong ứng dụng nên có một asset `.asset` dưới `Assets/Prefabs/MayBay`.

| Field | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `aircraftName` | `string` | Tên hiển thị và đáp án đúng trong Quiz/Nhập Tên |
| `category` | `string` | Nhóm máy bay, dùng để sinh đáp án sai hợp lý trong Quiz |
| `address` | `string` | Addressables address, hiện đang dùng đường dẫn asset |
| `prefab` | `GameObject` | Reference model/prefab trong Editor; khi build non-editor field này là `NonSerialized` |
| `spawnEuler` | `Vector3` | Góc xoay spawn mặc định, default `(-90, 0, 0)` |
| `description` | `string` | Mô tả/tính năng hiện trong popup Cấu Tạo Máy Bay |

Lưu ý quan trọng:

- `prefab` chỉ tồn tại trong Editor. Khi build, logic runtime không nên phụ thuộc vào reference này nếu đang dùng WebGL/Addressables.
- `address` phải khớp với entry trong Addressables group.
- `description` nên có nội dung đầy đủ, vì popup mô tả lấy trực tiếp từ field này.
- Tên `aircraftName` là đáp án chuẩn, nên thống nhất cách viết: `F-16A`, `Su-30`, `B-52`, v.v.

## 6. Addressables Và Nạp Model

Group chính:

`Assets/AddressableAssetsData/AssetGroups/Aircraft Models WebGL - Pack Separately.asset`

Schema liên quan:

`Assets/AddressableAssetsData/AssetGroups/Schemas/Aircraft Models WebGL - Pack Separately_BundledAssetGroupSchema.asset`

Cấu hình đáng chú ý:

| Mục | Giá trị |
| --- | --- |
| `m_IncludeInBuild` | `1` |
| `m_BundleMode` | `1`, Pack Separately |
| `m_BundleNaming` | `2`, OnlyHash |
| Label chung | `aircraft-model` |
| Category labels | `aircraft-my`, `aircraft-trung-quoc`, `aircraft-nga`, `aircraft-nuoc-khac`, `aircraft-dan-su`, `aircraft-uav`, `aircraft-other` |

Thứ tự resolve address trong runtime:

1. Nếu `AircraftData.address` không rỗng, dùng field này.
2. Nếu `tryGetAddressFromAircraftData` bật, dùng reflection tìm field/property `address` hoặc `Address`.
3. Nếu `addressByPrefabName` bật và có `prefab`, fallback sang `prefab.name`.
4. Nếu Addressables thất bại hoặc không bật `useAddressables`, fallback sang `Instantiate(prefab)` khi reference còn tồn tại.

Tool quan trọng:

- Menu: `Tools/Nhan Dang May Bay/WebGL Optimizer/Prepare 1-2-3 Safe`
- Hàm: `AircraftWebGLOptimizer.PrepareSafe()`
- Build preprocessor: `AircraftWebGLOptimizerBuildPreprocessor.OnPreprocessBuild()`

Tool này tự động:

- Quét tất cả `AircraftData` trong `Assets/Prefabs/MayBay`.
- Ghi `data.address = AssetDatabase.GetAssetPath(data.prefab)`.
- Tạo/di chuyển entry vào Addressables group model.
- Gắn label `aircraft-model` và label theo nhóm thư mục.
- Xóa các legacy folder entries bằng GUID cũ để tránh bundle quá lớn.

## 7. Độ Khó Và Camera

File script: `Assets/Scripts/GameDifficulty.cs`

| Level | Khoảng cách thực tế | Điều khiển camera |
| --- | ---: | --- |
| `Easy` | 25 m | Cho xoay và zoom |
| `Medium` | 50 m | Cho xoay, khóa zoom |
| `Hard` | 100 m | Khóa xoay và zoom |
| `None` | fallback 50 m | Không áp dụng logic độ khó |

Góc nhìn được random từ 4 yaw cố định:

- `0`
- `90`
- `45`
- `-45`

Trong `AircraftGameplayController.PostSpawnAdjust()`, sau khi model được spawn và auto-fit, controller gọi:

```csharp
orbitController.SetDifficultyView(
    orbitController.RealMetersToUnits(GameDifficulty.CameraDistanceMeters),
    GameDifficulty.RandomViewYaw()
);
```

Sau đó khóa/mở input tùy độ khó:

- Easy: `LockInput(false, false)`
- Medium: `LockInput(false, true)`
- Hard: `LockInput(true, true)`

## 8. Camera 3D - `AutoFitCameraToSpawnedPlane`

File script: `Assets/Scripts/Camera/AutoFitCameraToSpawnedPlane.cs`

Script này cần được gắn trên `Camera`, vì có `[RequireComponent(typeof(Camera))]`.

Chức năng chính:

- Nhận target model qua `SetTarget()`.
- Tự tính bounds của renderer để đặt pivot.
- Auto-fit khoảng cách camera sao cho model nằm gọn trong khung hình.
- Orbit bằng chuột trái.
- Pan bằng chuột phải.
- Zoom bằng mouse wheel.
- Bỏ qua `ParticleSystemRenderer`, `TrailRenderer`, `LineRenderer` khi tính bounds.
- Đổi khoảng cách mét thực tế sang Unity units để phục vụ độ khó.
- Dịch model sang vùng còn lại khi popup mô tả mở.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `Awake()` | Cache camera, lấy yaw/pitch hiện tại, khởi tạo distance |
| `SetTarget(GameObject model, bool requestAutoFit)` | Gắn target mới; nếu `requestAutoFit` thì ép LateUpdate fit lại |
| `SetTarget(GameObject model)` | Overload cũ, giữ tương thích với code gọi cũ |
| `LateUpdate()` | Kiểm tra target đổi, auto-fit nếu cần, xử lý input, smooth yaw/pitch/distance/pan và apply camera |
| `HandleInput()` | Đọc mouse input, orbit/pan/zoom; dừng lại nếu pointer đang trên UI |
| `ApplyCamera()` | Tính vị trí camera từ pivot, yaw, pitch, distance và pan offset |
| `AutoFit(GameObject model)` | Tính bounds hợp lệ, pivot, radius và distance fit theo FOV |
| `IsFinite(Vector3 v)` | Lọc bounds NaN/Infinity |
| `ForceAutoFitNow()` | Gọi `AutoFit()` ngay lập tức và đánh dấu instance đã fit |
| `CenterInScreenRegion(float popupLeftPx, float screenWidth)` | Pan camera để model nằm giữa vùng màn hình còn lại khi popup bên phải mở |
| `SetDifficultyView(float distance, float yaw, float pitch = 0f)` | Đặt góc/khoảng cách cố định theo độ khó |
| `RealMetersToUnits(float realMeters)` | Đổi mét thực tế sang Unity units dựa trên radius sau auto-fit |
| `LockInput()` | Khóa cả orbit và zoom |
| `LockInput(bool orbitLocked, bool zoomLocked)` | Khóa riêng orbit/zoom |
| `UnlockInput()` | Mở orbit và zoom |
| `SetPanOffset(Vector3 worldOffset)` | Đặt pan target theo world offset |
| `IsPointerOverUI()` | Kiểm tra pointer có đang trên UI không |

## 9. Base Gameplay - `AircraftGameplayController`

File script: `Assets/Scripts/AircraftGameplayController.cs`

Đây là lớp base cho:

- `QuizUIController_TMP`
- `NhapTenUIController`

Nó xử lý các phần dùng chung:

- Canvas start/loading.
- Pool câu hỏi và thứ tự random.
- Spawn model bằng Addressables hoặc prefab fallback.
- Auto-scale model.
- Gắn camera target.
- Timer.
- Điểm và số câu đúng.
- Mảng trạng thái từng câu.
- Notification Modern UI Pack.
- Bảng điểm chi tiết runtime.
- Final popup.
- Nút Home/Restart/Exit/End Test.
- Preload model đầu tiên.
- Release Addressables handle.

### 9.1. State quan trọng

| Biến | Ý nghĩa |
| --- | --- |
| `_pool` | Danh sách `AircraftData` hợp lệ sau khi lọc |
| `_order` | Thứ tự câu hỏi đã random |
| `_qIndex` | Câu hiện tại |
| `_score` | Tổng điểm theo tốc độ trả lời |
| `_correctCount` | Số câu đúng |
| `_timeLeft` | Thời gian còn lại của câu hiện tại |
| `_locked` | Khóa input khi đang loading/đã trả lời/đợi auto next |
| `_chosen` | Câu đã được commit hay chưa |
| `_wasCorrect` | Kết quả đúng/sai từng câu |
| `_timePerQuestion` | Thời gian đã dùng để trả lời từng câu |
| `_pointsPerQuestion` | Điểm từng câu |
| `_aircraftNamePerQuestion` | Tên mục tiêu từng câu |
| `_selectedAnswerPerQuestion` | Đáp án người dùng chọn/nhập |
| `_correctAnswerPerQuestion` | Đáp án đúng |
| `_remainingTimePerQuestion` | Thời gian còn lại khi quay lại câu |
| `_optionsPerQuestion` | 4 option của Quiz từng câu |
| `_revealed` | Trạng thái đã hiện/commit trong Nhập Tên |
| `_enteredText` | Text người dùng đã nhập |
| `_currentInstance` | Model hiện tại |
| `_currentAddrInstantiateHandle` | Handle Addressables instance hiện tại |
| `_preloadHandle` | Handle preload model đầu tiên |

### 9.2. Công thức tính điểm

Hàm: `CalculatePointsByTime(float t)`

```csharp
duration = Mathf.Max(1f, secondsPerQuestion);
bucketDuration = duration / 10f;
points = 10 - Mathf.FloorToInt(timeUsed / bucketDuration);
return Mathf.Clamp(points, 1, 10);
```

Với `secondsPerQuestion = 45`, câu đúng được tính:

| Thời gian trả lời đúng | Điểm |
| --- | ---: |
| `0.0s` đến `< 4.5s` | 10 |
| `4.5s` đến `< 9.0s` | 9 |
| `9.0s` đến `< 13.5s` | 8 |
| `13.5s` đến `< 18.0s` | 7 |
| `18.0s` đến `< 22.5s` | 6 |
| `22.5s` đến `< 27.0s` | 5 |
| `27.0s` đến `< 31.5s` | 4 |
| `31.5s` đến `< 36.0s` | 3 |
| `36.0s` đến `< 40.5s` | 2 |
| `40.5s` đến `45.0s` | 1 |

Câu sai, chưa chọn, chưa nhập hoặc hết giờ: 0 điểm.

### 9.3. Xếp hạng sao

Hàm: `GetStarsByScore(int totalPoints)`

| Điều kiện | Sao | Rank |
| --- | ---: | --- |
| Điểm gần 100% và đúng toàn bộ câu | 3 | `XUẤT SẮC` |
| Điểm >= 80% điểm tối đa | 2 | `KHÁ` |
| Điểm >= 50% điểm tối đa | 1 | `ĐẠT` |
| Còn lại | 0 | `KHÔNG ĐẠT` |

### 9.4. Catalog function của `AircraftGameplayController`

| Function | Vai trò |
| --- | --- |
| `BuildPool()` | Tạo `_pool` từ `aircraftList`, bỏ null và bỏ data không có prefab khi không dùng Addressables |
| `BuildOrder()` | Shuffle index, cắt theo `maxQuestionsPerRound`, khởi tạo tất cả mảng state từng câu |
| `Spawn(AircraftData data)` | Entry spawn chung: dùng Addressables nếu có address, fallback prefab nếu cần |
| `SpawnByInstantiate(GameObject prefab)` | Instantiate prefab vào `aircraftSpawner`, reset transform, set target camera, chạy post adjust |
| `SpawnAddressableRoutine(string address)` | Instantiate Addressables, cập nhật progress, release preload, xử lý fail/success |
| `PostSpawnAdjust()` | Chờ end frame, auto-scale, ForceAutoFit, áp dụng độ khó và khóa/mở camera input |
| `StopActiveModelRoutines()` | Dừng coroutine spawn/post-spawn và reset progress loading model |
| `DestroyCurrentInstanceStrong()` | Release Addressables instance hoặc Destroy prefab instance |
| `AutoScaleDown(GameObject model, float targetMag, bool onlyDown, float minScaleClamp)` | Scale model theo bounds magnitude để vừa khung |
| `ResolveAddress(AircraftData d)` | Lấy address theo field `address`, reflection, hoặc `prefab.name` |
| `TryGetStringMember(object obj, string memberName)` | Reflection lấy field/property string |
| `GetAircraftName(AircraftData d)` | Lấy tên hiển thị/answer: `aircraftName`, `prefab.name`, `data.name`, address fallback |
| `CalculatePointsByTime(float t)` | Tính điểm 1-10 theo tốc độ trả lời |
| `GetStarsByScore(int totalPoints)` | Tính 0-3 sao/rank |
| `StopAutoNext()` | Dừng coroutine auto next và reset `_waitingAutoNext` |
| `UpdateTimerUI()` | Cập nhật text thời gian và fill progress |
| `UpdateScoreUI()` | Cập nhật score header bằng `_correctCount` |
| `UpdateHeaderUI()` | Cập nhật câu hiện tại/tổng câu |
| `SetLoadingUI(float normalized01)` | Cập nhật loading fill và text `LOADING xx%` |
| `SetDetailedPopupActive(bool active)` | Bật/tắt bảng điểm chi tiết |
| `ShowDetailedPopup()` | Wrapper gọi `SetDetailedPopupActive(true)` |
| `HideNotificationImmediate()` | Tắt notification object ngay |
| `OpenNotificationManager_Strong()` | Gọi Modern UI Pack notification bằng reflection và SendMessage |
| `TryInvokeMethod(Component target, string methodName, params object[] args)` | Tìm method phù hợp và invoke an toàn |
| `EnsureDetailedPopupBuilt()` | Tạo popup runtime nếu chưa có, bind references, apply layout |
| `OnDetailedConfirmClicked()` | Đóng bảng điểm chi tiết và mở final popup |
| `ShowFinalPopup()` | Hiện final popup, score ratio, rank, sao, text backup |
| `ApplyStars(int count)` | Tô màu 3 icon sao theo count |
| `BuildDetailedPopupContent()` | Đổ dữ liệu từng câu vào bảng điểm chi tiết |
| `BuildDetailedColumnTexts(int colIndex, int[] rowLineCounts)` | Sinh text từng cột của bảng điểm |
| `WrapText(string text, int maxChars)` | Tách dòng text dài cho cột bảng |
| `BindDetailedPopupReferencesFromHierarchy(GameObject root)` | Tìm/bind các TMP/Button trong popup runtime/prefab |
| `FindComponentInChildrenByName<T>()` | Tìm component con theo tên exact |
| `FindComponentInChildrenByNames<T>()` | Tìm component con theo nhiều tên fallback |
| `ResolveDetailedComponent<T>()` | Ưu tiên component tìm được trong root, fallback current nếu con trong root |
| `IsChildOfRoot(Transform child, Transform root)` | Kiểm tra quan hệ cha-con |
| `RefreshDetailedPopupLayoutNextFrame()` | Rebuild layout sau 1-2 frame để UI tính size đúng |
| `ApplyDetailedPopupLayout()` | Tạo/cấu hình table, viewport, scroll, header, cột, content height |
| `ConfigureDetailedSummaryAndDescription(RectTransform card)` | Cấu hình title và description của popup chi tiết |
| `FindOrCreateDetailedTableRect()` | Tìm hoặc tạo rect table |
| `FindDetailedCardRect()` | Tìm card/panel của popup |
| `FindAncestorRectByName(RectTransform start, string name)` | Tìm RectTransform cha theo tên |
| `FindRectTransformInChildrenByName(GameObject root, string name)` | Tìm RectTransform con theo tên |
| `FindOrCreateChildRect(RectTransform parent, string name)` | Tìm hoặc tạo RectTransform con |
| `EnsureDetailedTableScrollRect(RectTransform viewport, RectTransform content, RectTransform table)` | Gắn `RectMask2D`, `Image`, `ScrollRect` cho bảng |
| `EnsureDetailedTableScrollbar(RectTransform table)` | Tạo scrollbar table nếu cần, hiện code còn tồn tại nhưng scrollRect đang ẩn scrollbar |
| `EnsureDetailedValueColumn(TextMeshProUGUI text, RectTransform content, string name)` | Tạo/bind text cột data |
| `ConfigureDetailedValueText(...)` | Set anchor, size, font, alignment cho cột data |
| `ConfigureDetailedHeader(...)` | Tạo/cấu hình header cột |
| `ConfigureDetailedHeaderDivider(RectTransform table)` | Tạo/cấu hình vạch chia header |
| `GetDetailedRowCount()` | Lấy số dòng bảng điểm |
| `CountTextLines(TMP_Text text)` | Đếm số dòng trong TMP text |
| `CreateDetailedPopupRuntime()` | Tạo toàn bộ popup bảng điểm bằng code runtime |
| `EnsureDetailedPopupHierarchyInEditor()` | Editor-only: đảm bảo popup có trong hierarchy |
| `RebuildDetailedPopupHierarchyInEditor()` | Editor-only: xóa và tạo lại popup runtime trong scene |
| `SetColumnAnchorMaxX(RectTransform t, float newMaxX)` | Chỉnh anchor max X của cột |
| `GetButtonBaseColor(Button btn)` | Lấy màu nền gốc của button |
| `ConfigureFinalPopupButtonVisuals()` | Chuẩn hóa màu/hover/icon cho nút final popup |
| `ResolveFinalPopupButton(Button current, params string[] names)` | Tìm button final popup theo tên fallback |
| `ResolveFinalPopupButtonManager(params string[] names)` | Tìm `ButtonManager` trong final popup |
| `ResolveFinalPopupButtonObject(Button button, ButtonManager manager, params string[] names)` | Tìm object nút để gắn hover feedback |
| `ConfigureFinalCircleButton(Button button, Color normal, Color highlighted, Color pressed)` | Set ColorTint cho button tròn |
| `ConfigureFinalHoverFeedback(...)` | Gắn EventTrigger hover/down/up và scale visual |
| `RemoveFinalHoverEntries(EventTrigger trigger)` | Xóa hover entries cũ để tránh duplicate |
| `AddFinalHoverEntry(...)` | Thêm một EventTrigger entry |
| `SetFinalHoverVisual(...)` | Đổi màu/scale button khi hover/click |
| `ConfigureFinalButtonIconColor(Button button, Color color)` | Đổi màu icon/text con của button |
| `BindEndTestButton()` | Bind `buttonEndTest` của Modern UI Pack vào `UI_EndTest_Call()` |
| `UI_EndTest_Call()` | Virtual stub; subclass override để kết thúc bài |
| `ApplyQuizFontOverride()` | Apply `quizFontOverride` cho TMP con |
| `ApplyFontOverride(TMP_Text text)` | Gắn font/material và mark dirty text |
| `OnMenuClicked()` | Về MainMenu qua loading screen |
| `OnRestartClicked()` | Reload scene hiện tại |
| `OnExitClicked()` | Thoát app hoặc dừng Play Mode trong Editor |
| `ValidateGameplayConfiguration(string context)` | Kiểm tra `_pool` và `_order` hợp lệ |
| `AbortBeginFlowAfterError(string context, string message)` | Báo lỗi trên loading UI, tắt loading, quay về start |
| `InvalidateUiCache()` | Xóa cache/text UI cơ bản để redraw từ đầu |
| `HasPlayableQuestionSet(string context)` | Kiểm tra có câu hỏi cho preload/gameplay |
| `TryResolveAddressForLoad(AircraftData data, out string address)` | Resolve address phục vụ preload |
| `BeginFirstAircraftPreload(string context)` | Build pool/order và preload model đầu tiên bằng Addressables |
| `WaitForFirstAircraftPreload(string context, float progressFrom, float progressTo, float timeoutSeconds)` | Đợi preload xong với timeout, map progress lên loading UI |
| `ReleasePreloadHandle()` | Release handle preload Addressables |
| `IsolateDynamicUiCanvases()` | Virtual stub, hiện tại không làm gì vì detailed popup là overlay riêng |
| `ReleasePrefetchedModel()` | Dừng routine, release preload và release/destroy model hiện tại |

## 10. Scene Quiz

Scripts:

- `Assets/Scripts/Quiz/QuizBootstrap.cs`
- `Assets/Scripts/Quiz/QuizUIController.cs`

Class gameplay: `QuizUIController_TMP : AircraftGameplayController`

### 10.1. Luồng Quiz

1. `QuizBootstrap.Awake()` tắt `quizController` và tắt `sky3D` nếu có.
2. `QuizBootstrap.Start()` chạy warm-up, gọi `quizController.PreloadFirstAircraftAsync()` sau 1 frame.
3. Người dùng bấm Start, `QuizBootstrap.OnStartClicked()` bật controller và gọi `UI_Begin()`.
4. `QuizUIController_TMP.BeginFlowRoutine()` hiện loading, build pool/order, validate, đợi preload, start quiz, đợi model đầu tiên spawn xong.
5. Mỗi câu: spawn model, sinh/restore 4 options, reset màu, cập nhật timer/header.
6. Chọn đáp án: commit state, tính điểm, lock button, tô màu đúng/sai, hiện notification.
7. Sau `notificationDuration`, auto next.
8. Kết thúc: fill câu chưa làm = 0, build bảng điểm chi tiết, sau confirm mới hiện final popup.

### 10.2. Sinh 4 đáp án

Hàm chính: `GenerateOptionsFor(AircraftData correct)`

Nguyên tắc:

- Option đúng là `GetAircraftName(correct)`.
- Lấy pool sai từ `_pool` và loại tên trùng với đáp án đúng.
- Shuffle pool sai.
- Nếu độ khó Easy/Medium và correct có `category`, ưu tiên lấy đáp án sai khác `category`.
- Nếu chưa đủ 3 đáp án sai, fallback lấy các tên khác bất kể category.
- Nếu vẫn không đủ 4 option, thêm placeholder `Mục tiêu thử nghiệm X`.
- Shuffle vị trí 4 option.
- Lưu `_currentCorrectOption`.

### 10.3. Catalog function của `QuizBootstrap`

| Function | Vai trò |
| --- | --- |
| `Awake()` | Tắt controller và Sky3D lúc vào scene để giảm load |
| `Start()` | Chạy warm-up model đầu tiên sau khi scene ổn định |
| `WarmUpFirstAircraft()` | Đợi 1 frame rồi gọi preload trên controller |
| `OnStartClicked()` | Tắt popup start, bật sky nếu cần, bật controller và gọi `UI_Begin()` |
| `EnableSkyLater()` | Đợi một số frame rồi bật Sky3D để tránh spike |

### 10.4. Catalog function của `QuizUIController_TMP`

| Function | Vai trò |
| --- | --- |
| `Awake()` | Khởi tạo màu button, bind A/B/C/D, bind final buttons, build popup, resolve refs, set scene state |
| `Start()` | Nếu không cần click start thì gọi `UI_Begin()` |
| `OnDestroy()` | Release prefetched/current Addressables model |
| `OnValidate()` | Editor-only: resolve refs, đảm bảo popup chi tiết, apply font |
| `Update()` | Đếm ngược timer, cập nhật UI, xử lý hết giờ |
| `ApplyEnterSceneState()` | Bật/tắt canvas start/gameplay/loading/final, khóa input, reset timer UI |
| `PreloadFirstAircraftAsync()` | Gọi preload model đầu tiên trong base |
| `UI_Begin()` | Chống double start, bật coroutine begin flow |
| `BeginFlowRoutine()` | Loading flow: build pool/order, validate, wait preload, start quiz, đợi first spawn |
| `StartQuiz()` | Reset score/index/state và load câu đầu |
| `LoadQuestion(int qIndex)` | Dừng auto next, clamp index, spawn model, prepare options, restore state, update UI |
| `PrepareOptionsForQuestion(AircraftData data, int questionIndex)` | Restore options nếu đã có, nếu chưa thì generate mới |
| `HasStoredOptions(int questionIndex)` | Kiểm tra options của câu đã được lưu chưa |
| `StoreCurrentOptions(int questionIndex)` | Lưu 4 option và index đáp án đúng cho câu |
| `RestoreStoredOptions(int questionIndex)` | Khôi phục options đã lưu khi quay lại câu |
| `ApplyLoadedQuestionState(int questionIndex)` | Phục hồi timer/lock/màu nếu câu đã trả lời |
| `IsQuestionAnswered(int questionIndex)` | Kiểm tra `_chosen[index] == 1` |
| `RestoreAnsweredQuestionVisuals(int questionIndex)` | Tô lại đáp án đã chọn hoặc chỉ highlight đúng |
| `GenerateOptionsFor(AircraftData correct)` | Tạo 4 đáp án theo logic category/độ khó |
| `ApplyOptionsToUI()` | Đổ `_currentOptions` vào `txtA/B/C/D` |
| `OnOptionClicked(int i)` | Commit đáp án, tính điểm, cập nhật score, lock, notification |
| `UI_Next()` | Nếu chưa trả lời thì đánh sai; nếu hết câu thì finish; ngược lại load câu sau |
| `UI_Prev()` | Quay lại câu trước nếu hợp lệ |
| `UI_EndTest_Call()` | Kết thúc bài ngay, fill câu chưa làm, mở bảng điểm |
| `FillUnansweredQuestionsWithZeroLocal()` | Gán các câu chưa làm là `Chưa chọn`/0 điểm và tính lại số đúng |
| `MarkUnchosenAsWrongAndHighlightCorrect()` | Commit câu chưa chọn là sai và highlight đáp án đúng |
| `HighlightResult(int chosenIndex, bool isCorrect)` | Tô màu đáp án đã chọn và đáp án đúng nếu sai |
| `HighlightCorrectOptionOnly()` | Tô màu đáp án đúng |
| `ResetOptionColors()` | Đưa A/B/C/D về màu gốc |
| `SetOptionColor(int index, Color c)` | Đổi màu image của button option |
| `LockAnswers(bool locked)` | Khóa/mở 4 button đáp án |
| `ShowNotiAndAutoNext(NotiKind kind)` | Hiện notification, khóa input, bật coroutine auto next |
| `AutoNextAfterDuration()` | Đợi notificationDuration rồi sang câu sau hoặc finish |
| `FinishQuizAndShowPopup()` | Dừng auto next, lock, fill câu chưa làm, mở bảng điểm |
| `ShowNotification(NotiKind kind)` | Set title/màu/icon notification và gọi manager |
| `ResolveQuizRuntimeReferences()` | Tìm `AircraftSpawner`, bind nút confirm bảng điểm |

## 11. Scene Nhập Tên

Scripts:

- `Assets/Scripts/NhapTen/NhapTenBootstrap.cs`
- `Assets/Scripts/NhapTen/NhapTenUIController.cs`

Class gameplay: `NhapTenUIController : AircraftGameplayController`

### 11.1. Luồng Nhập Tên

Luồng gần giống Quiz, nhưng người dùng trả lời bằng `TMP_InputField`.

1. `NhapTenBootstrap.Awake()` tắt controller.
2. `Start()` preload model đầu tiên sau 1 frame.
3. `OnStartClicked()` tắt popup start, bật controller và gọi `UI_Begin()`.
4. `BeginFlowRoutine()` tìm canvas gameplay quanh input, tắt trong lúc loading, build pool/order, wait preload, start quiz.
5. Mỗi câu: spawn model, reset input, set đáp án đúng `_currentCorrectName`, lock/mở input theo state.
6. Khi submit input: normalize answer, so sánh với tên đúng đã normalize.
7. Đúng thì tính điểm theo thời gian; sai thì 0 điểm và có thể hiện đáp án đúng.
8. Next khi chưa nhập sẽ commit là sai.
9. End Test fill tất cả câu chưa làm = `Chưa nhập`/0 điểm.

### 11.2. Chuẩn hóa đáp án

Hàm: `NormalizeAnswer(string s)`

Logic:

```csharp
return s.Replace("-", "")
        .Replace(" ", "")
        .Replace(".", "")
        .Trim()
        .ToLower();
```

Ví dụ các chuỗi sau được xem là trùng nhau:

- `Su-30`
- `Su30`
- `Su 30`
- `su.30`

Lưu ý: hàm này chưa bỏ dấu tiếng Việt và chưa bỏ ký tự `_`. Nếu sau này có đáp án có dấu/underscore, nên mở rộng normalize.

### 11.3. Catalog function của `NhapTenBootstrap`

| Function | Vai trò |
| --- | --- |
| `Awake()` | Tắt controller lúc scene mới load |
| `Start()` | Chạy warm-up model đầu tiên |
| `WarmUpFirstAircraft()` | Đợi 1 frame rồi gọi preload |
| `OnStartClicked()` | Tắt popup start, bật controller, gọi `UI_Begin()` |

### 11.4. Catalog function của `NhapTenUIController`

| Function | Vai trò |
| --- | --- |
| `Awake()` | Cache màu input, bind listeners, build popup, resolve refs, set scene state |
| `Start()` | Tắt final popup, ẩn correct answer, auto begin nếu không require start |
| `OnDestroy()` | Release Addressables/preloaded model |
| `OnValidate()` | Editor-only: resolve refs, đảm bảo popup, apply font |
| `Update()` | Đếm ngược timer, update UI, xử lý hết giờ |
| `ApplyEnterSceneState()` | Bật/tắt start/loading, lock input, reset UI |
| `PreloadFirstAircraftAsync()` | Gọi preload model đầu tiên |
| `UI_Begin()` | Chống double start và bật begin flow |
| `BeginFlowRoutine()` | Loading flow riêng cho Nhập Tên, tìm canvas gameplay từ input |
| `StartQuiz()` | Reset score/state và load câu đầu |
| `LoadQuestion(int qIndex)` | Spawn model, set đáp án đúng, reset visual, restore state |
| `UI_Prev()` | Gọi `PrevQuestion()` |
| `UI_Next()` | Gọi `NextQuestion()` |
| `UI_Restart()` | Gọi `OnRestartClicked()` base |
| `PrevQuestion()` | Quay lại câu trước |
| `NextQuestion()` | Nếu chưa submit thì commit sai; nếu đã submit thì show notification và sang câu |
| `GoNextAfterNoti()` | Sau notification, sang câu sau hoặc finish |
| `UI_EndTest_Call()` | Kết thúc bài, đóng popup end test, fill câu chưa làm, mở bảng điểm |
| `FillUnansweredQuestionsWithZeroLocal()` | Gán câu chưa làm là `Chưa nhập`/0 điểm, tính lại số đúng |
| `CloseEndTestPopup()` | Tìm ancestor tên `Popup` của nút End Test và tắt |
| `FindAncestorByName(Transform child, string name)` | Tìm parent theo tên |
| `BindAllListenersOnce()` | Bind submit input và nút final |
| `OnAnswerSubmitted(string value)` | Gọi `TryCheckAnswerAndNotify()` |
| `TryCheckAnswerAndNotify(string raw)` | Commit câu trả lời, normalize, so sánh, tính điểm, update visual/noti |
| `CommitUnansweredAsWrong()` | Commit câu chưa nhập là sai khi hết giờ/next |
| `NormalizeAnswer(string s)` | Bỏ `-`, space, `.`, lower-case |
| `RestoreIfAlreadyAnswered()` | Khi quay lại câu đã làm, đổ lại text và visual |
| `LockInput(bool locked)` | Khóa/mở input, auto focus khi mở |
| `CacheDefaultColors()` | Lưu màu gốc của input/image |
| `ResetAnswerVisual()` | Reset text và màu input theo state |
| `ApplyResultVisual(bool isCorrect)` | Đổi màu input/check icon đúng/sai |
| `HideCorrectAnswer()` | Ẩn text đáp án đúng |
| `ShowCorrectAnswerNow()` | Hiện `_currentCorrectName` |
| `ShowNotiAndAutoNext(NotiKind kind)` | Hiện notification và bật auto next |
| `AutoNextAfterDuration()` | Đợi notification rồi gọi `GoNextAfterNoti()` |
| `FinishQuizAndShowPopup()` | Lock input, fill câu chưa làm, mở bảng điểm |
| `ShowNotification(NotiKind kind)` | Set title/màu/icon notification |
| `ResolveNhapTenRuntimeReferences()` | Tìm `AircraftSpawner`, bind confirm bảng điểm |

## 12. Scene Cấu Tạo Máy Bay

Scripts chính:

- `Assets/Scripts/Aircraft/CTMBBootstrap.cs`
- `Assets/Scripts/Aircraft/AircraftButtonList.cs`
- `Assets/Scripts/MainMenu/SettingsPopupController.cs`

### 12.1. Luồng Cấu Tạo Máy Bay

1. `CTMBBootstrap.Awake()` tắt các object nặng: camera, light, sky, canvas cấu tạo, heavy scripts.
2. Người dùng bấm Start, `CTMBBootstrap.OnStartClicked()` chạy `BootSequence()`.
3. BootSequence bật lần lượt sky, light, camera, canvas, heavy scripts và cập nhật fake loading.
4. `AircraftButtonList.OnEnable()` resolve refs và render list button.
5. Nếu scene chưa có máy bay dưới `AircraftSpawner`, list đầu tiên tự spawn máy bay đầu tiên.
6. Khi click máy bay, `SpawnWithLoading()`:
   - đóng popup mô tả nếu đang mở,
   - show loading,
   - xóa model cũ dưới `AircraftSpawner`,
   - tạo wrapper `{aircraftName}_WRAPPER`,
   - spawn Addressables hoặc prefab fallback,
   - apply layer,
   - set target camera,
   - auto-scale/boost tiny model/force auto-fit,
   - cập nhật tên máy bay,
   - ẩn loading và ẩn item list theo tag.
7. Khi bấm mô tả, `SettingsPopupController.OpenAircraftFeaturesPopup()` tìm wrapper dưới `AircraftSpawner`, cắt `_WRAPPER`, map với `aircraftList`, hiện `description`.

### 12.2. Quy ước wrapper

`AircraftButtonList` mặc định tạo wrapper:

```text
AircraftSpawner
└── {aircraftName}_WRAPPER
    └── model/prefab instance
```

`SettingsPopupController` phụ thuộc vào hậu tố `_WRAPPER` để tìm máy bay hiện tại. Nếu đổi naming convention, cần cập nhật cả:

- `AircraftButtonList.GetSafeWrapperName()`
- `SettingsPopupController.FindWrapperNameUnderAircraftSpawner()`
- `SettingsPopupController.NormalizeAircraftKey()`

### 12.3. Catalog function của `CTMBBootstrap`

| Function | Vai trò |
| --- | --- |
| `Awake()` | Set trạng thái ban đầu: start UI on/off, loading off, tắt object/script nặng |
| `Start()` | Nếu `autoStart` bật thì gọi `OnStartClicked()` |
| `OnStartClicked()` | Chống double start và bật `BootSequence()` |
| `BootSequence()` | Fake loading và bật lần lượt sky/light/camera/canvas/heavy scripts |
| `FillTo(float target)` | Tween loading fill đến target |
| `SetLoadingProgress(float value01)` | Cập nhật fill image và text `Loading xx%...` |
| `EnableHeavyScripts(bool enable)` | Bật/tắt các MonoBehaviour trong `heavyScripts` |
| `SafeSetActive(GameObject go, bool active)` | SetActive an toàn nếu object không null |

### 12.4. Catalog function của `AircraftButtonList`

| Function | Vai trò |
| --- | --- |
| `Awake()` | Ẩn loading và khóa loading slider |
| `OnEnable()` | Resolve refs, render list sau 1 frame nếu được cấu hình |
| `OnDisable()` | Dừng spawn/camera coroutine và ẩn loading |
| `RenderAfterOneFrame()` | Đợi 1 frame, gọi `RenderAll()`, spawn first aircraft nếu scene rỗng |
| `ResolveRuntimeRefs()` | Tìm `AircraftSpawner`, camera, orbit controller |
| `RenderAll()` | Render tất cả button từ list `aircrafts` |
| `ApplyTopDownListLayout()` | Chỉnh VerticalLayoutGroup để list canh top-down |
| `RebuildContentLayout()` | Force rebuild layout của content |
| `GetButton(int index)` | Lấy button từ pool hoặc instantiate mới |
| `HideUnused(int used)` | Ẩn button pool không dùng |
| `BindButton(Button btn, AircraftData data)` | Set label và bind onClick spawn máy bay |
| `CloseAircraftDescriptionPopupIfOpen()` | Đóng popup mô tả nếu đang mở |
| `TrySpawnFirstAircraftIfSceneEmpty()` | Auto spawn máy bay đầu tiên khi scene chưa có wrapper |
| `HasSpawnedAircraftUnderSpawner()` | Kiểm tra child `_WRAPPER` dưới spawner |
| `IsFirstActiveAircraftListWithData()` | Đảm bảo chỉ list đầu tiên active được auto spawn |
| `GetFirstAircraftData()` | Lấy `AircraftData` đầu tiên không null |
| `GetHierarchySortKey(Transform tr)` | Tạo key sibling index để xác định list đầu tiên |
| `GetLabel(AircraftData data)` | Lấy label: aircraftName, data.name, prefab.name |
| `SetButtonLabel(Button btn, string label)` | Set TMP/legacy Text trong button |
| `SpawnWithLoading(AircraftData data, bool hideListAfterSpawn = true)` | Workflow spawn đầy đủ với loading, clean, wrapper, Addressables, camera |
| `SpawnAddressableRoutine(string address, Transform parent)` | Instantiate Addressables và cập nhật loading 2-90% |
| `ClearFailedAddressableHandle(AsyncOperationHandle<GameObject> h)` | Release handle khi Addressables fail |
| `FastRampTo90(float seconds)` | Loading giả lập cho instantiate thường |
| `PostSpawnAdjust(GameObject targetObj)` | AutoScaleDown, BoostScaleIfTiny, ForceAutoFit, EnsureFullView |
| `DestroyAnyExistingAircraftUnderSpawnerByLayer()` | Xóa model cũ dưới spawner và release handle |
| `EnsureFullViewAfterAutoFit(GameObject target)` | Đảm bảo camera cách model đủ xa sau auto-fit |
| `SmoothMoveCamera(Vector3 targetPos, Quaternion targetRot)` | Tween camera position/rotation |
| `DestroyCurrentStrong()` | Release Addressables instance, destroy spawned/wrapper |
| `EnsureLoadingHidden()` | Ẩn loading và clear aircraft name text |
| `ShowLoading(string msg)` | Bật loading root, reset slider, lock slider |
| `HideLoading()` | Tắt loading root |
| `ForceHideLoadingNow()` | Tắt loading ngay lập tức |
| `SetLoadingPercent(float percent01)` | Cập nhật slider/text percent |
| `LockLoadingSliderHard()` | Tắt interact/raycast và gắn drag blocker |
| `DisableRaycastOnImages(Image img)` | Tắt raycast image |
| `LoadingSliderDragBlocker.*` | Consume drag/pointer event để user không kéo slider loading |
| `HideUIListItemsByTag()` | Tìm object tag `UI List Item` và ẩn sau khi spawn |
| `AutoScaleDown(...)` | Scale model theo bounds magnitude |
| `TryGetBounds(GameObject go, out Bounds bounds)` | Tính bounds từ renderer con |
| `GetSafeWrapperName(AircraftData data)` | Tạo tên wrapper `{name}_WRAPPER` |
| `SetAircraftName(AircraftData data)` | Cập nhật TMP tên máy bay hiện tại |
| `ApplyLayerRecursively(GameObject root, string layerName)` | Gắn layer cho root và tất cả child |
| `TryGetBoundsMagnitude(GameObject go, out float magnitude)` | Lấy magnitude bounds |
| `BoostScaleIfTiny(GameObject targetObj)` | Scale up model quá nhỏ để camera nhìn rõ |
| `ResolveAddress(AircraftData d)` | Resolve address giống Quiz |
| `TryGetStringMember(object obj, string memberName)` | Reflection lấy string member |

### 12.5. Catalog function của `SettingsPopupController`

| Function | Vai trò |
| --- | --- |
| `Reset()` | Gắn `popupRoot = gameObject` khi reset component |
| `Awake()` | Tắt popup/list/notification, cache RectTransform, normalize button gap |
| `SafeSetActive(GameObject go, bool active)` | Bật ngay, tắt trễ 1 frame để tránh double-click issue |
| `DisableNextFrame(GameObject go)` | Coroutine tắt object sau 1 frame |
| `OpenPopup()` | Mở settings popup và đóng list tab |
| `ClosePopup()` | Đóng list tab và đóng popup |
| `OpenList()` | Mở tab/list content |
| `CloseList()` | Đóng tab/list content |
| `ToggleOpenList()` | Toggle open/close list |
| `OnClick_Menu()` | Đóng popup và load MainMenu |
| `OnClick_Exit()` | Thoát app hoặc dừng Play Mode |
| `OpenAircraftFeaturesPopup()` | Tìm wrapper hiện tại, map `AircraftData`, hiện description và dịch camera |
| `CloseAircraftFeaturesPopup()` | Ẩn popup mô tả và reset camera pan |
| `DeactivateAircraftPopupLater()` | Tắt GameObject popup sau delay |
| `IsAircraftFeaturesPopupOpen()` | Kiểm tra popup mở theo activeSelf/CanvasGroup alpha |
| `ApplyAircraftDescription(string desc)` | Set description TMP và refresh scroll |
| `EnsureAircraftDescriptionScroll()` | Gắn ScrollRect/Mask/Image/Scrollbar cho viewport mô tả |
| `RefreshAircraftDescriptionScrollNextFrame()` | Refresh layout sau 1-2 frame |
| `RefreshAircraftDescriptionScrollLayout()` | Tính viewport/content height, bật/tắt scrollbar |
| `CalculateAircraftDescriptionViewportHeight(RectTransform viewport)` | Tính chiều cao viewport dựa vào panel |
| `ApplyFixedAircraftPopupLayout()` | Khóa ContentSizeFitter, set height ratio và center panel |
| `CenterAircraftPopupVertically(RectTransform panel)` | Canh giữa popup theo canvas/reference |
| `GetAircraftPopupReferenceHeight()` | Lấy chiều cao canvas/screen/popup |
| `NormalizeTopActionButtonsGap()` | Đảm bảo nút `MÔ TẢ MÁY BAY` và `MENU` không đè lên nhau |
| `FindActionButtonByText(string normalizedText)` | Tìm button bằng text đã normalize |
| `FindNearestMenuButton(RectTransform descriptionButton)` | Tìm nút MENU gần nút mô tả |
| `NormalizeUiText(string value)` | Bỏ dấu Unicode, uppercase, trim để so khớp text UI |
| `EnsureAircraftDescriptionScrollbar(RectTransform viewport)` | Tạo scrollbar dọc cho mô tả |
| `ShiftModel(bool popupOpen)` | Gọi camera pan sang trái khi popup mở, reset khi đóng |
| `ShiftModelToLeftCenter(AutoFitCameraToSpawnedPlane orbit)` | Đợi layout xong rồi gọi `CenterInScreenRegion()` |
| `FindPopupContentPanel(RectTransform popupRoot)` | Tìm child `Content Description` |
| `SetAircraftPopupVisible(bool visible)` | Bật GO, tạo CanvasGroup nếu cần, set alpha/interactable/raycast |
| `FindWrapperNameUnderAircraftSpawner()` | Tìm child active có `_WRAPPER` dưới `AircraftSpawner` |
| `NormalizeAircraftKey(string nameOrWrapper)` | Xóa `(Clone)`, cắt `_WRAPPER`, trim |
| `FindAircraftDataByKey(string aircraftKey)` | So khớp key với `aircraftName` hoặc `prefab.name` |
| `ShowWrong(string msg)` | Hiện notification lỗi màu đỏ |
| `ApplyNotificationUI(string title, Sprite icon, Color bg)` | Set title/icon/background notification |
| `OpenNotificationManager_Strong()` | Gọi nhiều method possible của Modern UI Pack bằng reflection/SendMessage |
| `TryInvokeMethod(Component target, string methodName, params object[] args)` | Invoke method an toàn nếu tồn tại |

## 13. Login Và Main Menu

### 13.1. `LocalLoginController`

File: `Assets/Scripts/Login/LocalLoginController.cs`

Đăng nhập hiện tại là local credentials:

- Username mặc định: `admin`
- Password mặc định: `123456`
- So sánh case-sensitive.

Lưu ý: `Start()` đang xóa tất cả PlayerPrefs remember login, nên tính năng remember hiện tại bị vô hiệu hóa về mặt trải nghiệm. `SaveRememberLogin()` và `LoadRememberedLogin()` vẫn còn code, nhưng `LoadRememberedLogin()` không được gọi sau khi delete keys.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `Awake()` | Set content type cho username/password input |
| `Start()` | Xóa PlayerPrefs remember, clear input, tắt remember toggle |
| `Update()` | Enter/Return gọi login nếu không đang login |
| `OnClickLoginButton()` | Validate input và bật `LoginFlow()` |
| `OnClickQuit()` | Thoát app hoặc dừng Play Mode |
| `LoginFlow(string u, string p)` | Hiện đang login, check credential, save remember, load MainMenu hoặc báo sai |
| `LoadRememberedLogin()` | Đọc PlayerPrefs và đổ vào input nếu remember |
| `SaveRememberLogin(string u, string p)` | Lưu/xóa PlayerPrefs tùy toggle |
| `ShowNotification(NotiKind kind, string title, string description)` | Set notification UI |
| `OpenNotificationManager_Strong()` | Gọi Modern UI Pack notification |
| `TryInvokeMethod(...)` | Reflection invoke method |

### 13.2. `MenuController`

File: `Assets/Scripts/MainMenu/MenuController.cs`

Quản lý 3 `CanvasGroup`:

- `menuGroup`: menu chính.
- `nhanDangGroup`: màn chọn hình thức nhận dạng.
- `capDoGroup`: màn chọn độ khó.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `Start()` | Set background loading priority, prewarm LSS, show menu |
| `SetGroup(CanvasGroup g, bool on)` | Set alpha/interactable/raycast theo on/off |
| `SetGroupInput(CanvasGroup g, bool enabled)` | Chỉ khóa/mở input của group |
| `ShowMenu()` | Mở menu chính |
| `ShowNhanDangMayBay()` | Mở panel chọn hình thức nhận dạng |
| `ShowCapDo()` | Mở panel chọn độ khó |
| `OnClick_NhanDangMayBay()` | Chuyển sang panel nhận dạng |
| `OnClick_Back()` | Về menu chính |
| `OnClick_NhanDangTracNghiem()` | Đặt `_pendingQuiz = true`, mở cấp độ |
| `OnClick_NhanDangTenGoi()` | Đặt `_pendingQuiz = false`, mở cấp độ |
| `OnClick_BackFromCapDo()` | Về panel nhận dạng |
| `OnDifficulty_De()` | Set Easy và load Quiz/NhapTen |
| `OnDifficulty_Vua()` | Set Medium và load Quiz/NhapTen |
| `OnDifficulty_Kho()` | Set Hard và load Quiz/NhapTen |
| `OnClick_Quit()` | Thoát app |
| `GoQuiz()` | Load scene Quiz |
| `GoNhapTen()` | Load scene NhapTen |
| `GoCauTaoMayBay()` | Load scene CauTaoMayBay |
| `Load(string sceneName)` | Chống double load, khóa input, reset timescale, gọi `SceneTransitionLoader.Load()` |

## 14. Scene Transition Và Loading Screen

File: `Assets/Scripts/SceneTransitionLoader.cs`

Dùng Loading Screen Studio (`Michsky.LSS`) nếu load được prefab. Nếu prefab bị thiếu, fallback sang `SceneManager.LoadScene()`.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `PrewarmDefaultLoadingScreen()` | Runtime init trước scene load, set runInBackground và prewarm `Standard` |
| `Prewarm(string prefabName = DefaultLoadingScreenPrefab)` | Load prefab từ `Resources/Loading Screens/{name}` và cache |
| `Load(string sceneName, string prefabName = DefaultLoadingScreenPrefab)` | Load scene qua LSS, reset timescale/background priority |
| `ReloadActiveScene(string prefabName = DefaultLoadingScreenPrefab)` | Reload scene hiện tại |
| `ResolvePrefabName(string prefabName)` | Trim hoặc fallback `Standard` |

## 15. Font Runtime

File: `Assets/Scripts/GlobalFontOverride.cs`

`GlobalFontOverride` tạo singleton `DontDestroyOnLoad` trước khi scene load, load font từ:

`Resources/Fonts/Lato-Black`

Sau đó tạo `TMP_FontAsset` dynamic runtime tên `Runtime Lato-Bold`.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `Bootstrap()` | Tạo singleton trước khi scene load |
| `Awake()` | Đảm bảo singleton, load font, subscribe sceneLoaded |
| `Start()` | Apply font cho text scene hiện tại |
| `OnDestroy()` | Clear singleton và unsubscribe |
| `OnSceneLoaded(Scene scene, LoadSceneMode mode)` | Reset cache và apply font khi đổi scene |
| `ApplyFontsAtEndOfFrame()` | Apply lại sau 1 frame để bắt object sinh muộn |
| `LoadFonts()` | Load legacy font và tạo TMP font asset dynamic |
| `Apply(GameObject root)` | Static API apply font cho object mới instantiate |
| `ApplyFontsToRoot(GameObject root)` | Apply font cho TMP_Text và legacy Text trong root |
| `ApplyFontsToLoadedText()` | Load font và apply cho toàn scene |
| `ApplyTmpFont()` | Quét và apply cho `TMP_Text` |
| `ApplyLegacyFont()` | Quét và apply cho legacy `Text` |

Ghi chú bảo trì:

- Warning text trong code nói `Lato-Bold.ttf` nhưng path thực tế là `Fonts/Lato-Black`. Nếu cần sạch sẽ, nên sửa warning để khớp path.
- Trong `NhapTenUIController`, comment nói tạm bỏ font override vì Lato-Black SDF không hỗ trợ tiếng Việt đầy đủ. Cần test kỹ nếu bật lại `ApplyQuizFontOverride()`.

## 16. UI Phụ: Quốc Kỳ Và Phù Hiệu

### 16.1. `FlagsListRenderer_FromResources`

File: `Assets/Scripts/QuocKy/FlagsListRenderer_FromResources.cs`

Input:

- `countriesJson`: JSON map `code -> countryName`.
- `resourcesFolder`: mặc định `Flags`.
- Sprite load từ `Resources/Flags/{code}`.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `Start()` | Bật preload sprite background |
| `OnEnable()` | Render khi tab/object được bật nếu chưa render |
| `OnDisable()` | Dừng coroutine render |
| `Render()` | Reset state, clear list, render lại |
| `Clear()` | Clear list và reset rendered |
| `PreloadCo()` | Parse JSON, sort entries, preload sprite theo batch |
| `RenderWhenReadyCo()` | Đợi preload xong, lấy item pool, gắn image/text theo batch |
| `ClearList()` | Ẩn/destroy child list |
| `GetItem(int index)` | Lấy item từ pool hoặc instantiate |
| `HideUnused(int usedCount)` | Ẩn item pool không dùng |
| `FindChild<T>(GameObject root, string childName)` | Tìm component con theo tên hoặc fallback GetComponentInChildren |
| `SimpleJsonMap.Parse(string json)` | Parser JSON object đơn giản |
| `SimpleJsonMap.SkipWs(...)` | Bỏ whitespace |
| `SimpleJsonMap.ReadStr(...)` | Đọc JSON string, có xử lý escape cơ bản |

### 16.2. `PhuHieuMayBayListRender`

File: `Assets/Scripts/PhuHieu/PhuHieuListRender.cs`

Input:

- `phuHieuJson`: JSON map `code -> tên máy bay`.
- `resourcesFolder`: mặc định `PhuHieuMayBay`.
- Sprite load từ `Resources/PhuHieuMayBay/{code}`.

Catalog function:

| Function | Vai trò |
| --- | --- |
| `OnEnable()` | Render nếu `renderOnEnable` bật |
| `OnDisable()` | Dừng coroutine render |
| `Render()` | Bật `RenderCoroutine()` |
| `Clear()` | Ẩn tất cả item |
| `RenderCoroutine()` | Parse JSON, sort, load sprite cache, render item theo batch |
| `DeactivateListItems()` | Ẩn/destroy child list |
| `GetItem(int index)` | Lấy item pool hoặc instantiate |
| `HideUnused(int usedCount)` | Ẩn item pool thừa |
| `FindInPrefab<T>(GameObject root, string childName)` | Tìm Image/TMP trong prefab item |
| `SimpleJsonMap.Parse(string json)` | Parser JSON object đơn giản |
| `SimpleJsonMap.Skip(...)` | Bỏ whitespace |
| `SimpleJsonMap.Read(...)` | Đọc string JSON cơ bản |

## 17. Script Phụ Và Tiện Ích Runtime

| Script | Function | Vai trò |
| --- | --- | --- |
| `AddressablePrewarm.cs` | `Awake()` | Khởi tạo Addressables catalog một lần ở MainMenu |
| `Logo3DRotate.cs` | `Awake()` | Đưa pivot RectTransform về giữa nhưng giữ anchored position |
| `Logo3DRotate.cs` | `OnEnable()` | Bật coroutine init |
| `Logo3DRotate.cs` | `Init()` | Force canvas update, lưu vị trí gốc |
| `Logo3DRotate.cs` | `LateUpdate()` | Giữ vị trí và xoay logo quanh trục Y |
| `SceneReadySignal.cs` | `Reset(string sceneName)` | Xóa ready flag của scene |
| `SceneReadySignal.cs` | `SetReady(string sceneName)` | Đánh dấu scene ready |
| `SceneReadySignal.cs` | `IsReady(string sceneName)` | Kiểm tra ready; sceneName rỗng trả true |
| `AppVersionDisplay.cs` | `Awake()` | Hiện `prefix + Application.version` vào TMP_Text |
| `VFXRain.cs` | `Awake()` | Tìm camera, tạo rain instance, apply transform, play |
| `VFXRain.cs` | `LateUpdate()` | Luôn đặt rain trước camera |
| `VFXRain.cs` | `OnEnable()` | Đảm bảo instance và play |
| `VFXRain.cs` | `OnDisable()` | Stop and clear particles |
| `VFXRain.cs` | `EnsureInstance()` | Instantiate rain prefab, bật loop, local simulation |
| `VFXRain.cs` | `ApplyTransform()` | Đặt vị trí/scale rain theo frustum camera |
| `VFXRain.cs` | `PlayLoop()` | Play particle |
| `VFXRain.cs` | `StopAndClear()` | Stop particle và clear |
| `ThreePointLighting.cs` | `OnEnable()` | Tạo/bật fill và rim light |
| `ThreePointLighting.cs` | `OnDisable()` | Tắt fill/rim light |
| `ThreePointLighting.cs` | `EnsureLights()` | Tạo light nếu chưa có |
| `ThreePointLighting.cs` | `CreateLight(...)` | Tạo child directional light |
| `LSSLoadingScreenManagerLegacy.cs` | fields only | Stub giữ serialized data LSS cũ, không xóa |
| `LSSLoadingScreenUILegacy.cs` | fields only | Stub giữ serialized data LSS cũ, không xóa |

## 18. Editor Tools

### 18.1. `AircraftWebGLOptimizer`

File: `Assets/Scripts/Editor/AircraftWebGLOptimizer.cs`

Catalog function:

| Function | Vai trò |
| --- | --- |
| `PrepareSafe()` | Menu wrapper, chạy prepare có dialog |
| `PrepareSafeBatch()` | Chạy prepare không dialog |
| `PopulateAircraftDataAddressesMenu()` | Menu bước 1, điền address vào AircraftData |
| `SplitAddressablesByPrefabMenu()` | Menu bước 3, split Addressables by prefab |
| `PrepareSafe(bool showDialog)` | Chạy populate address + split group + save assets |
| `PopulateAircraftDataAddresses()` | Quét AircraftData, set `data.address = prefab asset path` |
| `SplitAddressablesByPrefab()` | Tạo/di chuyển Addressables entry vào model group, set labels, xóa legacy folder entries |
| `GetOrCreateModelGroup(AddressableAssetSettings settings)` | Tìm hoặc tạo group model |
| `ConfigureModelGroup(AddressableAssetGroup group)` | Set BundleMode PackSeparately, OnlyHash, CRC/cache/include build |
| `LoadAircraftDataAssets()` | FindAssets `t:AircraftData` trong root |
| `NormalizePath(string path)` | Đổi `\` thành `/` |
| `GetCategoryLabel(string prefabPath)` | Map đường dẫn folder sang label category |
| `AircraftWebGLOptimizerBuildPreprocessor.OnPreprocessBuild(BuildReport report)` | Tự động chạy prepare trước build |

### 18.2. `BatchSetFontLatoBlack`

File: `Assets/Scripts/Editor/BatchSetFontLatoBlack.cs`

Catalog function:

| Function | Vai trò |
| --- | --- |
| `RunAll()` | Menu `Tools/Set All Fonts to Lato-Black SDF`, đổi font scenes/prefabs |
| `ProcessScene(string scenePath, TMP_FontAsset font)` | Mở scene, đổi font cho tất cả TMP_Text, save scene |
| `ProcessPrefabFolder(string folderPath, TMP_FontAsset font)` | Load prefab contents, đổi font TMP_Text, save prefab |

### 18.3. `ScenesMenu`

File: `Assets/Scripts/Editor/ScenesMenu.cs`

Catalog function:

| Function | Vai trò |
| --- | --- |
| Static constructor `ScenesMenu()` | Subscribe scene list changed và generate menu |
| `ManualGenerate()` | Menu `Scene/Regenerate (Build Settings)` |
| `Generate()` | Đọc Build Settings và ghi `Assets/Editor/ScenesMenu_Generated.cs` |
| `MakeSafeIdentifier(string name)` | Biến tên scene thành tên method hợp lệ |

Generated file: `Assets/Editor/ScenesMenu_Generated.cs`

| Function | Scene mở |
| --- | --- |
| `Open_Login()` | `Assets/Scenes/Login.unity` |
| `Open_MainMenu()` | `Assets/Scenes/MainMenu.unity` |
| `Open_CauTaoMayBay()` | `Assets/Scenes/CauTaoMayBay.unity` |
| `Open_Quiz()` | `Assets/Scenes/Quiz.unity` |
| `Open_NhapTen()` | `Assets/Scenes/NhapTen.unity` |

### 18.4. `TextToTMPConverter`

File: `Assets/Editor/TextToTMPConverter.cs`

Catalog function:

| Function | Vai trò |
| --- | --- |
| `ConvertCurrentScene()` | Menu convert tất cả legacy `Text` trong scene hiện tại sang `TextMeshProUGUI` |
| `ConvertFontStyle(FontStyle fs)` | Map `FontStyle` legacy sang `TMP FontStyles` |
| `ConvertAlignment(TextAnchor anchor)` | Map `TextAnchor` sang `TextAlignmentOptions` |
| `TextRecord` | Class tạm lưu properties của legacy Text trước khi destroy |

Lưu ý: tool này `DestroyImmediate` component `Text`, sau đó add `TextMeshProUGUI`. Nên backup scene trước khi chạy nếu scene quan trọng.

## 19. Checklist Thêm Máy Bay Mới

1. Thêm model/prefab vào đúng nhóm dưới `Assets/Prefabs/MayBay`.
2. Tạo `AircraftData` mới bằng menu `Create/Aircraft/Aircraft Data`.
3. Điền `aircraftName` đúng format đáp án muốn chấm.
4. Điền `category` theo một trong các nhóm đang dùng: `Chiến đấu`, `UAV`, `Vận tải`, `Trực thăng`, `Ném bom`, `Trinh sát`, `Dân sự`.
5. Gắn `prefab` trong Editor.
6. Điền `description` đầy đủ.
7. Chạy `Tools/Nhan Dang May Bay/WebGL Optimizer/Prepare 1-2-3 Safe`.
8. Kiểm tra `address` của `AircraftData` đã là asset path đúng.
9. Kiểm tra Addressables group có entry mới và label `aircraft-model`.
10. Thêm `AircraftData` vào list trong scene/prefab liên quan nếu list đang quản lý thủ công.
11. Test trong `CauTaoMayBay`: button hiện tên, spawn được model, popup mô tả đúng.
12. Test trong `Quiz`: model có thể xuất hiện, đáp án đúng/sai hợp lý.
13. Test trong `NhapTen`: tên đúng được chấm đúng sau normalize.

## 20. Checklist Inspector Quan Trọng

### Quiz/NhapTen base

| Field | Cần gắn |
| --- | --- |
| `canvasStartRoot` | Root UI start |
| `loadingRoot`, `loadingFill`, `loadingTextTMP` | UI loading |
| `notificationManagerComponent` | Component notification manager của Modern UI Pack |
| `optionalNotificationObject` | Notification object/prefab nếu pack cần |
| `aircraftSpawner` | Transform `AircraftSpawner` |
| `orbitController` | Camera script `AutoFitCameraToSpawnedPlane` |
| `aircraftList` | Mảng `AircraftData` |
| `txtCurrentIndexGreen`, `txtTotalWhite`, `txtScoreNumber` | Header |
| `txtTime`, `imgProgressFill` | Timer |
| `secondsPerQuestion` | Hiện nên để `45` nếu theo thiết kế hiện tại |
| `maxQuestionsPerRound` | Hiện nên để `10` |
| `finalPopupRoot` | Popup tổng kết |
| `detailedPopupRoot` | Có thể để trống để runtime tạo |
| `buttonMenu`, `buttonRestart`, `buttonExit`, `buttonEndTest` | Nút điều hướng |

### Quiz riêng

| Field | Cần gắn |
| --- | --- |
| `canvasQuizRoot` | Canvas gameplay Quiz |
| `txtA`, `txtB`, `txtC`, `txtD` | Text đáp án |
| `btnA`, `btnB`, `btnC`, `btnD` | Button đáp án |

### NhapTen riêng

| Field | Cần gắn |
| --- | --- |
| `inputAnswer` | TMP input field |
| `imgAnswer`, `imgAnswerCheck` | Visual input/check |
| `txtCorrectAnswer` | Text hiện đáp án đúng |
| `showCorrectAnswerOnWrong` | Nên bật nếu muốn học viên thấy đáp án đúng |

### CauTaoMayBay

| Script | Field cần chú ý |
| --- | --- |
| `CTMBBootstrap` | `uiStartRoot`, `uiLoadingRoot`, `mainCameraRoot`, `directionalLightRoot`, `skyRoot`, `cauTaoCanvasRoot`, `heavyScripts` |
| `AircraftButtonList` | `aircrafts`, `contentList`, `aircraftButtonPrefab`, `aircraftNameText`, `loadingBarRoot`, `loadingSlider`, `loadingText`, `orbitController` |
| `SettingsPopupController` | `popupRoot`, `openListContent`, `aircraftFeaturesPopup`, `aircraftDescriptionTMP`, `aircraftList`, notification refs |

## 21. Quy Trình Build/Bàn Giao

1. Mở project bằng Unity `2022.3.62f1`.
2. Đảm bảo không có compile error.
3. Chạy `Tools/Nhan Dang May Bay/WebGL Optimizer/Prepare 1-2-3 Safe`.
4. Build Addressables nếu có thay đổi model/address.
5. Kiểm tra Build Settings có đủ 5 scene.
6. Build WebGL/Standalone theo mục tiêu.
7. Test smoke:
   - Login đúng/sai.
   - MainMenu chuyển scene.
   - CauTaoMayBay spawn 3-5 model khác nhóm, mở popup mô tả.
   - Quiz Easy/Medium/Hard, hết giờ, chọn sai, chọn đúng, end test.
   - NhapTen Easy/Medium/Hard, nhập đúng format khác nhau, hết giờ, end test.
   - Nút Menu/Restart/Exit trong popup.

## 22. Lỗi Thường Gặp Và Cách Khoanh Vùng

### Model không load

Kiểm tra:

- `AircraftData.address` có đúng asset path không.
- Addressables group có entry tương ứng không.
- Đã build Addressables chưa.
- `useAddressables` có bật không.
- Nếu fallback prefab, `AircraftData.prefab` có reference trong Editor không.
- Console có lỗi Addressables instantiate fail không.

### Popup mô tả báo "Chưa có máy bay"

Kiểm tra:

- Trong scene có object tên `AircraftSpawner` không.
- Dưới spawner có child active tên chứa `_WRAPPER` không.
- `AircraftButtonList.alwaysUseWrapper` có bật không.
- `wrapperSuffix` có khớp `_WRAPPER` không.

### Popup mô tả có mở nhưng nội dung fallback

Kiểm tra:

- `SettingsPopupController.aircraftList` có chứa `AircraftData` của máy bay đó không.
- `aircraftName` hoặc `prefab.name` có khớp với tên wrapper sau khi cắt `_WRAPPER` không.
- `description` có rỗng không.

### Quiz random đáp án là placeholder

Nguyên nhân thường là `_pool` quá ít hoặc dữ liệu bị trùng tên.

Kiểm tra:

- `aircraftList` trong inspector có đủ máy bay không.
- `aircraftName` có bị trùng nhiều asset không.
- `category` có bị rỗng không.

### Nhập đúng nhưng bị sai

Kiểm tra:

- Đáp án chuẩn trong `aircraftName`.
- `NormalizeAnswer()` chỉ bỏ `-`, space, `.` và lower-case, chưa bỏ `_`, dấu tiếng Việt, dấu `/`.
- Ví dụ `BOEING_E-3A` và `BOEING E3A` hiện có thể không khớp vì underscore.

### Bảng điểm đúng/sai không như mong đợi

Kiểm tra các mảng state:

- `_chosen`
- `_wasCorrect`
- `_timePerQuestion`
- `_pointsPerQuestion`
- `_selectedAnswerPerQuestion`
- `_correctAnswerPerQuestion`

Quiz và NhapTen đều dùng `BuildDetailedPopupContent()` của base, nên nếu bảng sai thường do subclass chưa fill đủ các mảng này.

### Loading bị kẹt

Kiểm tra:

- `_firstSpawnReady` có được set true trong failure path không.
- `firstAircraftPreloadTimeoutSeconds`.
- `firstAircraftSpawnTimeoutSeconds`.
- Addressables handle fail có release không.
- `aircraftSpawner` có null không.
- Model đầu tiên trong `_order` có address hợp lệ không.

### Font hiện sai hoặc mất dấu tiếng Việt

Kiểm tra:

- `Resources/Fonts/Lato-Black` có tồn tại không.
- TMP font runtime có đủ glyph không.
- Các comment trong `NhapTenUIController` đang cảnh báo Lato-Black SDF không hỗ trợ tiếng Việt đầy đủ.

## 23. Những Điểm Cần Cân Nhắc Nếu Phát Triển Tiếp

### 23.1. Đăng nhập

Hiện tại credential hardcode trong Inspector. Nếu app bàn giao thực tế, nên cân nhắc:

- Mã hóa/lưu user khác an toàn hơn.
- Không lưu password plain text trong PlayerPrefs.
- Nếu giữ local login, ít nhất nên có màn hình đổi mật khẩu hoặc file config riêng.

### 23.2. Chấm đáp án NhapTen

Nên mở rộng `NormalizeAnswer()` để:

- Bỏ underscore `_`.
- Bỏ dấu tiếng Việt nếu có.
- Bỏ các ký tự phân cách như `/`, `\`, `(`, `)`.
- Chuẩn hóa Unicode Form C/D.

### 23.3. Dữ liệu máy bay

Nên có tool validate `AircraftData`:

- `aircraftName` không rỗng.
- `category` thuộc danh sách hợp lệ.
- `address` có entry Addressables.
- `description` không rỗng.
- Tên không trùng bất thường.

### 23.4. Test tự động

Dự án hiện là Unity UI/gameplay nên test tự động có thể khó, nhưng vẫn nên thêm:

- EditMode test cho `NormalizeAnswer()`.
- EditMode test cho `CalculatePointsByTime()`.
- EditMode test cho `GetStarsByScore()`.
- Editor validation tool cho Addressables/AircraftData.

## 24. Tóm Tắt Cho PO

| Chức năng | Trạng thái kỹ thuật | Điểm cần nhớ |
| --- | --- | --- |
| Đăng nhập | Local, hardcoded | Username/password nằm trong Inspector |
| Main Menu | CanvasGroup switching | Chọn hình thức và độ khó trước khi vào test |
| Cấu Tạo Máy Bay | Render list + spawn 3D | Popup mô tả phụ thuộc `_WRAPPER` và `AircraftData.description` |
| Quiz | 4 đáp án, random, timer | Đáp án sai có lọc category ở Easy/Medium |
| Nhập Tên | TMP_InputField, normalize answer | Chỉ bỏ `-`, space, `.` |
| Chấm điểm | 1-10 điểm theo tốc độ | Header score là số câu đúng, final có tổng điểm |
| Bảng điểm | Runtime popup | Build từ state arrays trong base controller |
| Addressables | 104 model entries | Cần chạy optimizer khi thêm/sửa model |
| Camera | Auto-fit + orbit/pan/zoom | Độ khó có thể khóa zoom/orbit |

## 25. Tài Liệu Liên Quan Trong Repo

- `DOCUMENTATION.md`: tài liệu kỹ thuật cũ đã có sẵn.
- `PRESENTATION.md`: nội dung dạng slide báo cáo.
- `ThuyetMinh.doc`: file thuyết minh đang có trong root.

Tài liệu này nên được cập nhật khi:

- Thêm/sửa logic gameplay.
- Thay đổi scoring.
- Đổi quy ước Addressables.
- Đổi cấu trúc scene/prefab.
- Thêm field mới vào `AircraftData`.
- Đổi quy ước wrapper trong `CauTaoMayBay`.
