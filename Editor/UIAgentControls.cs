using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    // 只开放已核实的控件构建方式，不允许模型任意指定脚本或序列化字段。
    public static class UIAgentControls
    {
        public static Type ComponentType(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

        static Type RequireComponent(string name)
        {
            var type = ComponentType(name);
            Require(type != null && typeof(MonoBehaviour).IsAssignableFrom(type) && !type.IsAbstract,
                "工程缺少控件组件：" + name + "，不能退化成空节点。");
            return type;
        }

        public static void Validate(UIAgentPlan plan, UIAgentPlan.PrefabSpec prefab, UIAgentPlan.NodeSpec node, Catalog catalog, List<string> warnings)
        {
            string name = node.name;
            if (name.StartsWith("img_", StringComparison.Ordinal)) Require(node.type == "image", "img_ 节点必须有 Image：" + name);
            if (name.StartsWith("lab_", StringComparison.Ordinal)) Require(node.type == "text", "lab_ 节点必须有 TMP 文本：" + name);
            if (name.StartsWith("btn_", StringComparison.Ordinal)) Require(node.type == "button", "btn_ 节点必须有 UIButton：" + name);
            if (name.StartsWith("list_", StringComparison.Ordinal) || name.StartsWith("lis_", StringComparison.Ordinal) || name.StartsWith("scroll_", StringComparison.Ordinal))
                Require(node.type == "list", "列表/滚动节点必须挂载对应组件，不能只保留空挂载点：" + name);
            if (name.StartsWith("tab_", StringComparison.Ordinal)) Require(node.type == "tab", "tab_ 节点必须有 TabGroup：" + name);
            if (name.StartsWith("slider_", StringComparison.Ordinal)) Require(node.type == "slider", "slider_ 节点必须有 Slider：" + name);
            Require(!name.StartsWith("tgl_", StringComparison.Ordinal) && !name.StartsWith("input_", StringComparison.Ordinal),
                "当前生成器尚未支持此控件的完整结构与引用，不能生成同名空节点：" + name);
            if (node.type == "button" || node.type == "tab-item") RequireComponent("UIButton");
            if (node.type == "tab-item")
            {
                RequireComponent("Modules.Common.TabItem");
                Require(node.name == "TabItem" && prefab.nodes.Any(n => n.id == node.parent && n.type == "tab"),
                    "TabItem 必须是同一 Prefab 中 TabGroup 的直接子节点，名称为 TabItem：" + name);
                Require(!node.active, "TabItem 仅作为一个隐藏模板，运行时由 TabGroup 启用：" + name);
                ValidateTabReference(prefab, node, node.normalImage, "image", true);
                ValidateTabReference(prefab, node, node.selectedImage, "image", false);
                ValidateTabReference(prefab, node, node.normalLabel, "text", false);
                ValidateTabReference(prefab, node, node.selectedLabel, "text", false);
                Require(!node.hideNormalImageWhenSelected || node.normalImage != node.id,
                    "不能通过隐藏 TabItem 根图片切换选中态，否则会隐藏整个页签。");
            }
            if (node.type == "list" || node.type == "tab")
            {
                Require(node.layout == "horizontal" || node.layout == "vertical" || (node.type == "list" && node.layout == "grid"), "控件排列方式无效：" + name);
                Require(node.spacing != null && node.spacing.Length == 2 && node.spacing.All(Finite), "控件间距无效：" + name);
                if (node.type == "list")
                {
                    Require(!prefab.nodes.Any(n => n.parent == node.id), "动态列表不得预置子条目；Viewport/Content由工具创建：" + name);
                    Require(node.listKind == "virtual" || node.listKind == "scroll", "列表类型仅支持 virtual/scroll：" + name);
                    if (node.listKind == "virtual") RequireComponent("UI.VirtualList.VirtualListView");
                }
                else
                {
                    RequireComponent("Modules.Common.TabGroup");
                    RequireComponent("Modules.Common.TabItem");
                    RequireComponent("UIButton");
                    var children = prefab.nodes.Where(n => n.parent == node.id).ToArray();
                    Require(string.IsNullOrEmpty(node.itemTemplate), "TabItem 不得拆成独立 Item 文件：" + name);
                    Require(string.IsNullOrEmpty(node.itemAsset)
                        ? children.Length == 1 && children[0].type == "tab-item"
                        : children.Length == 0,
                        "TabGroup 必须有且仅有一个本地 TabItem 模板：声明一个 tab-item 子节点，或提供样式资源由工具复制到组内，不能混用：" + name);
                }
                Require(string.IsNullOrEmpty(node.itemTemplate) || string.IsNullOrEmpty(node.itemAsset), "条目只能指定本任务模板或外部资源之一：" + name);
                if (!string.IsNullOrEmpty(node.itemTemplate))
                {
                    var item = plan.prefabs.FirstOrDefault(p => p.name == node.itemTemplate);
                    Require(item != null && item.isItem && item != prefab, "条目模板必须引用本任务独立 Item：" + name);
                }
                if (!string.IsNullOrEmpty(node.itemAsset))
                {
                    Require(catalog.allowed.Contains(node.itemAsset) && !IsFrameworkPath(node.itemAsset, catalog), "条目资源不在指定范围或属于外部框架：" + name);
                    Require(!AssetDatabase.GetDependencies(node.itemAsset, true).Any(p => IsFrameworkPath(p, catalog)), "条目资源依赖页面框架：" + name);
                    var item = AssetItem(node);
                    Require(item != null && item.transform is RectTransform, "条目资源/节点无效：" + name);
                    if (node.type == "tab")
                        Require(item.GetComponent(RequireComponent("Modules.Common.TabItem")) != null && item.GetComponent(RequireComponent("UIButton")) != null,
                            "页签模板根须同时配置 TabItem 与 UIButton：" + name);
                }
                if (node.type == "list" && node.listKind == "virtual" && string.IsNullOrEmpty(node.itemAsset) && string.IsNullOrEmpty(node.itemTemplate))
                    warnings.Add("条目模板待指定：" + prefab.name + "/" + name + "；控件已挂载，数据绑定前必须补齐模板引用。");
                if (node.cellSize != null) Require(node.cellSize.Length == 2 && node.cellSize.All(v => Finite(v) && v > 0), "列表单元尺寸无效：" + name);
                if (node.type == "list" && node.listKind == "virtual")
                    Require(node.cellSize != null || !string.IsNullOrEmpty(node.itemAsset) || !string.IsNullOrEmpty(node.itemTemplate), "虚拟列表须提供条目模板或明确单元尺寸：" + name);
            }
            if (node.type == "slider")
            {
                Require(Finite(node.sliderMin) && Finite(node.sliderMax) && node.sliderMax > node.sliderMin && Finite(node.sliderValue) &&
                    node.sliderValue >= node.sliderMin && node.sliderValue <= node.sliderMax, "Slider 范围/初始值无效：" + name);
                var fill = prefab.nodes.FirstOrDefault(n => n.id == node.fill);
                Require(fill != null && fill.type == "image" && IsDescendant(prefab, fill, node.id), "Slider.fill 必须引用自身内部 Image：" + name);
                var area = prefab.nodes.FirstOrDefault(n => n.id == fill.parent);
                Require(area != null && area.id != node.id && area.type == "container" && fill.anchor == "stretch" &&
                    fill.imageSizeMode == "layout" && fill.rect != null && fill.rect.Length == 4 && area.rect != null && area.rect.Length == 4 &&
                    fill.rect[0] == 0 && fill.rect[1] == 0 && fill.rect[2] == area.rect[2] && fill.rect[3] == area.rect[3],
                    "Slider 填充图须铺满独立 node_fill_area，使用 stretch 与 layout 尺寸，防止比例变化后宽度错误：" + name);
                if (!string.IsNullOrEmpty(node.handle))
                {
                    var handle = prefab.nodes.FirstOrDefault(n => n.id == node.handle);
                    Require(handle != null && handle.id != fill.id && handle.type == "image" && IsDescendant(prefab, handle, node.id), "Slider.handle 必须引用自身内部独立 Image：" + name);
                }
            }
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static void ValidateTabReference(UIAgentPlan.PrefabSpec spec, UIAgentPlan.NodeSpec item, string id, string type, bool allowSelf)
        {
            if (string.IsNullOrEmpty(id)) return;
            var target = spec.nodes.FirstOrDefault(n => n.id == id);
            Require(target != null && ((allowSelf && id == item.id) || (target.type == type && IsDescendant(spec, target, item.id))),
                "TabItem 状态字段必须引用模板内部对应的图片/文本节点：" + id);
        }
        static bool IsDescendant(UIAgentPlan.PrefabSpec spec, UIAgentPlan.NodeSpec node, string parent)
        {
            var visited = new HashSet<string>();
            while (node != null && visited.Add(node.id))
            {
                if (node.parent == parent) return true;
                node = spec.nodes.FirstOrDefault(n => n.id == node.parent);
            }
            return false;
        }

        static GameObject AssetItem(UIAgentPlan.NodeSpec node)
        {
            if (string.IsNullOrEmpty(node.itemAsset)) return null;
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(node.itemAsset);
            return root == null || string.IsNullOrEmpty(node.itemAssetNode) ? root : root.transform.Find(node.itemAssetNode)?.gameObject;
        }

        public static UIAgentPlan.PrefabSpec[] BuildOrder(UIAgentPlan plan)
        {
            var pending = plan.prefabs.ToList();
            var result = new List<UIAgentPlan.PrefabSpec>();
            var done = new HashSet<string>();
            while (pending.Count > 0)
            {
                var next = pending.FirstOrDefault(p => p.nodes.All(n =>
                    (n.type != "template" || done.Contains(n.template)) && (string.IsNullOrEmpty(n.itemTemplate) || done.Contains(n.itemTemplate))));
                Require(next != null, "Prefab/条目模板存在循环依赖，未写入文件。");
                pending.Remove(next); result.Add(next); done.Add(next.name);
            }
            return result.ToArray();
        }

        public static void Configure(UIAgentPlan.PrefabSpec spec, Dictionary<string, RectTransform> nodes, Dictionary<string, string> built)
        {
            foreach (var node in spec.nodes)
            {
                var root = nodes[node.id];
                if (node.type == "button" || node.type == "tab-item")
                {
                    var button = (Button)root.gameObject.AddComponent(RequireComponent("UIButton"));
                    button.targetGraphic = root.GetComponent<Image>();
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    if (node.type == "tab-item")
                    {
                        var tabItem = root.gameObject.AddComponent(RequireComponent("Modules.Common.TabItem"));
                        var so = new SerializedObject(tabItem);
                        Property(so, "_normalImg").objectReferenceValue = TabReference<Image>(nodes, node.normalImage);
                        Property(so, "_selectImg").objectReferenceValue = TabReference<Image>(nodes, node.selectedImage);
                        Property(so, "_normalLab").objectReferenceValue = TabReference<TextMeshProUGUI>(nodes, node.normalLabel);
                        Property(so, "_selectLab").objectReferenceValue = TabReference<TextMeshProUGUI>(nodes, node.selectedLabel);
                        Property(so, "_hideNormalImgWhenSelected").boolValue = node.hideNormalImageWhenSelected;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                else if (node.type == "slider")
                {
                    var slider = root.gameObject.AddComponent<Slider>();
                    slider.transition = Selectable.Transition.None;
                    slider.navigation = new Navigation { mode = Navigation.Mode.None };
                    slider.minValue = node.sliderMin; slider.maxValue = node.sliderMax;
                    slider.fillRect = nodes[node.fill];
                    slider.handleRect = string.IsNullOrEmpty(node.handle) ? null : nodes[node.handle];
                    slider.interactable = node.interactive;
                    slider.targetGraphic = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;
                    if (slider.targetGraphic != null) slider.targetGraphic.raycastTarget = node.interactive;
                    slider.SetValueWithoutNotify(node.sliderValue);
                }
                else if (node.type == "list" || node.type == "tab")
                {
                    GameObject item = !string.IsNullOrEmpty(node.itemTemplate)
                        ? AssetDatabase.LoadAssetAtPath<GameObject>(built[node.itemTemplate]) : AssetItem(node);
                    if (node.type == "tab")
                    {
                        // TabGroup 总是绑定同一 Prefab 内的单个子模板，外部资源仅提供样式来源。
                        if (item != null)
                        {
                            item = UnityEngine.Object.Instantiate(item, root, false);
                            item.name = "TabItem";
                            item.SetActive(false);
                            var itemRect = (RectTransform)item.transform;
                            itemRect.localScale = Vector3.one;
                            itemRect.localRotation = Quaternion.identity;
                            itemRect.anchoredPosition = Vector2.zero;
                        }
                        else item = nodes[spec.nodes.Single(n => n.parent == node.id && n.type == "tab-item").id].gameObject;
                        HorizontalOrVerticalLayoutGroup layout = node.layout == "horizontal"
                            ? (HorizontalOrVerticalLayoutGroup)root.gameObject.AddComponent<HorizontalLayoutGroup>() : root.gameObject.AddComponent<VerticalLayoutGroup>();
                        layout.childControlWidth = layout.childControlHeight = false;
                        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                        layout.childAlignment = TextAnchor.UpperLeft;
                        layout.spacing = node.spacing[node.layout == "horizontal" ? 0 : 1];
                        var group = root.gameObject.AddComponent(RequireComponent("Modules.Common.TabGroup"));
                        var so = new SerializedObject(group);
                        Property(so, "_tabItemPrefab").objectReferenceValue = item;
                        Property(so, "_tabDefinitions").arraySize = 0;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else
                    {
                        var viewport = Child(root, "node_viewport");
                        viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
                        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
                        // Viewport 只承担矩形裁切，不附加 Image 或 CanvasRenderer。
                        viewport.gameObject.AddComponent<RectMask2D>();
                        var content = Child(viewport, "node_content");
                        content.pivot = new Vector2(0, 1);
                        content.anchorMin = new Vector2(0, 1);
                        content.anchorMax = node.layout == "horizontal" ? new Vector2(0, 1) : new Vector2(1, 1);
                        content.anchoredPosition = Vector2.zero;
                        content.sizeDelta = node.layout == "horizontal" ? new Vector2(0, root.rect.height) : Vector2.zero;
                        if (node.listKind == "scroll")
                            content.sizeDelta = node.layout == "horizontal" ? root.rect.size : new Vector2(0, root.rect.height);
                        var scroll = root.gameObject.AddComponent<ScrollRect>();
                        scroll.viewport = viewport; scroll.content = content;
                        scroll.horizontal = node.scrollable && node.layout == "horizontal";
                        scroll.vertical = node.scrollable && node.layout != "horizontal";
                        scroll.movementType = ScrollRect.MovementType.Clamped;
                        if (node.listKind == "virtual")
                        {
                            var list = root.gameObject.AddComponent(RequireComponent("UI.VirtualList.VirtualListView"));
                            var so = new SerializedObject(list);
                            Property(so, "_itemTemplate").objectReferenceValue = item;
                            Property(so, "_layoutMode").enumValueIndex = node.layout == "horizontal" ? 1 : node.layout == "grid" ? 2 : 0;
                            Vector2 size = node.cellSize != null ? new Vector2(node.cellSize[0], node.cellSize[1]) : ((RectTransform)item.transform).rect.size;
                            Property(so, "_cellSize").vector2Value = size;
                            Property(so, "_cellSpacing").vector2Value = new Vector2(node.spacing[0], node.spacing[1]);
                            Property(so, "_scrollMovementType").enumValueIndex = (int)ScrollRect.MovementType.Clamped;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                }
            }
        }

        static SerializedProperty Property(SerializedObject so, string name)
        {
            var property = so.FindProperty(name);
            Require(property != null, "控件版本不兼容，缺少序列化字段：" + name);
            return property;
        }
        static T TabReference<T>(Dictionary<string, RectTransform> nodes, string id) where T : Component =>
            string.IsNullOrEmpty(id) ? null : nodes[id].GetComponent<T>();
        static RectTransform Child(RectTransform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return (RectTransform)child.transform;
        }
    }
}
