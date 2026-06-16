#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 性能监控工具主窗口
    /// 按功能拆分：
    /// - PerfFrameworkWindow.cs         ← 核心生命周期
    /// - PerfFrameworkWindow.Sidebar.cs ← 侧边栏构建
    /// - PerfFrameworkWindow.Content.cs ← 内容区域与页面切换
    /// </summary>
    public partial class PerfFrameworkWindow : EditorWindow
    {
        #region 常量
        private const string WINDOW_TITLE = "Performance Framework";
        private const string PREFS_SELECTED_PAGE = "PerfFramework_SelectedPage";
        #endregion

        #region 实例字段
        private readonly List<PerfPageInfo> mPageInfos = new();
        private readonly Dictionary<PerfPageInfo, IPerfToolPage> mPageInstances = new();
        private readonly Dictionary<PerfPageInfo, VisualElement> mPageElements = new();
        private readonly Dictionary<PerfPageInfo, VisualElement> mSidebarItems = new();

        private int mSelectedPageIndex;
        private VisualElement mContentContainer;
        private IPerfToolPage mActivePage;
        private PerfPageInfo? mActivePageInfo;
        private VisualElement mSidebarHighlight;
        private VisualElement mSidebarListContainer;
        #endregion

        #region 窗口入口
        [MenuItem("Window/Performance Framework")]
        public static void Open()
        {
            var window = GetWindow<PerfFrameworkWindow>(false, WINDOW_TITLE);
            window.minSize = new Vector2(1000, 600);
            window.Show();
        }
        #endregion

        #region 生命周期
        private void OnEnable()
        {
            CollectPages();
            mSelectedPageIndex = EditorPrefs.GetInt(PREFS_SELECTED_PAGE, 0);
            if (mSelectedPageIndex >= mPageInfos.Count) mSelectedPageIndex = 0;

            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorPrefs.SetInt(PREFS_SELECTED_PAGE, mSelectedPageIndex);
            mActivePage?.OnDeactivate();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state is PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += () =>
                {
                    if (this == null || mContentContainer == null) return;
                    mPageElements.Clear();
                    if (mActivePage != null && mSelectedPageIndex >= 0 && mSelectedPageIndex < mPageInfos.Count)
                    {
                        mActivePage.OnDeactivate();
                        mActivePage = null;
                        SelectPage(mSelectedPageIndex);
                    }
                };
            }
        }

        private void OnEditorUpdate() => mActivePage?.OnUpdate();
        #endregion

        #region UI 入口
        private void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.flexGrow = 1;

            root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape) { Close(); evt.StopPropagation(); }
            }, TrickleDown.TrickleDown);

            var mainContainer = new VisualElement();
            mainContainer.style.flexDirection = FlexDirection.Row;
            mainContainer.style.flexGrow = 1;
            root.Add(mainContainer);

            mainContainer.Add(CreateSidebar());

            mContentContainer = new VisualElement();
            mContentContainer.style.flexGrow = 1;
            mContentContainer.style.backgroundColor = new Color(0.22f, 0.22f, 0.22f);
            mainContainer.Add(mContentContainer);

            if (mPageInfos.Count > 0) SelectPage(mSelectedPageIndex);
        }
        #endregion

        #region 页面管理
        private void CollectPages()
        {
            mPageInfos.Clear();
            mPageInstances.Clear();
            mPageElements.Clear();
            mSidebarItems.Clear();

            foreach (var info in PerfPageRegistry.PageInfos)
                mPageInfos.Add(info);
        }

        private IPerfToolPage GetOrCreatePage(PerfPageInfo info)
        {
            if (mPageInstances.TryGetValue(info, out var existing)) return existing;
            var page = PerfPageRegistry.GetOrCreatePage(info.PageType);
            mPageInstances[info] = page;
            return page;
        }
        #endregion
    }
}
#endif
