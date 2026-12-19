using UnityEngine;

// 스테이지별 최고 별 개수를 저장 (PlayerPrefs)
public static class GameProgress
{
    public static string lastStage = "";   // 방금 나온 스테이지 (복도에서 그 문 앞에 세우기용)

    public static int GetStars(string id) => PlayerPrefs.GetInt("stars_" + id, 0);

    public static bool IsCleared(string id) => GetStars(id) > 0;

    public static void SaveStars(string id, int stars)
    {
        if (stars <= GetStars(id)) return;   // 최고 기록만 저장
        PlayerPrefs.SetInt("stars_" + id, stars);
        PlayerPrefs.Save();
    }
}