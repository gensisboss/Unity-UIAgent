# UI Agent · Unity 编辑器插件

在 Unity 内完成资源配置、AI 分析、方案审阅、Prefab 草稿生成和反馈积累。没有网页服务、Node.js、后台连接器或运行时组件依赖。

## 安装

需要 Unity 2022.3+，依赖 UGUI、TextMeshPro 与 Unity Newtonsoft JSON（UPM 自动解析）。

- 本地：Package Manager → `+` → **Add package from disk** → 选择本目录 `package.json`。
- Git：将**本目录本身**作为 Git 仓库根目录推送到你自己的仓库，再在 Package Manager → **Add package from git URL** 中填写仓库克隆地址。建议用 `#v0.1.0` 等标签固定版本。
- 若把本目录放在更大仓库的子目录中，Git URL 需要 `?path=/实际子目录#标签`。

入口：**Tools → UI Agent → 打开工作台**。此包仅 Editor 使用；不要加入游戏运行时打包清单。Package 内不要保存自己的 API Key、项目素材或任务资产。

## 首次使用

1. 点击“新建项目配置”和“新建任务”，建议保存在 `Assets/Editor/UIAgent/`。一个项目配置可供多个任务共用。
2. 在“任务与资源”中设置项目配置：通用资源文件夹或单个 Prefab、TMP 字体、默认输出文件夹、项目规范。文件夹直接从 Project 面板拖入。
3. 给当前任务设置专属资源（如 `WeekTask/Texture`）、效果图、可选 PXCP 标注、设计尺寸、要求，以及可覆盖默认值的输出文件夹。
4. 如果标题栏、顶部资源条、返回区由项目框架负责，保持“标题 / 资源条 / 返回由框架提供”开启，并将相关框体 Prefab 放入“框架组合”列表。它们只作为外部组合上下文，不参与内容生成。活动自己的 banner、人物、倒计时、奖励和说明仍保留。
5. “模型连接”中填写接口根地址、模型 ID、协议和 Key。当前供应商配置：`https://client.dongyou.me`、`gpt-6-astra`、`Responses`。地址按供应商实际要求填写，不自动补 `/v1`。
6. “方案与生成”中点击 Agent 分析，审阅 JSON，校验保存，再生成 Prefab。也可导入其他工具生成的 JSON。
7. 在 Unity Prefab Mode 核对结果，把意见保存到“反馈经验”，再点击 Agent 分析修改。项目经验和单页反馈都可编辑、删除。

API Key 仅保存于 Unity `SessionState`，关闭编辑器后消失，也可从 `UI_AGENT_API_KEY` 环境变量读取。地址和模型保存在工程 `UserSettings/UIAgentPreferences.asset`，应加入游戏工程 `.gitignore`。首次分析会将所选效果图、标注、资源路径和 Prefab 层级摘要、规范与反馈发送给所配置的模型供应商。

## 输出与保护

- 只使用你明确指定的通用/专属资源；不扫描整个硬盘，不复制公共 Prefab。
- 输出只在所选 Assets 文件夹的 `UIAgentDrafts/时间_唯一编号/` 下，含拆分 Prefab、`plan.json` 和生成说明。每次新建目录，不覆盖现有业务 Prefab。
- 资源校验在生成前完成。拒绝未授权路径、非法父子关系、循环/前向模板引用、无效 Sprite、缺失字体和固定文本缺少 TextKey。
- 框架模式过滤已指定框体及嵌套依赖，并检查框架角色与常见导航节点。不能替代人工检查任意自定义命名的图片是否表现为导航。
- 在独立预览场景搭建，不向当前场景添加节点。保存失败只回收本次生成目录。
- 请求失败、超时、取消、流式响应没有完成事件时不覆盖旧方案。分析期间修改任务/配置也会阻止旧结果应用。
- 切图需要提前按 Sprite 导入。多 Sprite 贴图方案必须带 `spriteName`。

## 多语言适配

本项目默认配置为 `Framework.Common.LanguageLabel` / `_dataID`，通过类型全名与可序列化字符串字段映射，不编译依赖游戏业务程序集。其他工程在项目配置中修改对应名称。固定文本必须填写真实 `textKey`；纯动态内容用 `dynamic: true`。字体从项目配置取，不改变 TMP 全局设置。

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
