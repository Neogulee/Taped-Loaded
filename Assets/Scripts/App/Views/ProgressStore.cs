using System.Collections.Generic;

namespace TapedLoaded.App.Views
{
    /// <summary>난이도 하나의 기록(R-84). 판과 판 사이에 남는 것은 이것뿐이다. 능력치를 올려 주는 것은 없다.</summary>
    public sealed class DifficultyRecord
    {
        /// <summary>끝까지 간(이기거나 진) 판 수.</summary>
        public int Runs { get; set; }

        public int Wins { get; set; }

        /// <summary>가장 빨리 이긴 판의 전투 시간(초). 이긴 적이 없으면 0.</summary>
        public float BestSeconds { get; set; }

        /// <summary>가장 멀리 간 스테이지(1부터). 기록이 없으면 0.</summary>
        public int BestStage { get; set; }
    }

    /// <summary>
    /// 판과 판 사이에 남기는 기록을 어디에 두는지는 바깥이 정한다(포트). Unity에서는 PlayerPrefs, 테스트와 기본값은 메모리다.
    /// </summary>
    public interface IProgressStore
    {
        /// <summary>기록이 없으면 빈 기록을 준다(null 아님).</summary>
        DifficultyRecord Load(string difficultyId);

        void Save(string difficultyId, DifficultyRecord record);

        /// <summary>마지막에 고른 난이도 id. 없으면 null이나 빈 문자열.</summary>
        string LastDifficultyId { get; set; }
    }

    /// <summary>실행하는 동안만 기억한다.</summary>
    public sealed class InMemoryProgressStore : IProgressStore
    {
        private readonly Dictionary<string, DifficultyRecord> _records = new Dictionary<string, DifficultyRecord>();

        public string LastDifficultyId { get; set; }

        public DifficultyRecord Load(string difficultyId)
        {
            if (difficultyId != null && _records.TryGetValue(difficultyId, out DifficultyRecord found))
            {
                return new DifficultyRecord { Runs = found.Runs, Wins = found.Wins, BestSeconds = found.BestSeconds, BestStage = found.BestStage };
            }

            return new DifficultyRecord();
        }

        public void Save(string difficultyId, DifficultyRecord record)
        {
            if (difficultyId == null || record == null) return;
            _records[difficultyId] = new DifficultyRecord { Runs = record.Runs, Wins = record.Wins, BestSeconds = record.BestSeconds, BestStage = record.BestStage };
        }
    }
}
