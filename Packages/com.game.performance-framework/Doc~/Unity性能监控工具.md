---
created: 2026-06-16
updated: 2026-06-16
tags:
  - 性能优化
categories: Unity
---
## 一、概述

### 1.1 工具定位

本工具旨在为Unity开发者提供一套**一体化、智能化**的性能监控与优化解决方案。工具深度集成Unity Editor，在原生Profiler能力基础上，扩展自定义数据采集、可视化分析、一键修复和AI智能诊断四大核心能力，帮助开发者快速定位并解决性能瓶颈。

### 1.2 核心功能矩阵

| 模块         | 功能             | 描述                                     |
| ---------- | -------------- | -------------------------------------- |
| **数据源采集**  | FrameProfiler  | 帧级性能数据采集，含CPU/GPU各子系统耗时                |
|            | MemoryProfiler | 内存快照与实时监控，含各类内存分配追踪                    |
|            | 自定义Profiler    | 扩展Profiler模块，采集自定义业务指标                 |
| **数据分析**   | 可视化图表          | 多维度性能曲线、热力图、火焰图                        |
|            | Shader复杂度分析    | Shader指令数、寄存器占用、变体膨胀检测                 |
|            | 卡顿点定位          | 自动标记掉帧帧，定位Top耗时函数调用栈                   |
|            | 瓶颈识别           | CPU/GPU/内存/IO四维瓶颈自动判定                  |
| **一键修复**   | 资源优化           | 自动检测并压缩纹理、网格、音频等资源                     |
|            | 设置项优化          | 推荐QualitySettings、GraphicsSettings最优配置 |
| **AI分析报告** | 性能总结           | 自然语言生成测试周期性能总览                         |
|            | 分析报告           | 结构化输出瓶颈详情与根因分析                         |
|            | 优化建议           | 针对性给出可落地的优化方案                          |

### 1.3 适用范围与兼容性

- **目标Unity版本**：2022.3 LTS+（需要验证以下API可用性）
  - `ProfilerRecorder` API: Unity 2020.2+
  - `ProfilerCounterValue<T>`: Unity 2021.2+
  - Memory Profiler Package: 1.0.0+ (Unity 2022.2+)
  - `com.unity.profiling.core`: 1.0.2+
- **目标平台**：
  - **Editor**: 完整功能支持（采集、分析、可视化、AI报告、一键优化）
  - **Runtime**: 仅支持基础数据采集（ProfilerRecorder、自定义计数器）
  - **发布平台**: Standalone、Android、iOS运行时采集；Editor-only API（ShaderUtil、Memory Profiler深度分析）不可用
- **实现范围**：部分能力属于”AI辅助分析”或”外部工具补充”，不应作为核心依赖。MVP阶段优先实现基础采集和可视化。

## 二、模块详细设计

### 2.1 数据源采集模块

#### 2.1.1 帧性能采集器（FrameDataCollector）

**技术方案**：基于 `Unity.Profiling.ProfilerRecorder` API 实现低开销的帧级数据采集。注意：可用计数器名称和类别依赖Unity版本与平台，需先通过官方文档或运行时检测确认可用计数器。
```csharp
// 核心采集示例
using Unity.Profiling;
public class FrameDataCollector : MonoBehaviour
{
    private ProfilerRecorder mainThreadTimeRecorder;
    private ProfilerRecorder renderThreadTimeRecorder;
    private ProfilerRecorder gpuTimeRecorder;
    
    void OnEnable()
    {
        mainThreadTimeRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Internal, "Main Thread Time");
        renderThreadTimeRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render, "Render Thread Time");
        gpuTimeRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.GPU, "GPU Time");
    }
}
```

> 备注：Unity的Profiler计数器名称并非全部版本一致，建议以运行时可探测计数器为准。
**采集指标清单**：

|类别|指标|说明|
|---|---|---|
|CPU|Main Thread Time|主线程每帧耗时|
|CPU|Render Thread Time|渲染线程耗时|
|CPU|Scripts Time|脚本逻辑耗时（MonoBehaviour生命周期）|
|CPU|Physics Time|物理模拟耗时|
|CPU|Animation Time|动画系统耗时|
|CPU|GC Alloc / Frame|每帧GC分配量|
|GPU|GPU Time|GPU渲染耗时|
|GPU|Draw Calls|Draw Call数量|
|GPU|Triangles / Vertices|三角面/顶点数|
|GPU|SetPass Calls|SetPass调用次数|
|帧率|FPS|实时帧率|
|帧率|Frame Delta Time|帧间隔时间|

#### 2.1.2 内存追踪器（MemoryTracker）

**运行环境**：⚠️ 深度分析仅限Editor（Memory Profiler Package），Runtime仅支持基础内存统计

**技术方案**：集成 Unity Memory Profiler Package，通过官方提供的扩展点采集深度内存数据并与自定义元数据关联。需要确认目标Unity版本是否支持所需Memory Profiler接口，并避免使用内部或过时API。

**采集指标清单**：

|类别|指标|说明|
|---|---|---|
|总内存|Total Used Memory|总已用内存|
|托管内存|Mono Heap Size|托管堆大小|
|托管内存|GC Reserved Memory|GC预留内存|
|托管内存|GC Used Memory|GC已用内存|
|资源内存|Texture Memory|纹理内存占用|
|资源内存|Mesh Memory|网格内存占用|
|资源内存|Audio Memory|音频内存占用|
|资源内存|Asset Count|各类资源实例数量|
|原生内存|Native Allocations|原生内存分配追踪|

#### 2.1.3 自定义Profiler扩展

**技术方案**：
1. 安装 `com.unity.profiling.core` 包（[官方文档](https://docs.unity3d.com/cn/current/Manual/profiler-adding-information-code-intro.html)）
2. 通过 `ProfilerCounterValue<T>` 定义自定义计数器
3. 使用 `ProfilerMarker` / `ProfilerRecorder` 关联自定义计数器，并在Editor中展示。

> 备注：Unity对自定义Profiler模块的支持依赖版本和编辑器API，部分功能可能仅限Editor端。脚本化创建 `ProfilerModule` 需要先确认当前Unity版本的可用性。

```csharp
// 自定义计数器定义
public static class CustomProfilerCounters
{
    public static readonly ProfilerCategory CustomCategory = 
        new ProfilerCategory("Custom Metrics");
    
    public static readonly ProfilerCounterValue<float> NetworkLatency = 
        new ProfilerCounterValue<float>(CustomCategory, "Network Latency", 
            ProfilerMarkerDataUnit.TimeMilliseconds);
    
    public static readonly ProfilerCounterValue<int> ActiveEnemies = 
        new ProfilerCounterValue<int>(CustomCategory, "Active Enemies", 
            ProfilerMarkerDataUnit.Count);
}
```


#### 2.1.4 数据存储与传输
- **本地存储**：以二进制格式保存Profiler快照（`.data`文件）
- **实时传输**：Editor-Player间通过Unity原生Profiler通道传输，需明确定义传输协议与开销控制，避免影响目标玩家运行性能
- **数据格式**：支持导出为JSON/CSV格式便于二次分析

### 2.2 数据分析模块

#### 2.2.1 可视化/图形化界面

**界面布局设计**：
```
+----------------------------------------------------------+
| [工具栏] 开始采集 | 停止 | 保存 | 加载 | 导出 | AI分析    |
+----------------------------------------------------------+
| 模块选择: [CPU][GPU][Memory][Shader][Custom]              |
+----------------------------------------------------------+
| 实时曲线图区域 (帧率/CPU/GPU/内存 多维度叠加)             |
|  ████████████████░░░░░░░░░░░░░░░░░░░░░░░░░░              |
|  ████████████████████████░░░░░░░░░░░░░░░░░░              |
+----------------------------------------------------------+
| 详细面板 (选中帧/选中模块的详细数据)                       |
|  ┌────────────────────────────────────────────────────┐    |
|  │ Timeline  | 火焰图  | 调用栈  | 资源列表         │    |
|  └────────────────────────────────────────────────────┘    |
+----------------------------------------------------------+
| 底部状态栏: 当前帧: 1234 | FPS: 58 | 内存: 1.2GB        |
+----------------------------------------------------------+
```


**核心交互**：
- 时间轴缩放与拖拽浏览
- 点击曲线节点下钻到具体帧详情
- 多指标叠加对比（如CPU Time vs GPU Time）
- 性能数据录制回放

#### 2.2.2 Shader复杂度分析

**运行环境**：⚠️ Editor-only（依赖UnityEditor.ShaderUtil）

**分析维度**：

|分析项|检测方法|输出|
|---|---|---|
|Shader指令数|ShaderUtil.GetShaderData分析编译统计|指令数排名|
|寄存器占用|读取Shader编译报告|寄存器压力热力图|
|纹理采样数|从编译统计推断|超标Shader列表|
|变体膨胀|ShaderUtil.GetVariantCount统计|冗余变体检测报告|
|平台差异|对比不同平台编译结果|跨平台性能差异|

**实现思路**：
- 使用 `UnityEditor.ShaderUtil` API获取Shader编译信息（Editor-only）
- 通过 `ShaderUtil.GetShaderData` 读取已编译Shader的统计数据
- 依赖Unity内置的Shader编译报告，**不尝试解析IL或手动分析Shader代码**
- 外部工具（NVIDIA Nsight、RenderDoc、Xcode Instruments）作为补充参考，不作为核心依赖

**注意事项**：
- ShaderUtil是Editor-only API，无法在Runtime使用
- 编译统计数据的详细程度依赖Unity版本
- 不同平台的Shader编译器（HLSL/GLSL/Metal）输出格式不同
- 建议实现为"检测+报告"模式，由开发者手动优化Shader


#### 2.2.3 定位卡顿点

**卡顿检测算法**：
1. **阈值检测**：帧耗时超过当前目标帧率的可配置阈值（如 30fps / 60fps）标记为卡顿帧
2. **增量检测**：帧耗时环比增长超过设定比例（如 >50%）标记为异常帧
3. **抖动检测**：连续多帧FPS剧烈波动区域

> 备注：阈值应可配置，需考虑VSync、动态目标帧率和平台差异，不建议硬编码为固定16.6ms/33ms。    

**卡顿根因定位流程**：
1. 识别卡顿帧区间
2. 提取该区间Top耗时函数（通过Profiler Marker数据）
3. 关联GC分配、资源加载等上下文
4. 自动标注根因（如"卡顿由AssetBundle加载引起"）

#### 2.2.4 CPU/GPU瓶颈识别

**判定逻辑**：

|瓶颈类型|判定条件|特征|
|---|---|---|
|CPU Bound|CPU Time明显高于GPU Time，且CPU子系统耗时占比高|脚本、物理、动画耗时高；GPU并未饱和|
|GPU Bound|GPU Time明显高于CPU Time，且渲染指标异常|渲染、Shader、填充率受限；CPU有空闲周期|
|内存瓶颈|GC.Alloc峰值、频繁分配、内存使用增长明显|GC频繁、堆碎片、内存抖动|
|IO瓶颈|加载操作耗时、磁盘/网络IO占比较高|资源加载卡顿、AssetBundle/Addressable加载相关|

> 备注：判定应结合多维指标，避免仅凭“CPU Time >> GPU Time”做出结论。
### 2.3 一键修复工具

#### 2.3.1 资源优化


**⚠️ 重要提示**：本模块应实现为"检测+推荐"模式，不自动修改资产。

**实现流程**：
1. **检测阶段**：扫描项目资源，生成优化建议列表
2. **预览阶段**：显示修改前后对比（纹理尺寸、文件大小、预估效果）
3. **用户确认**：逐项或批量确认要应用的优化
4. **备份机制**：修改前自动创建备份（或依赖版本控制）
5. **应用修改**：执行AssetDatabase操作
6. **回滚支持**：提供一键恢复到备份状态

**MVP阶段建议**：仅实现检测和推荐，将实际修改作为二期功能。

**自动检测与优化建议**：
**检测项与优化建议**：

|资源类型|检测项|优化建议（需用户确认）|
|---|---|---|
|纹理|尺寸过大/格式非最优|压缩为ASTC/ETC2，调整最大尺寸|
|纹理|Mipmap缺失|启用Mipmap生成|
|纹理|Read/Write启用|关闭不必要的Read/Write|
|网格|顶点数过多|导入时自动LOD生成|
|网格|未压缩|启用Mesh压缩|
|音频|采样率过高|降采样至平台最优值|
|音频|格式非压缩|转换为ADPCM/Vorbis|
|预制体|冗余组件|检测并移除无效组件引用|

> 备注：自动修复应严格区分“推荐操作”和“强制修改”，并提供用户确认、预览、备份与回滚机制，避免破坏视觉或音质质量。
#### 2.3.2 设置项优化

**自动推荐配置**：
```csharp
// 根据目标平台和硬件级别推荐QualitySettings
public class QualityOptimizer
{
    public static QualityRecommendation Analyze(DeviceCapability cap)
    {
        return new QualityRecommendation
        {
            PixelLightCount = cap.IsHighEnd ? 4 : 1,
            ShadowDistance = cap.IsHighEnd ? 50 : 20,
            ShadowCascades = cap.IsHighEnd ? 4 : 1,
            AntiAliasing = cap.IsHighEnd ? 4 : 0,
            TextureQuality = cap.IsHighEnd ? Quality.High : Quality.Medium,
            VSyncCount = cap.IsMobile ? 0 : 1
        };
    }
}
```


**可优化设置项清单**：
- QualitySettings（阴影质量、纹理质量、抗锯齿等）
- GraphicsSettings（渲染管线、HDR、SRP Batcher等）
- PlayerSettings（Scripting Backend、 stripping级别等）
- 物理设置（Solver Iterations、Default Contact Offset）

### 2.4 AI分析报告模块


**实现方案**：

**1. AI服务选择**：
- **推荐方案**：Claude API / OpenAI API（需用户配置API Key）
- **备选方案**：本地规则引擎（无AI依赖，基于阈值和模式匹配）
- **配置方式**：通过EditorPrefs存储，支持自定义API endpoint

**2. 数据隐私**：
- 仅发送性能指标（数值、函数名、资源名），不发送实际代码内容
- 提供"离线模式"：仅使用规则引擎，不调用外部API
- 用户明确同意后才启用AI分析功能

**3. AIClient实现要点**：
```csharp
// Editor/AI/AIClient.cs
using UnityEngine;
using UnityEngine.Networking;
using System.Threading.Tasks;

public class AIClient
{
    private string apiKey;
    private string endpoint = "https://api.anthropic.com/v1/messages";
    
    public async Task<string> AnalyzePerformanceData(PerformanceReport report)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            return FallbackRuleBasedAnalysis(report); // 降级到规则引擎
        }
        
        var sanitizedData = SanitizeData(report); // 移除敏感信息
        // HTTP请求实现...
    }
    
    private string SanitizeData(PerformanceReport report)
    {
        // 仅保留统计数据，移除代码路径、项目名等
        return JsonUtility.ToJson(new {
            fps = report.avgFPS,
            cpuTime = report.avgCPUTime,
            topFunctions = report.topFunctions.Select(f => new {
                name = f.name,  // 函数名
                time = f.time   // 耗时
                // 不包含文件路径
            })
        });
    }
}
```

**4. 成本控制**：
- 限制单次请求token数（建议<4000 tokens）
- 缓存相似报告的分析结果
- 提供"快速分析"和"深度分析"两种模式

#### 2.4.1 技术架构（修订版）
#### 2.4.1 技术架构
```
┌─────────────────────────────────────────────────────────┐
│                    数据采集层                           │
│  (Profiler快照 / 实时数据流 / 历史记录)                │
└────────────────────┬────────────────────────────────────┘
                     ▼
┌─────────────────────────────────────────────────────────┐
│                    数据预处理层                         │
│  数据清洗 → 特征提取 → 指标归一化 → 结构化             │
└────────────────────┬────────────────────────────────────┘
                     ▼
┌─────────────────────────────────────────────────────────┐
│                    AI分析引擎                           │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐   │
│  │ 规则引擎    │  │ 机器学习    │  │  LLM        │   │
│  │ (阈值/模式) │  │ (异常检测)  │  │ (自然语言)  │   │
│  └─────────────┘  └─────────────┘  └─────────────┘   │
└────────────────────┬────────────────────────────────────┘
                     ▼
┌─────────────────────────────────────────────────────────┐
│                    报告生成层                           │
│  性能总结 → 瓶颈分析 → 优化建议 → 可视化报告           │
└─────────────────────────────────────────────────────────┘

```

#### 2.4.2 性能总结

**输出示例**：

> "本次测试共采集 12,847 帧数据，平均帧率 54.2 FPS，最低帧率 22 FPS（出现在第 8,234 帧）。CPU平均耗时 12.3ms，GPU平均耗时 14.1ms，整体呈GPU轻度瓶颈。内存峰值 1.8GB，无内存泄漏风险。"

#### 2.4.3 分析报告

**结构化报告内容**：

|章节|内容|
|---|---|
|1. 测试概况|测试环境、设备信息、采集时长、总帧数|
|2. 性能总览|FPS分布、CPU/GPU耗时分布、内存趋势|
|3. 瓶颈识别|Top 5 性能热点函数（含耗时占比）|
|4. 资源分析|内存占用Top资源、冗余资源列表|
|5. Shader分析|复杂度排名、变体统计、优化空间评估|
|6. 卡顿分析|卡顿帧列表、根因归类、严重程度评级|
|7. 对比分析|与历史数据/基准数据对比|

#### 2.4.4 优化建议

**建议分级体系**：

|优先级|标识|说明|示例|
|---|---|---|---|
|P0|🔴 紧急|严重影响体验，必须修复|"Animator.Update 每帧耗时8ms，建议优化状态机"|
|P1|🟡 重要|影响性能但可接受|"纹理 'bg_01' 2048x2048过大，建议降至1024"|
|P2|🟢 建议|优化空间有限|"Mesh 'char_01' 未压缩，建议启用压缩"|

**建议输出格式**：

> **问题**：`Canvas.SendWillRenderCanvases` 平均耗时 3.2ms/帧，占CPU总耗时18%
> 
> **根因**：UI界面存在大量Graphic射线检测和频繁的Rebuild
> 
> **建议**：
> 
> 1. 对静态UI元素启用 `Canvas.enabled = false`
> 2. 使用 `Canvas.SetBatchOverride` 减少批次
> 3. 考虑将动态UI与静态UI分离到不同Canvas
>     

## 三、技术实现方案

### 3.1 项目结构（UPM包格式）

本工具作为UPM包开发，严格区分Editor-only和Runtime可用代码。

```
Packages/com.game.performance-framework/
├── package.json                                 # UPM包清单
├── README.md
├── CHANGELOG.md
├── LICENSE.md
├── Editor/
│   ├── Com.Game.Performance.Framework.Editor.asmdef
│   ├── Window/
│   │   ├── PerformanceFrameworkWindow.cs        # 主窗口 [Editor-only]
│   │   ├── TimelineView.cs                      # 时间轴视图
│   │   ├── DetailPanel.cs                       # 详细面板
│   │   └── ShaderAnalysisView.cs                # Shader分析 [需ShaderUtil]
│   ├── Data/
│   │   ├── EditorDataCollector.cs               # Editor数据采集控制器
│   │   ├── FrameDataModel.cs                    # 帧数据结构
│   │   └── DataSerializer.cs                    # 数据序列化
│   ├── Analysis/
│   │   ├── BottleneckDetector.cs                # 瓶颈检测
│   │   ├── StutterLocator.cs                    # 卡顿定位
│   │   └── ShaderComplexityAnalyzer.cs          # Shader分析 [Editor-only]
│   ├── Optimization/
│   │   ├── ResourceAnalyzer.cs                  # 资源检测 [不自动修改]
│   │   └── SettingsRecommender.cs               # 设置推荐
│   └── AI/
│       ├── AIClient.cs                          # AI接口客户端
│       ├── ReportGenerator.cs                   # 报告生成
│       └── PromptTemplates.cs                   # Prompt模板
├── Runtime/
│   ├── Com.Game.Performance.Framework.Runtime.asmdef
│   ├── Collectors/
│   │   ├── FrameDataCollector.cs                # 运行时帧采集 [Runtime可用]
│   │   ├── MemoryTracker.cs                     # 基础内存追踪 [Runtime可用]
│   │   └── CustomProfilerCounters.cs            # 自定义计数器 [Runtime可用]
│   └── Data/
│       └── PerformanceDataModel.cs              # 数据模型
├── Tests/
│   ├── Editor/
│   │   └── Com.Game.Performance.Framework.Editor.Tests.asmdef
│   └── Runtime/
│       └── Com.Game.Performance.Framework.Runtime.Tests.asmdef
└── Documentation~/
    └── Unity性能监控工具.md
```

**架构说明**：
- **Editor/** - 完整功能（可视化、分析、AI报告），依赖UnityEditor namespace
- **Runtime/** - 仅数据采集，可用于发布版本，使用ProfilerRecorder API
- **命名规范**：避免与Unity官方API混淆（如MemoryProfiler改为MemoryTracker）

### 3.2 关键依赖

|包名|用途|安装方式|
|---|---|---|
|`com.unity.profiling.core`|ProfilerCounter API、自定义模块（[官方文档](https://docs.unity3d.com/cn/current/Manual/profiler-adding-information-code-intro.html)）|按名称添加，需指定兼容Unity版本|
|`com.unity.memoryprofiler`|内存深度分析（[官方文档](https://docs.unity3d.com/6000.5/Documentation/Manual/performance-profiling-tools.html)）|Package Manager|
|`com.unity.performance.profile-analyzer`|性能数据对比分析（[官方文档](https://docs.unity3d.com/6000.5/Documentation/Manual/performance-profiling-tools.html)）|Package Manager|


> 备注：所有依赖需明确版本范围，并考虑存在Package不可用或用户不愿意安装可选模块的情况。

### 3.3 风险与实现注意事项

- 版本兼容性：ProfilerRecorder、ProfilerCounter、Memory Profiler、ShaderUtil 等API在不同Unity版本中差异较大，必须先进行版本验证。
- Editor与运行时代码边界：Editor-only功能（如ShaderUtil、Profiler模块编辑器扩展、Memory Profiler深度采集）不能直接用于发布运行时，需要明确分层并提供备用方案。
- 实时传输开销：Editor-Player数据通道必须限制采集频率、压缩传输数据，并兼顾目标玩家端性能与网络开销。
- AI模块风险：LLM/云API成本、隐私、离线能力缺失，建议将规则引擎和本地异常检测作为首要方案，LLM部分作为可选增强层。
- 一键修复风险：资源自动修改可能影响画质或音质，必须提供“推荐/预览/用户确认/回滚”流程；未经确认不得直接改写项目资产。
- 工具自身开销：监控工具本身应有开销预算，例如每帧采集不超过 1-2ms，内存快照频率与数据量应受限，避免引入新的性能问题。
- 数据一致性：导出报告与结果应保留原始采集数据链路，避免AI建议只有结论没有可追溯的数据依据。


### 3.5 Unity版本兼容性验证清单

在目标Unity版本中验证以下API可用性（建议创建自动化测试）：

**ProfilerRecorder API（Unity 2020.2+）**：
- [ ] ProfilerRecorder.StartNew() 可正常调用
- [ ] 验证以下计数器在目标平台可用：
  - "Main Thread", "CPU Main Thread"
  - "Render Thread", "Render Thread Time"
  - "GPU Frame Time"
  - "GC.Alloc"
- [ ] 运行时（非Editor）环境下数据采集正常

**ProfilerCounter API（Unity 2021.2+）**：
- [ ] ProfilerCounterValue<T> 可定义自定义计数器
- [ ] 自定义计数器可在Profiler窗口显示

**Memory Profiler Package（建议1.0.0+）**：
- [ ] Package可正常安装
- [ ] MemoryProfiler.TakeSnapshot() 可在Editor中使用
- [ ] API与目标Unity版本匹配（检查breaking changes）

**ShaderUtil API（Editor-only）**：
- [ ] ShaderUtil.GetShaderData() 可获取编译统计
- [ ] ShaderUtil.GetVariantCount() 可获取变体数量
- [ ] 支持目标平台的Shader编译器

**降级方案**：
- 当API不可用时，提供友好提示而非崩溃
- Runtime环境检测Editor-only API调用并跳过
- 提供兼容性报告工具，自动检测当前Unity版本支持的功能

### 3.4 Unity官方能力参考

- **自定义Profiler模块**：可通过Profiler Module Editor或脚本创建自定义模块，捕获和可视化特定性能数据（[官方文档](https://docs.unity3d.com/6000.3/Documentation/Manual/profiler-modules-introduction.html)）（[官方文档](https://docs.unity3d.com/cn/current/Manual/profiler-customizing.html)）
- **ProfilerCounter API**：在代码中添加自定义计数器，与Unity内置计数器结合排查性能问题（[官方文档](https://docs.unity3d.com/cn/current/Manual/profiler-adding-information-code-intro.html)）
- **ProfilerRecorder API**：以统一方式读取Profiler计数器数据和Marker计时数据（[官方文档](https://docs-alpha.unity3d.com/ru/2020.2/ScriptReference/Unity.Profiling.ProfilerRecorder.html)）
- **ProfilerMarker API**：标记代码块，在Profiler窗口中可视化耗时（[官方文档](https://docs.unity3d.com/cn/current/Manual/profiler-adding-information-code-intro.html)）
- **Assistant集成**：可通过自然语言查询分析Profiler数据，获取性能摘要和指导