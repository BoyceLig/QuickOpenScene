using System;
using System.ComponentModel;
using UnityEditor;
using UnityEngine;

namespace QuickOpenScene
{
    /// <summary>
    /// Json获取的数据
    /// </summary>
    public enum GetJsonType
    {
        LatestTag, LatestDownloadURL
    }

    /// <summary>
    /// 单个场景数据类型
    /// </summary>
    public enum SceneConfigInfoType
    {
        scenePath, sceneGUID
    }

    public class Config
    {
        //当前版本
        public const string currVersion = "2.0.0";

        public const string sceneConfigDatePath = "UserSettings/QOSUserSettings.asset";

        //菜单路径
        public struct MenuPath
        {
            public const string quickOpenSceneWindow = "Tools/Quick Open Scene/快速打开场景 %&X";
            public const string aboutWindow = "Tools/Quick Open Scene/关于";
            public const string refreshQOSWindow = "Tools/Quick Open Scene/刷新主界面";
            public const string addCurrScene = "Assets/Tools/Quick Open Scene/添加当前目录场景或此场景到当前分组";
            public const string addGroupFromScene = "Assets/Tools/Quick Open Scene/以当前目录为分组创建并同步场景";
            public const string addAllScene = "Assets/Tools/Quick Open Scene/添加所有场景到当前分组";
        }

        //关于界面的数据
        public struct URL
        {
            public const string github = "https://github.com/BoyceLig/QuickOpenScene";
            public const string githubIssues = "https://github.com/BoyceLig/QuickOpenScene/issues";
            public const string githubReleases = "https://github.com/BoyceLig/QuickOpenScene/releases";
            public const string githubLatestAPI = "https://api.github.com/repos/BoyceLig/QuickOpenScene/releases/latest";
            public const string githubChangeLog = "https://raw.githubusercontent.com/BoyceLig/QuickOpenScene/main/Assets/QuickOpenScene/ChangeLog.txt";
            public const string qqGroup = "https://jq.qq.com/?_wv=1027&k=7ap29Woh";
        }

        static string pluginPath;
        /// <summary>
        /// 获取插件的路径
        /// </summary>
        public static string PluginPath
        {
            get
            {
                if (string.IsNullOrEmpty(pluginPath))
                {
                    pluginPath = EditorUserSettings.GetConfigValue("PluginPath");
                }

                // 缓存有效时不要再做一次全库 AssetDatabase.FindAssets
                if (string.IsNullOrEmpty(pluginPath) || !System.IO.Directory.Exists(pluginPath))
                {
                    string found = SceneConfigManage.GetPluginPath();
                    if (!string.IsNullOrEmpty(found))
                    {
                        SetValue(ref pluginPath, "PluginPath", found);
                    }
                }

                return pluginPath ?? string.Empty;
            }
        }

        static string latestVersion;
        /// <summary>
        /// 最新版本
        /// </summary>
        public static string LatestVersion
        {
            get
            {
                if (latestVersion == null)
                {
                    latestVersion = SessionState.GetString("QuickOpenSceneLatestVersion", currVersion);
                }
                return latestVersion;
            }
            set
            {
                if (string.IsNullOrEmpty(value) || latestVersion == value) return;
                latestVersion = value;
                SessionState.SetString("QuickOpenSceneLatestVersion", value);
            }
        }

        static string latestDownloadURL;
        /// <summary>
        /// 最新版本下载地址
        /// </summary>
        public static string LatestDownloadURL
        {
            get
            {
                if (latestDownloadURL == null)
                {
                    latestDownloadURL = SessionState.GetString("QuickOpenSceneLatestDownloadURL", URL.githubReleases);
                }
                return latestDownloadURL;
            }
            set
            {
                if (latestDownloadURL != value)
                {
                    latestDownloadURL = value;
                    SessionState.SetString("QuickOpenSceneLatestDownloadURL", value);
                }

            }
        }

        static bool versionIsDown;
        /// <summary>
        /// 是否下载完成
        /// </summary>
        public static bool VersionIsDown
        {
            get
            {
                versionIsDown = SessionState.GetBool("VersionIsDown", false);
                return versionIsDown;
            }
            set
            {
                SessionState.SetBool("VersionIsDown", value);
                versionIsDown = value;
            }
        }

        static bool changeLogIsDown;
        public static bool ChangeLogIsDown
        {
            get
            {
                changeLogIsDown = SessionState.GetBool("ChangeLogIsDown", false);
                return changeLogIsDown;
            }
            set
            {
                if (changeLogIsDown != value)
                {
                    SessionState.SetBool("ChangeLogIsDown", value);
                    changeLogIsDown = value;
                }
            }
        }

        /// <summary>
        /// 是否需要更新
        /// </summary>
        public static bool NeedUpdate
        {
            get
            {
                return TryParseVersion(currVersion, out var current) &&
                       TryParseVersion(LatestVersion, out var latest) &&
                       current < latest;
            }
        }

        static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text)) return false;

            string value = text.Trim();
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(1).Trim();
            }

            // 兼容 1.9.8-beta 这类预发布 tag
            int suffix = value.IndexOf('-');
            if (suffix > 0)
            {
                value = value.Substring(0, suffix);
            }

            return Version.TryParse(value, out version);
        }

        static int sortbyIndex;
        /// <summary>
        /// 排序选项
        /// </summary>
        public static int SortbyIndex
        {
            get
            {
                if (sortbyIndex == 0)
                {
                    sortbyIndex = SessionState.GetInt("SortbyIndex", 0);
                }
                return sortbyIndex;
            }

            set
            {
                if (sortbyIndex != value)
                {
                    QOSWindow.RefreshGetSceneConfigInfos();
                    SessionState.SetInt("SortbyIndex", value);
                    sortbyIndex = value;

                }
            }
        }

        static int groupIndexPanel = -1;
        /// <summary>
        /// 当前分组的面板序号
        /// </summary>
        public static int GroupIndexPanel
        {
            get
            {
                int count = SceneConfigData.sceneConfig.groupConfigs.Count;
                if (groupIndexPanel < 0)
                {
                    groupIndexPanel = SessionState.GetInt("GroupIndexPanel", 0);
                }

                // 分组被删除后 SessionState 里可能残留越界的序号
                if (groupIndexPanel < 0) groupIndexPanel = 0;
                if (groupIndexPanel > count) groupIndexPanel = count;
                return groupIndexPanel;
            }
            set
            {
                int count = SceneConfigData.sceneConfig.groupConfigs.Count;
                int clamped = value < 0 ? 0 : (value > count ? count : value);
                if (clamped == groupIndexPanel) return;

                groupIndexPanel = clamped;
                SessionState.SetInt("GroupIndexPanel", clamped);
                QOSWindow.RefreshGetSceneConfigInfos();

                // 不要为了发一个事件而新建窗口
                foreach (var window in Resources.FindObjectsOfTypeAll<QOSWindow>())
                {
                    window.SendEvent(EditorGUIUtility.CommandEvent("GroupIndexPanelChange"));
                }
            }
        }

        /// <summary>
        /// 当前面板分组所对应的数据分组index数
        /// </summary>
        public static int CurrGroupIndex
        {
            get => GroupIndexPanel > 0 ? GroupIndexPanel - 1 : 0;
        }

        static int autoOpenAbout;
        /// <summary>
        /// 需要更新时是否自动打开关于面板
        /// </summary>
        public static int AutoOpenAbout
        {
            get => GetValue(ref autoOpenAbout, "AutoOpenAbout", 0);
            set => SetValue(ref autoOpenAbout, "AutoOpenAbout", value);
        }

        static DateTime updateTime;
        public static DateTime UpdateTime
        {
            get
            {
                if (updateTime == DateTime.MinValue)
                {
                    if (!DateTime.TryParse(EditorUserSettings.GetConfigValue("UpdateTime"), out updateTime))
                    {
                        UpdateTime = new DateTime(1971, 1, 1);
                    }
                }
                //Debug.Log(updateTime.ToString());
                return updateTime;
            }
            set
            {
                if (updateTime != value)
                {
                    updateTime = value;
                    EditorUserSettings.SetConfigValue("UpdateTime", value.ToString());
                }
            }
        }

        static string[] groupStr;
        /// <summary>
        /// 面板分组
        /// </summary>
        public static string[] GroupStr
        {
            get
            {
                if (groupStr == null || groupStr.Length != SceneConfigData.sceneConfig.groupConfigs.Count + 1)
                {
                    groupStr = new string[SceneConfigData.sceneConfig.groupConfigs.Count + 1];
                    groupStr[0] = ("所有");
                    for (int i = 0; i < SceneConfigData.sceneConfig.groupConfigs.Count; i++)
                    {
                        groupStr[i + 1] = SceneConfigData.sceneConfig.groupConfigs[i].groupName;
                    }
                }
                return groupStr;
            }
            set
            {
                if (groupStr != value)
                {
                    groupStr = value;
                }
            }
        }

        public static void InvalidateGroupStr()
        {
            groupStr = null;
        }

        static string logText;
        public static string LogText
        {
            get
            {
                if (logText == null)
                {
                    logText = SessionState.GetString("QOSLogText", null);
                    if (logText == null)
                    {
                        // 插件被挪走或 ChangeLog 缺失时，LoadAssetAtPath 会返回 null
                        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(PluginPath + "/ChangeLog.txt");
                        logText = asset != null ? asset.text : string.Empty;
                    }
                }
                return logText;
            }
            set
            {
                if (logText != value)
                {
                    SessionState.SetString("QOSLogText", value);
                    logText = value;
                }
            }
        }

        /// <summary>
        /// 属性中的获取数据，如果为空则创建一个默认的并储存到 EditorUserSettings
        /// </summary>
        /// <typeparam name="T">数据的类型</typeparam>
        /// <param name="name">储存命名</param>
        /// <param name="t">私有函数</param>
        /// <param name="defaultValue">默认数值</param>
        /// <returns>最终的数值</returns>
        static T GetValue<T>(ref T t, string name, T defaultValue)
        {
            if (t == null)
            {
                string temp = EditorUserSettings.GetConfigValue(name);
                if (temp == null)
                {
                    SetValue(ref t, name, defaultValue);
                }
                else
                {
                    TypeConverter converter = TypeDescriptor.GetConverter(typeof(T));
                    t = (T)converter.ConvertFrom(temp);
                }
            }
            return t;
        }

        /// <summary>
        /// 赋值并保存到 EditorUserSettings
        /// </summary>
        /// <typeparam name="T">数据类型</typeparam>
        /// <param name="name">储存命名</param>
        /// <param name="t">私有函数</param>
        /// <param name="value">值</param>
        /// <returns>最终的数值</returns>
        static void SetValue<T>(ref T t, string name, T value)
        {
            if (t == null || !t.Equals(value))
            {
                EditorUserSettings.SetConfigValue(name, value.ToString());
                t = value;
            }

        }
        
        //Debug
        public const string SceneIsPlayingWaring = "当前正在运行，请停止运行后切换场景";
    }
}
