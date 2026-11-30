# 适配代码索引

- `CoopSkinSync.cs` 同步联机皮肤选择和本地 HUD，退出联机后恢复单人外观。
- `SoloRendering.cs` 为 v1.0.1 的 HKMultiplayer.dll 添加完整的单人渲染判断和退房清理。使用 Mono.Cecil 编译，参数依次为游戏 Managed 目录、输入 DLL 和独立输出 DLL。与本版 CoopSkinSync 配套使用。
- `HudPatch.cs` 针对 HKMultiplayer 0.47.0 和已移植的 Custom Knight 修改本地 HUD 加载路径。使用游戏配套 Mono.Cecil 编译；参数依次为 Managed 目录、输入 HKMultiplayer.dll、输入 CustomKnight.dll 和独立输出目录。
- `prepare_hud.py` 配合 `hud-layout.json` 将旧版 2048×2048 HUD 的 51 个移动帧放入新版坐标。用法为 `python prepare_hud.py 旧版HUD.png 新版HUD.png`，需要 Pillow。仅对原始旧图执行一次。
- `Port.cs`、`HeroVibrationBridge.cs`、`MapAreaReference.cs` 对应地图、界面和 Satchel 接口适配。`port.ps1`、`port-benchwarp.ps1`、`Port-Cinematics.ps1` 为制作相应兼容组件时使用的移植脚本，引用上游输入 DLL、目标游戏的程序集和暂存目录；手动移植时需先配置这些路径。`CustomImage.cs` 是可选场景替换模块。

可安装 DLL 已随整合包发布。上游作者、版本及源项目见[来源表](../SOURCES.md)。Release 的 Upstream-source.zip 附有多个玩法组件的上游源码快照，部分较高版本的旧发行件与上游公开标签版本有差异。
