# 破碎洞窟（Shattered Caverns）

## 项目概览

| 项目 | 内容 |
| --- | --- |
| 项目名称 | 破碎洞窟（Shattered Caverns） |
| 游戏类型 | 2D 平台解谜游戏 |
| 目标平台 | Windows |

## 指导教师与团队成员

| 角色 | 姓名 |
| --- | --- |
| 指导老师 | 刘琳 |
| 助教 | 刘怿轩 |
| 组长 | 秦渊凯 |
| 组员 | 唐语晗、王尉丞、王罡 |

## 项目简介

《破碎洞窟》是一款 2D 平台解谜游戏。玩家需要探索洞穴，理解环境规则，并通过改变地图方块的连接方式来突破障碍。

## 开发环境

- Unity `2022.3.62f3c1`
- C#
- 目标平台：Windows


## 运行与 UI

使用 Unity `2022.3.62f3c1` 打开项目，打开 `Assets/Scenes/MainMenu.unity` 后点击 Play。
主菜单与暂停／结束界面位于 `Assets/Resources/GameApplication.prefab`；双击该 Prefab 可以编辑 Canvas 布局与按钮。
关卡与音频由 `Assets/Settings/GameConfiguration.asset` 配置。选关顺序为引导关、春季、夏季、秋季、冬季和冬秋联合关，共 34 个可游玩的关卡。主菜单与选关共用背景音乐，各关卡使用对应季节的曲目。

## 选关与暂停

主菜单中按 Esc 以外的键盘按键，或点击退出按钮以外的位置进入选关。按 Esc 或点击左下角的退出按钮会打开退出确认窗口。

进入选关场景后，角色从上次进入的关卡洞口出发，首次选关时位于 0 号门前。用 A / D 或左右方向键移动，空格跳跃，S 向下穿过平台（最底层除外）。已解锁洞口会显示关卡名，按 F 进关，按 R 回到 0 号门前。

关卡中按 Esc 打开暂停菜单，可调整音量、重开本关或返回选关界面。

## 区块操作

| 场景 | 按键 | 效果 |
| --- | --- | --- |
| 面向相邻的可移动区块 | F | 进入取下模式 |
| 面向相邻空位且有可用区块 | F | 预览放置位置 |
| 放置预览中 | R | 切换到下一个可用区块 |
| 角色被冻结 | F | 进入当前区块的旋转模式 |
| 放置预览或旋转模式中 | Q / E | 逆时针 / 顺时针旋转 90° |
| 区块操作中 | F / X | 确认 / 取消本次操作 |

想把相邻区块转个方向再放回去？面向它按两次 F 取下，保持朝向再按 F 预览，用 Q 或 E 调整方向，最后按 F 确认。

如果无法操作相邻区块，先检查面向是否正确，以及角色与所在区块边界之间是否有墙。固定区块无法取下，放置时还需要有已解锁且未放置的区块。目前春 3 的上层桥配置了指定放置位置，其他春季区块沿用相邻空位的放置规则。

## 关卡流程与验证

接触出口即可通关，碰到尖刺会重开本关。夏 2、夏 3 掉空后重开本关。夏 1、夏 4–6 掉空时，若角色正上方有已放置区块且能找到复位点，会保留水平位置、清零速度并复位到区块上方，否则重开本关。

Unity Editor 中可通过 `Tools > Shattered Caverns > Validate Game Flow` 验证关卡配置、连续选关与主要游戏流程。

## 交付与开发记录

Windows 发行版需要整个构建目录。源码交付分支为 deploy，入口场景为 MainMenu。游戏无需管理员账号。

| 用途 | 入口 |
| --- | --- |
| C9 组交付报告 | [PDF 版](Docs/DeliveryReport.pdf) · [可编辑正文](Docs/DeliveryReport.md) |
| Windows x64 | [发行目录](ShatteredCaverns-Delivery-Windows-x64/) · [游玩指南](ShatteredCaverns-Delivery-Windows-x64/游玩指南.md) · 从 Git 检出后先执行 git lfs pull |
| 构建、启动与验收 | [安装、部署与运行](Docs/Deployment.md) |
| 测试结果与复现 | [软件测试报告](Docs/TestReport.md) · [自动检查](.github/workflows/delivery.yml) |
| 计划与变更 | [开发计划](PLAN.md) · [进度与逐次提交记录](PROGRESS.md) |
| 协同开发 | [会议纪要](Docs/MeetingMinutes.md) · [代码规范](Docs/CodingStandards.md) |
| 季节与叙事 | [秋季机关](Docs/AutumnMechanics.md) · [冬季光照](Docs/WinterMechanics.md) · [世界观](Docs/Worldview.md) |

## 项目文档

- [玩法规则](Docs/GDD.md)
- [技术实现与验证](Docs/TDD.md)
- [道具与关卡交互物](Docs/道具文档.md)
