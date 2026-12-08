using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    public static class UIAgentValidator
    {
        public static UIAgentPlan Parse(string json)
        {
            Require(!string.IsNullOrWhiteSpace(json) && json.Length <= 4 * 1024 * 1024, "方案为空或过大。");
            json = Regex.Replace(json.Trim(), "^```(?:json)?\\s*|\\s*```$", "", RegexOptions.IgnoreCase);
            return JsonConvert.DeserializeObject<UIAgentPlan>(json, new JsonSerializerSettings { MaxDepth = 64, TypeNameHandling = TypeNameHandling.None });
        }

        public static void Validate(UIAgentPlan plan, UIAgentTask task, Catalog catalog)
        {
            Require(plan != null && plan.schemaVersion == 1, "方案版本不受支持。");
            Require(Size(plan.width) && Size(plan.height), "画布尺寸必须在 1–8192 之间。");
            Require(plan.width == task.designSize.x && plan.height == task.designSize.y, "方案画布尺寸与任务设置不一致。");
            Require(plan.prefabs != null && plan.prefabs.Length > 0 && plan.prefabs.Length <= 30, "方案应包含 1–30 个 Prefab。");
            var warnings = new List<string>();
            var built = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var prefab in plan.prefabs)
            {
                Require(prefab != null && Name(prefab.name) && !built.Contains(prefab.name), "Prefab 名称非法或重复。");
                if (prefab.width == 0) prefab.width = plan.width;
                if (prefab.height == 0) prefab.height = plan.height;
                Require(Size(prefab.width) && Size(prefab.height), "Prefab 尺寸无效：" + prefab.name);
                Require(prefab.nodes != null && prefab.nodes.Length <= 500, "每个 Prefab 最多 500 个节点。");
                var ids = new HashSet<string> { "root" };
                var siblings = new HashSet<string>(StringComparer.Ordinal);
                foreach (var node in prefab.nodes)
                {
                    Require(node != null && Name(node.id) && !ids.Contains(node.id), "节点标识非法或重复。");
                    if (string.IsNullOrEmpty(node.parent)) node.parent = "root";
                    Require(ids.Contains(node.parent), "父节点必须先定义：" + node.id);
                    ids.Add(node.id);
                    if (string.IsNullOrEmpty(node.name)) node.name = node.id;
                    Require(!node.name.Contains("/") && !node.name.Contains("\\") && !node.name.Any(char.IsControl) &&
                        siblings.Add(node.parent + "/" + node.name), "同级节点名称重复或非法：" + node.name);
                    Require(new[] { "container", "image", "text", "prefab", "template" }.Contains(node.type), "不支持的节点类型：" + node.type);
                    Require(node.rect != null && node.rect.Length == 4 && node.rect.All(n => Finite(n) && Mathf.Abs(n) <= 16384) &&
                        node.rect[2] >= 0 && node.rect[3] >= 0, "节点矩形无效：" + node.id);
                    Require(string.IsNullOrEmpty(node.anchor) || new[] { "top-left", "bottom-left", "stretch" }.Contains(node.anchor), "不支持的锚点。");
                    if (!string.IsNullOrEmpty(node.color)) Require(ColorUtility.TryParseHtmlString(node.color, out _), "颜色格式无效。");
                    if (task.frameworkProvidesNavigation)
                    {
                        Require(string.IsNullOrEmpty(node.role) || node.role == "content", "框架负责的标题、资源条、返回区不得生成到内容 Prefab：" + node.id);
                        Require(!new[] { "btn_back", "menu_icon_back", "node_navigation", "node_top_info", "node_title_new" }.Contains(node.name.ToLowerInvariant()),
                            "此节点属于页面框架，请从内容方案移除：" + node.name);
                    }
                    if (node.type == "image" || node.type == "prefab")
                    {
                        if (task.frameworkProvidesNavigation && !string.IsNullOrEmpty(node.asset))
                            Require(!IsFrameworkPath(node.asset, catalog), "框架资源不得出现在内容 Prefab：" + node.asset);
                        bool available = !string.IsNullOrEmpty(node.asset) && catalog.allowed.Contains(node.asset);
                        if (available && node.type == "image") available = LoadSprite(node.asset, node.spriteName) != null;
                        if (available && node.type == "prefab")
                        {
                            var asset = node.asset.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ? AssetDatabase.LoadAssetAtPath<GameObject>(node.asset) : null;
                            available = asset != null && asset.transform is RectTransform;
                            if (available && task.frameworkProvidesNavigation)
                                Require(!AssetDatabase.GetDependencies(node.asset, true).Any(p => IsFrameworkPath(p, catalog)), "嵌套 Prefab 含页面框架：" + node.asset);
                            if (available) foreach (Transform child in asset.GetComponentsInChildren<Transform>(true))
                                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0, "资源含 Missing Script：" + node.asset);
                        }
                        if (!available)
                        {
                            if (!string.IsNullOrEmpty(node.asset)) node.resourceHint = node.asset;
                            node.asset = "";
                            warnings.Add($"待补资源：{prefab.name}/{node.name}（{node.type}，{node.resourceHint ?? "未匹配"}）。节点保留，引用留空。" );
                        }
                    }
                    if (node.type == "template") Require(node.template != null && built.Contains(node.template), "拆分模板必须先定义：" + node.template);
                    if (node.type == "text")
                    {
                        if (task.profile.font == null) warnings.Add($"待补 TMP 字体：{prefab.name}/{node.name}，文本节点保留。");
                        Require(Finite(node.fontSize) && node.fontSize > 0 && node.fontSize <= 300, "字号无效。");
                        if (!node.dynamic)
                        {
                            if (string.IsNullOrWhiteSpace(node.textKey)) warnings.Add($"待补真实 TextKey：{prefab.name}/{node.name}，固定文本不能视为本地化已完成。");
                            var type = LanguageType(task.profile);
                            if (type == null || !typeof(MonoBehaviour).IsAssignableFrom(type) || type.IsAbstract)
                                warnings.Add($"待补多语言组件：{prefab.name}/{node.name}，保留 TMP 节点。");
                        }
                    }
                }
                built.Add(prefab.name);
            }
            plan.warnings = warnings.Distinct().ToArray();
        }

        public static Type LanguageType(UIAgentProfile profile) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(profile.languageComponent ?? "")).FirstOrDefault(t => t != null);
        static bool Name(string value) => value != null && Regex.IsMatch(value, "^[A-Za-z][A-Za-z0-9_]{0,79}$");
        static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        static bool Size(float n) => Finite(n) && n > 0 && n <= 8192;
    }
}
