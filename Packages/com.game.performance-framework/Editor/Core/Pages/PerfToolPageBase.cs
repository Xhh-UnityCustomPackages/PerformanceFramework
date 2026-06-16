#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 性能工具页面基类
    /// </summary>
    public abstract class PerfToolPageBase : IPerfToolPage
    {
        #region Protected Properties

        /// <summary>
        /// 是否在运行模式
        /// </summary>
        protected bool IsPlaying => EditorApplication.isPlaying;

        /// <summary>
        /// 页面根元素
        /// </summary>
        protected VisualElement Root { get; private set; }

        #endregion

        #region Lifecycle

        public VisualElement CreateUI()
        {
            Root = new VisualElement();
            Root.style.flexGrow = 1;
            BuildUI(Root);
            return Root;
        }

        /// <summary>
        /// 子类实现具体UI构建
        /// </summary>
        protected abstract void BuildUI(VisualElement root);

        public virtual void OnActivate()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public virtual void OnDeactivate()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        public virtual void OnUpdate() { }

        protected virtual void OnPlayModeStateChanged(PlayModeStateChange state) { }

        #endregion

        #region Helper Methods

        /// <summary>
        /// 查询元素（带缓存）
        /// </summary>
        protected T Query<T>(string name = null) where T : VisualElement
        {
            return Root?.Q<T>(name);
        }

        /// <summary>
        /// 创建标题
        /// </summary>
        protected Label CreateTitle(string text)
        {
            var label = new Label(text);
            label.style.fontSize = 20;
            label.style.color = Color.white;
            label.style.marginBottom = 20;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            return label;
        }

        /// <summary>
        /// 创建分组标题
        /// </summary>
        protected Label CreateSectionTitle(string text)
        {
            var label = new Label(text);
            label.style.fontSize = 14;
            label.style.color = new Color(0.8f, 0.8f, 0.8f);
            label.style.marginTop = 16;
            label.style.marginBottom = 8;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            return label;
        }

        /// <summary>
        /// 创建按钮
        /// </summary>
        protected Button CreateButton(string text, System.Action onClick)
        {
            var btn = new Button(onClick) { text = text };
            btn.style.height = 30;
            btn.style.marginTop = 8;
            return btn;
        }

        #endregion
    }
}
#endif
