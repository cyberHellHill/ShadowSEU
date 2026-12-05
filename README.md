# 影迹·东南 v18.3

Unity 3D 校园探索项目。玩家可以分离影子，指示它独自前往礼堂入口或舞台，观察后返回汇报。

## Windows 直接试玩

解压整个 GitHub 下载包，再双击根目录的 **离线参观.cmd**。首次启动会把随附的 v18.3 试玩程序解压到 `Builds/Offline-v18.3`，然后自动打开。试玩无需 Unity、Git LFS 或 API Key。

## 打开工程

1. 安装 Git LFS，克隆仓库后在根目录运行 `git lfs pull`，下载模型和校园数据。
2. 在 Unity Hub 安装 `6000.3.27f2`，通过「从磁盘添加」打开 `ShadowSEU` 目录。
3. 在 Unity 中打开 `Assets/Scenes/Auditorium.unity`，点 **Play**。用 WASD 移动、Shift 分离或收回影子、X 指示影子查看准星位置、T 输入指令。

## 调试 DeepSeek 对话

校园探索和常用影子指令可以离线体验。需要测试联网对话时，安装 .NET 10 SDK，把自己的 DeepSeek API Key 单独一行写入桌面的 `API key.txt`。从仓库根目录启动中继，保持窗口运行，再回 Unity 按 T 发送消息。

```powershell
dotnet run --project .\DialogueRelay\DialogueRelay.csproj -- --relay-only
```

中继也支持 `DEEPSEEK_API_KEY` 和 `DEEPSEEK_API_KEY_FILE`。密钥请保存在本机。

## 开发资料

- `ShadowSEU/` 包含 Unity 代码、场景、模型和项目设置。
- `DialogueRelay/` 包含本机 DeepSeek 转发服务。
- `ArtSource/` 包含可编辑的 Blender 和角色源素材。
- [v18.3 试玩说明](Docs/影子真实执行-v18.3.md)记录操作和影子行为。
- [人物重制说明](Docs/人物重制说明.md)和[素材来源](Docs/素材来源.md)记录素材出处。

在 Unity 安装 Windows 构建支持模块后，可通过 **ShadowSEU → Build Windows Prototype** 生成 `Builds/Windows` 下的试玩程序。

