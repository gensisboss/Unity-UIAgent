using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    public static class UIAgentRules
    {
        // 所有任务共用的固定设计画布，与 TASK_RULES.md 保持一致。
        public const int DesignWidth = 1080;
        public const int DesignHeight = 1920;
        const int MaxBytes = 256 * 1024;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        public static string BasePath()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UIAgentRules).Assembly);
            // 本地忽略目录安装不注册 UPM 依赖，避免把本机路径写入共享包清单。
            string root = package != null ? package.resolvedPath :
                Path.Combine(Application.dataPath, "Editor", "UIAgent", "LocalPackage");
            string path = Path.Combine(root, "TASK_RULES.md");
            Require(File.Exists(path), "无法定位 UI Agent 通用规范，请检查 Package 或本地工具目录：" + path);
            return path;
        }

        // 每次读取磁盘，避免 Package 或项目规则更新后仍使用旧缓存。
        public static string Read()
        {
            return "# 来源：所有任务共用的 UI Agent / TASK_RULES.md\n\n" + ReadRequired(BasePath());
        }

        static string ReadRequired(string path)
        {
            var file = new FileInfo(path);
            Require(file.Exists, "任务规范缺失，已阻止执行：" + path);
            Require(file.Length > 0 && file.Length <= MaxBytes, "任务规范为空或超过 256 KB：" + path);
            string text = Utf8.GetString(File.ReadAllBytes(path)).TrimStart('\uFEFF');
            Require(!string.IsNullOrWhiteSpace(text), "任务规范没有有效内容：" + path);
            return text;
        }

        [MenuItem("Tools/UI Agent/查看通用规范")]
        public static void OpenBase()
        {
            Read();
            UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(BasePath(), 1);
        }

    }
}
