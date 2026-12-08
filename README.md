# UI Agent · Unity 编辑器插件

根据效果图、PXCP 标注和指定素材，在 Unity 内直接生成 UI Prefab。重点是父子层级清晰、资源引用正确、基础控件及引用完整，并通过所有任务共用的 [TASK_RULES.md](TASK_RULES.md) 约束生成。

这是 **Editor 工具包**。当前控件适配面向已有 `UIButton`、`VirtualListView`、`TabGroup` / `TabItem` 的项目，不包含这些运行时组件或游戏素材；安装成功不代表任意空白工程都能生成这些控件。

## 安装

Unity 2022.3 或更高版本，电脑需安装 Git。打开 **Window → Package Manager → + → Add package from git URL**，填写：

```text
https://github.com/gensisboss/Unity-UIAgent.git#v0.2.0
```

需要跟随最新源码时，可改用 `#main`；正式使用建议固定版本标签。私有仓库需要当前电脑具备仓库读取权限，不要将访问令牌写进 URL 或 Unity 包清单。

本地开发也可克隆仓库，再通过 **Add package from disk** 选择根目录的 `package.json`。同一项目只安装一份：如果之前使用了 `Assets/Editor/UIAgent/LocalPackage` 目录联接，应先移除该联接再通过 UPM 安装，保留 Tasks 和设置资产。

入口：**Tools → UI Agent → 打开工作台**。

UPM 自动解析以下依赖：

| 包 | 声明版本 |
| --- | --- |
| com.unity.ugui | 1.0.0 |
| com.unity.textmeshpro | 3.0.9 |
| com.unity.nuget.newtonsoft-json | 3.2.1 |

本包程序集只在 Editor 编译。自定义区分开发和打包清单的工程，应将本工具作为开发依赖管理。

## 项目控件依赖

以下组件由使用本包的项目提供，生成器通过完整类型名定位并配置已有序列化字段。缺少组件或字段不兼容时会明确报错，不用空节点冒充可用控件。

| 生成用途 | 项目类型 / 要求 |
| --- | --- |
| 按钮 | 全局类型 `UIButton`，继承 Unity `Button` |
| 虚拟列表 | `UI.VirtualList.VirtualListView`；字段 `_itemTemplate`、`_layoutMode`、`_cellSize`、`_cellSpacing`、`_scrollMovementType` |
| 页签组 | `Modules.Common.TabGroup`；字段 `_tabItemPrefab`、`_tabDefinitions`；支持隐藏的直接子节点作为模板 |
| 页签模板 | `Modules.Common.TabItem` 和 `UIButton`；字段 `_normalImg`、`_selectImg`、`_normalLab`、`_selectLab`、`_hideNormalImgWhenSelected` |
| 多语言 | 高级设置中指定组件类型和 TextKey 字段；当前适配 `Framework.Common.LanguageLabel` / `_dataID` |

普通 ScrollRect、Slider、Image、TMP 来自 Unity 依赖包。跨项目使用前，应核对上述适配；本包不会把原项目运行时脚本复制进新项目，也不会自动创建 BaseUI、Logic 或业务回调。

## 使用流程

1. 点击任务文件夹旁的“浏览…”，选择当前 Unity 工程 `Assets` 内已有文件夹；它也是生成文件的输出目录。重复选择会复用任务。
2. 指定通用资源与专属资源文件夹，可用系统文件夹窗口或 Project 拖拽。任务目录含 Texture 时会优先选用它。
3. 指定效果图、可选 PXCP 标注、界面要求，并在高级设置中选择 TMP 字体、页面框架和多语言约定。
4. 在“模型连接”填写兼容接口地址、模型 ID、协议及 Key。支持 Responses / Chat Completions；默认连接参数为 `https://client.dongyou.me`、`gpt-6-astra`、Responses，可按供应商要求修改，地址不会自动补 `/v1`。
5. 点击“直接生成 Prefab”，工具依次分析、校验、生成。结果直接在 Unity Prefab Mode / Hierarchy / Inspector 查看。

设计画布和普通 View 固定为 **1080 × 1920**。主界面根下为 `img` 背景与 `root` 内容两层；Item、Pop 按自身区域尺寸生成。框架提供的标题、资源条和返回区不重复生成到内容 Prefab。

## 生成规则

- 默认一个完整主界面，避免按视觉区域拆成碎片 Prefab。普通界面以 View 结尾，弹窗以 Pop 结尾，动态条目以 Item 结尾并保存到输出目录内的 Items。
- `img_` 挂 Image，`lab_` 挂 TMP，`btn_` 挂 UIButton；列表、页签、进度条挂对应组件并绑定必要引用。
- 动态列表不预置实际条目。Viewport 只保留 RectTransform 与 RectMask2D，Content 为空。
- 页签是模板例外：每个 TabGroup 下保留唯一隐藏的 `TabItem`，二者在同一 Prefab 中成对出现；组绑定本地模板，不另存页签 Item 文件。
- 节点尽量少，同位互斥状态优先用单个 Image 切换 Sprite；已有组件能力与多图片例外须核对，不凭文档声明业务已经接通。
- 图片默认使用所选 Sprite 的原始像素尺寸；明确缩放或拉伸必须提供设计依据。缺图保留白块，Sprite 留空。
- 文字必须明确字号和颜色，TMP 自动字号关闭。字体、排版、固定文案 TextKey 和视觉一致性仍需核对。
- 普通列表的公共 Item 直接引用资源，不复制；完整公共业务 Prefab 仅标注空挂载点及接入事项。页签样式可以复制成组内单个模板。
- 输出仅有 Prefab 与 Unity 的 meta，不导出 JSON、报告或规范副本。同名原位替换，保留 GUID；失败恢复本批被替换文件，只清理本批新建文件。

工作台只有“任务与资源”和“模型连接”，右上角“查看通用规范”打开 [TASK_RULES.md](TASK_RULES.md)。没有内置节点树、预览、版本记录、反馈经验或项目规范扩充功能。

## 规范与本机数据

每次分析重新读取 TASK_RULES.md，生成前检查其可读且非空；分析期间规范或任务配置改变时不应用旧结果。新增自然语言规则影响下次模型分析，不会自动变成代码校验器。

长期修改通用规范应在源码仓库维护并发布新版；不要依赖直接编辑 `Library/PackageCache`，UPM 更新可能覆盖缓存。开发规范时可使用本地克隆安装。

API Key 只保存于 Unity SessionState，编辑器关闭后消失，也可从 `UI_AGENT_API_KEY` 环境变量读取。包中不包含 Key。连接参数保存在工程 `UserSettings/UIAgentPreferences.asset`，内部任务及设置保存在 `Assets/Editor/UIAgent/`。

建议将以下内容加入使用项目的 `.gitignore`，实际生成结果是否提交由项目自己决定：

```gitignore
/Assets/Editor/UIAgent/
/Assets/Editor/UIAgent.meta
/UserSettings/UIAgentPreferences.asset
/UserSettings/UIAgentPreferences.asset.meta
```

分析时会把所选效果图、标注、资源路径、Prefab 层级摘要、规则和界面要求发送给配置的模型供应商。任务中的这些本机数据不随插件仓库发布。

## 验证与边界

已在 Tuanjie 1.8.1 / Unity 2022.3.62t3 项目中实际编译，并验证同名覆盖、失败恢复、资源边界、基础控件引用、TabGroup 本地模板、Viewport 结构等行为，详见 [VERIFICATION.md](VERIFICATION.md)。

生成器不自动完成业务数据、协议、按钮事件、红点或运行时回收逻辑；生成成功也不代表视觉或 Draw Call 已验收。尚未完成独立空白 Unity 工程的 Git 安装与全流程验证。

更新内容见 [CHANGELOG.md](CHANGELOG.md)。
