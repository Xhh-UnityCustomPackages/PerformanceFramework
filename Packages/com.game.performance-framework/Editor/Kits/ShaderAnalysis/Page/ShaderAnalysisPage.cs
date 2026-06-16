using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.UIElements;
using Game.Performance.Editor.ShaderAnalysis;

namespace Game.Performance.Editor
{
    [PerfPage("Shader分析", PerfPageCategory.Analyzer, order: 200)]
    public class ShaderAnalysisPage : PerfToolPageBase
    {
        private Shader selectedShader;
        private MaliGPU selectedGPU = MaliGPU.Mali_G78;
        private ScrollView resultContainer;

        protected override void BuildUI(VisualElement root)
        {
            root.Add(CreateTitle("Shader性能分析 (Mali Offline Compiler)"));

            var inputContainer = new VisualElement();
            inputContainer.style.marginBottom = 10;
            inputContainer.style.paddingTop = 10;
            inputContainer.style.paddingBottom = 10;
            inputContainer.style.paddingLeft = 5;
            inputContainer.style.paddingRight = 5;

            var shaderField = new ObjectField("选择Shader") { objectType = typeof(Shader) };
            shaderField.style.marginBottom = 5;
            shaderField.RegisterValueChangedCallback(evt => selectedShader = evt.newValue as Shader);
            inputContainer.Add(shaderField);

            var gpuField = new EnumField("目标GPU", selectedGPU);
            gpuField.style.marginBottom = 10;
            gpuField.RegisterValueChangedCallback(evt => selectedGPU = (MaliGPU)evt.newValue);
            inputContainer.Add(gpuField);

            var analyzeBtn = CreateButton("分析", AnalyzeShader);
            analyzeBtn.style.height = 30;
            analyzeBtn.style.fontSize = 14;
            inputContainer.Add(analyzeBtn);

            root.Add(inputContainer);

            resultContainer = new ScrollView();
            resultContainer.style.flexGrow = 1;
            root.Add(resultContainer);
        }

        private void AnalyzeShader()
        {
            resultContainer.Clear();

            if (selectedShader == null)
            {
                resultContainer.Add(new Label("⚠️ 请先选择Shader"));
                return;
            }

            if (!MaliocWrapper.IsInstalled())
            {
                resultContainer.Add(new Label("❌ 未安装Mali Offline Compiler"));
                resultContainer.Add(new Label("下载: https://developer.arm.com/tools/mali-offline-compiler"));
                return;
            }

            resultContainer.Add(new Label("📦 正在编译Shader..."));
            EditorApplication.delayCall += DoAnalysis;
        }

        private void DoAnalysis()
        {
            if (!ShaderCompiler.CompileToGLES(selectedShader, out var vertPath, out var fragPath))
            {
                resultContainer.Clear();
                resultContainer.Add(new Label("❌ Shader编译失败"));
                return;
            }

            resultContainer.Clear();
            resultContainer.Add(new Label("📱 正在分析Shader..."));

            var vertResult = MaliocWrapper.Analyze(vertPath, selectedGPU);
            var fragResult = MaliocWrapper.Analyze(fragPath, selectedGPU);

            if (vertResult == null || fragResult == null)
            {
                resultContainer.Clear();
                resultContainer.Add(new Label("❌ Mali分析失败"));
                return;
            }

            DisplayResult(vertResult, fragResult);
        }

        private void DisplayResult(MaliAnalysisResult vertResult, MaliAnalysisResult fragResult)
        {
            resultContainer.Clear();

            // Vertex Shader
            var vertCard = CreateCard();
            vertCard.Add(CreateSectionTitle($"📐 Vertex Shader - {selectedGPU}"));
            vertCard.Add(CreateMetricLabel($"总周期: {vertResult.TotalCycles:F1} cycles", 14));
            vertCard.Add(CreateMetricLabel($"  • ALU: {vertResult.ALUCycles:F1}  • 纹理: {vertResult.TextureCycles:F1}  • 内存: {vertResult.LoadStoreCycles:F1}", 12));
            vertCard.Add(CreateMetricLabel($"工作寄存器: {vertResult.WorkRegisters}", 12));
            resultContainer.Add(vertCard);

            // Fragment Shader
            var fragCard = CreateCard();
            fragCard.Add(CreateSectionTitle($"🎨 Fragment Shader - {selectedGPU}"));
            fragCard.Add(CreateMetricLabel($"总周期: {fragResult.TotalCycles:F1} cycles", 16));
            fragCard.Add(CreateMetricLabel($"  • ALU: {fragResult.ALUCycles:F1}  • 纹理: {fragResult.TextureCycles:F1}  • 内存: {fragResult.LoadStoreCycles:F1}", 14));
            fragCard.Add(CreateMetricLabel($"工作寄存器: {fragResult.WorkRegisters}", 14));
            fragCard.Add(CreatePerformanceLevelLabel(fragResult.TotalCycles));
            resultContainer.Add(fragCard);

            // 优化建议
            var suggestionsCard = CreateCard();
            suggestionsCard.Add(CreateSectionTitle("💡 优化建议"));
            foreach (var suggestion in GetSuggestions(fragResult))
            {
                var label = new Label($"• {suggestion}");
                label.style.marginLeft = 10;
                label.style.marginBottom = 3;
                label.style.whiteSpace = WhiteSpace.Normal;
                suggestionsCard.Add(label);
            }
            resultContainer.Add(suggestionsCard);

            // 原始输出
            var rawCard = CreateCard();
            rawCard.Add(CreateSectionTitle("📄 Mali原始输出"));

            var vertLabel = new Label("Vertex Shader:");
            vertLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            vertLabel.style.marginBottom = 5;
            rawCard.Add(vertLabel);

            var vertOutput = new TextField { value = vertResult.RawOutput, multiline = true, isReadOnly = true };
            vertOutput.style.minHeight = 150;
            vertOutput.style.fontSize = 11;
            vertOutput.style.marginBottom = 10;
            rawCard.Add(vertOutput);

            var fragLabel = new Label("Fragment Shader:");
            fragLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            fragLabel.style.marginBottom = 5;
            rawCard.Add(fragLabel);

            var fragOutput = new TextField { value = fragResult.RawOutput, multiline = true, isReadOnly = true };
            fragOutput.style.minHeight = 150;
            fragOutput.style.fontSize = 11;
            rawCard.Add(fragOutput);

            resultContainer.Add(rawCard);
        }

        private VisualElement CreateCard()
        {
            var card = new VisualElement();
            card.style.marginBottom = 15;
            card.style.paddingTop = 10;
            card.style.paddingBottom = 10;
            card.style.paddingLeft = 10;
            card.style.paddingRight = 10;
            card.style.backgroundColor = new StyleColor(new Color(0.25f, 0.25f, 0.25f, 0.3f));
            card.style.borderTopLeftRadius = 5;
            card.style.borderTopRightRadius = 5;
            card.style.borderBottomLeftRadius = 5;
            card.style.borderBottomRightRadius = 5;
            return card;
        }

        private Label CreateMetricLabel(string text, int fontSize)
        {
            var label = new Label(text);
            label.style.fontSize = fontSize;
            label.style.marginBottom = 3;
            return label;
        }

        private Label CreatePerformanceLevelLabel(float cycles)
        {
            var level = GetPerformanceLevel(cycles);
            var label = new Label($"性能等级: {level}");
            label.style.fontSize = 15;
            label.style.marginTop = 8;
            label.style.marginBottom = 5;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;

            if (cycles < 100)
                label.style.color = new StyleColor(new Color(0.3f, 0.9f, 0.3f));
            else if (cycles < 200)
                label.style.color = new StyleColor(new Color(0.9f, 0.9f, 0.3f));
            else
                label.style.color = new StyleColor(new Color(0.9f, 0.3f, 0.3f));

            return label;
        }

        private string GetPerformanceLevel(float cycles)
        {
            if (cycles < 50) return "✅ 优秀 (低端Mali)";
            if (cycles < 100) return "✅ 良好 (中端Mali)";
            if (cycles < 200) return "⚠️ 中等 (高端Mali)";
            if (cycles < 400) return "⚠️ 较差 (旗舰Mali)";
            return "❌ 极差 (必须优化)";
        }

        private string[] GetSuggestions(MaliAnalysisResult result)
        {
            var suggestions = new System.Collections.Generic.List<string>();

            if (result.TotalCycles > 200)
                suggestions.Add("总周期数过高，需要整体优化");

            if (result.ALUCycles > result.TotalCycles * 0.5f)
                suggestions.Add("ALU压力大：减少复杂数学运算");

            if (result.TextureCycles > result.TotalCycles * 0.4f)
                suggestions.Add("纹理压力大：减少纹理采样或使用Mipmap");

            if (result.LoadStoreCycles > 15)
                suggestions.Add("内存带宽压力：减少varying变量");

            if (result.WorkRegisters > 24)
                suggestions.Add("寄存器使用过多：减少临时变量");

            if (suggestions.Count == 0)
                suggestions.Add("性能表现良好");

            return suggestions.ToArray();
        }
    }
}
