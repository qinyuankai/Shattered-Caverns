# 《破碎洞窟》安装、部署与运行说明

## 一、从发行包运行

本项目是 Windows 单机游戏。发行包解压后直接运行，无需 Unity、登录账号、管理员密码、服务端或外部数据库。下文以 Windows x86_64 发行包为例，文件名以实际构建输出为准。

1. 将完整 ZIP 解压到可写目录，不要在压缩包内双击运行。保留 EXE、同名的 _Data 目录、UnityPlayer.dll 和构建时生成的其他依赖（例如 MonoBleedingEdge 或 GameAssembly.dll）的相对位置。
2. 双击 ShatteredCaverns.exe。进入主菜单后按非 Esc 键进入洞窟选关。按 A / D 或左右键移动，空格跳跃，S 向下穿过可穿平台，F 进入已解锁关卡，R 返回 0 号门。
3. 关卡中面向相邻区块按 F 预览取放，Q / E 旋转，放置时 R 切换候选，F 确认，X 取消。M 切换全图与跟随镜头。Esc 打开暂停菜单。完整操作见 [README](../README.md)。
4. 助教可使用选关界面左上角的“解锁全部关卡”查看后期内容。此操作会写入本机存档，建议先用独立 Windows 用户检查正常解锁流程。解锁不代表已通关。

存档通过 PlayerPrefs 保存，键名为 ShatteredCaverns.Progress.v1。修改公司名、产品名或稳定关卡 ID 前应验证旧存档兼容性。编辑器中可使用 Tools > Shattered Caverns > Play With Temporary Save 隔离测试。

## 二、从源码构建

| 配置 | 约定 |
| --- | --- |
| 仓库 | https://github.com/qinyuankai/Shattered-Caverns |
| 交付分支 | deploy |
| 编辑器 | [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt) 指定的 Unity 2022.3.62f3c1 |
| 渲染与依赖 | C#、URP 2D，依赖版本见 [manifest.json](../Packages/manifest.json) 与 [packages-lock.json](../Packages/packages-lock.json) |
| 构建目标 | Windows，Intel 64-bit。安装与脚本后端匹配的 Windows 构建支持。 |

从 Git 获取发行目录须安装 Git LFS 并执行 `git lfs install`。克隆完成后在仓库根目录执行 `git lfs pull` 和 `git lfs fsck`。确认 ShatteredCaverns_Data/resources.assets.resS 为 142,000,752 字节。若只有一行版本号及哈希、大小等文本，说明仍是指针文件。使用课程提供的完整发行 ZIP 可跳过此步骤。

1. 运行 git clone --branch deploy --single-branch https://github.com/qinyuankai/Shattered-Caverns.git 并进入目录。记录 git rev-parse HEAD。确认工作区干净，避免混入本地 Unity 自动升级。
2. 用 Unity Hub 添加包含 Assets、Packages、ProjectSettings 的项目根目录。首次导入时等待包恢复和脚本编译。确认 Console 无编译错误。
3. 打开 Assets/Scenes/MainMenu.unity。执行 Tools > Shattered Caverns > Validate Game Flow，保存 Console 输出。此步骤检查配置和流程，另需逐关试玩。
4. 打开 File > Build Settings，选择 PC, Mac & Linux Standalone，目标 Windows，架构 x86_64，必要时执行 Switch Platform。核对 [场景清单](../ProjectSettings/EditorBuildSettings.asset) 共 36 个启用场景，首项为 MainMenu，包含 LevelSelect 及 34 个关卡。不要用当前打开的场景覆盖清单。
5. 正式发行关闭 Development Build、Script Debugging 和 Autoconnect Profiler。选择 Build，输出到空目录 Builds/Windows，文件名 ShatteredCaverns.exe。单独保留调试构建用于性能分析。
6. 对整个运行目录压缩，附上版本号、提交号、操作说明和仓库链接。另机解压后按下节验收，再将发行包与交付报告一起提交至网络学堂。仓库源码不能替代运行包。

## 三、交付验收与排障

| 检查项 | 操作与预期 |
| --- | --- |
| 冷启动 | 在无 Unity 编辑器的 Windows 环境启动，检查菜单、文字、图像和音频 |
| 流程 | 选关、进入引导、重开、通关、返回选关、退出后重新启动，核对存档 |
| 四季及联合关 | 检查正式包的场景切换与资源加载，按 [测试报告](TestReport.md) 留存结果 |
| 缺少 DLL 或数据文件 | 重新完整解压并核对文件名。不要单独移动 EXE |
| 场景打不开 | 核对场景路径、.meta 和 Build Settings，重新构建到空目录 |
| 编辑器包恢复失败 | 检查编辑器版本、包源与网络，保留原有锁文件，避免随意升级依赖 |
| 运行时异常 | 收集复现步骤、构建提交号和 Player.log。当前默认日志目录为 %USERPROFILE%/AppData/LocalLow/DefaultCompany/2D_URP |

## 四、容器化与交付边界

本项目为 Windows 离线单机游戏。团队已向课程方确认，单机游戏适用容器化部署豁免。发行包作为独立附件随交付文档上传，源码与开发过程文档存放在 deploy 分支。
