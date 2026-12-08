using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    public static class UIAgentGenerator
    {
        public static string Generate(UIAgentTask task, UIAgentPlan plan)
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling, "请退出运行模式并等待编译完成。");
            var catalog = Collect(task);
            string rules = UIAgentRules.Read() + "\n\n# 项目配置中的规范\n\n" + Rules(task.profile);
            UIAgentValidator.Validate(plan, task, catalog);
            string output = OutputFolder(task);
            CheckedAssetPath(output);
            string suffix = "";
            while (OutputNames(plan, suffix).Any(name => Occupied(output + "/" + name)))
                suffix = "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var created = new List<string>();
            try
            {
                var built = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var prefab in plan.prefabs)
                {
                    string destination = output + "/" + prefab.name + suffix + ".prefab";
                    Require(!Occupied(destination), "输出文件已存在，拒绝覆盖：" + destination);
                    created.Add(destination);
                    built.Add(prefab.name, Build(prefab, task.profile, destination, built));
                }
                WriteNew(output + "/plan" + suffix + ".json", JsonConvert.SerializeObject(plan, Formatting.Indented), created);
                string rulesName = "task-rules" + suffix + ".md";
                WriteNew(output + "/" + rulesName, rules, created);
                var report = new StringBuilder("UI Agent 生成记录\n\n");
                report.AppendLine("页面组合：" + (task.frameworkProvidesNavigation ? "框架提供标题、顶部资源条及返回；本次仅生成内容。" : "当前任务自行提供页面结构。"));
                report.AppendLine("生成时间：" + DateTime.Now.ToString("O"));
                report.AppendLine("本次规范快照：" + rulesName + "。自然语言条款仍需结合方案审阅，不能视为全部已通过自动校验。");
                report.AppendLine("输出 Prefab：\n" + string.Join("\n", built.Values));
                report.AppendLine("\n复用资源：\n" + string.Join("\n", plan.prefabs.SelectMany(p => p.nodes).Where(n => !string.IsNullOrEmpty(n.asset)).Select(n => n.asset).Distinct()));
                report.AppendLine("\n动态文本：\n" + string.Join("\n", plan.prefabs.SelectMany(p => p.nodes.Where(n => n.type == "text" && n.dynamic).Select(n => p.name + "/" + n.name + "：由业务展示层设置"))));
                report.AppendLine("\n实现说明：\n" + plan.notes);
                report.AppendLine("\n待补资源与引用：\n" + (plan.warnings.Length > 0 ? string.Join("\n", plan.warnings) : "无已检测到的缺失资源。"));
                report.AppendLine("\n验证：结构与资源校验通过；保存时检查 Missing Script。未完成视觉验收、运行态测试、按钮回调、列表绑定、多语言 key 存在性验证或 BaseUI/Logic 接入。模型 notes 是方案说明，不是验收证据。");
                WriteNew(output + "/生成说明" + suffix + ".txt", report.ToString(), created);
                AssetDatabase.Refresh();
                AssetDatabase.SaveAssets();
                Undo.RecordObject(task, "记录 UI Agent 输出");
                task.lastOutput = output;
                EditorUtility.SetDirty(task);
                AssetDatabase.SaveAssets();
                return output;
            }
            catch
            {
                // 输出目录由用户选择，绝不能整目录删除；仅回收本次新建的文件。
                foreach (string path in created.AsEnumerable().Reverse())
                {
                    if (!AssetDatabase.DeleteAsset(path))
                    {
                        if (File.Exists(path)) File.Delete(path);
                        if (File.Exists(path + ".meta")) File.Delete(path + ".meta");
                    }
                }
                throw;
            }
        }

        static bool Occupied(string path) => File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null;

        static IEnumerable<string> OutputNames(UIAgentPlan plan, string suffix) => plan.prefabs.Select(p => p.name + suffix + ".prefab")
            .Concat(new[] { "plan" + suffix + ".json", "task-rules" + suffix + ".md", "生成说明" + suffix + ".txt" });

        static void WriteNew(string path, string text, List<string> created)
        {
            Require(!Occupied(path), "输出文件已存在，拒绝覆盖：" + path);
            using (var stream = new FileStream(CheckedAssetPath(path), FileMode.CreateNew, FileAccess.Write))
            {
                created.Add(path);
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false))) writer.Write(text);
            }
        }

        static string Build(UIAgentPlan.PrefabSpec spec, UIAgentProfile profile, string destination, Dictionary<string, string> built)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject root = null;
            try
            {
                root = new GameObject(spec.name, typeof(RectTransform));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = new Vector2(spec.width, spec.height);
                var nodes = new Dictionary<string, RectTransform> { ["root"] = rect };
                foreach (var node in spec.nodes)
                {
                    var parent = nodes[node.parent];
                    GameObject go;
                    if ((node.type == "prefab" && !string.IsNullOrEmpty(node.asset)) || node.type == "template")
                    {
                        string source = node.type == "template" ? built[node.template] : node.asset;
                        go = PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source), parent) as GameObject;
                        Require(go != null, "无法实例化 Prefab：" + source);
                    }
                    else
                    {
                        go = new GameObject(node.name, typeof(RectTransform));
                        go.transform.SetParent(parent, false);
                        if (node.type == "image")
                        {
                            var image = go.AddComponent<Image>();
                            image.sprite = LoadSprite(node.asset, node.spriteName);
                            image.raycastTarget = false;
                            image.color = ColorOf(node.color);
                            if (image.sprite != null && image.sprite.border.sqrMagnitude > 0) image.type = Image.Type.Sliced;
                        }
                        else if (node.type == "text")
                        {
                            var label = go.AddComponent<TextMeshProUGUI>();
                            label.font = profile.font;
                            label.text = node.text ?? "";
                            label.fontSize = node.fontSize;
                            label.color = ColorOf(node.color);
                            label.raycastTarget = false;
                            if (!node.dynamic && !string.IsNullOrWhiteSpace(node.textKey))
                            {
                                Type type = UIAgentValidator.LanguageType(profile);
                                if (type != null && typeof(MonoBehaviour).IsAssignableFrom(type) && !type.IsAbstract)
                                {
                                    var language = go.AddComponent(type);
                                    var serialized = new SerializedObject(language);
                                    var field = serialized.FindProperty(profile.languageKeyField);
                                    Require(field != null && field.propertyType == SerializedPropertyType.String,
                                        "多语言字段不是可序列化字符串，请核对高级设置：" + profile.languageKeyField);
                                    field.stringValue = node.textKey;
                                    serialized.ApplyModifiedPropertiesWithoutUndo();
                                }
                            }
                        }
                    }
                    go.name = node.name;
                    var child = (RectTransform)go.transform;
                    SetRect(child, parent, node);
                    nodes.Add(node.id, child);
                    go.SetActive(node.active);
                }
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0, "输出含 Missing Script：" + child.name);
                Require(PrefabUtility.SaveAsPrefabAsset(root, destination) != null, "Prefab 保存失败：" + destination);
                return destination;
            }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static Color ColorOf(string value) => !string.IsNullOrEmpty(value) && ColorUtility.TryParseHtmlString(value, out Color c) ? c : Color.white;

        static void SetRect(RectTransform rect, RectTransform parent, UIAgentPlan.NodeSpec node)
        {
            float x = node.rect[0], y = node.rect[1], width = node.rect[2], height = node.rect[3];
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            rect.pivot = new Vector2(0, 1);
            if (node.anchor == "stretch")
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(x, parent.rect.height - y - height);
                rect.offsetMax = new Vector2(x + width - parent.rect.width, -y);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = node.anchor == "bottom-left" ? Vector2.zero : new Vector2(0, 1);
                rect.sizeDelta = new Vector2(width, height);
                rect.anchoredPosition = new Vector2(x, node.anchor == "bottom-left" ? parent.rect.height - y : -y);
            }
        }
    }
}
