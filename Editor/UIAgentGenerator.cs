using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
            UIAgentRules.Read();
            Rules(task.profile);
            UIAgentValidator.Validate(plan, task, catalog);
            var buildOrder = UIAgentControls.BuildOrder(plan);
            string output = OutputFolder(task);
            CheckedAssetPath(output);
            string itemsFolder = output + "/Items";
            bool needsItems = plan.prefabs.Any(p => p.isItem);
            if (needsItems)
            {
                CheckedAssetPath(itemsFolder);
                Require(AssetDatabase.IsValidFolder(itemsFolder) || !Occupied(itemsFolder),
                    "Items 路径已被非文件夹资源占用，请先处理：" + itemsFolder);
            }
            // 在写入任何文件前校验全部目标；已有同名 Prefab 原位保存以保留 meta/GUID。
            var backups = new Dictionary<string, byte[]>();
            foreach (var prefab in plan.prefabs)
            {
                string path = output + "/" + PrefabOutputName(prefab);
                CheckedAssetPath(path);
                if (!Occupied(path)) continue;
                Require(File.Exists(path) && !Directory.Exists(path) &&
                    AssetDatabase.LoadAssetAtPath<GameObject>(path) != null &&
                    PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>(path)) != PrefabAssetType.NotAPrefab,
                    "同名目标不是有效 Prefab，无法替换：" + path);
                backups.Add(path, File.ReadAllBytes(path));
            }
            var created = new List<string>();
            var overwritten = new List<string>();
            bool createdItemsFolder = false;
            try
            {
                if (needsItems && !AssetDatabase.IsValidFolder(itemsFolder))
                {
                    string guid = AssetDatabase.CreateFolder(output, "Items");
                    Require(!string.IsNullOrEmpty(guid), "无法创建 Item 输出文件夹：" + itemsFolder);
                    createdItemsFolder = true;
                }
                var built = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var prefab in buildOrder)
                {
                    string destination = output + "/" + PrefabOutputName(prefab);
                    CheckedAssetPath(destination);
                    if (backups.ContainsKey(destination)) overwritten.Add(destination);
                    else created.Add(destination);
                    built.Add(prefab.name, Build(prefab, task.profile, destination, built));
                }
                AssetDatabase.Refresh();
                AssetDatabase.SaveAssets();
                Undo.RecordObject(task, "记录 UI Agent 输出");
                task.lastOutput = output;
                EditorUtility.SetDirty(task);
                AssetDatabase.SaveAssets();
                return output;
            }
            catch (Exception generationError)
            {
                // 失败时恢复被替换的文件，并仅回收本批新建文件，不删除原有资源或 meta。
                var rollbackErrors = new List<Exception>();
                foreach (string path in overwritten)
                {
                    try { File.WriteAllBytes(CheckedAssetPath(path), backups[path]); }
                    catch (Exception error) { rollbackErrors.Add(error); }
                }
                foreach (string path in created.AsEnumerable().Reverse())
                {
                    try
                    {
                        if (!AssetDatabase.DeleteAsset(path))
                        {
                            if (File.Exists(path)) File.Delete(path);
                            if (File.Exists(path + ".meta")) File.Delete(path + ".meta");
                        }
                    }
                    catch (Exception error) { rollbackErrors.Add(error); }
                }
                // 仅移除本次新建且已经清空的 Items 目录，保留用户原有目录及任何新增内容。
                try
                {
                    if (createdItemsFolder && Directory.Exists(itemsFolder) && !Directory.EnumerateFileSystemEntries(itemsFolder).Any())
                        AssetDatabase.DeleteAsset(itemsFolder);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
                catch (Exception error) { rollbackErrors.Add(error); }
                if (rollbackErrors.Count > 0)
                    throw new AggregateException("生成失败且部分文件恢复失败，请检查输出目录。", new[] { generationError }.Concat(rollbackErrors));
                throw;
            }
        }

        static bool Occupied(string path) => File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null;

        static string PrefabOutputName(UIAgentPlan.PrefabSpec prefab) =>
            (prefab.isItem ? "Items/" : "") + prefab.name + ".prefab";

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
                    if (node.type == "template")
                    {
                        string source = built[node.template];
                        go = PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source), parent) as GameObject;
                        Require(go != null, "无法实例化 Prefab：" + source);
                    }
                    else
                    {
                        go = new GameObject(node.name, typeof(RectTransform));
                        go.transform.SetParent(parent, false);
                        if (node.type == "image" || node.type == "button" || node.type == "tab-item")
                        {
                            var image = go.AddComponent<Image>();
                            image.sprite = LoadSprite(node.asset, node.spriteName);
                            image.raycastTarget = node.type == "button" || node.type == "tab-item";
                            image.color = image.sprite != null ? ColorOf(node.color) : Color.white;
                            if (image.sprite != null && image.sprite.border.sqrMagnitude > 0) image.type = Image.Type.Sliced;
                        }
                        else if (node.type == "text")
                        {
                            var label = go.AddComponent<TextMeshProUGUI>();
                            label.font = profile.font;
                            label.text = node.text ?? "";
                            label.fontSize = node.fontSize;
                            label.enableAutoSizing = false;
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
                UIAgentControls.Configure(spec, nodes, built);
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

        internal static Color ColorOf(string value) => !string.IsNullOrEmpty(value) && ColorUtility.TryParseHtmlString(value, out Color c) ? c : Color.white;

        internal static void SetRect(RectTransform rect, RectTransform parent, UIAgentPlan.NodeSpec node)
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
