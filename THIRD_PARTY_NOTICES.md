# 来源、署名与分发边界

本仓库用于维护用户提供的 NativeSpectator 0.4.2。原包没有为全部整合代码提供统一的授权声明。下表只描述能从随包文本核对的范围。对外公开源码、二进制或修改版前，须确认新增观战代码和资源的授权与署名要求。本次没有为整仓指定新许可证。

| 部分 | 原包依据 |
| --- | --- |
| NAinfini ForgeCore 1.2.0，含 UI、音频、视觉相关代码及素材说明 | [MIT](package/plugins/NativeSpectator/ForgeCore-LICENSE.txt) · [NOTICE](package/plugins/NativeSpectator/ForgeCore-NOTICE.txt) |
| NAinfini ForgeReplay 1.1.0 | [MIT](package/plugins/NativeSpectator/ForgeReplay-LICENSE.txt) · [NOTICE](package/plugins/NativeSpectator/ForgeReplay-NOTICE.txt) |
| Steamworks.NET，Riley Labrecque | [MIT](package/plugins/NativeSpectator/Steamworks.NET-LICENSE.txt) |
| NVorbis 0.10.5，Andrew Ward，原 DLL 内嵌的独立音频解码依赖 | [MIT](package/plugins/NativeSpectator/NVorbis.LICENSE.forge) |
| `ForgeUI-fonts.bundle` 中的七套字体 | [随包 OFL 1.1 文件](package/plugins/NativeSpectator/fonts/) 与 ForgeCore NOTICE 的字体清单及修改说明 |
| `forge-vfx.bundle` | ForgeCore NOTICE 标为 CC0 1.0，其他素材逐项按来源核对 |

上游 NOTICE 描述的是各自的原始发行方式。当前交付物合并了多个模块，实际安装布局以 [原包说明](docs/original-README.md) 和程序集引用表为准。原说明标注上游提交 `d04dea06657cb848a0c1a2da31b08e556df14e2b`，尚未在远端核对仓库和代码差异。

GTFO、Steam 及有关商标、游戏程序和数据归各自权利人所有。本仓库不含 GTFO、Steam 原生库或 BepInEx 的本机安装副本。原包中的许可文本和署名文件必须随对应素材一起保留。
