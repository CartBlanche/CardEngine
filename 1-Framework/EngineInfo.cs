//-----------------------------------------------------------------------------
// EngineInfo.cs
//
// The version of the CardEngine package a game was built with, for splash and
// about screens. It comes from the assembly, which gets it from <Version> in
// Directory.Build.props (or the tag or date stamp CI packs with).
//-----------------------------------------------------------------------------

using System.Reflection;

namespace CardEngine
{
    public static class EngineInfo
    {
        /// <summary>The engine version, for example "1.0.0-preview.1" (without the source commit suffix).</summary>
        public static string Version { get; } = ReadVersion();

        private static string ReadVersion()
        {
            var attribute = typeof(EngineInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            string version = attribute?.InformationalVersion ?? typeof(EngineInfo).Assembly.GetName().Version?.ToString() ?? "?";
            int plus = version.IndexOf('+');
            return plus >= 0 ? version.Substring(0, plus) : version;
        }
    }
}
