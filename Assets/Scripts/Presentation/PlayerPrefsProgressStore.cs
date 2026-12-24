using TapedLoaded.App.Views;
using UnityEngine;

namespace TapedLoaded.Presentation
{
    /// <summary>
    /// 난이도 기록(R-84)을 PlayerPrefs에 둔다. 키는 "tl.record.{난이도 id}.{항목}"이다.
    /// 지우려면 Unity 메뉴 Edit > Clear All PlayerPrefs.
    /// </summary>
    public sealed class PlayerPrefsProgressStore : IProgressStore
    {
        private const string Prefix = "tl.record.";
        private const string LastKey = "tl.difficulty";

        public string LastDifficultyId
        {
            get => PlayerPrefs.GetString(LastKey, string.Empty);
            set
            {
                PlayerPrefs.SetString(LastKey, value ?? string.Empty);
                PlayerPrefs.Save();
            }
        }

        public DifficultyRecord Load(string difficultyId)
        {
            var record = new DifficultyRecord();
            if (string.IsNullOrEmpty(difficultyId)) return record;
            string key = Prefix + difficultyId;
            record.Runs = PlayerPrefs.GetInt(key + ".runs", 0);
            record.Wins = PlayerPrefs.GetInt(key + ".wins", 0);
            record.BestSeconds = PlayerPrefs.GetFloat(key + ".best", 0f);
            record.BestStage = PlayerPrefs.GetInt(key + ".stage", 0);
            return record;
        }

        public void Save(string difficultyId, DifficultyRecord record)
        {
            if (string.IsNullOrEmpty(difficultyId) || record == null) return;
            string key = Prefix + difficultyId;
            PlayerPrefs.SetInt(key + ".runs", record.Runs);
            PlayerPrefs.SetInt(key + ".wins", record.Wins);
            PlayerPrefs.SetFloat(key + ".best", record.BestSeconds);
            PlayerPrefs.SetInt(key + ".stage", record.BestStage);
            PlayerPrefs.Save();
        }
    }
}
