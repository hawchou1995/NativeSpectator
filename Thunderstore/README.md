# NativeSpectator 1.1.0

GTFO 观战与回放：转播端把录像经 Steam 发给一名受邀好友，观众端按录像内的关卡与种子边接收边回放。本包为 NativeSpectator 0.4.2 的 ForgeReplay 1.1.0 兼容构建，使用独立 ForgeCore 1.2.1。

## 依赖
- BepInExPack GTFO 3.2.4
- GTFO-API 0.6.1
- ForgeCore 1.2.1（NAinfini-ForgeCore）
- 可选：HawCore 1.0.0（缺失时回退旧 ForgeCore 路径）

## 使用
1. 转播端启用录像，在回放页面开启观战大厅并邀请一名在线 Steam 好友；观众回到主菜单回放页接受邀请。
2. 普通队员不安装本模组时的兼容性尚待联机对照。观众需要资源标记时可另装 Localia.ResourceHelper。
3. 不要同时加载整合旧版 `NativeSpectator.dll`（内含同 GUID 的 ForgeCore 1.2.0），以免抢占 GUID。

## 许可与署名
ForgeCore 1.2.0/1.2.1 与 ForgeReplay 1.1.0 为 MIT（保留随包 ForgeCore-LICENSE.txt、ForgeCore-NOTICE.txt、ForgeReplay-LICENSE.txt、ForgeReplay-NOTICE.txt）；Steamworks.NET、NVorbis 为 MIT；ForgeUI 字体为 OFL 1.1；forge-vfx.bundle 标 CC0 1.0。上游仓库：https://github.com/NAinfini/GTFO-Forge-Mods（提交 d04dea06657cb848a0c1a2da31b08e556df14e2b）。本整合改动经作者授权发布并保留全部上游许可文件。

## 反馈
- 反馈：https://qingju.me
- 小黑盒开黑语音频道：https://chat.xiaoheihe.cn/in1wpsjd
