using System;

namespace SafeSweep.Core.Scanning
{
    /// <summary>
    /// Reads the name a shader declares, e.g. Shader "Custom/Water" { ... }.
    /// That declared name, not the filename, is what Shader.Find() takes, so it is
    /// what must be checked against the project's string literals.
    /// </summary>
    public static class ShaderNameReader
    {
        public static string ReadDeclaredName(string shaderSource)
        {
            if (string.IsNullOrEmpty(shaderSource)) return null;

            int i = 0;
            int n = shaderSource.Length;
            while (i < n)
            {
                int k = shaderSource.IndexOf("Shader", i, StringComparison.Ordinal);
                if (k < 0) return null;

                int j = k + "Shader".Length;
                while (j < n && (shaderSource[j] == ' ' || shaderSource[j] == '\t' || shaderSource[j] == '\r' || shaderSource[j] == '\n')) j++;

                if (j < n && shaderSource[j] == '"')
                {
                    j++;
                    int close = shaderSource.IndexOf('"', j);
                    if (close > j)
                    {
                        string name = shaderSource.Substring(j, close - j).Trim();
                        if (name.Length > 0) return name;
                    }
                }
                i = k + "Shader".Length;
            }
            return null;
        }
    }
}
