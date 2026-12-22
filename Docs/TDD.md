# 《破碎洞窟》技术设计文档

## 一、技术基线

- Unity：`2022.3.62f3c1`
- 渲染管线：Universal Render Pipeline 2D
- 目标平台：Windows
- 游戏类型：2D 平台解谜游戏

## 二、项目对象分类与渲染约定

### 1.区块结构

- 区块（Chunk）是地图组织与变换的基本单位，暂定尺寸为 `16×16` 个基础单位（以角色为1×1）。
- 每个区块作为独立的大结构存在，负责其内部对象的整体平移与旋转。
- 普通块、陷阱、机关、存档点和出口等作为逻辑子对象附属于区块，并跟随所属区块变换。
- 区块根对象主要用于组织层级和执行整体变换，并可挂载区块范围触发器，用于检测玩家进入或离开区块。

### 2.Layer

- `Player`：玩家角色及其实际实体碰撞体
- `PlayerInteraction`：玩家外围交互检测触发器，不参与区块边界判定
- `Chunk`：区块范围检测碰撞体，用于检测玩家进入或离开区块
- `Solid`：普通实体块、墙壁及其他阻挡玩家移动的对象
- `Enemy`：敌人角色及其实体碰撞体
- `AutoTrigger`：玩家接触后自动触发的机关检测碰撞体
- `ManualTrigger`：玩家进入范围后，需要通过输入操作触发的机关检测碰撞体
- `Damage`：对玩家或其他对象造成伤害的碰撞体或检测区域

Layer 只用于物理碰撞矩阵、射线检测和其他查询筛选，不用于表示对象的具体类型或所属区块。存档点、出口、机关等对象的具体类型和行为由脚本组件或数据定义。

### 3.Tag

- `Player`：玩家
- `Solid`：普通实体块、地面及其他普通实体对象
- `Enemy`：敌人
- `Checkpoint`：存档点
- `Exit`：关卡出口
- `Chunk`：区块

其他对象的具体类型和行为由脚本组件或数据定义。

### 4.Sorting Layer

绘制顺序从后到前：

- `Background`
- `Environment`
- `Characters`
- `Effects`
- `Foreground`
- `UI`

### 5.使用约定

- 区块根对象用于组织子对象、执行整体变换，并通过 `Chunk` Layer 提供区块范围检测。
- 玩家实际实体碰撞体使用 `Player` Layer，外围交互检测触发器使用 `PlayerInteraction` Layer。
- `Player` 与 `Chunk` 允许发生物理交互，`PlayerInteraction` 与 `Chunk` 不发生物理交互。秋季拉杆的操作距离读取 `PlayerInteraction` 圆形范围，并与拉杆的逻辑占格计算相交。
- Layer 用于粗粒度的物理和查询筛选，不用于表达区块归属。
- Tag 用于少量通用身份标识。
- 对象的具体类型、属性和行为由脚本组件或数据定义。
- 区块内部的子对象根据其物理或查询用途设置 Layer，根据身份需要设置 Tag。
- Sorting Layer 只用于控制绘制顺序。
- 摄像机远景和区块操作提示归入 Background，层内先绘制摄像机远景。区块碎片和出口归入 Environment，层内顺序分别为 1 和 2，均排在实体瓦片之后绘制。墙体调色板的瓦片渲染器也归入 Environment。GameCanvas 归入 UI，默认以 Screen Space - Overlay 绘制在场景画面之上。开启关卡调色时改由关卡相机绘制。
- Layer、Tag 和 Sorting Layer 的修改需要同步更新本文档。

## 三、玩家操作系统

### 1.组件结构

- 玩家移动由 `PlayerMovement` 组件负责，组件挂载于玩家根对象。
- 玩家根对象使用 `Rigidbody2D` 参与 2D 物理模拟。
- 玩家实体碰撞箱统一继承 `Player` 预制体的竖向 `CapsuleCollider2D`，尺寸为 `0.4×0.7`、局部偏移 `(0, -0.01)`。胶囊底部位于局部 Y = -0.36。围巾尾和冻冰特效属于视觉效果。
- 玩家 `Rigidbody2D` 启用插值（`Interpolate`），用于减小物理更新频率与画面渲染频率不同步造成的视觉抖动。碰撞检测使用 `Continuous`，减少高速移动穿过实体碰撞体的情况。

### 2.输入

- 水平输入使用旧版 Input Manager 的 `Horizontal` 输入轴，输入值乘以 `moveSpeed` 后作为刚体水平速度。
- 跳跃使用旧版 Input Manager 的 `Jump` 输入按钮，当前绑定为空格键；按下跳跃键后记录跳跃请求，在物理帧中确认玩家处于地面时，将刚体竖直速度设置为 `jumpVelocity`。
- 区块交互使用直接键盘输入。`F` 进入和确认操作，`X` 取消，`Q` 逆时针旋转，`E` 顺时针旋转，`R` 在放置模式切换可用区块。
- 普通移动在 `Update` 读取输入并记录跳跃请求，在 `FixedUpdate` 修改刚体速度、执行跳跃和更新移动状态。

### 3.移动与跳跃

- 正常移动时，地面和空中的水平输入均用于设置 `Rigidbody2D` 的水平速度。空中解冻后暂停移动和跳跃输入，直到检测到落地。
- 跳跃通过设置 `Rigidbody2D` 的竖直初速度实现，竖直运动过程由物理系统和重力处理。
- 玩家默认移动速度为 `4.2`，跳跃初速度为 `18`，玩家刚体的重力倍率为 `4.5`。

### 4.地面检测

- `PlayerMovement` 每个物理帧读取一次玩家刚体在 `Solid` 图层上的实际支撑接触。移动状态、解冻后的落地判定和 `PlayerFreezeController` 共用这次采样。冻结组件在移动组件之后执行，实体碰撞箱引用用于获取身体中心所在的光照格。
- 跳跃继续使用局部矩形，通过 `Physics2D.OverlapBox` 查询 `Solid` 图层。默认局部偏移为 `(0, -0.47)`，检测范围为 `0.3318×0.06`，覆盖胶囊底端。

### 5.状态机

- 玩家移动状态由 `PlayerMovementState` 状态机表示，当前包含 `Idle`、`Running`、`Rising`、`Falling` 和 `Climbing`。
- `PlayerVisualAnimation` 挂在玩家的 `Sprite` 子对象上，读取移动状态和刚体速度，驱动待机、跑动、攀爬、起跳、空中和落地贴图。获得地面支撑的第一帧沿用上一张空中贴图，并将可见脚底对齐胶囊底部。下一帧开始播放轻屈膝与回正两帧，跳过图集里的深屈膝帧。
- 玩家朝向由 `PlayerFacingDirection` 表示，当前包括 `Left`、`Right`、`Up` 和 `Down`。
- 当存在有效水平输入时，玩家朝向根据实际生效的水平输入更新；左右控制颠倒时，朝向也使用颠倒后的实际输入判断。
- 当玩家竖直速度绝对值超过 `verticalFacingSpeedThreshold` 时，朝向切换为 `Up` 或 `Down`。竖直速度处于容差内时，沿用最近一次有效的左右朝向。脚本和玩家预制体的默认阈值均为 `0.01`。
- 左右控制颠倒状态由 `isHorizontalInputInverted` 保存，并通过 `SetHorizontalInputInverted` 提供运行时修改接口。
- `ConfusionMushroom` 使用 `AutoTrigger` 图层上的 1×1 `BoxCollider2D` Trigger，忽略玩家外围 Trigger。通过玩家实体碰撞体所属的刚体取得 `PlayerMovement`，将 `IsHorizontalInputInverted` 取反后传给 `SetHorizontalInputInverted`，再消耗这株蘑菇。手动摆放的实例直接停用，通过瓦片生成的实例清除绑定的瓦片格。
- 冻结由可序列化的 `isFrozen` 保存，可在 Inspector 中切换或由 `SetFrozen(bool)` 修改。`IsFrozen` 提供只读查询，与区块操作使用的输入开关独立。
- 进入冻结时清除缓存输入和刚体速度，将移动状态设为 `Idle`，并用 `FreezeAll` 锁定刚体的位置和旋转。冻结期间跳过主动移动和跳跃。解冻时恢复原有刚体约束，速度从零开始。
- 解冻后先经过一个物理步，再使用实际支撑接触恢复控制，避免读取区块旋转前的接触结果。掉空复位会清除等待落地的状态。

- 普通动作的身体帧保留包住脖子的围巾，每帧保存围巾尾挂点及根据可见像素测得的对齐点。待机、跑动和落地帧的可见底端对齐胶囊底部。起跳和空中帧保留可见底端与竖直中心两个数值，在空中使用中心对齐胶囊，接地过渡时使用底端对齐。对齐点的横坐标按胶囊覆盖角色本体像素的范围选取，角色翻面时同步镜像。跑动帧使用 1.2 倍视觉缩放，起跳、空中及落地帧使用 1.25 倍视觉缩放。围巾尾随身体位置移动。身体和三段围巾统一使用 Characters 排序层，围巾在此层内绘制于身体之后。`PlayerScarfRig` 根据刚体速度、速度变化和朝向驱动三节骨骼，沿骨链逐节增加响应延迟。冻结和解冻播放原始整张帧，并隐藏独立围巾。两组动画共用完整冰块的可见范围，并按胶囊碰撞箱高度等比缩放，使冰块上下边缘贴齐碰撞箱，左右翻面后仍水平居中。掉空复位时清除摆动状态。
- 藤蔓攀爬使用独立的八帧身体图集，每帧 0.1 秒。向上移动时正序循环，向下时反序，停止竖直移动时保留当前帧。图集的可见抓握边按帧绑定，朝右时对齐胶囊右侧，翻面朝左时对齐左侧。竖直方向以胶囊中心为基准，围巾尾继续使用每帧挂点。攀爬贴图朝向由接触的藤蔓检测面在世界中的左右位置决定。重叠多个检测面时优先保留当前侧，同侧跨区块时保持朝向。区块操作继续读取原来的角色方向。

### 6.暂未实现功能

- 普通移动暂不实现土狼时间、跳跃缓冲、加速度和减速度。

### 7.冬季冻结判定

- `PlayerFreezeController` 挂在 `Player` 预制体根对象上，绑定 `PlayerMovement`、`PlayerChunkTracker` 和玩家实体碰撞箱。冻结判定由所在区块的 `ChunkWeather.CanFreezePlayer` 开启，离开允许冻僵的区域时清零计时并解除天气造成的冻结。
- `PlayerMovement.HasReceivedMovementInput` 记录进入关卡或掉空复位后的首次移动或跳跃输入。掉空复位时清除该标记并通过 `Respawned` 事件清零冻结计时。复位前持续按住的同方向输入等到松开、换方向或按下跳跃后恢复。
- 在 `FixedUpdate` 将实体碰撞箱的中心换算为世界格，查询 `LevelManager.Weather`。所在格处于阴影时累计冻结时间，见光时清零并解除冻结。预制体默认阈值为 `0.95` 秒。
- 达到阈值后，只在玩家实体碰撞箱与下方 `Solid` 有支撑接触时调用 `SetFrozen(true)`。冻结使用实际碰撞接触，跳跃仍使用原地面检测框。
- 旋转预览暂停物理帧。退出预览后，在下一个物理帧根据保留的区块位置重新判断遮挡。

### 8.蒲公英滑翔与风口

- `PlayerMovement` 使用玩家实体碰撞箱检测 `AutoTrigger` 图层上的 `Updraft`，只有携带蒲公英时参与检测。重叠多个风口时取最高的上升速度，风口范围随区块旋转和镜像，上升方向始终为世界上方。
- 携带蒲公英时跳跃上升仍使用普通重力，空中水平速度默认每秒 2 格。进入风区自动以每秒 2 格上升。离开风区或开始下落后，`Vertical` 为正（默认 `↑` 或 `W`）才启用滑翔，默认每秒下降 1 格。风口抬升和滑翔期间暂时关闭重力，结束抬升或滑翔后恢复原重力倍率。
- `Updraft` 预制体原点在风区底边中心，默认 `BoxCollider2D` Trigger 尺寸为 7×13，可在 Inspector 调整范围和上升速度。

## 四、玩家拾取系统

### 1.职责划分

- `PlayerInventory` 挂载于玩家根对象，负责检测进入拾取触发器的物品。
- `ItemPickup` 是所有可拾取物的抽象基类，定义拾取请求和成功回调。
- 具体物品通过继承 `ItemPickup` 实现自己的拾取行为。

### 2.拾取回调

- 目前实现了 `FragmentPickup` 和 `DandelionPickup`。
- 蒲公英预制体的 Visual 使用单张 64×64 Sprite，绘制在 Environment 层。
- 蒲公英携带状态由 `PlayerInventory` 持有的道具实例决定，`PlayerMovement.IsCarryingDandelion` 读取背包状态。
- `ItemPickup.OnPickedUp` 返回 `bool`，用于表示本次拾取是否成功。
- 拾取成功时，`PlayerInventory` 调用物品的 `OnPickupSucceeded`。默认销毁物品，蒲公英覆盖该方法并暂时停用本体。
- 掉空复位时，`PlayerMovement` 恢复重力并在身体复位后发出无参数的 `Respawned` 事件。`PlayerInventory` 通过预制体中的移动组件引用订阅该事件，收到通知后清除携带记录，并在原父对象和局部坐标下重新启用同一物品。原区块未放置时，蒲公英随区块一起等到重新放置后可拾取。

### 3.碎片记录与关卡管理关联

- `FragmentPickup` 在 Inspector 直接引用目标区块的 `ChunkController`，并用 `fragmentId` 标记该区块内的碎片编号。
- `LevelManager` 按 `ChunkController` 记录碎片，每个区块对应一个已收集的 `fragmentId` 集合。
- 同一区块内的碎片编号从 `1` 开始，并且不允许重复记录。
- 关卡开始时，`PlayerInventory` 自动查找当前场景中的 `LevelManager`，并将碎片拾取请求转交给它。
- `PlayerInventory` 不直接保存碎片记录，只将拾取请求转交给 `LevelManager`。

### 4.调试信息

- `LevelManager` 使用序列化调试列表显示当前已收集的区块和碎片。
- 调试列表只是运行时字典的显示镜像，不参与实际拾取判断。

### 5.拾取流程

```text
玩家进入物品触发器
→ PlayerInventory 查找 ItemPickup
→ 调用 ItemPickup.OnPickedUp
→ 返回 true 时调用 ItemPickup.OnPickupSucceeded
→ 返回 false 时保留物品
```

## 五、区块系统

### 1.区块对象结构

- 区块根对象使用 `Chunk` Layer 和 `Chunk` Tag，作为区块整体平移与旋转的对象。
- 区块根对象挂载 `ChunkController`，负责提供区块边界和区块中心点信息。
- 区块根对象挂载 `ChunkWeather`，通过 Inspector 配置并对外只读提供 `HasSunlight`、`HasRain`、`CanFreezePlayer`。默认有日照、无降雨且不冻僵。外部系统通过 `ChunkController.Weather` 获取配置并执行各自的机制。
- `ChunkController` 序列化引用 `SolidTilemap`，在区块启用时刷新瓦片。
- `Grid` 是区块根对象的子对象，负责承载 `SolidTilemap` 与 `MechanismTilemap`。手动摆放的机关、碎片和出口直接挂在所属区块根对象下。
- `Boundary` 作为区块根对象的子对象，挂载与区块范围一致的 `BoxCollider2D`。
- `Boundary` 使用 `Chunk` Layer，并将 `Is Trigger` 开启，用于向玩家报告区块接触情况。
- `ChunkController` 通过 Inspector 显式引用 `Boundary` 的 `BoxCollider2D`，不自动搜索子对象中的碰撞体。
- `ChunkController` 通过 Inspector 显式引用 `Background` 的 `SpriteRenderer`，用于区块操作预览。
- 区块中心、相邻区块距离和边界距离均根据 `Boundary` 的实际尺寸计算，不直接依赖固定的 `16` 作为运行时判定尺寸。

当前区块的基本结构如下：

```text
Chunk
├── ChunkController
├── ChunkWeather
├── Grid
│   ├── SolidTilemap
│   └── MechanismTilemap
├── Boundary
│   └── BoxCollider2D（Trigger，16×16）
├── Background
└── 机关、碎片、出口等场景对象
```

### 2.Tilemap与区块碰撞

- `Grid` 为区块提供局部网格坐标。
- `SolidTilemap` 用于绘制区块中的实体地面、墙壁及其他阻挡对象。
- `SolidTilemap` 挂载 `Tilemap Renderer`，负责瓦片显示。
- `SolidTilemap` 挂载 `Tilemap Collider 2D`，负责根据实体瓦片生成碰撞形状。
- `SolidTilemap` 的运动学刚体与 `Composite Collider 2D` 将同一区块内相邻实体瓦片合并为多边形碰撞轮廓，沿用墙体物理材质。瓦片碰撞外扩为 0.001 单位。区块启用时刷新瓦片并立即处理待更新的碰撞形状。
- `SolidTilemap` 使用 `Solid` Layer 和 `Solid` Tag。
- 背景和装饰 Tilemap 根据绘制用途设置 Sorting Layer，非实体装饰不添加碰撞体。
- 当前基础墙体 Tile 使用 `Assets/Settings/Tiles` 下的 Tile 资源和 Tile Palette 进行关卡绘制。
- 冬季关卡的实体瓦片使用 `WinterIce` Rule Tile，按同一 SolidTilemap 的上下左右邻格选择 16 种静态霜边组合。贴图缩放为每格 128 像素，使用 Point 过滤。规则使用的 Sprite 均显式配置覆盖整格的正方形碰撞轮廓。区块启用时由 `ChunkController` 刷新瓦片。
- `Level0` 和春季六关的普通实体瓦片共用 `SpringRock` Rule Tile。它按同一 `SolidTilemap` 的上下左右邻格匹配 16 种组合，每种组合从两张静态岩面变体中按瓦片位置选取一张。岩面用棕灰大色面和窄色阶区分单格，外露顶边的青苔连续衔接。贴合边铺满整格，圆角只应用于同时外露的两条边。图集为每张切片四周外扩 2 像素的边缘颜色，切片为 64×64 像素，使用 Point 过滤和整格 Sprite 碰撞。区块启用时刷新瓦片，日照亮暗仍只应用于冻僵区块。
- `Autumn1` 至 `Autumn9` 的普通实体瓦片使用 `AutumnRock` Rule Tile。它沿用春季的 16 种邻接组合、64×64 切片和整格碰撞。每条规则显示一张静态岩面。
- 夏季实体瓦片使用 `SummerRock` Rule Tile。它按同一 Tilemap 内的上下左右邻格选择 16 种藤蔓岩壁边缘组合，每种使用一张 64×64 的静态 Sprite，配置整格碰撞和 Point 过滤。`WallPalette` 包含夏季瓦片，可在区块的 `SolidTilemap` 上绘制。
- 尖刺、出口、毒蘑菇、藤蔓、花苞和荆棘都在 `WallPalette`，绘制目标为区块的 `Grid/MechanismTilemap`。普通和夏季尖刺各有四个方向，出口有四季款，藤蔓和荆棘各有横、竖两款。
- 藤蔓画在 `SolidTilemap` 有实体岩石的对应格。每种藤蔓瓦片提供一格初始藤蔓，雨水会使藤蔓沿这段岩石向两端生长。每段连续岩壁需要绘制一个生长起点。
- `MechanismTile` 在运行时按格实例化对应预制体，并按瓦片配置设置角度和偏移。藤蔓与花苞在编辑时显示瓦片图标，运行时由预制体绘制和播放动画。其余机关使用瓦片图像和预制体触发器。机关 Tilemap 不挂实体碰撞组件，天气和地形占格继续读取 `SolidTilemap`。
- 基础墙体使用 `Assets/Settings/PhysicsMaterials/DefaultWall2D.physicsMaterial2D` 作为统一的 2D 物理材质；具体摩擦和弹性参数由该资源集中维护。
- 区块边界碰撞体与实体碰撞体分开设置，`Boundary` 不用于阻挡角色移动。

### 3.关卡区块配置与状态

- 每个关卡配置一个 `LevelManager`，统一管理本关卡的固定区块、可活动区块和碎片需求。
- `LevelManager` 的区块配置表按列表顺序保存区块引用、是否可移动、所需碎片数量和当前是否已放置。
- `LevelManager` 的 `availableChunks` 列表在 Inspector 中显示为 `Available Chunks`。它保存当前未放置且已解锁的可移动区块，关卡可在列表中配置开局可用区块，这些区块视为碎片已集齐。
- `LevelManager` 根据配置表顺序从 `1` 开始为区块分配 `ChunkId`，并将区块根对象命名为 `Chunk_001`、`Chunk_002` 等。
- 区块可移动性只保存在 `LevelManager` 的区块配置表中。
- 固定区块始终视为已放置；可移动区块的放置状态由 `LevelManager` 维护，并同步控制区块根对象是否激活。
- 已放置的可移动区块初始化时自动视为已收集满碎片，但不加入可使用区块表。
- 初始化可使用区块表时，剔除空引用、重复引用、未配置、固定和已放置的区块，并保留有效条目的配置顺序。
- 已确认的放置状态通过 `IsChunkPlaced` 和 `TrySetChunkPlaced` 访问。放置预览可临时激活区块对象，确认时才更新放置记录。
- `IsChunkUnlocked` 判断区块是否已放置或已进入可用列表，`HasFragment` 查询指定碎片编号的实际拾取记录。
- `LevelManager` 只为尚未放置、未解锁且 `isMovable` 为真的区块初始化碎片收集记录。
- 区块碎片收集完成后，`LevelManager` 将该未放置区块加入可使用区块表。
- 初始已放置的可移动区块不进入碎片记录表，但自动视为已收集满；被拿下后进入可使用区块表。
- 固定区块不会被玩家背包读取，也不会进入可放置区块选择范围。
- 调整配置表顺序会改变区块显示编号，已绑定目标引用的碎片仍指向原区块。

### 4.玩家所在区块

- 玩家根对象挂载 `PlayerChunkTracker`，由玩家侧维护当前所在区块。
- `PlayerChunkTracker` 固定查询名为 `Chunk` 的 Layer，不通过 Inspector 配置区块 LayerMask。
- `Boundary` 的触发器回调只用于注册玩家已经接触到的区块。
- 玩家开始运行时，`PlayerChunkTracker` 会通过玩家中心点查询当前位置附近的 `Chunk` Layer 碰撞体，避免玩家初始位置已经位于区块内部时遗漏注册。
- 已注册区块保存在内部追踪集合中，当前归属按玩家中心点逐帧判定。候选区块必须处于激活状态且由 `LevelManager` 确认已放置。
- 当多个已注册区块同时包含玩家中心点时，优先选择区块中心点距离玩家更近的区块。
- 玩家所在区块的最终判定以玩家根对象位置作为角色中心点，不以角色碰撞体边缘作为判定依据。
- `ChunkController.ContainsWorldPoint` 将玩家世界坐标转换为 `Boundary` 的局部坐标，并判断该点是否位于区块范围内。
- 区块发生旋转时，局部坐标判定仍按照区块自身方向执行。
- `PlayerChunkTracker.CurrentChunk` 保存当前区块，玩家中心点不属于任何区块时为空。
- `PlayerChunkTracker.CurrentChunkCenter` 保存当前区块中心点的世界坐标。当前区块为空时为零向量。
- `PlayerChunkTracker.LastOccupiedChunk` 记录最近一次包含玩家中心的已放置区块，供掉空复位确定区块列。
- 当前区块发生变化时触发 `CurrentChunkChanged` 事件。摄像机和区块交互读取追踪器属性。

### 5.摄像机移动与缩放

- `Camera` 预制体使用 `MainCamera` Tag，挂载 `CameraController`，统一管理跟随视角和区块操作视角。
- 摄像机在 `LateUpdate` 中于区块追踪器之后更新。
- `CameraController` 记录 `PlayerChunkTracker` 最近识别的区块和世界边界。玩家离开区块时继续以该区块取景，进入新区块后才切换跟随目标。首次识别到区块前，以玩家位置作为目标。
- 进入新区块或已放置布局更新时，比较所有已放置区块的世界水平边界。其他区块的左边缘更靠左或右边缘更靠右时，视为该侧有区块，间隔和高度差均不影响判定。只有一侧为空时，用正交尺寸乘以视口宽高比得到画面半宽，将空侧的区块边缘与画面边缘对齐。两侧情况相同时水平居中。
- 跟随取景按 `Top Padding` 向上扩展。默认上方留出 0.5 格，镜头中心上移 0.25 格。
- 跟随视角进入新区块时，从当前镜头位置向新目标插值，与全图切换和区块操作取景共用 `overviewTransitionSeconds` 及 `SmoothStep` 曲线。默认 1 秒到位。跟随目标的其他变化沿用 `Vector3.SmoothDamp`。
- 摄像机的 Z 坐标保持为 `-10`，以适配 2D 正交摄像机。
- 摄像机使用正交投影，具体可视范围由 `Orthographic Size` 决定。
- `CameraController.Awake` 从 `Camera` 预制体的正交相机记录跟随尺寸，当前为 `8`，对应 16 格基础画面高度。聚焦区块时上边留白计入正交尺寸，默认实际尺寸为 `8.25`。
- 关卡与机关可在摄像机初始化后调用 `HoldView(Vector2 position, float orthographicSize, float duration)` 临时固定镜头。位置使用世界 XY 坐标，正交尺寸与持续时间须为正数。固定结束后恢复全图视角或按默认尺寸平滑跟随。
- 固定视角按游戏时间计时。区块操作视角接管时保留剩余时间，退出后继续固定。固定期间再次调用会更新位置、尺寸和持续时间。临时固定可以暂时接管全图或跟随视角。

- `M` 切换全图视角。`CameraController` 启用时及收到关卡布局变更事件时，合并活动区块的世界边界，包含放置预览，并单独统计已确认放置的区块数。已放置区块数变为一个时自动进入全图，仍可手动切换。全图范围变化后以当前镜头为起点平滑过渡。全图取景按原始包络和视口宽高比判断限制方向。包络宽度大于或等于其高度乘以视口宽高比时，按 `Wide Overview Top Crop` 从包络上沿减掉 2 格，左右留边由 `Overview Side Padding` 配置，当前预制体设为 0 格。高度限制取景时，只在包络上沿加 0.5 格。镜头对准调整后包络的中心，正交尺寸取调整后的高度与宽度除以视口宽高比的较大值，再除以 2。窗口宽高比变化时重新判断。进入关卡时直接应用全图取景。摄像机读取玩家首次左右移动或跳跃的输入标记，退出开场全图并平滑回到跟随。开场退出与手动切换共用 `overviewTransitionSeconds`，以当前镜头位置和尺寸为起点，默认过渡 1 秒。手动切换后移交给玩家控制，掉空复位不重新进入开场全图。全图及进出过渡期间由游戏流程照常处理移动输入与区块操作。全图模式下进行区块操作时，持续按在场区块的总包络取景。放置预览、确认或取消引发的布局变化由同一个事件更新全图包络。

### 6.区块拿下

- 玩家根对象挂载 `PlayerChunkInteraction`，负责区块拿下、放置和冻结时的原地旋转。
- `PlayerChunkInteraction` 通过 Inspector 显式引用玩家身上的 `PlayerMovement` 和 `PlayerChunkTracker`，场景级 `LevelManager` 在运行时自动查找。
- `PlayerChunkInteraction` 在操作状态变化时通知 `GameFlowController`，由全局流程统一设置物理时间和玩家移动输入。
- `PlayerChunkInteraction.GetInteractionCandidate()` 在普通游玩状态查询当前可执行的区块操作。返回只读的 `ChunkInteractionCandidate`，包含可用性、来源区块、玩家朝向、目标中心、可用区块数量和已有的目标区块引用。可用性分为可拿下、可放置、无可用区块、路径受阻、冻结时可旋转当前区块、固定区块占位和不可操作。冻结时目标为当前区块，结果仍提供玩家朝向。按 `F` 进入操作时复用该查询。
- 遮挡检测从玩家中心划线到当前区块对应边界，只将属于当前区块的非 Trigger `Solid` 碰撞体计为阻挡。
- 相邻目标中心的距离根据当前区块 `Boundary` 的实际尺寸和世界方向计算，固定使用的区块尺寸不是判定依据。
- `LevelManager.FindPlacedChunkAt` 按目标中心查询已放置区块。可移动区块进入拿下模式，固定区块阻止操作，空位可以尝试放置。
- 进入拿下模式时，显示目标区块的红色半透明提示。
- 拿下和放置的颜色反馈使用可调节透明度，默认值为 `0.2`，避免覆盖区块原有视觉效果。
- 满足条件后进入拿下状态并暂停游戏时间。
- `OverviewPlayerMarker` 由关卡 HUD 创建并绘制暖金色倒三角，将角色碰撞体顶部投影到屏幕定位，并按 HUD 当前渲染模式换算坐标。标记随界面缩放，进入全图时短暂放大，各季共用同一套外观。
- 只有在跟随视角下才进入局部操作取景。放置和拿下预览使用玩家所在区块与操作区块的世界包络，冻结原地旋转只使用当前区块的包络。局部操作取景复用全图的留边与过渡时间。区块操作令游玩时间暂停期间，镜头过渡使用非缩放时间。切换、镜像或旋转使包络改变时重新过渡；包络相同时沿用当前取景。
- 退出局部操作取景时，`CameraController` 优先恢复仍有效的临时固定视角，否则平滑返回跟随视角。区块布局变化到只剩一个已放置区块时返回全图。
- 再次按下 `F` 确认拿下，按下 `X` 取消操作。
- 确认后通过 `LevelManager.TrySetChunkPlaced` 将目标区块设置为未放置，并加入可使用区块表。

### 7.区块放置

- 玩家按下 `F` 时，如果目标位置没有已放置区块、当前区块边界路径没有 `Solid` 阻挡且存在可使用区块，则进入放置模式。
- 放置模式直接激活并移动所选区块对象，不创建额外的预览对象。
- 进入放置模式时固定来源区块和目标中心。旋转预览、切换预览和确认均使用同一个目标中心。来源区块失效时取消预览。
- 进入放置模式时，显示所选区块的绿色半透明提示。染色强度由 `PlayerChunkInteraction` 的 `interactionTintStrength` 控制，放置、拿下和冻结旋转共用此参数。
- 进入放置模式时保存所选区块原有的激活状态、位置、旋转和缩放；取消放置时恢复这些状态。
- 放置模式中按 `Q` 或 `E` 将预览逆时针或顺时针旋转 `90` 度，按 `R` 切换下一个可使用区块。
- 玩家处于左右控制颠倒状态时，放置区块自动进行左右镜像；镜像状态在进入放置模式时确定。
- 再次按下 `F` 确认放置，通过 `LevelManager.TrySetChunkPlaced` 将区块设置为已放置并从可使用区块表移除。
- 按下 `X` 取消放置，恢复所选区块进入放置模式前的状态。
- 确认、取消或切换预览区块时，隐藏原区块的提示色。

### 8.机关作用方向

- 将 `MechanismDirection` 直接挂在机关对象上。机关对象的局部上方（`+Y`）定义作用方向，贴图朝向随该对象的 Transform 一起变化。
- `WorldDirection` 返回考虑父级旋转和镜像后的二维单位向量。`IsFacing(Vector2 worldDirection)` 判断作用方向是否与指定世界方向同向。

### 9.冻结时旋转当前区块

- 玩家冻结且处于区块内时，`F` 进入 `Rotating` 状态，选中 `PlayerChunkTracker.CurrentChunk` 并暂停游戏。可移动性只影响拿下资格，原地旋转不修改区块放置记录。
- 选中时若玩家左右颠倒，将区块当前的局部 X 缩放取反一次。`Q` 逆时针旋转 `90` 度，`E` 顺时针旋转 `90` 度。两种预览均保持区块边界的世界中心和玩家在区块内的局部位置，角色自身旋转和朝向保持原值。
- 旋转和镜像预览直接应用变换并刷新布局，确认时保留已应用的变换并退出操作模式。
- `F` 确认预览。`X` 或预览中解除冻结时，恢复区块的原位置、旋转、缩放及玩家的原位置。

### 10.天气机关

- 关卡初始化、应用放置或旋转预览、还原预览及确认放置或拿下后，`LevelManager` 同步 2D 物理变换，扫描活动区块的 `SolidTilemap`，将有碰撞的瓦片按世界格心登记到地形占格缓存。天气与秋季门共用这份缓存。`LevelManager` 随后重算 `WeatherGrid`，再发出布局变更事件。网格按世界坐标的一单位格缓存直射光、反射光和雨。直射光和雨沿世界向下传播，日照和降雨开关取采样格所属区块。区块上边紧邻的一行空格沿用下方区块的配置，贴合另一区块时以该区块配置为准。只有配置了碰撞的地形瓦片格会阻断光和雨，且记为无光。镜子格收到光时记为受光格并反射，雨到镜子时停止。以镜子格和入射方向组合去重，终止重复反射。
- `SpringRainVisual` 挂在 `LevelManager/SpringRain` 上。布局变更后，用活动区块内实际淋雨的空气格重建一张网格，渲染在 Effects 排序层。所有雨格按世界坐标共用 `SpringRain` 纹理，4×4 格平铺，以每秒 7.5 格向世界下方滚动，随游戏时间暂停。相邻雨格连续采样，临空侧边在格内渐隐 0.1 格，接触岩石或镜子的边缘直接截止。平铺尺寸、速度和渐隐宽度由雨效材质配置。春季关卡的区块默认启用降雨、关闭日照，降雨覆盖区块内没有遮挡的列。
- `WinterLighting` 挂在 `LevelManager` 预制体上，监听区块布局变更。在存在可冻僵区块时，天气网格为活动区块内的受光格记录传播方向，镜子格记录反射出射方向。同格同方向的光合并，每条不同方向在格心复用一对场景灯和背景灯。区块外的采样格和区块间空隙只用于天气计算。两种灯的亮区均为 1×1 格，局部下方对准光的传播方向。场景灯 `WinterSunlightCell` 为 Freeform Light 2D，局部左右各渐暗 0.4 格，底部渐暗带宽 1.8 格、高 0.6 格，上方直接截止。底部与两侧渐暗相接，沿传播方向的衰减由关卡管理预制体的 `Foreground Bottom Fade Bias` 加快，默认值为 0.4。场景灯作用于 Default、Environment 和 Characters 排序层。背景灯 `WinterBackgroundSunlightCell` 为 Sprite Light 2D，只作用于 Background 排序层。关卡内的背景灯共用一张运行时生成的光照遮罩，局部左右各渐暗 0.4 格，下方渐暗 0.6 格，上方直接截止。关卡管理预制体的 `Background Side Fade Bias` 默认为 0.4。值越大，左右渐暗带内的亮度下降越快。两种灯的渐暗宽度由 `LevelManager` 预制体配置，灯光强度均为 1.2。使用默认受光材质的远景按 0.5 的比例混合原色与受光色。冬季全局光强乘以 0.25，退出时复原。`CavernsRenderer2D` 的形状灯使用 `MaxShapeLight`，在 URP 光照纹理中将全局光和各形状灯贡献按像素取最大值。多个白色方形灯重叠时亮度上限为单灯最大强度 1.2。天气机关查询空气格。实体瓦片格没有独立灯光，仍可受到相邻格灯光的渐暗边缘影响。
- `WinterMirror` 挂在所属区块下。预制体使用一格大小的 `Solid` 碰撞箱支撑角色，镜面的反射由世界格查询处理。镜面随区块旋转和镜像，两侧入射均按同一镜面反射。贴图以 64 PPU 导入。
- `RainBud` 可通过 `MechanismTilemap` 绘制或作为区块子对象摆放，`AbsorbentMoss` 使用区块子对象。两者在 `FixedUpdate` 查询关卡天气网格。花苞读取花心正上方一格的降雨，有雨时展开，淋不到雨时闭合。苔藓读取干态碰撞箱世界顶边中点正上方的格，吸水达到阈值后停止查雨。
- `RainBud` 以花心为原点，切换闭合外观和预设的 3×1 `BoxCollider2D` 平台。
- `AbsorbentMoss` 以底边中心为原点，累计淋雨达 `absorptionSeconds` 后切换到湿态。预设的 3×1 和 3×6 碰撞体底边对齐。
- 两种机关在启用实体前都使用 `Player` 图层检查目标范围，玩家实体占用时等待。地形可以遮住日照或降雨，生长后的碰撞体可以与地形重叠。
- 两个预制体的 `WeatherMechanismAnimation` 只读取碰撞状态并切换 Sprite。每帧默认 0.2 秒，花苞闭合时倒放，冲突检测和碰撞切换时机沿用原机关逻辑。
- 运行用的花苞和苔藓贴图采用 64 PPU 和 Point 过滤。花苞可通过 `Visual` 的位置和缩放微调，苔藓可通过 `DryVisualBounds` 和 `WetVisualBounds` 调整贴图宽高，湿态动画以底边为原点向上展开。
- `VineWall` 只支持贴墙，墙体两侧各设一个攀爬检测面。攀爬检测面是宽 0.1 的 `AutoTrigger`。藤蔓沿世界方向竖直时，玩家实体进入范围即附着，`PlayerMovement` 用 `Vertical` 输入控制上下速度并暂停重力，跳跃脱离后离开该检测范围才可重新附着。
- `VineWall` 从上级 `ChunkController` 取得支撑用的 `SolidTilemap`。从根节点沿局部上方检查连续的碰撞瓦片，初始藤段最多铺到 `Initial Length`。`Initial Length` 可以为 0，此时开局没有贴图和攀爬范围。
- 两面共用一段长度。藤段中点的任一贴墙检测面可淋到雨时累计时间，停雨时保留进度。每轮在两个端点分别检查最多两格，只能沿所属区块内连续的实体瓦片生长，且至少一侧检测面有空间。两面同步延伸贴图和 Trigger，直到遇到瓦片断点或两侧都被挡住。
- 跨区块的藤蔓按区块拆段，各段跟随支撑瓦片移动、旋转和镜像。零长度的续长段通过 `Growth Source` 引用前一段。当前一段长到接合点、两段方向一致且续长段淋雨时，续长段才开始生长。
- 贴墙藤蔓每格覆一张透明像素贴图，保留底下的实体 Tilemap。贴图高度为一格，两侧按各自攀爬检测面的宽度伸出。初始段直接显示成熟帧，新增格按延伸方向逐格播放生长帧。生长检测间隔与每轮动画时长共用 growthInterval，默认均为 1 秒。
- 区块浏览读取已生成的藤蔓贴图。区块尚未激活且贴图尚未生成时，藤蔓只提供初始贴图和摆放矩阵，面板在自己的 UI 中绘制。预览和实际渲染共用每格的摆放计算，浏览期间不会创建关卡对象。
- 支撑墙所在 Tilemap 的障碍按每面新增范围覆盖的碰撞瓦片判断。物理重叠查询检查其他实体，跳过已经按格检测的支撑墙碰撞体。支撑墙启用合并碰撞时，跳过对应的合并碰撞体。

### 11.秋季机关

- `AutumnDoor` 使用矩形 `Solid` BoxCollider2D。在 Inspector 中用 `Size In Cells` 配置宽高，默认 1×1，门根节点放在门体左下角那一格的中心。场景运行时按占格同步碰撞箱与平铺渲染范围。门面使用单格 64×64 铜板 Sprite 横竖平铺。区块浏览按相同占格绘制门面，包含尚未激活的区块。选中预制体实例时可用 Gizmos 查看范围。`Open Direction` 配置门的本地方向，随区块旋转或镜像。拉下和拉起都从门的当前位置开始，分别沿指定方向和反方向查找。横向以门宽、竖向以门高为最小距离，每次追加一格。查询时复用关卡的地形占格缓存，并即时收集机关占用格。其他门按配置尺寸逐格登记，拉杆和本场景中启用的传送口各占一格。秋 9 的两扇门启用 `Avoid Exit Cell`，将本场景已激活的出口格也计入停靠检查。候选位置只检查整扇门是否占用相同格子。找到首个可完整容纳门的位置后，按父对象的局部坐标保存目标，使区块重新放置、旋转或镜像后仍能继续移动。根节点在 FixedUpdate 中按 Move Speed 匀速移动并同步 2D 物理，预制体默认每秒 5 格。移动中的门登记当前占格与目标占格，到位后可再次切换拉杆。Gizmos 用黄色显示当前位置，青色显示配置方向上的第一个候选位置。`AutumnLever` 在 Inspector 指定唯一目标门。拉杆本身无碰撞体，仍在门的停靠判定中占一格。
- `PlayerAutumnInteraction` 在普通游玩时按配置键（默认 G）查找本场景的可用拉杆。将角色外围交互圈的中心换算到拉杆本地坐标，取拉杆 1×1 范围内的最近点，与世界空间圆形半径比较。随后用 Linecast 从角色刚体中心检查到拉杆中心，只检测 Solid 层的非触发碰撞体，并排除角色与拉杆自身及其子对象。拉杆和目标门所属区块都须已确认放置，预览时临时激活的区块不会通过检查。按距离选最近且未被遮挡的可用拉杆并切换。门在接受命令时也会检查自身的放置状态。开门状态由拉杆保存，并决定渲染器使用拨上或拨下的 64×64 Sprite。区块启用或禁用不重置状态。
- 两个 `AutumnPortal` 场景实例互相引用，各自在本地坐标定义 1×1 的中心点检测范围。玩家组件在物理帧检查从外到内的变化。以目标门的世界位置为起点，用 `Physics2D.OverlapPoint` 查询格心是否落在 `Solid` 层的非触发碰撞体内。命中时保持世界 X 坐标不变，每次向世界上方移动一格，首个未命中的格心即为落点。传送保留世界速度，更新玩家所在区块，默认冷却 0.3 秒，并在中心离开到达端前锁住该端。尚未正式放置的区块上的传送门不可用。预制体使用中心对齐的 64×64 铜环紫光 Sprite，绕中心旋转 90° 时各像素重合。

## 六、待补充技术约定

- 项目级物理与单位规范、资源加载约定，以及知识锁的关卡配置约定。

## 七、全局流程与 UI

### 1.资源与启动

- `Assets/Scenes/MainMenu.unity` 为构建列表首场景，`Assets/Scenes/Level0.unity` 为第 0 关。
- `Assets/Resources/GameApplication.prefab` 包含 `GameFlowController`、背景音乐、单次音效、角色移动循环和门移动循环四个音源、EventSystem 与 uGUI Canvas。
- `GameFlowController` 在场景加载前实例化该 Prefab，并使用 `DontDestroyOnLoad` 保留；不需要在每个关卡重复放置管理器。
- 同一 Prefab 内的 UI、音频与流程引用均序列化绑定。关卡中的玩家与交互组件在场景加载后查找。
- UI 采用 uGUI 和 TextMeshPro。Canvas 使用 1600×900 参考分辨率与 Scale With Screen Size。
- `Assets/Prefab/DialogueBox.prefab` 是 uGUI 对话视图。全局界面按需在 Canvas 上实例化，面板底部居中，左侧复用玩家待机 Sprite，右侧使用预制体上绑定的黑影 Sprite，每句仅显示当前说话人的立绘。`DialogueView.ApplySeason` 按当前关卡美术主题切换框体。
- 在 `GameConfiguration.asset` 的 `Levels` 中填写每关的 `Entry Dialogue`（说话方、可选姓名、正文）和 `Completion Story`（插画、展示秒数）。数组为空时保持原流程。过关插画按序播放并保持原图比例。播放期间使用 `Story` 流程状态暂停游戏和阻断玩家操作，界面使用非缩放时间。对白播放期间不能打开暂停菜单或返回选关。
- 入场对白最后一句确认后，`GameSaveStore` 将稳定关卡 ID 写入 `seenEntryDialogueLevelIds`，旧存档沿用原存档键，缺少该字段时按空列表读取。首次通关判定复用 `completedLevelIds`，到达终点即保存通关与解锁，插画结束后才显示胜利界面。
- 台本对白写入按选关名称匹配的 15 个关卡条目，包括引导关和尾声。各段都在入场时播放，括号里的动作和停顿随正文显示。
- 主菜单背景使用内含标题的 `Assets/Art/Backgrounds/MainMenuCaveBackground.png`，按 Sprite (2D and UI) 导入，使用 Point 过滤、Clamp 包裹，关闭 Mipmap 和纹理压缩。
- `MainMenuPanel/Background` 使用 `AspectRatioFitter.EnvelopeParent` 保持背景比例，并关闭 Raycast Target。底部居中的 `StartPrompt` 是纯 TextMeshPro 提示，关闭 Raycast Target。
- 主菜单从打开后的下一帧接收输入。除 Esc 外的键盘按键及退出按钮范围之外的鼠标点击由 `GameInterfaceController.StartGame` 打开选关。
- 全局 UI 预制体将 `QuitButton` 和 `QuitConfirmation` 绑定至界面控制器。退出按钮使用 `MainMenuQuitIcon.png`，位于左下角。点击按钮或按 Esc 打开确认层并屏蔽主菜单选关输入。取消或 Esc 关闭确认层，确认或 Enter 通过 `GameFlowController.QuitGame` 保存并退出。
- `LevelSelectMap` 在独立场景 `Assets/Scenes/LevelSelect.unity` 中通过全局 UI 的 `LevelSelectPanel` 生成连续的 uGUI 洞窟路线。主菜单的开始输入和关卡内的「选关界面」按钮均加载该场景，返回按钮与 Esc 加载主菜单场景。地图每层最多四扇门，按层折返排列。普通平台宽 920 个地图 UI 单位，交错层之间重叠 210 单位，约等于原平台瓦片六格。末层横跨全宽接住下落角色。视野按平台组总宽等比缩放，使左右端贴齐画面，并按实际可视高度跟随滚动。洞口标签读取关卡配置的 `displayName`，使用 ZCOOLXiaoWei SDF 中文字体。未解锁关卡和占位关隐藏标签。
- 地图的全屏洞窟背景、沿用原选关图风格的 `LevelSelectRockPlatform.png`、六种洞口、玩家预制体的 `SpriteRenderer` 和平台参数由 `GameApplication.prefab` 引用。选关通过同物体上的 `PlayerVisualAnimation` 读取角色预制体的待机、跑动、起跳、空中和落地帧，以 UI Image 随选关小人的移动状态显示。选关内的移动、跳跃和入洞动画使用非缩放时间。跳跃使用 `Jump` 输入，只能从平台起跳。站在平台上按 S 时，`LevelSelectMap` 的落地检测跳过当前平台，穿过该平台后恢复检测。最底层始终可以落脚。成功载入关卡时，`GameFlowController` 将关卡 ID 保存到 `lastLevelId`。打开选关时，`LevelSelectMap` 按该 ID 定位洞口，并立即更新小人位置、地图滚动和洞口高亮。没有有效 ID 时使用 0 号洞口。按 R 返回 0 号洞口，存档仍记录上次进入的关卡。门的解锁与完成标记读取现有存档，入洞复用 `GameFlowController.LoadLevel`。选关左上角的解锁按钮沿用主菜单退出按钮样式，使用独立的开锁图标。点击时把可游玩关卡的 ID 加入 `GameSaveStore` 的解锁列表，保存进度并立即刷新洞口显示。
- 设置界面使用三个独立音量卡片展示标签、用途说明、滑轨与百分比；打开页面时以 `SetValueWithoutNotify` 同步存档值并默认聚焦总音量，从暂停状态进入和返回时保持全局暂停。
- 暂停界面使用暖色半透明全屏遮罩、居中的 `PauseMenuCard.png` 岩框，以及复用 `MainMenuStoneButton.png` 的石质按钮。岩框内侧由不透明的 `ContentBacking` 补底。两张图使用 Point 过滤。继续探索为默认焦点，重开按钮使用暖红色提示。「选关界面」与通关面板共用返回选关流程。暂停、恢复和场景切换仍由 `GameFlowController` 执行。
- GameApplication 按关卡美术主题切换右上角暂停按钮、暂停面板、通关面板和 B 键区块浏览的配色与素材。暂停与通关面板共用季节卡片和按钮底板，区块浏览使用同季箭头和遮罩色。季节 Sprite 存放在 Assets/Art/UI/Seasonal。第 0 关使用春季界面。
- `GameInterfaceController` 用 `B` 切换区块浏览。`GameFlowController` 通过 `BrowsingChunks` 状态暂停时间并阻断角色输入，区块操作进行中暂不进入浏览。
- `ChunkCollectionPanel` 按 `LevelManager.ChunkConfigurations` 的顺序列出 `isMovable` 为真的区块，用 `IsChunkUnlocked` 与 `HasFragment` 确定显示状态。预览方形边长默认为视口高度的 85%，窄窗口时按宽度收缩。
- `ChunkPreviewGraphic` 使用区块边界、瓦片与 Sprite 的数据生成只读 UI 网格，保留区块当前的旋转和镜像。未激活的矩形瓦片地图通过父级 `Grid` 的格尺寸、格间距与瓦片锚点计算位置。未解锁区块根据碎片总数计算固定的周界分割点，按碎片编号顺时针划分，并以不透明的近黑色覆盖缺失区域。所有区块显示白色边框，边框和分割线共用线宽，两侧各有约一个屏幕像素宽的透明度过渡。已解锁区块直接显示完整预览。
- `ResultPanel` 在通关时显示，使用当前关卡的暂停岩框、按钮底板与遮罩配色。「选关界面」直接加载 `LevelSelect`，沿用存档记录的上次关卡定位。有下一关时默认聚焦下一关，否则默认聚焦重试。
- 关卡 HUD 右上角的石质「暂停 Esc」按钮点击调用 `OpenPause`。左上角的 `ChunkInteractionHud` 在普通游玩状态下每帧末读取 `GetInteractionCandidate()`，按候选方向旋转大箭头和阻挡岩石。可放置时弧箭头指向大圆内，可拿下时朝向库存圈。目标是固定区块时显示大箭头和常亮库存数。可放置但库存为空时只显示方向和常亮的 0。放置或拿下模式保留进入前的图标、方向和库存数，期间跳过候选查询，确认或取消后恢复更新。未处于区块内或全局流程阻断游玩时隐藏普通提示。冬季 HUD 直接读取 `PlayerFreezeController.FreezeProgress`，通过 uGUI Image 的 Radial360 填充冬季 HUD 图集中的圆形冰岩 Sprite，从 12 点方向顺时针显示冰岩扇形。达到阈值但尚未真正冻结时保留最后 1% 的缺口。冻结后保留满圆，隐藏方向、取放和库存图标。解冻或计时归零时清除扇形。圆心和半径按冬季图标内缘配置。
- `ChunkInteractionHud` 默认以 120 个 Canvas 单位为边长，按素材留白定位可见左边缘，并将圆框顶部与 Esc 按钮顶部对齐。在摄像机更新后，从提示左上角默认占位的两个对角发出屏幕射线，与玩家所在的 XY 平面相交。投影区域与玩家当前启用的 SpriteRenderer 边界重叠时，提示向下移动自身 RectTransform 的高度。玩家离开左上角默认占位后，提示回到原位。放置和拿下期间仍更新提示位置。
- `GameApplication` 预制体统一引用四套季节图标、暂停按钮锚点和库存数字使用的站酷小薇体 SDF。绑定关卡角色时，指示器根据关卡美术主题选择冬、夏、秋图标，春季和第 0 关使用默认春季图标。每套图标包含大圆框、库存圆框、方向箭头、弧形取放箭头和挡墙平板。B 键区块浏览使用 `chunkCollectionFont` 作为独立的序列化字体引用。
- `SeasonalCeiling` 在关卡加载时根据美术主题选择 `Art/Foregrounds` 中的天花板 Sprite。通过 GameHUD 的首个子 Image 固定在屏幕顶部，全宽铺开，最高占屏高 16%。天花板在世界画面上方、HUD 和菜单下方，不接收射线。第 0 关使用春季天花板。
- 主菜单、选关、设置、暂停和结果面板带 0.12 秒 unscaled-time 淡入；淡入不禁用交互，场景加载期间的输入屏蔽仍由 Loading 状态和 Transition CanvasGroup 负责。
- 全局按钮统一 Hover、Selected、Pressed 和 Disabled 色彩反馈；Canvas 按 1600×900 高度适配，已覆盖 4:3、16:9、16:10 和约 21:9 比例。
- 中文字体源文件与许可证位于 `Assets/Settings/Fonts`。界面和 TextMeshPro 默认字体使用动态 SDF 的站酷小薇体，缺字时回退到 Noto Sans SC。站酷小薇体的源字体字符映射和 SDF 字符表移除了「回」（U+56DE），由已有的 Noto Sans SC 回退字体显示这一字形。缝合像素字体 12px 简体比例版已存入字体目录。UI 重建工具读取 TextMeshPro 默认字体。TMP 基础资源位于 `Assets/Settings/TextMeshPro`。
- `CavernsPipeline.asset` 和 `CavernsRenderer2D.asset` 为缺失管线引用的替代配置，使用 URP 2D Renderer；没有调整 Layer、Tag 或物理矩阵。

### 2.关卡配置

- `Assets/Settings/GameConfiguration.asset` 保存主菜单与选关场景路径和有序关卡列表。
- 每项包含稳定且唯一的 `id`、显示名称、完整场景路径与音乐资源。
- `GameConfiguration.asset` 按场景名前缀配置每季的三套固定远景。`seasonalArtOverride` 可覆盖本关的远景、天花板和界面主题，第 0 关配置为 `Spring`。相机使用 Camera 预制体引用的 `CameraBackdrop` 材质。
- ID 用于存档，后续不要随意更名；关卡顺序决定下一关与解锁顺序。
- 新增关卡时同时加入此配置与 Build Settings，并保留原场景 GUID。
- 关卡顺序为 `Level0`、春 1–6、夏 1–6、秋 1–9、冬 1–11、`WinterAutumn`。第 0 关的出口随所在区块旋转和移动，通关后解锁春 1。
- 冬季设计表用 `1` 生成冰块，`-1` 和 `0` 分别定位玩家和过关点，反斜杠生成反光镜。冬 7 的第一区块取 `A:P`，第二区块取 `R:AH` 并略过 `AG`。冬 9、10 的两块分别取 `A1:P16` 和 `A19:P34`。
- 冬 4 开局固定上方区块。冬 7 的两个区块均在开局放置，均可拿下，初始可用区块列表为空。冬 8、11 各有一个区块。冬 9、10 预放置两个区块，第二区块位于第一区块正左侧。各区块的 `ChunkWeather` 启用冻僵。
- 选关标签显示 0、春1–春6、夏1–夏6、秋1–秋9、冬1–冬11、尾声。通关春 6 后解锁夏 1，夏季六关按顺序解锁。固定远景按关卡美术主题选取，季内分段仍按实际场景名前缀和关卡列表顺序计算。读取存档时，按当前顺序补解锁已通关关卡之后的首个可游玩关卡，同时保留已有解锁记录。
- 秋 9 使用设计表 `A1:P16` 和 `A19:P34` 两块，第一块在上，开局均已放置。拉杆 3 和 5 分别控制向下移动的 2×2 门 4 和 6，传送门 2 与 12 配对。
- 冬秋联合由 16 块已放置区块组成，按表格顺序从左到右摆放，上排 9 块、下排 7 块。下排左端比上排左端向右偏移一个区块（16 格）。每块启用冻结和日照，使用冬季瓦片。斜杠和反斜杠分别放置两种方向的反射镜，编号 2–16 的同号传送门互相配对。15 号传送门 B 端位于第 15 区块内，局部坐标为 `(-2.5, -5.5)`。
- 春 1–6 的场景文件按选关编号命名。原春 4 与原春 6 交换后，存档 ID 随场景内容保留，现春 4 和春 6 的存档 ID 分别为 `Spring5` 和 `Spring3`。每个槽 16×16 格，A1 左下角对应世界原点，P 格按空气处理。
- 春 1 使用三个开局已放置的区块。春 2 下排有两块，右下块正上方有一块，三块开局均已放置。
- 春 3 的上层 B 桥开局已在可用区块列表中，可直接放置到指定位置。桥遮挡下层 B 三株花苞上方的降雨。春 3 的荆棘、尖刺、花苞和出口通过所属区块的 MechanismTilemap 绘制。
- 春 4 采用两行两列的四块布局。春 5 在三行两列的布局中留空左上和右下，共四块。春 6 采用四列两排的布局，上排第三列留空，共七块。三个关卡的区块开局均已放置。
- 配置了指定放置位置的春季区块在确认放置时校验目标槽，被拒绝时保留预览。玩家进入关卡下方的掉空触发区时整关重开。
- `Summer1` 使用上下两块固定区块，对齐上下三格口，靠掉空复位从下室进入上室。`Summer4` 有七块开局放置的固定区块。拾取区块 004 的一枚碎片即可解锁区块 008，以 0° 放在下排中央后接通左右下层房间。沿右下房掉空可通过右上区块的顶口进入出口房。
- `Summer2`「翻过石阶」开局放置三块固定区块，左侧三枚碎片解锁未放置的石阶。中岛的蘑菇用于将取回的石阶镜像放到另一侧。`Summer3`「独石回身」开局放置一排五块，第四块可移动，右端保留单格独石供站立拿取和放回。两关沿用通用区块操作和接触出口通关。`Summer6` 的九个 16×16 区块按 3×3 排列，按每行从左到右、各行从上到下编号。左列三个区块在初始布局中按格左右镜像地形与道具，左右尖刺互换方向，合并碰撞路径同步镜像。第二、三列的六块沿用左下区块镜像前的地形和尖刺布局。九块均开局放置且可移动。夏 2、夏 3 的掉空区使用「掉空重开」。夏 1、夏 4–6 使用「掉空复位」。
- 夏 2、3、4 的场景按选关编号命名，存档 ID 依次为 `Summer3`、`Summer4`、`Summer2`。

### 3.流程入口

- `GameFlowController.Instance.CompleteLevel()`：仅在 Playing 状态记录通关，解锁下一关并显示结束界面；重复调用不重复记录。
- `TryPlayDialogue(LevelDialogueLine[] lines)` 由机关或其他关卡脚本调用。仅在正常游玩、有对白预制体且至少一句正文有效时返回 true。播放结束恢复游玩。触发条件和重复次数由调用方决定，中途对白不写入入场已读记录。
- `AreAllLevelsCompleted` 根据实际通关记录检查所有非占位关，至少需要一个可玩关卡。补完最后一个未通关的可玩关时，在本关插画结束、进入 Completed 后发出 `AllLevelsCompleted` 事件。已有全通存档可直接查询属性。
- 结局接入方可在事件中调用 `TryPlayEnding(LevelDialogueLine[] lines, LevelStorySlide[] slides)`。仅在全通且处于 Completed 时接受请求，按对白、插画顺序播放，任一参数可传 null。没有有效内容时返回 false。播放结束恢复 Completed，重播策略由调用方决定。
- `RestartLevel()` 异步重新加载当前关卡，使用场景初始状态。即死伤害可调用此接口。从 Unity 编辑器直接试玩未登记的关卡时，使用编辑器场景加载接口重开已保存的场景，加载结束后恢复游玩状态。
- `RespawnPlayerAt(Vector3 position)` 仅在游玩状态有效。它取消区块预览，将玩家移到指定世界坐标，清除线速度、角速度和缓存跳跃，再刷新玩家所属区块。左右颠倒状态随玩家保留。已收集碎片、已确认的区块修改和机关状态随当前场景保留。
- `LoadLevel(string levelId)`：只加载已解锁且已加入构建列表的关卡。
- `LoadNextLevel()`、`ReturnToMainMenu()` 提供流程入口。
- `LevelFlowTrigger` 可挂到带 2D Trigger Collider 的出口或伤害区域，使用 Inspector 选择通关或重载当前关卡。它只响应自身或所属刚体带 `Player` Tag 的非 Trigger 碰撞体，默认只触发一次。
- 在关卡场景中直接摆放玩家。玩家根对象的位置就是关卡加载及重开时的出生位置。
- 过关点使用 `Assets/Prefab/LevelExitPoint.prefab`，配置为 `Exit` Tag、`AutoTrigger` Layer 和 `BoxCollider2D` Trigger，通过 `LevelFlowTrigger` 接入通关流程。只有玩家实体碰撞体进入才触发通关，外围交互 Trigger 不触发。出口的默认 Sprite、颜色、材质和排序设置在预制体上。出口可作为区块的预制体子对象摆放，也可在 `MechanismTilemap` 上绘制对应季节的出口瓦片。预制体实例通过覆盖 Sprite 区分季节，出口瓦片通过 `MechanismTile` 实例化同一预制体。第 0 关使用春季贴图。
- 各关卡共用 `Assets/Prefab/FallBoundary.prefab`。`FallBoundary` 的 `Outcome` 可选掉空复位或掉空重开。实体碰撞体进入掉空触发区时处理掉空。各关卡的初始 XY 坐标继承预制体的 `(0, 0)`，覆盖宽度由场景配置。`FallBoundary` 在初始化及收到 `LevelManager.PlacedChunkLayoutChanged` 时更新高度。确认放置、拿下或原地旋转会发出该事件，预览与取消不会发出。更新时，将触发区上沿移到最低已放置区块的世界边界下方 4 个单位。没有已放置区块时保持当前高度。
- 掉空复位时，`FallBoundary` 先检查玩家掉空位置的世界 X 正上方是否有已放置区块。该列为空时直接重开本关。通过此检查后，再通过 `LevelManager.TryGetHighestPlacedChunkTop` 在最后所在区块的中心竖线上查找最高的已放置区块。候选区块的上边缘高度至少等于最后所在区块的上边缘。没有最后所在区块时用玩家的 X 查找。复位的 Y 为目标区块的世界上边缘加 0.5 格，X 和 Z 取触发掉空时的位置。找到位置后调用 `RespawnPlayerAt`，找不到时调用 `FailLevel` 重开本关并播放失败音。
- 致死钟乳石使用 `Assets/Prefab/LethalStalactite.prefab`，作为所属区块的子对象摆放。预制体使用 `Damage` Layer 和贴合三角形的 `PolygonCollider2D` Trigger，玩家实体碰撞体进入时由 `LevelFlowTrigger` 重载当前关卡。 `Visual` 子对象使用 64 PPU 的岩石钟乳石 Sprite，在渲染器上沿 Y 翻转以对齐朝上的碰撞尖端。
- 场景切换时取消当前区块预览、禁用移动输入，使用不受 Time.timeScale 影响的淡入淡出，加载期间屏蔽重复加载请求。

### 4.暂停与输入

- 全局状态包含 MainMenu、Playing、Paused、BrowsingChunks、Completed 和 Loading。
- `GameFlowController` 统一写入 `Time.timeScale` 和 `PlayerMovement.SetInputEnabled`。游玩期间只有退出区块操作后才恢复物理和移动输入。
- 菜单暂停保留区块交互状态，继续时恢复到先前的操作。加载和结算期间保持暂停，区块操作取消后仍由当前全局状态决定是否恢复。
- `PlayerChunkInteraction.Update` 在全局流程阻止输入时不读取操作键。
- 新增 `CancelCurrentInteraction()` 接口，在通关和切换场景时复用原有取消逻辑恢复预览与摄像机。

### 5.本地记录与音频

- `GameSaveStore` 使用独立的 PlayerPrefs 键 `ShatteredCaverns.Progress.v1` 保存版本化 JSON。
- 保存稳定关卡 ID 列表、最近关卡和三个音量值；损坏 JSON 或不支持的版本回退为初始数据。
- 读取存档时删除配置中已不存在或重复的关卡 ID，已完成关卡保持解锁，无效最近关卡被清空，修正结果会写回 PlayerPrefs。
- 返回设置、切换场景、通关、应用暂停与退出时写盘。
- 不记录玩家位置、碎片实例、区块变换或音乐播放时间；重开使用场景初始状态。
- `GameAudioPlayer` 分别播放背景音乐、单次音效、角色移动循环和门移动循环。实际音量为主音量乘音乐或音效通道音量。跑步和藤蔓攀爬共用一个音源，按移动状态切换。攀爬时只有刚体有实际竖直速度才播放攀爬循环，音频一轮 1.2 秒。停在藤蔓上时停止攀爬循环，离开藤蔓后按新的移动状态处理。冻结、暂停、区块操作或退出关卡时停止角色移动循环。
- 主菜单和选关共用一首背景音乐。第 0 关和春季关卡使用春季曲目，夏季与秋季分别使用各自的曲目，冬季关卡与冬秋联合关使用冬季曲目。
- 起跳、落地、冻住、解冻、拾取、吃蘑菇和传送按实际发生的事件播放。区块音效分别对应按 F 进入操作、按 F 无法进入、Q／E 旋转和成功确认放置或拿下。选关进洞、主菜单进入选关和界面按钮共用确认音效。
- 门移动使用共用循环音源，至少一扇启用的门仍在移动并且玩法时间运行时才播放。门到位、被禁用或游戏暂停时停止对应播放。拉杆切换只更新外观和门状态。
- 花苞绽放、苔藓膨胀和藤蔓每次连续生长的开头共用植物生长音效。跨区块藤段接续同一株藤的生长，同一次生长只从源藤段发声。
- 即死和致死掉空播放失败音，成功掉空复位播放复位音，手动重开沿用按钮音。单次音源随 `GameApplication` 常驻，复位和场景重载不截断这两段音效。同一种长音效正在播放时跳过重复触发。
- `PlayMusic(AudioClip)` 与 `PlaySound(AudioClip)` 可供玩法对象调用；相同背景音乐不会因为重复请求而从头播放。
- `PlayMusic(AudioClip, float fadeDuration)` 支持先淡出旧音乐、再淡入新音乐；时长为每一段淡变的秒数，0 表示立即切换。重复请求正在切换到的音乐不会重置过渡；新请求取消旧过渡。
- `StopMusic(float fadeDuration = 0f)` 停止并清空音乐，传入空音乐具有相同效果。`PauseMusic()`／`ResumeMusic()` 保留并恢复播放位置，`IsMusicPaused` 表示接口暂停状态。
- 淡变使用不受 `Time.timeScale` 影响的时间，音量设置会即时乘入淡变增益；手动暂停音乐时淡变也暂停。游戏暂停与区块操作默认保持背景音乐播放，不自动调用音乐暂停接口。
- 场景切换通过 `GameConfiguration.MusicFadeDuration` 设置淡变时长，默认每段 0.5 秒；相同音乐跨场景保持播放。接口入口为 `GameFlowController.Instance.AudioPlayer`，应在全局流程初始化后调用。
- 音乐放在 `Assets/Audio/Music`，音效放在 `Assets/Audio/SoundEffects`。通过 `Assets/Settings/GameConfiguration.asset` 配置菜单音乐、每关音乐和各事件音效。背景音乐循环播放，切换速度由 `Music Fade Duration` 控制。音量沿用现有设置与存档。

### 6.Editor 工具与验证

- `Tools > Shattered Caverns > Build Game Interface` 在 UI 预制体缺失时，复用现有关卡配置和字体生成 `GameApplication.prefab`。主菜单场景及关卡构建列表由项目单独维护。
- `Tools > Shattered Caverns > Apply Responsive Layout` 应用当前 CanvasScaler、HUD 暂停按钮和主菜单按键提示的布局。
- `Tools > Shattered Caverns > Apply Main Menu Redesign`（macOS `Cmd+Shift+M`）通过 Unity API 配置背景导入并将主菜单视觉结构应用到现有 Prefab。
- `Tools > Shattered Caverns > Apply Settings Redesign` 通过 Unity API 将声音设置的卡片、滑轨、手柄、百分比和导航样式应用到现有 Prefab，不修改音频与存档架构。
- `Tools > Shattered Caverns > Apply Pause Redesign` 通过 Unity API 将遮罩、中央卡片和按钮排版应用到现有 Prefab，不修改暂停职责边界或区块交互代码。
- `Tools > Shattered Caverns > Apply Result Redesign` 通过 Unity API 将结果遮罩、中央卡片、状态强调条和按钮层级应用到共用结果面板。
- `Tools > Shattered Caverns > Apply HUD Redesign` 将现有 HUD 精简到暂停按钮。界面重建工具会生成连续选关面板并接好素材与字体。
- `Tools > Shattered Caverns > Apply Interface Polish` 为五个主要面板配置 CanvasGroup，并统一按钮状态色和 CanvasScaler 适配设置。
- `Tools > Shattered Caverns > Validate Game Flow` 先检查关卡配置与 Build Settings，再在 Play Mode 中验证主菜单、连续选关、进洞、菜单焦点、区块浏览、设置保存、存档规范化、场景重载、暂停、区块操作暂停、流程触发器、结束界面和音频。
- 验证报告输出到被忽略的 `Logs/GameFlowValidation.txt`；测试前备份该存档键，退出测试后恢复，不影响玩家进度。
- 编辑器的 `Tools > Shattered Caverns > Play With Temporary Save` 使用空白内存存档运行。一次 Play 内重进场景仍保留已读和通关状态，退出 Play 后丢弃。该模式跳过正式 PlayerPrefs 存档的读取和写入。
- 验证器临时允许后台运行，避免编辑器失去焦点时停止场景帧而导致超时。
- 实际通过项数以 `Logs/GameFlowValidation.txt` 为准。
## 关卡背景配置

每个季节在 `GameConfiguration.asset` 中按 1、2、3 号顺序引用三张图，分别对应 `[Season]CaveWall`、`[Season]CaveWall02`、`[Season]CaveWall03`。按关卡列表中的季内顺序分成三个连续区间。各背景先分配「该季关卡数 ÷ 3」的整数部分，余数为 1 时给 1 号多分一关，余数为 2 时给 1、2 号各多分一关。每关使用对应区间的一张图。未注册但场景名匹配季节的测试关卡使用该季 1 号背景。第 0 关使用春季 1 号远景，单列于春季六关的分段之外。

纹理使用 Full Rect Sprite，沿横竖两轴重复。`CameraController` 为固定远景创建 `CameraBackdrop` 的材质实例，直接绑定对应纹理，着色器在视口内按世界坐标取样。开局以已放置区块包络的左边缘和下边缘作为平铺起点，横竖每 32 个世界单位重复一次，对齐标准区块网格的每两格边界。平铺起点在本关内固定。秋冬保留 0.5 的受光比例。

区块的 `Background` 节点挂载半透明方形 Sprite，默认隐藏，只在 F 键操作预览时染色显示。

`GameConfiguration` 的季节条目可为关卡相机配置对比度与饱和度。两项均为 0 时沿用默认渲染。有调色的关卡通过 URP Color Adjustments 处理相机画面，`GameCanvas` 在该相机内绘制以参与调色，相机停用时恢复为 Screen Space - Overlay。

`SeasonalExteriorVisual` 挂在 Camera 预制体上，按美术主题为冬季（含冬秋联合）、春季（含第 0 关）、夏季和秋季选择两种区块外装饰材质。组件监听布局变化，包含预览，使用活动区块的原始边界和各横向区间的最高顶边分类。包络下方从最左到最右统一显示底部纹理，包含两段之间的空档。空处上方没有区块时显示飘落纹理，飘落纹理以各横向区间最高的区块顶边为遮挡边界。网格按需重建，排序在远景与玩法对象之间。区块外纹理无碰撞，也不参与天气或机关判定。

春季使用每 4×4 格平铺的装饰雨。秋叶和冬雪各使用一张 1024×1024 的透明纹理，每 16×16 格平铺。夏季金绿浮尘使用一张 1280×1280 的透明纹理，每 20×20 格平铺。四季的飘落纹理共用春雨着色器，按世界坐标连续下滚。雨、叶、雪和浮尘的下落速度分别为每秒 7.5、约 4.27、2.025 和 1.6 格。冬雪和浮尘按纹理位置错开横摆相位，水平振幅均为 0.18 格。春、夏、秋、冬的底部纹理分别是镂空刺藤、蕨藤、枯根和冰棱，均按 5×5 格平铺。蕨叶局部轻摆，冰棱在局部边缘改变高光。`AnimatedWorldTile` 驱动仍在使用的动画图集，每张图集含 28 张 160×160 帧，以每秒 9 帧循环播放，并在当前帧内使用 Point 过滤取样。
