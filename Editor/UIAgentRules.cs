using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    public static class UIAgentRules
    {
        public const string ProjectRelativePath = "ProjectSettings/UIAgentRules.md";
        const int MaxBytes = 256 * 1024;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);

        public static string BasePath()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(UIAgentRules).Assembly);
            Require(package != null, "无法定位 UI Agent Package，不能读取任务规范。请通过 Package Manager 安装。");
            return Path.Combine(package.resolvedPath, "TASK_RULES.md");
        }

        public static string ProjectPath() => Path.Combine(Directory.GetParent(Application.dataPath).FullName, ProjectRelativePath);

        // 每次读取磁盘，避免 Package 或项目规则更新后仍使用旧缓存。
        public static string Read()
        {
            string text = "# 来源：UI Agent Package / TASK_RULES.md\n\n" + ReadRequired(BasePath());
            string project = ProjectPath();
            if (File.Exists(project)) text += "\n\n# 来源：" + ProjectRelativePath + "\n\n" + ReadRequired(project);
            return text;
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

        [MenuItem("Tools/UI Agent/查看任务规范")]
        public static void OpenBase()
        {
            Read();
            UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(BasePath(), 1);
        }

        [MenuItem("Tools/UI Agent/扩充项目任务规范")]
        public static void OpenProject()
        {
            string path = ProjectPath();
            if (!File.Exists(path))
            {
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                using (var writer = new StreamWriter(stream, Utf8))
                    writer.Write("# UI Agent 项目补充规范\n\n每次任务自动读取本文件，与 Package 的 TASK_RULES.md 一起生效。请随游戏工程 Git 管理。\n\n## 项目规则\n\n在这里按需追加已确认的条款，写明适用范围、要求、依据和验证方式。\n\n## 变更记录\n\n- 初始创建：待补充项目约定。\n");
            }
            UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(path, 1);
        }
    }
}
