#if UNITY_EDITOR
using UnityEngine.UIElements;

namespace Game.Performance.Editor
{
    public partial class PerfFrameworkWindow
    {
        #region 页面切换
        private void SelectPage(int index)
        {
            if (index < 0 || index >= mPageInfos.Count) return;

            var info = mPageInfos[index];

            if (mActivePage != null && mActivePageInfo.HasValue)
            {
                mActivePage.OnDeactivate();
                if (mSidebarItems.TryGetValue(mActivePageInfo.Value, out var oldItem))
                {
                    oldItem.style.backgroundColor = UnityEngine.Color.clear;
                }
            }

            mSelectedPageIndex = index;
            mActivePage = GetOrCreatePage(info);
            mActivePageInfo = info;

            if (mSidebarItems.TryGetValue(info, out var newItem))
            {
                newItem.style.backgroundColor = new UnityEngine.Color(0.2f, 0.5f, 0.9f, 0.3f);
                newItem.schedule.Execute(() => MoveSidebarHighlight(newItem)).ExecuteLater(1);
            }

            ShowPageContent(info, mActivePage);
        }

        private void ShowPageContent(PerfPageInfo info, IPerfToolPage page)
        {
            mContentContainer.Clear();

            if (!mPageElements.TryGetValue(info, out var pageElement))
            {
                pageElement = page.CreateUI();
                mPageElements[info] = pageElement;
            }

            mContentContainer.Add(pageElement);
            page.OnActivate();
        }
        #endregion
    }
}
#endif
