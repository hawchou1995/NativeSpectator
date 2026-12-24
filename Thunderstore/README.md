# NativeSpectator 1.1.3

GTFO 观战与回放。转播端把录像经 Steam 发给一名受邀好友，观众端按录像内的关卡与种子边接收边回放。本包为 NativeSpectator 0.4.2 的 ForgeReplay 1.1.3 构建，内置 NativeSpectator Core 运行时。

## 依赖
- BepInExPack GTFO 3.2.4
- GTFO-API 0.6.1
- HawCore 1.0.0，必需前置

本包不声明 ForgeCore 为前置。已安装 `NAinfini.ForgeCore` 时，NativeSpectator 使用自己的私有 Core 入口和 Harmony ID，与 ForgeCore 共存。

## 使用

可以在关卡里打开或关闭录像。关闭时会保存当前片段，再打开或改到另一个可写目录时会另建文件。已录好的片段留在原目录，原有的录像数量和磁盘容量限制继续生效。

1. 转播端启用录像，在回放页面开启观战大厅并邀请一名在线 Steam 好友。观众回到主菜单回放页接受邀请。
2. 普通队员不安装本模组时的兼容性尚待联机对照。观众需要资源标记时可另装 Localia.ResourceHelper。
3. HawCore 未加载时本模组不会启用观战功能。不要同时安装旧版整合包的重复 NativeSpectator 文件。
4. 录像开关、录像文件夹与磁盘上限优先使用 HawCore 设置页的「NativeSpectator 原生观战」全局项（`[录像]` 节）；未加载 HawCore 时回退到 `NAinfini.ForgeReplay.cfg` 的 `[Recording]` 节。`--forge-replay-no-recording` 只在本次进程禁录，不写入任何配置。
5. 按键绑定文件迁移到 HawCore 共享目录的 `NativeSpectator.keys.cfg`（旧 `BepInEx/config/HawChow.NativeSpectator.Core.keys.cfg` 仅在新区不存在时复制一次，旧文件保留）；原生动作的按键、模式、长按秒与双击秒同时镜像到 HawCore 设置页的 `[按键绑定]` 节，两向同步。

## 许可与署名
ForgeCore 1.2.0 的内置实现、ForgeReplay 1.1.0、Steamworks.NET 和 NVorbis 的许可与声明文件随包保留。ForgeUI 字体为 OFL 1.1，forge-vfx.bundle 标 CC0 1.0。上游仓库：https://github.com/NAinfini/GTFO-Forge-Mods。本整合改动保留全部上游许可文件。

## 反馈
- 反馈：https://qingju.me
- 小黑盒开黑语音频道：https://chat.xiaoheihe.cn/in1wpsjd
