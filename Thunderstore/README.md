# 1.2.0 · HawCore 托管回放服务（候选）

此版本依赖 HawCore >= 1.2.0；NativeSpectator 不内置核心、仅保留观战与回放插件。GTFO_API 等运行时依赖由 HawCore 提供，独立 ForgeCore 可共存，切勿混装旧 NativeSpectator 私有核心 DLL。下方历史版本说明保留用于追溯。

# NativeSpectator 1.1.5

GTFO 观战与回放。转播端把录像经 Steam 发给一名受邀好友，观众端按录像内的关卡与种子边接收边回放。本包为 NativeSpectator 0.4.2 的 ForgeReplay 1.1.5 整合自包含构建，内置观战所需的私有核心运行时，自带字体、语言与资源，不捆绑也不借用外部 ForgeCore。

## 依赖
- BepInExPack GTFO 3.2.4
- GTFO-API 0.6.1
- HawCore 1.0.0 及以上，唯一需要的功能模组前置

本包不声明任何 ForgeCore 依赖，包管理器不会为你自动安装或拉取 ForgeCore。若本档已经安装了 ForgeCore 1.2.1 或 1.2.2（例如供 ForgeSkin 等其他模组使用），NativeSpectator 会使用自带的私有核心与它共存，不会覆盖、借用或改动外部 ForgeCore 的配置与网络事件。HawCore 未加载时本模组不会启用观战功能。

## 使用
1. 可以在关卡里打开或关闭录像。关闭时会保存当前片段，再打开或改到另一个可写目录时会另建文件。已录好的片段留在原目录，原有的录像数量和磁盘容量限制继续生效。
2. 录像开关、录像文件夹与磁盘上限优先使用 HawCore 设置页里 NativeSpectator 的全局项；HawCore 全局项不可用时回退到 `NAinfini.ForgeReplay.cfg` 的 `[Recording]` 节。启动参数 `--forge-replay-no-recording` 只对本次进程禁录，不写入任何配置。
3. 按键绑定文件放在 HawCore 共享目录的 `NativeSpectator.keys.cfg`，并镜像到 HawCore 设置页的按键绑定中双向同步。
4. 转播端在回放页面开启观战大厅并邀请一名在线 Steam 好友，观众回到主菜单回放页接受邀请。本版本的内部网络同步使用独立的私有通道，建议参与观战的双方安装同一版本（1.1.5）。普通队员不安装本模组时的兼容性尚待联机对照。观众若需要资源标记可另装 Localia.ResourceHelper。

## 升级与旧文件清理
推荐在模组管理器（Gale / r2modman）中直接更新到 1.1.5（包管理器的实际更新流程未在本仓库离线脚本中实测）。手动升级时请注意：

- 从已发布的 1.1.3 标准布局升级，把压缩包直接解压覆盖到游戏根目录即可，新的 `NativeSpectator.dll` 会替换 `BepInEx/plugins/NativeSpectator/` 下的旧文件，字体和语言资源齐全。
- 如果你的旧文件不在标准目录（例如放在 `BepInEx/plugins/HawChow-NativeSpectator/NativeSpectator/` 下，或还留有旧兼容目录 `BepInEx/plugins/NativeSpectator.Replay/`），手动只往标准目录解压可能会留下两份旧文件。启动日志里带有 `[UPGRADE]` 的报错行会列出这些残留文件的完整路径，请关闭游戏后按路径手动删除残留文件，或者清理后在模组管理器里干净重装。本模组只读检测，绝不自动删除任何文件。

## 许可与署名
ForgeCore 1.2.0 的内置实现、ForgeReplay、Steamworks.NET 和 NVorbis 的许可与声明文件随包保留。ForgeUI 字体为 OFL 1.1，forge-vfx.bundle 标 CC0 1.0。上游仓库：https://github.com/NAinfini/GTFO-Forge-Mods。本整合改动保留全部上游许可文件。

## 反馈
- 反馈：https://qingju.me
- 小黑盒开黑语音频道：https://chat.xiaoheihe.cn/in1wpsjd
