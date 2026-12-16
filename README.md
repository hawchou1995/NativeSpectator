# NativeSpectator · GTFO 观战与回放

这是从 **NativeSpectator 0.4.2** 交付包恢复的 C# 维护仓库。转播端把当前录像经 Steam 发给一名受邀好友，观众端按录像内的关卡与种子创建本地单人场景，边接收边回放。原小队保留原有玩家席位。

- [实现与故障定位](docs/architecture.md) 说明从邀请到画面的完整路径。
- [恢复记录与验收](docs/recovery.md) 列出原件指纹、反编译修复、离线验证和联机测试矩阵。
- [原包说明](docs/original-README.md) 和 [第三方声明](THIRD_PARTY_NOTICES.md) 保留交接信息。整合改动的再分发许可待确认。

## 使用条件

1. 原包指定 BepInExPack GTFO 3.2.4 和 GTFO API 0.6.1。先在独立配置档验证。单 DLL 已包含 ForgeCore 和 ForgeReplay，两者沿用上游插件 GUID，请避免同时加载同 GUID 的单独版本。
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

成品位于 `src/NativeSpectator/bin/Release/net6.0/NativeSpectator.dll`。如需准备测试目录，保留 `package/plugins/NativeSpectator/` 的完整相对布局，把生成的 DLL 放到该目录的**副本**内，与 `rating.forge` 同级。只复制 DLL 会漏掉字体和语言包。构建及验证均不会安装插件、启动游戏、发出邀请或发布内容。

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
