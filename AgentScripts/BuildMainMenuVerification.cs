using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildMainMenuVerification
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "Stop Play Mode first";
        EditorApplication.delayCall += () =>
        {
            Directory.CreateDirectory("Builds/MainMenuVerification");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName="Builds/MainMenuVerification/AllKill.exe",
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None
            });
            var lines=new System.Collections.Generic.List<string> {
                "Result: "+report.summary.result,
                "Errors: "+report.summary.totalErrors,
                "Warnings: "+report.summary.totalWarnings,
                "Time: "+report.summary.totalTime,
                "Output: "+report.summary.outputPath
            };
            foreach(var step in report.steps)
                foreach(var message in step.messages)
                    if(message.type==UnityEngine.LogType.Error || message.type==UnityEngine.LogType.Warning || message.type==UnityEngine.LogType.Exception)
                        lines.Add(message.type+": "+message.content);
            File.WriteAllLines("Logs/MainMenuWindowsBuild.txt",lines);
        };
        return "Windows build queued";
    }
}
