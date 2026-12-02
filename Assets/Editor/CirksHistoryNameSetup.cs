#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CirksHistoryNamesSetup
{
    const string Menu = "Cirks/Install History and Name Check";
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
            if (!File.ReadAllText(Path.Combine(root, "Assets/Scripts/DiceController.cs")).Contains("FinishMatch()")) throw new IOException("Сначала установи обновление Fix Dice and Add Results.");
            if (!File.ReadAllText(Path.Combine(root, "Assets/CirksCharacterSelect/Scripts/CirksCharacterSelection.cs")).Contains("LockOnName")) throw new IOException("Сначала установи Tiles and Ranking.");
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
            if (files.Count == 0) { EditorUtility.DisplayDialog("Cirks", "Уже установлено. Открой Leaderboard.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Cirks", "Добавить историю партий и проверку занятых имён? Заменяемые файлы будут сохранены в CirksBackups.", "Установить", "Отмена")) return;
            var backup = Path.Combine(root, "CirksBackups", "HistoryNames-" + Guid.NewGuid().ToString("N"));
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
            EditorUtility.DisplayDialog("Cirks", "Файлы установлены. Дождись компиляции, открой Leaderboard.", "OK");
        }
        catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Cirks", ex.Message, "OK"); }
    }
    const string Data =
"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";
}
#endif
