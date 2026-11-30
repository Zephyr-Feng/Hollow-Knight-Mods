# 空洞骑士联机与皮肤 Mod 整合包

适用于 Windows 版《空洞骑士》**1.5.12620**、Modding API **1.5.12620.0-78**、HKMultiplayer **0.47.0**。整合包包含适配后的联机 Mod、8 套联机皮肤、9 套本地主题、长椅传送、寻神者增强和敌人血条。房主和队友都安装同一版整合包。

**[下载可安装的 Mod 整合包（ZIP）](https://github.com/Zephyr-Feng/Hollow-Knight-Mods/releases/download/v1.0.2/HollowKnight-Modpack-Windows-1.5.12620.zip)** · [查看发布说明](https://github.com/Zephyr-Feng/Hollow-Knight-Mods/releases/tag/v1.0.2)

v1.0.2 修复了单人换肤时血量、灵魂和法术特效残留上次联机外观的问题。从 v1.0.0 或 v1.0.1 升级时，退出游戏，用新包内的 `Mods/HKMultiplayer/HKMultiplayer.dll` 和 `Mods/CoopSkinSync/CoopSkinSync.dll` 替换游戏中的同路径文件。

## 安装

1. 退出游戏。在 Steam 库里右键《空洞骑士》→ 管理 → 浏览本地文件。找到游戏目录下的 `hollow_knight_Data\Managed\Mods`。升级旧整合包前，把现有 Mods 和存档目录 `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight` 复制到游戏目录外备份。
2. **首次装 Mod** 时，下载 [HKMultiplayer 0.47.0 官方 Windows 安装包](https://github.com/Yesid-Robayo/HKMultiplayerMOD/releases/download/v0.47.0/HKMultiplayer-0.47.0.zip)，完整解压，运行 `HKMultiplayer Setup.exe`，选中游戏目录并安装。它会安装配套 API、在游戏目录留备份，并可能把旧 Mod 移进 `Mods\Disabled`。**已经装好上述 API 的玩家从第 3 步开始。**
3. 解压本页的整合包，把包内 **Mods 文件夹里的所有子文件夹**复制进游戏的 Mods 目录，合并同名目录并替换同名文件。装好后应当能直接找到 `Managed\Mods\HKMultiplayer\HKMultiplayer.dll`、`Managed\Mods\Custom Knight\CustomKnight.dll` 和 `Managed\Mods\CoopSkinSync\CoopSkinSync.dll`。这一步放在官方安装器之后，才能保留整合包的换肤修复。
4. 启动游戏，在 **选项 → 模组 → QoL** 中关闭 **FastMenus** 和 **SpeedBroke**，然后重启一次。这套组合曾出现坐在长椅上打开物品栏后只剩边框的情况，关闭两项后恢复。已有自定义键位可以继续使用。
5. 主菜单出现 **多人游戏 / Multiplayer**，左上角模组列表出现 Benchwarp 和 Custom Knight，即可开始。可选的独立场景特效见下文。

## 和朋友联机

- **房主**在主菜单打开「多人游戏」，输入昵称，选择「主持世界 / Host a world」，新建或选择一个联机世界。进入后，从「暂停 → 多人游戏」邀请 Steam 好友。
- **队友**接受 Steam 邀请，也可以在主菜单「多人游戏 → 加入世界」选择好友。通过 IP 连接时，向房主取得地址、端口（默认 UDP 26950）和游戏代码。
- 联机世界由房主保存，独立于普通存档。Steam 邀请和直接 IP 加入的网络设置见[联机 Mod 作者说明](https://github.com/Yesid-Robayo/HKMultiplayerMOD/tree/v0.47.0)。

## 换肤与 HUD

| 想做什么 | 操作 |
| --- | --- |
| 单人换主题 | 打开暂停菜单，在右侧 **Skin List** 选择。列表收起时按键盘 Delete 展开。它在长椅传送栏下方。 |
| 让队友看到新外观 | 在房间内打开 **暂停 → 多人游戏 → 皮肤 / Skin**。队友会自动接收支持联机的骑士与技能贴图，大皮肤首次同步需要一点时间。 |
| 切换联机血量与灵魂槽 | 在同一个联机皮肤菜单选择即可。CoopSkinSync 让本机 HUD 跟随联机选择，退房后恢复单人主题。请保留联机皮肤目录中的 `HUD-layout-12620.txt`，联机 Mod 据此识别已适配的图集。 |
| 安装自己的皮肤 | 本地主题放进 `Mods/Custom Knight/Skins/皮肤名/`，联机外观放进 `Mods/HKMultiplayer/Skins/皮肤名/`。供队友看到的骑士贴图名为 `Knight.png`。 |

春季新生、夏季、冬季锻星、怪异绅士、小煤球和血污·末湮死渊都有自定义血量 HUD。鹄绒鸟有灵魂槽贴图，脑叶皮肤主要替换骑士，三文鱼是本地局部主题。某套皮肤缺少的部件会沿用游戏素材。

## 玩法 Mod 怎么用

- **Benchwarp 长椅传送**：暂停 → 选择区域和长椅 → 点「传送」。目标选择也会更改自己的长椅重生点。默认仅能选择已访问的长椅，可在 Benchwarp 设置里开启「解锁所有长椅」。联机时每位想使用该菜单的玩家都要安装；需要会合也可以使用「多人游戏 → 伙伴 → 前往伙伴」。房主已反馈传送可用，访客跨场景传送尚未单独验证。
- **GodSeekerPlus 寻神者+**：在「选项 → 模组」里按需启用功能。「无限挑战」让诸神堂雕像战失败后立即重打，想回诸神堂时先按住方向上，再按梦之钉触发梦之门传送；「分段五门」在风暴之地入口左侧提供分段挑战。具体位置和各项开关见[作者中文指南](https://github.com/Clazex/HollowKnight.GodSeekerPlus/blob/master/README.zh.md)。
- **Enemy HP Bar**：打中敌人后显示血条，在该 Mod 设置里选样式。五套血条在 `Mods/Enemy HP Bar/CustomHPBar/`，玩家自己的血量面具由皮肤 HUD 控制。
- **AdditionalMaps**：从游戏地图查看新增的神居、白色宫殿地图。**Hall of Gods Extras、ToggleableBindings** 扩展诸神堂和束缚挑战。**QoL** 集中管理快速文本、跳过部分过场等便利选项。
- **可选场景贴图**：如需额外本地效果，把 `Optional/Mods/CustomImage` 复制到游戏 Mods 目录。默认素材为怪异绅士。换血污素材前，先移出 CustomImage.dll 同级的默认 PNG，再把子目录「可选素材/血污·末湮死渊」中的 PNG 复制到 DLL 同级，重启游戏。

## 更新、回退与验证范围

更新请使用同一 Release 内的联机 Mod、Custom Knight、CoopSkinSync 和皮肤。单独用管理器重装其中一个可能盖掉兼容改动。要回退，请退出游戏后恢复安装前备份；若使用过官方安装器，可按其卸载流程恢复游戏运行库。

HUD 回归测试覆盖连续切换五套联机皮肤，以及退出联机恢复单人皮肤，并对照了游戏实际绘制的血量和灵魂槽。测试使用本机隔离游戏和联机渲染代码，尚未覆盖两台电脑完成整个流程。

## 作者与许可

怪异绅士、小煤球、鹄绒鸟、三文鱼和脑叶皮肤由 **@海鹄** 绘制。各套素材的原作者留言及免费使用声明随安装包保留。代码及第三方依赖沿用各自的许可证，详见 [licenses](licenses)、[项目来源](SOURCES.md) 和 [适配代码](ports)。整合者提供版本兼容、布局及联机 HUD 修复。
