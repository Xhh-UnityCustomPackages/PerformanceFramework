using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Game.Performance.Editor.ShaderAnalysis
{
    public enum MaliGPU
    {
        Mali_G78,
        Mali_G77,
        Mali_G76,
        Mali_G710,
        Immortalis_G715
    }

    public class MaliAnalysisResult
    {
        public float ALUCycles;
        public float TextureCycles;
        public float LoadStoreCycles;
        public float TotalCycles;
        public int WorkRegisters;
        public string RawOutput;
    }

    public static class MaliocWrapper
    {
        private static readonly string MaliocPath = System.IO.Path.GetFullPath(
            "Packages/com.game.performance-framework/Editor/Kits/ShaderAnalysis/Plugins/mali_offline_compiler~/malioc.exe");

        public static bool IsInstalled()
        {
            try
            {
                var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = MaliocPath,
                    Arguments = "--version",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                });
                proc?.WaitForExit();
                return proc?.ExitCode == 0;
            }
            catch { return false; }
        }

        public static MaliAnalysisResult Analyze(string shaderFilePath, MaliGPU gpu)
        {
            var gpuName = gpu.ToString().Replace('_', '-');

            var proc = Process.Start(new ProcessStartInfo
            {
                FileName = MaliocPath,
                Arguments = $"\"{shaderFilePath}\" -c {gpuName}",  // 添加引号
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });

            string output = proc.StandardOutput.ReadToEnd();
            string error = proc.StandardError.ReadToEnd();
            proc.WaitForExit();

            if (proc.ExitCode != 0)
            {
                UnityEngine.Debug.LogError($"malioc failed: {error}");
                return null;
            }

            return ParseOutput(output);
        }

        private static MaliAnalysisResult ParseOutput(string output)
        {
            var result = new MaliAnalysisResult { RawOutput = output };

            var match = Regex.Match(output, @"([\d.]+)\s+([\d.]+)\s+([\d.]+)");
            if (match.Success)
            {
                result.ALUCycles = float.Parse(match.Groups[1].Value);
                result.LoadStoreCycles = float.Parse(match.Groups[2].Value);
                result.TextureCycles = float.Parse(match.Groups[3].Value);
                result.TotalCycles = result.ALUCycles + result.LoadStoreCycles + result.TextureCycles;
            }

            var regMatch = Regex.Match(output, @"Work registers:\s*(\d+)");
            if (regMatch.Success)
                result.WorkRegisters = int.Parse(regMatch.Groups[1].Value);

            return result;
        }
    }
}
