using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Local TOP 10, stored on this device via PlayerPrefs.
/// The best score per player is kept. Higher score is better.
/// </summary>
public static class CirksLeaderboardStore
{
    private const string SaveKey = "Cirks_Leaderboard_v1";
    private const string CurrentPlayerKey = "Cirks_PlayerName"; // CharacterSelect already uses this.
    private const string CleanupKey = "Cirks_Leaderboard_CleanedExamples_v1";

    [Serializable]
    public class Entry
    {
        public string playerName;
        public int score, heroId, playSeconds, place, matchSeconds;
        public bool hasDetails;
        public long playedAtUtcTicks;
    }

    [Serializable]
    public class Match
    {
        public long finishedUtcTicks;
        public int seconds;
        public List<Entry> players;
    }

    public static void ResetResults(){PlayerPrefs.DeleteKey(SaveKey);PlayerPrefs.Save();}

    public static List<Match> GetHistory() => Read().matches;

    [Serializable]
    private class SaveData
    {
        public List<Entry> entries = new List<Entry>();
        public List<Match> matches = new List<Match>();
    }

    public static List<Entry> GetTopScores()
    {
        SaveData save = Read();
        RankPlayers(save.entries);
        return save.entries;
    }

    public static void SubmitCurrentPlayerScore(int finalScore)
    {
        string selectedName = PlayerPrefs.GetString(CurrentPlayerKey, "Player");
        SubmitScore(selectedName, finalScore);
    }

    public static void SubmitScore(string playerName, int finalScore, int heroId = -1, int playSeconds = 0)
    {
        playerName = SanitizeName(playerName);
        if (finalScore < 0)
        {
            Debug.LogWarning("Leaderboard: Negative score was ignored.");
            return;
        }

        SaveData save = Read();
        save.entries.Add(new Entry { playerName = playerName, score = finalScore, heroId = heroId, playSeconds = Mathf.Max(0,playSeconds), hasDetails = heroId>=0 && heroId<7, playedAtUtcTicks = DateTime.UtcNow.Ticks });
        RankPlayers(save.entries);
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
        PlayerPrefs.Save();
        Debug.Log("Leaderboard: saved " + playerName + " with " + finalScore + " points.");
    }

    public static void SubmitMatch(List<Entry> standings)
    {
        if(standings.Count==0)return;
        SaveData save=Read();
        long stamp=DateTime.UtcNow.Ticks;
        foreach(var entry in standings)
        {
            entry.playedAtUtcTicks=stamp;
            entry.playerName=SanitizeName(entry.playerName);
        }
        save.matches.Insert(0,new Match{
            finishedUtcTicks=stamp, seconds=standings[0].matchSeconds,
            players=new List<Entry>(standings)
        });
        // Both views are committed together; ranking only mutates the entries list.
        save.entries.InsertRange(0,standings);
        RankPlayers(save.entries);
        PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(save));
        PlayerPrefs.Save();
    }

    private static string SanitizeName(string name)
    {
        name = (name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name)) name = "Player";
        return name.Length > 18 ? name.Substring(0, 18) : name;
    }

    private static SaveData Read()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return new SaveData();

        try
        {
            SaveData result = JsonUtility.FromJson<SaveData>(json);
            if (result == null || result.entries == null) return new SaveData();
            if(result.matches==null) result.matches=new List<Match>();
            result.entries.RemoveAll(x => x == null || x.score < 0);
            if(!PlayerPrefs.HasKey(CleanupKey))
            {
                result.entries.RemoveAll(e => !e.hasDetails && (e.playerName=="ffff" || e.playerName=="hhh" || e.playerName=="Test Player"));
                PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(result));
                PlayerPrefs.SetInt(CleanupKey,1);
                PlayerPrefs.Save();
            }
            return result;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Leaderboard save is corrupt: " + ex.Message);
            return new SaveData();
        }
    }

    private static void RankPlayers(List<Entry> entries)
    {
        foreach(var e in entries)e.playerName=SanitizeName(e.playerName);
        entries.Sort((a,b)=>{
            int points=b.score.CompareTo(a.score);
            if(points!=0)return points;
            int first=a.playedAtUtcTicks.CompareTo(b.playedAtUtcTicks);
            if(first!=0)return first;
            return StringComparer.OrdinalIgnoreCase.Compare(a.playerName,b.playerName);
        });
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        entries.RemoveAll(e=>!seen.Add(e.playerName));
    }
}
