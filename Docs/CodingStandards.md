# 《破碎洞窟》代码编写规范

适用于 Unity 2022.3.62f3c1、C# 与 URP 2D 项目。本文将 [工程协作约定](../AGENTS.md) 整理为开发和代码评审检查项。

## 一、命名与目录

| 对象 | 规则 | 示例 |
| --- | --- | --- |
| 类、接口、枚举、枚举值、方法、公共属性 | PascalCase，主要类与文件同名 | WinterMirror.cs、GameSaveStore、FindLevel |
| 私有字段与局部变量 | camelCase，布尔量表达状态 | freezeSeconds、isPlaceholder |
| 场景、资源、Prefab | 使用英文，沿用同类资源命名 | MainMenu、Winter1、GameApplication |
| 区块 | 由管理器按配置顺序命名 | Chunk_001、Chunk_002 |

- 角色、区块、机关和关卡流程分置于 Assets/Scripts 下的 Character、Chunk、Items、Levels。编辑器工具放入 Editor。
- 美术源文件放 Art，音乐与音效分放 Audio/Music 和 Audio/SoundEffects。Tile、材质与配置放 Settings。使用 Unity 移动资源并一同提交 .meta，避免引用失效。
- 采用四空格缩进，大括号独占一行。缩小可见范围，方法按职责拆分。只对难以从代码看出的约束说明原因。

## 二、组件与数据

1. 同一 Prefab 内优先序列化绑定，在 Inspector 配置。场景对象数量不确定时再查找。避免每帧按名称检索或重复分配集合。
2. 关卡顺序、稳定 ID、场景路径与音频引用由 GameConfiguration.asset 管理。显示名或关卡顺序变化时保留已有 ID。涉及旧存档时验证迁移和无效 ID 清理。
3. 固定参数用具名常量，可调参数由序列化字段管理。跨模块调用使用明确的接口，避免多个模块维护同一套状态。
4. Layer 用于碰撞筛选，Sorting Layer 用于绘制顺序，组件负责对象身份。玩家实体与交互触发器分离。不要用视觉贴图推断实体阻挡。
5. 区分世界坐标、区块局部坐标和格坐标。修改旋转、镜像或区块归属后，核对边界碰撞、机关位置和光照更新。打开和关闭暂停菜单时保留原先的区块操作状态。
6. UI 使用 uGUI 与 TextMeshPro。检查不同宽高比下的可读性和焦点。更新音频时分别验证音乐和音效音量。

## 三、变更与验证

- 提交前检查 diff、资源引用、场景清单与文档。忽略 Library、Temp、Logs、个人 IDE 设置、编译产物和测试临时文件。不要提交令牌、私人记录或本机绝对路径。
- 提交采用“类型 + 简短中文描述”，如「fix: 修正镜面旋转后的光线方向」。功能、修复、重构、文档、测试与配置分别使用 feat、fix、refactor、docs、test、chore。
- 玩法变化同步 GDD，技术接口变化同步 TDD。通过 PR 说明影响范围和验证结果。保留失败记录，未执行的验收项不标为通过。
- 合并前按 [测试报告](TestReport.md) 运行受影响的检查。交付前核对 main 与 deploy 的差异，确认正式场景、版本和资源一致。
