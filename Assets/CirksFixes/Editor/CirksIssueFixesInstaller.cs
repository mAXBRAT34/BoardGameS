using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

internal static class CirksIssueFixesInstaller
{
    const string Controller = "Assets/Scripts/DiceController.cs";
    const string Icon = "Assets/Sprites/Dice.png";

    [MenuItem("Cirks/Install Issue Fixes")]
    static void Install()
    {
        try
        {
            string path = Path.Combine(Application.dataPath, "Scripts/DiceController.cs");
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
            if (!icon || !File.Exists(path))
                throw new IOException("Открой проект BoardGameS с DiceController.cs и Assets/Sprites/Dice.png.");

            string source;
            Encoding encoding;
            using (var reader = new StreamReader(path, new UTF8Encoding(false), true))
            {
                source = reader.ReadToEnd();
                encoding = reader.CurrentEncoding;
            }
            string newline = source.Contains("\r\n") ? "\r\n" : "\n";
            string normalized = source.Replace("\r\n", "\n");
            string updated = Apply(normalized, OldRoll, NewRoll);
            updated = Apply(updated, OldMove, NewMove);
            if (updated != normalized)
            {
                string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temporary, updated.Replace("\n", newline), encoding);
                    File.Replace(temporary, path, null);
                }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            if (updated != normalized) AssetDatabase.ImportAsset(Controller);
            EditorUtility.DisplayDialog("Cirks", "Готово. Установлены иконка, ходьба с разворотом и возврат при перебросе.", "OK");
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorUtility.DisplayDialog("Cirks", error.Message, "OK");
        }
    }

    [MenuItem("Cirks/Install Issue Fixes", true)]
    static bool CanInstall() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    static string Apply(string source, string before, string after)
    {
        // Verbatim constants follow the line endings used by the local checkout.
        before = before.Replace("\r\n", "\n");
        after = after.Replace("\r\n", "\n");
        if (source.Contains(after)) return source;
        int offset = source.IndexOf(before, StringComparison.Ordinal);
        if (offset < 0 || offset != source.LastIndexOf(before, StringComparison.Ordinal))
            throw new InvalidDataException("Код движения в DiceController.cs отличается от версии BoardGameS. Проверь свою версию скрипта.");
        return source.Remove(offset, before.Length).Insert(offset, after);
    }
    const string OldRoll = @"yield return Move(s,Mathf.Min(Finish,s.cell+value+bonus));";
    const string NewRoll = @"yield return Move(s, s.cell + value + bonus);";
    const string OldMove = @"    IEnumerator Move(Seat s,int target)
    {
        Pose(s,1);
        while(s.cell!=target)
        {
            Vector3 from=s.token.position;
            s.cell+=target>s.cell?1:-1;
            Vector3 to=Point(s.cell,turn) + Vector3.up * s.groundOffset;
            Sound(stepSound);
            for(float t=0;t<1;t+=Time.deltaTime*4)
            {
                s.token.position=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.16f;
                yield return null;
            }
            s.token.position=to;
        }
        Pose(s,0);
    }";
    const string NewMove = @"    IEnumerator Move(Seat s,int target)
    {
        int direction = target >= s.cell ? 1 : -1;
        int steps = Mathf.Abs(target - s.cell);
        Pose(s, 1);
        s.clip.SetSpeed(2.5);
        for (int step = 0; step < steps; step++)
        {
            if (s.cell == Finish) direction = -1;
            Vector3 from = s.token.position;
            s.cell += direction;
            Vector3 to = Point(s.cell, turn) + Vector3.up * s.groundOffset;
            Vector3 travel = to - from;
            if (Mathf.Abs(travel.x) > .01f)
                s.sprite.flipX = travel.x < 0f;
            // Keep the side-view artwork visible on the turns between rows.
            float side = s.sprite.flipX ? -1f : 1f;
            float yaw = Mathf.Clamp(Mathf.Atan2(-travel.z * side, Mathf.Abs(travel.x))
                * Mathf.Rad2Deg, -55f, 55f);
            s.token.rotation = Quaternion.Euler(0f, yaw, 0f);
            Sound(stepSound);
            for (float t = 0f; t < 1f; t += Time.deltaTime / .38f)
            {
                s.token.position = Vector3.Lerp(from, to, t);
                yield return null;
            }
            s.token.position = to;
        }
        Pose(s,0);
    }";
}
