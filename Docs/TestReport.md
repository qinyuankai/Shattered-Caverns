# 《破碎洞窟》软件测试报告

## 一、范围与记录方式

| 项目 | 记录 |
| --- | --- |
| 自动化检查的游戏源码 | `096e6f1`，Windows，Python 3.13，.NET SDK 9.0.314 |
| 自动化检查日期 | 2026-12-28 |
| 人工测试日期与人员 | 2026-12-28，王罡 |
| Windows 发行包 | `ShatteredCaverns-Delivery-Windows-x64.zip`，Windows x64，111,317,675 字节，269 个文件，ZIP 完整性检查通过 |
| 发行包 SHA-256 | `6d03d4b7866df1eec740bfd6ef3ad4b318c29f1105c759e7b9b3aa2996c58dad` |
| 通关证据 | 全关卡通关录像 ShatteredCaverns-FullPlaythrough.mp4，时长约 21 分 54 秒，作为独立验收附件归档 |

人工功能结果由王罡确认。关卡验收统一以完成解谜、抵达出口并触发通关为判据。录像按季节定位，便于查阅代表性过程。自动化结果和人工通关结果各用其对应记录。

## 二、功能测试

| 编号 | 模块 | 操作 | 预期结果 | 人工结果 |
| --- | --- | --- | --- | --- |
| F01 | 主菜单 | 启动并进入选关，返回菜单 | 界面正常切换 | 通过 |
| F02 | 角色控制 | 移动、跳跃并落在平台上 | 输入生效，正确落地 | 通过 |
| F03 | 区块系统 | 拿起邻块、旋转、放置，另试取消操作 | 确认后布局更新，取消后恢复 | 通过 |
| F04 | 春季机制 | 改变区块遮雨条件，观察花苞与藤蔓 | 植物根据降雨状态变化 | 通过 |
| F05 | 夏季机制 | 在复位关掉空，触碰混乱蘑菇后放置区块 | 按关卡规则复位，方向和镜像符合当前状态 | 通过 |
| F06 | 秋季机制 | 触发树洞、拉杆及石门，比较出口受阻前后落点 | 传送生效，受阻时落点向上移，石门按规则移动 | 通过 |
| F07 | 冬季机制 | 阴影中冻结，旋转区块，再引入直射光或反射光 | 角色随区块改变位置，见光后解冻 | 通过 |
| F08 | 镜头系统 | 切换全图和跟随视角，跨区块移动 | 视角随当前模式更新 | 通过 |
| F09 | 音频系统 | 进入关卡并触发移动或机关 | 播放背景音乐和对应音效 | 通过 |
| F10 | 存档 | 通关、退出并重新启动 | 解锁与通关状态保留 | 通过 |
| F11 | 暂停与重开 | 操作区块时暂停并恢复，随后重开 | 暂停状态和关卡布局按规则恢复 | 通过 |
| F12 | 剧情 | 首次进入和重复进入，完成全部关卡 | 对白及结局按条件触发 | 通过 |

王罡确认上述 12 项均通过。

## 三、关卡完整性

| 范围 | 配置数量 | 人工通关结果 | 录像片段（约） |
| --- | ---: | ---: | --- |
| 引导 | 1 | 1 / 1 | 00:05–00:22，00:22 显示通关界面 |
| 春 | 6 | 6 / 6 | 00:24–03:59，03:59 显示春季末关通关界面 |
| 夏 | 6 | 6 / 6 | 04:00–07:30，07:28 显示夏季末关通关界面 |
| 秋 | 9 | 9 / 9 | 07:31–16:10，16:10 显示秋季末关通关界面 |
| 冬 | 11 | 11 / 11 | 16:11–20:03，20:03 显示冬季末关通关界面 |
| 尾声（冬秋联合） | 1 | 1 / 1 | 20:05–21:53，21:51 可见拼成标题的全图 |
| **合计** | **34** | **34 / 34** | 王罡确认完成全关卡验收 |

团队早期试玩反馈认为秋冬两季大部分关卡有一条预期解法。本次记录的是已走通的路线，尚无逐关穷举解法的统计。

## 四、兼容性

| 系统版本 | 硬件 | 显示设置 | 测试场景 | 结果 |
| --- | --- | --- | --- | --- |
| Windows 11，版本 26H2，系统内部版本 26300 | Intel Core i9-14900HX，NVIDIA GeForce RTX 4060 Laptop GPU，约 32 GB 内存 | 2560 × 1440，约 240 Hz，全屏 | 从发行 ZIP 解压并启动，进入选关和冬 2 | 主菜单、选关和关卡画面正常显示，冬 2 的光照、雪效与 HUD 可见 |
| 同一台 Windows 11 设备 | NVIDIA GeForce RTX 4060 Laptop GPU（索引 `0`） | 1366 × 768，窗口模式 | 从同一发行 ZIP 解压后，用命令行启动 | Direct3D 11 初始化成功，窗口尺寸符合设定，窗口可见且响应正常 |
| 同一台 Windows 11 设备 | Intel UHD Graphics 核显（索引 `1`） | 1280 × 800，窗口模式 | 从同一发行 ZIP 解压后，用命令行启动 | Direct3D 11 初始化成功，窗口尺寸符合设定，窗口可见且响应正常 |

## 五、性能测试

2026-12-28 使用上述设备，从同一发行 ZIP 解压运行 `ShatteredCaverns.exe`，通过 Direct3D 11 渲染。由 AI 协助运行 [PresentMon 2.6.1](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1)，按游戏进程 ID 捕获，每个场景采样一次，采集时间均设为 30 秒。进入目标画面并稳定后采集，冬 2 全图保留光照和雪效，角色静止。

取主交换链中有效的 `MsBetweenDisplayChange`（毫秒）作为显示帧间隔。平均 FPS 等于 1000 除以平均帧间隔，P95 采用最近秩法。60 FPS 对应约 16.67 ms，作为本次读数的比较参考。

| 场景 | 有效样本 | 平均 FPS | P95 帧时间 | 最大帧时间 | 原始数据 |
| --- | ---: | ---: | ---: | ---: | --- |
| 主菜单待机 | 7,077 | 236.00 | 4.251 ms | 9.011 ms | [MainMenu.csv](TestEvidence/MainMenu.csv) |
| 冬 2 全图待机，含光照和雪效 | 7,195 | 239.96 | 4.241 ms | 12.452 ms | [Winter2Overview.csv](TestEvidence/Winter2Overview.csv) |

两组样本的帧时间均低于 16.67 ms。冬 2 的最大帧时间比其 P95 高约 8.21 ms，出现过个别较慢帧。结果适用于上述设备和稳定画面，关卡加载、连续区块操作和其他硬件尚未做性能采样。

## 六、单元测试与覆盖率

本地执行以下三组独立自动化测试，共 45 项通过，失败 0 项。人工验收与发行包性能结果见第二至第五节。

| 测试集 | 范围 | 通过 / 总数 |
| --- | --- | ---: |
| [游戏逻辑](../Tests/Logic/GameLogicTests.cs) | 反射方向及可逆性 10 项，关卡查找、顺序与背景分配 12 项，存档修复与音量边界 7 项 | 29/29 |
| [关卡配置](../Tests/test_scenes.py) | ID 唯一性、34 关顺序、构建场景集合、36 个场景文件和 GUID | 4/4 |
| [开发工具](../automation/tests/test_scheduler.py) | 调度、依赖、预算、进度解析等 | 12/12 |

NUnit 直接编译链接下列三份游戏源码，使用 [引擎替身](../Tests/Logic/EngineDoubles.cs) 提供向量、旋转、序列化入口与内存存档。测试实际执行镜面反射、进度清理和关卡选择逻辑。Unity 物理、真实 Transform、磁盘存档、资源渲染及编辑器条件编译分支不在本组验证范围内。

| 受测源码 | 命中行 / 可执行行 | 行覆盖率 |
| --- | ---: | ---: |
| [WinterMirror.cs](../Assets/Scripts/Items/WinterMirror.cs) | 6/6 | 100.00% |
| [GameSaveStore.cs](../Assets/Scripts/Levels/GameSaveStore.cs) | 105/108 | 97.22% |
| [GameConfiguration.cs](../Assets/Scripts/Levels/GameConfiguration.cs) | 71/98 | 72.45% |
| 三份文件合计 | 182/212 | 85.85% |

Coverlet 分支覆盖率为 90/94（95.74%）。未覆盖部分主要包括配置资源访问、剧情数据初始化和损坏存档的异常处理。

## 七、自动化配置与复现

[GitHub Actions](../.github/workflows/delivery.yml) 配置为向 main 或 deploy 推送、以这两个分支为目标发起 PR 或手动触发。远端执行结果以 Actions 记录为准。成功运行后可下载 logic-results 中的 TRX 和 Cobertura XML。

在仓库根目录使用 Python 3.13 与 .NET 9 SDK。每次使用空的结果目录。以下命令适用于 PowerShell。

~~~powershell
python -m pip install -r automation/requirements.txt tzdata
python -m unittest discover -s Tests -v
python -m unittest discover -s automation/tests -v
dotnet test Tests/Logic/Logic.csproj --settings Tests/logic.runsettings --collect:"XPlat Code Coverage" --results-directory TestResults --logger trx
python Tests/coverage_summary.py TestResults
~~~

Unity 内另行执行 Tools > Shattered Caverns > Validate Game Flow。保留 Console 的实际输出。最终按 [部署说明](Deployment.md) 验收 Windows 包。

### 合并后复核 · 2026-12-31

在 Windows 的 deploy 集成版本 aba7e2c 上复跑上述三组检查，4 + 12 + 29 项全部通过，行与分支覆盖率同第六节。重新读取两份原始 CSV，平均 FPS 和 P95 与第五节一致。本次未重新采集硬件数据，人工记录仍以 12 月 28 日为准。

## 八、问题与回归

2026-12-28 的 Windows x64 交付包人工验收中，12 项功能用例全部通过。
