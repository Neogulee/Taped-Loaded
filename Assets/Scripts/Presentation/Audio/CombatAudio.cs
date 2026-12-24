using System;
using System.Collections.Generic;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Effects;
using UnityEngine;

namespace TapedLoaded.Presentation.Audio
{
    /// <summary>
    /// 전투 소리(UC-03). 전투 이벤트를 받아 효과음을 낸다. 그림(CombatRenderer)과 나란히 붙는 또 하나의 전투 뷰다.
    /// 플레이어를 기준으로 왼쪽에서 난 일은 왼쪽에서 들리고, 멀리서 난 일은 조금 작게 들린다.
    /// 총소리는 한 번에 나간 피해에 따라 셋 중 하나를 고르고, 총마다 음높이를 조금씩 다르게 해서 세 자루가 구별되게 했다.
    /// 잡동사니를 연달아 주우면 음이 장음계로 한 칸씩 올라간다.
    /// </summary>
    public sealed class CombatAudio : ICombatView
    {
        /// <summary>이보다 약한 한 번은 가벼운 총소리(연사 빌드).</summary>
        private const float LightShotDamage = 12f;

        /// <summary>이보다 센 한 번은 묵직한 총소리(산탄·묵직 빌드, 강해진 탄).</summary>
        private const float HeavyShotDamage = 45f;

        /// <summary>잡동사니를 이만큼 이상 떨구는 적은 크게 부서진다(엘리트·보스). 보통 적은 1~4다.</summary>
        private const float BigKillJunk = 6f;

        /// <summary>이 시간(전투 초) 안에 다시 주우면 연속으로 친다.</summary>
        private const float PickupStreakWindow = 0.6f;

        /// <summary>이만큼 옆에서 난 소리는 끝까지(MaxPan) 한쪽으로 치우친다.</summary>
        private const float PanDistance = 14f;

        private const float MaxPan = 0.6f;

        /// <summary>이 거리까지는 원래 크기, 그 뒤로 FalloffRange만큼 가면서 FalloffAmount만큼 작아진다.</summary>
        private const float NearDistance = 6f;

        private const float FalloffRange = 14f;
        private const float FalloffAmount = 0.45f;

        /// <summary>화염 방사 한 번의 소리 크기와 음높이. 연사가 8배라 아주 작게, 낮게 낸다.</summary>
        private const float FlameShotVolume = 0.3f;

        private const float FlameShotPitch = 0.55f;

        private static readonly float[] GunPitches = { 1f, 1.06f, 0.94f };

        /// <summary>장음계(반음 수). 연속으로 주울 때마다 한 칸씩 오르고, 끝에 닿으면 거기 머문다.</summary>
        private static readonly int[] PickupSteps = { 0, 2, 4, 5, 7, 9, 11, 12 };

        private readonly SfxPlayer _player;
        private readonly System.Random _random = new System.Random(7);
        private CombatWorld _world;
        private int _pickupStreak;
        private float _lastPickupTime;

        public CombatAudio(SfxPlayer player)
        {
            _player = player != null ? player : throw new ArgumentNullException(nameof(player));
        }

        public void Bind(CombatWorld world)
        {
            _world = world;
            _pickupStreak = 0;
            _lastPickupTime = float.NegativeInfinity;

            // 보스 방은 들어서자마자 낮은 경보로 알린다.
            if (world != null && world.Goal.Kind == StageGoalKind.DefeatBoss) _player.Play(Sfx.Alarm, 1f, 0.8f);
        }

        public void Unbind() => _world = null;

        public void Present(IReadOnlyList<CombatEvent> events)
        {
            if (_world == null) return;
            for (int i = 0; i < events.Count; i++) PlayEvent(events[i]);
        }

        private void PlayEvent(CombatEvent e)
        {
            switch (e.Type)
            {
                case CombatEventType.GunFired:
                    PlayShot(e);
                    break;
                case CombatEventType.Hit:
                    PlayAt(Sfx.Hit, e.Position);
                    break;
                case CombatEventType.CriticalHit:
                    PlayAt(Sfx.Crit, e.Position);
                    break;
                case CombatEventType.EnemyKilled:
                    PlayAt(e.Value >= BigKillJunk ? Sfx.KillBig : Sfx.Kill, e.Position);
                    break;
                case CombatEventType.Explosion:
                    // 값은 폭발 반경. 클수록 크게.
                    PlayAt(Sfx.Boom, e.Position, Mathf.Clamp(0.6f + e.Value * 0.15f, 0.6f, 1f));
                    break;
                case CombatEventType.ChainArc:
                    PlayAt(Sfx.Zap, e.Position);
                    break;
                case CombatEventType.WetShock:
                    // R-52: 젖은 적이 배로 감전. 지직 소리를 조금 낮게 겹친다.
                    PlayAt(Sfx.Zap, e.Position, 0.6f, 0.05f, 0.8f);
                    break;
                case CombatEventType.KnockbackImpact:
                    // R-64: 부딪히는 소리. 맞은 소리를 낮고 크게 빌려 쓴다.
                    PlayAt(Sfx.Hit, e.Position, 1f, 0.05f, 0.7f);
                    break;
                case CombatEventType.Retaliate:
                    // R-75: 반격. 다친 소리와 같이 나므로 맞은 소리를 낮고 작게 빌려 쓴다.
                    PlayAt(Sfx.Hit, e.Position, 0.8f, 0.05f, 0.8f);
                    break;
                case CombatEventType.SteamBlast:
                    // R-56: 과열 순간 증기 폭발. 과열 쉬익 소리(GunOverheated)와 같이 나므로 폭발은 낮고 작게.
                    PlayAt(Sfx.Boom, e.Position, 0.8f, 0.05f, 0.7f);
                    break;
                case CombatEventType.PlayerHurt:
                    _player.Play(Sfx.Hurt, 1f, Vary(0.03f));
                    break;
                case CombatEventType.GunOverheated:
                    _player.Play(Sfx.Overheat, 1f, Vary(0.04f));
                    break;
                case CombatEventType.GunJammed:
                    _player.Play(Sfx.Jam);
                    break;
                case CombatEventType.JunkCollected:
                    PlayPickup();
                    break;
                case CombatEventType.EnemyShot:
                    PlayAt(Sfx.EnemyShot, e.Position);
                    break;
                case CombatEventType.WallBounce:
                    PlayAt(Sfx.Bounce, e.Position);
                    break;
                case CombatEventType.EliteSpawned:
                    PlayAt(Sfx.Alarm, e.Position, 1f, 0f);
                    break;
                case CombatEventType.StrikeLanded:
                    // R-87 누전: 낙뢰. 폭발음을 높게.
                    PlayAt(Sfx.Boom, e.Position, 0.8f, 0.05f, 1.5f);
                    break;
                case CombatEventType.StageShift:
                    // R-85: 보스가 다음 단계로 넘어가기 시작한다. 엘리트 경보를 낮게.
                    PlayAt(Sfx.Alarm, e.Position, 1f, 0f, 0.7f);
                    break;
                case CombatEventType.StageStarted:
                    PlayAt(Sfx.Boom, e.Position, 1f, 0.05f, 0.7f);
                    break;
                case CombatEventType.EnemyExploded:
                    // R-46: 적이 스스로 터지는 소리. 부품 폭발보다 크고 낮게.
                    PlayAt(Sfx.Boom, e.Position, 1f, 0.05f, 0.8f);
                    break;
                case CombatEventType.EnemyHealed:
                    // R-47: 고치는 소리. 작업대 보강 소리를 작게 빌려 쓴다.
                    PlayAt(Sfx.Reinforce, e.Position, 0.45f, 0.05f, 1.2f);
                    break;
                case CombatEventType.ShieldBlocked:
                    // R-44: 쟁반에 막힌 탄은 튕김 소리를 높게 낸다. 맞은 소리(Hit)도 같이 난다.
                    PlayAt(Sfx.Bounce, e.Position, 0.8f, 0.05f, 1.35f);
                    break;
            }
        }

        private void PlayShot(CombatEvent e)
        {
            // 화염 방사(R-39)는 초당 열 번쯤 쏘므로 가벼운 총소리를 낮고 작게 낸다. 같은 소리 거르기(SoundBank)가 겹침을 줄인다.
            if (IsFlame(e.GunIndex))
            {
                _player.Play(Sfx.ShotLight, FlameShotVolume, FlameShotPitch * Vary(0.08f));
                return;
            }

            Sfx sound = e.Value >= HeavyShotDamage ? Sfx.ShotHeavy : e.Value >= LightShotDamage ? Sfx.Shot : Sfx.ShotLight;
            float gunPitch = e.GunIndex >= 0 && e.GunIndex < GunPitches.Length ? GunPitches[e.GunIndex] : 1f;
            _player.Play(sound, 1f, gunPitch * Vary(0.04f));
        }

        private bool IsFlame(int gunIndex)
        {
            IReadOnlyList<GunMount> guns = _world.Guns;
            return gunIndex >= 0 && gunIndex < guns.Count && guns[gunIndex].Build.FireMode == FireMode.Flame;
        }

        private void PlayPickup()
        {
            float now = _world.Elapsed;
            _pickupStreak = now - _lastPickupTime <= PickupStreakWindow ? _pickupStreak + 1 : 0;
            _lastPickupTime = now;
            int step = PickupSteps[Mathf.Min(_pickupStreak, PickupSteps.Length - 1)];
            _player.Play(Sfx.Pickup, 1f, Mathf.Pow(2f, step / 12f));
        }

        /// <summary>전투 안 어느 자리에서 난 소리. 플레이어 기준으로 좌우를 나누고 멀면 줄인다.</summary>
        private void PlayAt(Sfx sound, Vec2 position, float volume = 1f, float pitchVariation = 0.05f, float pitch = 1f)
        {
            Vec2 listener = _world.Player.Position;
            float pan = Mathf.Clamp((position.X - listener.X) / PanDistance, -1f, 1f) * MaxPan;
            float distance = Vec2.Distance(position, listener);
            float falloff = 1f - FalloffAmount * Mathf.Clamp01((distance - NearDistance) / FalloffRange);
            _player.Play(sound, volume * falloff, Vary(pitchVariation) * pitch, pan);
        }

        /// <summary>1 근처에서 ±amount만큼 흔든 음높이. 같은 소리가 반복돼도 덜 기계적으로 들린다.</summary>
        private float Vary(float amount) => 1f + ((float)_random.NextDouble() * 2f - 1f) * amount;
    }
}
