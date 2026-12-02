#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
public static class CirksTurnPanelSetup
{
    const string Menu = "Cirks/Install Turn Panel";
    [MenuItem(Menu)]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        { EditorUtility.DisplayDialog("Cirks", "Stop Play Mode and wait for compilation.", "OK"); return; }
        try
        {
            var root = Directory.GetParent(Application.dataPath).FullName;
            const string controller = "Assets/Scripts/DiceController.cs";
            var files = new Dictionary<string, byte[]>();
            string original = File.ReadAllText(Path.Combine(root, controller));
            string source = original.Replace("\r\n", "\n");
            bool useBundled = false;
            if (!source.Contains("score=CurrentPoints(player)"))
            {
                try { source = PatchController(source); }
                catch (InvalidDataException ex)
                {
                    if (!File.Exists(Path.Combine(root, "Assets/Scripts/CirksIslandStage.cs")) ||
                        !File.Exists(Path.Combine(root, "Assets/Scripts/CirksShowUI.cs")) ||
                        !original.Contains("FinishMatch("))
                        throw new IOException("Для этого обновления нужен DiceController из версии с итогами партии. " + ex.Message);
                    if (!EditorUtility.DisplayDialog("Cirks", ex.Message +
                        "\nУстановить готовый контроллер поля с панелью? Это заменит локальные правки в DiceController.cs. Копия исходника сохранится в CirksBackups.",
                        "Использовать готовый", "Отмена")) return;
                    useBundled = true;
                }
                if (original.Contains("\r\n")) source = source.Replace("\n", "\r\n");
                if (!useBundled) files.Add(controller, System.Text.Encoding.UTF8.GetBytes(source));
            }
            using (var zip = new ZipArchive(new MemoryStream(Convert.FromBase64String(Data)), ZipArchiveMode.Read))
                foreach (var e in zip.Entries)
                {
                    var path = e.FullName;
                    if (path == "Board" || path == "BoardWithGuide")
                    {
                        bool withGuide = File.Exists(Path.Combine(root, "Assets/Scripts/CirksTileGuide.cs")) && original.Contains("tileGuide");
                        if (!useBundled || path != (withGuide ? "BoardWithGuide" : "Board")) continue;
                        path = controller;
                    }
                    if (!path.StartsWith("Assets/") || path.Contains("..") || path.Contains("\\")) throw new IOException(path);
                    using (var input = e.Open()) using (var bytes = new MemoryStream())
                    {
                        input.CopyTo(bytes); var b = bytes.ToArray(); var dest = Path.Combine(root, path);
                        if (!File.Exists(dest) || !File.ReadAllBytes(dest).SequenceEqual(b)) files.Add(path, b);
                    }
                }
            if (files.Count == 0) { EditorUtility.DisplayDialog("Cirks", "Панель уже установлена.", "OK"); return; }
            if (!EditorUtility.DisplayDialog("Cirks", "Добавить панель игроков и анимацию клеток? Заменяемые файлы будут сохранены в CirksBackups.", "Установить", "Отмена")) return;
            var backup = Path.Combine(root, "CirksBackups", "TurnPanel-" + Guid.NewGuid().ToString("N"));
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
            EditorUtility.DisplayDialog("Cirks", "Файлы установлены. Дождись компиляции и начни партию.", "OK");
        }
        catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Cirks", ex.Message, "OK"); }
    }
    static string PatchController(string source)
    {
        source = ReplaceOnce(source, @"public class DiceController :", @"public partial class DiceController :");
        source = ReplaceOnce(source, @"    IEnumerator Land(Seat s)
    {
        int cell=s.cell;
        bool hazard=cell==7 || cell==10 || cell==14 || cell==17 || cell==21;
        if(hazard)
        {
            if(s.shield){s.shield=false;message=""Shield blocked the trap!"";yield return new WaitForSeconds(.85f);yield break;}
            s.penalties++;
        }
        int destination=cell;
        switch(cell)
        {
            case 2: case 12: s.shield=true;message=""Shield: blocks the next trap"";break;
            case 3: case 18: destination+=2;message=""Springboard: +2"";break;
            case 5: case 15: s.tickets+=120;message=""Treasure: +120 points"";break;
            case 6: case 19: s.boost=true;message=""Rocket: +2 on your next roll"";break;
            case 7: case 21: destination-=2;message=""Ice slide: -2"";break;
            case 9: destination=13;message=""Portal to tile 14"";break;
            case 10: case 17: s.tickets-=80;message=""Toll: -80 points"";break;
            case 11: destination+=3;message=""Trampoline: +3"";break;
            case 14: destination=11;message=""Trapdoor to tile 12"";break;
            default:yield break;
        }
        Pose(s,2);
        yield return new WaitForSeconds(.85f);
        if(destination!=cell)yield return Move(s,destination);
        else Pose(s,0);
    }
", @"");
        source = ReplaceOnce(source, @"cam.fieldOfView = Mathf.Clamp(51f / Mathf.Min(1f, cam.aspect / 1.35f), 51f, 85f);", @"LayoutBoard();");
        source = ReplaceOnce(source, @"        if(CirksSceneFlow.Busy || CirksSceneFlow.VisitingSettings)return;", @"        if(CirksSceneFlow.Busy || CirksSceneFlow.VisitingSettings)return;
        if (cam && (Screen.width != layoutWidth || Screen.height != layoutHeight)) LayoutBoard();");
        source = ReplaceOnce(source, @"&& dieHitbox &&", @"&& dieHitbox && cam.pixelRect.Contains(Input.mousePosition) &&");
        source = ReplaceOnce(source, @"score=Mathf.Max(0,1000+player.cell*50+player.tickets-seconds-player.penalties*75)", @"score=CurrentPoints(player)");
        source = ReplaceOnce(source, @"            Rect timer=new Rect(14,14,174,42);
            GUI.Box(timer,GUIContent.none);
            CirksShowUI.Text(timer,""TIME   ""+CirksShowUI.Clock(Mathf.FloorToInt(elapsed)),21,Color.white,true);", @"            DrawTurnPanel();");
        source = ReplaceOnce(source, @"Rect status=new Rect(14,h-62,360,46);", @"Rect status=new Rect(PanelWidth+10,h-62,360,46);");
        source = ReplaceOnce(source, @"            if(view.Button(new Rect(w-177", @"            DrawTileEvent();
            if(view.Button(new Rect(w-177");
        source = ReplaceOnce(source, @"        if(finished)
", @"        if (finished || paused) Fill(new Rect(0,0,PanelWidth,h), panelInk);
        if(finished)
");
        return source;
    }
    static string ReplaceOnce(string source, string before, string after)
    {
        before = before.Replace("\r\n", "\n");
        after = after.Replace("\r\n", "\n");
        int i = source.IndexOf(before, StringComparison.Ordinal);
        if (i < 0 || source.IndexOf(before, i + before.Length, StringComparison.Ordinal) >= 0)
            throw new InvalidDataException("Отличается участок: " + before.Trim().Split('\n')[0]);
        return source.Substring(0, i) + after + source.Substring(i + before.Length);
    }
    const string Data = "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";
}
#endif
