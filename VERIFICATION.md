# 验证记录

2026-12-08，在现有游戏工程的 Tuanjie 1.8.1 / Unity 2022.3.62t3 Editor 中验证。

- 本地 UPM 导入和 `Dongyou.UIAgent.Editor` 程序集编译成功。
- 实际创建两个相互引用的拆分 Prefab，确认 TMP 字体、嵌套引用与场景隔离，随后清理测试资产。
- 真实七日任务 PXCP 解析通过。
- 验证资源白名单、框架过滤、根尺寸归一化、模板依赖、缺失父节点、TextKey 与输出路径限制。
- 验证框架返回节点、标题角色及未授权框体资源均被拒绝，生成 Prefab 依赖中没有 UIPageFrame。
- 验证 Responses SSE 完成事件；缺少完成事件的连接被拒绝，不接受半成品。
- 通过 Unity C# 客户端直接请求 `https://client.dongyou.me` 的 `gpt-6-astra`，收到结构化方案并通过校验。测试仅请求一个简单容器，不代表复杂界面的视觉品质。

以上 19 项检查通过。未提供可调用的 Unity MCP，使用实际 Editor 导入、临时 Editor 验证脚本和 Editor.log。临时脚本、测试 Prefab 与对应 meta 已清理。

未验证：Chat Completions 供应商实连、独立标准 Unity 发行版、不同设备比例、自动运行态业务接入、视觉误差或远程 Git 服务器安装。当前使用本地 Package，尚未发布远程仓库。
