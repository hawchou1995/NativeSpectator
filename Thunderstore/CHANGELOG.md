## 1.2.3

- 同步 HawCore 1.2.3 统一设置界面依赖，回放逻辑与协议不变。

## 1.2.2

- 依赖隔离音频与 UI 路由后的 HawCore 1.2.2，保留 ForgeReplay 协议。

## 1.2.1

- 要求修复启动崩溃后的 HawCore 1.2.1；录像逻辑和原有协议保持不变。

## 1.2.0

- 观战与回放插件将公共设施与依赖迁至 HawCore 1.2.0，不再内置独立核心。
- 保持旧回放协议及配置标识；隔离验证与 ForgeCore 1.2.1/1.2.2 共存。

# 更新日志

## 1.1.5

- 撤销并纠正未发布的 1.1.4 外部核心候选，恢复整合自包含构建。内置私有核心与回放同在 NativeSpectator.dll 中，功能模组只依赖 HawCore 1.0.0，不声明也不自动拉取 ForgeCore，不捆绑外部 ForgeCore.dll。
- 修复已装外部 ForgeCore 1.2.1/1.2.2 时内置核心抢注 `Forge/hello` 等 GTFO-API 事件导致 `NetNode` 初始化失败、随后 `HostSync.Install` 报核心网络未就绪的问题。私有核心改用 `NativeSpectator/hello`、`NativeSpectator/world`、`NativeSpectator/formats` 三个私有网络事件，与外部 `Forge/*` 网络互不占用、互不串包。
- 私有核心的补丁守卫只作用于本程序集自己的补丁，不再拦截外部 ForgeCore 的补丁解析，也不再批量移除目标方法上已有补丁。私有核心的键位与观察者 Harmony 前缀改为 `HawChow.NativeSpectator.Core.*`，归属统计只统计本包回调。
- 回放插件显式声明依赖内置私有核心 `HawChow.NativeSpectator.Core`，保证 BepInEx 无论外部模组怎么排、按什么顺序发现，都先加载私有核心再执行回放初始化。
- 包内恢复整合版完整目录（字体、Core 语言 `lang/`、回放语言 `ReplayLang/`、评分表与许可文件），DLL 仍放在与 1.1.3 相同的 `BepInEx/plugins/NativeSpectator/NativeSpectator.dll` 位置。保留局内录像开关、全局录像设置、按键镜像和录像时间线增量刷新等功能，录像协议格式与 `frpl-13` 内容标识不变。
- 新增只读残留检测：若旧版 DLL 残留在 `HawChow-NativeSpectator/NativeSpectator/` 或 `NativeSpectator.Replay/` 等额外目录，启动日志 `[UPGRADE]` 会列出路径供手动删除，不会自动删文件。

## 1.1.4（未发布的外部核心候选，已撤销）

- 该候选改为仅含外部核心回放构建，并声明 `NAinfini-ForgeCore` 依赖、把 HawCore 降为软依赖。方向与本模组只需 HawCore 前置的要求不符，从未正式发布，已由 1.1.5 整合自包含版本取代。

## 1.1.3

- 可以在关卡里打开或关闭录像。关闭时会保存当前片段，再打开或改到另一个可写目录时会另建文件。已录好的片段留在原目录，原有的录像数量和磁盘容量限制继续生效。
- 从关闭状态进入关卡后，也可以中途开始录像。使用启动参数禁止录制时，局内开关不会解除限制。

## 1.1.2
- 录像设置接入 HawCore 全局设置页（`NativeSpectator` 模块 `[录像]` 节：启用录像、录像文件夹、磁盘上限（MB））；全局项存在时优先于 `NAinfini.ForgeReplay.cfg`，HawCore 缺失或绑定失败时回退原配置。官方整合版与 `compat/ForgeCore121` 兼容版共用同一 `ForgeReplay/Plugin.cs`，全局录像设置对两版同时生效。
- `--forge-replay-no-recording` 只对本次进程禁用录像，跳过全局配置绑定，不向全局或原配置写回任何值。
- 原生按键绑定文件迁移到 HawCore 共享目录 `NativeSpectator.keys.cfg`（旧文件仅在目标不存在时复制，不删除旧文件）；原生动作的按键、模式、长按秒、双击秒镜像到 HawCore 设置页 `[按键绑定]` 节并双向同步；支持外部 ForgeCore 1.2.1 已注册的本模组动作（不修改第三方 ForgeCore）。
- 兼容版 `NativeSpectator.Replay.dll` 版本统一为 1.1.2，与整合版 `NativeSpectator.dll` 同步。
- `tests/ReplayChecks` 新增录像策略/配置优先级/会话开关与键位迁移/镜像校验/回写/防循环检查。

## 1.1.1
- 改为将 HawCore 1.0.0 作为必需前置，HawCore 缺失时不再回退到 ForgeCore。
- 移除 ForgeCore 外部硬依赖构建入口。NativeSpectator 使用私有 Core 入口和 Harmony ID，已安装 ForgeCore 时可共存。
- 发布包改为整合构建，保留回放、界面、音频、视觉资源和原有许可文件。

## 1.1.0
- NativeSpectator 0.4.2 ForgeReplay 1.1.0 兼容构建：改为依赖独立 ForgeCore 1.2.1，避免与整合版 GUID 冲突。
- 新增 HawCore 可选前置：软依赖 `HawChow.HawCore`，通过公开 Consumer API 判断握手就绪；HawCore 就绪且权威时抑制 ForgeCore 重复广播（HostSync.Send 统一门控并在新 round 清除去重表），缺失或未就绪时回退旧 ForgeCore 路径，两者皆无时安全禁用。
- 保留 ForgeCore 1.2.0/1.2.1、ForgeReplay、Steamworks.NET、NVorbis、字体 OFL 1.1 等上游许可与声明文件。
