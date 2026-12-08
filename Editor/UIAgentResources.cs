using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Dongyou.UIAgent.Editor
{
    public static class UIAgentResources
    {
        public sealed class Catalog
        {
            public readonly HashSet<string> allowed = new HashSet<string>(StringComparer.Ordinal);
            public readonly HashSet<string> framework = new HashSet<string>(StringComparer.Ordinal);
            public readonly JArray entries = new JArray();
        }

        public static Catalog Collect(UIAgentTask task)
        {
            Require(task != null && task.profile != null, "请先指定项目资源配置。");
            var result = new Catalog();
            foreach (GameObject frame in task.profile.frameworkPrefabs.Where(p => p != null))
                result.framework.Add(AssetDatabase.GetAssetPath(frame));
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (UnityEngine.Object source in task.profile.commonResources.Concat(task.exclusiveResources).Where(s => s != null))
            {
                string path = AssetDatabase.GetAssetPath(source);
                Require(!string.IsNullOrEmpty(path), "资源必须来自 Project 面板，不能使用场景对象。");
                if (AssetDatabase.IsValidFolder(path))
                {
                    foreach (string guid in AssetDatabase.FindAssets("t:Prefab t:Sprite", new[] { path }))
                        paths.Add(AssetDatabase.GUIDToAssetPath(guid));
                }
                else paths.Add(path);
            }
            foreach (string path in paths)
            {
                if (path.Contains("/UIAgentDrafts/")) continue;
                bool prefab = path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
                if (task.frameworkProvidesNavigation && (IsFrameworkPath(path, result) ||
                    (prefab && AssetDatabase.GetDependencies(path, true).Any(p => IsFrameworkPath(p, result))))) continue;
                if (prefab)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (asset == null || !(asset.transform is RectTransform)) continue;
                    var transforms = asset.GetComponentsInChildren<Transform>(true);
                    var hierarchy = new JArray(transforms.Take(120).Select(t => new JObject
                    {
                        ["path"] = AnimationUtility.CalculateTransformPath(t, asset.transform),
                        ["components"] = new JArray(t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().FullName))
                    }));
                    var rect = (RectTransform)asset.transform;
                    result.entries.Add(new JObject { ["path"] = path, ["kind"] = "prefab", ["usage"] = "template-reference-or-business-mount", ["width"] = rect.rect.width,
                        ["height"] = rect.rect.height, ["hierarchy"] = hierarchy, ["hierarchyTruncated"] = transforms.Length > 120 });
                    result.allowed.Add(path);
                }
                else
                {
                    foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                    {
                        result.entries.Add(new JObject { ["path"] = path, ["kind"] = "sprite", ["spriteName"] = sprite.name,
                            ["width"] = sprite.rect.width, ["height"] = sprite.rect.height,
                            ["border"] = new JArray(sprite.border.x, sprite.border.y, sprite.border.z, sprite.border.w) });
                        result.allowed.Add(path);
                    }
                }
                Require(result.entries.Count <= 2000, "资源范围超过 2000 项，请缩小通用资源文件夹或指定单个 Prefab。");
            }
            // 空目录或没有匹配资源也允许搭建节点，未匹配引用由校验器标记为待补。
            return result;
        }

        public static bool IsFrameworkPath(string path, Catalog catalog)
        {
            if (catalog.framework.Contains(path)) return true;
            // 兼容当前项目的已知框体；其他项目通过 frameworkPrefabs 明确指定。
            return path == "Assets/Res/UI/Common/Prefab/UIFrame/UIPageFrame.prefab" ||
                Path.GetFileNameWithoutExtension(path) == "HUD_MainTopInfo";
        }

        public static Sprite LoadSprite(string path, string spriteName)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            if (!string.IsNullOrEmpty(spriteName)) return sprites.FirstOrDefault(s => s.name == spriteName);
            return sprites.Length == 1 ? sprites[0] : null;
        }

        public static JObject ReadAnnotation(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var file = new FileInfo(path);
            Require(file.Exists && file.Length <= 32 * 1024 * 1024, "标注文件不存在或超过 32 MB。");
            byte[] bytes = File.ReadAllBytes(path);
            Require(bytes.Length >= 8 && Encoding.ASCII.GetString(bytes, 0, 4) == "PXCP", "只支持 PXCP 标注文件。");
            byte[] marker = Encoding.UTF8.GetBytes("{\"artboardId\"");
            for (int i = 4; i <= bytes.Length - marker.Length; i++)
            {
                if (bytes[i] != marker[0]) continue;
                bool match = true;
                for (int k = 1; k < marker.Length; k++) if (bytes[i + k] != marker[k]) { match = false; break; }
                if (!match) continue;
                uint size = BitConverter.ToUInt32(bytes, i - 4);
                if (size == 0 || size > 16 * 1024 * 1024 || i + (long)size > bytes.Length) continue;
                var board = JObject.Parse(Encoding.UTF8.GetString(bytes, i, (int)size));
                Require(board["elements"] is JArray && board["marks"] is JArray, "PXCP 画板结构不受支持。");
                return new JObject { ["name"] = board["name"], ["width"] = board["width"], ["height"] = board["height"],
                    ["elements"] = board["elements"], ["marks"] = board["marks"] };
            }
            throw new InvalidOperationException("没有找到支持的 PXCP 画板；原文件未修改。");
        }

        public static string Rules(UIAgentProfile profile)
        {
            var text = new StringBuilder(profile.projectRules ?? "");
            foreach (TextAsset doc in profile.ruleDocuments.Where(d => d != null))
            {
                string path = AssetDatabase.GetAssetPath(doc);
                Require(path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase), "规则文档仅支持 .md / .txt。");
                text.AppendLine().AppendLine("规则来源：" + path).AppendLine(doc.text);
            }
            Require(text.Length <= 100000, "项目规则超过 10 万字符，请缩小范围。");
            return text.ToString();
        }

        public static string OutputFolder(UIAgentTask task)
        {
            var folder = task.outputFolder != null ? task.outputFolder : task.profile.outputFolder;
            string path = AssetDatabase.GetAssetPath(folder);
            Require(AssetDatabase.IsValidFolder(path) && path.StartsWith("Assets/", StringComparison.Ordinal), "请指定 Assets 内的输出文件夹。");
            CheckedAssetPath(path);
            return path;
        }

        public static string CheckedAssetPath(string path)
        {
            Require(!string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.Ordinal) &&
                !path.Contains("..") && !path.Contains("\\") && !path.Contains(":") && !path.Any(char.IsControl), "输出路径必须位于当前工程 Assets 内。");
            string root = Directory.GetParent(Application.dataPath).FullName;
            string full = Path.GetFullPath(Path.Combine(root, path));
            string boundary = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
            Require(full.StartsWith(boundary, StringComparison.OrdinalIgnoreCase), "输出目录越界。");
            for (var dir = new DirectoryInfo(full); dir != null && dir.FullName.Length >= boundary.Length - 1; dir = dir.Parent)
                if (dir.Exists) Require((dir.Attributes & FileAttributes.ReparsePoint) == 0, "输出路径不能经过目录链接。");
            return full;
        }

        public static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }
    }
}
