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
关卡与音频在 `Assets/Settings/GameConfiguration.asset` 中配置。当前关卡顺序为第 0 关、冬季 11 关、春季 7 关、秋季 8 关，音乐与音效槽位尚未配置正式素材。

在主菜单按 Esc 以外的键，或用鼠标点击退出按钮以外的位置，即可进入选关。小人出现在上次进入的关卡洞口，首次进入选关时从 00 号门前出发。按空格跳跃，按 S 向下穿过当前平台（最底层除外）。到达已解锁的洞口后按 F 进关。按 R 回到 00 号门前。游戏中按 Esc 打开暂停菜单，可调整音量、重开本关或返回选关界面。
出口通过 `LevelFlowTrigger` 触发通关，尖刺与掉空直接重载本关。其他关卡条件可通过 `GameFlowController.Instance` 或 `LevelFlowEvents` 接入，详见 `Docs/TDD.md` 第七节。

已提供 Editor 流程验证工具：`Tools > Shattered Caverns > Validate Game Flow`，覆盖关卡配置、连续选关与主要游戏流程。
