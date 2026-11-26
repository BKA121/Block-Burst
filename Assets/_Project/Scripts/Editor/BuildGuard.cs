using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;

namespace BlockBurst.EditorTools
{
    /// <summary>Chặn build Android khi project chưa cài đặt, để không ra APK màn hình trống.</summary>
    public sealed class BuildGuard : IPreprocessBuildWithReport
    {
        const string Advice = " Kiểm tra Project Settings > Graphics và File > Build Settings.";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            var problem = FindProblem();
            if (problem != null) throw new BuildFailedException("[BlockBurst] " + problem + Advice);
        }

        static string FindProblem()
        {
            if (GraphicsSettings.defaultRenderPipeline == null) return "Chưa gán URP.";
            if (!EditorBuildSettings.scenes.Any(scene => scene.enabled)) return "Build Settings chưa có scene nào.";
            return null;
        }
    }
}
