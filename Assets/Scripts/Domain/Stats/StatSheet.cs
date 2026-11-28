namespace TapedLoaded.Domain.Stats
{
    /// <summary>
    /// 기본값과 수정치를 모아 두었다가 최종값을 계산하는 계산표(R-01).
    /// 최종값 = (기본 + Σ고정) × (1 + Σ퍼센트) × Π배수
    /// </summary>
    public sealed class StatSheet
    {
        private readonly float[] _base = new float[GunStatInfo.Count];
        private readonly float[] _flat = new float[GunStatInfo.Count];
        private readonly float[] _percent = new float[GunStatInfo.Count];
        private readonly float[] _multiply = new float[GunStatInfo.Count];

        public StatSheet()
        {
            for (int i = 0; i < GunStatInfo.Count; i++) _multiply[i] = 1f;
        }

        public void SetBase(GunStat stat, float value) => _base[(int)stat] = value;

        public float GetBase(GunStat stat) => _base[(int)stat];

        public void Add(StatModifier modifier)
        {
            int index = (int)modifier.Stat;
            switch (modifier.Op)
            {
                case ModifierOp.Flat:
                    _flat[index] += modifier.Value;
                    break;
                case ModifierOp.Percent:
                    _percent[index] += modifier.Value;
                    break;
                case ModifierOp.Multiply:
                    _multiply[index] *= modifier.Value;
                    break;
            }
        }

        /// <summary>범위 제한을 하기 전의 계산값.</summary>
        public float Evaluate(GunStat stat)
        {
            int index = (int)stat;
            float percentFactor = 1f + _percent[index];
            if (percentFactor < 0f) percentFactor = 0f;
            return (_base[index] + _flat[index]) * percentFactor * _multiply[index];
        }
    }
}
