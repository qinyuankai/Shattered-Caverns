# 《破碎洞窟》AI 协作约定

本文件适用于《破碎洞窟》项目的完整生命周期，仅面向参与项目工作的 AI。项目只保留项目根目录下的这一份 `AGENTS.md`，不设置上级或子目录版本。

## 一、项目基本信息

- 项目名称：破碎洞窟（Shattered Caverns）
- 项目类型：2D 平台解谜游戏
- Unity 版本：`2022.3.62f3c1`
- 渲染管线：Universal Render Pipeline 2D
- 目标平台：Windows
- 项目文档：Markdown（`.md`）

项目基本信息、技术路线或目录结构发生长期变化时，应同步更新本文件。

## 二、目录与资源组织

当前目录约定如下：

```text
Assets/
├── Art/
│   ├── Characters/
│   │   ├── Player/
│   │   └── Enemies/
│   ├── Chunks/
│   │   ├── Tiles/
│   │   ├── Backgrounds/
│   │   └── Decorations/
│   ├── Items/
│   │   ├── Fragments/
│   │   ├── Collectibles/
│   │   └── Keys/
│   ├── Effects/
│   ├── UI/
│   ├── Backgrounds/
│   ├── Foregrounds/
│   └── References/
├── Audio/
│   ├── Music/
│   └── SoundEffects/
├── Scripts/
│   ├── Character/
│   ├── Chunk/
│   ├── Items/
│   └── Levels/
├── Prefab/
├── Scenes/
├── Settings/
└── Resources/

Docs/
├── GDD.md
├── TDD.md
├── 道具文档.md
├── AutumnMechanics.md
├── WinterMechanics.md
├── Worldview.md
├── MeetingMinutes.md          会议目录
├── MeetingMinutes/            分次纪要
├── DeliveryReport.md
├── DeliveryReport.pdf
├── ReportFigures/
├── TestEvidence/
├── CodingStandards.md
├── TestReport.md
└── Deployment.md

Tests/                     独立逻辑测试和关卡配置检查
.github/workflows/         持续集成配置
```

- 脚本按照职责放入现有的 `Character`、`Chunk`、`Items` 和 `Levels` 目录。
- `Art` 只存放美术源文件和参考图，不存放 Prefab、Tile、Tile Palette 或其他 Unity 功能配置资源。
- `Art/Characters/Player` 存放玩家角色的 Sprite、动画帧和角色相关美术资源。
- `Art/Characters/Enemies` 存放敌人角色的 Sprite、动画帧和敌人相关美术资源。
- `Art/Chunks/Tiles` 存放区块地面、墙体等 Tile 使用的源图片。
- `Art/Chunks/Backgrounds` 存放区块内部使用的背景图片或背景 Sprite。
- `Art/Chunks/Decorations` 存放区块内部的装饰性美术资源。
- `Art/Items/Fragments` 存放区块碎片相关美术资源。
- `Art/Items/Collectibles` 存放一般收藏品相关美术资源。
- `Art/Items/Keys` 存放钥匙类道具相关美术资源。
- `Art/Effects` 存放粒子、闪光、冲击等视觉特效资源。
- `Art/UI` 存放界面图标、按钮、面板和其他用户界面美术资源。
- `Art/References` 存放角色设计图、风格参考图和其他仅供开发参考的图片，不作为游戏运行资源使用。
- 背景音乐放入 `Audio/Music`，音效放入 `Audio/SoundEffects`。
- 屏幕边缘的关卡装饰前景放入 `Art/Foregrounds`。
- 全局摄像机背景图片放入 `Art/Backgrounds`；区块内部背景放入 `Art/Chunks/Backgrounds`。如果使用摄像机纯色背景，则直接配置 Camera，不创建图片资源。
- `Tile`、`Tile Palette`、物理材质、渲染设置等 Unity 功能配置资源放入 `Settings`，不放入 `Art`。
- 当前预制体数量较少，暂不进一步分类；数量增加后再分类。
- `MainMenu`、`LevelSelect`、`Level0` 和各季节关卡场景放在 `Assets/Scenes`。
- 当前其他游戏资源数量较少，暂不建立更细的资源分类；后续需要时再定义。
- Tests 放在 Assets 外，勿将引擎替身导入 Unity。确需新增时，应先说明用途和目录归属。
- 游戏内对象、Prefab、场景和资源统一使用英文命名，不使用中文命名。

## 三、命名规范

- C# 文件名与其中的主要类名一致。
- 类、接口、枚举、方法和公共属性使用 PascalCase。
- 私有字段使用 camelCase。
- 布尔字段使用能够表达状态的名称，例如 `isMovable`、`isPlaced`、`has...`。
- 枚举值使用 PascalCase。
- Prefab、场景、脚本、Tile、材质和其他游戏内资源使用英文名称。
- 区块由关卡管理器按照配置顺序命名为 `Chunk_001`、`Chunk_002` 等。
- 新命名应优先保持与现有项目命名方式一致，不为局部对象引入特殊风格。

## 四、AI 修改原则

- 只按照用户要求进行最小范围修改。
- 不重构与当前需求无关的代码、资源、场景或文档。
- 不擅自添加代码注释、XML 文档注释或说明字符串。
- 每次修改后必须详细报告：修改了哪些文件、哪些范围、具体改动是什么，以及可能的影响。
- 修改前应先检查当前实现，不能基于过时假设直接改写。
- 发现需求、代码、Prefab、场景和文档不一致时，应明确指出，不得假装它们已经一致。
- 需要长期保留的技术约定应记录到 `Docs/TDD.md`；玩法规则应记录到 `Docs/GDD.md`。
- 不把阶段性实验、临时方案或未验证内容写成正式约定。

## 五、代码与硬编码

- 尽量避免硬编码，尤其是会随关卡、Prefab 或项目配置变化的数值、对象关系和资源路径。
- 可以通过 Inspector、关卡配置或已有公共接口表达的内容，不应重复写死在代码中。
- 如果项目中出现不必要、难以维护或不方便调整的硬编码，应提醒用户，并说明其影响。
- 发现硬编码但当前需求不要求修改时，只提醒，不擅自扩大修改范围。
- 公共接口、数据结构和系统职责发生变化时，应同步检查 TDD 和相关调用方。

## 六、Unity 引用与配置

- 同一个 Prefab 内部的对象关系必须优先使用 Inspector 序列化引用。
- 对于场景级对象，在对象数量不固定、目标明确且容易区分时，可以使用运行时查找。
- 如果对象关系可以稳定地通过 Prefab 引用表达，不使用运行时查找替代。
- 能够规范配置的内容尽量写入 Prefab 和脚本，减少后续重复设置。
- Layer、Tag 和 Sorting Layer 已基本定义完成；没有特殊需求时不得修改。
- 修改 Unity 序列化文件、Prefab、场景或 ProjectSettings 时，必须重点报告具体修改内容及可能影响。
- 不直接修改 Unity 序列化文件来绕过正常的 Inspector 配置，除非用户明确要求或该修改确实属于必要的工程操作。

## 七、项目对象约定

### 1.Layer

当前 Layer 约定如下：

- `Player`：玩家实际实体碰撞体
- `PlayerInteraction`：玩家外围交互触发器，不参与区块边界检测
- `Chunk`：区块边界检测碰撞体
- `Solid`：地面、墙壁和其他实体阻挡
- `Enemy`：敌人实体
- `AutoTrigger`：接触后自动触发的检测体
- `ManualTrigger`：接近后需要输入触发的检测体
- `Damage`：伤害碰撞体或检测区域

Layer 用于物理碰撞矩阵和查询筛选，不用于替代脚本类型或区块归属关系。

### 2.Tag

当前 Tag 约定如下：

- `Player`
- `Solid`
- `Enemy`
- `Checkpoint`
- `Exit`
- `Chunk`

没有特殊需求时不新增或修改 Tag。对象的详细类型和行为优先由组件或数据定义。

### 3.Sorting Layer

当前绘制顺序从后到前为：

```text
Background → Environment → Characters → Effects → Foreground → UI
```

特效当前放在角色前、前景遮挡物后，即位于 `Characters` 和 `Foreground` 之间。

- 游戏内 UI 使用 uGUI 与 TextMeshPro，全局 UI Prefab 为 `Assets/Resources/GameApplication.prefab`。
- 关卡顺序、稳定关卡 ID 与音频引用由 `Assets/Settings/GameConfiguration.asset` 配置；关卡 ID 参与存档，不随意更名。
- 全局暂停与区块操作暂停需协调恢复，避免各系统独立重设游戏时间。

## 八、文档维护

### 1.README

`README.md` 记录项目简介、运行方式、Unity 版本、当前状态和基本协作信息。

### 2.GDD

`Docs/GDD.md` 记录游戏定位、核心玩法、玩家能力、区块规则、关卡规则、交互反馈和待定设计。

### 3.TDD

`Docs/TDD.md` 记录技术基线、对象结构、脚本职责、公共接口、数据流、资源配置和实际实现约定。

### 4.交付材料

会议纪要仅记录实际讨论。编码规范与工程约定保持一致。测试报告标明版本、验证范围和证据，部署说明区分源码构建与发行包运行。README 提供索引。

### 5.AGENTS

`AGENTS.md` 只记录长期有效的 AI 协作和工程修改规则，不记录阶段性任务清单或临时实验方案。

文档随已确认的实际玩法和技术实现更新。玩法变更同步更新 GDD 和相关 TDD，纯技术变更主要更新 TDD。未实现的设计标明状态。

## 九、Git 提交约定

- 提交信息保持简约并使用规范类型。
- 推荐格式：`<type>: <中文简短描述>`。
- 常用类型：
  - `feat`：新增功能
  - `fix`：修复问题
  - `refactor`：不改变功能的重构
  - `docs`：文档修改
  - `chore`：工程配置或维护
- 提交类型和描述必须反映实际修改，不把未完成内容描述为已完成。
- 每次 Git 提交前，程序员应检查 `AGENTS.md` 是否落后于当前项目规则；如果规则已经变化，应先更新本文件。

## 十、长期维护

以下情况需要检查并按需更新本文件：

- Unity 版本或目标平台变化；
- 目录结构或资源分类变化；
- 命名规则变化；
- Layer、Tag 或 Sorting Layer 发生正式调整；
- AI 修改范围、引用策略或代码规范变化；
- 文档职责发生变化；
- Git 提交约定变化。

本文件由项目程序员维护。阶段性任务、开发计划、测试结果和临时决定应记录在对应文档或提交说明中，不应直接替代本文件的长期规则。
