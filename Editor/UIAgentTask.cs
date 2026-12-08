using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Dongyou.UIAgent.Editor
{
    [CreateAssetMenu(menuName = "UI Agent/界面任务", fileName = "UIAgentTask")]
    public sealed class UIAgentTask : ScriptableObject
    {
        [HideInInspector] public UIAgentProfile profile;
        [HideInInspector] public DefaultAsset taskFolder;
        public string interfaceName = "NewView";
        [Tooltip("拖入当前界面的 Texture 文件夹，也可补充专属 Prefab。")]
        public List<UnityEngine.Object> exclusiveResources = new List<UnityEngine.Object>();
        public DefaultAsset outputFolder;
        public Vector2Int designSize = new Vector2Int(1080, 1920);
        [Tooltip("选中时仅生成内容。标题栏、顶部资源条、页面返回区由现有框架负责。")]
        public bool frameworkProvidesNavigation = true;
        [TextArea(3, 10)] public string requirements;
        [HideInInspector] public string referenceImage;
        [HideInInspector] public string annotationFile;
        [HideInInspector] public string currentPlan;
        [HideInInspector] public string lastOutput;
        [HideInInspector] public List<PlanVersion> versions = new List<PlanVersion>();
        [TextArea(2, 6)] public List<string> feedback = new List<string>();

        [Serializable]
        public sealed class PlanVersion
        {
            public string at;
            public string source;
            public string json;
        }
    }
}
