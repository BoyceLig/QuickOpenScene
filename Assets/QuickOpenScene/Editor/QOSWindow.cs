using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace QuickOpenScene
{
    public class QOSWindow : EditorWindow, IHasCustomMenu
    {
        private readonly string[] _sortOptions = { "默认排序", "命名排序" };
        private ReorderableList _sceneBtn;
        private static IList _boundSource;
        private static SceneConfigInfo[] _boundView;
        private static SceneConfigInfo[] _filteredSceneConfigInfos;
        private static SceneConfigInfo[] _filteredSource;
        private static string _filteredSearchText;
        private Vector2 _scrollViewPos;
        private readonly Vector2 _createWindowSize = new Vector2(260, 150);
        private static readonly Vector2 QOSWindowMinSize = new Vector2(320, 260);
        private const float HeaderHeight = 56f;
        private const float SearchHeight = 26f;
        private const float ToolbarHeight = 26f;
        private const float ListHeaderHeight = 22f;
        private const float FooterHeight = 24f;
        private const float SectionGap = 6f;

        private static GUIStyle _titleStyle;
        private static GUIStyle _subtitleStyle;
        private static GUIStyle _countBadgeStyle;
        private static GUIStyle _toolbarButtonStyle;
        private static GUIStyle _toolbarIconButtonStyle;
        private static GUIStyle _popupStyle;
        private static GUIStyle _sectionLabelStyle;
        private static GUIStyle _metaLabelStyle;
        private static GUIStyle _sceneButtonStyle;
        private static GUIStyle _emptyStateStyle;
        private static GUIStyle _versionStyle;
        private static GUIStyle _updateButtonStyle;
        private static GUIContent _sceneIcon, _removeIcon, _plusIcon, _refreshIcon, _editIcon, _groupRemoveIcon;
        private static readonly GUIContent _sceneButtonContent = new GUIContent();
        private static string _searchText = string.Empty;

        private static void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft
            };

            _subtitleStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleLeft
            };

            _countBadgeStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 3, 3)
            };

            _toolbarButtonStyle = new GUIStyle(EditorStyles.toolbarButton)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 4, 3, 3)
            };

            _toolbarIconButtonStyle = new GUIStyle(_toolbarButtonStyle)
            {
                padding = new RectOffset(2, 2, 2, 2)
            };

            _popupStyle = new GUIStyle(EditorStyles.popup)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 16, 0, 0),
                contentOffset = Vector2.zero
            };

            _sectionLabelStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = Vector2.zero
            };

            _metaLabelStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleRight,
                padding = new RectOffset(0, 0, 0, 0),
                contentOffset = Vector2.zero
            };

            _sceneButtonStyle = new GUIStyle("button")
            {
                alignment = TextAnchor.MiddleLeft
            };

            _emptyStateStyle = new GUIStyle(EditorStyles.helpBox)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                padding = new RectOffset(16, 16, 12, 12)
            };

            _versionStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                alignment = TextAnchor.MiddleCenter
            };

            _updateButtonStyle = new GUIStyle(_toolbarButtonStyle)
            {
                alignment = TextAnchor.MiddleCenter
            };

            _sceneIcon = CreateIcon("BuildSettings.SelectedIcon", "打开场景");
            _removeIcon = CreateIcon("TreeEditor.Trash", "从当前分组移除该场景");
            _plusIcon = CreateIcon("Toolbar Plus", "新建一个新的分组并跳转");
            _refreshIcon = CreateIcon("Refresh", "根据绑定路径刷新组内场景");
            _editIcon = CreateIcon("editicon.sml", "修改当前分组属性");
            _groupRemoveIcon = CreateIcon("TreeEditor.Trash", "删除当前分组和组内场景数据");
        }

        private static GUIContent CreateIcon(string id, string tooltip)
        {
            var content = EditorGUIUtility.IconContent(id);
            return new GUIContent(content == null ? null : content.image, tooltip);
        }

        public void AddItemsToMenu(GenericMenu menu)
        {
            menu.AddItem(new GUIContent("添加当前场景到当前分组"), false, () =>
            {
                var scene = SceneManager.GetActiveScene();
                if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
                {
                    Debug.LogWarning("当前场景未保存");
                    return;
                }

                SceneConfigManage.AddScene(Config.CurrGroupIndex, scene.path, SceneConfigInfoType.scenePath);
            });
        }

        [MenuItem(Config.MenuPath.quickOpenSceneWindow)]
        static void Open()
        {
            var mainWindow = GetWindow<QOSWindow>();
            mainWindow.titleContent = new GUIContent("快速打开场景");
            mainWindow.minSize = QOSWindowMinSize;
            mainWindow.Show();
        }

        private static SceneConfigInfo[] GetFilteredSceneConfigInfos(SceneConfigInfo[] source)
        {
            string searchText = _searchText ?? string.Empty;
            if (_filteredSceneConfigInfos != null && ReferenceEquals(_filteredSource, source) &&
                string.Equals(_filteredSearchText, searchText, StringComparison.Ordinal))
            {
                return _filteredSceneConfigInfos;
            }

            var filtered = new List<SceneConfigInfo>(source.Length);
            for (int i = 0; i < source.Length; i++)
            {
                if (CheckSearchResults(source[i])) filtered.Add(source[i]);
            }

            _filteredSource = source;
            _filteredSearchText = searchText;
            _filteredSceneConfigInfos = filtered.ToArray();
            return _filteredSceneConfigInfos;
        }

        void ScenesPanelRefresh()
        {
            SceneConfigInfo[] view = GetSceneConfigInfos;
            bool searching = !string.IsNullOrEmpty(_searchText.Trim());
            if (searching)
            {
                view = GetFilteredSceneConfigInfos(view);
            }

            bool canDrag = !searching && Config.SortbyIndex == 0 && Config.GroupIndexPanel > 0;

            // 拖拽需要可变的 List；数组只用于只读的排序视图
            IList source = view;
            if (canDrag)
            {
                var groups = SceneConfigData.sceneConfig.groupConfigs;
                int index = Config.CurrGroupIndex;
                if (index >= 0 && index < groups.Count) source = groups[index].sceneInfos;
            }

            if (_sceneBtn != null && ReferenceEquals(_boundView, view) && ReferenceEquals(_boundSource, source) &&
                Event.current.commandName != "GroupIndexPanelChange")
            {
                return;
            }

            _boundView = view;
            _boundSource = source;
            _sceneBtn = new ReorderableList(source, typeof(SceneConfigInfo))
            {
                displayAdd = false,
                displayRemove = false,
                draggable = canDrag,
                showDefaultBackground = false,
                headerHeight = 22f,
                footerHeight = 0f,
                drawHeaderCallback = DrawHeaderCallback,
                drawElementCallback = DrawElementCallback,
                onChangedCallback = OnChangedCallback
            };
        }

        void OnDestroy()
        {
            SceneConfigData.instance.SaveDate();
        }

        private void OnEnable()
        {
            if (Config.GroupIndexPanel == 0)
            {
                Config.GroupIndexPanel = 1;
            }

            SceneConfigManage.CheckSceneConfig();
        }

        private static string CurrentGroupName
        {
            get
            {
                string[] names = Config.GroupStr;
                int index = Config.GroupIndexPanel;
                return index > 0 && index < names.Length ? names[index] : (names.Length > 0 ? names[0] : "所有");
            }
        }

        private void DrawHeader(Rect rect)
        {
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);

            Rect titleRect = new Rect(rect.x + 14f, rect.y + 8f, Mathf.Max(40f, rect.width - 124f), 20f);
            GUI.Label(titleRect, "快速打开场景", _titleStyle);

            Rect subtitleRect = new Rect(rect.x + 14f, rect.y + 30f, Mathf.Max(40f, rect.width - 28f), 14f);
            GUI.Label(subtitleRect, "QUICK OPEN SCENE  ·  选择场景快速切换", _subtitleStyle);

            Rect badgeRect = new Rect(rect.xMax - 94f, rect.y + 17f, 80f, 22f);
            GUI.Label(badgeRect, GetSceneConfigInfos.Length + " 个场景", _countBadgeStyle);
        }

        private static MethodInfo _toolbarSearchFieldMethod;

        private static string DrawToolbarSearchField(Rect rect, string text)
        {
            if (_toolbarSearchFieldMethod == null)
            {
                _toolbarSearchFieldMethod = typeof(EditorGUI).GetMethod(
                    "ToolbarSearchField",
                    BindingFlags.NonPublic | BindingFlags.Static,
                    null,
                    new[] { typeof(Rect), typeof(string), typeof(bool) },
                    null);
            }

            if (_toolbarSearchFieldMethod == null)
            {
                return EditorGUI.TextField(rect, text, EditorStyles.toolbarSearchField);
            }

            return (string)_toolbarSearchFieldMethod.Invoke(null, new object[] { rect, text, false });
        }

        private void DrawSearchBar(Rect rect)
        {
            _searchText = DrawToolbarSearchField(rect, _searchText);
        }

        private void DrawGroupToolbar(Rect rect)
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            int groupIndex = Config.CurrGroupIndex;
            bool canRefresh = Config.GroupIndexPanel == 0
                ? groups.Exists(group => group.UseBindPath)
                : groupIndex >= 0 && groupIndex < groups.Count && groups[groupIndex].UseBindPath;

            const float buttonWidth = 28f;
            const float gap = 4f;
            const float popupHeight = 18f;
            const float buttonHeight = 20f;
            float centerY = rect.y + rect.height * 0.5f;
            float popupY = centerY - popupHeight * 0.5f;
            float buttonY = centerY - buttonHeight * 0.5f;
            float x = rect.x;
            GUI.Label(new Rect(x, popupY, 34f, popupHeight), "分组", _sectionLabelStyle);
            x += 36f;

            float popupWidth = Mathf.Max(50f,
                rect.width - 36f - 4f * buttonWidth - 4f * gap);
            EditorGUI.BeginChangeCheck();
            {
                Config.GroupIndexPanel = EditorGUI.Popup(new Rect(x, popupY, popupWidth, popupHeight),
                    Config.GroupIndexPanel, Config.GroupStr, _popupStyle);
                if (EditorGUI.EndChangeCheck())
                {
                    GUIUtility.ExitGUI();
                }
            }

            x += popupWidth + gap;
            if (IconButton(new Rect(x, buttonY, buttonWidth, buttonHeight), _plusIcon, true))
                OpenCreateGroupWindow("Create");
            x += buttonWidth + gap;

            if (IconButton(new Rect(x, buttonY, buttonWidth, buttonHeight), _refreshIcon, canRefresh))
                RefreshBoundGroups();
            x += buttonWidth + gap;

            if (IconButton(new Rect(x, buttonY, buttonWidth, buttonHeight), _editIcon,
                    Config.GroupIndexPanel > 0))
                OpenCreateGroupWindow("Rename");
            x += buttonWidth + gap;

            if (IconButton(new Rect(x, buttonY, buttonWidth, buttonHeight), _groupRemoveIcon,
                    Config.GroupIndexPanel > 0 && groups.Count > 1))
                DeleteCurrentGroup();
        }

        private static bool IconButton(Rect rect, GUIContent content, bool enabled)
        {
            EditorGUI.BeginDisabledGroup(!enabled);
            bool clicked = GUI.Button(rect, content, _toolbarIconButtonStyle);
            EditorGUI.EndDisabledGroup();
            return clicked && Event.current.button == 0;
        }

        private void OpenCreateGroupWindow(string command)
        {
            var window = GetWindow<CreateGroupWindow>(true);
            window.titleContent = new GUIContent(command == "Rename" ? CurrentGroupName + "分组属性" : "创建分组");
            window.minSize = _createWindowSize;
            window.maxSize = _createWindowSize;

            Rect mainRect = position;
            float x = mainRect.x + (mainRect.width - _createWindowSize.x) * 0.5f;
            float y = mainRect.y + mainRect.height * 0.35f;
            window.position = new Rect(x, y, _createWindowSize.x, _createWindowSize.y);
            window.Show();
            window.Focus();
            window.SendEvent(EditorGUIUtility.CommandEvent(command));
        }

        private static void RefreshBoundGroups()
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            if (groups.Count == 0) return;

            try
            {
                int total = groups.Count;
                for (int i = 0; i < total; i++)
                {
                    if (!groups[i].UseBindPath) continue;

                    if (EditorUtility.DisplayCancelableProgressBar("刷新场景信息", groups[i].groupName,
                            (float)(i + 1) / total))
                    {
                        return;
                    }

                    SceneConfigManage.RefreshCurrSceneConfigForPath(i);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void DeleteCurrentGroup()
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            int removeIndex = Config.GroupIndexPanel - 1;
            if (removeIndex < 0 || removeIndex >= groups.Count) return;

            groups.RemoveAt(removeIndex);
            Config.InvalidateGroupStr();
            Config.GroupIndexPanel = Math.Min(removeIndex, groups.Count);
            RefreshGetSceneConfigInfos();
            SceneConfigData.instance.SaveDate();
            GUIUtility.ExitGUI();
        }

        private void DrawSceneList(Rect rect)
        {
            GUI.Box(rect, GUIContent.none);

            SceneConfigInfo[] view = _boundView ?? GetSceneConfigInfos;
            if (view.Length == 0)
            {
                string message = string.IsNullOrEmpty(_searchText.Trim())
                    ? "当前没有场景。拖拽 .unity 文件到窗口即可添加。"
                    : "没有匹配的场景。试试其他关键词，或清空搜索。";
                DrawEmptyState(rect, message);
                return;
            }

            float contentHeight = _sceneBtn.headerHeight + view.Length * _sceneBtn.elementHeight;
            float viewWidth = contentHeight > rect.height ? rect.width - 18f : rect.width;
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(1f, viewWidth), contentHeight);
            _scrollViewPos = GUI.BeginScrollView(rect, _scrollViewPos, viewRect);
            _sceneBtn.DoList(new Rect(0f, 0f, viewRect.width, viewRect.height));
            GUI.EndScrollView();
        }

        private void DrawListHeader(Rect rect)
        {
            int displayCount = _boundView != null ? _boundView.Length : 0;
            const float controlHeight = 18f;
            float controlY = rect.y + (rect.height - controlHeight) * 0.5f;
            GUI.Label(new Rect(rect.x, controlY, 80f, controlHeight), "场景列表", _sectionLabelStyle);
            GUI.Label(new Rect(rect.x + 84f, controlY, 60f, controlHeight),
                displayCount + " 项", _metaLabelStyle);
            GUI.Label(new Rect(rect.xMax - 124f, controlY, 28f, controlHeight), "排序", _sectionLabelStyle);
            Config.SortbyIndex = EditorGUI.Popup(new Rect(rect.xMax - 90f, controlY, 90f, controlHeight),
                Config.SortbyIndex, _sortOptions, _popupStyle);
        }

        private static void DrawEmptyState(Rect rect, string message)
        {
            GUI.Label(rect, message, _emptyStateStyle);
        }

        private static void DrawHeaderCallback(Rect rect)
        {
            string name = CurrentGroupName;
            Rect labelRect = new Rect(rect.x + 8f, rect.y, Mathf.Max(40f, rect.width - 130f), rect.height);
            GUI.Label(labelRect, new GUIContent(name), _sectionLabelStyle);

            if (rect.width > 200f && _boundView != null)
            {
                Rect countRect = new Rect(rect.xMax - 112f, rect.y, 104f, rect.height);
                GUI.Label(countRect, new GUIContent(_boundView.Length + " 项"), _metaLabelStyle);
            }
        }

        private void DrawElementCallback(Rect rect, int index, bool isActive, bool isFocused)
        {
            SceneConfigInfo info = null;
            if (_boundSource != null && index >= 0 && index < _boundSource.Count)
            {
                info = _boundSource[index] as SceneConfigInfo;
            }

            if (info == null) return;

            Rect buttonRect = new Rect(rect.x, rect.y, rect.width - 34f, rect.height);
            Rect removeRect = new Rect(rect.xMax - 30f, rect.y, 30f, rect.height);

            _sceneButtonContent.text = info.sceneName;
            _sceneButtonContent.image = _sceneIcon.image;
            _sceneButtonContent.tooltip = info.scenePath;

            if (GUI.Button(buttonRect, _sceneButtonContent, _sceneButtonStyle))
            {
                if (info.Refresh())
                {
                    SceneConfigData.instance.SaveDate();
                    RefreshGetSceneConfigInfos();
                }

                switch (Event.current.button)
                {
                    case 0:
                        if (IsSceneValid(info) || TryRefreshSceneInfo(info))
                        {
                            bool alreadyOpen = false;
                            for (int i = 0; i < SceneManager.sceneCount; i++)
                            {
                                if (SceneManager.GetSceneAt(i).path == info.scenePath)
                                {
                                    alreadyOpen = true;
                                    break;
                                }
                            }

                            if (!alreadyOpen) OpenScene(info.scenePath);
                        }
                        else
                        {
                            SceneLostDisplayDialog(info);
                        }

                        break;
                    case 1:
                        ShowSceneContextMenu(index, info);
                        break;
                }
            }

            if (GUI.Button(removeRect, _removeIcon) && Event.current.button == 0)
            {
                if (Config.GroupIndexPanel == 0)
                {
                    if (EditorUtility.DisplayDialog("删除警告",
                            $"当前显示的为所有分组，将删除所有分组内的{info.sceneName}场景信息，是否删除？",
                            "删除数据", "取消"))
                    {
                        SceneConfigManage.RemoveSceneInfo(info);
                    }
                }
                else
                {
                    SceneConfigManage.RemoveSceneInfo(Config.CurrGroupIndex, info);
                }

                GUIUtility.ExitGUI();
            }
        }

        private static void ShowSceneContextMenu(int index, SceneConfigInfo info)
        {
            var groups = SceneConfigData.sceneConfig.groupConfigs;
            int sourceGroup = Config.CurrGroupIndex;
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("复制场景名字"), false,
                () => { GUIUtility.systemCopyBuffer = info.sceneName; });
            menu.AddItem(new GUIContent("复制场景路径"), false,
                () => { GUIUtility.systemCopyBuffer = info.scenePath; });
            menu.AddItem(new GUIContent("添加到当前场景"), false, () =>
            {
                if (File.Exists(info.scenePath))
                {
                    EditorSceneManager.OpenScene(info.scenePath, OpenSceneMode.Additive);
                }
                else
                {
                    SceneLostDisplayDialog(info);
                }
            });
            menu.AddItem(new GUIContent("跳转到当前场景"), false, () =>
            {
                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(info.scenePath);
                if (scene != null)
                {
                    EditorUtility.FocusProjectWindow();
                    EditorGUIUtility.PingObject(scene);
                }
                else
                {
                    SceneLostDisplayDialog(info);
                }
            });
            menu.AddItem(new GUIContent("删除当前场景"), false, () =>
            {
                if (Config.GroupIndexPanel > 0)
                {
                    SceneConfigManage.RemoveSceneInfo(Config.CurrGroupIndex, info);
                }
                else if (EditorUtility.DisplayDialog("删除警告",
                             $"当前显示的为所有分组，将删除所有分组内的{info.sceneName}场景信息，是否删除？",
                             "删除数据", "取消"))
                {
                    SceneConfigManage.RemoveSceneInfo(info);
                }
            });

            if (Config.GroupIndexPanel > 0 && sourceGroup >= 0 && sourceGroup < groups.Count)
            {
                for (int i = 0; i < groups.Count; i++)
                {
                    int destination = i;
                    if (groups[i].groupName == groups[sourceGroup].groupName) continue;

                    menu.AddItem(new GUIContent($"复制场景到/{groups[i].groupName} 分组"), false,
                        () => { SceneConfigManage.AddScene(destination, info); });
                }
            }

            menu.ShowAsContext();
        }

        private static void OnChangedCallback(ReorderableList list)
        {
            // 可拖拽时绑定的就是分组的真实 List，顺序已经写回数据
            RefreshGetSceneConfigInfos();
            SceneConfigData.instance.SaveDate();
        }

        private static bool TryRefreshSceneInfo(SceneConfigInfo sceneInfo)
        {
            if (sceneInfo.Refresh())
            {
                SceneConfigData.instance.SaveDate();
                RefreshGetSceneConfigInfos();
            }

            return IsSceneValid(sceneInfo);
        }

        private static bool IsSceneValid(SceneConfigInfo sceneInfo)
        {
            return sceneInfo != null && !string.IsNullOrEmpty(sceneInfo.scenePath) &&
                   AssetDatabase.LoadAssetAtPath<SceneAsset>(sceneInfo.scenePath) != null;
        }

        private static void SceneLostDisplayDialog(SceneConfigInfo info)
        {
            if (info == null) return;

            if (!EditorUtility.DisplayDialog("场景丢失", $"场景{info.sceneName}已丢失，是否删除？", "删除数据", "取消"))
            {
                return;
            }

            if (Config.GroupIndexPanel > 0)
            {
                SceneConfigManage.RemoveSceneInfo(Config.CurrGroupIndex, info);
            }
            else
            {
                SceneConfigManage.RemoveSceneInfo(info);
            }
        }

        private void DrawFooter(Rect rect)
        {
            if (Config.NeedUpdate)
            {
                if (GUI.Button(rect, new GUIContent($"v{Config.currVersion} · 发现新版本，点击查看"),
                        _updateButtonStyle))
                {
                    AboutWindow.OpenAbout();
                }
            }
            else
            {
                GUI.Label(rect, $"v{Config.currVersion} · 已是最新版本", _versionStyle);
            }
        }

        void OnGUI()
        {
            EnsureStyles();
            ScenesPanelRefresh();

            float width = position.width;
            float y = 0f;

            DrawHeader(new Rect(0f, y, width, HeaderHeight));
            y += HeaderHeight + SectionGap;

            DrawSearchBar(new Rect(8f, y, width - 16f, SearchHeight));
            y += SearchHeight + SectionGap;

            DrawGroupToolbar(new Rect(8f, y, width - 16f, ToolbarHeight));
            y += ToolbarHeight + SectionGap;

            DrawListHeader(new Rect(8f, y, width - 16f, ListHeaderHeight));
            y += ListHeaderHeight;

            float footerY = position.height - FooterHeight - 2f;
            float listHeight = Mathf.Max(80f, footerY - 4f - y);
            DrawSceneList(new Rect(8f, y, width - 16f, listHeight));
            DrawFooter(new Rect(0f, footerY, width, FooterHeight));

            HandleSceneDragDrop();
        }

        private static bool IsUnityScenePath(string path)
        {
            return !string.IsNullOrEmpty(path) &&
                   Path.GetExtension(path).Equals(".unity", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsValidSceneDrag()
        {
            string[] paths = DragAndDrop.paths;
            return paths != null && paths.Length > 0 && IsUnityScenePath(paths[0]);
        }

        private static void HandleSceneDragDrop()
        {
            string[] paths = DragAndDrop.paths;
            if (Event.current.type == EventType.DragUpdated)
            {
                if (IsValidSceneDrag())
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Generic;
                }
            }
            else if (Event.current.type == EventType.DragPerform && paths != null && paths.Length > 0)
            {
                foreach (var path in paths)
                {
                    if (!IsUnityScenePath(path)) continue;
                    SceneConfigManage.AddScene(Config.CurrGroupIndex, path, SceneConfigInfoType.scenePath, false);
                }

                SceneConfigData.instance.SaveDate();
            }
        }

        /// <summary>
        /// 匹配搜索结果是否包含字符
        /// </summary>
        /// <param name="sceneConfigInfo">当前的数据</param>
        /// <returns>如果匹配则返回true，不匹配则返回false</returns>
        private static bool CheckSearchResults(SceneConfigInfo sceneConfigInfo)
        {
            if (sceneConfigInfo == null || string.IsNullOrEmpty(sceneConfigInfo.sceneName)) return false;
            if (string.IsNullOrEmpty(_searchText)) return true;

            string[] allSearchText = _searchText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var item in allSearchText)
            {
                if (sceneConfigInfo.sceneName.IndexOf(item, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 打开场景
        /// </summary>
        /// <param name="scenePath">场景路径</param>
        private static void OpenScene(string scenePath)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(Config.SceneIsPlayingWaring);
                GetWindow<QOSWindow>().ShowNotification(new GUIContent(Config.SceneIsPlayingWaring));
                return;
            }

            //判断场景是否需要保存
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(scenePath);
            }
        }

        private static SceneConfigInfo[] _tempSceneConfigInfos;

        /// <summary>
        /// 场景排序（结果缓存，数据变更后由 RefreshGetSceneConfigInfos 失效）
        /// </summary>
        SceneConfigInfo[] GetSceneConfigInfos
        {
            get
            {
                if (_tempSceneConfigInfos != null) return _tempSceneConfigInfos;

                var groups = SceneConfigData.sceneConfig.groupConfigs;
                if (Config.GroupIndexPanel == 0)
                {
                    int count = 0;
                    for (int i = 0; i < groups.Count; i++)
                    {
                        count += groups[i].sceneInfos.Count;
                    }

                    var all = new List<SceneConfigInfo>(count);
                    for (int i = 0; i < groups.Count; i++)
                    {
                        all.AddRange(groups[i].sceneInfos);
                    }

                    _tempSceneConfigInfos = all.ToArray();
                }
                else
                {
                    int index = Config.CurrGroupIndex;
                    _tempSceneConfigInfos = index >= 0 && index < groups.Count
                        ? groups[index].sceneInfos.ToArray()
                        : new SceneConfigInfo[0];
                }

                if (Config.SortbyIndex == 1 && _tempSceneConfigInfos.Length > 1)
                {
                    Array.Sort(_tempSceneConfigInfos);
                }

                return _tempSceneConfigInfos;
            }
        }

        /// <summary>
        /// 标记重新获取数据
        /// </summary>
        public static void RefreshGetSceneConfigInfos()
        {
            _tempSceneConfigInfos = null;
            _filteredSceneConfigInfos = null;
            _filteredSource = null;
            _filteredSearchText = null;
        }
    }
}
