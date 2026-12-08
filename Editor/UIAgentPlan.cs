using System;

namespace Dongyou.UIAgent.Editor
{
    [Serializable]
    public sealed class UIAgentPlan
    {
        public int schemaVersion = 1;
        public float width;
        public float height;
        public string notes;
        public string[] warnings;
        public PrefabSpec[] prefabs;

        [Serializable]
        public sealed class PrefabSpec
        {
            public string name;
            // 动态重复渲染的条目保存到输出目录的 Items 子目录。
            public bool isItem;
            public float width;
            public float height;
            public NodeSpec[] nodes;
        }

        [Serializable]
        public sealed class NodeSpec
        {
            public string id;
            public string name;
            public string parent = "root";
            // prefab 表示外部组件的空挂载标注；template 才会嵌套当前任务的静态拆分。
            public string type;
            public string role = "content";
            public string asset;
            public string resourceHint;
            public string spriteName;
            // 原始 Sprite 像素尺寸；只有明确设计依据时才使用 layout。
            public string imageSizeMode = "native";
            public string imageSizeReason;
            public string template;
            // 内置控件白名单；模板为资源引用，不在编辑态生成条目实例。
            public string itemTemplate;
            public string itemAsset;
            public string itemAssetNode;
            // tab-item 的状态引用均指向同一模板内部的节点 id。
            public string normalImage;
            public string selectedImage;
            public string normalLabel;
            public string selectedLabel;
            public bool hideNormalImageWhenSelected;
            public string layout = "vertical";
            public string listKind = "virtual";
            public float[] cellSize;
            public float[] spacing = new float[] { 0, 0 };
            public bool scrollable = true;
            public string fill;
            public string handle;
            public float sliderMin;
            public float sliderMax = 1;
            public float sliderValue;
            public bool interactive;
            public float[] rect;
            public string text;
            public float fontSize;
            public string color;
            public string textKey;
            public bool dynamic;
            public string anchor = "top-left";
            public bool active = true;
        }
    }
}
