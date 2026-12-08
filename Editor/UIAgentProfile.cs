using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEditor;

namespace Dongyou.UIAgent.Editor
{
    [CreateAssetMenu(menuName = "UI Agent/项目资源配置", fileName = "UIAgentProfile")]
    public sealed class UIAgentProfile : ScriptableObject
    {
        [Tooltip("可以拖入文件夹、单个 Prefab 或 Sprite。只允许模型使用明确配置的资源。")]
        public List<Object> commonResources = new List<Object>();
        [Tooltip("由页面框架在运行时挂载的 Prefab；仅作为组合上下文，不得生成进内容 Prefab。")]
        public List<GameObject> frameworkPrefabs = new List<GameObject>();
        public TMP_FontAsset font;
        [Tooltip("默认输出目录，可由单个界面任务覆盖。必须为 Assets 内的文件夹。")]
        public DefaultAsset outputFolder;
        [TextArea(4, 12)] public string projectRules;
        [Tooltip("可选：项目内的组件规范或规则文档。只读取 .md / .txt。")]
        public List<TextAsset> ruleDocuments = new List<TextAsset>();
        public string languageComponent = "Framework.Common.LanguageLabel";
        public string languageKeyField = "_dataID";
        [Tooltip("明确保存的项目经验，可编辑或删除；不会自动训练模型。")]
        [TextArea(3, 8)] public List<string> memories = new List<string>();
    }
}
