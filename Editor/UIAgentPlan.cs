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
            public string type;
            public string role = "content";
            public string asset;
            public string resourceHint;
            public string spriteName;
            public string template;
            public float[] rect;
            public string text;
            public float fontSize = 32;
            public string color;
            public string textKey;
            public bool dynamic;
            public string anchor = "top-left";
            public bool active = true;
        }
    }
}
