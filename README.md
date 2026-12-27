# 1.2.3 · HawCore 托管回放服务（标准版）

此版本依赖 HawCore 1.2.3；NativeSpectator 的公共基础服务与 GTFO_API 等运行时依赖由 HawCore 提供，仅保留观战与回放插件。本包不声明也不拉取外部 ForgeCore，旧 NativeSpectator 私有核心已迁移，切勿混装旧私有核心 DLL。下方历史版本说明保留用于追溯。

# NativeSpectator · GTFO 观战与回放

这是从 **NativeSpectator 0.4.2** 交付包恢复的 C# 维护仓库。转播端把当前录像经 Steam 发给一名受邀好友，观众端按录像内的关卡与种子创建本地单人场景，边接收边回放。原小队保留原有玩家席位。

- [实现与故障定位](docs/architecture.md) 说明从邀请到画面的完整路径。
- [恢复记录与验收](docs/recovery.md) 列出原件指纹、反编译修复、离线验证和联机测试矩阵。
- [原包说明](docs/original-README.md) 和 [第三方声明](THIRD_PARTY_NOTICES.md) 保留交接信息。整合改动的再分发许可待确认。

## 使用条件

1. 功能模组前置只需 HawCore（现行 1.2.3），GTFO-API 等公共运行时由 HawCore 提供，先在独立配置档验证。整合版单 DLL 自带回放插件（GUID `NAinfini.ForgeReplay`）与随包分发的私有核心运行时（GUID `HawChow.NativeSpectator.Core`），请避免同时加载同 GUID 的单独版本；本包仅依赖 BepInEx 与 HawCore，禁止声明或引入外部 ForgeCore。
2. 首轮联机按交接说明让所有人安装同一版，确保观众有相同关卡和内容。普通队员不装时的兼容性尚待联机对照。观众若需要资源标记，另装并启用 `Localia.ResourceHelper`。
3. 转播端启用录像，在回放页面开启观战大厅，选择一名在线 Steam 好友发出邀请。观众退出现有大厅，回到主菜单的回放页接受邀请。开局前可等待，中途加入需要先接收已有录像。每个转播端同时一名观众。
4. 使用 Ctrl 切换界面操作，F1 切换面板。录制可能包含昵称、装备、插件版本及内容指纹。测试用私有档，分享日志和录像前先去除身份信息。

## 构建

使用 .NET 8 SDK 和 .NET 6 目标包。完整插件依赖本地 GTFO 的 BepInEx `core`、游戏首次启动生成的 `interop` 及 GTFO API。仓库不随附游戏程序集。在仓库根目录打开 PowerShell 7，把示例改成本机路径。

```powershell
$env:BEPINEX_DIR = 'D:\YourProfile\BepInEx'
# GTFO API 若安装在其他位置，再指定这一项
# $env:GTFO_API_DLL = 'D:\YourProfile\BepInEx\plugins\GTFO-API.dll'
dotnet build NativeSpectator.sln -c Release
pwsh -File ./scripts/Verify.ps1
```

成品位于 `src/NativeSpectator/bin/Release/net6.0/NativeSpectator.dll`（默认且唯一的自包含整合构建，内置私有核心运行时，可与外部 ForgeCore 1.2.1/1.2.2 同档共存，也可在无外部 ForgeCore 的档独立运行）。如需准备测试目录，保留 `package/plugins/NativeSpectator/` 的完整相对布局，把生成的 DLL 放到该目录的**副本**内，与 `rating.forge` 同级。只复制 DLL 会漏掉字体和语言包。构建及验证均不会安装插件、启动游戏、发出邀请或发布内容。

**默认 Thunderstore 发行（自包含整合版）**：`Thunderstore/` 就是默认发行内容，由 `scripts/Package-Thunderstore.ps1` 直接构建 `src/NativeSpectator/NativeSpectator.csproj` 生成。程序集名为 `NativeSpectator`，内含回放与私有核心（插件 GUID `NAinfini.ForgeReplay` 与 `HawChow.NativeSpectator.Core`），DLL 位于与现行 1.2.3 相同的相对路径 `BepInEx/plugins/NativeSpectator/NativeSpectator.dll`，并完整打包 `package/plugins/NativeSpectator/` 下的 `fonts/`、`lang/`（私有核心语言）、`ReplayLang/`（回放语言）、`rating.forge`、`web-manifest.forge` 与许可文件。

依赖契约：唯一功能模组依赖是 HawCore（BepInEx 硬依赖 `HawChow.HawCore`）。任何代码分支、构建工程、程序集引用、`BepInDependency`（硬或软）及 manifest 均禁止引入外部 ForgeCore。为了让 BepInEx 无论发现顺序如何都先启动私有核心再跑 `ForgeReplay.Plugin.Load()`，`ForgeReplay.Plugin` 硬依赖私有核心 GUID `HawChow.NativeSpectator.Core`。私有核心使用独立的 GTFO-API 网络事件 `NativeSpectator/hello`、`NativeSpectator/world`、`NativeSpectator/formats`（外部 ForgeCore 用 `Forge/hello` 等，互不抢注）以及私有 Harmony ID 前缀 `HawChow.NativeSpectator.Core*`，因此无需借用外部核心即可共存。注意私有网络事件改变后，联机观战两端应使用同一整合版本，不能与旧版 `Forge/*` 通道混连。

升级路径：覆盖已发布 1.2.3 整合包时同路径 DLL 直接替换。若磁盘上还有另一份旧 DLL（如 Survival 档实际存在的 `plugins/HawChow-NativeSpectator/NativeSpectator/NativeSpectator.dll`，或 TOA 旧兼容目录 `plugins/NativeSpectator.Replay/NativeSpectator.Replay.dll`），BepInEx 同 GUID 优先选高版本 `NAinfini.ForgeReplay`，插件启动的只读升级检测（`UpgradeDiagnostics`）会同时用 `[UPGRADE]` 日志列出残留路径供手动删除，不自动删除任何文件。包管理器自身的下载/更新执行未在离线脚本中实测。

```powershell
# 构建本地 Thunderstore zip（只写到 -OutDir，不装档、不上传）
pwsh -File ./scripts/Package-Thunderstore.ps1 -BepInExDir <任意已启动过的档的 BepInEx 目录，无需装 ForgeCore> -OutDir <输出目录>
# 离线回归：原 ReplayChecks、无外部独立运行、与外部 1.2.1/1.2.2 双注册顺序共存与 HostSync.Install、
# Hooks.Resolve 不干扰外部、验包（manifest/依赖/资源/私有路径）、BepInEx ModifyLoadOrder 顺序与升级去重场景：
pwsh -File ./scripts/Verify-CoreCoexistence.ps1 -Bep121Dir <外部 ForgeCore 1.2.1 档 BepInEx> -Bep122Dir <外部 ForgeCore 1.2.2 档 BepInEx> -OutDir <scratch 目录>
```

**没有游戏也能跑测试**。以下命令只需 .NET 8 SDK，直接编译生产代码中的录像头、分块容器、观战就绪判断、时钟等算法。GitHub Actions 也使用这条命令。

```sh
dotnet run --project tests/ReplayChecks -c Release
```

## 从哪里改起

| 维护任务 | 入口 |
| --- | --- |
| 打开观战大厅、好友邀请 | [ReplayList](src/NativeSpectator/ForgeReplay/ReplayList.cs) 与 [SpectatorLobby](src/NativeSpectator/ForgeReplay/SpectatorLobby.cs) |
| 自动进入、延迟、断流 | [就绪判断](src/NativeSpectator/ForgeReplay/SpectatorLobby.Ready.cs)、[Replayer](src/NativeSpectator/ForgeReplay/Replayer.cs)、[PlaybackClock](src/NativeSpectator/ForgeReplay/PlaybackClock.cs) |
| 录像格式与队内补数 | [Session](src/NativeSpectator/ForgeReplay/Session.cs)、[BlockPipeline](src/NativeSpectator/ForgeReplay/BlockPipeline.cs)、[HostSync](src/NativeSpectator/ForgeReplay/HostSync.cs) |
| 镜头、分区和本地资源 | [ReplayCamera](src/NativeSpectator/ForgeReplay/ReplayCamera.cs)、[ReplayScreen](src/NativeSpectator/ForgeReplay/ReplayScreen.cs)、[SpectatorResources](src/NativeSpectator/ForgeReplay/SpectatorResources.cs) |
| 回放跳转及门状态 | [Timeline](src/NativeSpectator/ForgeReplay/Timeline.cs)、[WorldStateSetter](src/NativeSpectator/ForgeReplay/WorldStateSetter.cs)、[PlaybackHooks](src/NativeSpectator/ForgeReplay/PlaybackHooks.cs) |

`src/NativeSpectator` 采用原命名空间分目录。`ForgeCore` 负责游戏接入和公共服务，`ForgeReplay` 负责观战、录制和回放，`ForgeUI`、`ForgeVisual`、`ForgeAudio` 提供表现层，`Steamworks` 是托管绑定。`Embedded` 保存随 DLL 分发的资源，`package` 保存磁盘资源。更改播放或网络逻辑后，先跑离线验证，再按维护文档做双方实机测试。

## 反馈

- [青橘社区反馈](https://qingju.me)
- [小黑盒开黑频道](https://chat.xiaoheihe.cn/in1wpsjd)
