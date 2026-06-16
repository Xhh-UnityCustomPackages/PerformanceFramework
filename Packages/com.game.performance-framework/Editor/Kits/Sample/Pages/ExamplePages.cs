#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Performance.Editor
{
    /// <summary>
    /// 帧性能采集器页面示例
    /// </summary>
    [PerfPage("帧性能采集", PerfPageCategory.Collector, order: 0)]
    public class FrameCollectorPage : PerfToolPageBase
    {
        private Label mStatusLabel;

        protected override void BuildUI(VisualElement root)
        {
            // root.style.padding = 20;

            root.Add(CreateTitle("帧性能数据采集"));

            mStatusLabel = new Label("页面已加载");
            mStatusLabel.style.fontSize = 14;
            mStatusLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
            root.Add(mStatusLabel);

            var startBtn = CreateButton("开始采集", () => Debug.Log("开始采集"));
            startBtn.style.width = 120;
            root.Add(startBtn);
        }

        public override void OnActivate()
        {
            base.OnActivate();
            mStatusLabel.text = "页面已激活";
        }

        public override void OnDeactivate()
        {
            base.OnDeactivate();
            mStatusLabel.text = "页面已停用";
        }
    }

    /// <summary>
    /// 性能分析页面示例
    /// </summary>
    [PerfPage("瓶颈分析", PerfPageCategory.Analyzer, order: 100)]
    public class BottleneckAnalyzerPage : PerfToolPageBase
    {
        protected override void BuildUI(VisualElement root)
        {
            // root.style.padding = 20;
            root.Add(CreateTitle("CPU/GPU 瓶颈分析"));
            root.Add(CreateSectionTitle("分析选项"));
            root.Add(CreateButton("开始分析", () => Debug.Log("开始分析")));
        }
    }

    /// <summary>
    /// 资源优化工具页面示例
    /// </summary>
    [PerfPage("资源优化", PerfPageCategory.Tool, order: 200)]
    public class ResourceOptimizerPage : PerfToolPageBase
    {
        protected override void BuildUI(VisualElement root)
        {
            // root.style.padding = 20;
            root.Add(CreateTitle("资源优化工具"));
            root.Add(CreateSectionTitle("检测项"));
            root.Add(CreateButton("扫描项目", () => Debug.Log("扫描项目")));
        }
    }
}
#endif
