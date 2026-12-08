# UI Agent · Unity 编辑器插件

在 Unity 内完成资源配置、AI 分析、方案审阅、Prefab 草稿生成和反馈积累。没有网页服务、Node.js、后台连接器或运行时组件依赖。

## 安装

需要 Unity 2022.3+，依赖 UGUI、TextMeshPro 与 Unity Newtonsoft JSON（UPM 自动解析）。

- 本地：Package Manager → `+` → **Add package from disk** → 选择本目录 `package.json`。
- Git：将**本目录本身**作为 Git 仓库根目录推送到你自己的仓库，再在 Package Manager → **Add package from git URL** 中填写仓库克隆地址。建议用 `#v0.1.0` 等标签固定版本。
- 若把本目录放在更大仓库的子目录中，Git URL 需要 `?path=/实际子目录#标签`。

入口：**Tools → UI Agent → 打开工作台**。此包仅 Editor 使用；不要加入游戏运行时打包清单。Package 内不要保存自己的 API Key、项目素材或任务资产。

## 首次使用

1. 点击“新建任务”，选择当前工程 Assets 内已有文件夹即可；任务名称取文件夹名，所有生成结果直接保存到该文件夹。再次选择同一文件夹会打开已有任务。任务记录自动保存在 `Assets/Editor/UIAgent/Tasks/`，无需手动选择 `.asset` 保存位置。
2. 在“任务与资源”直接指定**通用资源文件夹**和**专属资源文件夹**，无需手动新建项目配置。文件夹从 Project 面板拖入；工具设置自动保存在 Editor 目录中。
3. 选中的任务文件夹含 `Texture` 时自动使用它作为专属资源，否则先使用选中的文件夹。可调整资源目录、效果图、可选 PXCP 标注、设计尺寸和要求。字体、框架组合和规范放在“高级设置”中，可后续补充。
4. 如果标题栏、顶部资源条、返回区由项目框架负责，保持“标题 / 资源条 / 返回由框架提供”开启，并将相关框体 Prefab 放入“框架组合”列表。它们只作为外部组合上下文，不参与内容生成。活动自己的 banner、人物、倒计时、奖励和说明仍保留。
5. “模型连接”中填写接口根地址、模型 ID、协议和 Key。当前供应商配置：`https://client.dongyou.me`、`gpt-6-astra`、`Responses`。地址按供应商实际要求填写，不自动补 `/v1`。
6. “方案与生成”中点击 Agent 分析，审阅 JSON，校验保存，再生成 Prefab。也可导入其他工具生成的 JSON。
7. 在 Unity Prefab Mode 核对结果，把意见保存到“反馈经验”，再点击 Agent 分析修改。项目经验和单页反馈都可编辑、删除。

API Key 仅保存于 Unity `SessionState`，关闭编辑器后消失，也可从 `UI_AGENT_API_KEY` 环境变量读取。地址和模型保存在工程 `UserSettings/UIAgentPreferences.asset`，应加入游戏工程 `.gitignore`。首次分析会将所选效果图、标注、资源路径和 Prefab 层级摘要、规范与反馈发送给所配置的模型供应商。

## 输出与保护

每次任务自动读取插件根目录的 [TASK_RULES.md](TASK_RULES.md)。模型分析会把它加入请求指令；手动保存方案和生成 Prefab 前也检查该文件可读、非空。缺失或无效时阻止执行。分析过程中规范变化时不应用旧结果。

工作台的“查看任务规范”可以打开基础文件。“扩充项目任务规范”会创建或打开当前工程 `ProjectSettings/UIAgentRules.md`；该文件每次自动追加读取，无需拖入配置。项目长期规则推荐写在此处，避免修改 Git Package 缓存后被更新覆盖。通用规则则修改插件源仓库的 TASK_RULES.md 并随版本发布。

每次生成同时保存 `task-rules.md` 规范快照。新增文字条款会影响下次模型分析，不会自动转成代码检查；结构、路径等硬约束仍由生成器校验，视觉和业务条款需人工验收。

- 只使用你明确指定的通用/专属资源；不扫描整个硬盘，不复制公共 Prefab。
- 拆分 Prefab、`plan.json`、`task-rules.md` 和生成说明直接保存在所选 Assets 文件夹，不再创建额外输出子目录。任一同名文件已存在时，本批所有结果统一添加时间和唯一编号后缀，不覆盖现有文件。
- 资源校验在生成前完成。未匹配的图片保留 Image 并留空 Sprite；未匹配的公共 Prefab 保留同名容器和子节点；字体 / TextKey 缺失也保留文本并列出待补项。空资源文件夹允许生成结构草稿。不会加载指定范围之外的资源。非法父子关系、循环/前向模板引用和重复页面框架仍被拒绝。
- 框架模式过滤已指定框体及嵌套依赖，并检查框架角色与常见导航节点。不能替代人工检查任意自定义命名的图片是否表现为导航。
- 在独立预览场景搭建，不向当前场景添加节点。保存失败只回收本次新建文件，保留用户目录和原有内容。
- 请求失败、超时、取消、流式响应没有完成事件时不覆盖旧方案。分析期间修改任务/配置也会阻止旧结果应用。
- 切图需要提前按 Sprite 导入。多 Sprite 贴图方案必须带 `spriteName`。

## 多语言适配

本项目默认适配为 `Framework.Common.LanguageLabel` / `_dataID`，通过类型全名与可序列化字符串字段映射，不编译依赖游戏业务程序集。其他工程可在高级设置中修改。固定文本用真实 `textKey`；缺失时保留节点并标为待补，本地化尚未完成。纯动态内容用 `dynamic: true`。字体从工具设置取，缺失时留空，不改变 TMP 全局设置。

## 方案格式

```json
{
  "schemaVersion": 1,
  "width": 1080,
  "height": 1920,
  "notes": "说明复用依据与待接入事项",
  "prefabs": [{
    "name": "ExampleView",
    "width": 1080,
    "height": 1920,
    "nodes": [{
      "id": "node_content",
      "name": "node_content",
      "parent": "root",
      "type": "container",
      "role": "content",
      "rect": [0, 0, 1080, 1920],
      "anchor": "stretch",
      "active": true
    }]
  }]
}
```

节点类型：`container`、`image`、`text`、`prefab`、`template`。图片/Prefab 用 `asset`，多 Sprite 图片用 `spriteName`；模板用前面定义的 `template` 名称。矩形为相对父节点左上角的 `[x,y,width,height]`。锚点支持 `top-left`、`stretch`、`bottom-left`。嵌套 Prefab 保留引用；方案不能任意添加脚本或执行代码。

## 当前边界

这是可执行的首版编辑器工作台，不代表生成即达到可上线品质。支持基础布局、九宫格、TMP、多语言组件和嵌套 Prefab；尚不支持自动修改嵌套 Prefab 内部字段、自动绑定业务脚本、配置 VirtualListView、按钮事件、视觉误差自动修正或模型训练。不会自动创建 BaseUI/Logic。每次输出说明都列出待接入与验收项。

旧网页版文件在此目录外保留，仅供迁移参考，不属于这个 Git Package，也不需要运行。
