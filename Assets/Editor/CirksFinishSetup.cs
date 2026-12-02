#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CirksFinishSetup
{
    const string Menu = "Cirks/Fix Dice and Add Results";
    [MenuItem(Menu)]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        { EditorUtility.DisplayDialog("Cirks", "Stop Play Mode and wait for compilation.", "OK"); return; }
        try
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            if (!File.Exists(Path.Combine(root, "Assets/Scripts/CirksSceneFlow.cs")))
                throw new IOException("Сначала установи обновление Carnival Board.");
            var files = new Dictionary<string, byte[]>();
            using (var zip = new ZipArchive(new MemoryStream(Convert.FromBase64String(Data)), ZipArchiveMode.Read))
                foreach (var e in zip.Entries)
                {
                    var path = e.FullName;
                    if (!path.StartsWith("Assets/") || path.Contains("..") || path.Contains("\\")) throw new IOException(path);
                    using (var input = e.Open()) using (var bytes = new MemoryStream())
                    {
                        input.CopyTo(bytes); var b = bytes.ToArray(); var dest = Path.Combine(root, path);
                        if (!File.Exists(dest) || !File.ReadAllBytes(dest).SequenceEqual(b)) files.Add(path, b);
                    }
                }
            if (files.Count == 0) { EditorUtility.DisplayDialog("Cirks", "Уже установлено. Начни партию и нажми на кубик.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Cirks", "Исправить клик по кубику и добавить итоги партии? Заменяемые файлы будут сохранены в CirksBackups.", "Установить", "Отмена")) return;
            var backup = Path.Combine(root, "CirksBackups", "Finish-" + Guid.NewGuid().ToString("N"));
            foreach (var p in files.Keys)
            {
                var dest = Path.Combine(root, p);
                if (!File.Exists(dest)) continue;
                var copy = Path.Combine(backup, p); Directory.CreateDirectory(Path.GetDirectoryName(copy)); File.Copy(dest, copy);
            }
            var written = new List<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var pair in files)
                {
                    var dest = Path.Combine(root, pair.Key); Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    written.Add(pair.Key); File.WriteAllBytes(dest, pair.Value);
                    if (!File.ReadAllBytes(dest).SequenceEqual(pair.Value)) throw new IOException(pair.Key);
                }
            }
            catch
            {
                written.Reverse(); foreach (var p in written) { var dest = Path.Combine(root, p); var copy = Path.Combine(backup, p); if (File.Exists(copy)) File.Copy(copy, dest, true); else File.Delete(dest); }
                throw;
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Cirks", "Файлы установлены. Дождись компиляции, начни партию и нажми на кубик.", "OK");
        }
        catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Cirks", ex.Message, "OK"); }
    }
    const string Data =
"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";
}
#endif
