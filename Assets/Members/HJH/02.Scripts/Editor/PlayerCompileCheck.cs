using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class PlayerCompileCheck
    {
        private const string LogPath = "Captures/_player_compile.txt";

        [MenuItem("HJH/빌드/빌드용 스크립트 컴파일 검사")]
        public static void Run()
        {
            var settings = new ScriptCompilationSettings
            {
                target = EditorUserBuildSettings.activeBuildTarget,
                group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget),
                options = ScriptCompilationOptions.None
            };

            string output = Path.Combine("Temp", "HJH_PlayerCompileCheck");
            string[] errors = System.Array.Empty<string>();
            void Collect(string assembly, UnityEditor.Compilation.CompilerMessage[] messages) =>
                errors = errors.Concat(messages.Where(m => m.type == UnityEditor.Compilation.CompilerMessageType.Error).Select(m => m.message)).ToArray();

            UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished += Collect;
            ScriptCompilationResult result;
            try
            {
                result = PlayerBuildInterface.CompilePlayerScripts(settings, output);
            }
            finally
            {
                UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished -= Collect;
            }

            string summary = $"assemblies={result.assemblies.Count} errors={errors.Length}\n" + string.Join("\n", errors.Distinct());
            File.WriteAllText(LogPath, summary);
            Debug.Log("[PlayerCompile] " + summary);
        }
    }
}
