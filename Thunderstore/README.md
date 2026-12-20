# NativeSpectator 1.1.1

GTFO 观战与回放。转播端把录像经 Steam 发给一名受邀好友，观众端按录像内的关卡与种子边接收边回放。本包为 NativeSpectator 0.4.2 的 ForgeReplay 1.1.1 构建，内置 NativeSpectator Core 运行时。

## 依赖
- BepInExPack GTFO 3.2.4
- GTFO-API 0.6.1
- HawCore 1.0.0，必需前置

本包不声明 ForgeCore 为前置。已安装 `NAinfini.ForgeCore` 时，NativeSpectator 使用自己的私有 Core 入口和 Harmony ID，与 ForgeCore 共存。

## 使用
1. 转播端启用录像，在回放页面开启观战大厅并邀请一名在线 Steam 好友。观众回到主菜单回放页接受邀请。
2. 普通队员不安装本模组时的兼容性尚待联机对照。观众需要资源标记时可另装 Localia.ResourceHelper。
3. HawCore 未加载时本模组不会启用观战功能。不要同时安装旧版整合包的重复 NativeSpectator 文件。

## 许可与署名
ForgeCore 1.2.0 的内置实现、ForgeReplay 1.1.0、Steamworks.NET 和 NVorbis 的许可与声明文件随包保留。ForgeUI 字体为 OFL 1.1，forge-vfx.bundle 标 CC0 1.0。上游仓库：https://github.com/NAinfini/GTFO-Forge-Mods。本整合改动保留全部上游许可文件。

## 反馈
- 反馈：https://qingju.me
- 小黑盒开黑语音频道：https://chat.xiaoheihe.cn/in1wpsjd
