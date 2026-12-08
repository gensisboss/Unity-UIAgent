# 验证记录

## GitHub UPM 发布准备（0.2.0 / 2026-12-08）

包根目录包含 package.json、Editor-only asmdef、源码、Unity meta 和共享规范。静态检查确认清单可解析、包标识/版本正确、Unity 资源 meta 齐全且 GUID 不重复；git diff --check 通过。工作区源码及既有 Git 历史中的常见 API Key、GitHub token、私钥和硬编码凭据模式扫描未命中。发布范围仅插件源码和文档，不含游戏任务、设置、素材或生成 Prefab。

插件核心代码已在上述实际 Editor 环境编译与生成验证；本次发布准备只调整包清单及文档，没有修改游戏工程的包依赖，也没有执行独立空白工程 Git 安装验收。当前项目继续使用本地联接，安装 Git 包前须避免重复加载同一程序集。

发布检查发现团结引擎原有 meta 使用编码 GUID。通过当前 Editor 的 AssetDatabase 读取 19 份现有 meta 对应的真实 GUID，将现有 GUID 字段规范为标准 Unity 的 32 位十六进制格式，再同步导入并逐项确认资源身份未改变、规范可读。静态复核全部 GUID 格式和唯一性通过；未手工新建 meta。临时转换验证脚本、meta 与结果文件均已清理。

## TabGroup 与本地 TabItem 成对生成（2026-12-08）

TASK_RULES 1.23 明确页签模板例外：每个 TabGroup 的直接子级只有一个隐藏 TabItem，绑定本地节点，不另存 Item 文件。生成器支持声明 tab-item 及模板内状态引用，也支持从允许资源复制已核实样式到组内；禁止缺模板、多模板、孤立 TabItem、外部来源和本地定义混用。

无可调用的 Unity MCP，使用实际 Editor 编译和临时 Editor 脚本验证通过：本地声明模板的 UIButton/TabItem 与状态引用正确；四类非法结构被拒绝；正式生成器重新生成当前 WeekTask View 与任务 Item，TabGroup 下的单个隐藏 TabItem 来自已核实 DayTab 样式，模板引用与状态引用均在输出 Prefab 内；输出文件集合和 GUID 不变，手工参考资源字节不变，无 Missing Script，三处 Viewport 继续仅有 RectTransform + RectMask2D。已重新打开 Prefab 并在 Inspector 确认 TabItem 与 UIButton。临时脚本、meta 与结果已清理。未运行业务数据注册、页签点击或布局适配验收。

## Viewport 仅使用 RectMask2D（2026-12-08）

按用户要求移除生成器默认给 Viewport 添加的透明 Image，RectMask2D 不再伴随 CanvasRenderer。通用规范更新至 1.22，替代下方 1.21 的透明拖动图约定。当前无可调用的 Unity MCP，采用实际 Editor 编译及临时 Editor 脚本，通过正式生成器同名重新生成 UITestPrefab/WeekTaskView 与 Items/WeekTaskTaskItem。检查三处 ScrollRect 的 Viewport 均只有 RectTransform 与 RectMask2D，Content/Viewport 引用有效，GUID 保持不变。重新打开当前 Prefab 并在 Inspector 确认 Image/CanvasRenderer 消失。临时脚本、meta 与结果文件已清理；未验证运行时拖动交互。

## 命名与组件契约（2026-12-08）

通过实际 Editor 抽样检查 Assets/Res/UI 下 139 个成品 Prefab、5617 个节点，补充核对 WeekTask、CommonTab 及相关组件序列化字段。命名、组件、模板引用和历史例外汇总至 TASK_RULES 1.21。以下历史记录中的“列表/页签仅为空节点”已由本次真实控件生成替代。

当前会话没有可调用的 Unity MCP，使用实际 Tuanjie Editor 编译及临时 Editor 验证脚本。18:02 插件程序集编译完成，专项验证 PASS：拒绝前缀对应空节点和非法 Slider.fill 引用；正式生成器原位重建 WeekTask/UITestPrefab 下 View 与 Items/WeekTaskTaskItem，保留 GUID，输出文件集合不变；VirtualListView 与 ScrollRect、裁切 Viewport、空 Content、独立 Item/公共 AllTypeItem 模板引用均正确；TabGroup 与布局组件绑定已核实的 DayTab 模板，无预置页签；按钮带 UIButton；两处 Slider 在 0、0.5、1 时实际填充宽度正确；无 Missing Script。

手工参考 WeekTask/Prefab/WeekTaskView.prefab 字节保持不变。任务资源范围明确补充上述已核实模板，按新规则更新当前内部方案再调用正式生成器，未直接修补输出 Prefab。临时脚本、meta、抽样与测试结果文件均已清理。没有额外请求模型；未执行运行态业务绑定、视觉一致性验收或 Draw Call 实测。

## 本地忽略接入（2026-12-08）

游戏工程 .gitignore 排除 Assets/Editor/UIAgent 及 meta、UserSettings 配置、ProjectSettings 扩展文件、工具说明、当前 WeekTask/UITestPrefab 测试输出及旧草稿目录。git check-ignore 验证命中，git ls-files 确认这些目标均未被跟踪。未使用 skip-worktree 或忽略整个共享包清单。

CurrentMaximizeLayout.dwlt 已被跟踪且包含 UIAgent 窗口与本机输出路径，将该本地布局加入忽略并使用 git rm --cached 取消跟踪，文件仍保留在磁盘。该取消跟踪表现为暂存删除，未提交；其他用户业务改动保持原样。

Assets/Editor/UIAgent/LocalPackage 为指向外部源码的本地目录联接。删除日常 manifest 中仅本地的 UIAgent 注册，release 原本没有该依赖，两份清单均无 UIAgent；lock 由 Unity 自动刷新恢复，无手改。移除共享 AGENTS 与指南中的本地工具登记，保留其他项目规范。

无可调用的 Unity MCP；实际 Tuanjie Editor 于17:44重新编译。临时 Editor 检查确认程序集已从 Assets 接入、无 UPM 包注册、共享规则可读、既有任务/配置/输出引用有效。临时脚本、meta 与结果均已清理。未生成业务资源，未执行 commit 或 push。

## 文字显式样式与图片默认原尺寸（2026-12-08）

无可调用的 Unity MCP，使用实际 Tuanjie Editor 编译和临时 Editor 检查。17:37 插件编译及专项验证通过：64×32 Sprite（PPU=200）生成尺寸仍为64×32，位置保持、单位缩放且不随父级拉伸；有设计依据的 layout 保留128×64；缺图仍按设计矩形显示白块；TMP 实际序列化27.5字号和 #12345680 RGBA，关闭自动字号。缺字号、缺颜色、缩放无依据和非法尺寸模式均被校验拒绝。

临时脚本、测试图片、Prefab、测试目录、meta 与结果文件已清理。未请求模型、未重新生成业务 Prefab；测试证明参数和尺寸写入行为，不代表已自动识别或验证效果图像素级一致。字体/字重/间距等视觉对应仍按通用规范逐项核对。

## 固定通用设计尺寸（2026-12-08）

TASK_RULES 1.18 固定画布和普通 View 为 1080 × 1920。移除任务设计尺寸字段和输入项，模型请求及生成校验使用同一组常量，Item/Pop/独立组件仍允许局部尺寸。源码检索确认无 designSize 旧字段引用，git diff --check 通过。无可调用的 Unity MCP，实际 Tuanjie Editor 于 17:32 编译插件程序集并完成重载；此次未请求模型或重生成业务 Prefab，未新增临时验证文件。

## 移除反馈经验（2026-12-08）

移除反馈页、保存与编辑入口、任务 feedback / 配置 memories 字段，以及模型请求中的 feedback / projectMemories。工作台仅保留任务与资源、模型连接；原反馈页索引回到任务与资源。README 与 TASK_RULES 1.17 同步说明使用界面要求和通用规范。

无可调用的 Unity MCP，实际 Tuanjie Editor 于 17:30 重新编译插件程序集并完成重载；源码检索无旧功能引用，git diff --check 通过。此次未调用模型、未重新生成业务 Prefab，也未新增临时测试文件。

## 一键直接生成与移除内置节点编辑（2026-12-08）

无可调用的 Unity MCP，使用实际 Tuanjie Editor 编译、临时 Editor 脚本与 Editor.log。17:25 插件编译通过；通过工作台接收完整响应后的同一 GenerateResponse 入口执行验证：自动生成 View 和 Items 内的 Item、成功后保存内部上下文并定位输出、输出仅有 Prefab/meta、同名更新保留 GUID、动态容器无预置条目。非法响应被拒绝且原 Prefab 字节与上下文不变。已移除节点树、属性编辑与效果预览类型。

临时脚本、meta、结果和测试目录已清理。本次使用构造的完整模型响应验证落盘链路，没有额外请求模型服务，没有重生成用户业务 Prefab。取消、超时和配置变化仍沿用生成前的既有保护。未宣称本次完成供应商实连或视觉验收。

## 通用规范入口、View 分层与同名替换（2026-12-08）

当前会话无可调用的 Unity MCP，使用实际 Tuanjie Editor 编译、临时 Editor 验证脚本与 Editor.log。插件程序集于 17:17 编译完成，验证通过：同名生成实际改变内容且保留 GUID/meta；模拟第二个文件生成失败后，前一个文件原始字节恢复，新增 Items 目录与 meta 清理。

按共享规范修改当前声明式方案，再调用正式生成器覆盖 `Assets/Res/UI/WeekTask/UITestPrefab/WeekTaskView.prefab` 与 `Items/WeekTaskTaskItem.prefab`，未直接修补已有 Prefab 节点。验证 View 顶层仅有 img/root、旧结构被校验拒绝、规律集合和通用组件挂载点为空、节点路径完整、无 Missing Script、缺图为白块，两份资源 GUID 保留且输出文件集合不变。未改动 WeekTask/Prefab 手工参考资源。

移除版本记录页、历史方案追加与项目规范扩充入口；源码检查无残留调用，当前任务已由 Editor 保存。实际窗口已显示右上角“查看通用规范”，它指向所有任务共用的 TASK_RULES.md。临时脚本、meta、结果文件与测试目录均已清理。

创建 TMP 组件时 Editor 报告默认 LiberationSans 缺失警告；最终两份 Prefab 的全部文本均已序列化配置字体引用。本次没有重新请求模型供应商，未执行视觉验收、运行态业务接入或 Draw Call 实测。下方为旧版本验证记录，历史描述不代表当前功能。

## 规律集合空承载容器（2026-12-08）

无可调用的 Unity MCP，使用实际 Tuanjie Editor 编译、生成及临时 Editor 检查。按 TASK_RULES 1.12 修订当前 WeekTask 方案，六个奖励档位挂载点及单档高亮节点替换为 node_progress/list_milestone_rewards。新生成主界面确认该节点仅含 RectTransform、没有子节点；旧逐项节点不存在。本批仅输出主界面与 Items 内任务行两份 Prefab，缺图保持白块，无 Missing Script。工作台草稿和版本记录同步更新。临时脚本、meta 和结果文件已清理。未执行运行态配置生成、视觉验收或 Draw Call 实测。

## 层级职责、拆分边界与通用组件仅标注（2026-12-08）

静态检查用户完成的 WeekTaskView、WeekChest、Item/WeekGiftItem 及对应 UI / 组件绑定，将主界面内部区域、完整功能组件与完整动态条目的拆分边界写入 TASK_RULES 1.9。没有修改这些参考 Prefab。

当前会话无可调用的 Unity MCP，使用实际 Tuanjie Editor 编译与临时 Editor 验证脚本。6 项检查通过：通用组件仅输出空 RectTransform 挂载点、输出依赖中不含该通用 Prefab、普通图片 Sprite 绑定保留、节点树包含组件标注、生成说明包含完整挂载路径与性能未实测声明、通用组件下展开内部节点被拒绝。临时生成目录已自动回收，临时脚本、meta 与结果文件已清理。

该行为替代早期直接实例化外部通用 Prefab 的做法；原有方案需重新分析以应用新的拆分要求。未重复调用模型供应商，未对生成方案进行视觉验收，未实测 Draw Call、批次或 Overdraw；相关规范属于设计约束与人工性能验收项。

## 动态 Item 不预置实例（2026-12-08）

未提供可调用的 Unity MCP，使用实际 Editor 编译及临时 Editor 验证脚本。4 项检查通过：独立 Item 内部节点及空列表容器保留、显示的动态 Item 模板实例被拒绝、隐藏的动态 Item 模板实例同样被拒绝、普通静态模板仍可引用。临时脚本、meta 和结果文件已清理。节点用途前缀及公共动态 Item 的语义识别仍属于模型约束与人工审阅，不声称由此前缀表自动绑定组件。

## 选中节点效果预览（2026-12-08）

当前会话无可调用的 Unity MCP，使用实际 Tuanjie Editor 编译、Editor.log 与临时 Editor 脚本验证。修正 UGUI 不向 Preview 类型相机绘制的问题后，独立预览场景使用 Game 类型相机，实际渲染七日任务背景图片并检查像素内容；检查资源范围加载、选中节点尺寸、缺失资源占位提示、释放预览对象和用户场景数量不变。实际工作台截图确认 WeekTaskTaskItem 的组合内容显示在右侧，并显示输出路径 `Assets/Res/UI/WeekTask/UITestPrefab`。临时脚本、meta、测试图片和结果文件已清理。

当前只预览支持的静态绘制组件，不代表业务脚本、动态布局、自定义特效或所有字体与材质已经视觉验收。

## 节点树编辑与 Item 目录（2026-12-08）

当前会话未提供可调用的 Unity MCP，使用实际 Tuanjie Editor 编译、临时 Editor 验证脚本与 Editor.log。程序集编译通过；实际界面确认显示节点树及右侧坐标、尺寸、父级和排序面板。

14 项检查通过：Item 目录分流、跨目录嵌套引用、仅 Item 冲突触发整批后缀、后缀批次嵌套引用、已有资源及 Items 目录保留、旧方案兼容且无 Item 不建空目录、不导出 JSON、携子树改父级、拒绝循环、移至根级、同级排序、生成后的真实层级、生成后的坐标及尺寸、节点树说明内容。测试资产、临时脚本及其 meta 已清理。未重复调用模型供应商；拖放与撤销的完整人工交互回归尚未执行。

该版本以 `节点树.md` 替代额外导出的方案 JSON，Item Prefab 保存到所选文件夹的 `Items/`，其余结果仍在所选目录。已有历史方案可直接显示为树；旧方案的 Item 类型需手动勾选或重新分析，不凭名称自动判定。

## 文件夹任务与缺失资源占位（2026-12-08）

当前 Unity Editor 实际编译通过，21 项专项验证通过：已有文件夹创建 / 复用任务、目录边界、Texture 自动识别、空资源范围、缺图与缺 Prefab 留空、子节点与文本保留、待补项说明、全部结果直接写入所选目录、规范快照、同名批次统一后缀及嵌套引用、模拟生成失败只回收新增文件、框架节点仍被拒绝。临时验证脚本和测试资源已清理。

该版本替代首版“独立输出子目录”和“资源缺失阻止生成”的行为；占位结果仍需补齐资源、功能与视觉验收。

## 任务规范扩展（2026-12-08）

Unity Editor 实际编译通过，并完成 8 项专项检查：UPM 路径解析与规范加载、缺失 / 空白文件阻止执行、UTF-8 中文读取、修改后即时读取、无效编码拒绝、真实 Prefab 输出保存规范快照、生成说明引用快照。专项临时脚本与测试资源在验证后清理。两种模型协议的请求构造均检查为包含必读规范；此次未重复发起供应商付费调用。

新增自然语言规则作为模型约束，未声称所有规则均可被生成器自动验证。

## 插件首版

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
