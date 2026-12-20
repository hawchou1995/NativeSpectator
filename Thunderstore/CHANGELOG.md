# 更新日志

## 1.1.0
- NativeSpectator 0.4.2 ForgeReplay 1.1.0 兼容构建：改为依赖独立 ForgeCore 1.2.1，避免与整合版 GUID 冲突。
- 新增 HawCore 可选前置：软依赖 `HawChow.HawCore`，通过公开 Consumer API 判断握手就绪；HawCore 就绪且权威时抑制 ForgeCore 重复广播（HostSync.Send 统一门控并在新 round 清除去重表），缺失或未就绪时回退旧 ForgeCore 路径，两者皆无时安全禁用。
- 保留 ForgeCore 1.2.0/1.2.1、ForgeReplay、Steamworks.NET、NVorbis、字体 OFL 1.1 等上游许可与声明文件。
