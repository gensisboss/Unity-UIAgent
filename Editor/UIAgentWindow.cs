using System;
using System.IO;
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
        UIAgentPlan lastResult;
        bool showResultDetails;
        string status = "新建任务时选择已有文件夹，配置资源后开始。";
        bool advanced;
        bool busy;
        CancellationTokenSource cancellation;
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
            Undo.undoRedoPerformed += ReloadResult;
        }

        void OnDisable()
        {
            Cancel();
            AssemblyReloadEvents.beforeAssemblyReload -= Cancel;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            Undo.undoRedoPerformed -= ReloadResult;
        }

        void PlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) Cancel();
        }

        void Cancel() { cancellation?.Cancel(); }

        void ReloadResult()
        {
            lastResult = null;
            if (task != null && !string.IsNullOrWhiteSpace(task.currentPlan))
            {
                try { lastResult = UIAgentValidator.Parse(task.currentPlan); }
                catch { /* 旧记录损坏不阻止重新生成。 */ }
            }
            Repaint();
        }

        void SelectTask(UIAgentTask value)
        {
            task = value;
            if (task != null) UIAgentTasks.EnsureSettings(task);
            ReloadResult();
            UIAgentPreferences.instance.lastTaskGuid = task != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(task)) : "";
            UIAgentPreferences.instance.Persist();
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("UI Agent · 界面拼接", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("查看通用规范", "所有任务共用的 TASK_RULES.md"), GUILayout.Width(110))) Guard(UIAgentRules.OpenBase);
            }
            EditorGUILayout.LabelField("指定资源 → 直接生成 Prefab → Unity 中查看", EditorStyles.miniLabel);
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
                    if (GUILayout.Button("浏览…", GUILayout.Width(70))) Guard(CreateTask);
                }
            }
            tab = GUILayout.Toolbar((tab >= 0 && tab < 2) ? tab : 0, new[] { "任务与资源", "模型连接" });
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUI.DisabledScope(busy))
            {
                if (tab == 1) DrawConnection();
                else if (task == null) EditorGUILayout.HelpBox("点击任务文件夹旁的“浏览…”，在系统窗口中选择已有文件夹即可。该文件夹用于保存本次生成的所有结果。", MessageType.Info);
                else if (tab == 0) DrawTask();
            }
            EditorGUILayout.EndScrollView();
            if (busy)
            {
                EditorGUILayout.HelpBox("正在分析并生成，模型最长等待 5 分钟。取消、进入 Play Mode 或脚本重载将停止本次请求。", MessageType.Info);
                if (GUILayout.Button("取消本次生成")) Cancel();
            }
            EditorGUILayout.HelpBox(status, MessageType.None);
        }

        void CreateTask()
        {
            var current = task != null ? (task.taskFolder != null ? task.taskFolder : task.outputFolder) : null;
            string selected = AssetDatabase.GetAssetPath(current != null ? current : Selection.activeObject);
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
            FolderField(so, "outputFolder", "所有生成结果保存到");
            Field(so, "frameworkProvidesNavigation", "标题 / 资源条 / 返回由框架提供");
            Field(so, "requirements", "界面要求");
            if (so.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
            EditorGUILayout.Space();
            FilePicker("效果图 PNG / JPG", task.referenceImage, "png,jpg,jpeg", value => task.referenceImage = value);
            FilePicker("标注 PXCP（可选）", task.annotationFile, "pxcp", value => task.annotationFile = value);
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
            EditorGUILayout.HelpBox("只扫描指定文件夹；找不到资源时保留节点并留空引用，生成后的“生成说明与待接入项”列出待补项。框架提供的标题栏和返回区仍不生成。", MessageType.Info);
            if (GUILayout.Button("检查资源与输出目录")) Guard(() =>
            {
                var catalog = Collect(task);
                string output = OutputFolder(task);
                ReadAnnotation(task.annotationFile);
                status = $"找到 {catalog.entries.Count} 项可用资源；所有生成结果直接保存到：{output}。";
            });
            DrawGeneration();
        }

        void FolderField(SerializedObject so, string property, string label)
        {
            var entries = so.FindProperty(property);
            var current = entries.isArray
                ? (entries.arraySize > 0 ? entries.GetArrayElementAtIndex(0).objectReferenceValue as DefaultAsset : null)
                : entries.objectReferenceValue as DefaultAsset;
            DefaultAsset next;
            using (new EditorGUILayout.HorizontalScope())
            {
                next = (DefaultAsset)EditorGUILayout.ObjectField(label, current, typeof(DefaultAsset), false);
                if (GUILayout.Button("浏览…", GUILayout.Width(70))) Guard(() =>
                {
                    string assetPath = AssetDatabase.GetAssetPath(current);
                    string initial = AssetDatabase.IsValidFolder(assetPath) ? Path.GetFullPath(assetPath) : Application.dataPath;
                    string path = EditorUtility.OpenFolderPanel("选择" + label, initial, "");
                    if (!string.IsNullOrEmpty(path)) next = AssetDatabase.LoadAssetAtPath<DefaultAsset>(UIAgentTasks.AssetFolder(path));
                });
            }
            if (current != null) EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(current), EditorStyles.miniLabel);
            if (next == current) return;
            if (next != null && !AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(next)))
            {
                status = "请选择文件夹：" + label;
                return;
            }
            if (entries.isArray)
            {
                entries.arraySize = next != null ? 1 : 0;
                if (next != null) entries.GetArrayElementAtIndex(0).objectReferenceValue = next;
            }
            else entries.objectReferenceValue = next;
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

        void DrawGeneration()
        {
            EditorGUILayout.Space();
            var outputFolder = task.outputFolder != null ? task.outputFolder : task.profile.outputFolder;
            EditorGUILayout.LabelField("Prefab 保存到：" + AssetDatabase.GetAssetPath(outputFolder), EditorStyles.wordWrappedLabel);
            EditorGUILayout.HelpBox("点击后自动分析、校验并生成到指定文件夹。动态 Item 放入 Items，同名 Prefab 直接替换并保留 GUID。效果图、标注、指定资源摘要、规范和界面要求将发送给配置的模型服务。", MessageType.Info);
            if (GUILayout.Button("直接生成 Prefab", GUILayout.Height(32))) Analyze();
            if (!string.IsNullOrEmpty(task.lastOutput))
            {
                EditorGUILayout.LabelField("最近输出", task.lastOutput);
                if (GUILayout.Button("在 Project 中定位输出文件夹"))
                {
                    Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(task.lastOutput);
                    EditorGUIUtility.PingObject(Selection.activeObject);
                }
            }
            if (lastResult == null) return;
            showResultDetails = EditorGUILayout.Foldout(showResultDetails, "生成说明与待接入项", true);
            if (!showResultDetails) return;
            EditorGUILayout.LabelField(lastResult.notes ?? "", EditorStyles.wordWrappedLabel);
            foreach (string warning in lastResult.warnings ?? Array.Empty<string>())
                EditorGUILayout.LabelField(warning, EditorStyles.wordWrappedMiniLabel);
        }

        // 仅在完整响应通过校验且实际落盘成功后保存内部上下文，不增加用户审阅步骤。
        void GenerateResponse(UIAgentTask target, string response)
        {
            var plan = UIAgentValidator.Parse(response);
            string output = UIAgentGenerator.Generate(target, plan);
            target.currentPlan = JsonConvert.SerializeObject(plan, Formatting.Indented);
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
            lastResult = plan;
            Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(output);
            EditorGUIUtility.PingObject(Selection.activeObject);
            status = "已生成 " + plan.prefabs.Length + " 个 Prefab：" + output + "。请在 Unity 中打开查看；待补项 " + (plan.warnings?.Length ?? 0) + " 项，可展开生成说明查看。";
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
                Require(!string.IsNullOrEmpty(target.referenceImage) || !string.IsNullOrEmpty(target.annotationFile), "请至少选择效果图或标注。");
                string taskSnapshot = JsonUtility.ToJson(target);
                string profileSnapshot = JsonUtility.ToJson(target.profile);
                string rulesSnapshot = UIAgentRules.Read();
                string projectRulesSnapshot = Rules(target.profile);
                var context = new JObject
                {
                    ["name"] = target.interfaceName, ["width"] = UIAgentRules.DesignWidth, ["height"] = UIAgentRules.DesignHeight,
                    ["requirements"] = target.requirements, ["frameworkProvidesNavigation"] = target.frameworkProvidesNavigation,
                    ["frameworkPrefabs"] = new JArray(catalog.framework), ["resources"] = catalog.entries,
                    ["projectRules"] = projectRulesSnapshot, ["annotation"] = ReadAnnotation(target.annotationFile),
                    ["previousPlan"] = target.currentPlan
                };
                string key = SessionState.GetString(SessionKey, "");
                if (string.IsNullOrEmpty(key)) key = Environment.GetEnvironmentVariable("UI_AGENT_API_KEY");
                var prefs = UIAgentPreferences.instance;
                status = $"正在分析 {catalog.entries.Count} 项资源，读取界面要求和通用规范…";
                string response = await UIAgentModelClient.Request(prefs.baseUrl, prefs.model, prefs.responses, key, context, target.referenceImage, source.Token);
                source.Token.ThrowIfCancellationRequested();
                Require(this != null && target != null && task == target && JsonUtility.ToJson(target) == taskSnapshot &&
                    JsonUtility.ToJson(target.profile) == profileSnapshot && UIAgentRules.Read() == rulesSnapshot &&
                    Rules(target.profile) == projectRulesSnapshot, "分析期间配置或任务规范发生变化，结果未应用，请按新配置重新分析。");
                status = "分析完成，正在校验并写入 Prefab…";
                GenerateResponse(target, response);
            }
            catch (OperationCanceledException) { status = "生成已取消或超时，原有 Prefab 保留。"; }
            catch (Exception error) { status = "生成未完成：" + error.Message + "。请调整要求后重试。"; }
            finally
            {
                if (cancellation == source) cancellation = null;
                source.Dispose();
                busy = false;
                if (this != null) Repaint();
            }
        }

        void Guard(Action action)
        {
            try { action(); }
            catch (Exception error) { status = error.Message; }
        }
    }
}
