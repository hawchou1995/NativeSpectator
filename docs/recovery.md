# 0.4.2 恢复记录与验收

## 基线与证据

2026-12-16 从用户交接的 `NativeSpectator_v0.4.2.zip` 及同名目录恢复。包内 22 项与解压目录逐项一致，见 [原件 SHA-256 清单](original.sha256)。版本以交接包与 BepInEx 特性联合判断。

| 标识 | 值 |
| --- | --- |
| 原 ZIP SHA-256 | `ef72e8f5655c76f6775458ec38cbdedae928aaa0f71c7cbe5f834919836abdd8` |
| 原 DLL SHA-256 | `5e429cc82ca7c7dfefaaacd492ecbcb6c1972fdc5311c450db48aa7749bc00a2` |
| 原 DLL MVID | `bf375dfb-1166-4b0f-9a3b-2d57008ae227` |
| 程序集 | `NativeSpectator, Version=0.0.0.0` |
| 两个 BepInEx 入口 | `NAinfini.ForgeCore` 1.2.0 和 `NAinfini.ForgeReplay` 1.1.0，后者显示名含 NativeSpectator 0.4.2 |
| 重建 DLL SHA-256（此次本机构建） | `8a7a1de212b9d28a3512878cba5f2316adf7800b2e36b02bf4cdc3a8d5ef7e17` |

[原 README](original-README.md) 提及沿用 0.4.0 观战协议和 13 项本地检查。原测试和历史版本未随包提供，不能据此声称复现了那 13 项或跨版本互通。交接截图用于核对邀请流程、安装范围和整合说明，未复制对话、头像和账号。未发布远端仓库。

## 如何复核恢复过程

使用 ILSpy 命令行 8.2.0.7535、.NET SDK 8.0.428、.NET 6.0.36 目标包、BepInExPack GTFO 3.2.4、GTFO API 0.6.1。用 Mono.Cecil 读 PE 和 IL 元数据，无需执行原插件。准备好 [构建环境](../README.md) 后，在仓库根指定原始解压目录。

```powershell
$original = (Resolve-Path 'D:\Original\NativeSpectator_v0.4.2').Path
pwsh -File ./scripts/Verify.ps1 -OriginalDir $original
```

需重新导出时，使用新的空目录。`NVorbis.dll` 来自首次导出的内嵌资源，已与原件核对。以下命令生成原始反编译结果，后面的整理步骤仍需人工核对，勿直接覆盖维护树。

```powershell
$dll = Join-Path $original 'plugins/NativeSpectator/NativeSpectator.dll'
$api = if ($env:GTFO_API_DLL) { $env:GTFO_API_DLL } else { Join-Path $env:BEPINEX_DIR 'plugins/GTFOModding-GTFO_API/GTFO-API.dll' }
$out = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
$runtime = Join-Path (Split-Path (Get-Command dotnet).Source) 'shared/Microsoft.NETCore.App/6.0.36'
ilspycmd --disable-updatecheck -p --nested-directories -r "$env:BEPINEX_DIR/core" -r "$env:BEPINEX_DIR/interop" -r (Split-Path $api) -r (Resolve-Path src/NativeSpectator/Embedded).Path -r $runtime -o $out $dll
```

### 相对原始导出的调整

- 原件没有目标框架特性，导出项目推成 `netcoreapp3.1`。根据 `System.Runtime 6.0.0.0` 等引用和安装环境改用 `net6.0`，保留原程序集名和版本。移除空的编译器实现文件及重复的 `RefSafetyRules` 声明，交给编译器生成。所有本机引用由环境变量解析。
- `ReplayList.PollSummaries` 按原 IL `First → Deconstruct` 恢复字典首项解构。`ImportedModelDescriptor.Parse` 把局部函数 `Runs` 提到方法作用域。`AudioKit`、`FirstPersonWear`、`PoseCopy`、`MenuBarPage` 用 C# 隐式基类构造替代错误的 `base._002Ector()`。
- `Png.TrySize` 以原始 RVA 的 16 字节还原签名。`UIKitSprites` 和 `HudObjectives` 恢复值元组解构，消除对托管对象地址的误读。`Analysis` 恢复两处 `_landed` 委托缓存。23 处枚举减法范围判断按原 IL 的无符号分支显式比较。整理位运算、链式赋值和元组字段名。
- `SpectatorLobby` 保留同一类型和方法签名，复用原常量，给收发局部变量命名，抽出 `SpectatorLobby.Ready.cs` 便于离线覆盖。测试中的 `Probe` 仅编进测试程序集。原生填充的结构字段局部标明 CS0649，模块初始化器单独说明 CA2255。没有项目级关闭分析器。
- `Embedded` 保留原逻辑资源名，外部资源在 `package/plugins/NativeSpectator`。`NVorbis.dll` 以原始字节保存并重新内嵌，保持独立第三方库边界。未恢复第三方音频库工程或 Unity 素材的创作项目。
- 本地 Git 工作树与不含 `.git` 的导出副本初次构建时，DLL 相差 72 个字节。固定源路径并关闭插件工程的 Source Link 与源码管理查询后，在相同 SDK、配置和引用下，两处重新构建的 DLL、PDB 分别逐字节一致。此结论只涉及恢复版的构建复现性。

## 核验结果

| 项目 | 原件 | 恢复版 | 判读 |
| --- | ---: | ---: | --- |
| DLL 字节 | 7,866,368 | 7,868,928 | +2,560，约 +0.033% |
| 全部类型 | 2,674 | 2,673 | −1，约 −0.037% |
| 全部方法 | 20,022 | 20,028 | +6，约 +0.030% |
| 命名类型 / 方法签名 | 2,159 / 18,382 | 2,159 / 18,382 | 集合一致 |
| 程序集引用 / 插件及依赖特性 / P/Invoke 绑定 | 62 / 5 / 951 | 62 / 5 / 951 | 集合一致 |
| 内嵌资源 / 磁盘插件资源 | 22 / 20 | 22 / 20 | 原名、内容哈希一致 |

[Verify.ps1](../scripts/Verify.ps1) 比较类型全名及方法全名，排除类型全名或方法名包含尖括号的编译器产物。P/Invoke 比对导入库、入口、属性与签名。原始 C# 行数未知。恢复的生产源码有 1,787 个文件，189,222 行。反编译无法保证恢复原注释、局部变量名、构建历史或所有编译器生成细节。**签名及资源一致不能证明逐方法行为等价**，也不能推导性能变化。

本次 Release 构建 0 警告、0 错误。[27 项离线断言](../tests/ReplayChecks/Program.cs) 覆盖录像头与种子、无效尾部、分块压缩与校验、增量刷新、观战就绪条件、播放等候和人工暂停、版本差异与 PNG 文件头。输入由测试构造。尚未运行游戏、Steam 双端、历史录像和异地网络测试。

## 联机验收矩阵（待执行）

使用互为好友的独立测试档，原版与恢复版分开跑，记录双方 DLL 哈希、游戏版本、关卡、时间与日志阶段。预先选择独立录像目录，避免自动清理现有录像。不要在同一档叠装两个版本。

| 场景 | 操作与要保留的证据 |
| --- | --- |
| 起步 | 查两个 GUID 各加载一次，核对无缺依赖、回放入口和字体正常。录像关闭时开启观战应给出提示。 |
| 开局前邀请 | 全员同版，观众主菜单接受，记录等待、开始录像、首个时间块、观众下潜和首帧时刻。验证原小队席位不变。 |
| 中途及单席 | 已录制一段时间再邀请，记录两端文件大小和同一事件的时差。第一名观看中再试邀请第二人，检查既有连接保持。 |
| 安装边界 | 分别对照普通队员缺插件、非房主转播和观众缺关卡。连接、地图一致性和队内统计完整性分开判定。 |
| 回放与卡死 | 在安全门事件两侧反复拖动、松开、暂停及继续。比对任务状态与 `replay-main-thread-stalled` 的阶段、帧号和恢复行。卡住时保留当时的线程栈，勿仅凭最后一行归因。 |
| 结束与重连 | 断开、正常结算、第二局和重复邀请分别测试。观察缓存释放、心跳超时、监听和录像游标重置。资源标记另对照装与不装 ResourceHelper。 |
