# Shader性能分析方案 - Mali Offline Compiler

## 一、方案概述

**技术选型**：Mali Offline Compiler (malioc)

**原理**：使用ARM官方的命令行编译器，在Editor中直接分析Shader在Mali GPU上的性能指标，无需真机。

**适用场景**：
- 移动端游戏开发（Android主流GPU为Mali）
- 需要精确的GPU指令和周期数据
- 编译时性能分析

## 二、为什么选择Mali Offline Compiler

### 优势

✅ **精确的性能数据**
- 真实的GPU指令数（非估算）
- 精确到cycle的执行时间
- ALU/纹理/内存带宽分离统计

✅ **无需运行时**
- Editor中即可分析
- 不需要启动Play模式
- 不需要真机设备

✅ **官方支持**
- ARM官方维护的工具
- 支持最新的Mali架构
- 提供详细的性能警告和建议

✅ **覆盖主流市场**
- Mali GPU占据Android市场40%+份额
- 覆盖中低端到旗舰机型
- 代表性强

### 局限

❌ 仅支持Mali GPU（不支持Adreno/PowerVR）
❌ 需要安装外部工具
❌ Unity Shader需要转换为GLSL格式

## 三、Mali Offline Compiler 基础

### 工具下载

**官方地址**：https://developer.arm.com/Tools%20and%20Software/Mali Offline Compiler

**版本要求**：v7.0+

**支持平台**：Windows / Linux / macOS

### 基本用法

```bash
# 分析Fragment Shader
malioc -c Mali-G78 shader.frag

# 分析Vertex Shader
malioc -c Mali-G78 shader.vert

# 指定Vulkan API
malioc -V -c Mali-G78 shader.frag

# 详细输出
malioc -v -c Mali-G78 shader.frag
```

### 输出示例

```
Mali Offline Compiler v7.4.0
Hardware: Mali-G78
Driver: r38p0

Fragment shader:
    A    L/S    T    Bound
    45.0 8.0   24.0 A

    A = ALU (arithmetic)
    L/S = Load/Store
    T = Texture
    Bound = Bottleneck (A=ALU, T=Texture, LS=Memory)

Work registers: 16
Uniform registers: 8

Performance warnings:
    - High texture pressure detected
    - Consider reducing texture samples
```

### 关键指标解读

| 指标 | 含义 | 优化目标 |
|------|------|----------|
| ALU cycles | 算术运算周期数 | <50 优秀 |
| Texture cycles | 纹理采样周期数 | <30 优秀 |
| Load/Store cycles | 内存读写周期数 | <10 优秀 |
| Total cycles | 总周期数 | <100 良好 |
| Work registers | 工作寄存器数量 | <24 良好 |
| Bound | 瓶颈类型 | 识别优化方向 |

## 四、实现方案

### 整体流程

```
1. 用户选择Unity Shader
   ↓
2. 提取GLSL代码（从CGPROGRAM/HLSLPROGRAM）
   ↓
3. 保存为临时.frag/.vert文件
   ↓
4. 调用malioc命令行工具
   ↓
5. 解析输出结果
   ↓
6. UI显示性能指标和建议
```

### 核心实现代码

#### 1. 数据模型

```csharp
public class MaliAnalysisResult
{
    public string GPUModel;
    public float ALUCycles;
    public float TextureCycles;
    public float LoadStoreCycles;
    public float TotalCycles;
    public string Bottleneck;  // "A" / "T" / "LS"
    public int WorkRegisters;
    public int UniformRegisters;
    public List<string> Warnings;
}
```

#### 2. 提取GLSL代码

```csharp
private string ExtractGLSL(Shader shader)
{
    var path = AssetDatabase.GetAssetPath(shader);
    var source = File.ReadAllText(path);
    
    // 提取Fragment Shader（CGPROGRAM块）
    var match = Regex.Match(source, 
        @"CGPROGRAM(.+?)ENDCG", 
        RegexOptions.Singleline);
    
    if (!match.Success)
        match = Regex.Match(source, 
            @"HLSLPROGRAM(.+?)ENDHLSL", 
            RegexOptions.Singleline);
    
    if (!match.Success)
        return null;
    
    return ConvertToGLSL(match.Groups[1].Value);
}

private string ConvertToGLSL(string cgCode)
{
    // 基础类型转换
    return cgCode
        .Replace("float4", "vec4")
        .Replace("float3", "vec3")
        .Replace("float2", "vec2")
        .Replace("half", "mediump float")
        .Replace("fixed", "lowp float");
}
```

#### 3. 调用malioc

```csharp
private MaliAnalysisResult RunMalioc(string glslCode, string gpuModel)
{
    // 保存临时文件
    var tempPath = Path.Combine(Path.GetTempPath(), "shader_temp.frag");
    File.WriteAllText(tempPath, glslCode);
    
    // 调用malioc
    var startInfo = new ProcessStartInfo
    {
        FileName = "malioc",
        Arguments = $"-c {gpuModel} {tempPath}",
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };
    
    using (var process = Process.Start(startInfo))
    {
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        
        if (process.ExitCode != 0)
            throw new Exception($"malioc failed: {error}");
        
        return ParseMaliocOutput(output);
    }
}
```

#### 4. 解析输出

```csharp
private MaliAnalysisResult ParseMaliocOutput(string output)
{
    var result = new MaliAnalysisResult { Warnings = new List<string>() };
    
    // 解析周期数 (格式: "45.0 8.0 24.0 A")
    var cycleMatch = Regex.Match(output, @"([\d.]+)\s+([\d.]+)\s+([\d.]+)\s+(\w+)");
    if (cycleMatch.Success)
    {
        result.ALUCycles = float.Parse(cycleMatch.Groups[1].Value);
        result.LoadStoreCycles = float.Parse(cycleMatch.Groups[2].Value);
        result.TextureCycles = float.Parse(cycleMatch.Groups[3].Value);
        result.Bottleneck = cycleMatch.Groups[4].Value;
        result.TotalCycles = result.ALUCycles + result.LoadStoreCycles + result.TextureCycles;
    }
    
    // 解析寄存器
    result.WorkRegisters = ParseInt(output, @"Work registers:\s*(\d+)");
    result.UniformRegisters = ParseInt(output, @"Uniform registers:\s*(\d+)");
    
    // 解析警告
    var warningMatches = Regex.Matches(output, @"^\s*-\s*(.+)$", RegexOptions.Multiline);
    foreach (Match m in warningMatches)
        result.Warnings.Add(m.Groups[1].Value.Trim());
    
    return result;
}

private int ParseInt(string text, string pattern)
{
    var m = Regex.Match(text, pattern);
    return m.Success ? int.Parse(m.Groups[1].Value) : 0;
}
```

#### 5. 性能评级

```csharp
private string GetPerformanceLevel(float totalCycles)
{
    if (totalCycles < 50) return "✅ 优秀 - 适合低端Mali设备";
    if (totalCycles < 100) return "✅ 良好 - 适合中端Mali设备";
    if (totalCycles < 200) return "⚠️ 中等 - 需要高端Mali设备";
    if (totalCycles < 400) return "⚠️ 较差 - 仅旗舰Mali设备";
    return "❌ 极差 - 严重性能问题，必须优化";
}

private string GetBottleneckDesc(string bound)
{
    switch (bound)
    {
        case "A": return "ALU运算瓶颈 - 减少复杂数学运算";
        case "T": return "纹理采样瓶颈 - 减少纹理数量或使用Mipmap";
        case "LS": return "内存带宽瓶颈 - 减少varying变量或优化数据布局";
        default: return "未知";
    }
}
```

#### 6. 优化建议生成

```csharp
private List<string> GenerateSuggestions(MaliAnalysisResult result)
{
    var suggestions = new List<string>();
    
    // 基于周期数
    if (result.TotalCycles > 200)
        suggestions.Add("总周期数过高，整体需要优化");
    
    // 基于瓶颈类型
    if (result.Bottleneck == "A" && result.ALUCycles > 60)
        suggestions.Add("ALU压力大：减少pow/exp/log等复杂运算，使用查找表");
    
    if (result.Bottleneck == "T" && result.TextureCycles > 40)
        suggestions.Add("纹理压力大：合并纹理通道，减少独立纹理数量");
    
    if (result.LoadStoreCycles > 15)
        suggestions.Add("内存带宽压力：减少varying变量，在vertex中预计算");
    
    // 基于寄存器
    if (result.WorkRegisters > 24)
        suggestions.Add("寄存器使用过多：减少临时变量，复用中间结果");
    
    // Mali特定警告
    suggestions.AddRange(result.Warnings);
    
    if (suggestions.Count == 0)
        suggestions.Add("性能表现良好，无需优化");
    
    return suggestions;
}
```

## 五、支持的Mali GPU型号

```csharp
public static class MaliGPUModels
{
    public static readonly Dictionary<string, string> Models = new()
    {
        // Midgard架构 (2012-2016)
        { "Mali-T760", "中端 - 2014年" },
        { "Mali-T860", "中端 - 2015年" },
        { "Mali-T880", "高端 - 2016年" },
        
        // Bifrost架构 (2016-2019)
        { "Mali-G71", "中端 - 2017年" },
        { "Mali-G72", "中高端 - 2018年" },
        { "Mali-G76", "高端 - 2019年" },
        
        // Valhall架构 (2019-2023)
        { "Mali-G77", "旗舰 - 2020年" },
        { "Mali-G78", "旗舰 - 2021年（推荐）" },
        { "Mali-G710", "旗舰 - 2022年" },
        
        // 最新架构 (2023+)
        { "Mali-G715", "旗舰 - 2023年" },
        { "Mali-G615", "高端 - 2023年" }
    };
    
    public static string DefaultModel = "Mali-G78"; // 代表性强
}
```

## 六、UI设计

```
┌─────────────────────────────────────────┐
│ Shader性能分析 (Mali Offline Compiler)  │
├─────────────────────────────────────────┤
│ 选择Shader: [ObjectField              ] │
│ 目标GPU:    [Dropdown: Mali-G78       ] │
│             [分析]                       │
├─────────────────────────────────────────┤
│                                         │
│ 📊 Mali GPU性能分析                     │
│   目标设备: Mali-G78                    │
│                                         │
│   总周期数: 81.0 cycles                 │
│   - ALU运算: 45.0 cycles               │
│   - 纹理采样: 24.0 cycles              │
│   - 内存读写: 8.0 cycles               │
│                                         │
│   瓶颈分析: ALU运算瓶颈                 │
│   工作寄存器: 16                        │
│   性能等级: ✅ 良好                     │
│                                         │
│ 💡 优化建议                             │
│   • 性能表现良好                        │
│   • ALU压力适中                         │
│                                         │
└─────────────────────────────────────────┘
```

## 七、实施计划

### Phase 1: 基础集成（2-3天）
- [ ] 检测malioc是否安装
- [ ] 实现GLSL提取（简单的CG/HLSL转换）
- [ ] 调用malioc命令行
- [ ] 解析输出结果
- [ ] 基础UI显示

### Phase 2: 完善功能（1-2天）
- [ ] 支持多个Mali GPU型号选择
- [ ] 完善GLSL转换（处理更多Unity特性）
- [ ] 性能评级和瓶颈分析
- [ ] 优化建议生成

### Phase 3: 优化体验（1天）
- [ ] 错误处理（malioc未安装、转换失败等）
- [ ] 缓存分析结果
- [ ] 导出报告功能

## 八、技术难点与解决方案

### 难点1: Unity Shader转GLSL

**问题**：Unity的ShaderLab语法与标准GLSL有差异

**解决方案**：
- 优先支持标准的CG/HLSL语法
- 基础类型映射（float4→vec4）
- 内置函数映射（mul→*，tex2D→texture）
- 复杂特性暂不支持（需手动转换）

### 难点2: malioc未安装

**问题**：用户可能没有安装malioc

**解决方案**：
```csharp
private bool CheckMaliocInstalled()
{
    try
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "malioc",
            Arguments = "--version",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using (var process = Process.Start(startInfo))
        {
            process.WaitForExit();
            return process.ExitCode == 0;
        }
    }
    catch
    {
        return false;
    }
}

// UI中提示下载
if (!CheckMaliocInstalled())
{
    EditorGUILayout.HelpBox(
        "未检测到Mali Offline Compiler，请从ARM官网下载：\n" +
        "https://developer.arm.com/tools/mali-offline-compiler",
        MessageType.Error);
}
```

### 难点3: Shader变体处理

**问题**：一个Shader可能有多个Pass和变体

**解决方案**：
- 当前实现：只分析第一个Fragment Shader Pass
- 未来扩展：支持选择特定Pass分析
- 变体：分析最复杂的变体（所有keyword开启）

## 九、参考资料

**官方文档**：
- [Mali Offline Compiler User Guide](https://developer.arm.com/documentation/101863)
- [Mali GPU Best Practices](https://developer.arm.com/documentation/101897)
- [Mali GPU Architecture](https://developer.arm.com/architectures/gpu-architecture)

**性能优化指南**：
- ARM Mali GPU Best Practices Developer Guide
- Unity Mobile Optimization Practical Guide
- Writing High-Performance Shaders for Mobile

## 十、总结

**方案核心**：使用Mali Offline Compiler在Editor中精确分析Shader性能

**关键优势**：
- ✅ 精确的GPU指令和周期数据
- ✅ 无需真机运行
- ✅ 覆盖主流移动端市场
- ✅ 官方工具，持续更新

**实施路径**：
1. 提取GLSL代码
2. 调用malioc命令行
3. 解析性能指标
4. 显示结果和建议

**预期效果**：开发者可以在编写Shader时立即获得Mali GPU的性能反馈，快速定位性能瓶颈并优化。


