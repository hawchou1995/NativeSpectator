# 1.2.0 runtime ownership

NativeSpectator registers only `NAinfini.ForgeReplay`. Shared foundation, audio, UI, visual, Steamworks and embedded assets are owned by HawCore 1.2.0; HawCore starts the foundation lazily on Replay request. External ForgeCore remains independently loadable. Historic protocol, Harmony and configuration IDs are retained to avoid breaking saved settings and network compatibility. The following 0.4.2 notes describe the historical recovery baseline, not the current file layout.

# NativeSpectator 0.4.2 实现与排障

## 观众看见的画面从哪里来

**转播者传录像数据，观众用自己的 GTFO 生成地图和画面。** 原小队仍按游戏规则运行。观众与转播者之间有独立的 Steam 连接，观众在本机另开私有大厅并执行单人下潜。不能把代码里的 `_host` 直接理解成原小队的房主，它表示观众连接的转播端。

```mermaid
flowchart LR
    A[转播端游戏事件与状态] --> B[PlayerRecorder / BlockPipeline]
    H[队内 HostSync] -. 可用时补数 .-> B
    B --> C[增长中的 frpl]
    C --> D[Steam P2P]
    D --> E[观众端本地缓存]
    E --> F[ReplayHeader / SoloDrop]
    E --> G[Timeline / PlaybackClock]
    F --> I[观众端私有地图]
    G --> J[角色和世界状态重放]
    I --> J
    J --> K[观众相机与界面]
```

### 三个容易混淆的问题

| 交接信息 | 0.4.2 能核实的结论 | 证据 |
| --- | --- | --- |
| 有额外观战席 | 每个转播端只保存一个 `_guest`，只接受当前邀请的 Steam 好友。观众有自己的私有局，未在转播端向 SNet 申请玩家位。 | `SpectatorLobby.OnConnection`、`SoloDrop.Menu` |
| 所有人安装 | 交接人建议全员同装。转播和接收需要各自具备对应功能。队内同伴可提供补充记录，观战握手里未见逐员检查。 | `SpectatorLobby.Toggle/Join`、`HostSync.Sending/OnData` |
| 中途邀请，自动下图 | 连接可先等待，现有录像从头补传。在主菜单收到可读的时间块后，观众端尝试自动加载。关卡缺失、内容差异、传输速度会影响结果。 | `SendReplay`、`Ready`、`Replayer.Start` |

实战首轮按交接人的全员同版方案。是否支持混装、转播端非房主时的数据完整度、是否影响游戏体验，需要实机对照。独立席位仍会消耗转播端的磁盘、CPU 和上行带宽。

## 加载与录制

1. [模块初始化器](../src/NativeSpectator/NativeSpectator/EmbeddedAudioDependency.cs) 在程序集解析时只处理 `NVorbis`。原 DLL 有 22 个内嵌资源，含独立解码库、特效、着色器、网格、贴图及 JSON。字体及语言文件从磁盘加载。
2. [ForgeCore.Plugin.Load](../src/NativeSpectator/ForgeCore/Plugin.cs) 初始化日志、Hook、存储和 `NetNode`，接入游戏帧及关卡事件。[ForgeReplay.Plugin.Load](../src/NativeSpectator/ForgeReplay/Plugin.cs) 绑定 `Recording` 配置、GTFO API 生命周期和回放菜单。帧内先处理录制、队内同步及录像头，再跑观战收发和播放器。游戏退出调用 `Shutdown`。
3. [Session.BuildDone](../src/NativeSpectator/ForgeReplay/Session.cs) 取得关卡和种子，`HeaderTick` 分帧推进指纹采集。`HeaderSteps` 记录游戏版本、关卡坐标、三组种子、插件与内容指纹、录制方及四个原版槽位。`Open` 在回放待启动时跳过录制，避免重录。文件名由时间和关卡坐标构成，`FilePath` 供转播读取。
4. [PlayerRecorder](../src/NativeSpectator/ForgeReplay/PlayerRecorder.cs) 采样位姿和状态，[Hooks](../src/NativeSpectator/ForgeReplay/Hooks.cs) 记录游戏事件。[BlockPipeline](../src/NativeSpectator/ForgeReplay/BlockPipeline.cs) 默认 4 个 512 KiB 缓冲，按 2 秒块和 30 秒关键帧目标切换，可提前要求关键帧。工作线程写盘，忙时关注 `LostSamples`、`LostEvents` 和 `MaxQueue`。这些是默认参数，实际间隔受帧率及队列影响。
5. [HostSync](../src/NativeSpectator/ForgeReplay/HostSync.cs) 通过 ForgeCore 的队内 `records` 通道传补充事件和统计。`Sending` 检查 `IsHost`、`AnyPeer` 和 `Rec.On`，接收端验证 `FromHost`。有待发数据时按约 100 ms 刷出，约 20 秒或同步后补快照。这里没有观众连接句柄。

`Recording.Enabled` 默认开启，命令行 `--forge-replay-no-recording` 强制本进程关闭。`Folder` 为空时使用游戏目录下的 `replay`，多个配置档可能共用。`DiskLimitMB` 默认 200。`ReplayLibrary.Prune` 对根目录非收藏 `.frpl` 按文件名倒序保留，超 20 份或超额时从旧到新删除，至少留最新一份。设 0 只关闭容量限制，数量规则仍在。复测前使用独立录像目录。

## 从邀请到缓存

核心代码在 [SpectatorLobby](../src/NativeSpectator/ForgeReplay/SpectatorLobby.cs) 与 [ReplayList](../src/NativeSpectator/ForgeReplay/ReplayList.cs)。

- `Toggle` 检查可录制并初始化 Steam，打开虚拟端口 947。`Invite` 通过 Rich Presence 键 `forge_replay_live_v2` 发布带目标 ID 的邀请，约 8 秒重发。观众端在好友列表识别指向自己的邀请。这里没有普通 Steam 房间的扩容操作。
- `Join` 要求 `NoLobby`、不在原大厅或 SessionHub、无待播录像、自己未开转播。Steam 状态回调入 `ConcurrentQueue`，`Tick` 在更新循环排空。`OnConnection` 再检查监听句柄、好友关系、受邀身份和空席。
- `SendReplay` 打开 `Session.FilePath` 共享读句柄。每轮最多读 49,151 字节，加一字节标志。发送返回 `LimitExceeded` 时回退文件游标待下轮重试。读取到文件末尾且会话文件已切换才发结束标志。观众若反向发送应用数据，转播端释放消息并关掉该连接。
- `ReadGuestPackets` 每次最多收 8 条，验证长度和类型，写入 `Paths.CachePath/ForgeReplaySpectatorLobby/<随机名>.frpl` 并刷新。容量检查以当前长度加整包大小为准，上限 1 GiB。消息在 `finally` 释放。停止观看时先关闭连接和写流，若仍在播放则延后到 `Pending` 清空后再删缓存。

| 首字节 | 有效长度 | 作用 |
| --- | --- | --- |
| 0 | 1 | 等待或心跳，空闲约 3 秒发送一次 |
| 1 | 2 至 49,152 | 后续字节追加到录像文件 |
| 2 | 1 | 转播结束，尝试启动已收到的录像并结束网络接收 |

无包超过 40 秒触发超时。`Tick` 按非缩放时间约 0.1 秒执行一次，每轮至多一包，理想有效载荷上限约 `49,151 × 10 = 491,510 B/s`。例如 10 MiB 既有录像，即使录像不再增长也要约 21.3 秒传完。若持续产生数据，追赶时间还取决于发送速率与录像增长速率之差。**这是代码上限推算，未测带宽或延迟。**

## 从缓存到画面

- [ChunkLog](../src/NativeSpectator/ForgeCore/ChunkLog.cs) 容器版本 2，`ReplayHeader.FormatVersion` 为 13。类型 0 存录像头，1 存普通块，2 存关键帧，3 存结束信息。`ChunkWriter` 只在 Brotli 确实更短时压缩，保存块校验和，完成后写索引。`ChunkReader` 支持未完成文件，遇到不完整尾部等待刷新，CRC 失败则保留之前的块并标记损坏。
- [Ready](../src/NativeSpectator/ForgeReplay/SpectatorLobby.Ready.cs) 在文件至少 32 字节且存在类型 1 或 2、结束时间非零的块时放行。`StartPlayback` 在菜单条件满足时约每 0.75 秒重试。这个判断只代表可以尝试加载，录像头和关卡仍须通过后续检查。
- [Replayer.Start](../src/NativeSpectator/ForgeReplay/Replayer.cs) 在 `directLive` 下直接读取缓存条目，经 `RundownNames.Refusal` 检查关卡，调用 [SoloDrop.Start](../src/NativeSpectator/ForgeCore/SoloDrop.cs)。`Menu` 创建私有大厅，`ApplySeeds` 使用 Build、HostId、Session 三组种子。进入后准备替身、世界状态、镜头和音效，处理的是观众端本地场景。
- `BeginPlayback` 以自由视角开始，先算当前已收时长减 2,500 ms，负数按 0 处理。`Jump` 再把目标限制在落地起点与已收时长之间。`Tick` 约每 0.5 秒刷新增长文件，`Timeline` 更新索引，`PlaybackClock.Extend` 恢复等到末尾的播放，人工暂停保持不动。网络结束与回放结束是两个独立状态。
- `ReplayAssist` 通过本机 `Ambient.Lease` 调节视觉效果。`SpectatorResources` 反射读取 `Localia.ResourceHelper` 的 `ResourceHelper.Res_Manager.RES_BNK`，约每 0.5 秒按观众相机周围 35 米扫描 `PlacedInLevel`，按距离取前 28 个。资源显示反映观众本机重建场景，不能据此判断原队还有多少库存。

## 故障定位顺序

| 症状 | 优先检查 |
| --- | --- |
| 无回放入口 | 两个插件 GUID 是否重复，GTFO API、字体和 `ReplayLang` 是否就位。看 BepInEx 的加载和跳过记录。 |
| 有入口无邀请 | `RecordingAllowed`、Steam 是否就绪、是否互为好友、目标邀请与占席状态，区分 `RoomStatus` 和 `WatchStatus`。 |
| 已连接但不进图 | 转播端 `Session.FilePath` 是否产生，观众缓存是否增长，是否有完整时间块，双方是否装了相同关卡。 |
| 落后越来越多 | 同时间窗对照源文件与缓存增量、帧率、发送退让和录像队列。初始 2.5 秒余量不能解释持续积压。 |
| 拖动后卡住 | `ReplayScreen` 只在松手后提交跳转，`Replayer.Tick` 消费排队的时间。用 `StallWatch` 最近阶段区分刷新、解码、世界恢复、延迟门更新及角色重建。 |
| 回放触发额外任务 | `WorldStateSetter.PutDoor` 在安全门恢复期间置位并用 `finally` 还原，`PlaybackHooks` 的两个前置补丁分别限制 `OnDoorIsOpened` 和静态 `CheckAndExecuteEventsOnTrigger`。还需确认补丁在当前游戏版本实际挂载。 |

原作者记录过 Windows 事件 1002。日志最后出现安全门和任务触发器只提供排查位置，没有证明阻塞根因。后续以 [验收矩阵](recovery.md) 留下复现输入和双端证据。
