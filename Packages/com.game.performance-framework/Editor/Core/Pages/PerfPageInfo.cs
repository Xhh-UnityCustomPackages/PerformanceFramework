#if UNITY_EDITOR
using System;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 页面分类
    /// </summary>
    public enum PerfPageCategory
    {
        Collector,  // 数据采集
        Analyzer,   // 分析工具
        Tool        // 优化工具
    }

    /// <summary>
    /// 不可变页面注册信息
    /// </summary>
    public readonly struct PerfPageInfo
    {
        /// <summary>
        /// 页面实现类型
        /// </summary>
        public Type PageType { get; }

        /// <summary>
        /// 页面特性元数据
        /// </summary>
        public PerfPageAttribute Attribute { get; }

        /// <summary>
        /// 显示名称
        /// </summary>
        public string Name => Attribute.Name;

        /// <summary>
        /// 页面分类
        /// </summary>
        public PerfPageCategory Category => Attribute.Category;

        /// <summary>
        /// 排序优先级
        /// </summary>
        public int Order => Attribute.Order;

        public PerfPageInfo(Type pageType, PerfPageAttribute attribute)
        {
            PageType = pageType;
            Attribute = attribute;
        }
    }
}
#endif
