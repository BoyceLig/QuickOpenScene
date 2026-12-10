using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace QuickOpenScene
{
    public class SceneConfigManage : Editor
    {
        [MenuItem(Config.MenuPath.addCurrScene)]
        static void AddCurrSceneConfig()
        {
            CheckSceneConfig();
            string[] guids = Selection.assetGUIDs;
            if (guids == null || guids.Length == 0) return;

            var direPaths = new List<string>();
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;

                if (Directory.Exists(path))
                {
                    direPaths.Add(path);
                }
                else if (Path.GetExtension(path).Equals(".unity", StringComparison.OrdinalIgnoreCase))
                {
                    AddScene(Config.CurrGroupIndex, path, SceneConfigInfoType.scenePath, false);
                }
            }

            // 没有选中目录时不要退化成全库搜索
            if (direPaths.Count > 0)
            {
                foreach (var sceneGuid in AssetDatabase.FindAssets("t:Scene", direPaths.ToArray()))
                {
                    AddScene(Config.CurrGroupIndex, sceneGuid, SceneConfigInfoType.sceneGUID, false);
                }
            }

            SceneConfigData.instance.SaveDate();
        }

        [MenuItem(Config.MenuPath.addGroupFromScene)]
        static void AddGroupFromScene()
        {
            string[] guids = Selection.assetGUIDs;
            if (guids == null || guids.Length == 0)
            {
                return;
            }

            try
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("通过路径添加分组",
                            $"添加分组 {i + 1}/{guids.Length}", (float)(i + 1) / guids.Length))
                    {
                        return;
                    }

                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) continue;

                    string name = Path.GetFileNameWithoutExtension(path);
                    var groups = SceneConfigData.sceneConfig.groupConfigs;
                    int existing = -1;
                    for (int j = 0; j < groups.Count; j++)
                    {
                        if (groups[j].groupName == name)
                        {
                            existing = j;
                            break;
                        }
                    }

                    int targetIndex;
                    if (existing >= 0)
                    {
                        // 已处理同名分组时不能再继续无条件新建
                        switch (EditorUtility.DisplayDialogComplex("重名", "当前目录分组命名重复，覆盖还是新建？", "覆盖", "跳过", "新建"))
                        {
                            case 0: // 覆盖
                                groups[existing].UseBindPath = true;
                                groups[existing].Path = path;
                                groups[existing].RefreshType = GroupConfigInfo.Type.Sync;
                                targetIndex = existing;
                                break;
                            case 1: // 跳过
                                Config.GroupIndexPanel = existing + 1;
                                continue;
                            default: // 新建
                                name = CreateGroupWindow.NameAdd(name);
                                groups.Add(new GroupConfigInfo(name, true, GroupConfigInfo.Type.Sync, path,
                                    new List<SceneConfigInfo>()));
                                targetIndex = groups.Count - 1;
                                break;
                        }
                    }
                    else
                    {
                        groups.Add(new GroupConfigInfo(name, true, GroupConfigInfo.Type.Sync, path,
                            new List<SceneConfigInfo>()));
                        targetIndex = groups.Count - 1;
                    }

                    Config.InvalidateGroupStr();
                    Config.GroupIndexPanel = targetIndex + 1;
                    RefreshCurrSceneConfigForPath(targetIndex);
                }

                SceneConfigData.instance.SaveDate();
                Debug.Log("通过路径创建完成");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>
        /// 根据当前path刷新路径的场景,自动判断刷新类型
        /// </summary>
        /// <param name="currGroupIndex"></param>
        public static void RefreshCurrSceneConfigForPath(int currGroupIndex)
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            if (currGroupIndex < 0 || currGroupIndex >= groups.Count) return;

            GroupConfigInfo currGroupConfig = groups[currGroupIndex];
            string path = currGroupConfig.Path;

            //增加路径判断，防止路径变更后路径不匹配
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("路径为空");
                return;
            }

            if (!Directory.Exists(path))
            {
                Debug.LogError("路径不存在，请重新设置");
                return;
            }

            //查找路径内的所有场景文件
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { path });
            if (sceneGuids == null || sceneGuids.Length == 0)
            {
                return;
            }

            bool changed = false;
            if (currGroupConfig.RefreshType == GroupConfigInfo.Type.Sync && currGroupConfig.sceneInfos.Count > 0)
            {
                currGroupConfig.sceneInfos.Clear();
                changed = true;
            }

            int countBeforeAdd = currGroupConfig.sceneInfos.Count;
            foreach (var sceneGuid in sceneGuids)
            {
                AddScene(currGroupIndex, sceneGuid, SceneConfigInfoType.sceneGUID, false);
            }

            if (changed || currGroupConfig.sceneInfos.Count != countBeforeAdd)
            {
                QOSWindow.RefreshGetSceneConfigInfos();
                SceneConfigData.instance.SaveDate();
            }
        }

        [MenuItem(Config.MenuPath.addAllScene)]
        static void AddAllSceneConfig()
        {
            CheckSceneConfig();
            foreach (var guid in AssetDatabase.FindAssets("t:Scene"))
            {
                AddScene(Config.CurrGroupIndex, guid, SceneConfigInfoType.sceneGUID, false);
            }

            SceneConfigData.instance.SaveDate();
        }

        /// <summary>
        /// 添加场景到配置文件
        /// </summary>
        /// <param name="groupIndex">分组数(不是面板的分组数)</param>
        /// <param name="info">路径或者guid</param>
        /// <param name="sceneConfigInfoType">info 的类型</param>
        public static void AddScene(int groupIndex, string info, SceneConfigInfoType sceneConfigInfoType,
            bool saveImmediately = true)
        {
            if (groupIndex < 0 || groupIndex >= SceneConfigData.sceneConfig.groupConfigs.Count ||
                string.IsNullOrEmpty(info)) return;

            string path = sceneConfigInfoType == SceneConfigInfoType.sceneGUID
                ? AssetDatabase.GUIDToAssetPath(info)
                : info;
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets", StringComparison.Ordinal) ||
                !Path.GetExtension(path).Equals(".unity", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
            {
                return;
            }

            AddScene(groupIndex, new SceneConfigInfo(path, SceneConfigInfoType.scenePath), saveImmediately);
        }

        /// <summary>
        /// 添加场景到配置文件
        /// </summary>
        /// <param name="groupIndex">分组数(不是面板的分组数)</param>
        /// <param name="sceneConfigInfo">场景数据</param>
        public static void AddScene(int groupIndex, SceneConfigInfo sceneConfigInfo, bool saveImmediately = true)
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            if (groupIndex < 0 || groupIndex >= groups.Count || sceneConfigInfo == null ||
                string.IsNullOrEmpty(sceneConfigInfo.scenePath) || string.IsNullOrEmpty(sceneConfigInfo.sceneGUID) ||
                string.IsNullOrEmpty(sceneConfigInfo.sceneName))
            {
                return;
            }

            if (groups[groupIndex].sceneInfos.Any(item => item.sceneGUID == sceneConfigInfo.sceneGUID)) return;

            groups[groupIndex].sceneInfos.Add(sceneConfigInfo);
            QOSWindow.RefreshGetSceneConfigInfos();

            // 批量添加时由调用方统一保存和记日志，避免每条场景都整份写盘
            if (saveImmediately)
            {
                SceneConfigData.instance.SaveDate();
                Debug.Log("添加 " + sceneConfigInfo.sceneName + " 场景到分组" + groups[groupIndex].groupName + " 成功！");
            }
        }

        /// <summary>
        /// 在配置文件内删除对应分组内的场景配置信息
        /// </summary>
        /// <param name="groupIndex">分组数(不是面板的分组数)</param>
        /// <param name="sceneConfigInfo">场景的配置信息</param>
        public static void RemoveSceneInfo(int groupIndex, SceneConfigInfo sceneConfigInfo)
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            if (groupIndex < 0 || groupIndex >= groups.Count || sceneConfigInfo == null) return;

            if (groups[groupIndex].sceneInfos.Remove(sceneConfigInfo))
            {
                QOSWindow.RefreshGetSceneConfigInfos();
                SceneConfigData.instance.SaveDate();
                Debug.Log("删除 " + sceneConfigInfo.sceneName + " 场景成功！");
            }
        }

        /// <summary>
        /// 删除所有分组内的当前场景配置信息
        /// </summary>
        /// <param name="sceneConfigInfo">场景的配置信息</param>
        public static void RemoveSceneInfo(SceneConfigInfo sceneConfigInfo)
        {
            if (sceneConfigInfo == null) return;

            bool changed = false;
            foreach (var group in SceneConfigData.sceneConfig.groupConfigs)
            {
                // 倒序遍历，避免删除元素时跳过后面的数据
                for (int i = group.sceneInfos.Count - 1; i >= 0; i--)
                {
                    if (group.sceneInfos[i] != sceneConfigInfo) continue;

                    group.sceneInfos.RemoveAt(i);
                    changed = true;
                    Debug.Log("删除 " + group.groupName + " 分组内的 " + sceneConfigInfo.sceneName + " 场景成功！");
                }
            }

            if (changed)
            {
                QOSWindow.RefreshGetSceneConfigInfos();
                SceneConfigData.instance.SaveDate();
            }
        }

        /// <summary>
        /// 获取升级日志的日志信息
        /// </summary>
        /// <returns></returns>
        public static void GetLogText()
        {
            if (Config.NeedUpdate && !Config.ChangeLogIsDown)
            {
                new GetVersionInformation().GetOnlineLog();
            }
            else
            {
                string path = Config.PluginPath + "/ChangeLog.txt";
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                Config.LogText = asset != null ? asset.text : string.Empty;
            }
        }

        /// <summary>
        /// 获取插件路径
        /// </summary>
        /// <returns>插件根路径（最后不带/）</returns>
        public static string GetPluginPath()
        {
            string[] guids = AssetDatabase.FindAssets("GithubJsonData");
            if (guids != null && guids.Length > 0)
            {
                foreach (string guid in guids)
                {
                    string tempPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (tempPath.Contains("QuickOpenScene/Editor/GithubJsonData.cs") ||
                        tempPath.Contains("com.boycelig.quickopenscene/Editor/GithubJsonData.cs"))
                    {
                        string githubJsonDataPath = AssetDatabase.GUIDToAssetPath(guid);
                        return githubJsonDataPath.Remove(githubJsonDataPath.IndexOf("/Editor/GithubJsonData.cs"));
                    }
                }
            }

            return null;
        }


        /// <summary>
        /// 检查SceneConfig分组
        /// </summary>
        public static void CheckSceneConfig()
        {
            if (SceneConfigData.sceneConfig.groupConfigs.Count == 0)
            {
                SceneConfigData.sceneConfig.groupConfigs.Add(
                    new GroupConfigInfo("Default", new List<SceneConfigInfo>()));
            }
        }
    }
}