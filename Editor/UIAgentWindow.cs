using System;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    public sealed class UIAgentWindow : EditorWindow
    {
        UIAgentTask task;
        Vector2 scroll;
        int tab;
        string planText = "";
        string feedbackText = "";
        string status = "新建任务时选择已有文件夹，配置资源后开始。";
        bool projectFeedback;
        bool advanced;
        bool busy;
        CancellationTokenSource cancellation;
        Texture2D preview;
        string previewPath;
        string SessionKey => "Dongyou.UIAgent.Key." + Hash128.Compute(Application.dataPath);

        [MenuItem("Tools/UI Agent/打开工作台")]
        public static void Open()
        {
            GetWindow<UIAgentWindow>("UI Agent").minSize = new Vector2(620, 560);
        }

        void OnEnable()
        {
            string path = AssetDatabase.GUIDToAssetPath(UIAgentPreferences.instance.lastTaskGuid ?? "");
            SelectTask(AssetDatabase.LoadAssetAtPath<UIAgentTask>(path));
            AssemblyReloadEvents.beforeAssemblyReload += Cancel;
            EditorApplication.playModeStateChanged += PlayModeChanged;
        }

        void OnDisable()
        {
            Cancel();
            AssemblyReloadEvents.beforeAssemblyReload -= Cancel;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            if (preview != null) DestroyImmediate(preview);
        }

        void PlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) Cancel();
        }

        void Cancel() { cancellation?.Cancel(); }

        void SelectTask(UIAgentTask value)
        {
            task = value;
            if (task != null) UIAgentTasks.EnsureSettings(task);
            planText = task != null ? task.currentPlan ?? "" : "";
            UIAgentPreferences.instance.lastTaskGuid = task != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(task)) : "";
            UIAgentPreferences.instance.Persist();
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("UI Agent · 界面拼接", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("指定资源 → 分析方案 → 审阅生成 → 保存反馈", EditorStyles.miniLabel);
            using (new EditorGUI.DisabledScope(busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var currentFolder = task != null ? (task.taskFolder != null ? task.taskFolder : task.outputFolder) : null;
                    var selected = (DefaultAsset)EditorGUILayout.ObjectField("任务文件夹", currentFolder, typeof(DefaultAsset), false);
                    if (selected != currentFolder) Guard(() =>
                    {
                        if (selected == null) { SelectTask(null); return; }
                        SelectTask(UIAgentTasks.OpenFolder(AssetDatabase.GetAssetPath(selected), task != null ? task.profile : null));
                        tab = 0;
                    });
                    if (GUILayout.Button("新建任务", GUILayout.Width(88))) Guard(CreateTask);
                }
            }
            tab = GUILayout.Toolbar(tab, new[] { "任务与资源", "模型连接", "方案与生成", "反馈经验", "版本记录" });
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("查看任务规范")) Guard(UIAgentRules.OpenBase);
                if (GUILayout.Button("扩充项目任务规范")) Guard(UIAgentRules.OpenProject);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUI.DisabledScope(busy))
            {
                if (tab == 1) DrawConnection();
                else if (task == null) EditorGUILayout.HelpBox("点击新建任务，选择已有文件夹即可。该文件夹用于保存本次生成的所有结果。", MessageType.Info);
                else if (tab == 0) DrawTask();
                else if (tab == 2) DrawPlan();
                else if (tab == 3) DrawFeedback();
                else DrawHistory();
            }
            EditorGUILayout.EndScrollView();
            if (busy)
            {
                EditorGUILayout.HelpBox("模型正在分析，最长等待 5 分钟。取消、进入 Play Mode 或脚本重载不会应用半成品方案。", MessageType.Info);
                if (GUILayout.Button("取消本次分析")) Cancel();
            }
            EditorGUILayout.HelpBox(status, MessageType.None);
        }

        void CreateTask()
        {
            string selected = AssetDatabase.GetAssetPath(Selection.activeObject);
            string initial = AssetDatabase.IsValidFolder(selected) ? Path.GetFullPath(selected) : Application.dataPath;
            string path = EditorUtility.OpenFolderPanel("选择已有任务文件夹（所有生成结果保存到此处）", initial, "");
            if (string.IsNullOrEmpty(path)) return;
            string folder = UIAgentTasks.AssetFolder(path);
            SelectTask(UIAgentTasks.OpenFolder(folder, task != null ? task.profile : null));
            tab = 0;
            status = "已关联任务文件夹：" + folder + "。再次选择同一文件夹会打开原任务。";
        }

        static void Field(SerializedObject so, string name, string label)
        {
            EditorGUILayout.PropertyField(so.FindProperty(name), new GUIContent(label), true);
        }

        void DrawTask()
        {
            var so = new SerializedObject(task);
            so.Update();
            Field(so, "interfaceName", "界面名称");
            if (task.taskFolder != null) EditorGUILayout.LabelField("关联文件夹", AssetDatabase.GetAssetPath(task.taskFolder));
            FolderField(new SerializedObject(task.profile), "commonResources", "通用资源文件夹");
            FolderField(so, "exclusiveResources", "专属资源文件夹");
            Field(so, "outputFolder", "所有生成结果保存到");
            Field(so, "designSize", "设计尺寸");
            Field(so, "frameworkProvidesNavigation", "标题 / 资源条 / 返回由框架提供");
            Field(so, "requirements", "界面要求");
            if (so.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
            EditorGUILayout.Space();
            FilePicker("效果图 PNG / JPG", task.referenceImage, "png,jpg,jpeg", value => task.referenceImage = value);
            FilePicker("标注 PXCP（可选）", task.annotationFile, "pxcp", value => task.annotationFile = value);
            DrawPreview();
            if (task.profile != null)
            {
                EditorGUILayout.Space();
                advanced = EditorGUILayout.Foldout(advanced, "高级设置（字体、框架与规范）", true);
                if (advanced)
                {
                var profile = new SerializedObject(task.profile);
                profile.Update();
                Field(profile, "frameworkPrefabs", "框架组合（不生成进内容）");
                Field(profile, "font", "TMP 字体（可稍后补齐）");
                Field(profile, "projectRules", "项目规范 / 公共组件约定");
                Field(profile, "ruleDocuments", "规范文档");
                Field(profile, "languageComponent", "多语言组件类型全名");
                Field(profile, "languageKeyField", "多语言 Key 字段名");
                if (profile.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
                }
            }
            EditorGUILayout.HelpBox("只扫描指定文件夹；找不到资源时保留节点并留空引用，生成说明会列出待补资源。框架提供的标题栏和返回区仍不生成。", MessageType.Info);
            if (GUILayout.Button("检查资源与输出目录")) Guard(() =>
            {
                var catalog = Collect(task);
                string output = OutputFolder(task);
                ReadAnnotation(task.annotationFile);
                status = $"找到 {catalog.entries.Count} 项可用资源；所有生成结果直接保存到：{output}。";
            });
        }

        static void FolderField(SerializedObject so, string property, string label)
        {
            var entries = so.FindProperty(property);
            var current = entries.arraySize > 0 ? entries.GetArrayElementAtIndex(0).objectReferenceValue as DefaultAsset : null;
            EditorGUI.BeginChangeCheck();
            var next = (DefaultAsset)EditorGUILayout.ObjectField(label, current, typeof(DefaultAsset), false);
            if (!EditorGUI.EndChangeCheck()) return;
            if (next != null && !AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(next))) return;
            entries.arraySize = next != null ? 1 : 0;
            if (next != null) entries.GetArrayElementAtIndex(0).objectReferenceValue = next;
            if (so.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
        }

        void FilePicker(string label, string value, string extensions, Action<string> set)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(155));
                EditorGUILayout.SelectableLabel(value ?? "", EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                if (GUILayout.Button("选择", GUILayout.Width(50)))
                {
                    string selected = EditorUtility.OpenFilePanelWithFilters(label, "", new[] { label, extensions });
                    if (!string.IsNullOrEmpty(selected))
                    {
                        Undo.RecordObject(task, "设置 UI Agent 素材");
                        set(selected);
                        EditorUtility.SetDirty(task);
                        AssetDatabase.SaveAssets();
                    }
                }
                if (GUILayout.Button("清空", GUILayout.Width(50)))
                {
                    Undo.RecordObject(task, "移除 UI Agent 素材");
                    set("");
                    EditorUtility.SetDirty(task);
                    AssetDatabase.SaveAssets();
                }
            }
        }

        void DrawPreview()
        {
            if (previewPath != task.referenceImage)
            {
                previewPath = task.referenceImage;
                if (preview != null) DestroyImmediate(preview);
                preview = null;
                if (File.Exists(previewPath) && new FileInfo(previewPath).Length < 20 * 1024 * 1024)
                {
                    preview = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
                    if (!preview.LoadImage(File.ReadAllBytes(previewPath))) { DestroyImmediate(preview); preview = null; }
                }
            }
            if (preview != null) GUI.DrawTexture(GUILayoutUtility.GetRect(100, 240, GUILayout.ExpandWidth(true)), preview, ScaleMode.ScaleToFit);
        }

        void DrawConnection()
        {
            var prefs = UIAgentPreferences.instance;
            EditorGUI.BeginChangeCheck();
            prefs.baseUrl = EditorGUILayout.TextField("接口根地址", prefs.baseUrl);
            prefs.model = EditorGUILayout.TextField("模型 ID", prefs.model);
            prefs.responses = EditorGUILayout.Popup("接口协议", prefs.responses ? 0 : 1, new[] { "Responses", "Chat Completions" }) == 0;
            if (EditorGUI.EndChangeCheck()) prefs.Persist();
            string key = SessionState.GetString(SessionKey, "");
            string next = EditorGUILayout.PasswordField("API Key", key);
            if (next != key) SessionState.SetString(SessionKey, next);
            EditorGUILayout.HelpBox("Key 仅保留在本次 Unity 会话中，脚本重载可保留，关闭编辑器后需重填。也可使用 UI_AGENT_API_KEY 环境变量。Key 不写入 Package、配置资产或 Git。", MessageType.Info);
            EditorGUILayout.HelpBox("当前供应商：地址 https://client.dongyou.me，模型 ID gpt-6-astra，协议 Responses。其他供应商按其真实 API 地址填写（如需 /v1 请包含在地址中）。", MessageType.None);
            if (GUILayout.Button("清除会话 Key")) SessionState.EraseString(SessionKey);
        }

        void DrawPlan()
        {
            EditorGUILayout.HelpBox("生成时将所选效果图、标注、资源路径与 Prefab 层级摘要、项目规范和反馈发送给已配置的模型服务。审阅后，所有结果直接保存到指定文件夹；同名文件会自动加后缀。", MessageType.Info);
            if (GUILayout.Button("Agent 分析 / 根据反馈修改方案", GUILayout.Height(30))) Analyze();
            EditorGUILayout.LabelField("当前方案（可直接编辑 JSON）", EditorStyles.boldLabel);
            planText = EditorGUILayout.TextArea(planText, GUILayout.MinHeight(280));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("导入 JSON")) Guard(() =>
                {
                    string path = EditorUtility.OpenFilePanel("导入方案", "", "json");
                    if (string.IsNullOrEmpty(path)) return;
                    Require(new FileInfo(path).Length <= 4 * 1024 * 1024, "方案文件过大。");
                    planText = File.ReadAllText(path);
                    status = "已加载到编辑区，校验保存后才成为任务版本。";
                });
                if (GUILayout.Button("校验并保存版本")) Guard(() => SavePlan(planText, "手动编辑"));
                if (GUILayout.Button("生成 Prefab", GUILayout.Height(26))) Guard(() =>
                {
                    var plan = SavePlan(planText, "生成前校验");
                    string output = UIAgentGenerator.Generate(task, plan);
                    Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(output);
                    EditorGUIUtility.PingObject(Selection.activeObject);
                    status = "已生成 " + plan.prefabs.Length + " 个 Prefab：" + output + "。待补项 " + plan.warnings.Length + " 项，详见生成说明；尚需视觉验收和业务绑定。";
                });
            }
            if (!string.IsNullOrEmpty(task.lastOutput))
            {
                EditorGUILayout.LabelField("最近输出", task.lastOutput);
                if (GUILayout.Button("定位最近输出")) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(task.lastOutput));
            }
        }

        UIAgentPlan SavePlan(string text, string source)
        {
            UIAgentRules.Read();
            var plan = UIAgentValidator.Parse(text);
            UIAgentValidator.Validate(plan, task, Collect(task));
            string json = JsonConvert.SerializeObject(plan, Formatting.Indented);
            if (task.currentPlan != json)
            {
                Undo.RecordObject(task, "保存 UI Agent 方案");
                task.versions.Add(new UIAgentTask.PlanVersion { at = DateTime.Now.ToString("O"), source = source, json = json });
                task.currentPlan = json;
                EditorUtility.SetDirty(task);
                AssetDatabase.SaveAssets();
            }
            planText = json;
            status = "结构校验通过，当前版本 v" + task.versions.Count + "。待补项：" + plan.warnings.Length + "；缺失资源节点保留，校验不等于验收。";
            return plan;
        }

        async void Analyze()
        {
            if (busy) return;
            busy = true;
            var source = new CancellationTokenSource();
            cancellation = source;
            try
            {
                var target = task;
                Require(!EditorApplication.isPlayingOrWillChangePlaymode, "请退出运行模式。");
                var catalog = Collect(target);
                OutputFolder(target);
                Require(target.designSize.x > 0 && target.designSize.y > 0, "请填写设计尺寸。");
                Require(!string.IsNullOrEmpty(target.referenceImage) || !string.IsNullOrEmpty(target.annotationFile), "请至少选择效果图或标注。");
                string taskSnapshot = JsonUtility.ToJson(target);
                string profileSnapshot = JsonUtility.ToJson(target.profile);
                string rulesSnapshot = UIAgentRules.Read();
                string projectRulesSnapshot = Rules(target.profile);
                var context = new JObject
                {
                    ["name"] = target.interfaceName, ["width"] = target.designSize.x, ["height"] = target.designSize.y,
                    ["requirements"] = target.requirements, ["frameworkProvidesNavigation"] = target.frameworkProvidesNavigation,
                    ["frameworkPrefabs"] = new JArray(catalog.framework), ["resources"] = catalog.entries,
                    ["projectRules"] = projectRulesSnapshot, ["annotation"] = ReadAnnotation(target.annotationFile),
                    ["projectMemories"] = new JArray(target.profile.memories), ["feedback"] = new JArray(target.feedback),
                    ["previousPlan"] = target.currentPlan
                };
                string key = SessionState.GetString(SessionKey, "");
                if (string.IsNullOrEmpty(key)) key = Environment.GetEnvironmentVariable("UI_AGENT_API_KEY");
                var prefs = UIAgentPreferences.instance;
                status = $"正在分析 {catalog.entries.Count} 项资源，读取当前任务反馈和项目经验…";
                string response = await UIAgentModelClient.Request(prefs.baseUrl, prefs.model, prefs.responses, key, context, target.referenceImage, source.Token);
                source.Token.ThrowIfCancellationRequested();
                Require(this != null && target != null && task == target && JsonUtility.ToJson(target) == taskSnapshot &&
                    JsonUtility.ToJson(target.profile) == profileSnapshot && UIAgentRules.Read() == rulesSnapshot &&
                    Rules(target.profile) == projectRulesSnapshot, "分析期间配置或任务规范发生变化，结果未应用，请按新配置重新分析。");
                planText = response;
                tab = 2;
                SavePlan(response, "Agent 生成");
            }
            catch (OperationCanceledException) { status = "分析已取消或超时，原方案保留。"; }
            catch (Exception error) { status = "分析未应用：" + error.Message + "。如模型已返回方案，可在方案区修正后重新校验。"; }
            finally
            {
                if (cancellation == source) cancellation = null;
                source.Dispose();
                busy = false;
                if (this != null) Repaint();
            }
        }

        void DrawFeedback()
        {
            EditorGUILayout.HelpBox("只使用你明确保存的意见。项目经验用于同一配置下的后续任务；当前界面意见只影响本任务。这是可编辑的经验积累，不是模型自动训练。", MessageType.Info);
            feedbackText = EditorGUILayout.TextArea(feedbackText, GUILayout.MinHeight(80));
            projectFeedback = EditorGUILayout.Toggle("保存为项目经验", projectFeedback);
            if (GUILayout.Button("保存反馈")) Guard(() =>
            {
                Require(!string.IsNullOrWhiteSpace(feedbackText), "请填写反馈。");
                Require(!projectFeedback || task.profile != null, "请先指定项目配置。");
                UnityEngine.Object target = projectFeedback ? (UnityEngine.Object)task.profile : task;
                Undo.RecordObject(target, "保存 UI Agent 反馈");
                (projectFeedback ? task.profile.memories : task.feedback).Add(feedbackText.Trim());
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssets();
                feedbackText = "";
                status = "反馈已保存，下次点击 Agent 分析时生效。";
            });
            var so = new SerializedObject(task);
            so.Update();
            Field(so, "feedback", "当前界面反馈（可修改 / 删除）");
            if (so.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
            if (task.profile != null)
            {
                var profile = new SerializedObject(task.profile);
                profile.Update();
                Field(profile, "memories", "项目经验（可修改 / 删除）");
                if (profile.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
            }
        }

        void DrawHistory()
        {
            for (int i = task.versions.Count - 1; i >= 0; i--)
            {
                var version = task.versions[i];
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"v{i + 1} · {version.source} · {version.at}");
                    if (GUILayout.Button("载入编辑区", GUILayout.Width(90))) { planText = version.json; tab = 2; }
                    if (GUILayout.Button("导出", GUILayout.Width(50))) Guard(() =>
                    {
                        string path = EditorUtility.SaveFilePanel("导出方案", "", "UIAgentPlan", "json");
                        if (!string.IsNullOrEmpty(path)) File.WriteAllText(path, version.json);
                    });
                }
            }
            if (task.versions.Count == 0) EditorGUILayout.HelpBox("尚无方案版本。分析或手动校验保存后会出现在这里。", MessageType.Info);
        }

        void Guard(Action action)
        {
            try { action(); }
            catch (Exception error) { status = error.Message; }
        }
    }
}
