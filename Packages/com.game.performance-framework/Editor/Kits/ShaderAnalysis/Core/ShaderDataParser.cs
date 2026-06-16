using System.Text;
using UnityEngine;

namespace Game.Performance.Editor.ShaderAnalysis
{
    public static class ShaderDataParser
    {
        public static bool ParseShaderData(byte[] bytes, out string vert, out string frag)
        {
            var code = Encoding.ASCII.GetString(bytes).Trim();

            // 调试：输出前500个字符看看格式
            Debug.Log($"ShaderData length: {bytes.Length}, Preview:\n{code.Substring(0, System.Math.Min(500, code.Length))}");

            code = code.Replace("#version 300 es", "#version 310 es");

            int vertStart = code.IndexOf("#ifdef VERTEX");
            int fragStart = code.IndexOf("#ifdef FRAGMENT");

            Debug.Log($"vertStart: {vertStart}, fragStart: {fragStart}");

            if (vertStart == -1 || fragStart == -1)
            {
                vert = frag = null;
                return false;
            }

            int fragEnd = code.LastIndexOf("#endif");
            frag = code.Substring(fragStart + 17, fragEnd - fragStart - 17);

            int vertEnd = fragStart;
            vert = code.Substring(vertStart + 15, vertEnd - vertStart - 15);
            vert = vert.Substring(0, vert.LastIndexOf("#endif"));

            return true;
        }
    }
}
