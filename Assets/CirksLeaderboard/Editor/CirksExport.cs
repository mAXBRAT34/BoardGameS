using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CirksExport
{
    [MenuItem("Cirks/Export Windows ZIP")]
    public static void Build()
    {
        string target = EditorUtility.SaveFilePanel("Windows ZIP", "", "BoardGameS-Windows", "zip");
        if (string.IsNullOrEmpty(target)) return;
        string folder = Path.Combine(Path.GetTempPath(), "Cirks-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var result = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                Path.Combine(folder,"BoardGameS.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            if(result.summary.result != BuildResult.Succeeded) throw new System.Exception("Windows build failed: " + result.summary.result);
            string archive = folder + ".zip";
            ZipFile.CreateFromDirectory(folder,archive);
            File.Copy(archive,target,true);
            File.Delete(archive);
            EditorUtility.RevealInFinder(target);
        }
        finally { Directory.Delete(folder,true); }
    }
}
