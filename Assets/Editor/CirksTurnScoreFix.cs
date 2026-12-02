#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public static class CirksTurnScoreFix
{
    const string Panel = "Assets/Scripts/DiceController.TurnPanel.cs";
    const string Menu = "Cirks/Fix Turn Score";

    [MenuItem(Menu)]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Cirks", "Останови игру и нажми Fix Turn Score ещё раз.", "OK");
            return;
        }
        try
        {
            var path = Path.Combine(Application.dataPath, "Scripts/DiceController.TurnPanel.cs");
            if (!File.Exists(path))
                throw new IOException("Сначала установи панель игроков через Cirks → Install Turn Panel.");
            byte[] original = File.ReadAllBytes(path);
            // Keeping the UTF-8 BOM in the decoded string preserves it on write.
            var utf8 = new UTF8Encoding(false, true);
            string source = utf8.GetString(original);
            var pattern = new Regex(@"\bint\s+CurrentPoints\s*\(\s*Seat\s+(?<seat>\w+)\s*\)\s*\{[^{}]*?-\s*Mathf\s*\.\s*FloorToInt\s*\(\s*(?<clock>elapsed|\k<seat>\s*\.\s*activeSeconds)\s*\)");
            var matches = pattern.Matches(source);
            if (matches.Count != 1)
                throw new IOException("Не удалось найти формулу очков в " + Panel + ". Файл сохранён без изменений.");
            var clock = matches[0].Groups["clock"];
            if (clock.Value != "elapsed")
            {
                EditorUtility.DisplayDialog("Cirks", "Уже исправлено. Очки зависят от личного времени игрока.", "OK");
                return;
            }
            string updated = source.Remove(clock.Index, clock.Length)
                .Insert(clock.Index, matches[0].Groups["seat"].Value + ".activeSeconds");
            string backupDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "CirksBackups");
            Directory.CreateDirectory(backupDir);
            string backup = Path.Combine(backupDir, "TurnScore-" + Guid.NewGuid().ToString("N") + ".bak");
            string temp = Path.Combine(Path.GetDirectoryName(path), Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temp, utf8.GetBytes(updated));
                File.Replace(temp, path, backup);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            AssetDatabase.ImportAsset(Panel);
            EditorUtility.DisplayDialog("Cirks", "Готово. За секунду хода очко снимается только у активного игрока.", "OK");
        }
        catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Cirks", ex.Message, "OK"); }
    }
}
#endif