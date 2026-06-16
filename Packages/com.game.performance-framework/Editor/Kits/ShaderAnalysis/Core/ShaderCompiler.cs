using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Performance.Editor.ShaderAnalysis
{
    public static class ShaderCompiler
    {
        public static bool CompileToGLES(Shader shader, out string vertPath, out string fragPath)
        {
            vertPath = fragPath = null;

            var shaderData = ShaderUtil.GetShaderData(shader);
            if (shaderData.SubshaderCount == 0) return false;

            var subshader = shaderData.GetSubshader(0);
            if (subshader.PassCount == 0) return false;

            var pass = subshader.GetPass(0);

            var keywords = ShaderUtil.GetShaderPlatformKeywordsForBuildTarget(
                ShaderCompilerPlatform.GLES3x,
                BuildTarget.Android,
                GraphicsTier.Tier3);

            // 分别编译Vertex和Fragment
            var vertCompile = pass.CompileVariant(
                ShaderType.Vertex,
                new string[0],
                ShaderCompilerPlatform.GLES3x,
                BuildTarget.Android,
                keywords,
                true);

            var fragCompile = pass.CompileVariant(
                ShaderType.Fragment,
                new string[0],
                ShaderCompilerPlatform.GLES3x,
                BuildTarget.Android,
                keywords,
                true);

            if (!vertCompile.Success || !fragCompile.Success)
            {
                Debug.LogError("Shader compile failed");
                return false;
            }

            // ShaderData就是GLSL代码
            var vertCode = Encoding.ASCII.GetString(vertCompile.ShaderData)
                .Replace("#version 300 es", "#version 310 es");
            var fragCode = Encoding.ASCII.GetString(fragCompile.ShaderData)
                .Replace("#version 300 es", "#version 310 es");

            string tempDir = Path.Combine(Application.temporaryCachePath, "ShaderAnalysis");
            Directory.CreateDirectory(tempDir);

            vertPath = Path.Combine(tempDir, $"{shader.name.Replace('/', '_')}.vert");
            fragPath = Path.Combine(tempDir, $"{shader.name.Replace('/', '_')}.frag");

            File.WriteAllText(vertPath, vertCode);
            File.WriteAllText(fragPath, fragCode);

            Debug.Log($"Compiled shader: {fragPath}");

            return true;
        }
    }
}
