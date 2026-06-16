#if UNITY_EDITOR
using UnityEngine.UIElements;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 性能工具页面接口
    /// </summary>
    public interface IPerfToolPage
    {
        /// <summary>
        /// 创建页面UI
        /// </summary>
        VisualElement CreateUI();

        /// <summary>
        /// 页面激活时调用
        /// </summary>
        void OnActivate();

        /// <summary>
        /// 页面停用时调用
        /// </summary>
        void OnDeactivate();

        /// <summary>
        /// Editor Update 时调用
        /// </summary>
        void OnUpdate();
    }
}
#endif
