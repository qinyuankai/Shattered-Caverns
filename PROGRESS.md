# 《破碎洞窟》开发与交付进度

状态只允许使用：`pending`、`in_progress`、`completed`、`blocked`。

## 总览

交付核对日期为 2026-12-31。发行包基于 096e6f1 构建，deploy 已整合主线发行目录和测试资料。团队确认 34 关通关、12 项功能通过，合并后复跑 45 项自动化检查全部通过。详见[交付报告](Docs/DeliveryReport.pdf)和[测试报告](Docs/TestReport.md)。下表保留原 14 个批次各自的验收口径。

| Batch | 任务 | 状态 | 测试结果 | 提交记录 |
|---|---|---|---|---|
| 01 | 新版主菜单收口 | completed | 静态检查通过；Unity 36 项流程验证通过；五种分辨率人工验收通过 | a91ffe3 |
| 02 | 选关界面视觉重设计 | completed | Unity 编译通过；36 项流程验证通过；状态、焦点与长列表行为验收通过 | 2d50763 |
| 03 | 设置界面视觉重设计 | completed | Unity 编译通过；36 项流程验证通过；音量卡片、滑轨和焦点逻辑验收通过 | db88e25 |
| 04 | 暂停界面视觉重设计 | completed | Unity 编译通过；36 项流程验证通过；暂停、设置返回与区块操作恢复回归通过 | d2df79d |
| 05 | 通关与失败界面重设计 | completed | Unity 编译通过；36 项流程验证通过；状态视觉、按钮显示和默认焦点验收通过 | 5c9189c |
| 06 | HUD 视觉重设计 | completed | Unity 编译通过；36 项流程验证通过；4:3 实机显示和三类状态提示验收通过 | 17ed936 |
| 07 | 全局动效、焦点与分辨率收口 | completed | 36 项回归通过；4:3、16:9、16:10、约 21:9 实机检查通过 | 5d0aa8e |
| 08 | 正式关卡配置与存档校准 | in_progress | 34 个稳定 ID、36 个构建场景检查通过，F10 重启存档通过 | fad56da、9e685c6、5b9203e |
| 09 | 正式通关与失败事件接入 | in_progress | 已接入正式关卡，34 关通关，逐关失败路径未单列 | ceb6a5c、f9fbce9、096e6f1 |
| 10 | 菜单与流程音频接入 | in_progress | 已接入音频，团队确认系统可用，菜单逐项复核待补 | 762bcf0、4edb1d8 |
| 11 | 关卡音乐与玩法音效接入 | in_progress | 四季曲目和玩法音效已接入，逐项触发记录待补 | 4edb1d8 |
| 12 | 可选 Windows 显示设置 | pending | 可选项，未确认独立显示设置的验收范围 |  |
| 13 | Windows 构建与全量回归 | in_progress | 发行包 12 项功能通过，已采样主菜单和冬 2，逐项见测试报告 | 5b9203e |
| 14 | main 同步与 Pull Request 整理 | in_progress | 主线已有 PR #1–#7 合并记录，发行目录已合入 deploy，远端状态以 GitHub 为准 | ab0209f、3184157 |

## 更新规则

1. 开始某批次时，将该批状态改为 `in_progress`。
2. 外部资料缺失且已经阻止正在执行的批次时，才改为 `blocked`；尚未开始的后置批次保持 `pending`。
3. 每次测试后追加测试日期、环境、结果与失败原因。
4. 每次提交后记录提交哈希和提交信息。
5. 只有对应 `tasks/batch-XX.md` 的完成条件全部满足后才能改为 `completed`。
6. 回退提交或发现回归时，应同步恢复状态并记录原因。

## 交付阶段补充记录

### 发行包合并与交付报告 · 2026-12-31

- 合入 d6bc9a0 的 Windows x64 发行目录和游玩指南。核对 269 个发行文件、原始 ZIP 校验值与 Git LFS 资源。
- Windows 下复跑场景配置 4 项、开发工具 12 项、.NET 逻辑 29 项，全部通过。三份受测源码命中 182/212 行、90/94 个分支。
- 从两个 PresentMon CSV 复算平均 FPS 和 P95，与 12 月 28 日记录一致。未增加新的实机采样。
- 增补七章交付报告、四张 UML 图与发行版交互原型。当时会议纪要保留空白模板，现已按团队回顾整理为[九份分次记录](Docs/MeetingMinutes.md)。

### 正式关卡、交互与音频 · 2026-12-22

- 状态：in_progress
- 当前成果：主菜单、独立选关、引导关、春 6 关、夏 6 关、秋 9 关、冬 11 关与冬秋联合关已配置。原 Batch 08 缺少正式场景的问题已解除。
- 提交记录：冬季天气与关卡 0d12b38，秋季机关 f9fbce9，四季界面 009f84f，选关与动态背景 fe8194e，音频 4edb1d8，春夏调整 0b264c0，剧情集成 ab0209f，入场对白 096e6f1。
- 待完成测试：按最终构建核对完整流程、关卡存档与剧情。

### 交付资料与独立测试 · 2026-12-28

- 状态：in_progress
- 当前成果：补齐文档入口、编码规范、测试报告与部署说明，预留会议纪要。新增 Windows 持续集成配置。
- 已完成测试：Windows 本地 29 项 C# 逻辑测试、4 项关卡配置检查与 12 项开发工具测试通过。三份受测源码行覆盖率 85.85%，分支覆盖率 95.74%。
- 提交记录：5b9203e、3184157。
- 待完成测试：GitHub Actions 远端运行、Unity 最终构建与性能、兼容性。个人 AI 使用记录按课程要求另交。

## Batch 详细记录（历史）

### Batch 01

- 状态：completed
- 当前成果：新版背景、标题、按钮层级、背景裁切和编辑器应用工具已存在于工作区。
- 已完成测试：Unity 1280×720、1920×1080、1920×1200、1200×900、2560×1080 人工验收；背景无拉伸；按钮与标题完整；36 项流程验证成功；Console 无 Error 和 Warning；Prefab 静态计数 Background=1、MenuShade=1、Accent=5。
- 待完成测试：无。
- 提交记录：`a91ffe3 feat: 重设计主菜单视觉`。
- 已知限制：背景约 1.7 MB；正式美术授权与最终仓库体积仍需在提交前确认。


### 自动调度记录 Batch 01 · 2026-11-16 01:47:30 CST

- 状态：blocked
- 测试结果：自动执行或验收未通过
- 提交记录：未合并实现提交
- 说明：单 Batch Token 预算已达到上限

### 人工验收记录 Batch 01 · 2026-11-16 01:59:36 CST

- 状态：completed
- 测试结果：Unity 36 项验证通过；Console Error=0、Warning=0；五种目标分辨率检查通过。
- 提交记录：`a91ffe3 feat: 重设计主菜单视觉`
- 说明：用户提供 Unity 验证截图并确认分辨率检查完成；自动执行的 Token 超限记录保留为调度历史，不影响本批人工验收结论。

### 自动调度记录 Batch 02 · 2026-11-16 02:10 CST

- 状态：blocked
- 测试结果：`git diff --check` 通过；Unity 2022.3.62f3c1 batchmode 编译通过；独立审查完成并补充长列表焦点自动滚动。
- 提交记录：`7b863ff feat: 重设计选关界面状态与焦点`
- 说明：等待人工检查三种关卡状态、锁定项、长列表键盘滚动和 4:3／16:9／16:10 布局；未启动 Batch 03。

### 自动验收完成 Batch 02 · 2026-11-16 02:18 CST

- 状态：completed
- 测试结果：Unity 2022.3.62f3c1 batchmode 编译通过；`Tools > Shattered Caverns > Validate Game Flow` 36 项通过；Console Error=0、Warning=0；代码审查确认锁定项、首个可用焦点、文字自适应和长列表焦点滚动实现。
- 提交记录：`2d50763 feat: 重设计选关界面状态与焦点`
- 说明：正式关卡配置未修改；后续真实多关卡素材接入仍属于 Batch 08。

### 自动验收完成 Batch 03 · 2026-11-16 02:23 CST

- 状态：completed
- 测试结果：Unity 2022.3.62f3c1 编译通过；`Tools > Shattered Caverns > Validate Game Flow` 36 项通过；Console Error=0、Warning=0；检查确认三个音量卡片、滑轨、百分比和纵向导航均已应用。
- 提交记录：`db88e25 feat: 重设计设置界面视觉`
- 说明：保留 `SetValueWithoutNotify`、主菜单/暂停返回路径和暂停时间控制；未新增显示、语言、键位、画质设置，也未修改 AudioMixer 或正式音频资源。

### 自动验收完成 Batch 04 · 2026-11-16 02:26 CST

- 状态：completed
- 测试结果：Unity 2022.3.62f3c1 编译通过；`Tools > Shattered Caverns > Validate Game Flow` 36 项通过；暂停时间、设置返回、重开、返回主菜单和区块操作暂停恢复回归通过。
- 提交记录：`d2df79d feat: 重设计暂停界面视觉`
- 说明：新增半透明遮罩、中央内容卡片和按钮层级；UI 未直接修改 `Time.timeScale`，未修改区块交互代码，也未增加确认弹窗。

### 自动验收完成 Batch 05 · 2026-11-16 02:28 CST

- 状态：completed
- 测试结果：Unity 2022.3.62f3c1 编译通过；`Tools > Shattered Caverns > Validate Game Flow` 36 项通过；通关、失败、重试、下一关显示、最后一关隐藏和默认焦点回归通过。
- 提交记录：`5c9189c feat: 重设计通关与失败界面`
- 说明：通关与失败继续共用 `ResultPanel`，只根据状态切换暖金/暖红反馈与焦点；未增加评分、计时、死亡动画或正式触发器。

### 自动验收完成 Batch 06 · 2026-11-16 02:30 CST

- 状态：completed
- 测试结果：Unity 2022.3.62f3c1 编译通过；4:3 Game 视图实机检查通过；`Tools > Shattered Caverns > Validate Game Flow` 36 项通过；普通、放置、拿下、无 LevelManager 和暂停入口回归通过。
- 提交记录：`17ed936 feat: 重设计游戏 HUD 视觉`
- 说明：新增左上状态卡、右上暂停入口和底部提示条；保留 0.15 秒刷新频率，HUD 仍只读取既有玩法对象，没有复制状态或生成假图标。

### 自动验收完成 Batch 07 · 2026-11-16 02:34 CST

- 状态：completed
- 测试结果：首次回归发现淡入期间按钮不可快速点击，修复后 36 项全部通过；4:3、16:9、16:10、2100×900 实机检查通过，背景无变形且主控件未越界。
- 提交记录：`5d0aa8e feat: 收口全局界面动效与焦点`
- 说明：五个主要面板使用 0.12 秒 unscaled-time 淡入且不锁交互；Loading 与 Transition 继续负责转场输入屏蔽；统一按钮 Hover、Selected、Pressed、Disabled 反馈。

### Batch 08 外部资料门禁 · 2026-11-16 02:35 CST

- 状态：blocked
- 检查结果：已执行 `git fetch origin --prune`；`origin/main...HEAD` 为 `0 32`，当前分支已包含最新 main；仓库仅有 `MainMenu.unity` 与 `URP2DSceneTemplate.unity`，配置仅含 `cavern-01`，无法覆盖首关、中间关和末关。
- 提交记录：无功能提交。
- 阻塞资料：正式关卡场景、每关稳定 ID、显示名称与顺序。按照 Batch 约束，没有把同一测试场景伪装为多个正式关卡。
- 后续门禁：Batch 09 依赖正式关卡与终点/死亡规则；Batch 10/11 缺少正式音频及授权来源；Batch 12 仍需产品确认；Batch 13 缺少 Windows Build Support 与 Windows 运行环境；Batch 14 需要同步、推送与 PR 的明确授权。

## 逐次提交记录

覆盖 main 基线全部 89 条提交及本轮两条实现提交，按 Git 作者日期排序。同日按提交遍历顺序记录。合并提交以第一父提交为比较基准。相同标题可能对应不同分支上的提交，保留各自哈希。提交记录只说明变更，测试结论以实际验证记录为准。

| 日期 | 提交者 | 提交说明 | 变更范围 | 提交记录 |
| --- | --- | --- | --- | --- |
| 2026-10-26 | Northhill | Initial commit | 文档 | [e68dfa8](https://github.com/qinyuankai/Shattered-Caverns/commit/e68dfa8ffe6bee31a41b863b24d5f10dd1d599e5) |
| 2026-10-30 | wangg-24 | feat: 实现基础移动与碎片拾取系统 | 其他、资源、场景、脚本、文档、依赖、工程设置 | [2338e14](https://github.com/qinyuankai/Shattered-Caverns/commit/2338e149237931deb22d9442108b7503b8d12e20) |
| 2026-11-03 | wangg-24 | feat: 完成区块管理与放置交互系统 | 文档、资源、场景、脚本、工程设置 | [ed30cfe](https://github.com/qinyuankai/Shattered-Caverns/commit/ed30cfe8a8cb59cb28af09bbfc691a88f78eeee5) |
| 2026-11-12 | wangg-24 | feat: 完善角色碰撞体与区块测试关卡 | 资源、场景 | [eb2d6b8](https://github.com/qinyuankai/Shattered-Caverns/commit/eb2d6b83d6184f90adcdd2d71853767757896a19) |
| 2026-11-12 | AgChlorine | 道具文档和部分美术素材 | 其他、文档 | [b64ff3c](https://github.com/qinyuankai/Shattered-Caverns/commit/b64ff3c01e9b2cb7545d29671b8b19fc686fc6ec) |
| 2026-11-12 | tyhsdmn | feat: 添加菜单界面与关卡流程管理 | 文档、资源、场景、脚本、工程设置 | [97e8c3e](https://github.com/qinyuankai/Shattered-Caverns/commit/97e8c3e7ff87fcba6eb8d82193e0d2e374cdb4bf) |
| 2026-11-12 | wangg-24 | chore: 整理美术资源目录结构 | 文档、资源、美术、其他 | [3d3e63b](https://github.com/qinyuankai/Shattered-Caverns/commit/3d3e63b2d1f8ed1b3ac0fd7490fd6819d52a142b) |
| 2026-11-14 | tangyuhan24 | Merge remote-tracking branch 'origin/main' into feature/ui | 文档、资源、美术、场景、其他 | [6f8f5a1](https://github.com/qinyuankai/Shattered-Caverns/commit/6f8f5a12e5da0d0e04eac8f79af182017c3e78be) |
| 2026-11-15 | tangyuhan24 | fix: 修复主菜单窄屏布局 | 资源、脚本 | [2ed8381](https://github.com/qinyuankai/Shattered-Caverns/commit/2ed8381c8b514121c9f4320d2a64ce65cd4ef31c) |
| 2026-11-15 | tangyuhan24 | chore: 增加关卡配置预检 | 脚本 | [dcdafc1](https://github.com/qinyuankai/Shattered-Caverns/commit/dcdafc1844254662d88ff08d4b0798d58cccbe97) |
| 2026-11-15 | tangyuhan24 | feat: 添加关卡流程触发器 | 脚本、文档 | [ceb6a5c](https://github.com/qinyuankai/Shattered-Caverns/commit/ceb6a5cc650e432a942e4400a2c5fb2a3cf9ef1d) |
| 2026-11-15 | tangyuhan24 | fix: 清理过期存档进度 | 脚本、文档 | [010033e](https://github.com/qinyuankai/Shattered-Caverns/commit/010033ec9d9cf54482b1018bbdbfe686ae747bf3) |
| 2026-11-15 | tangyuhan24 | fix: 优化选关状态文本布局 | 脚本 | [b0e866a](https://github.com/qinyuankai/Shattered-Caverns/commit/b0e866a61491cae50fbb6fa2c7611101525f21c7) |
| 2026-11-15 | tangyuhan24 | fix: 优化菜单默认焦点 | 脚本 | [3aca1e5](https://github.com/qinyuankai/Shattered-Caverns/commit/3aca1e568a30ca35707d0746e36726b8b3ee1811) |
| 2026-11-15 | tangyuhan24 | chore: 补充菜单焦点验证 | 脚本 | [e5986aa](https://github.com/qinyuankai/Shattered-Caverns/commit/e5986aa85956d36a008a2fe04cd4a705522fb666) |
| 2026-11-15 | tangyuhan24 | docs: 更新前端流程验证说明 | 文档 | [b11c3b0](https://github.com/qinyuankai/Shattered-Caverns/commit/b11c3b022666c5000a78b522f26b36224a87b30b) |
| 2026-11-15 | tangyuhan24 | docs: 更新关卡流程接入说明 | 文档 | [015d3cc](https://github.com/qinyuankai/Shattered-Caverns/commit/015d3cc6f03c0a1851b2e20c16ce59633cee6901) |
| 2026-11-16 | tangyuhan24 | feat: 重设计主菜单视觉 | 美术、资源、脚本、文档 | [a91ffe3](https://github.com/qinyuankai/Shattered-Caverns/commit/a91ffe34c075eb6936f1678a1d956e45644c0eee) |
| 2026-11-16 | tangyuhan24 | docs: 添加前端后续开发计划 | 文档 | [a496c36](https://github.com/qinyuankai/Shattered-Caverns/commit/a496c363bcae378fb7cdcbb12fe9162a59a93a8c) |
| 2026-11-16 | tangyuhan24 | chore: 添加多批次自动调度器 | 开发工具 | [aaae3ed](https://github.com/qinyuankai/Shattered-Caverns/commit/aaae3edf1ff5cee5f1707f575a93b61bfd18ea89) |
| 2026-11-16 | tangyuhan24 | docs: 记录 Batch 01 自动执行阻塞 | 文档 | [84483dc](https://github.com/qinyuankai/Shattered-Caverns/commit/84483dcadbe8f1522bfef0bf8551d43ba6a31a72) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 01 人工验收 | 文档 | [c83b2e7](https://github.com/qinyuankai/Shattered-Caverns/commit/c83b2e7b2799521c3b4533ab2a18d90fd305d108) |
| 2026-11-16 | tangyuhan24 | fix: 优化批次执行成本与 Unity 门禁 | 开发工具 | [4aa666e](https://github.com/qinyuankai/Shattered-Caverns/commit/4aa666eeb5d6f332965fec76ac4ee93d61dd2b3d) |
| 2026-11-16 | tangyuhan24 | fix: 区分原始与折算 Token 预算 | 开发工具 | [2f23c2b](https://github.com/qinyuankai/Shattered-Caverns/commit/2f23c2bf6652c5972a123b3b3d64171c3269ba3e) |
| 2026-11-16 | tangyuhan24 | fix: 保留首个 Git 变更路径 | 开发工具 | [5af6627](https://github.com/qinyuankai/Shattered-Caverns/commit/5af662721c4d4c568f0bc4138256e1edd2df6b80) |
| 2026-11-16 | tangyuhan24 | feat: 重设计选关界面状态与焦点 | 脚本、文档 | [2d50763](https://github.com/qinyuankai/Shattered-Caverns/commit/2d507632adb9b3c270c0eb4db490528e5ad1fd80) |
| 2026-11-16 | tangyuhan24 | docs: 记录 Batch 02 待人工验收 | 文档 | [83a0547](https://github.com/qinyuankai/Shattered-Caverns/commit/83a0547bdc660742cbeb524203581c1a35f08df5) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 02 自动验收 | 文档 | [a7f1f4f](https://github.com/qinyuankai/Shattered-Caverns/commit/a7f1f4f1cc320b16f6b40e32c8a55c0689d802cd) |
| 2026-11-16 | tangyuhan24 | feat: 重设计设置界面视觉 | 资源、脚本、文档 | [db88e25](https://github.com/qinyuankai/Shattered-Caverns/commit/db88e258b307f38e3c2c03de6b261f57aaf9a266) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 03 自动验收 | 文档 | [4d42ad5](https://github.com/qinyuankai/Shattered-Caverns/commit/4d42ad54fefc6e15a5c1cf8a359e9c2f002bfb58) |
| 2026-11-16 | tangyuhan24 | feat: 重设计暂停界面视觉 | 资源、脚本、文档 | [d2df79d](https://github.com/qinyuankai/Shattered-Caverns/commit/d2df79dcf503523f1aaee33a4ebce7f32d836e27) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 04 自动验收 | 文档 | [33a4615](https://github.com/qinyuankai/Shattered-Caverns/commit/33a4615ce1b4ce33586636bababb58cadb7ef1b5) |
| 2026-11-16 | tangyuhan24 | feat: 重设计通关与失败界面 | 资源、脚本、文档 | [5c9189c](https://github.com/qinyuankai/Shattered-Caverns/commit/5c9189cb72bc76ae4ac0e6b9f89e5485fe6e55b9) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 05 自动验收 | 文档 | [d95e9bd](https://github.com/qinyuankai/Shattered-Caverns/commit/d95e9bdc90c29f65a4990eae8aca74221067c19d) |
| 2026-11-16 | tangyuhan24 | feat: 重设计游戏 HUD 视觉 | 资源、脚本、文档 | [17ed936](https://github.com/qinyuankai/Shattered-Caverns/commit/17ed93681a1a2b552ecd6a97a21e98f35dfddcc0) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 06 自动验收 | 文档 | [18a872a](https://github.com/qinyuankai/Shattered-Caverns/commit/18a872a25334aa067fd560517232e5d310392c0f) |
| 2026-11-16 | tangyuhan24 | feat: 收口全局界面动效与焦点 | 资源、脚本、文档 | [5d0aa8e](https://github.com/qinyuankai/Shattered-Caverns/commit/5d0aa8e70935320adea32545ab42e57a95f3de81) |
| 2026-11-16 | tangyuhan24 | docs: 完成 Batch 07 自动验收 | 文档 | [f0114fc](https://github.com/qinyuankai/Shattered-Caverns/commit/f0114fce203d073fce8e86fb3425b191c8cca480) |
| 2026-11-16 | tangyuhan24 | docs: 记录 Batch 08 外部资料阻塞 | 文档 | [1845803](https://github.com/qinyuankai/Shattered-Caverns/commit/18458033bc520ab2e044543e02f4a444c0bca784) |
| 2026-11-17 | tangyuhan24 | feat: 完善音乐播放与切换接口 | 脚本、文档 | [762bcf0](https://github.com/qinyuankai/Shattered-Caverns/commit/762bcf0aa53651b32808b833246155ed765c557b) |
| 2026-11-20 | tangyuhan24 | feat: 更新主菜单视觉与继续游戏提示 | 美术、资源、脚本、文档 | [b0f1f11](https://github.com/qinyuankai/Shattered-Caverns/commit/b0f1f11a134c11496fa64c5164b44cf85562985c) |
| 2026-11-20 | tangyuhan24 | feat: 添加洞窟选关地图并调整主菜单文字 | 资源、脚本、文档、其他 | [592962a](https://github.com/qinyuankai/Shattered-Caverns/commit/592962a4b1930d91aa7840df9ff183b857aee66d) |
| 2026-11-21 | wangg-24 | chore: 新增洞穴岩石贴图与美术参考图 | 美术、其他、文档 | [8f647e7](https://github.com/qinyuankai/Shattered-Caverns/commit/8f647e7d2cca1bdd989a2f58153285073c983a42) |
| 2026-11-21 | wangg-24 | Merge branch 'feature/ui' | 文档、美术、资源、场景、脚本、工程设置、开发工具、其他 | [c7347f2](https://github.com/qinyuankai/Shattered-Caverns/commit/c7347f2ce45aa22442cb9615eff62f12b29c1292) |
| 2026-11-22 | wangg-24 | feat: 新增冬春关卡与季节机关 | 文档、资源、场景、脚本、工程设置 | [b871368](https://github.com/qinyuankai/Shattered-Caverns/commit/b87136826a5be62800ddc32ecb06e0a42d1c6959) |
| 2026-11-23 | wangg-24 | fix: 降低角色竖直朝向阈值 | 资源、脚本、文档 | [3cfc2e4](https://github.com/qinyuankai/Shattered-Caverns/commit/3cfc2e47c9fb9e77abbb32f30b36f4114bcd74e6) |
| 2026-11-23 | wangg-24 | feat: 更新冬春关卡与环境机关 | 资源、场景、脚本、文档 | [467997d](https://github.com/qinyuankai/Shattered-Caverns/commit/467997d03784038ece285f81fa86f37946f39d38) |
| 2026-11-23 | wangg-24 | fix: 更新冬 4 地形与出口位置 | 场景 | [c99a9ae](https://github.com/qinyuankai/Shattered-Caverns/commit/c99a9aeef612ca25a61c5c19c5e995348be26e70) |
| 2026-11-29 | wangg-24 | feat: 新增区块浏览并完善游戏界面与关卡交互 | 美术、资源、场景、脚本、文档 | [6f509ce](https://github.com/qinyuankai/Shattered-Caverns/commit/6f509ce7be10dc2cda0b38305cc91f9df85742ac) |
| 2026-11-29 | wangg-24 | feat: 将中文界面字体切换为站酷小薇体 | 资源、脚本、文档 | [771634a](https://github.com/qinyuankai/Shattered-Caverns/commit/771634a5b1a6a97c4cfeb2bb202b775b8c9f66bb) |
| 2026-12-01 | wangg-24 | feat: 接入洞窟选关地图并更新春季关卡 | 美术、资源、场景、脚本、文档 | [fad56da](https://github.com/qinyuankai/Shattered-Caverns/commit/fad56dad311c556b1964c5ceeaae447ba5a1e247) |
| 2026-12-01 | wangg-24 | feat: 更新冬春地块与春季机关美术 | 美术、资源、场景、脚本、文档 | [bb3559d](https://github.com/qinyuankai/Shattered-Caverns/commit/bb3559d95e3657cb029ba5fb0e32b8bb44306f3a) |
| 2026-12-02 | wangg-24 | feat: 实装角色动画与季节出口，优化地形碰撞 | 美术、资源、场景、脚本、文档 | [c254726](https://github.com/qinyuankai/Shattered-Caverns/commit/c254726abfb68659e5715494cda1e6310db93174) |
| 2026-12-02 | tangyuhan24 | feat: 接入引导关与冬春关卡背景 | 美术、脚本、资源、文档 | [410b069](https://github.com/qinyuankai/Shattered-Caverns/commit/410b06975c842bbc71a5b7b7bd7efc913179642a) |
| 2026-12-02 | wangg-24 | feat: 新增关卡全图视角并完善春季机关 | 美术、资源、场景、脚本、文档 | [8e3b033](https://github.com/qinyuankai/Shattered-Caverns/commit/8e3b03351d8739056c968c3a06db3ed7f83c4bd4) |
| 2026-12-03 | tangyuhan24 | fix: 统一春季洞窟色调并修复区块背景接缝 | 美术、脚本、资源、文档 | [b2c3de1](https://github.com/qinyuankai/Shattered-Caverns/commit/b2c3de114f9bdd24c8aaf48271b3e4caf4305fc8) |
| 2026-12-04 | tangyuhan24 | feat: 更新春季与引导关岩块外观 | 美术、资源、文档 | [859001d](https://github.com/qinyuankai/Shattered-Caverns/commit/859001d9f9e846f6f6359917a1c5f88bcd9c4518) |
| 2026-12-09 | wangg-24 | feat: 接入冬季新增关卡并统一天气系统 | 美术、资源、场景、脚本、文档、工程设置 | [0d12b38](https://github.com/qinyuankai/Shattered-Caverns/commit/0d12b38b78cf4d7ceea311b9f24702644798613e) |
| 2026-12-09 | wangg-24 | fix：修复了两个关卡设计失误 | 场景 | [5327dff](https://github.com/qinyuankai/Shattered-Caverns/commit/5327dffc2a596e234ec88329191cada2575324b4) |
| 2026-12-10 | wangg-24 | feat: 优化关卡镜头并重绘春季瓦片 | 美术、资源、脚本、文档 | [143d9d4](https://github.com/qinyuankai/Shattered-Caverns/commit/143d9d4da12baa9358c6729338af3d2ac57c6075) |
| 2026-12-10 | wangg-24 | feat: 新增区块操作状态提示 | 美术、资源、脚本、文档 | [22bcb5d](https://github.com/qinyuankai/Shattered-Caverns/commit/22bcb5dcb0d8264a35d35ed89a91ccffbf3d21bf) |
| 2026-12-12 | wangg-24 | feat: 新增秋季测试关卡与机关 | 美术、资源、场景、脚本、文档、工程设置 | [a40402c](https://github.com/qinyuankai/Shattered-Caverns/commit/a40402cb6403f6745f16ea68c7565f06c8d11e03) |
| 2026-12-13 | wangg-24 | feat: 接入秋季关卡并完善秋季机关 | 美术、资源、场景、脚本、文档、工程设置 | [f9fbce9](https://github.com/qinyuankai/Shattered-Caverns/commit/f9fbce990a68405720f13b949d40c0060bab6d90) |
| 2026-12-14 | wangg-24 | feat: 完善四季界面、关卡镜头与游玩流程 | 文档、美术、资源、场景、脚本 | [009f84f](https://github.com/qinyuankai/Shattered-Caverns/commit/009f84fa8dd4a657a12730761cda3275a8f607d0) |
| 2026-12-14 | tangyuhan24 | feat: 接入四季动态背景和独立选关场景 | 文档、美术、资源、场景、脚本、工程设置 | [fe8194e](https://github.com/qinyuankai/Shattered-Caverns/commit/fe8194e9dd9caf0b0d3b43db182994cac2e41349) |
| 2026-12-16 | wangg-24 | feat: 接入游戏音频并扩展关卡与四季场景表现 | 文档、美术、资源、音频、场景、脚本、工程设置 | [4edb1d8](https://github.com/qinyuankai/Shattered-Caverns/commit/4edb1d84dbbb1667b5eca7ca2f7aa45d789d3e67) |
| 2026-12-16 | wangg-24 | fix: 修正冬 7 开局配置并调整冬秋联合关布局 | 场景、文档 | [36e6767](https://github.com/qinyuankai/Shattered-Caverns/commit/36e67679790bc173f762bc9b7564f928b7d339bb) |
| 2026-12-17 | qyk24 | docs: 更新关卡与音频说明，补充区块操作指南 | 文档 | [f1ebb6c](https://github.com/qinyuankai/Shattered-Caverns/commit/f1ebb6c840786864fde7663ca33e6c757f028461) |
| 2026-12-17 | qinyuankai | Merge pull request #1 from qinyuankai/docs/chunk-controls-guide | 文档 | [bd90b89](https://github.com/qinyuankai/Shattered-Caverns/commit/bd90b89e6b16d8862d4826a391f905f6479774f4) |
| 2026-12-17 | qinyuankai | docs: 补充冬季冻结与光照机制设计说明 | 文档 | [e9d9b75](https://github.com/qinyuankai/Shattered-Caverns/commit/e9d9b75988fa571b8276d2d5db251582fa274b74) |
| 2026-12-17 | qinyuankai | Merge pull request #2 from qinyuankai/docs/winter-mechanics | 文档 | [ec946ce](https://github.com/qinyuankai/Shattered-Caverns/commit/ec946ce7978ebb8d297c4adfbaf1c5e3eaccff89) |
| 2026-12-17 | qinyuankai | docs: 完善秋季传送与石门交互机制 | 文档 | [8eb2184](https://github.com/qinyuankai/Shattered-Caverns/commit/8eb21847ea1a1ab22552ad6a6217b19385d505a7) |
| 2026-12-17 | qinyuankai | Merge pull request #3 from qinyuankai/docs/autumn-mechanics | 文档 | [5c13642](https://github.com/qinyuankai/Shattered-Caverns/commit/5c13642e45d7dd472a0bdde63fd50bfd0f86771f) |
| 2026-12-17 | qinyuankai | docs: 新增游戏世界观与四季剧情设计 | 文档 | [d152b83](https://github.com/qinyuankai/Shattered-Caverns/commit/d152b83dfb9bdd095398e131f09145e365293ba3) |
| 2026-12-17 | qinyuankai | Merge pull request #4 from qinyuankai/docs/worldview-story | 文档 | [84612af](https://github.com/qinyuankai/Shattered-Caverns/commit/84612af50ad4681b5317afbc71d945c059fb806c) |
| 2026-12-17 | wangg-24 | feat: 按新版设计表重建春季六关 | 场景、脚本、资源、文档、工程设置 | [c863b20](https://github.com/qinyuankai/Shattered-Caverns/commit/c863b2031e420268c416b4c725a7e40c9dce2e20) |
| 2026-12-17 | wangg-24 | feat: 按新版设计表重建春季六关 | 文档 | [3a8240a](https://github.com/qinyuankai/Shattered-Caverns/commit/3a8240ac395cc0b1cd04d5f1044ad4d43a360ede) |
| 2026-12-20 | tangyuhan24 | feat: 添加春季整屏调色 | 脚本、资源、文档 | [3c8644f](https://github.com/qinyuankai/Shattered-Caverns/commit/3c8644fde412419971710ad05de1359f65ee5b90) |
| 2026-12-20 | tangyuhan24 | feat: 添加关卡剧情流程和四季对话素材 | 美术、资源、脚本、文档 | [c3b1936](https://github.com/qinyuankai/Shattered-Caverns/commit/c3b19369bb3366e65906d678e5cf5a501299912a) |
| 2026-12-20 | wangg-24 | feat: 接入夏季关卡并完善选关与区块机关 | 美术、资源、场景、脚本、文档、工程设置 | [9e685c6](https://github.com/qinyuankai/Shattered-Caverns/commit/9e685c6f0c8803ed0e15e2a2c74d043aeb04be9f) |
| 2026-12-20 | wangg-24 | merge: 同步 main 的春季整屏调色 | 脚本、资源、文档 | [8348e70](https://github.com/qinyuankai/Shattered-Caverns/commit/8348e70e50713c68f71a8a28bb71e5e714c73bfe) |
| 2026-12-20 | Northhill | Merge pull request #5 from qinyuankai/feature/spring-summer-levels-part-1 | 美术、资源、场景、脚本、文档、工程设置 | [92498b7](https://github.com/qinyuankai/Shattered-Caverns/commit/92498b7327ff0fac53b1df6a9335080691c29104) |
| 2026-12-21 | tangyuhan24 | chore: 将 main 合入剧情分支 | 美术、资源、场景、脚本、文档、工程设置 | [b73735b](https://github.com/qinyuankai/Shattered-Caverns/commit/b73735b78dcbd2cd82a2233a8e8989e8008bffd8) |
| 2026-12-21 | tangyuhan24 | feat: 补充关卡中途对白与全通结局接口 | 脚本、文档 | [7361fa6](https://github.com/qinyuankai/Shattered-Caverns/commit/7361fa6a312c4275bbcef3e9d6de5cdfade3390a) |
| 2026-12-21 | wangg-24 | feat: 完善春夏关卡与玩法反馈 | 美术、音频、资源、场景、脚本、文档、工程设置 | [0b264c0](https://github.com/qinyuankai/Shattered-Caverns/commit/0b264c04d63c54c38ea264565a9c2b3d5f3fc86a) |
| 2026-12-21 | Northhill | Merge pull request #6 from qinyuankai/feature/spring-summer-levels-part-2 | 美术、音频、资源、场景、脚本、文档、工程设置 | [0120886](https://github.com/qinyuankai/Shattered-Caverns/commit/0120886202cb61786b6ca32537f2ee72a09316ca) |
| 2026-12-21 | wangg-24 | merge: 同步 main 到剧情集成分支 | 美术、音频、资源、场景、脚本、文档、工程设置 | [fe0461e](https://github.com/qinyuankai/Shattered-Caverns/commit/fe0461ebd3ed651d37e402baf74e5e3f1c03441e) |
| 2026-12-21 | Northhill | Merge pull request #7 from qinyuankai/integration/story-dialogue-pr | 美术、资源、脚本、文档 | [ab0209f](https://github.com/qinyuankai/Shattered-Caverns/commit/ab0209fdb3d6ed9241999feca11157d543c783d3) |
| 2026-12-22 | wangg-24 | feat: 实装关卡入场对白并调整春夏关卡 | 场景、脚本、资源、文档 | [096e6f1](https://github.com/qinyuankai/Shattered-Caverns/commit/096e6f1e5c55433f99eb849565b36e192646ba39) |
| 2026-12-22 | wangg-24 | chore: 添加 Windows 交付版与游玩指南 | 发行版、指南、LFS | [d6bc9a0](https://github.com/qinyuankai/Shattered-Caverns/commit/d6bc9a0422bcc59db815b04b71e71759212b0034) |
| 2026-12-28 | qyk24 | test: 接入游戏逻辑单元测试、关卡清单校验与覆盖率工作流 | CI、其他、文档、测试 | [5b9203e](https://github.com/qinyuankai/Shattered-Caverns/commit/5b9203efacc162dc2c40b74af6f301d68f89dda3) |
| 2026-12-28 | qyk24 | docs: 整理交付索引、会议纪要模板、编码规范、测试报告与部署说明 | 文档 | [3184157](https://github.com/qinyuankai/Shattered-Caverns/commit/31841577b66f1b7a7fb2b8032b09ec551eec5e44) |
| 2026-12-28 | qyk24 | docs: 按提交核对开发批次并归档逐次变更 | 文档 | [cd71764](https://github.com/qinyuankai/Shattered-Caverns/commit/cd7176436808303b9315b21ca4e1d062cee72597) |
| 2026-12-28 | wangg-24 | docs: 补齐交付版测试记录与部署说明 | 测试、文档 | [3e16d91](https://github.com/qinyuankai/Shattered-Caverns/commit/3e16d9134b607f8caa44c6276c77acfe190e4158) |
| 2026-12-31 | qyk24 | merge: 将 Windows x64 发行目录、LFS 配置及游玩指南合入 deploy | 发行版、配置 | [aba7e2c](https://github.com/qinyuankai/Shattered-Caverns/commit/aba7e2c76fb3a7452c21c1b2e2f0244463964309) |
