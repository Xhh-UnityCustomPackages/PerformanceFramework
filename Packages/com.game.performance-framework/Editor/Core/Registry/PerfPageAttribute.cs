#if UNITY_EDITOR
using System;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 性能工具页面声明式注册特性
    /// </summary>
    /// <remarks>
    /// 标记此特性的类型会被 PerfPageRegistry 自动发现
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class PerfPageAttribute : Attribute
    {
        public string Name { get; }
        public PerfPageCategory Category { get; }
        public int Order { get; }

        public PerfPageAttribute(string name, PerfPageCategory category, int order = 100)
        {
            Name = name ?? string.Empty;
            Category = category;
            Order = order;
        }
    }
}
#endif
