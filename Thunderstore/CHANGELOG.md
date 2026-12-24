# 更新日志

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
