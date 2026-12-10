using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public static class KongSceneNames
{
    public const string Intro = "Intro";
    public const string Preferences = "Preferences";
    public const string Level1 = "Level1";
    public const string Level2 = "Level2";
    public const string Exit = "Exit";
}

public static class KongSessionData
{
    public static string PlayerName { get; set; } = "Player";
    public static float BarrelSpeed { get; set; } = 1f;
    public static float MinBarrelTime { get; set; } = 2f;
    public static float MaxBarrelTime { get; set; } = 4f;
    public static int StartingLives { get; set; } = 3;

    // Last run stats
    public static int LastScore { get; set; }
    public static int LastLevel { get; set; } = 1;
    public static float LastTime { get; set; }
}

[Serializable]
public class KongScoreEntry
{
    public string name;
    public int level;
    public int score;
    public float time;
    public bool isCurrentRun;
}

public static class KongDatabaseService
{
    // Using HTTPS host for WebGL compatibility; HTTP fallback is also available on the server
    private const string UpdateUrl = "https://104-129-130-168.us-tx-cloud-xip.com/updateDonkeyKong.php";
    private const string GetUrl = "https://104-129-130-168.us-tx-cloud-xip.com/getDonkeyKong.php";

    public static IEnumerator SubmitScore(string playerName, int level, int score, float time, Action<bool, string> onComplete = null)
    {
        string safeName = string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim();
        string escapedName = UnityWebRequest.EscapeURL(safeName);
        string formattedTime = time.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

        string url = $"{UpdateUrl}?name={escapedName}&level={level}&score={score}&time={formattedTime}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            bool success = request.result == UnityWebRequest.Result.Success;
            string response = success ? request.downloadHandler.text : request.error;
            onComplete?.Invoke(success, response);
        }
    }

    public static IEnumerator FetchLeaderboard(Action<bool, List<KongScoreEntry>, string> onComplete)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(GetUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                onComplete?.Invoke(false, new List<KongScoreEntry>(), request.error);
                yield break;
            }

            string raw = request.downloadHandler.text;
            List<KongScoreEntry> entries = ParseLeaderboardResponse(raw);
            onComplete?.Invoke(true, entries, raw);
        }
    }

    public static List<KongScoreEntry> ParseLeaderboardResponse(string rawText)
    {
        List<KongScoreEntry> list = new List<KongScoreEntry>();
        if (string.IsNullOrWhiteSpace(rawText)) return list;

        string trimmed = rawText.Trim();

        // Handle JSON array or wrapped JSON object if the PHP endpoint returns JSON
        if (trimmed.StartsWith("{") || trimmed.StartsWith("["))
        {
            string jsonArray = trimmed.StartsWith("{") ? ExtractFirstJsonArray(trimmed) : trimmed;
            if (!string.IsNullOrEmpty(jsonArray))
            {
                string wrapped = "{\"items\":" + jsonArray + "}";
                ScoreWrapper wrapper = JsonUtility.FromJson<ScoreWrapper>(wrapped);
                if (wrapper != null && wrapper.items != null)
                {
                    foreach (var item in wrapper.items)
                    {
                        list.Add(new KongScoreEntry
                        {
                            name = string.IsNullOrWhiteSpace(item.name) ? "Player" : item.name.Trim(),
                            level = item.level,
                            score = item.score,
                            time = item.time
                        });
                    }
                    return list;
                }
            }
        }

        // Fallback: line/pipe/comma/tab-delimited text rows
        string[] lines = trimmed.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines)
        {
            string[] parts = line.Split(new[] { '|', ',', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3)
            {
                string n = parts[0].Trim();
                if (n.Equals("name", StringComparison.OrdinalIgnoreCase)) continue;

                int.TryParse(parts.Length > 1 ? parts[1].Trim() : "1", out int lvl);
                int.TryParse(parts.Length > 2 ? parts[2].Trim() : "0", out int scr);
                float.TryParse(parts.Length > 3 ? parts[3].Trim() : "0",
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out float tm);

                list.Add(new KongScoreEntry
                {
                    name = string.IsNullOrWhiteSpace(n) ? "Player" : n,
                    level = lvl,
                    score = scr,
                    time = tm
                });
            }
        }

        return list;
    }

    public static List<KongScoreEntry> BuildTopTen(List<KongScoreEntry> remoteEntries, KongScoreEntry currentRun)
    {
        List<KongScoreEntry> combined = new List<KongScoreEntry>();
        if (remoteEntries != null)
        {
            combined.AddRange(remoteEntries);
        }

        if (currentRun != null)
        {
            currentRun.isCurrentRun = true;

            // If the exact current run isn't already matched, add it so Top 10 evaluation includes it
            bool alreadyPresent = false;
            foreach (var e in combined)
            {
                if (string.Equals(e.name, currentRun.name, StringComparison.OrdinalIgnoreCase) &&
                    e.score == currentRun.score &&
                    e.level == currentRun.level &&
                    Mathf.Abs(e.time - currentRun.time) < 0.05f)
                {
                    e.isCurrentRun = true;
                    alreadyPresent = true;
                    break;
                }
            }

            if (!alreadyPresent)
            {
                combined.Add(currentRun);
            }
        }

        combined.Sort((a, b) =>
        {
            int scoreCompare = b.score.CompareTo(a.score);
            if (scoreCompare != 0) return scoreCompare;
            int levelCompare = b.level.CompareTo(a.level);
            if (levelCompare != 0) return levelCompare;
            return a.time.CompareTo(b.time);
        });

        if (combined.Count > 10)
        {
            combined = combined.GetRange(0, 10);
        }

        return combined;
    }

    private static string ExtractFirstJsonArray(string json)
    {
        int start = json.IndexOf('[');
        int end = json.LastIndexOf(']');
        if (start >= 0 && end > start)
        {
            return json.Substring(start, end - start + 1);
        }
        return null;
    }

    [Serializable]
    private class ScoreWrapper
    {
        public KongScoreEntry[] items;
    }
}