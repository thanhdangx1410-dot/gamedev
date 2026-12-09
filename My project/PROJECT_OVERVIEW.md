# Mô tả Dự án Endless Runner (Unity 6)

## 1. Tổng quan dự án
Dự án là một tựa game **Endless Runner 3D** (chạy vô tận theo trục Z) phát triển trên **Unity 6 (`6000.6.9f1`)** sử dụng Universal Render Pipeline (URP) và New Input System. Người chơi điều khiển nhân vật tự động chạy về phía trước, di chuyển qua lại giữa 3 làn đường (`-2`, `0`, `2`) để né chướng ngại vật và ăn đồng xu tích điểm, dùng điểm để mua và đổi màu skin trong Shop.

---

## 2. Cấu trúc các Script hiện có (`Assets/Scripts/`)

- **`PlayerMovement.cs`**: Điều khiển nhân vật tự động chạy thẳng theo trục `+Z`, nhận input `A/D` hoặc `Left/Right` (hỗ trợ cả New Input System lẫn Input Manager cũ) để di chuyển sang trái/phải trong giới hạn `horizontalLimit`, kèm hiệu ứng nghiêng thân (`tiltAngle`). Dừng hoàn toàn khi `GameOver`.
- **`CameraFollow.cs`**: Giúp Camera bám mượt theo nhân vật theo khoảng cách `offset`, có tùy chọn `lockX` để giữ camera ở giữa đường.
- **`Spawner.cs`**: Sinh ngẫu nhiên chướng ngại vật (`obstaclePrefab`) hoặc đồng xu (`coinPrefab`) trên 3 làn đường phía trước người chơi và tự động hủy các vật thể đã trôi qua phía sau.
- **`EndlessRoad.cs`** *(Mới thêm)*: Quản lý đường chạy vô tận theo 2 chế độ:
  - **Chế độ ghép đoạn (có `roadPrefab`)**: Tự động sinh `initialSegments` đoạn đường nối tiếp nhau theo trục `+Z`. Khi người chơi đi qua đoạn cũ nhất (vượt quá `segmentLength + recycleBuffer`), đoạn đó được tái sử dụng đưa lên đầu hàng (`RecycleSegment`) mà không tốn chi phí tạo/hủy liên tục.
  - **Chế độ bám theo mặt đất đơn (không gán `roadPrefab`)**: Nếu gắn trực tiếp lên `Ground`, mặt đất sẽ tự trượt theo tọa độ Z của `player` để người chơi không bao giờ chạy hết đường.
- **`PlayerCollision.cs`**: Xử lý va chạm — ăn `Coin` sẽ cộng điểm (`coinValue = 10`) và hủy đồng xu; đâm vào `Obstacle` sẽ kích hoạt `GameOver`.
- **`Coin.cs`**: Xoay đồng xu liên tục quanh trục Y.
- **`GameManager.cs`**: Quản lý trạng thái game (`score`, `isGameOver`), cập nhật điểm lên UI, xử lý `GameOver` và `RestartGame`.
- **`SkinManager.cs`**: Quản lý hệ thống tiền (`TotalCoins`), mở khóa, mua và lưu skin đã chọn (`Red`, `Blue`, `Orange`, `Green`) bằng `PlayerPrefs` (giữ tồn tại qua các màn chơi bằng `DontDestroyOnLoad`).
- **`UIManager.cs`**: Tự động tìm các panel (`StartPanel`, `GameOverPanel`, `ShopPanel`) và gán sự kiện cho các nút (`Play`, `Restart`, `Shop`, `Back`, nút chọn màu skin), điều khiển luồng chuyển màn hình và cập nhật giá/trạng thái skin trong Shop.
- **`CharacterVisual.cs`** *(Mới thêm)*: Tạo hình nhân vật 3D có khớp (đầu, mắt, mũ lưỡi trai, thân áo, ba lô, 2 tay và 2 chân) kèm hoạt ảnh chạy bộ, đánh tay/chân và nhấp nhô theo nhịp. Đồng bộ màu áo & mũ với `SkinManager`.
- **`PlayerFeedback.cs`** *(Mới thêm)*: Tạo hiệu ứng phản hồi (Camera Shake + nháy đỏ màn hình khi va chạm, chữ `+10` bay lên khi ăn xu).
- **`PlayerExperience.cs`** *(Mới thêm)*: Quản lý XP (`currentXP`, `level`, `xpToNextLevel` tăng theo hệ số `1.25f`), tầm hút `pickupRange = 3.5f`, hàm `AddXP(int)` và các sự kiện `OnXPChanged`, `OnLevelUp`.
- **`XpGem.cs`** *(Mới thêm)*: Viên ngọc XP (`xpValue = 10`, `magnetSpeed = 12f`, `pickupDistance = 0.4f`) tự động bị hút bay về phía `player` khi nằm trong `pickupRange` và cộng XP khi chạm.
- **`ExperienceUI.cs`** *(Mới thêm)*: Tạo và cập nhật thanh XP, text `Level` và `LevelUpPanel` (tạm dừng game `Time.timeScale = 0f` khi lên cấp, cho phép chọn 3 nâng cấp: tăng tốc độ chạy, tăng tầm hút XP, tăng tần suất spawn).
- **`RoadsideScenery.cs`**: Sinh và tái sử dụng cảnh quan hai bên đường gồm đèn đường trên vỉa hè, cụm đá tảng & bụi cây, cùng cây tán tròn/cây lá phong trên thảm cỏ.

---

## 3. Các thay đổi vừa thực hiện

1. **Thêm mới `Assets/Scripts/EndlessRoad.cs`**:
   - Tạo script đường chạy vô tận hỗ trợ tái sử dụng đoạn đường (object pooling bằng `Queue<GameObject>`) hoặc di chuyển trực tiếp `Ground` theo người chơi nếu không dùng prefab.
   - Tự động tìm `PlayerMovement` nếu chưa kéo `player` vào Inspector và tự đo kích thước `segmentLength` từ `Renderer`/`Collider` nếu để mặc định `0`.
2. **Xóa toàn bộ ghi chú (`//`) trong code**:
   - Đã làm sạch toàn bộ dòng comment `//` trong tất cả các script thuộc `Assets/Scripts/` (`PlayerMovement.cs`, `CameraFollow.cs`, `Spawner.cs`, `GameManager.cs`, `PlayerCollision.cs`, `SkinManager.cs`, `UIManager.cs`, `Coin.cs`, `EndlessRoad.cs`).
3. **Cập nhật API Unity 6 (`CS0618`)**:
   - Đã thay thế toàn bộ `Object.FindFirstObjectByType<T>()` (bị deprecated) bằng `Object.FindAnyObjectByType<T>()` trong `UIManager.cs`, `SkinManager.cs`, `Spawner.cs` và `EndlessRoad.cs`.
4. **Gắn `EndlessRoad.cs` vào `Ground` trong `SampleScene.unity`**:
   - Đã gắn component `EndlessRoad` trực tiếp lên GameObject `Ground` và tắt cờ `Static` (`m_StaticEditorFlags: 0`) để mặt đất tự động dịch chuyển theo từng bước `followStep = 50` khi người chơi tiến lên phía trước.
5. **Tạo hình Player thành con rắn 3D (`SnakeBody.cs`)**:
   - Tạo mới `Assets/Scripts/SnakeBody.cs` chuyển đầu Player sang dáng đầu rắn có 2 mắt, lỗ mũi và lưỡi chẻ đôi thò thụt linh hoạt; thân gồm các đốt uốn lượn hình sin theo quỹ đạo đầu với họa tiết sọc xen kẽ đậm/nhạt và thu nhỏ dần về đuôi.
   - Cập nhật `PlayerMovement.cs` tự gắn `SnakeBody`, `PlayerCollision.cs` gọi `AddSegment()` để rắn dài ra khi ăn xu, và `SkinManager.cs` gọi `SyncBodyMaterial()` để đổi màu đồng bộ cả đầu và thân rắn.
6. **Thêm thành gờ đường đen-trắng xen kẽ vô tận (`EndlessRoad.cs`)**:
   - Bổ sung hệ thống tạo và tái sử dụng gờ đường (`RoadCurbs`) nhô lên hai bên làn chạy (`curbLeftX = -3.6`, `curbRightX = 3.6`, `curbHeight = 0.5`) với màu đen và trắng xen kẽ nhau kéo dài vô tận theo đường chạy.
8. **Thiết kế lại nhân vật 3D & hiệu ứng phản hồi theo hướng `yt-unity-tutorial`**:
   - Tạo mới `Assets/Scripts/CharacterVisual.cs`: Xây dựng nhân vật 3D có khớp tay, chân, đầu, mũ lưỡi trai, ba lô với hoạt ảnh chạy bộ và đồng bộ màu áo/mũ theo `SkinManager`.
   - Tạo mới `Assets/Scripts/PlayerFeedback.cs`: Bổ sung Camera Shake, nháy đỏ màn hình khi va chạm và hiệu ứng chữ `+10` bay lên khi ăn xu.
   - Cập nhật `PlayerMovement.cs` (thêm khả năng nhảy `Space`/`W`/`UpArrow`), `Coin.cs` (thêm chuyển động nhấp nhô lên xuống), `PlayerCollision.cs`, `SkinManager.cs` và `RoadsideScenery.cs` (thêm đèn đường trên vỉa hè, cụm đá tảng & cây lá phong trên thảm cỏ).
9. **Hệ thống nhặt XP, hút gem và lên cấp kiểu Vampire Survivors**:
   - Tạo mới `Assets/Scripts/PlayerExperience.cs` và gắn vào `Assets/Prefabs/player.prefab` (cũng tự gắn qua `PlayerMovement.cs`).
   - Tạo mới `Assets/Scripts/XpGem.cs` và prefab `Assets/Prefabs/XpGem.prefab` (hút gem khi vào `pickupRange`, cộng XP khi chạm `pickupDistance`).
   - Tạo mới `Assets/Scripts/ExperienceUI.cs` hiển thị thanh XP, `Level` text và `LevelUpPanel` tạm dừng game khi lên cấp với 3 nút nâng cấp (`Move Speed`, `Pickup Range`, `Spawn Rate`).
11. **Nâng cấp toàn bộ đồ họa bằng 4 gói Asset đã import (`Hot Rod`, `Stylized Coin Pack`, `Rocks and Vegetation`, `3D Nature Assets`)**:
   - **Chuyển Shader URP**: Chuyển 3 material của gói `Hot Rod` (`hotrod_diffuse.mat`, `Wheel.mat`, `glass.mat`) từ Built-in Standard sang `Universal Render Pipeline/Lit`, giữ nguyên texture diffuse/normal gốc và thiết lập `Transparent` cho kính xe.
   - **Xe Hot Rod cho Player**: Gắn `LOD0.FBX` vào `Assets/Prefabs/player.prefab`, tắt mesh hộp mặc định, chỉnh `BoxCollider` ôm thân xe (`1.45 x 1 x 2.6`), cập nhật `CharacterVisual.cs` tự căn chỉnh kích thước/độ cao sát mặt đường, xoay 4 bánh `Wheel_LF/LR/RF/RR` theo tốc độ chạy và đổi màu thân xe theo `SkinManager`.
   - **Đồng xu & XP Gem**: Cập nhật `Coin 1.prefab` dùng `Coin_Gold_Star` và `XpGem.prefab` dùng `Coin_Silver_Gem` từ `Stylized Coin Pack`.
   - **Cảnh quan & Vật cản**: Gắn `RoadsideScenery` lên `Ground` với các prefab cây, bụi cây, đá tảng từ `Rocks and Vegetation Pack` & `3D Nature Assets`; cập nhật `Spawner.cs` sinh vật cản từ `Rock 1/2/3` và `Log(medium)`.
18. **Chỉnh chân nhân vật chạm đất & Xây dựng bản đồ `Fantasy Landscape`**:
   - Chuyển đổi toàn bộ 32 material của `FantasyEnvironments` sang `Universal Render Pipeline/Lit` (bật `_AlphaClip` cho lá cây/cỏ) để không bị hồng trong URP.
   - Cập nhật `CharacterVisual.cs` tắt `ApplyFootIK` và căn chỉnh vị trí bàn chân (`LeftFoot`/`RightFoot`) chạm sát đáy `BoxCollider` (`player`) trên mặt đất.
   - Cập nhật `EndlessRoad.cs` dựng địa hình `FantasyTerrain` (`200x200`) với 4 lớp `TerrainLayer` của `FantasyEnvironments` (`layer_ground_grass`, `layer_ground_road`, `layer_ground_stones`, `layer_ground_rock`), vẽ đường làng uốn lượn và đồi núi bao quanh.
   - Cập nhật `RoadsideScenery.cs` và `SampleScene.unity` bố trí làng Fantasy (`Tavern`, `Windmill`, `WoodenHouse_1/2/3`), rừng cây (`Oak_tree1`, `Pine_tree1`, `Birch_tree1`, `Willow_tree1`) và đá (`Rock1/2`, `Stone1`) có collider cứng.
   - Cập nhật `CameraFollow.cs` theo góc nhìn thứ 3 phía sau lưng nhân vật (`distance = 5.5f`, `heightOffset = 1.6f`), tự xoay theo hướng chạy và hỗ trợ xoay tự do bằng chuột phải hoặc phím `Q`/`E`.
   - Cập nhật `PlayerMovement.cs` di chuyển theo hướng camera bằng `rb.linearVelocity` và giữ collider cứng trên đá (`RoadsideScenery.cs`) + thân cây (`CapsuleCollider`), xóa `Destroy(obj)` khi va chạm thường trong `PlayerCollision.cs` để không đi xuyên qua đá.
   - Bổ sung nút `SHOP` ngay ở góc trên phải `GameplayHUD` trong `UIManager.cs` (tạm dừng game khi mở Shop và tiếp tục chơi ngay khi bấm `BACK`).
   - Cập nhật `EndlessRoad.cs` dựng `Unity Terrain` (`200 x 200`) dùng `TerrainLit.mat` và 3 lớp `TerrainLayer` (`Grass`, `Grass_Flower`, `Mud_Pebbles`) từ `FlipGameDev/Terrain&GrassPack` kèm đồi thoai thoải ở viền ngoài (`r > 85m`) và bầu trời `Main_Skybox.mat`.
   - Sửa `RoadsideScenery.cs` và `Spawner.cs` giữ nguyên `chosen.transform.rotation` khi `Instantiate` rồi xoay theo trục Y thế giới để cây không bị nằm ngang; cập nhật toàn bộ `fileID` gốc chuẩn cho từng `.prefab`.
   - Gắn `Rock 1.prefab` thật vào `Assets/Prefabs/obstacle.prefab` thay cho khối hộp ẩn.
   - Sửa label của `playButton_Start` từ `"SHOP"` thành `"PLAY"`, tách `ShopButton` ra ngoài làm con trực tiếp của `StartPanel` và ẩn `playButton` trùng lặp.
   - Sửa lỗi lồng nút trong `SampleScene` (`ShopButton` trước đó là con của `playButton_Start`): `UIManager` tự tách `ShopButton`/`ShpButton_Over` ra làm con trực tiếp của Panel, ẩn `playButton` trùng lặp và căn đều không đè nhau.
   - Chỉnh `Ground` thành **map vuông `100 x 1 x 100`** dùng trực tiếp `grass.mat` từ `3D Nature AssetsPack(Lite)`, rải cây (`Conifer`, `lucious tree`, `maple`, `apple`), bụi cỏ, hoa, nấm và đá tảng khắp map.
   - Cập nhật `PlayerMovement.cs` hỗ trợ di chuyển tự do 4 hướng (`W/A/S/D` hoặc mũi tên) + nhảy (`Space`), `CameraFollow` bám theo cả X và Z, `Spawner.cs` tự cân chỉnh kích thước vật cản tối thiểu `1.35m` đặt sát mặt đất để nhìn rõ và né dễ dàng.
   - Thêm `Assets/Scripts/PlayerStats.cs` quản lý HP (`100`), Mạng (`1`), bất tử tạm thời và kỹ năng của 4 lớp bọc màu: Đỏ (`10` xu - hồi đầy HP), Xanh lá (`20` xu - `+1` mạng), Xanh lam (`30` xu - đâm xuyên tối đa `10` vật thể), Cam (`50` xu - `+5` mạng).
   - Cập nhật `CharacterVisual.cs` tạo khối cầu lớp bọc bán trong suốt (`ShieldAura`) phát sáng quanh nhân vật theo màu đã chọn.
   - Cập nhật `UIManager.cs` tách sạch 4 màn hình (`StartPanel` bán trong suốt thấy rõ map, `GameplayHUD` hiển thị Score/Coins/HP/Lives/Shield, `ShopPanel` hiển thị tên kỹ năng + giá + trạng thái, `GameOverPanel`).
   - Chuyển `HumanBasicMotions_SceneDummy.mat` sang `Universal Render Pipeline/Lit` để không bị hồng.
   - Thay `HotRodModel` trong `player.prefab` bằng `Human_BasicMotionsDummy_M.prefab` đứng thẳng hướng `+Z`, chỉnh `BoxCollider` ôm dáng người (`0.75 x 1.7 x 0.75`).
   - Cập nhật `CharacterVisual.cs` phát animation chạy (`HumanM@Run01_Forward`), nhảy (`HumanM@Jump01`) và đứng yên (`HumanM@Idle01`) qua `PlayableGraph`, đồng thời đồng bộ màu skin theo `SkinManager`.
   - **Xe Hot Rod & Va chạm**: `CharacterVisual.cs` giữ đúng trục xoay FBX nằm ngang (4 bánh chạm đất, mũi hướng `+Z`), gỡ toàn bộ collider thừa trên object con; `player.prefab` khóa xoay Rigidbody (`FreezeRotation`); `PlayerCollision.cs` bỏ qua va chạm với `Ground`/lề đường/object con; `Spawner.cs` đặt `firstSpawnOffset = 25` để vật cản đầu tiên spawn xa phía trước xe.
   - **Dùng 100% 3D Prefab thật**: Xóa bỏ toàn bộ `GameObject.CreatePrimitive` khỏi `RoadsideScenery.cs` và `Spawner.cs`, chỉ spawn các prefab cây, bụi cỏ, đá từ `Rocks and Vegetation Pack`, `3D Nature Assets` và đồng xu từ `Stylized Coin Pack`.
   - **Tách sạch UI Canvas**: Ẩn text thừa `New Text`, bổ sung `ExperienceUI.SetHudVisible()` và `UIManager.ArrangePanelLayouts()` đảm bảo tại mỗi trạng thái (`MainMenu`, `Playing`, `Shop`, `GameOver`) chỉ bật đúng màn hình tương ứng và không đè nút lên nhau.
