using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Dongyou.UIAgent.Editor.UIAgentResources;

namespace Dongyou.UIAgent.Editor
{
    public static class UIAgentTasks
    {
        const string RecordsFolder = "Assets/Editor/UIAgent/Tasks";

        public static UIAgentProfile EnsureSettings(UIAgentTask task)
        {
            if (task.profile != null) return task.profile;
            const string path = "Assets/Editor/UIAgent/UIAgentSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<UIAgentProfile>(path);
            if (settings == null)
            {
                Require(!File.Exists(path), "工具设置路径被其他文件占用：" + path);
                Directory.CreateDirectory(CheckedAssetPath("Assets/Editor/UIAgent"));
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<UIAgentProfile>();
                settings.font = TMPro.TMP_Settings.defaultFontAsset;
                AssetDatabase.CreateAsset(settings, path);
            }
            task.profile = settings;
            EditorUtility.SetDirty(task);
            AssetDatabase.SaveAssets();
            return settings;
        }

        public static string AssetFolder(string absolutePath)
        {
            string full = Path.GetFullPath(absolutePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string assets = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            Require(full.StartsWith(assets, StringComparison.OrdinalIgnoreCase), "请选择当前 Unity 工程 Assets 内已有的文件夹。");
            string path = "Assets/" + full.Substring(assets.Length).Replace('\\', '/');
            CheckedAssetPath(path);
            Require(AssetDatabase.IsValidFolder(path), "所选文件夹尚未被 Unity 导入，请刷新 Project 后重试。");
            return path;
        }

        public static UIAgentTask OpenFolder(string folder, UIAgentProfile preferredProfile = null)
        {
            CheckedAssetPath(folder);
            Require(AssetDatabase.IsValidFolder(folder), "请选择 Assets 内已有的文件夹。");
            var folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder);
            // 按资源引用查找，文件夹移动或重命名后也能继续使用原任务。
            var existing = AssetDatabase.FindAssets("t:UIAgentTask").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<UIAgentTask>).FirstOrDefault(t => t != null && t.taskFolder == folderAsset);
            if (existing != null) { EnsureSettings(existing); return existing; }
            if (preferredProfile == null)
            {
                var profiles = AssetDatabase.FindAssets("t:UIAgentProfile");
                if (profiles.Length == 1) preferredProfile = AssetDatabase.LoadAssetAtPath<UIAgentProfile>(AssetDatabase.GUIDToAssetPath(profiles[0]));
            }
            // 内部任务记录集中保存在 Editor 下；所有实际生成结果直接写入用户选中的目录。
            Directory.CreateDirectory(CheckedAssetPath(RecordsFolder));
            AssetDatabase.Refresh();
            string recordPath = RecordsFolder + "/" + AssetDatabase.AssetPathToGUID(folder) + ".asset";
            Require(!File.Exists(recordPath) && AssetDatabase.LoadMainAssetAtPath(recordPath) == null, "任务记录路径已被占用，请检查：" + recordPath);
            var task = ScriptableObject.CreateInstance<UIAgentTask>();
            try
            {
                task.name = Path.GetFileName(folder);
                task.interfaceName = task.name;
                task.profile = preferredProfile;
                task.taskFolder = folderAsset;
                task.outputFolder = folderAsset;
                string textureFolder = folder + "/Texture";
                task.exclusiveResources.Add(AssetDatabase.LoadAssetAtPath<DefaultAsset>(AssetDatabase.IsValidFolder(textureFolder) ? textureFolder : folder));
                AssetDatabase.CreateAsset(task, recordPath);
                EnsureSettings(task);
                AssetDatabase.SaveAssets();
                return task;
            }
            catch
            {
                if (!AssetDatabase.Contains(task)) UnityEngine.Object.DestroyImmediate(task);
                throw;
            }
        }
    }
}
