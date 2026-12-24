# NativeSpectator.Replay · 独立 ForgeCore 1.2.1 兼容构建

默认的 `src/NativeSpectator/NativeSpectator.csproj` 仍生成原整合版 `NativeSpectator.dll`（内含 ForgeCore 1.2.0 与 ForgeReplay 1.1.3），不受本目录影响。

本目录生成仅含 ForgeReplay 的 `NativeSpectator.Replay.dll`，引用外部独立 ForgeCore 1.2.1（`NAinfini.ForgeCore`），避免与独立 `ForgeCore.dll` 的 GUID 冲突。`FORGECORE_EXTERNAL` 条件编译只在兼容构建中启用。

## 构建

```powershell
$env:BEPINEX_DIR = 'C:\Users\<you>\AppData\Roaming\com.kesomannen.gale\gtfo\profiles\<profile>\BepInEx'
dotnet build compat/ForgeCore121/NativeSpectator.Replay.csproj -c Release -p:NuGetAudit=false
```

依赖：`BEPINEX_DIR` 下的 `core`、`interop`、`plugins/GTFOModding-GTFO_API/GTFO-API.dll`，以及 `plugins/NAinfini-ForgeCore/ForgeCore/ForgeCore.dll` 1.2.1。

## 部署布局（artifacts/ForgeCore121/NativeSpectator.Replay/）

```
BepInEx/plugins/NativeSpectator.Replay/
  NativeSpectator.Replay.dll
  lang/en.forge, lang/zh.forge   # 原 ReplayLang 内容：外部 Language.ForPlugin 读本插件目录的 lang/
  rating.forge
  ForgeReplay-LICENSE.txt, ForgeReplay-NOTICE.txt,
  NVorbis.LICENSE.forge, Steamworks.NET-LICENSE.txt
```

- 独立 `plugins/NAinfini-ForgeCore/ForgeCore/`（ForgeCore 1.2.1）需保留，ForgeSkin 等依赖它。
- 不要同时加载原整合版 `NativeSpectator.dll`：它内含 `NAinfini.ForgeCore` 1.2.0 与同 GUID 的 ForgeReplay，会与独立 Core 抢占 GUID。
- 兼容版不携带 `fonts/`、`web-manifest.forge`、Core UI 的 `lang/`；这些由独立 ForgeCore 1.2.1 提供。

## 与 1.2.0 的 API 适配

- `HudTimeline.SeekOnReleaseOnly` / `CancelDrag`：1.2.1 已移除，由 `ForgeReplay/ExternalTimeline.cs` 仅针对本插件的 `_bar` 复现：拖动中（`HudPointer.Held`）过滤 Seek，松手及非拖动 Send（滚轮）放行；`CancelDrag` 在指针按住且时间条 Busy 时用只缓存一次的 `FieldInfo` 将外部 `HudTimeline` 的私有 `_dragging` 置为 false（外部 Tick 在发送松手 Seek 前已将其置 false，故取消后不再发送 Seek），字段缺失时退回取消锁存标志并由新的按下清除。
- `ChunkReader.Refresh`：1.2.1 的独立 `ForgeCore.dll` 不再公开，兼容工程直接编译原版 `ForgeCore/Chunk{Info,Log,LogFormatException,Reader,Writer}.cs`（条件编译把命名空间改为 `ForgeReplay.CompatChunks`），使用方文件内 `#if FORGECORE_EXTERNAL` 别名引用；`Timeline.Refresh()` 调用原版 `ChunkReader.Refresh()` 增量扫描追加字节，`_read` 仍绑定同一 reader，原版默认构建不受影响。
- `BepInPlugin` 名称标记为 `(Forge Replay, external ForgeCore 1.2.1)`，依赖声明为 `NAinfini.ForgeCore >=1.2.1` 与软依赖 `HawChow.HawCore`；GUID `NAinfini.ForgeReplay` 与版本 `1.1.3`。兼容版与整合版编译同一份 `ForgeReplay/Plugin.cs`（含 HawCore 全局录像设置绑定、`--forge-replay-no-recording` 会话门禁）和同一份 `KeyBindMirrorHost.cs`/`KeyBindMirror.cs`/`HawKeyPolicy.cs`/`RecordingPolicy.cs`（键位文件迁移与 `[按键绑定]` 镜像，外部 ForgeCore 的键位通过反射其 `ForgeUI.KeyBinds`/`KeyBindBook` 读写，不修改第三方 `ForgeCore.dll`）。

## 验证

```powershell
# 默认整合构建与仓库校验（含 86 项离线检查）
dotnet build src/NativeSpectator/NativeSpectator.csproj -c Release -p:NuGetAudit=false
./scripts/Verify.ps1 -OriginalDir (Join-Path $env:BEPINEX_DIR 'plugins/NativeSpectator_v0.4.2')

# 兼容构建
dotnet build compat/ForgeCore121/NativeSpectator.Replay.csproj -c Release -p:NuGetAudit=false
```

- `tests/ReplayChecks` 新增 6 项 Timeline 增量刷新检查（初始前缀解析、仅扫描追加字节、无增长零读取、同一 reader、刷新后读取新块、刷新后跳转）。
- `ExternalTimeline` 取消逻辑由 scratch 验证工程覆盖（11 项）：正常拖动释放跳转、拖动中取消重置外部 `_dragging` 且释放不跳转、取消后下一次正常跳转、未拖动取消不锁存、仅悬停取消不锁存、取消后无 Send 释放仍可跳转、隐藏条释放不跳转且恢复后正常。
