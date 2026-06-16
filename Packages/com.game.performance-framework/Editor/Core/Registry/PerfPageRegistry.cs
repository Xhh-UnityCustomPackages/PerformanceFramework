#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 性能工具页面注册表
    /// </summary>
    /// <remarks>
    /// 通过 TypeCache 自动发现所有标记 [PerfPage] 的类型，验证接口实现，按优先级排序，并缓存实例
    /// </remarks>
    public static class PerfPageRegistry
    {
        private static List<PerfPageInfo> sPageInfos;
        private static readonly Dictionary<Type, IPerfToolPage> sPageInstances = new();

        /// <summary>
        /// 获取所有已发现的页面（按Order排序）
        /// </summary>
        public static IReadOnlyList<PerfPageInfo> PageInfos
        {
            get
            {
                if (sPageInfos == null)
                {
                    Collect();
                }
                return sPageInfos;
            }
        }

        /// <summary>
        /// 收集所有标记 [PerfPage] 的页面类型
        /// </summary>
        public static void Collect()
        {
            sPageInfos = new List<PerfPageInfo>(16);
            sPageInstances.Clear();

            var pageKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var typesWithAttribute = TypeCache.GetTypesWithAttribute<PerfPageAttribute>();

            foreach (var type in typesWithAttribute)
            {
                try
                {
                    if (type.IsAbstract || type.IsInterface) continue;

                    if (!typeof(IPerfToolPage).IsAssignableFrom(type))
                    {
                        Debug.LogWarning($"[PerfPageRegistry] {type.Name} 标记了 [PerfPage] 但未实现 IPerfToolPage");
                        continue;
                    }

                    var attribute = (PerfPageAttribute)Attribute.GetCustomAttribute(type, typeof(PerfPageAttribute));
                    if (attribute == null) continue;

                    string pageKey = $"{attribute.Category}|{attribute.Name}";
                    if (!pageKeys.Add(pageKey))
                    {
                        Debug.LogWarning($"[PerfPageRegistry] 重复页面键已跳过: {pageKey} ({type.FullName})");
                        continue;
                    }

                    sPageInfos.Add(new PerfPageInfo(type, attribute));
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[PerfPageRegistry] 收集页面类型失败: {type.FullName}\n{ex}");
                }
            }

            sPageInfos.Sort((a, b) => a.Order.CompareTo(b.Order));
        }

        /// <summary>
        /// 获取或创建页面实例
        /// </summary>
        public static IPerfToolPage GetOrCreatePage(Type pageType)
        {
            if (sPageInstances.TryGetValue(pageType, out var existing))
                return existing;

            try
            {
                var instance = (IPerfToolPage)Activator.CreateInstance(pageType);
                sPageInstances[pageType] = instance;
                return instance;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PerfPageRegistry] 创建页面实例失败: {pageType.FullName}\n{ex}");
                return null;
            }
        }

        /// <summary>
        /// 获取或创建泛型页面实例
        /// </summary>
        public static T GetOrCreatePage<T>() where T : class, IPerfToolPage
        {
            return GetOrCreatePage(typeof(T)) as T;
        }

        /// <summary>
        /// 按分类枚举页面
        /// </summary>
        public static IEnumerable<PerfPageInfo> GetPagesByCategory(PerfPageCategory category)
        {
            foreach (var info in PageInfos)
            {
                if (info.Category == category)
                    yield return info;
            }
        }

        /// <summary>
        /// 清空缓存以重建页面元数据
        /// </summary>
        public static void ClearCache()
        {
            sPageInfos = null;
            sPageInstances.Clear();
        }

        /// <summary>
        /// 兼容旧API
        /// </summary>
        [Obsolete("使用 PageInfos 属性代替")]
        public static IEnumerable<PerfPageInfo> GetAllPages() => PageInfos;
    }
}
#endif
