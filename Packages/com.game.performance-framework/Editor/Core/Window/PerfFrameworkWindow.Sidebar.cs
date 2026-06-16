#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Performance.Editor
{
    public partial class PerfFrameworkWindow
    {
        #region 侧边栏构建
        private VisualElement CreateSidebar()
        {
            var sidebar = new VisualElement();
            sidebar.style.width = 220;
            sidebar.style.backgroundColor = new Color(0.15f, 0.15f, 0.15f);
            sidebar.style.borderRightWidth = 1;
            sidebar.style.borderRightColor = new Color(0.1f, 0.1f, 0.1f);

            sidebar.Add(CreateSidebarHeader());

            var list = new ScrollView(ScrollViewMode.Vertical);
            list.style.flexGrow = 1;
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;

            mSidebarListContainer = new VisualElement();
            mSidebarListContainer.style.position = Position.Relative;
            list.Add(mSidebarListContainer);

            CreateSidebarHighlight();
            mSidebarListContainer.Add(mSidebarHighlight);
            BuildSidebarGroups();

            sidebar.Add(list);
            return sidebar;
        }

        private VisualElement CreateSidebarHeader()
        {
            var header = new VisualElement();
            header.style.paddingTop = 16;
            header.style.paddingBottom = 16;
            header.style.alignItems = Align.Center;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = new Color(0.1f, 0.1f, 0.1f);

            var title = new Label("Performance");
            title.style.fontSize = 16;
            title.style.color = Color.white;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.Add(title);

            return header;
        }

        private void BuildSidebarGroups()
        {
            var collectors = new List<(int, PerfPageInfo)>();
            var analyzers = new List<(int, PerfPageInfo)>();
            var tools = new List<(int, PerfPageInfo)>();

            for (int i = 0; i < mPageInfos.Count; i++)
            {
                var info = mPageInfos[i];
                switch (info.Category)
                {
                    case PerfPageCategory.Collector: collectors.Add((i, info)); break;
                    case PerfPageCategory.Analyzer: analyzers.Add((i, info)); break;
                    case PerfPageCategory.Tool: tools.Add((i, info)); break;
                }
            }

            if (collectors.Count > 0)
            {
                mSidebarListContainer.Add(CreateSidebarGroup("数据采集", collectors));
            }
            if (analyzers.Count > 0)
            {
                mSidebarListContainer.Add(CreateSidebarGroup("分析工具", analyzers));
            }
            if (tools.Count > 0)
            {
                mSidebarListContainer.Add(CreateSidebarGroup("优化工具", tools));
            }
        }

        private VisualElement CreateSidebarGroup(string title, List<(int index, PerfPageInfo info)> pages)
        {
            var group = new VisualElement();
            group.style.marginTop = 8;

            var header = new Label(title.ToUpper());
            header.style.fontSize = 10;
            header.style.color = new Color(0.6f, 0.6f, 0.6f);
            header.style.paddingLeft = 16;
            header.style.paddingTop = 8;
            header.style.paddingBottom = 4;
            group.Add(header);

            foreach (var (index, info) in pages)
            {
                group.Add(CreateSidebarItem(info, index));
            }

            return group;
        }

        private VisualElement CreateSidebarItem(PerfPageInfo info, int index)
        {
            var item = new VisualElement();
            item.style.flexDirection = FlexDirection.Row;
            item.style.alignItems = Align.Center;
            item.style.paddingLeft = 16;
            item.style.paddingRight = 16;
            item.style.paddingTop = 8;
            item.style.paddingBottom = 8;
            item.style.marginLeft = 8;
            item.style.marginRight = 8;
            item.style.borderTopLeftRadius = 6;
            item.style.borderTopRightRadius = 6;
            item.style.borderBottomLeftRadius = 6;
            item.style.borderBottomRightRadius = 6;

            var label = new Label(info.Name);
            label.style.fontSize = 12;
            label.style.color = new Color(0.85f, 0.85f, 0.85f);
            label.style.flexGrow = 1;
            item.Add(label);

            item.RegisterCallback<ClickEvent>(_ => SelectPage(index));
            item.RegisterCallback<MouseEnterEvent>(_ =>
            {
                if (mSelectedPageIndex != index)
                    item.style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
            });
            item.RegisterCallback<MouseLeaveEvent>(_ =>
            {
                if (mSelectedPageIndex != index)
                    item.style.backgroundColor = Color.clear;
            });

            mSidebarItems[info] = item;
            return item;
        }

        private void CreateSidebarHighlight()
        {
            mSidebarHighlight = new VisualElement();
            mSidebarHighlight.style.position = Position.Absolute;
            mSidebarHighlight.style.borderTopLeftRadius = 6;
            mSidebarHighlight.style.borderBottomLeftRadius = 6;
            mSidebarHighlight.style.borderTopRightRadius = 6;
            mSidebarHighlight.style.borderBottomRightRadius = 6;
            mSidebarHighlight.style.backgroundColor = new Color(0.2f, 0.5f, 0.9f, 0.2f);
            mSidebarHighlight.style.opacity = 0;
            mSidebarHighlight.pickingMode = PickingMode.Ignore;

            mSidebarHighlight.style.transitionProperty = new List<StylePropertyName>
            {
                new("top"), new("left"), new("width"), new("height"), new("opacity")
            };
            mSidebarHighlight.style.transitionDuration = new List<TimeValue>
            {
                new(200, TimeUnit.Millisecond), new(200, TimeUnit.Millisecond),
                new(200, TimeUnit.Millisecond), new(200, TimeUnit.Millisecond),
                new(150, TimeUnit.Millisecond)
            };
        }

        private void MoveSidebarHighlight(VisualElement targetItem)
        {
            if (targetItem == null || mSidebarHighlight == null || mSidebarListContainer == null) return;

            var targetRect = targetItem.worldBound;
            var containerRect = mSidebarListContainer.worldBound;

            mSidebarHighlight.style.top = targetRect.y - containerRect.y;
            mSidebarHighlight.style.left = targetRect.x - containerRect.x;
            mSidebarHighlight.style.width = targetRect.width;
            mSidebarHighlight.style.height = targetRect.height;
            mSidebarHighlight.style.opacity = 1;
        }
        #endregion
    }
}
#endif
