# 更新日志

## 1.1.1
- 改为将 HawCore 1.0.0 作为必需前置，HawCore 缺失时不再回退到 ForgeCore。
- 移除 ForgeCore 外部硬依赖构建入口。NativeSpectator 使用私有 Core 入口和 Harmony ID，已安装 ForgeCore 时可共存。
- 发布包改为整合构建，保留回放、界面、音频、视觉资源和原有许可文件。

## 1.1.0
- NativeSpectator 0.4.2 ForgeReplay 1.1.0 兼容构建：改为依赖独立 ForgeCore 1.2.1，避免与整合版 GUID 冲突。
- 新增 HawCore 可选前置：软依赖 `HawChow.HawCore`，通过公开 Consumer API 判断握手就绪；HawCore 就绪且权威时抑制 ForgeCore 重复广播（HostSync.Send 统一门控并在新 round 清除去重表），缺失或未就绪时回退旧 ForgeCore 路径，两者皆无时安全禁用。
- 保留 ForgeCore 1.2.0/1.2.1、ForgeReplay、Steamworks.NET、NVorbis、字体 OFL 1.1 等上游许可与声明文件。
