using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class GameBuildMenu
    {
        private const string OutputDir = "Builds/ShardBreak";
        private const string ExeName = "ShardBreak.exe";
        private const string ResultPath = "Captures/_build_result.txt";

        [MenuItem("HJH/빌드/윈도우 빌드본 만들기 (Builds/ShardBreak)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[GameBuild] 플레이를 끄고 실행하세요.");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(OutputDir);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            var lines = new System.Text.StringBuilder();
            lines.AppendLine($"result={summary.result} time={summary.totalTime} size={summary.totalSize / (1024 * 1024)}MB errors={summary.totalErrors}");
            lines.AppendLine("scenes=" + string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension)));
            foreach (BuildStep step in report.steps)
                foreach (BuildStepMessage message in step.messages)
                    if (message.type is LogType.Error or LogType.Exception)
                        lines.AppendLine(message.content);
            File.WriteAllText(ResultPath, lines.ToString());
            Debug.Log("[GameBuild] " + lines);
        }
    }
}
