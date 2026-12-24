# 04. 상세 설계

> OOAD 4단계: 도메인 모델의 개념을 실제 클래스로 옮기고, 책임을 배정하고, 객체들이 어떻게 협력하는지 정한다.
> 이 문서의 이름은 모두 코드에 있는 이름이다.

## 1. 핵심 도메인: 총과 부품

```mermaid
classDiagram
    direction LR
    class Gun {
        +GunDefinition Definition
        +IReadOnlyList~PartInstance~ Parts
        +int Version
        +int Reinforcements
        +GunBuild Build
        +Attach(PartInstance)
        +Reinforce()
    }
    class GunBuildCalculator {
        <<static>>
        +Calculate(GunDefinition, parts, GunRules, int reinforcements) GunBuild
    }
    class GunBuild {
        +GunStats Stats
        +IReadOnlyList~IHitTrigger~ HitTriggers
        +float TotalWeight
        +float LoadRatio
        +float OverloadMultiplier
        +ShotBoostEstimate ShotBoosts
        +float EstimatedDps
        +float BulletDps
        +float HeatBalancePerSecond
        +float SecondsToOverheat
    }
    class ShotBoostEstimate {
        <<value>>
        +float Heat
        +float Burst
        +float BigShot
        +float Total
        +For(GunStats, GunRules) ShotBoostEstimate
    }
    class DamageEstimate {
        +float BulletDps
        +AddPerHitDamage(float ratio)
        +AddBurn(float ratio, float duration)
        +float Total
    }
    class IDamageEstimating {
        <<interface>>
        +Estimate(DamageEstimate)
    }
    class ExplosionTrigger
    class BurnTrigger
    class GunStats {
        +this[GunStat] float
        +Damage, FireRate, ProjectileCount ...
    }
    class StatSheet {
        +SetBase(GunStat, float)
        +Add(StatModifier)
        +Evaluate(GunStat) float
    }
    class PartInstance {
        +int InstanceId
        +PartDefinition Definition
        +RarityDefinition Rarity
        +IReadOnlyList~IPartEffect~ Benefits
        +IReadOnlyList~IPartEffect~ Drawbacks
        +float Weight
        +ApplyTo(IBuildSink)
    }
    class PartDefinition {
        +string Id
        +IReadOnlyList~PartTag~ Tags
        +IReadOnlyList~EffectRange~ Benefits
        +IReadOnlyList~EffectRange~ Drawbacks
        +float BaseWeight
        +int BasePrice
        +RarityDefinition Rarity
    }
    class EffectRange {
        +IPartEffect Min
        +IPartEffect Max
        +bool IsRanged
        +Roll(float t) IPartEffect
        +Roll(IRandom) IPartEffect
    }
    class IRollableEffect {
        <<interface>>
        +Lerp(IPartEffect other, float t) IPartEffect
    }
    class RarityDefinition {
        +string Id
        +string DisplayName
        +int Rank
        +float PriceMultiplier
        +DropWeightAt(int stage) float
    }
    class IPartEffect {
        <<interface>>
        +ApplyTo(IBuildSink, float scale)
    }
    class IBuildSink {
        <<interface>>
        +AddModifier(StatModifier)
        +AddHitTrigger(IHitTrigger)
    }
    class IPartBuildSink {
        <<interface>>
        +int OtherPartCount
        +CountOtherTag(PartTag) int
        +TryClaimFireMode(FireMode) bool
    }
    class FireModeEffect {
        +FireMode Mode
        +StatModifier[] Modifiers
        +int ShownOnCard
    }
    class PerTagStatEffect {
        +PartTag Tag
        +StatModifier PerPart
    }
    class LeanBuildEffect {
        +int MaxOtherParts
        +StatModifier Modifier
    }
    class StatEffect
    class OnHitExplosionEffect
    class OnHitChainEffect
    class OnHitSlowEffect
    class OnHitBurnEffect
    class OnHitKnockbackEffect
    class IWeightPenaltyCurve {
        <<interface>>
        +OverloadMultiplier(float loadRatio) float
    }
    class QuadraticOverloadPenalty

    Gun o-- "0..*" PartInstance
    Gun ..> GunBuildCalculator : 빌드 요청
    GunBuildCalculator ..> StatSheet
    GunBuildCalculator ..> IWeightPenaltyCurve
    GunBuildCalculator --> GunBuild : 생성
    GunBuild *-- GunStats
    GunBuild *-- ShotBoostEstimate
    GunBuildCalculator ..> ShotBoostEstimate : 평균 강화 배율
    GunBuildCalculator ..> IPartBuildSink : 안쪽 통로가 구현
    GunBuild ..> DamageEstimate : 예상 DPS 계산
    IDamageEstimating ..> DamageEstimate
    IDamageEstimating <|.. ExplosionTrigger
    IDamageEstimating <|.. BurnTrigger
    PartInstance --> PartDefinition
    PartDefinition --> RarityDefinition
    PartDefinition *-- EffectRange : 줄마다 범위
    PartInstance o-- IPartEffect : 굴린 효과
    EffectRange --> IPartEffect : 양 끝
    EffectRange ..> IRollableEffect : 사잇값 요청
    IPartEffect ..> IBuildSink
    IPartEffect <|-- IRollableEffect
    IRollableEffect <|.. StatEffect
    IRollableEffect <|.. OnHitExplosionEffect
    IRollableEffect <|.. OnHitChainEffect
    IRollableEffect <|.. OnHitSlowEffect
    IRollableEffect <|.. OnHitBurnEffect
    IRollableEffect <|.. OnHitKnockbackEffect
    IRollableEffect <|.. PerTagStatEffect
    IRollableEffect <|.. LeanBuildEffect
    IRollableEffect <|.. PerWeightStatEffect
    IRollableEffect <|.. PerDistinctTagEffect
    IRollableEffect <|.. OnHitSoakEffect
    IRollableEffect <|.. OnHitOilEffect
    IRollableEffect <|.. OnHitMarkEffect
    IRollableEffect <|.. OnHitSpreadBurnEffect
    IRollableEffect <|.. OnCritExplosionEffect
    IRollableEffect <|.. OnKillBurstEffect
    IBuildSink <|-- IPartBuildSink
    PerTagStatEffect ..> IPartBuildSink : 다른 부품의 태그를 센다
    LeanBuildEffect ..> IPartBuildSink : 다른 부품 수를 본다
    PerWeightStatEffect ..> IPartBuildSink : 다른 부품 무게를 센다
    PerDistinctTagEffect ..> IPartBuildSink : 태그 가짓수를 센다
    IPartEffect <|.. FireModeEffect
    FireModeEffect ..> IPartBuildSink : 공격 방식을 차지한다
    IWeightPenaltyCurve <|.. QuadraticOverloadPenalty
```

**설계 결정**

- **빌드는 값처럼 다룬다.** `GunBuild`는 만들어진 뒤 바뀌지 않는다. 부품이 바뀌면 `Gun`이 빌드를 버리고(`Version` 증가) 필요할 때 새로 계산한다. 전투 쪽은 `Version`만 보고 새 빌드를 받는다.
- **효과는 빌드 내부를 모른다.** 효과는 `IBuildSink`에 "이 수정치를 더해 줘", "이 적중 효과를 달아 줘"라고만 말한다. 그래서 새 효과 종류를 추가해도 `Gun`과 `GunBuildCalculator`는 그대로다(OCP).
- **효과와 부작용을 나눠 둔다.** 카드는 둘을 초록 줄과 빨간 줄로 나눠 보여 주고(R-24), 미리보기는 부작용을 하나도 빠뜨리지 않아야 한다(R-25). 같은 `StatEffect`라도 어느 목록에 있느냐로 뜻이 갈린다.
- **희귀도는 종류에 붙는다(R-26).** `RarityDefinition`은 `PartDefinition`이 가지고, `PartInstance.Rarity`는 그 값을 넘겨줄 뿐이다. 희귀도는 빌드 계산에 들어가지 않으므로 `GunBuildCalculator`와 효과들은 희귀도를 모른다. 희귀도를 쓰는 곳은 뽑기(`OfferGenerator.WeightOf`), 부품 값(`EconomyRules.ValueOf`), 화면 색뿐이다. 예전의 부품 상태(녹슨~새)는 같은 부품을 위아래로만 줄 세워서 고민이 없었고, 같은 부품끼리의 차이는 이미 범위 굴림이 맡고 있어서 없앴다.
- **배수형 수정치의 크기 조절**은 `StatModifier.Scaled`가 맡는다. "1에서 벗어난 정도"를 키우므로 ×0.6을 1.4배 하면 ×0.44가 된다. 지금 콘텐츠는 배율 1만 쓰지만(R-02 없앰) 강화 같은 규칙을 위해 `IPartEffect.ApplyTo(sink, scale)`의 배율과 함께 남겨 둔다.
- **예상 DPS는 적중 효과가 자기 몫을 적는다(R-28).** `GunBuild`는 빌드를 만들 때 `DamageEstimate`에 탄 피해를 넣고, 적중 효과 중 `IDamageEstimating`을 구현한 것(폭발, 화상)에게 자기 몫을 적게 한다. 연쇄·둔화·밀치기는 한 마리 기준으로 피해를 더하지 않으므로 구현하지 않는다(ISP). 화상이 겹치지 않는다는 규칙은 `DamageEstimate.AddBurn`이 전투 규칙과 똑같이(가장 센 것만) 따른다. `IBuildSink`와 같은 모으는 그릇(Collecting Parameter)이라, 새 피해 효과도 이 계산을 고치지 않고 끼어든다. 값은 빌드를 만들 때 한 번만 계산한다. HUD가 매 프레임 읽기 때문이다.
- **범위는 정의에, 굴린 값은 인스턴스에(Type Object).** `PartDefinition`은 줄마다 `EffectRange`(최소·최대)를 갖고, `PartInstance`는 만들어질 때 한 번 굴린 실제 효과를 갖는다(R-20). 빌드 계산은 인스턴스의 굴린 효과만 보므로 `GunBuildCalculator`는 범위를 모른다.
- **사잇값은 효과가 스스로 만든다.** 효과마다 숫자 구성이 달라서(폭발은 비율·반경, 연쇄는 확률·횟수…) 범위 쪽에서 일반적으로 섞을 수 없다. 그래서 각 효과가 `IRollableEffect.Lerp`로 같은 종류의 다른 효과와 섞는 법을 안다(Information Expert). 다른 스탯끼리 섞는 실수는 `EffectRange`를 만들 때 바로 예외가 난다.
- **고정 효과는 난수를 쓰지 않는다.** 범위 없는 줄은 굴리지 않으므로, 콘텐츠에 범위를 추가하지 않는 한 기존 시드의 결과가 바뀌지 않는다(NFR-02). R-71로 콘텐츠의 범위를 모두 없애서 부품을 얻을 때 난수를 하나도 쓰지 않는다(그때 시드별 결과가 한 번 바뀌었다).
- **굴림 장치는 남긴다(R-71).** 콘텐츠는 모두 고정값이지만 `EffectRange`·`IRollableEffect.Lerp`·범위 설명기는 그대로 둔다. 강화·품질처럼 같은 부품의 세기를 나누는 규칙이 생기면 다시 쓴다. `BuiltInParts`에는 범위를 만드는 도우미가 없어서 콘텐츠에 범위를 넣으려면 도우미부터 되살려야 하고, `ContentTests.EveryPart_EffectsAreFixed`가 막는다.
- **범위 표시는 App이 한다.** 카드의 "피해 −6 [−7~−5]"(~~"피해 +27% [20~35%]"~~, R-42)는 `PartTextFormatter`가 효과 종류별로 등록한 범위 설명기로 만든다. 굴린 값과 정의의 범위를 그대로 보여 준다.
- **보이는 수치는 정수, 칸은 도메인에 둔다(R-42).** "1이 실제로 얼마인지"(`GunStatInfo.DisplayStep`)는 굴림을 반올림하는 데도 필요해서 Domain에 둔다. App은 `TextUtil.Stat`으로 값 ÷ 칸을 보여 주고, 배수는 `TextUtil.Times`로 ×N·÷N으로 쓴다. 콘텐츠는 `Points(stat, n)`으로 보이는 숫자 그대로 적는다(공속 +3 = `Points(FireRate, 3)` = 초당 +0.3발). 내부 계산식(기본 + 고정값) × (1 + 비율) × 배수는 그대로라 화염 방사의 ÷7은 고정값 뒤에 걸린다. `ContentTests.EveryShownNumber_IsAWholeNumber`가 모든 부품의 보이는 숫자를 지킨다. 퍼센트를 고정값으로 옮기며 달라진 점: 시작 총이 셋 다 같아서 고정값이 어느 총에서나 같은 가치이고, 피해 부작용을 여러 개 쌓으면 퍼센트보다 아프다(바닥 1).
- **강해지는 탄은 크기는 스탯, 차례는 사격 상태(R-31).** "열 가득일 때 +80%", "과열 뒤 탄 +175%", "큰 탄 +140%"는 `GunStat`이라서 부품이 다른 스탯처럼 더하고, 범위 굴림·한도·미리보기를 그대로 탄다. 지금 열이 얼마인지, 과열 뒤 탄이 몇 발 남았는지, 몇 번째 발인지는 전투 중에만 있는 상태라 `GunMount`가 든다(아래 2절). 빌드는 정적인 값만 안다.
- **평균 강화 배율은 열 흐름을 발 단위로 센다.** `ShotBoostEstimate`는 `GunMount`와 같은 열 규칙(발당 열기, 냉각, 과열·회복 비율, 과열 중 냉각 배율)으로 "식은 총으로 30초 계속 쏠 때"를 식으로 푼다. 시뮬레이션을 돌리지 않으므로 미리보기를 여러 개 만들어도 싸다. 대신 식이 실제와 어긋나지 않게 `SpecialPartTests.HeatBonusEstimate_MatchesFiringTheMountFor30Seconds`가 진짜 `GunMount`를 1/60초로 돌린 평균과 5% 안에서 맞는지 본다. 과열시키는 발이 딱 떨어지지 않아 평균 반 발 늦게 오는 것까지 넣었다.
- **같은 총의 부품을 보는 효과는 넓힌 통로를 쓴다(R-33).** `PerTagStatEffect`·`LeanBuildEffect`는 `IBuildSink`가 `IPartBuildSink`이면 다른 부품 수·태그를 세고, 아니면 아무것도 하지 않는다. 계산기는 부품마다 효과를 적용하기 전에 지금 몇 번째 부품인지(`Applying`)를 통로에 적어 두고, 통로는 그 자리만 빼고 부품 목록 전체를 센다. 그래서 자기 자신은 세지 않고, 같은 부품 둘은 서로를 세고, 붙인 순서는 결과를 바꾸지 않는다. 기존 효과와 `IBuildSink`는 바뀌지 않았다(OCP, ISP).
- **공격 방식은 탄의 성질을 한꺼번에 바꾸는 효과다(R-39).** 화염 방사는 전투에 새 공격 판정(원뿔·광선)을 만들지 않고, 탄을 짧고 느리고 굵게 만들어 쉼 없이 쏘게 하는 수정치 묶음(`FireModeEffect.Modifiers`)이다. 그래서 `CombatWorld`·적중 효과·예상 DPS·강해지는 탄은 하나도 바뀌지 않았고, 다른 부품이 모두 그대로 섞인다(빨대는 불길을 늘리고, +자 배관은 세 갈래로, 고무 타이어는 벽에 튀는 불꽃으로). 진짜 원뿔 판정을 만들면 탄속·관통·튕김·탄 수 부품이 그 총에서 아무 일도 안 하고, "한 발" 기준 부품(태엽·압력솥 추)과 적중 효과의 빈도를 다시 정해야 해서 이쪽을 골랐다. 방식은 `IPartBuildSink.TryClaimFireMode`로 먼저 붙인 부품이 차지하고(효과는 붙인 차례대로 적용된다), 결과는 `GunBuild.FireMode`에 담긴다. 화면(`CombatRenderer`·`CombatAudio`)은 이 값만 보고 탄을 불길로 그리고 낮고 작은 총소리를 낸다. 카드 한 줄에는 묶음의 앞 몇 개(`ShownOnCard`)만 적고, 나머지는 미리보기와 총 정보에 숫자로 보인다(R-24, R-25). 총 카드와 미리보기는 꺼진 방식 부품을 고무 패킹처럼 "꺼짐"·"안 켜짐"으로 적는다.
- **엮어야 값이 나는 효과는 셋 중 하나로 들어간다(R-51~64).** 새 계산 단계를 만들지 않고 이미 있는 통로에 끼웠다. ① 같은 총을 보는 효과는 `IPartBuildSink`에 셀 거리만 더했다(`OtherPartWeight`, `CountOtherDistinctTags`): 역기 원판, 짝짝이 양말. ② 적에게 상태를 남기는 효과는 적중 효과 + `IHitContext`의 새 능력(`ApplyWet`·`ApplyOil`·`ApplyMark`·`SpreadBurn`·`DealShockDamage`)이다: 분무기, 식용유, 형광펜, 풀무. 상태는 화상·둔화처럼 `Enemy` 필드이고 `CombatWorld`가 시간을 흘리며, 거두는 쪽(연쇄 피해·화상 틱·탄 피해)이 상태를 보고 곱한다. 그래서 상태를 건 총과 거두는 총이 달라도 된다. ③ 탄의 피해 흐름에 끼는 것은 스탯이다: 튕길수록 피해(`Projectile.Ricochet`), 느려진 적 피해(`CombatWorld.Hit`), 증기 폭발(`UpdateGuns`의 과열 순간), 탄이 늘수록 피해·열 여유 피해(`GunBuildCalculator`의 계산 끝), 부딪힘 피해(밀치기 때 `Enemy`에 실어 두고 `UpdateEnemies`가 겹침·벽을 본다). 스탯이라 미리보기·총 정보·범위 굴림·한도를 그대로 탄다.
- **늦게 정해지는 피해는 두 번 계산한다(R-60, R-63).** 탄 수와 열 여유는 모든 수정치(열 여유는 무게 페널티까지)를 계산해야 정해지므로, `PelletDamageBonus`·`HeadroomDamageBonus`는 처음부터 계산표(`StatSheet`)에 넣을 수 없다. 계산기가 한 번 평가한 값으로 더할 피해를 구해 계산표에 피해 고정값으로 넣고 피해만 다시 평가한다. 그래서 배수(화염 방사의 ÷7)가 다른 피해 고정값과 똑같이 걸린다. 처음에는 끝에 그냥 더해서, 초당 9.6번 쏘는 화염 방사에 드라이아이스를 붙이면 한 발마다 통째로 붙어 짝 배율이 ×5.9(시너지 1.91)였다.
- **처치 효과는 미뤄서 처리한다(R-55).** `Kill`은 탄 처리·폭발·화상 틱·증기 폭발 어디에서든 불리고, 처치 효과는 다시 검색하고 피해를 준다. 그 자리에서 부르면 검색 버퍼를 쓰는 도중에 같은 버퍼를 또 쓰게 된다. 그래서 `Kill`은 `KillInfo`를 대기열에 넣기만 하고, `Step`이 사격·탄·적 행동 뒤에 `ResolveKills`로 비운다. 처리 중에 부서진 적은 대기열 끝에 붙어 같은 루프에서 처리되므로 연쇄가 한 스텝 안에 끝난다. 누가 부쉈는지는 피해를 줄 때마다 `Enemy.LastHitGun`을 적어 둬서 안다(화상은 불을 붙인 총 `BurnGunIndex`). 처치 효과는 따로 빌드 통로를 만들지 않고 적중 효과 목록에 `IKillTrigger`도 구현한 트리거로 들어간다(`KillBurstTrigger.OnHit`은 비어 있다). 그래서 `IBuildSink`와 `GunBuild`는 그대로다.
- **켜지지 않는 공격 방식은 부작용도 없다(R-39 고침).** 가스 토치의 사거리 −6을 부작용 줄에서 방식 묶음으로 옮겼다. 부작용 줄일 때는 방식이 안 켜진 두 번째 토치도 사거리를 깎아 사거리 1인 총이 됐다(짝 측정 `가스 토치 ×2 = ×0.00`). 카드 한 줄에 사거리까지 4개를 적는다(`ShownOnCard` 3 → 4).
- **붙인 부품은 떼지 않는다(v0.2).** 드라이버(`ToolKit`), `Gun.DetachAt`, `RunSession`의 떼기·드라이버 사기, 결과값 `NoScrewdriver`를 모두 지웠다. 고장처럼 데이터로 끌 수 있는 엔진 규칙(2절)과 달리 떼기는 화면·결제·불변식(I-04)에 걸친 플레이어 행동이라, 남겨 두면 지킬 코드만 늘어난다. 다시 넣는다면 3절의 원칙대로 결제와 변경을 한 번에 하는 `RunSession` 메서드 하나로 넣는다.
- **보강은 계산표의 기본값 쪽이다(R-34).** `Gun.Reinforcements`만큼 적재 한도 고정값을 부품보다 먼저 넣는다. 횟수는 총이 들고, 값 치르기는 `RunSession`이 한다(3절). 보강하면 `Version`이 올라 빌드를 새로 받는다.

## 2. 전투

```mermaid
classDiagram
    direction LR
    class CombatWorld {
        +PlayerAvatar Player
        +IReadOnlyList~Enemy~ Enemies
        +IReadOnlyList~Projectile~ Projectiles
        +IReadOnlyList~EnemyShot~ EnemyShots
        +IReadOnlyList~GunMount~ Guns
        +IReadOnlyList~CombatEvent~ Events
        +ArenaBounds Arena
        +CombatOutcome Outcome
        +int JunkCollectedThisStep
        +Step(float, CombatInput)
        +RefreshGunBuilds()
        +SpawnEnemy(EnemyDefinition, Vec2) Enemy
    }
    class GunMount {
        +GunBuild Build
        +float Heat
        +bool IsOverheated
        +bool IsJammed
        +bool CanFire
        +int ShotsFired
        +int BurstShotsLeft
        +Tick(float, GunRules)
        +NextShotBoost(GunRules) ShotBoost
        +RegisterShot(GunRules, IRandom) FireResult
        +RefreshBuild()
    }
    class ShotBoost {
        <<value>>
        +float DamageMultiplier
        +bool Empowered
    }
    class IHitContext {
        <<interface>>
        +QueryTargets(Vec2, float, results)
        +DealTriggerDamage(target, float, int)
        +ApplySlow(target, float, float)
        +ApplyBurn(target, float, float, int)
        +ApplyKnockback(target, Vec2, float, int)
    }
    class IHitTrigger {
        <<interface>>
        +OnHit(HitInfo, IHitContext)
    }
    class ExplosionTrigger
    class ChainTrigger
    class SlowTrigger
    class BurnTrigger
    class KnockbackTrigger
    class ICombatTarget {
        <<interface>>
        +int Id
        +Vec2 Position
        +bool IsAlive
    }
    class Enemy {
        +Vec2 Heading
        +TelegraphKind TelegraphKind
        +float Telegraph
        +bool IsElite
        +bool IsBurrowed
        +float Radius
        +float ContactDamage
        +int JunkValue
        ~MakeElite(체력, 크기, 몸통 피해, 잡동사니 배율)
    }
    class EnemyDefinition {
        +IEnemyBehavior Behavior
    }
    class IEnemyBehavior {
        <<interface>>
        +Begin(Enemy, IEnemyContext)
        +Update(Enemy, IEnemyContext, float) Vec2
    }
    class IEnemyContext {
        <<interface>>
        +Vec2 PlayerPosition
        +ArenaBounds Arena
        +FireEnemyShot(from, dir, speed, damage, radius)
        +SpawnMinion(EnemyDefinition, Vec2)
        +PullPlayer(Vec2)
        +SelfDestruct(Enemy, radius, playerDamage, enemyDamage)
        +HealAllies(Enemy, radius, fraction)
        +LeaveHazard(Vec2, radius, seconds, damage)
    }
    class ChaseBehavior
    class ScurryBehavior
    class WeaveBehavior
    class ShooterBehavior
    class ChargerBehavior
    class BouncerBehavior
    class SummonerBehavior
    class ShieldBearerBehavior
    class AmbushBehavior
    class KamikazeBehavior
    class HealerBehavior
    class TrailBehavior
    class SpinnerBehavior
    class FloorHazard {
        +float Radius
        +float Lifetime
        +float Damage
    }
    class EnemyShield {
        +float ArcDegrees
        +float DamageTaken
        +Covers(heading, travel) bool
    }
    class ArenaBounds {
        <<value>>
        +Contains(Vec2, float) bool
        +Clamp(Vec2, float) Vec2
    }
    class EnemyShot
    class Projectile {
        +int PierceLeft
        +int BounceLeft
        +int WallBounceLeft
        +bool IsCritical
        +bool IsEmpowered
    }
    class SpatialHashGrid {
        <<internal>>
        +Insert(Enemy)
        +Query(Vec2, float, results)
    }
    class WaveDirector {
        <<internal>>
        +Tick(...)
    }

    CombatWorld *-- "3" GunMount
    CombatWorld o-- "*" Enemy
    CombatWorld o-- "*" Projectile
    CombatWorld o-- "*" EnemyShot
    CombatWorld *-- SpatialHashGrid
    CombatWorld *-- WaveDirector
    CombatWorld *-- ArenaBounds
    CombatWorld ..|> IHitContext
    CombatWorld ..|> IEnemyContext
    Enemy --> EnemyDefinition
    EnemyDefinition --> IEnemyBehavior
    IEnemyBehavior ..> IEnemyContext
    IEnemyBehavior <|.. ChaseBehavior
    IEnemyBehavior <|.. ScurryBehavior
    IEnemyBehavior <|.. WeaveBehavior
    IEnemyBehavior <|.. ShooterBehavior
    IEnemyBehavior <|.. ChargerBehavior
    IEnemyBehavior <|.. BouncerBehavior
    IEnemyBehavior <|.. SummonerBehavior
    IEnemyBehavior <|.. ShieldBearerBehavior
    IEnemyBehavior <|.. AmbushBehavior
    IEnemyBehavior <|.. KamikazeBehavior
    IEnemyBehavior <|.. HealerBehavior
    IEnemyBehavior <|.. TrailBehavior
    IEnemyBehavior <|.. SpinnerBehavior
    CombatWorld o-- "*" FloorHazard
    EnemyDefinition --> EnemyShield : 방패(있으면)
    EnemyDefinition --> EnemyDefinition : 분열 조각(있으면)
    GunMount --> Gun
    GunMount ..> ShotBoost : 이번 발
    CombatWorld ..> ShotBoost : 탄에 곱한다
    IHitTrigger <|.. ExplosionTrigger
    IHitTrigger <|.. ChainTrigger
    IHitTrigger <|.. SlowTrigger
    IHitTrigger <|.. BurnTrigger
    IHitTrigger <|.. KnockbackTrigger
    IHitTrigger ..> IHitContext
    ICombatTarget <|.. Enemy
```

**설계 결정**

- **의존 역전으로 순환을 끊는다.** 적중 효과(Effects)는 전투 세계에 무언가를 해야 하지만, 전투(Combat)는 효과를 써야 한다. 효과 쪽에 `IHitContext`·`ICombatTarget`을 정의하고 전투 세계가 구현하게 해서, 패키지 의존이 Combat → Effects 한 방향이 된다.
- **적중 효과는 연쇄되지 않는다.** `DealTriggerDamage`로 준 피해는 다른 적중 효과를 부르지 않는다(R-08). 폭발이 폭발을 부르는 무한 연쇄를 구조적으로 막는다.
- **화면은 이벤트로만 안다.** 세계는 `CombatEvent`를 한 스텝 동안 모아 두기만 한다. 폭발 연출, 피격 깜빡임은 프레젠테이션이 이벤트를 보고 만든다.
- **쓰지 않는 규칙은 지우지 않고 콘텐츠로 끈다.** 고장과 흔들림은 v0.2에서 부작용으로 쓰지 않기로 했지만, 엔진(`GunRules.JamChance`, `GunMount`)과 테스트는 남겨 두고 콘텐츠 수치만 0으로 했다. 규칙이 데이터로 켜고 끄이게 설계돼 있어서 다시 쓸 때 코드를 고칠 필요가 없다. 값이 0이면 HUD·카드에 아예 안 나온다. 실수로 다시 들어오지 않게 `ContentTests`가 지킨다(R-25).
- **열기는 총이 아니라 장착 상태에 있다.** `Gun`은 부품과 빌드(정적)를, `GunMount`는 전투 중 열기·쿨다운·고장(동적)을 맡는다. 보상으로 빌드가 바뀌어도 열기는 이어진다.
- **지속 효과는 적이 상태로 들고, 세계가 시간을 흘린다.** 화상·둔화·밀림은 `Enemy`의 필드(남은 시간, 남은 밀림 거리)이고, 트리거는 `IHitContext`로 "걸어 달라"고만 한다. 매 스텝 줄이고 피해를 주는 일은 `CombatWorld`가 한다. 트리거가 시간을 몰라도 되고, 고정 스텝 결정성이 유지된다.
- **적 행동은 전략이고, 상태는 적이 든다(R-30).** `IEnemyBehavior`는 적 종류마다 하나이고 같은 종류의 적이 함께 쓴다. 그래서 행동 객체는 상태가 없고, 단계·타이머·방향·예고는 `Enemy`의 필드에 둔다. 행동은 "가고 싶은 속도"만 돌려주고, 둔화·밀어내기·밀치기·벽은 `CombatWorld`가 한곳에서 적용한다. 그래서 새 행동도 벽을 뚫거나 둔화를 무시하지 못한다.
- **행동도 세계를 모른다.** 적중 효과가 `IHitContext`로만 세계에 말하듯, 행동은 `IEnemyContext`(플레이어 위치, 벽, 난수, 적 탄 쏘기, 부하 부르기, 끌어당기기)로만 말한다. 테스트는 진짜 `CombatWorld`로 돌리지만, 행동 자체는 가짜 통로로도 시험할 수 있다.
- **부하는 스텝 끝에 나온다.** 적 목록을 도는 중에 목록이 늘면 이번 스텝에 몇 마리가 움직일지 헷갈린다. 행동이 부른 부하는 모아 뒀다가 스텝 끝에 내보내고, 살아 있는 적 상한을 지킨다.
- **예고는 데이터다.** 행동은 `Enemy.TelegraphKind`·`Telegraph`(0~1)·`TelegraphSize`·`Heading`만 적는다. 선을 긋고 고리를 그리는 건 프레젠테이션이 한다. 나중에 스프라이트 애니메이션으로 바꿔도 도메인은 그대로다.
- **벽은 값 객체 하나다(R-29).** `ArenaBounds`가 "안에 있나", "안으로 끌어오기", "가장 먼 구석"을 안다. 플레이어 이동, 적 이동, 적 등장, 탄, 흡입이 모두 이것만 쓴다.
- **치명타는 쏠 때 정한다.** 맞을 때 굴리면 관통·튕김 탄이 적마다 다르게 굴려져 설명하기 어렵다. 쏠 때 정하면 "이 탄은 치명타"라는 한 문장으로 끝나고, 폭발·연쇄·화상도 커진 피해를 그대로 이어받는다(R-23). 확률이 0이면 난수를 쓰지 않는다.
- **강해지는 탄도 쏠 때 정한다(R-31).** `CombatWorld`는 쏘기 직전에 `GunMount.NextShotBoost`로 이번 발의 배율을 묻고, 한 번에 나가는 탄 모두에 곱한 뒤 `RegisterShot`으로 열과 발 수를 올린다. 묻는 쪽은 상태를 바꾸지 않아서 순서가 헷갈리지 않는다. 배율을 아는 건 열·과열 뒤 탄·발 수를 가진 `GunMount`뿐이다(Information Expert). 강해진 탄은 `Projectile.IsEmpowered`로 표시만 하고, 크고 밝게 그리는 건 프레젠테이션이 한다.
- **벽 튕김은 탄을 옮기는 자리에서(R-32).** 빠른 탄을 잘게 나눠 옮기는 그 루프에서 벽을 넘은 순간 접어 넣는다. 그래서 튕긴 직후의 같은 조각에서 바로 충돌을 본다. 튕기면 `CombatEventType.WallBounce`를 남겨 화면이 작은 고리를 그린다.
- **엘리트는 새 적 종류가 아니라 같은 적의 강화판이다(R-36).** `CombatWorld`가 방 등장표에서 뽑은 적을 `Enemy.MakeElite`로 키운다. 그래서 행동(`IEnemyBehavior`)을 그대로 쓰고, 적 종류를 엘리트용으로 하나씩 더 만들 필요가 없다. 크기·몸통 피해·잡동사니 양은 종류에서 바로 읽던 값이었는데, 개체마다 달라질 수 있게 `Enemy`가 등장할 때 복사해 들고 있게 바꿨다. 언제 나올지는 `CombatRules.EliteSpawnFractions`로 세계를 만들 때 시각표를 정해 두고 매 스텝 확인한다(6.3절). `MakeElite`가 `internal`이라 다른 어셈블리는 적을 마음대로 키울 수 없다.
- **분열·방패는 적 종류의 데이터, 숨기는 행동이 켜는 상태다(R-43~45).** 분열(`SplitInto`·`SplitCount`)과 방패(`EnemyShield`)는 어떤 행동과도 섞일 수 있어서 행동이 아니라 `EnemyDefinition`에 둔다. 토스터의 걸음은 미니 청소봇과 같은 `ScurryBehavior`이고, 방패만 다른 행동에 붙여도 된다. 숨기는 "언제 숨고 언제 솟을지"가 행동마다 달라서 `AmbushBehavior`가 `Enemy.IsBurrowed`를 켜고 끈다. 세계는 그 상태만 본다.
- **방패는 탄 하나에만 묻는다(R-44).** `CombatWorld.Hit`이 `EnemyShield.Covers(Heading, 탄 방향)`으로 막혔는지 보고 들어갈 피해만 줄인다. 적중 효과에는 줄지 않은 피해를 넘겨서, 폭발·화상·전기 부품이 방패를 뚫는 수단이 된다(부품 쪽은 고칠 것이 없다). 폭발·연쇄 피해(`DealTriggerDamage`)는 방패를 보지 않는다. 막는 쪽은 `Heading`이고, 행동이 그것을 천천히 돌려서 "둘레를 돌면 뚫린다"는 수가 생긴다.
- **숨은 적은 칸에 넣지 않는다(R-45).** 공간 해시를 다시 짤 때 `IsTargetable`(살아 있고 숨지 않음)만 넣는다. 그래서 탄 충돌·폭발·연쇄·유도·튕김·밀어내기가 한 군데 고침으로 모두 숨은 적을 지나간다. 총 조준(`FindNearestEnemy`)만 목록을 직접 돌아서 따로 거른다. 숨고 솟는 순간은 세계가 행동 전후의 `IsBurrowed`를 견줘 `EnemyBurrowed`·`EnemySurfaced` 이벤트로 알린다(행동 통로 `IEnemyContext`는 그대로).
- **분열 조각도 스텝 끝에 나온다(R-43).** 부하와 같은 대기열(`PendingSpawn`)에 "나오자마자 밀려 나갈 거리"를 더해 넣는다. 부서짐은 탄 처리·화상 중에 일어나지만 적 목록은 적 행동이 끝난 뒤에만 늘어난다.
- **새 공격은 통로 하나씩 늘린다(R-46~48).** 자폭·고침·자국은 세계의 상태(다른 적의 체력, 바닥 위험 지대 목록)를 바꿔야 해서 `IEnemyContext`에 `SelfDestruct`·`HealAllies`·`LeaveHazard`를 더했다. 행동은 여전히 세계 내부를 모른다. 나선 탄막(`SpinnerBehavior`)은 있던 `FireEnemyShot`만으로 된다.
- **탄막 적은 수로 누른다(R-67).** 탄 수를 줄이면 그 적의 개성(나선, 반 칸 비킨 두 번째 고리)이 흐려져서, 행동은 그대로 두고 한꺼번에 나오는 수를 `EnemyDefinition.MaxAlive`로 막는다. 웨이브 쪽(`WaveDirector`)은 무엇을 뽑을지만 정하고, 살아 있는 수를 아는 `CombatWorld.SpawnWave`가 상한에 닿은 종류를 건너뛴다. 다시 뽑지 않아서 난수 쓰임이 바뀌지 않는다.
- **자폭은 부서짐이 아니다(R-46).** `SelfDestruct`는 체력을 0으로 만들 뿐 `Kill`을 부르지 않아 잡동사니·분열·처치 수가 없다. 그래서 "터지기 전에 부수면 보상"이 된다. 행동이 스스로 사라진 스텝에는 세계가 이동·접촉을 건너뛴다. 휘말린 다른 적은 보통 피해(`ApplyDamage`)라 부서지면 보상이 있다.
- **바닥 위험 지대는 적 탄과 같은 풀 개체다(R-48).** `FloorHazard`는 적 탄처럼 풀에서 꺼내 쓰고 `RemoveDead`에서 돌려놓는다. 피해는 `HurtPlayer`를 거쳐서 무적 시간이 저절로 박자를 정한다(따로 쿨다운이 없다). 개수 상한(`CombatRules.MaxHazards`)으로 오래 버틴 판에서도 목록이 끝없이 늘지 않는다.

## 3. 런(집합 루트)과 경제

```mermaid
classDiagram
    direction LR
    class RunSession {
        <<aggregate root>>
        +Loadout Loadout
        +Wallet Wallet
        +Bag Bag
        +int StageIndex
        +int PendingRewards
        +StageNode NextNode
        +EnterNextStage() RunActionResult
        +CreateCombatSetup() CombatSetup
        +AddJunk(int) int
        +CreateRewardOffer() RewardOffer
        +TryReroll(RewardOffer) RunActionResult
        +TakeRewardToGun(offer, int, int) RunActionResult
        +SkipReward(RewardOffer) RunActionResult
        +TryAttachFromBag(int, int) RunActionResult
        +TryScrapFromBag(int) RunActionResult
        +ReinforceCostOf(int) int
        +TryReinforce(int) RunActionResult
        +bool CanVisitShop
        +OpenShop() Shop
        +TryBuyPart(Shop, int) RunActionResult
        +CompleteCurrentStage() int
    }
    class Loadout {
        +const GunCount = 3
    }
    class RewardOffer {
        +IReadOnlyList~PartInstance~ Options
        +int RerollCount
        +bool IsResolved
        ~ReplaceOptions(options)
        ~Take(int) PartInstance
        ~Decline()
    }
    class OfferGenerator {
        +Generate(OfferRequest, PartMinter, IRandom) List~PartInstance~
    }
    class EconomyRules {
        +RerollCost(int) int
        +int ShopPartCount
        +float ShopPriceRatio
        +ReinforceCost(int) int
        +ValueOf(PartInstance) int
        +PriceOf(PartInstance) int
        +SellValueOf(PartInstance) int
    }
    class IContentCatalog {
        <<interface>>
    }
    class RouteGenerator {
        +PickNext(stage, combatRooms, bossRooms, previous, IRandom) StageNode
    }
    class Shop

    RunSession *-- Loadout
    RunSession *-- Wallet
    RunSession *-- Bag
    RunSession --> IContentCatalog
    RunSession ..> OfferGenerator
    RunSession ..> RouteGenerator
    RunSession ..> EconomyRules
    RunSession ..> RewardOffer : 생성·확정
    RunSession o-- "0..1" Shop : 스테이지 사이 진열대
    Loadout *-- "3" Gun
```

**설계 결정**

- **결제와 상태 변경을 한곳에서.** 리롤은 "고철 차감 + 후보 교체", 상점 구매는 "고철 차감 + 팔림 표시 + 가방에 넣기"처럼 여러 객체를 함께 바꾼다. 이런 행동은 모두 `RunSession`을 거치게 해서 불변식(I-01~I-03, I-05)을 지킨다. `RewardOffer`의 상태 변경 메서드가 `internal`인 이유다. 다른 어셈블리는 결제를 건너뛸 수 없다.
- **실패는 예외가 아니라 결과값.** 고철 부족, 이미 팔린 상품처럼 플레이어가 충분히 할 수 있는 실수는 `RunActionResult`로 돌려준다. 예외는 계약 위반(잘못된 인덱스로 내부 메서드 호출 등)에만 쓴다.
- **가격 공식은 `EconomyRules`에만.** 리롤·부품 값·상점가·분해 가치·보강 공식과 상점 부품 수가 흩어지지 않게 했다(Information Expert). 상점가와 분해 가치는 둘 다 부품 값(`ValueOf`)에 비율을 곱하므로, 상점 물가는 `ShopPriceRatio` 하나로 맞추고 분해 가치는 건드리지 않는다(R-14).
- **고물상은 방이 아니라 스테이지 사이에 연다(R-38).** `RunSession`이 스테이지 사이 진열대를 들고 있다가 다음 방에 들어갈 때(`EnterNextStage`) 버린다. 그래서 상점 화면을 몇 번 열고 닫아도 `OpenShop`이 같은 `Shop`을 돌려주고(나갔다 들어오는 것으로 물건을 다시 뽑을 수 없다), 지난 진열대로 사려는 호출은 `TryBuyPart`가 `InvalidSelection`으로 막는다. 들를 수 있는지(`CanVisitShop`)도 런이 정하고, 작업대 화면은 그 값으로 버튼을 켤지만 정한다. 방 종류에서 상점을 빼서 경로·전투 준비·클리어 보상에 있던 "상점 방이면" 분기가 모두 없어졌다.
- **다음 방은 런이 정해 둔다(R-68).** 방마다 가장 이른 스테이지(`RoomDefinition.EarliestStage`, R-77)가 있어서 `PickNext`는 아직 나올 수 없는 방을 먼저 뺀다. `RunSession`이 런을 만들 때와 `CompleteCurrentStage`에서 `RouteGenerator.PickNext`로 다음 방을 하나 정해 `NextNode`에 둔다. 화면은 이 값을 읽기만 하고(작업대 버튼의 방 이름, 다음 방 보기 화면), `EnterNextStage`가 그 방에 들어간다. 처음 물을 때 정하는(lazy) 방식은 쓰지 않았다. 그러면 작업대가 이름을 물었는지에 따라 고물상 진열대를 뽑는 난수 순서가 바뀌어, 같은 시드와 같은 행동인데 결과가 달라진다(NFR-02). 바로 앞 방을 빼는 것도 `PickNext`가 한다: 남은 방 수만큼만 굴리고 앞 방 자리를 건너뛰어서 난수를 한 번만 쓴다. ~~`GetRouteOptions`/`ChooseRoute(int)`로 후보 3개 중 하나를 고른다~~는 방 편향(`LootTable`, `RewardRules.RoomBias`)과 함께 지웠다.
- **보강도 결제와 변경을 한 번에(R-34).** `RunSession.TryReinforce`가 값(그 총의 보강 횟수로 정해짐)을 치르고 `Gun.Reinforce`를 부른다. 고철이 모자라면 아무것도 바꾸지 않고 `NotEnoughScrap`을 돌려준다.

### 3.1 ~~방어구(R-66)~~

2026-12-07에 없앴다(요구사항 규칙 10-1). `Armor`·`BodyBuild`·`BodyContribution`·`BodyRules`, `RunSession`의 방어구 행동(`ArmorSlot`·`TakeRewardToArmor`·`TryAttachFromBagToArmor`·`TryReinforceArmor`), `CombatSetup.Body`와 `PlayerAvatar`의 방어력·재생·줍는 범위, `ArmorTextFormatter`와 네 번째 칸, 생존 측정(`Survival.cs`·`KiteBot.cs`)을 모두 지웠다. 몸 능력치는 같은 날 부품의 스탯으로 다시 넣었다(아래 3.2, R-72). 생존 측정은 커밋 aecd29e에 남아 있다.

### 3.2 몸을 지키는 부품(R-72~75)

- **몸 능력치도 총 스탯이다.** 따로 "몸" 객체를 두지 않고 `GunStat`에 `BodyHealth`·`BodyDefense`·`BodyRegen`을 더했다. 그래서 부품 효과·굴림·정수 표시(R-42)·과적 배율·미리보기가 총 스탯과 같은 길을 쓴다. 계산 끝에서 세 몸 스탯에 과적 배율을 곱한다(`GunBuildCalculator`).
- **주인공에게 모으는 것은 전투 세계.** `CombatWorld.ApplyBody`가 세 `GunMount`의 빌드에서 몸 몫을 더해 `PlayerAvatar`(최대 체력·방어력·재생)에 넣는다. 처음 만들 때와 `RefreshGunBuilds`(전투 중 보상) 때 부른다. 피해는 `HurtPlayer` 한곳에서 방어력을 곱하고, 재생은 스텝마다 `Regenerate`가 더한다.
- **공격과 엮이는 셋은 총이 하는 일에 붙는다.** 적중 회복은 `Hit`에서 탄마다 한 번(`Projectile.HasLeeched`), 부수면 회복은 `Kill`에서 부순 총(`LastHitGun`)으로, 반격은 `HurtPlayer` 뒤 `Retaliate`가 증기 폭발(R-56)과 같은 모양으로 둘레를 친다. 적 탄·바닥에 맞아 터진 반격이 부순 적의 처치 효과는 `UpdateHazards` 뒤의 `ResolveKills`가 처리한다.
- **태그는 새로 만들지 않았다.** 몸을 지키는 부품은 "안정"(Reliability, 총 이름 "튼튼총")을 달고, 무거운 것은 "묵직", 공격과 엮이는 것은 그 공격의 태그를 같이 단다. 태그는 총 이름·덩이 색·짝짝이 양말(R-59)에만 쓰이므로 화면 쪽 표를 늘리지 않았다.

## 4. 애플리케이션 계층

```mermaid
classDiagram
    direction LR
    class GameFlow {
        +RunSession Run
        +GameViews Views
        +ScreenModelFactory Models
        +StartNewRun()
        +Tick(float)
        +ToggleGunInfo()
        +ChangeState(IGameState)
        +PushState(IGameState)
        +PopState()
    }
    class IInputSource {
        <<interface>>
        +ReadMove() Vec2
        +WasGunInfoPressed() bool
    }
    class IGameState {
        <<interface>>
        +Enter()
        +Exit()
        +Tick(float)
        +OnCovered()
        +OnUncovered()
    }
    class GameStateBase {
        <<abstract>>
    }
    class TitleState
    class StagePreviewState
    class CombatState
    class RewardState
    class WorkbenchState
    class ShopState
    class ResultState
    class GunInfoState
    class PauseState
    class IGunInfoView {
        <<interface>>
        +Show(GunInfoViewModel, IGunInfoListener)
        +Hide()
    }
    class IGunInfoListener {
        <<interface>>
        +OnClose()
    }
    class GameViews
    class IRewardView {
        <<interface>>
        +Show(RewardViewModel, IRewardListener)
        +Hide()
    }
    class IRewardListener {
        <<interface>>
        +OnTakeToGun(int, int)
        +OnTakeToBag(int)
        +OnSkip()
        +OnReroll()
    }
    class ScreenModelFactory
    class PartTextFormatter

    GameFlow o-- "1..*" IGameState : 상태 스택
    IGameState <|.. GameStateBase
    GameStateBase <|-- TitleState
    GameStateBase <|-- StagePreviewState
    GameStateBase <|-- CombatState
    GameStateBase <|-- RewardState
    GameStateBase <|-- WorkbenchState
    GameStateBase <|-- ShopState
    GameStateBase <|-- ResultState
    GameStateBase <|-- GunInfoState
    GameStateBase <|-- PauseState
    RewardState ..|> IRewardListener
    GunInfoState ..|> IGunInfoListener
    GameFlow --> GameViews
    GameFlow --> IInputSource
    GameViews --> IRewardView
    GameViews --> IGunInfoView
    GameFlow --> ScreenModelFactory
    ScreenModelFactory --> PartTextFormatter
```

- **상태 객체가 곧 프레젠터다(MVP · Passive View).** 상태는 화면 모델을 만들어 뷰에 넘기고, 뷰는 그리기만 한다. 사용자의 결정은 리스너 인터페이스로 상태에 돌아온다. 뷰 쪽에는 로직이 없어서 IMGUI를 다른 UI로 바꿔도 흐름은 그대로다.
- **화면별로 인터페이스를 나눈다(ISP).** 보상 뷰는 보상 화면에 필요한 것만 안다.
- **미리보기는 도메인이 계산하고, 문구는 App이 만든다.** `Gun.PreviewWith(part)`는 총을 바꾸지 않고 "붙였다고 가정한 빌드"를 돌려준다(Information Expert, 부작용 없음). `GunTextFormatter.CreatePreview`가 전후를 비교해 바뀌는 기초 능력치(`BasicChanges`)와 바뀐 특수 수치(`SpecialChanges`, 앞의 셋까지), "열: 28초 뒤 과열 → 3초 뒤 과열" 같은 문구를 만든다(R-49). 능력치 한 칸(`GunStatLineViewModel`)은 이름·전·후·덧붙임·좋고 나쁨을 나눠 넘겨서 뷰가 값만 색칠한다(`ImGuiDraw.StatLineText`). 예상 DPS는 미리보기에 없다. 한 마리 기준 DPS가 관통·연쇄·튕김을 못 세서 틀린 숫자가 고민을 대신했다. 열은 열 수지(+3.6/초) 대신 과열까지 걸리는 시간으로 쓴다(R-05). 줄마다 나아짐·나빠짐·그대로를 함께 넘겨서 뷰가 색만 고르게 한다(그대로인 줄은 흐리게). 보상 화면과 작업대 가방은 이 미리보기를 붙이기 버튼에 그대로 담아서, 숫자를 보고 바로 누르게 한다. 상점은 같은 미리보기를 보기만 하는 칸으로 보여 준다(산 부품은 가방으로 가고 작업대에서 붙인다). 미리보기를 만드는 코드는 셋이 같은 `ScreenModelFactory.CreatePreviews` 하나다.
- **적중 효과 이름도 등록식이다.** 총 카드는 "적중 효과: 폭발 ×2 · 화상"처럼 이름을 쓴다. `GunTextFormatter.RegisterTrigger<T>(이름)`으로 종류별 이름을 등록하므로 새 적중 효과가 생겨도 문구 코드를 고치지 않는다.
- **단축키도 뷰의 일이다.** 숫자·←/→·Enter 같은 단축키는 IMGUI 화면이 읽어서 버튼을 누른 것과 똑같은 리스너 호출로 바꾼다. 그래서 상태 객체와 리스너는 키보드를 모르고, 흐름 테스트도 그대로다. 키를 누르고 있어도 한 번만 받는 처리는 `ImGuiScreenHost.ConsumeKey`가 맡는다(03-architecture 4절). 버튼 글자에 단축키를 적어("여기에 붙이기 [2]") 따로 설명하지 않아도 알게 한다.
- **총 이름은 App이 짓는다(R-35).** `GunNamer`가 `GunDefinition.NamePrefix`(색)와 붙은 부품의 태그로 "노란 산탄총"을 만든다. 이름은 화면 문구라서 `Gun`은 자기 이름이 바뀌는 줄 모른다. 태그 → 총 종류 이름은 `UiText.GunNoun` 한곳에 있다. 안정 태그는 다른 태그가 없을 때만 센다(R-78). 미리보기는 `GunNamer.NameWith(총, 부품)`으로 붙인 뒤의 이름을 구해 달라질 때만 `GunPreviewViewModel.NewName`에 담는다. HUD·작업대·상점·총 정보·결과 화면이 모두 같은 함수를 써서 이름이 화면마다 어긋나지 않는다.
- **고른 카드는 뷰의 상태다.** 카드를 고르는 건 결정이 아니라 둘러보기라서 리스너로 알리지 않는다. 결정(어느 총에 붙임·가방·리롤·건너뛰기·분해·사기)만 리스너로 간다. 작업대는 고른 카드를 부품 번호로 기억해서, 붙이거나 분해해 그 카드가 빠지면 그 자리(끝이었으면 마지막) 카드로 옮겨 간다.
- **총 정보는 아무 상태 위에나 얹는다(R-27).** 키 입력은 `GameFlow.Tick`이 상태보다 먼저 확인해서 `GunInfoState`를 넣거나 뺀다. 그래서 다음 방 보기·전투·보상·작업대·상점이 각자 키를 처리할 필요가 없다. 떠 있는 동안 아래 상태는 `Tick`을 받지 않으므로 전투를 멈추는 코드도 따로 없다. 총 정보는 런을 읽기만 한다.
- **문구는 App에서 만든다.** 도메인에는 화면 문구가 없다(부품 이름 같은 콘텐츠 데이터만 있다). 효과 설명은 `PartTextFormatter`가 효과 타입별 설명기를 등록받아 만든다. 새 효과는 `Register`로 설명기만 추가하면 된다.
- **규칙 숫자가 든 문구는 규칙에서 읽는다.** "과열이 풀리면 다음 3발", "4발마다 큰 탄"의 숫자는 `GunRules`에서 온다. `GameFlow`가 런 규칙을 `ScreenModelFactory`에 넘기고, 거기서 `PartTextFormatter`가 받는다. 규칙을 바꾸면 문구도 따라 바뀐다.
- **부품 조건은 총 카드가 풀어 쓴다(R-33).** 총 카드는 "멀티탭: 다른 전기 부품 2개 → 피해 +28%", "고무 패킹 꺼짐: 다른 부품 3개 (켜지려면 2개 이하)"처럼 지금 상태를 적고, 셀 때 자기 자신을 빼므로 카드에 "자기 포함" 같은 단서가 필요 없다. 강해지는 탄도 최대치와 평균을 같이 적고, 식은 총이라 안 붙으면 그 이유("식은 총이라 거의 안 붙음")를 쓴다. 미리보기는 특수 수치 맨 앞에 붙이면 꺼지는 부품을 "고무 패킹 꺼짐"으로, 붙이는 부품이 처음부터 꺼져 있으면 "고무 패킹 안 켜짐 (다른 부품 3개)"으로 적고, 기초 능력치 칸에는 떨어지는 공속("공속 14 → 10")이 보인다. 강해지는 탄이 이 총에서 안 붙으면 "(과열 안 돼서 0)"을 흐리게 붙인다.

### 4.1 효과음

```mermaid
classDiagram
    direction LR
    class ICombatView {
        <<interface>>
        +Bind(CombatWorld)
        +Unbind()
        +Present(IReadOnlyList~CombatEvent~)
    }
    class CombatViewGroup {
        +CombatViewGroup(params ICombatView[])
    }
    class CombatRenderer
    class CombatAudio {
        -PlayShot(CombatEvent)
        -PlayPickup()
        -PlayAt(Sfx, Vec2, float, float)
    }
    class ISoundEffects {
        <<interface>>
        +Play(SoundCue)
    }
    class SoundCue {
        <<enumeration>>
        Confirm
        Denied
        RewardOffered
        PartAttached
        PartBagged
        Rerolled
        ScrapGained
        Reinforced
        Bought
        StageCleared
        Victory
        Defeat
    }
    class SilentSoundEffects
    class FlowSounds
    class GameStateBase {
        <<abstract>>
        #ISoundEffects Sounds
        #PlayResult(RunActionResult, SoundCue)
    }
    class ISoundSwitch {
        <<interface>>
        +bool Muted
        +ToggleMute()
    }
    class SfxPlayer {
        +Play(Sfx, float, float, float)
    }
    class SoundBank {
        +SfxSettings this[Sfx]
    }
    class SfxSettings {
        +AudioClip Clip
        +float Volume
        +float MinInterval
        +int MaxVoices
    }
    class SoundSynth {
        +Tone(Wave, ...) SoundSynth
        +Noise(...) SoundSynth
        +Render() float[]
    }
    class SoftClipper
    class ImGuiScreenHost

    ICombatView <|.. CombatViewGroup
    ICombatView <|.. CombatRenderer
    ICombatView <|.. CombatAudio
    CombatViewGroup o-- "2" ICombatView
    ISoundEffects <|.. SilentSoundEffects
    ISoundEffects <|.. FlowSounds
    GameStateBase --> ISoundEffects : 신호를 보낸다
    ISoundEffects ..> SoundCue
    ISoundSwitch <|.. SfxPlayer
    CombatAudio --> SfxPlayer
    FlowSounds --> SfxPlayer
    SfxPlayer --> SoundBank
    SoundBank *-- SfxSettings
    SoundBank ..> SoundSynth : 시작할 때 만든다
    SfxPlayer ..> SoftClipper : 듣는 쪽에 붙인다
    ImGuiScreenHost --> ISoundSwitch : M 키
```

- **소리는 두 길로 온다.** 전투 소리는 그림처럼 전투 이벤트만 보고 낸다. `CombatAudio`는 또 하나의 `ICombatView`이고, `CombatViewGroup`(Composite)이 렌더러와 함께 같은 이벤트를 받게 한다. 그래서 `CombatState`는 소리가 있는지 모른다. 화면 흐름 소리는 상태 객체가 낸다. 붙이기가 됐는지, 고철이 모자라 거절됐는지는 `RunSession`의 결과를 받은 상태 객체만 알기 때문이다. 상태는 `PlayResult(결과, 성공 신호)`로 성공이면 그 행동의 신호를, 실패면 `Denied`를 보낸다. 신호는 소리 이름이 아니라 뜻(`SoundCue`)이라서, 어떤 소리를 낼지는 `FlowSounds`가 정한다. 흐름 테스트는 가짜 효과음으로 어떤 신호가 어떤 순서로 났는지 확인한다.
- **소리가 없어도 돈다(Null Object).** `GameViews`의 효과음 자리는 비워 두면 `SilentSoundEffects`가 들어간다. 기존 테스트와 다른 뷰는 그대로다.
- **쏨은 전투가 남긴다.** 총소리를 내려면 "총이 쐈다"를 알아야 한다. `CombatWorld`는 한 번 쏠 때마다(여러 발이어도 한 번) `GunFired` 이벤트를 남기고, 값에 그 한 번의 피해 합을 담는다. `CombatAudio`는 그 값으로 가벼움(12 미만)·보통·묵직(45 이상) 총소리를 고른다. 전투는 소리를 모르고 사실만 남긴다.
- **소리는 코드로 만든다(SpriteFactory와 같은 방식).** `SoundSynth`는 파형(사인·사각·삼각·톱니·잡음) 목소리를 겹쳐 표본을 만드는 순수 계산이다. 음높이는 처음에서 끝까지 지수로 미끄러지고, 크기는 짧게 올랐다가 거듭제곱 곡선으로 줄어든다. 테이프 찢는 소리는 거친 잡음을 무작위로 끊어 내고(grain), 전기는 음높이를 무작위로 흔든다(jitter). 잡음도 정해진 씨앗을 써서 늘 같은 소리가 난다. `SoundBank`가 레시피와 크기·빈도를 한곳에 두고 시작할 때 AudioClip 28개를 만든다. 나중에 진짜 소리 파일로 바꿀 때도 `SoundBank`만 바뀐다.
- **크기는 귀 기준으로 맞췄다.** 소리마다 사람 귀에 들리는 크기(A 가중)를 재서, 자주 나는 총·맞음·줍기는 작게(−30dB 안팎), 다침과 화면 흐름 소리는 크게(−18~−23dB) 맞췄다. 전투가 가장 바쁠 때(초당 총 18번·맞음 30번·줍기 10번 등)를 같은 계산의 파이썬 판으로 흉내 내 섞어 보면 출력 최댓값이 0.86이었다. 그래도 넘칠 때를 대비해 AudioListener에 `SoftClipper`를 붙여 0.7 위를 둥글게 누른다.
- **같은 소리가 몰리면 거른다.** `SfxPlayer`는 소리마다 최소 간격(예: 맞음 0.035초)과 동시 개수(예: 3)를 지킨다. 간격 안에 다시 오면 버리고, 개수가 차면 그 소리 중 가장 오래된 것을 끊는다. 산탄 한 방에 적 여섯이 맞아도 맞는 소리는 한 번이다. 음높이를 조금씩 흔들어(±4~5%) 같은 소리가 반복돼도 덜 기계적으로 들리게 했다.
- **전투 소리는 플레이어 기준이다.** 왼쪽에서 난 일은 왼쪽에서 들리고(최대 60%), 6유닛보다 멀면 조금씩 작아진다. 총마다 음높이를 다르게(1, 1.06, 0.94) 해서 세 자루가 구별된다. 잡동사니를 0.6초 안에 연달아 주우면 장음계로 한 칸씩 올라간다.
- **음소거는 화면 쪽 상태다.** 게임 규칙과 상관없으므로 App을 거치지 않는다. IMGUI 호스트가 M 키를 받아 `ISoundSwitch.ToggleMute`를 부르고, 오른쪽 위 띠에 "음소거 중 · M으로 켜기"를 보인다. 켤 때는 확인음을 낸다. 껐는지는 PlayerPrefs에 남는다.
- **소리가 안 나면 까닭을 보인다.** 첫 플레이에서 "소리가 안 들린다"는 보고가 왔는데, 원인이 코드인지 Unity 설정인지 밖에서는 알 수 없었다. 그래서 `SfxPlayer.Problem`이 알아낼 수 있는 원인을 차례로 본다: AudioListener가 없거나 꺼짐, 에디터 음소거(`EditorUtility.audioMasterMute`, Game 창의 스피커 단추), Project Settings의 Disable Unity Audio(에디터에서 설정 파일을 읽는다), `AudioListener.pause`·볼륨 0, 출력 장치 없음(`AudioSettings.outputSampleRate`가 0), Play를 불렀는데 재생되지 않음(막 Play한 목소리의 `isPlaying`이 3번 연속 거짓). 까닭이 있으면 IMGUI 호스트가 어느 화면에서든 오른쪽 위 띠에 띄우고, `SfxPlayer`가 까닭이 바뀔 때마다 콘솔에 한 번 남긴다. 시작할 때와 첫 효과음 때도 상태를 한 줄씩 남긴다. 운영체제 볼륨 믹서나 출력 장치 선택처럼 Unity 밖의 원인은 알 수 없다.

### 4.2 그림(R-37)

```mermaid
classDiagram
    direction LR
    class ArtLibrary {
        +Get(string id) Sprite
        +GetLook(string id, int key) Sprite
        +GetTile(string id, float unitsPerTile) Sprite
        +ShadowOf(Sprite) ArtShadow
        +PartIconOf(string partId) Texture2D
    }
    class ArtShadow {
        +Sprite Sprite
        +Vector2 Offset
        +Measure(Texture2D)$ ArtShadow
    }
    class GunSkins {
        +Vector2 GripPivot$
        +Get(string colorHex) Sprite
        +TryGetPixels(string colorHex, Color32[]) bool
    }
    class GunCostumes {
        +Get(Gun) Sprite
        +FlashOf(Gun) Sprite
        +ColorOf(PartDefinition)$ Color
    }
    class GunLook {
        +ShapeOf(parts, extra)$ BulletShape
        +TrailsOf(parts)$ BulletTrail
        +TryLumpTag(PartDefinition, PartTag)$ bool
        +LumpSizeOf(float weight)$ LumpSize
    }
    class SpriteFactory {
        +Sprite Circle
        +Sprite Ring
        +Sprite Square
        +Sprite Floor
        +Disc(int diameter) Sprite
        +Bullet(BulletShape, int size) Sprite
    }
    class CombatRenderer
    class GameBootstrapper

    CombatRenderer --> ArtLibrary : id로 그림을 묻는다
    CombatRenderer --> SpriteFactory : 그림이 없으면 도형
    GameBootstrapper ..> ArtLibrary : 만들어 렌더러에 건넨다
    ArtLibrary *-- ArtShadow : 그림마다 한 번 재서 만든다
    CombatRenderer --> ArtShadow : 발밑에 깐다
    CombatRenderer --> GunCostumes : 부품을 두른 총 그림(R-69)
    GunCostumes --> GunSkins : 총 색 픽셀 위에 그린다
    GunCostumes ..> GunLook : 덩이 태그·크기
    CombatRenderer ..> GunLook : 탄 모양·꼬리(R-69)
    SpriteFactory ..> GunLook : 방향·제 색
```

- **그림은 id로 찾는다.** `ArtLibrary`는 시작할 때 `Resources/Art/`의 PNG를 모두 읽는다. 이름이 곧 id다: `player`, `gun`, `floor`, 적은 `EnemyDefinition.Id`(`mini_cleaner`, `robot_vacuum` …). 모습이 여럿인 것은 `<id>-<번호>`로 두고(잡동사니 `junk-1`~`junk-9`), `GetLook(id, key)`가 key로 하나를 고른다. 같은 key면 늘 같은 그림이다. 그래서 id에는 `-`를 쓰지 않는다. 개체 그림은 한 변이 1유닛인 스프라이트로 만들어 도형과 같은 자리·크기 계산을 쓴다. 콘텐츠에 그림 경로를 넣지 않았다. Content는 순수 C#이고, 그림을 바꿔도 규칙 쪽은 몰라도 된다.
- **없으면 도형으로 돌아간다.** `Get`이 null이면 렌더러는 전처럼 원·네모에 콘텐츠 색을 칠한다. 그래서 그림을 한 장씩 늘려 가도 게임이 깨지지 않는다. 탄·적 탄·효과 고리·벽은 아직 도형이다. 거꾸로 파일 이름이 id와 어긋나도 그 개체만 조용히 도형이 되어 눈치채기 어려워서, `ArtAssetTests`가 지금 있는 적 8종과 `player`·`gun`·`floor`마다 파일이 있는지, 잡동사니 모습이 둘 이상인지 본다. 들이는 설정이 틀려도 그림은 뭉개진 채로 나올 뿐이라, 같은 테스트가 Unity가 실제로 들인 설정(아래 `.meta`)도 본다. 부품 카드 아이콘도 부품마다 있는지 본다. 테스트 가운데 이 넷만 `Resources`·`AssetDatabase`를 쓴다.
- **판정은 그대로, 그림은 제 픽셀 크기로.** ~~그림은 가장자리가 비어 있고 원만큼 꽉 차지 않아서 몸 지름 × 1.25로 그린다(`ArtScale`). 잡동사니는 그림일 때만 0.6으로, 총은 0.65로 그린다~~ → 그림마다 1유닛에 16~32px로 도트 크기가 달라서(플레이테스트 6차) 없앴다. 이제 모든 그림을 늘이지 않고 긴 변 픽셀 수 / 32 유닛으로 그린다(`ArtSize`, 아래 "도트 규칙"). 그림은 투명 여백을 잘라 넣으므로 칠해진 크기가 대개 판정 지름과 비슷하다(뽑는 크기 = 몸 지름 × 1.25 × 32px). 그림이 없을 때만 판정 원 크기의 도형이다. 잡동사니 모습은 주울 것마다 고른다. 주울 것은 끌려오며 움직이고 풀에서 다시 쓰여서, 위치가 아니라 객체마다 고정인 해시(`RuntimeHelpers.GetHashCode`)를 key로 쓴다. 그래서 렌더러가 개체마다 화면 상태를 들고 있지 않아도 된다. 상태 색(예고의 붉은빛, 느려짐의 푸른빛, 화상)은 흰색 위에 곱해서 얹는다. ~~곱하는 색으로는 그림을 하얗게 만들 수 없어서, 맞은 순간은 하얘지는 대신 10% 부푼다~~ → 그림과 같은 모양의 흰 실루엣(`ArtLibrary.FlashOf`)으로 바꿔 그린다(R-40). 그림은 모두 오른쪽이나 앞을 보게 뽑았다. ~~총은 몸에서 0.55유닛에 붙고 그림이 0.65유닛이라 몸을 덮어서, 주인공 뒤에 그린다~~ → 아래 "총 그림"으로 바꿨다. 주인공은 바라보는 쪽이 왼쪽이면, 적은 주인공이 왼쪽에 있으면 좌우를 뒤집는다. 적에게는 움직이는 방향이 따로 없어서 주인공 쪽을 보게 했다. 돌진도 주인공을 겨눠서 하므로 대개 맞고, 돌진 중에 주인공이 반대편으로 넘어가면 잠깐 뒷걸음질처럼 보인다.
- **발밑 그림자는 그림을 재서 만든다.** 옆이나 비스듬히 본 그림을 위에서 본 바닥에 그리면 떠 보여서 주인공·적·잡동사니 발밑에 납작한 그림자를 깐다. 크기를 판정 반지름이 아니라 **그림에서 실제로 칠해진 크기**로 정한다: `ArtShadow.Measure`가 불투명 픽셀(알파 ≥ 128)의 테두리 상자와 아래쪽 35%의 너비를 재고, 너비 = max(아래쪽 너비, 몸 너비 × 0.6), 높이 = 너비 × 0.4(최소 2px)인 딱딱한 픽셀 타원을 그 그림과 같은 해상도·같은 PPU로 만든다. 그래서 그림과 같은 배율로 그리면 도트 격자가 맞는다. 타원은 아래쪽 부분의 가로 가운데, 그림의 맨 아래 줄(발밑)에 가운데가 오고, 그림의 여백은 저절로 빠진다. 재기는 `ArtLibrary`가 그림을 불러올 때 그림마다 한 번만 한다. 픽셀을 읽어야 해서 그림 `.meta`의 Read/Write를 켰다(`isReadable: 1`, `tools/art/generate.py`의 템플릿도 같다). 읽을 수 없으면 그 그림만 판정 원 아래에 납작한 원을 깐다(도형도 같다). 그림자는 바닥 위·잡동사니 아래(정렬 −10)에 반투명 검정(0.3, 잡동사니 0.18)으로 그리고, 좌우를 뒤집으면 자리도 뒤집는다. 드론은 위에서 본 그림이라 그림자를 그림 크기 × 0.35만큼 아래로 내리고 옅게(0.2) 해서 떠 보이게 한다(`FlyingIds`). 탄·총에는 그림자가 없다. 탄은 많아서 지저분하고, 총은 몸 옆에 떠 있다. 주인공이 맞아서 깜빡이는 동안에도 그림자는 남아 어디 있는지 보인다.
- **총 그림(플레이테스트 6차).** 예전에는 총 그림(16px)을 0.65유닛에 그리고 부품 하나마다 8% 키워서 총의 도트가 생쥐 도트의 두 배 가까이 됐고, 세 자루가 몸을 덮어 노랑·파랑·빨강 얼룩 하나로 뭉쳤고, 그림 전체에 총 색을 곱해 명암과 테이프가 뭉개졌다. 지금은 (1) **주인공과 같은 도트 크기**로 그린다: ~~주인공 그림의 1유닛당 픽셀로 총 그림 폭을 나눈 크기다~~ → 모든 그림과 같은 1유닛 = 32px로 그린다(R-40). 부품 수로 커지지 않는다. (2) **손잡이를 축으로 겨눈 쪽으로 돌린다**: `GunMount.Aim`(마지막에 쏜 방향, 쏘기 전에는 몸 바깥쪽)으로 돌리고, 왼쪽을 겨누면 위아래를 뒤집어 거꾸로 서지 않게 한다. 스프라이트 기준점이 손잡이(`GunSkins.GripPivot`)라 총열이 겨누는 쪽으로 뻗고, 탄이 나오는 자리(몸에서 0.55)가 손잡이 근처라 총열을 따라 나가는 것처럼 보인다. 도트 그림을 돌리면 계단이 조금 생기지만 받아들였다. (3) **앞뒤**: 몸 아래쪽에 달린 총은 주인공 앞(정렬 21), 위쪽 총은 뒤(19). (4) **테이프만 총 색**: `GunSkins`가 총 색마다 한 번, 회색 그림에서 테이프 픽셀(짙은 청록·초록)은 총 색으로 칠하고 몸통은 밝기를 지킨 채 총 색을 섞은 그림을 만든다(~~45%~~ → 빨간 총이 분홍으로 보여서 70%, 6차). 열·고장 색은 지금처럼 곱해서 얹는다. 그림을 읽을 수 없으면(그림 `.meta`의 Read/Write) 예전처럼 색을 곱한 도형 크기로 돌아간다.
- **부품 카드 아이콘(2026-12).** 부품마다 32px 그림 `part-<PartDefinition.Id>`를 둔다(68종 모두. 59종은 `rd_lite__simple`, 흰 바탕 물건 하나. 몸을 지키는 9종은 `tools/art/placeholders.py`가 그린 임시판). 카드 뷰모델이 부품 종류 id(`PartCardViewModel.PartId`)를 들고 가고, 화면이 `ArtLibrary.PartIconOf`로 찾는다. App은 그림을 모른다. 보상 카드(희귀도 띠 아래 제목·태그 왼쪽)와 고물상 카드는 2배(64px, UI 도트 2px와 같은 굵기), 작업대 가방(폭 230)과 총 정보의 부품 줄은 1배로 그린다. 가방 카드에서 2배면 제목이 들어갈 자리가 모자랐다. 아이콘 칸은 한 도트 외곽선 안에 카드보다 밝은 바탕(`PixelFrames.Slate`)을 깐다(`ImGuiDraw.PartIcon`). 검은 부품(자전거 짐받이·자동차 배터리·고무 손잡이)이 남색 카드에 묻혀서다. 제목·희귀도 줄은 칸 오른쪽으로 밀고, 효과 줄은 칸 아래부터 카드 폭을 다 쓴다. 무게 칸 폭은 글자 폭으로 잰다(예전 72px 고정이면 가방에서 "고무 타이어 조각"이 넘쳤다). 그림이 없으면 예전 배치 그대로다. UI 전용이라 그림자를 재지 않는다(`IsFlat`). 정수 배로 그리려고 모든 아이콘을 같은 32px 판으로 넣고, `ArtAssetTests.EveryPart_HasA32pxCardIcon`이 부품마다 파일과 크기를 본다.
- **색을 곱하는 그림.** 총 세 자루는 똑같은 고물총이라 색으로만 구별된다. 그래서 총 그림은 밝은 회색으로 뽑고 총 색(`GunDefinition.ColorHex`)을 곱한다. 바닥도 밝은 회색 타일(48px = 2유닛, `GetTile`)을 깔고 방 색(`FloorColorHex`)을 곱한다. 도형 바둑판과 같은 방식이라 방마다 바닥 색이 다른 것(R-29)이 그대로다.
- **화풍과 크기를 묶었다.** 모든 그림은(7차부터 주인공만 빼고. 흰 살결과 파스텔 분홍이 팔레트에 없다) ENDESGA 32 팔레트(`input_palette`)로 뽑아 같은 색만 쓴다. ~~크기는 1유닛 = 24px 안팎(한 변 ≈ 반지름 × 60px)으로 작게 뽑는다. 주인공만 32px다~~ → 6차부터 모든 그림을 1유닛 = 32px로 뽑는다(R-40). 주인공은 지름 1유닛에 32px다. 플레이테스트 4차에 22px가 픽셀이 적다고 해서 32px로 다시 뽑았고, 화면 한가운데에 늘 있는 하나라서 조금 더 촘촘해도 어색하지 않다. 6차에 "못생겼다, 망가 스타일로 귀엽게"라서 2등신 치비 생쥐로 바꿨다(`rd_pro__default`): 큰 머리와 하이라이트 든 큰 눈, 볼터치, 이마에 올린 고글, 주황 앞치마. 회청색 털이 어두운 바닥과 명도가 비슷해 묻혀서 크림색 털로 했다. 공구를 든 그림은 총과 겹치므로 손의 스패너를 지워(오른쪽 아래를 왼쪽에서 거울로 옮김) 넣었다. 시험판은 그림 한 장에 색이 34~67개 섞이고 잔 디테일이 많아 "AI 티"가 났는데, 팔레트와 작은 크기로 6~20색이 되면서 덩어리가 또렷해졌다. 7차에 "더 일본 덕후스럽게"라서 주인공을 카와이한 일본풍 메카닉 소녀(분홍 양갈래, 흰 살결, 큰 분홍 눈, 쥐귀, 프릴 원피스와 주황 앞치마. 크림금발 쥐귀 소녀 → 검은 양갈래 소녀를 거쳐 셋째판이다. 48px 캔버스로 뽑아 36px, 흰 살결 때문에 팔레트를 걸지 않았다)로 바꾸고, 적 넷(미니 청소봇·드론·경비 로봇·쇠공 로봇)을 반짝이는 큰 눈과 볼터치의 모에풍으로 다시 뽑았다. ~~손에 아무것도 안 든 후보를 골라 총과 겹치지 않게 했다~~ → 셋째판은 가장 귀여운 후보가 스패너를 들고 있어 그대로 두었다(총과 헷갈리는지는 Unity에서 본다). 주인공은 걸을 때 움직이는 그림(`playerwalk-1~8`, 1초 12장)을 돈다. `ArtLibrary.GetFrame(id, index)`가 `<id>-<번호>` 묶음을 번호 순서로 돌고, 묶음이 없으면 예전처럼 그림 한 장을 0~2도트 통통 튀긴다. 서 있을 때는 `playeridle-N`이 있으면 돌고(1초 6장) 없으면 그림 한 장이다. 걷기 장과 서 있는 그림을 같은 상자로 잘라 크기(37×37)와 발끝을 맞췄다.
- **도트 규칙과 손맛 연출(R-40, 플레이테스트 6차).** "최대한 좋게"를 받아 화면 인상을 크게 바꾸는 것부터 했다.
  - *한 가지 도트 크기.* `CombatRenderer.WorldPixelsPerUnit = 32`. 그림·그림자·바닥 얼룩은 늘이지 않고, 왼쪽 아래 모서리가 1/32 격자에 오도록 자리를 맞춘다(`Snap`). 카메라도 따라가는 자리(부드럽게)에 흔들림을 더한 뒤 격자에 맞춘다(`ApplyCamera`). 총은 돌려야 해서 자리만 격자에 맞춘다. 화면 배율은 정수가 아니어서(1237px 높이에 1도트 ≈ 2.15화면 픽셀) 도트 폭이 2·3픽셀로 섞이지만, 모든 것이 같은 격자라 떨리지 않는다. 낮은 해상도로 그린 뒤 늘이는 방식(렌더 텍스처)은 IMGUI와 카메라 설정을 건드려야 해서 미뤘다.
  - *적을 같은 화풍으로 다시 뽑았다.* 주인공을 망가풍 치비로 바꾸면서 적 5종·보스 셋도 `rd_pro__default` "cute … in anime manga style"로 다시 뽑아 32px 밀도로 넣었다(크기는 `tools/art/recipes.py`). 경비견은 104px로 뽑으면 작게 그려서 "filling the whole frame"을 넣었고, 흰 판·흰 바탕은 `remove_white`로 지웠다. 보스 그림의 떨어진 점(6픽셀 미만 덩어리)은 지웠다.
  - *도트 도형.* `SpriteFactory`의 원·고리를 32px 점 필터 딱딱한 가장자리로 바꿨다. 탄은 지름 도트 수마다 한 번 만드는 `Disc`(1도트 어두운 외곽선 안이 흰색 → 총 색을 곱하면 외곽선이 남는다)이고 뒤에 작고 옅은 꼬리를 하나 단다. ~~적 탄은 연보라 `Disc`다~~ → 빨간 `Disc`(ENDESGA #e43b44) 가운데에 외곽선 없는 거의 흰 속(`Dot`, 지름 × 0.55)을 얹고, 뒤에 진한 붉은 빛 번짐(`Glow`, 알파 (1 − r)^1.8, 지름 × 3.6, 알파 0.7~0.85, 탄마다 다른 박자로 초당 1.6번 일렁이며 크기도 ±5%)을 깐다(사용자 제안: "빨간색에 blooming 약간 퍼져있는 느낌". 미리보기 시안 9개 가운데 "진한 블룸"을 골랐다. 넓고 옅은 번짐은 탄이 몰리면 붉은 안개로 합쳐져 탄이 안 읽혔다). 위험은 빨강으로 읽히고, 빨간 총의 탄과는 꼬리 대신 번짐·달아오른 속으로 갈린다. 셰이더 블룸(URP 후처리)은 화면 전체를 번지게 해서 쓰지 않았다. 그리는 순서: 번짐 31, 탄 32, 속 33. 불길은 외곽선 없는 도트 원이다. 효과 고리는 지름을 도트 단위로 끊는다.
  - *번쩍임.* ~~맞은 적은 `HitFlashTimer` 동안 흰 실루엣~~ → 세계의 `HitFlashTimer`는 피해를 받을 때마다 0.08초로 다시 차는데, 화상은 매 스텝 피해를 줘서 불타는 동안 줄곧 켜져 있었고, 화염 방사·연사로 계속 맞는 적도 마찬가지였다. 그래서 하얀 덩어리로 보였다(6차). 이제 화상 피해(`TickBurn`)는 번쩍임을 켜지 않고(R-08: 화상은 다른 적중 효과를 일으키지 않는다), 렌더러는 번쩍임이 켜지면 0.06초만 흰 실루엣으로 그린 뒤 0.2초가 지나야 다시 켠다(`IsFlashing`). 적마다 박자는 적이 사라지면 저절로 비워지는 `ConditionalWeakTable`에 둔다(렌더러가 개체마다 드는 유일한 상태).
  - *불타는 적.* ~~색을 주황 쪽으로 곱한다~~ → 그림이 통째로 어두운 주황이 되어 디테일이 묻혔다. 사용자 제안("알파 낮춰서 은은하게")대로 그림 위에 반투명하게 얹는데, 반투명 주황을 그냥 얹으면 파란 적이 탁한 갈색이 된다(미리보기로 비교). 그래서 칠해진 픽셀마다 주황빛(R +128, G +64, B +15)을 더한 그림(`ArtLibrary.HeatOf`, 그림마다 한 번 만든다)을 알파 0.25~0.6으로 얹는다. 결과는 "원래 그림 + 주황빛 × 알파"라 셰이더 없이 더하기 섞기처럼 밝게 달아오른다. 알파는 적마다 다른 자리의 펄린 잡음으로 일렁인다. 몸 너비 안에서 불씨(1도트, 주황~노랑)가 큰 적일수록 많이(초당 7 × 크기) 위로 떠오르다 사라진다(느려짐 0.6). 번쩍이는 동안에는 불빛을 얹지 않는다. 그리는 순서: 적 10, 불빛 11, 엘리트 고리 12, 막대 13. 도형으로 그리는 적은 예전처럼 색을 곱한다. 주인공은 맞은 뒤 0.07초 흰 실루엣, 남은 시간은 붉게 곱한다. 예고 중인 적은 그림을 키우는 대신 1도트씩 좌우로 떤다.
  - *움직임.* 주인공은 프레임 사이 속도가 0.6 이상이면 걸음 단계를 돌려 |sin|×2를 도트로 반올림한 만큼(0~2도트) 위로 그린다. 적은 객체 해시로 정한 박자로 1도트(보스 2도트) 들썩이고, 나는 적은 ±1.5도트 오르내린다. 그림자는 땅에 그대로라 뛰는 것처럼 보인다.
  - *파편·불똥.* 렌더러 안의 작은 파티클 목록(최대 480, 넘치면 오래된 것부터 버린다). `GunFired` → 총구(손잡이에서 11도트)에 3도트 불꽃과 불똥 둘(불길 총은 없음), `Hit` → 총 색 불똥 셋, `CriticalHit` → 노란 2도트 불똥 여섯, `EnemyKilled` → 쇠붙이 파편(z 높이와 중력으로 튀어 오르고 바닥에서 한 번 튐, 잡동사니 값 20 이상이면 보스로 보고 36개), `Explosion` → 주황 불똥, `JunkCollected` → 금빛 반짝임. 값이 큰 잡동사니는 이따금 반짝인다(그림을 1.6배로 키우던 것을 대신한다).
  - *피해 숫자(`DamageNumbers`).* 세계는 이미 `Hit`(값 = 들어간 피해) 뒤에 같은 자리로 `ShieldBlocked`·`CriticalHit`를 남기므로, 렌더러가 `Hit`을 받으면 바로 뒤의 같은 자리 이벤트를 훑어 종류(보통·치명·막힘)를 정한다(`HitNumberKind`). `PlayerHurt`는 주인공 자리에 빨간 숫자다. 도메인은 바꾸지 않았다. 글자는 IMGUI 글꼴 대신 코드로 그린 5×7 도트 글리프(0~9와 "!", 1도트 외곽선, 속은 흰색이라 색을 곱하면 속만 물든다)를 1유닛 = 32px로 늘이지 않고 쓰며, 왼쪽 아래를 도트 격자에 맞춘다. 글리프는 외곽선 한 줄씩 겹쳐 붙인다. 맞은 자리 0.35 위에서 좌우로 ±0.18 흩어져 시작해 0.75초 동안 0.5유닛을 감속하며 오르고 마지막 0.25초에 옅어진다. 0.12초 안에 0.6유닛 안의 같은 종류는 새로 띄우지 않고 더한다. 최대 72개, 넘치면 오래된 것부터 버린다. 화면 글꼴(Galmuri)을 월드 위에 쓰지 않은 까닭: IMGUI는 카메라 격자와 따로 놀아 움직일 때 숫자 도트가 그림과 어긋나고, 12px 글꼴은 화면 배율에 따라 도트 크기가 그림과 달라진다. ~~폭발·연쇄·화상은 이벤트를 남기지 않아 숫자가 없다~~ → 화상은 세계가 0.5초씩 묶어 `BurnDamage`로 알리고(R-65), 렌더러는 그것을 `DamageNumberKind.Burn`으로 띄운다: 주황(1, 0.55, 0.15) 숫자 앞에 5×7 불꽃 글리프, 맞은 자리 0.15 위·오른쪽 0.3~0.48에서 시작해 탄 숫자의 반만 떠오른다. 이미 묶여 오므로 합치지 않는다(나란히 타는 적의 숫자가 하나로 뭉치지 않게). 묶기를 렌더러가 아닌 세계에서 하는 까닭: 렌더러는 개체마다 상태를 들지 않고(번쩍임 박자만 예외), 세계에서 하면 "알린 합 = 실제 화상 피해"를 테스트로 지킬 수 있다. 폭발·연쇄(`IHitContext.DealTriggerDamage`)는 아직 이벤트가 없어 숫자가 없다.
  - *흔들림.* 주인공이 맞으면 0.18, 보스를 잡으면 0.35, 반경 1 넘는 폭발은 0.08유닛만큼 0.22초 동안 흔들고 점점 줄인다. 더 센 흔들림이 진행 중이면 약한 것은 무시한다.
  - *방 분위기.* 바닥 64px 타일(2유닛, 방 색을 곱한다). ~~바닥 장식(`decal-1` 기름 얼룩, `decal-2` 흩어진 나사)을 넓이 × 0.07개, 그림 제 색으로 흩뿌린다~~ → Unity에서 보니 큰 방에 백 개 넘게 깔려 얼룩은 적처럼, 나사는 잡동사니처럼 보여 지저분했다(6차, 사용자 지적). 나사(`decal-2`)는 지웠고, 얼룩은 색과 외곽선을 버린 모양만(`FlashOf` 실루엣) 검게 알파 0.08~0.11로, 넓이 × 0.01개만 깐다. 90° 단위로 돌리고 뒤집어 반복이 덜 보이게 한다. 사용자 스크린숏 바닥에 알파 0.08~0.16을 얹어 비교해 0.1로 정했다. 원칙: 바닥은 낮은 대비로 두고, 적·탄·주울 것만 눈에 띄게 한다. 방 크기·색으로 정한 시드라 같은 방은 늘 같은 자리다. 벽은 벽돌 타일(`wall`)을 이어 깔고 방 색을 35% 어둡게 곱한다. 위쪽 벽 아래 바닥에 12도트 반투명 그림자 띠를 깐다. 화면 가장자리는 부드러운 비네트(알파 0.42, 가운데 45%까지 투명)로 어둡게 한다. 비네트와 적 탄의 빛 번짐만 빛이라서 부드러운 그러데이션이다.
  - 그리는 순서: 바닥 −100, 장식 −98, 벽 그림자 −97, 벽 −96, 테두리 −95, 그림자 −10, … 주인공 20, 부품 붙인 순간 총 번쩍임 22(R-69), 탄 30·31, 고리 40, 선 41, 파편 42, 탄 속 심지 34(R-69), 피해 숫자 45, 비네트 90.
- **붙인 부품이 보인다(R-69).** "총이 강화되는 게 눈에 전혀 안 띈다"를 받아 아이작처럼 총(캐릭터 겉모습)과 탄(눈물)을 같이 바꿨다. 규칙(어떤 모양·꼬리·덩이인지)은 순수 C#인 `App.Models.GunLook`이 정하고 테스트한다. 렌더러는 그리기만 한다.
  - *총 겉모습(`GunCostumes`).* `GunSkins.TryGetPixels`로 받은 총 색 픽셀을 둘레 여백 10도트 캔버스(36×36) 가운데에 놓고, 부품마다 총열에 1도트 테이프(외곽선은 남긴다)와 덩이를 그려 한 장으로 굽는다. 기준점은 손잡이를 여백만큼 옮긴 자리라 총 자리는 그대로다. 덩이 자리 열 곳은 gun.png에 맞춰 손으로 정했고(위 6·아래 2·개머리 2, 뒤 넷은 덩이 위에 쌓는다), 열 개가 넘으면 같은 자리를 더 높이 쓴다. 생김새는 첫 태그로 정한 네 가지(막대·공·꼬챙이·상자)와 작은 표시(심지·불꽃·단자·불씨·반짝임·자석 끝), 크기는 무게 세 단계(4·5·6도트)다. 같은 색·같은 부품 id 순서면 같은 그림이라 열쇠 문자열로 한 번만 굽고, 총마다 마지막으로 본 `Version`을 `ConditionalWeakTable`에 둬서 매 프레임 열쇠를 만들지 않는다. 처음 2도트 테이프는 부품 다섯 개면 총열이 거의 다 회색이 되어 총 색이 안 보여서 1도트로 줄였다.
  - *탄 모양(`SpriteFactory.Bullet`).* 모양마다 안쪽 판정 함수를 두고, 안쪽 가장자리를 외곽선으로 바꾼 뒤 그늘·밝은 점을 찍는다. 총 색을 곱하는 모양은 몸통이 흰색·그늘이 회색이고, 제 색 모양(팝콘·너트·완두콩)은 색을 구워 둔다. 모양이 바뀐 탄은 판정 지름의 1.3배 도트로 만든다(8도트 그대로는 모양이 안 읽혔다). 1유닛 = 32px로 만들어 늘이지 않고, 바늘·화살촉·예광탄·불씨만 날아가는 쪽으로 돌린다. 꼬리 탄(작은 원)은 늘 총 색이다.
  - *꼬리(`CombatRenderer.SpawnTrails`).* 탄 하나당 초당 개수를 확률로 뿌리고 한 프레임에 48개까지만 만든다(연사·산탄). 폭발은 입자 대신 탄 속 붉은 점을 깜빡인다. 튕김 성장(R-51)은 `Projectile.Ricochets`(그동안 화면이 안 쓰던 값)로 크기 +15%씩 네 번까지.
  - *붙이는 순간.* 총마다 마지막으로 본 `Gun.Version`과 부품 수를 기억해서, 바뀌면 그 총 자리에 번쩍임을 건다. 시간은 `CombatWorld.Elapsed`로 재서 보상 화면처럼 전투가 멈춘 동안은 하얗게 기다리고, 시간이 흐르면 부품 색 불똥·고리를 한 번 튀기고 0.6초 동안 깜빡이며 옅어진다. 흰 실루엣은 `GunCostumes`가 겉모습과 같이 굽는다(`ArtLibrary.FlashOf`는 읽을 수 있는 텍스처가 필요한데 구운 텍스처는 읽기를 끈다).
  - *총구 섬광.* `GunFired`의 값(한 번에 나간 피해)을 18로 나눈 것의 제곱근만큼 가운데 점(2~7도트)과 불똥(1~6개)을 키운다.
  - 하지 않은 것: 레시피 조합(규칙 5와 부딪힌다), 덩이 대신 부품 그림(카드 아이콘은 32px라 줄여야 하고 도트 규칙과 부딪힌다. 작은 그림을 따로 뽑을지는 보고 정한다), 붙인 부품 이름 띄우기(카드에서 이미 봤다).
- ~~**비교용 스위치(임시).** G로 도형 → PixelLab → Retro Diffusion 묶음을 바꾼다~~ → Retro Diffusion으로 정해서 없앴다. `IArtSwitch`, 묶음 폴더, PlayerPrefs도 같이 없앴다.
- **그림 만들기는 Unity 밖에서.** `tools/art/recipes.py`에 id·크기·대상 설명·스타일과 팔레트를 두고, `tools/art/generate.py`가 값을 `check_cost`로 먼저 보여 준 뒤 `--yes`일 때만 후보를 뽑아 `tools/art/out/`에 쌓는다. 몸이 잘린 후보는 `--outpaint id=번호 --expand right=24`로 잘린 쪽을 넓혀 새 후보로 만든다. `--pick id=번호`로 고른 후보만 다듬어(반투명 끊기, 투명 바깥 잘라 정사각형, 타일은 그대로) 점 필터·압축 없음·밉맵 없음·2의 거듭제곱으로 안 맞추는(`nPOTScale: 0`) `.meta`와 함께 넣는다. 픽셀은 늘이거나 줄이지 않는다(시트 물건만 예외, 아래). `.meta`가 깨지면(4차에 두 번 머지 충돌 표시가 남았다) Unity는 말없이 기본 설정으로 들여서 22px 주인공이 16px로 줄고 뭉개진다. `.meta`는 Unity(6000.5)가 다시 쓰는 모양 그대로 쓴다. 모양이 다르면 Unity가 열면서 고쳐 쓰고, 그 사이 도구가 같은 파일을 고치면 머지 충돌이 난다. 깨진 `.meta`는 `--metas`로 다시 쓴다(guid는 지킨다).
- **같은 모습 지키기와 시트.** 주인공을 다시 뽑을 때는 지금 그림을 `--reference`로 줘서(작은 그림은 점 그대로 128px 이상으로 키워 보낸다) 같은 생쥐를 그리게 했다. 잡동사니는 `rd_pro__inventory_items` 시트 한 장(256×256)에 물건 여러 개를 그리게 하고, `--cut`으로 덩어리마다 잘라 본 뒤 `--pick junk=4-1,4-2,…`로 골라 넣는다. 넣을 때 `junk-1`부터 번호를 새로 붙이고 예전 `junk.png`·`junk-*.png`는 지운다. 물건이 26~36px로 나와서 시트 물건만은 16px 칸에 맞게 줄인다(면적 평균 → 팔레트 색 → 안쪽 외곽선). 칸마다 가장 많은 색을 고르는 정수 배 줄이기도 해 봤는데 1px 외곽선과 용수철 같은 가는 선을 잃었다.

### 4.3 화면 모양: 픽셀 글꼴·도트 판·HUD(플레이테스트 6차)

"UI가 너무 못생겼다": 부드러운 OS 글꼴이 픽셀아트 위에서 붕 뜨고, 판이 IMGUI 기본 반투명 사각형이라 전장이 비쳐 아래쪽 총 칸 글자가 적과 폭발 고리에 덮여 보였고, 막대에 이름이 없거나(초록 막대) 가득 찬 체력이 빨개서 위험해 보였다.

- **픽셀 글꼴(`PixelFonts`).** Galmuri11 Bold(제목·이름·버튼)와 보통(본문)을 `Resources/Fonts/`에 넣고(SIL OFL 1.1, 라이선스 파일을 옆에 둔다) 12px와 24px(정수 배)만 쓴다. 다른 크기는 도트가 일그러진다. 처음에는 작가가 모든 글리프를 직접 만든 Bold와 Condensed만 골라 본문에 Condensed를 썼는데, 좌우가 좁아 보여서 보통으로 바꿨다(2026-12-02). 보통의 한글 2,355자는 작가가 직접 만든 글리프가 아니라고 Galmuri README가 밝히고 있다(닌텐도 DS 글꼴에서 영감, 작가는 권리 침해는 아니라고 적음). 이 점을 알고 사용자가 골랐다. 가져오기는 Hinted Raster(`fontRenderingMode: 2`)라 글자 텍스처가 흑백 도트다. UI는 1280×720 기준으로 그려 화면 배율만큼 늘이므로(1920×1080은 1.5배), 1배 이상이면 글자 텍스처를 점 필터로 늘여 또렷하게 하고, 1배보다 작으면 점 필터가 획을 빠뜨려서 부드럽게 둔다. 글자 텍스처는 새 글자가 필요할 때마다 다시 만들어져서 `Font.textureRebuilt`에서 필터를 다시 건다. 글꼴 파일이 없으면 인스펙터의 `uiFont`로 돌아간다.
- **도트 테두리 판(`PixelFrames`).** 그림 파일 없이 8×8 도트(도트 하나 = 기준 2단위) 9-slice 텍스처를 코드로 만든다: 모서리 한 점을 비운 외곽선, 위·왼쪽은 밝고 아래·오른쪽은 어두운 테두리, 속. 색은 그림과 같은 ENDESGA 32 팔레트다. 판·카드는 남색, 버튼은 한 단 밝고(올리면 더 밝게, 누르면 테두리가 뒤집혀 들어간 것처럼), 고를 수 있는 판은 올리면 금색 테두리다. **판은 모두 불투명하다.** 막대(`ImGuiDraw.Bar`)도 외곽선 한 도트 안에 바탕·채움을 그리고 채움 윗줄을 밝게 하며 도트 단위로 끊는다. 열 게이지는 10칸으로 나눈다(`SegmentBar`).
- **HUD 배치(`HudScreen`).** 왼쪽 위: 방 이름, 체력(넉넉하면 초록 → 반 아래 노랑 → 4분의 1 아래 빨강, 글은 막대 안에), 고철·처치. 위 가운데: 목표(남은 시간이나 보스) 글과 목표 막대, 그 아래 잡동사니 게이지(글은 막대 안에). 보스 체력이나 엘리트 알림은 그 판 아래. 오른쪽 위: 단축키 안내(판 없이 그림자 글). 아래 가운데: 총마다 판 하나(이름, 오른쪽에 상태 표: 고장!·과열!은 깜빡이고 과적은 그대로, 10칸 열 게이지, 열 %와 강해지는 탄·고장 위험. ~~오른쪽에 흐린 DPS~~ → 뺐다, R-49). 전투 위에 바로 쓰는 글(`ImGuiDraw.ShadowLabel`)은 한 도트 그림자를 깐다.
- **막대 위 글은 테를 두른다(`ImGuiDraw.OutlineLabel`).** 밝은 초록 체력 막대·노랑 잡동사니 막대 위의 흰 글이 그림자 하나로는 묻혀서(6차) 네 방향으로 한 도트 검은 테를 두른다.
- 화면 코드는 스타일 이름(`Title`·`Header`·`Body`·`Button`·`Card`·`Tile` …)으로만 그리므로, 보상·작업대·고물상·총 정보·결과 화면도 같은 글꼴과 판으로 바뀐다. 카드 위 희귀도 띠는 테두리 안쪽으로 옮겼다.

## 5. 화면 상태 기계

```mermaid
stateDiagram-v2
    [*] --> Title : OpenTitle
    Title --> StagePreview : 시작(StartNewRun)
    StagePreview --> Combat : 출발(EnterNextStage)
    state Combat {
        [*] --> Fighting
        Fighting --> Reward : 보상 대기(Push)
        Reward --> Fighting : 확정(Pop)
    }
    Combat --> Workbench : 클리어
    Combat --> Result : 사망 / 보스 처치
    Workbench --> Shop : 고물상 들르기
    Shop --> Workbench : 나가기
    Workbench --> StagePreview : 다음 방
    Result --> StagePreview : 같은 난이도로 다시
    Result --> Title : 시작 화면으로
```

일시 정지(`PauseState`, UC-12)는 총 정보처럼 진행 중인 판의 어느 상태 위에든 얹힌다(`GameFlow.TogglePause`, 입력 원천의 Esc·P). 얹힌 동안 아래 상태가 `Tick`을 받지 않아 전투가 멈춘다. 여기서 판을 버리면(`StartNewRun`·`OpenTitle`) `ResultState`를 거치지 않으므로 기록에 들어가지 않는다.

시작 화면(`TitleState`, UC-11)은 런이 없는 유일한 상태다. 난이도를 고르면 `GameFlow.Difficulty`가 바뀌고(`IProgressStore.LastDifficultyId`에 남는다), 시작하면 그 난이도로 `RunSession`을 만든다. 결과 화면에 들어올 때 `ResultState`가 끝난 판을 그 난이도의 기록에 한 번 넣는다(총 정보를 열었다 닫는 것은 `Enter`를 다시 부르지 않으므로 두 번 세지 않는다).

~~방 고르기(`StageSelectState`)~~는 R-68에서 고르지 않는 **다음 방 보기**(`StagePreviewState`)로 바꿨다. 리스너는 `OnDepart` 하나뿐이고, `GameFlow.EnterNextStage`가 런이 정해 둔 방에 들어가(`RunSession.EnterNextStage`) 전투 상태로 바꾼다. 화면 모델(`StagePreviewViewModel`)에는 방 하나와 진행 줄·총 요약만 있고, 적은 많이 나오는 순서로만 싣는다(몫 % 없음). 처음에는 화면째 없앴다가 "다음 스테이지에 뭐 나오는지 UI는 유지"하자는 사용자 말에 되살렸다.

고물상(R-38)은 작업대에서만 들어가고, 나오면 작업대로 돌아온다. 위에 얹지 않고 상태를 바꾸는(`ChangeState`) 까닭은 작업대가 들고 있을 것이 없어서다. 작업대는 들어올 때마다 런에서 화면 모델을 새로 만들고, 진열대는 런이 들고 있다.

보상은 전투를 끝내지 않고 위에 얹힌다. 그래서 상태를 스택으로 관리한다(푸시다운 오토마타). 아래에 깔린 전투는 `Tick`을 받지 않으므로 자동으로 멈추고, 보상이 빠지면 `OnUncovered`에서 바뀐 빌드를 다시 받는다.

총 정보(UC-10, R-27)도 같은 방식으로 얹힌다. 다만 특정 상태에서만이 아니라 런이 진행 중인 **모든** 상태 위에 얹힌다.

```mermaid
stateDiagram-v2
    direction LR
    state "맨 위 상태(다음 방 보기·전투·보상·작업대·상점·결과)" as Top
    Top --> GunInfo : Tab / I (Push)
    GunInfo --> Top : Tab / I / 닫기 (Pop)
```

## 6. 주요 상호작용

### 6.1 UC-04 보상 고르기

```mermaid
sequenceDiagram
    actor P as 플레이어
    participant V as RewardScreen
    participant RS as RewardState
    participant R as RunSession
    participant O as RewardOffer
    participant G as Gun
    participant F as GameFlow
    participant CS as CombatState
    participant W as CombatWorld
    CS->>R: AddJunk(n)
    R-->>CS: PendingRewards > 0
    CS->>F: PushState(RewardState)
    F->>CS: OnCovered()
    F->>RS: Enter()
    RS->>R: CreateRewardOffer()
    R-->>RS: offer(후보 3개)
    Note over RS: 모델을 만들 때 후보×총마다 Gun.PreviewWith로<br/>"붙이면 어떻게 되나"를 계산해 담는다
    RS->>V: Show(모델, this)
    P->>V: 두 번째 카드 고르기
    Note over V: 고른 카드는 뷰의 상태. 도메인은 모른다.<br/>총 3칸에 그 카드의 미리보기가 보인다
    P->>V: "파란 고물총" 칸 누르기(또는 2 키)
    V->>RS: OnTakeToGun(1, 1) (다음 Update에서)
    RS->>R: TakeRewardToGun(offer, 1, 1)
    R->>O: Take(1)
    O-->>R: 부품(이제 IsResolved)
    R->>G: Attach(부품)
    Note over G: Version++, 빌드 무효화
    R-->>RS: Success, PendingRewards--
    RS->>F: PopState()
    F->>CS: OnUncovered()
    CS->>W: RefreshGunBuilds()
    Note over W: GunMount가 새 빌드를 받고 열기는 유지
```

### 6.2 탄 적중 → 폭발(R-08, R-09)

```mermaid
sequenceDiagram
    participant W as CombatWorld
    participant G as SpatialHashGrid
    participant T as ExplosionTrigger
    W->>G: Query(탄 위치, 탄 반경)
    G-->>W: 겹친 적
    W->>W: ApplyDamage(적, 탄 피해)
    W->>T: OnHit(HitInfo, this as IHitContext)
    T->>W: QueryTargets(적중 위치, 폭발 반경)
    W-->>T: 반경 안의 적들(ICombatTarget)
    loop 각 적
        T->>W: DealTriggerDamage(적, 탄 피해 × 비율)
        Note over W: 적중 효과를 다시 부르지 않음
    end
    T->>W: NotifyExplosion(위치, 반경)
    Note over W: CombatEvent(Explosion) 기록 → 화면이 연출
    W->>W: 튕김 남음? → 가까운 다음 적으로 방향 전환<br/>관통 남음? → 통과<br/>아니면 소멸
```

탄 하나가 같은 적을 두 번 맞히지 않도록 탄마다 최근에 맞힌 적 8마리를 기억한다(`Projectile`의 링 버퍼).

### 6.3 엘리트 등장(R-36)

```mermaid
sequenceDiagram
    participant CS as CombatState
    participant W as CombatWorld
    participant T as SpawnTable
    participant E as Enemy
    participant R as CombatRenderer
    Note over W: 만들 때 시각표를 정한다: 버틸 시간 × 35%, 70%<br/>(보스 방·적 없는 방은 빈 표)
    CS->>W: Step(1/60, 입력)
    W->>W: SpawnWave()
    loop 지난 엘리트 시각마다
        W->>T: Pick(random)
        T-->>W: 적 종류
        alt 보스 종류
            Note over W: 건너뛴다
        else 보통 적
            W->>W: SpawnEnemy(종류, 등장 자리)
            W->>E: MakeElite(체력 ×6, 크기 ×1.4, 몸통 피해 ×1.5, 잡동사니 ×6)
            W->>W: Events += EliteSpawned
        end
    end
    CS->>R: Present(Events)
    Note over R: 나온 자리에 금색 고리.<br/>그릴 때 IsElite인 적에 금색 테두리와 체력 막대
```

엘리트는 살아 있는 적 상한과 상관없이 나온다. 적이 꽉 찼다는 이유로 엘리트가 빠지면 엘리트가 주는 잡동사니(보상 게이지)도 같이 사라지기 때문이다. 행동은 원래 적의 것을 그대로 쓰므로 `IEnemyBehavior`는 엘리트를 모른다.

### 6.4 부품 발급과 효과 굴림(R-18, R-20)

```mermaid
sequenceDiagram
    participant R as RunSession
    participant G as OfferGenerator
    participant D as PartDefinition
    participant M as PartMinter
    participant P as PartInstance
    participant E as EffectRange
    participant L as IRollableEffect
    R->>G: Generate(request, minter, random)
    loop 풀의 부품 종류마다
        G->>D: Rarity.DropWeightAt(스테이지)
        Note over G: 가중치 = 희귀도 가중치(R-11, R-18). 방 편향은 없다(R-68)
    end
    G->>G: 서로 다른 종류 3개 뽑기
    loop 후보마다
        G->>M: Mint(종류, random)
        M->>P: new PartInstance(번호, 종류, random)
        loop 효과·부작용 줄마다
            P->>E: Roll(random)
            alt 범위 있음
                E->>L: Lerp(최대, t)
                L-->>E: 사잇값 효과
            else 고정
                Note over E: 난수를 쓰지 않고 그대로
            end
            E-->>P: 굴린 효과
        end
    end
    G-->>R: 후보 3개
```

## 7. 디자인 패턴

| 패턴 | 어디에 | 왜 |
|---|---|---|
| Strategy | `IPartEffect`, `IHitTrigger`, `IWeightPenaltyCurve`, `IEnemyBehavior` | 부품 효과·적중 효과·무게 곡선·적 행동을 갈아 끼울 수 있게 |
| Builder | `GunBuildCalculator` + `StatSheet` + `IBuildSink` | 여러 부품의 수정치를 모았다가 한 번에 최종 빌드를 만든다 |
| State (Pushdown) | `GameFlow`, `IGameState` | 화면 흐름, 전투 위에 보상을 얹었다가 빼기 |
| Repository | `IContentCatalog` | 콘텐츠 출처(코드·SO·JSON)를 숨긴다 |
| Facade / Aggregate Root | `RunSession` | 여러 객체를 함께 바꾸는 행동의 단일 입구 |
| MVP (Passive View) | 상태 객체 ↔ `I*View` / `I*Listener` | UI 기술과 흐름 분리, 가짜 뷰로 테스트 |
| Object Pool | `CombatWorld`의 적·탄·잡동사니, `SpritePool` | GC 없이 수백 개 개체 |
| Observer(이벤트 버퍼) | `CombatWorld.Events` → `ICombatView.Present` | 세계가 화면을 모르게 |
| Composite | `CombatViewGroup` | 그림과 소리를 각자 만들어 전투 뷰 한 자리에 붙인다 |
| Null Object | `SilentSoundEffects` | 효과음이 없어도 상태 객체가 null 검사 없이 신호를 보낸다 |
| Composition Root | `GameBootstrapper` | 구체 클래스 조립을 한곳에 |
| Value Object | `Vec2`, `StatModifier`, `HitInfo`, `CombatEvent`, 모든 `IPartEffect` | 불변 값으로 실수 방지. 굴린 효과도 새 인스턴스로 만든다 |
| Type Object | `PartDefinition`(범위) ↔ `PartInstance`(굴린 값) | 종류의 데이터와 개체의 차이를 분리 |

## 8. GRASP 책임 배정

| 원칙 | 적용 |
|---|---|
| Information Expert | 부품이 자기 효과 적용법을 안다(`PartInstance.ApplyTo`). 가격 공식은 `EconomyRules`. 열기·고장 계산은 `GunRules`/`GunMount` |
| Creator | `PartMinter`가 부품 인스턴스를 만든다(번호 발급 책임). `RunSession`이 `RewardOffer`·`Shop`·`CombatSetup`을 만든다 |
| Controller | UI 이벤트는 상태 객체(`RewardState` 등)가 받아 도메인에 위임한다 |
| Low Coupling | 효과 ↔ 전투는 `IHitContext`로만, 흐름 ↔ UI는 뷰 인터페이스로만 연결 |
| High Cohesion | `Gun`은 부품·빌드만, `GunMount`는 전투 중 사격 상태만 |
| Polymorphism | 효과 종류별 분기 없이 `IPartEffect.ApplyTo`, `IHitTrigger.OnHit` 호출 |
| Pure Fabrication | `GunBuildCalculator`, `OfferGenerator`, `ScreenModelFactory`, `SpatialHashGrid` |
| Indirection | `IBuildSink`(효과 → 빌드), `IHitContext`(효과 → 전투) |
| Protected Variations | 콘텐츠 출처(`IContentCatalog`), 입력(`IInputSource`), 무게 곡선, UI 기술, 효과음(`ISoundEffects`, `SoundBank`) |

## 9. SOLID 점검

| 원칙 | 점검 |
|---|---|
| S | 어셈블리·클래스 모두 "바뀌는 이유" 하나. 예) 문구 변경은 `TextFormatting.cs`만 |
| O | 새 부품 효과 = `IPartEffect` 구현 1개 + 설명기 등록. 총·전투·UI 코드 수정 없음 |
| L | 모든 `IPartEffect`는 `ApplyTo`만 부르면 되고, 어떤 구현이든 빌드 계산 결과가 유효하다(스탯은 `GunStats`에서 범위 보장) |
| I | 화면별 뷰 인터페이스, 효과용 좁은 `IBuildSink`/`IHitContext` |
| D | App은 `IContentCatalog`·뷰 인터페이스·`IInputSource`·`ISoundEffects`에만 의존. 구체 구현은 합성 루트에서 주입 |

## 10. 확장하는 방법

### 새 부품 효과 추가(예: 적중 시 독)

1. `Domain/Effects`에 `OnHitPoisonEffect : IRollableEffect`와 `PoisonTrigger : IHitTrigger`를 만든다. `Lerp`에서 같은 종류끼리 숫자를 섞는다(범위를 안 쓸 효과면 `IPartEffect`만 구현해도 된다).
2. 필요하면 `IHitContext`에 능력을 추가한다(예: `ApplyPoison`). 이건 계약 변경이라 `CombatWorld` 구현도 같이 바뀐다. 지속 효과라면 `Enemy`에 상태를 두고 `CombatWorld`가 시간을 흘린다(화상 참고).
3. `PartTextFormatter`에 `Register<OnHitPoisonEffect>(설명, 범위 설명)`으로 등록한다. 빠뜨리면 `ContentTests.EveryEffectType_HasADescription`이 실패한다.
4. `BuiltInParts`에 부품을 추가한다. ~~방 루트 테이블에 넣는다~~(R-68에서 없앴다. 어느 방에서든 희귀도만 따라 나온다).

### 같은 총의 부품을 보는 효과 추가(예: 부품이 많을수록 세지는 "문어발")

1. `Domain/Parts`에 `IRollableEffect` 구현을 만든다. `ApplyTo`에서 `sink is IPartBuildSink parts`일 때만 `parts.OtherPartCount`나 `parts.CountOtherTag(...)`를 보고 수정치를 더한다. 둘 다 자기 자신은 세지 않는다. 태그를 알아야 하므로 Effects가 아니라 Parts에 둔다(03-architecture 3절).
2. 설명기를 등록하고, 총 카드에 지금 상태를 보여 줄 필요가 있으면 `GunTextFormatter.AddConditionLines`에 한 갈래를 더한다.
3. 계산기는 바꾸지 않는다. 지금 적용 중인 부품을 뺀 나머지를 세는 통로를 이미 준다.

### 적에게 상태를 남기고 다른 총이 거두는 효과 추가(예: 독 → 폭발 피해 배로)

1. 상태를 거는 쪽: `OnHitSoakEffect`처럼 적중 효과를 만들고, `IHitContext`에 `ApplyX(target, 시간, 배율)`을 더한다. `Enemy`에 남은 시간·배율 필드를 두고 `Reset`에서 지우고, `CombatWorld.UpdateEnemies`에서 시간을 흘린다(젖음·기름·표시 참고). 이미 걸려 있으면 더 긴 시간·더 큰 배율을 남긴다.
2. 거두는 쪽: 그 피해가 들어가는 한 곳에서만 곱한다(전기 연쇄는 `DealShockDamage`, 화상은 `TickBurn`, 탄은 `Hit`). 그래야 어느 총이 걸었든 듣는다.
3. 화면: `CombatRenderer`가 상태를 색이나 작은 입자로 보여 준다(젖음은 물방울, 표시·기름은 아직 색 없음).

### 새 태그 추가

`PartTag`에 값을 더하면 `UiText.TagName`(태그 이름)과 `UiText.GunNoun`(그 태그가 가장 많을 때의 총 이름, R-35)에 한 줄씩 더한다. 총 이름을 빠뜨리면 `GunNamingTests.EveryTag_HasAGunNoun`이 실패한다. 겉모습(R-69)도 정한다: `GunLook.ShapeOf(PartTag)`(탄 모양)와 `TrailOf`(꼬리), `GunCostumes.TagColor`·`KindOf`(총 위 덩이). 모양도 꼬리도 없으면 `GunLookTests.EveryTag_ChangesTheBulletOrItsTrail_ExceptSplitAndReliability`가 실패한다.

### 새 적 행동 추가(예: 숨었다 튀어나오는 로봇)

1. `Domain/Combat`에 `IEnemyBehavior` 구현을 만든다. `Begin`에서 타이머를 엇갈리게 하고, `Update`에서 단계(`Enemy.Phase`)와 타이머를 돌리며 가고 싶은 속도를 돌려준다. 공격 전에는 `SetTelegraph`로 예고한다.
2. 공격은 `IEnemyContext`로만 한다(`FireEnemyShot`, `SpawnMinion`, `PullPlayer`). 새 공격이 필요하면 통로에 능력을 추가한다. 계약 변경이라 `CombatWorld`도 같이 바뀐다.
3. `BuiltInEnemies`에서 적 종류에 행동을 넣는다. `EnemyBehaviorTests.EveryBuiltInEnemy_RunsItsBehavior_InsideTheArena`가 모든 적을 한 번씩 돌려 본다.
4. 새 적 종류라면 그림은 `tools/art/recipes.py`에 같은 id로 더해 뽑고 `--pick`으로 넣는다. 오른쪽이나 앞을 보게 뽑는다. 그림이 없으면 콘텐츠 색의 원으로 그려진다. 넣은 뒤에는 `ArtAssetTests`의 목록에도 더한다.

### 새 방 추가

`BuiltInRooms.CreateCombatRooms`에 `RoomDefinition`을 하나 더 넣는다. 코드는 바뀌지 않는다.

### 콘텐츠를 ScriptableObject로 옮기기

`IContentCatalog`를 구현한 `ScriptableObjectContentCatalog`를 Presentation(또는 새 어셈블리)에 만들고, `GameBootstrapper`에서 `BuiltInContentCatalog` 대신 넣는다. Domain·App은 바뀌지 않는다.

### 새 효과음 추가

1. `Sfx`에 이름을 하나 더하고, `SoundBank`에 레시피 메서드와 `Add(이름, 레시피, 크기, 최소 간격, 동시 개수)` 한 줄을 더한다. 빠뜨리면 시작할 때 경고가 남는다.
2. 전투에서 나는 소리면 `CombatAudio`에서 해당 이벤트에 붙인다. 새 이벤트가 필요하면 `CombatEventType`에 더하고 `CombatWorld`에서 남긴다.
3. 화면 흐름 소리면 `SoundCue`에 뜻을 하나 더하고, 그 일을 하는 상태 객체에서 `Sounds.Play`(또는 `PlayResult`)를 부르고, `FlowSounds`에서 소리를 고른다.
4. 진짜 소리 파일로 바꿀 때는 `SoundBank.Add`가 레시피 대신 불러온 AudioClip을 쓰게 하면 된다. 나머지는 그대로다.

### UI를 UGUI나 UI Toolkit으로 바꾸기

`App.Views`의 인터페이스를 구현한 새 화면 클래스를 만들고 `GameViews`에 넣는다. 상태 객체와 화면 모델은 그대로 쓴다.

## 11. 추적성

| 유스케이스·규칙 | 클래스 | 테스트 |
|---|---|---|
| UC-01 런 시작 | `GameFlow.StartNewRun`, `RunSession` | `GameFlowTests.StartNewRun_ShowsTheRoomTheRunPicked_AndDepartingStartsCombatThere`, `GameFlowTests.ClearingBossStage_ShowsVictory_AndRestartBeginsNewRun` |
| UC-02 다음 방으로 가기, R-17, R-68 | `RouteGenerator.PickNext`(바로 앞 방 빼기, 보스), `RunSession.NextNode`·`EnterNextStage`, `GameFlow.EnterNextStage`, `StagePreviewState`(`OnDepart`), `ScreenModelFactory.CreateStagePreview`·`CreateStageRoom`(적은 많이 나오는 순, 몫 없음), `StagePreviewScreen`(진행 줄, 카드 하나, Enter 출발), `ScreenModelFactory.CreateWorkbench`(`NextRoomName`·`NextIsBoss`), `WorkbenchScreen`("다음 방: 차고 (스테이지 3/7)"). ~~`StageSelectState`, `StageSelectScreen`, `ScreenModelFactory.CreateStageOption`(태그·부품·몫), 방 루트 테이블~~ 없앴다 | `RunSessionTests.Route_*`(보스 전까지 전투 방, 바로 앞 방은 안 나옴, 모든 방이 나옴, 남은 방은 고르게, 들어가기 전에 정해져 고물상이 바꾸지 않음, 두 번 못 들어감, 마지막은 보스·무작위), `GameFlowTests.StartNewRun_ShowsTheRoomTheRunPicked_AndDepartingStartsCombatThere`, `GameFlowTests.ClearingStage_GoesToWorkbench_ThenShowsAndEntersTheRoomItAnnounced`, `GameFlowTests.ClearingBossStage_*`(보스 방 카드), `ScreenModelFactoryTests.StagePreview_ShowsTheRoomTheRunPicked`, `ScreenModelFactoryTests.StageRoom_*`(실제 방의 적 순서, 보스), `ScreenModelFactoryTests.Workbench_NamesTheNextRoom_AndSaysWhenItIsTheBoss`, `ContentTests.EveryCombatRoom_HasSpawns` |
| UC-03 전투, R-07~R-09 | `CombatWorld`(`FireVolley`: 짝수 발 반 칸 비키기, 최소 간격 `CombatRules.MinimumPatternGapDegrees` 12° R-70), `GunMount`, `*Trigger` | `CombatWorldTests` 전체(`EvenVolley_SendsOneProjectileAtTheTarget_AlternatingSides`) |
| UC-04 보상, R-10, R-11 | `RewardState`, `RunSession`, `OfferGenerator`(희귀도 가중치만, R-68), `RewardScreen`(단축키) | `RunSessionTests.AddJunk_*`, `TakeReward*`, `Offer_CannotBeResolvedTwice`, `OfferGeneratorTests`(`Weight_IsOnlyTheRarityDropWeight`), `GameFlowTests.PendingReward_*`, `GameFlowTests.Reward_SecondActionQueuedInTheSameFrame_IsDropped`, `GameFlowTests.Reward_ActionsWhileGunInfoCoversIt_AreDropped`, `GameFlowTests.EndedScreens_DropLateActions`(끝났거나 덮인 화면은 행동을 버린다, `GameStateBase.IsCurrent`), `ScreenModelFactoryTests.Hud_BossGoal_UsesTheRightObjectParticle` |
| UC-05 리롤, R-12 | `RunSession.TryReroll`, `EconomyRules.RerollCost` | `RunSessionTests.Reroll_*`, `EconomyTests.RerollCost_Escalates`, `GameFlowTests.RerollWithoutScrap_*` |
| UC-06 상점, R-38 고물상 들르기 | `ShopState`, `WorkbenchState.OnVisitShop`, `RunSession.CanVisitShop/OpenShop/TryBuyPart`, `EconomyRules.ShopPartCount`, `ScreenModelFactory.CreateShop`(미리보기), `WorkbenchViewModel.ShopOpen`, `WorkbenchScreen`(고물상 들르기 [S]), `ShopScreen`(단축키) | `RunSessionTests.Shop_*`(스테이지 사이에만 열림, 다음 방에 들어갈 때까지 같은 진열대, 지난 진열대로는 못 삼), `GameFlowTests.Workbench_VisitsShop_*`(3개 판매, 스테이지를 쓰지 않음, 다시 들러도 같은 진열대), `ScreenModelFactoryTests.Shop_*` |
| UC-07 작업대, R-14 | `WorkbenchState`, `RunSession.TryAttachFromBag/TryScrapFromBag/TryReinforce`, `ScreenModelFactory.CreateBagPreviews`, `WorkbenchScreen`(가방 가로 스크롤, 단축키) | `RunSessionTests.ScrapFromBag_*`, `AttachFromBag_*`, `GameFlowTests.Workbench_Reinforce_*`, `ScreenModelFactoryTests.Workbench_*` |
| UC-08 클리어, R-16 | `CombatState.Finish`, `RunSession.CompleteCurrentStage` | `GameFlowTests.ClearingStage_*`, `RunSessionTests.CompleteStage_PaysClearReward` |
| UC-09 런 끝 | `ResultState` | `GameFlowTests.PlayerDeath_ShowsDefeat`, `ClearingBossStage_*`, `Result_RecordsTheRunForItsDifficulty_AndCanGoBackToTitle` |
| UC-11 난이도 고르기 | `TitleState`, `GameFlow.Difficulty`·`SelectDifficulty`·`OpenTitle`, `ScreenModelFactory.CreateTitle`, `ITitleView`(`TitleScreen`), `IProgressStore` | `GameFlowTests.Title_PicksADifficulty_AndTheRunKeepsIt`, `TextFormattingTests.DirectionParticle_FollowsTheLastSyllable` |
| UC-12 일시 정지 | `PauseState`, `GameFlow.TogglePause`, `IInputSource.WasPausePressed`, `IPauseView`(`PauseScreen`), `ScreenModelFactory.CreatePause` | `GameFlowTests.Pause_StopsCombat_AndResumes`, `Pause_CanAbandonTheRun_WithoutRecordingIt`, `Pause_IsNotOfferedOnTheResultScreen` |
| UC-10 총 정보, R-27 | `GameFlow.ToggleGunInfo`, `GunInfoState`, `ScreenModelFactory.CreateGunInfo`, `GunInfoScreen`, `UnityInputSource.WasGunInfoPressed` | `GameFlowTests.GunInfo_*`, `PlayerDeath_ShowsDefeat` |
| R-01 스탯 | `StatSheet`, `StatModifier`, `PartInstance` | `StatsTests`, `GunBuildTests` |
| R-04 무게(과적은 피해·공속) | `QuadraticOverloadPenalty`, `GunBuildCalculator`(공속에, 늦은 피해 뒤 피해에), `GunTextFormatter`("피해·공속 −n%") | `GunBuildTests.Weight_*`(`Weight_OverCapacity_CutsDamageAndFireRateBySameRatio`) |
| R-05, R-06 열기·고장(과열은 다 식어야 풀린다) | `GunMount`, `GunRules`, `GunBuild.SecondsToOverheat`, `GunTextFormatter`(과열까지 시간) | `GunMountTests`, `GunBuildTests.SecondsToOverheat_*`, `TextFormattingTests.Heat_*` |
| R-41 과열 풀리는 열(온도 조절기) | `GunStat.OverheatRecover`, `GunRules.OverheatRecoverRatioFor`, `GunMount.Tick`, `ShotBoostEstimate`, `BuiltInParts.Thermostat`(부엌), `PartTextFormatter`("과열이 열 45%까지만 식으면 풀림"), `GunTextFormatter`(총 카드 "과열이 열 45%까지 식으면 풀림", 미리보기 특수 수치 "과열 풀리는 열 0% → 45%") | `SpecialPartTests.OverheatRecover_LetsTheGunFireBeforeItIsCold`, `HeatBonusEstimate_MatchesFiringTheMountFor30Seconds`(풀리는 열 0.45 경우), `TextFormattingTests.OverheatRecover_SaysAtWhatHeatTheGunFiresAgain`, `GunCard_ExplainsSpecialShots_*`(총 카드 줄) |
| R-42 보이는 정수 | `GunStatInfo.DisplayStep`, `StatModifier.LerpTo`(칸에 맞춰 반올림), 적중 효과 `Lerp`(1%), `MathUtil.Snap`, `BuiltInParts.Points`, `TextUtil.Stat`·`Times`, `PartTextFormatter`(고정값·배수·적중 효과 문구), `GunTextFormatter`(총 카드·미리보기의 정수 표기, 과적은 "공속 −11%") | `ContentTests.EveryShownNumber_IsAWholeNumber`, `ContentTests.Rolls_LandOnWholeShownNumbers`, `TextFormattingTests.Stats_AreShownAsWholeNumbers`, `FireModeTests.Texts_ShowTheModeOnCardPreviewAndName_AndASecondTorchAsOff`(공속 ×8 · 피해 ÷7) |
| R-25 보이는 부작용만 | `BuiltInParts`(고장·흔들림 0) | `ContentTests.Content_KeepsMalfunctionAndInaccuracyOff` |
| R-13 건너뛰기 | `EconomyRules.SkipReward`, `RunSession.SkipReward` | `EconomyTests.SkipReward_*`, `RunSessionTests.SkipReward_PaysScrap` |
| R-18 희귀도 드롭 | `RarityDefinition.DropWeightAt`, `OfferGenerator.WeightOf`, `RunSession.OpenShop` | `OfferGeneratorTests.RarityWeight_*`, `ContentTests.Rarities_AreFourTiers_*` |
| R-19 난이도 | `CombatWorld`(체력 배율), `WaveDirector`(등장 속도) | `CombatWorldTests.LaterStages_SpawnTougherEnemies` |
| R-20 효과 굴림(장치만, 콘텐츠는 R-71로 고정) | `EffectRange`, `IRollableEffect`, `PartInstance`, `PartMinter`, `PartTextFormatter.DescribeLine` | `EffectRangeTests`, `TextFormattingTests`, `ContentTests.EveryRange_*`, `EveryPart_BuildsAValidGun_*` |
| R-21 화상 | `OnHitBurnEffect`, `BurnTrigger`, `CombatWorld.TickBurn` | `CombatWorldTests.Burn_KeepsDamagingAfterTheHit`, `Burn_DoesNotKeepTheEnemyFlashing`(화상 피해는 번쩍임을 켜지 않는다) |
| R-22 밀치기 | `OnHitKnockbackEffect`, `KnockbackTrigger`, `CombatWorld.TakeKnockbackStep` | `CombatWorldTests.Knockback_PushesEnemyAlongTheShot` |
| R-23 치명타 | `GunStat.CritChance/CritMultiplier`, `Projectile.MakeCritical`, `GunStats.ExpectedCritFactor` | `CombatWorldTests.CriticalHit_MultipliesDamage`, `GunBuildTests.Crit_*` |
| R-29 방의 벽 | `ArenaBounds`, `CombatWorld`(이동·등장·탄), `CombatRenderer`(바닥·벽·카메라) | `EnemyBehaviorTests.Arena_*`, `Player_StaysInsideTheArena`, `Spawns_*`, `Projectile_VanishesAtTheWall`, `ContentTests.EveryRoom_HasItsOwnFloorColor` |
| R-30 적 행동, 적 탄, 예고 | `IEnemyBehavior`, `IEnemyContext`, `*Behavior`, `EnemyShot`, `CombatWorld.UpdateEnemies/UpdateEnemyShots` | `EnemyBehaviorTests.Shooter_*`, `Charger_*`, `Bouncer_*`, `Summoner_*`, `Spinner_*`, `EveryBuiltInEnemy_*` |
| R-28 예상 DPS(화면에는 없음, R-49) | `GunBuild.EstimatedDps`, `DamageEstimate`, `IDamageEstimating`(`ExplosionTrigger`, `BurnTrigger`), `ShotBoostEstimate` | `GunBuildTests.EstimatedDps_*`, `SpecialPartTests.EstimatedDps_*`, `TextFormattingTests.GunCard_NamesHitEffects_*` |
| R-31 강해지는 탄 | `GunStat.HeatDamageBonus/OverheatBurstBonus/BigShotBonus`, `GunMount.NextShotBoost`, `ShotBoost`, `Projectile.Boost`, `ShotBoostEstimate`, `ScreenModelFactory`(HUD), `CombatRenderer` | `SpecialPartTests.HeatDamage_*`, `OverheatBurst_*`, `BigShot_*`, `EmpoweredShots_*`, `HeatBonuses_*`, `HeatBonusEstimate_*`, `TextFormattingTests.SpecialShotStats_*`, `GunCard_ExplainsSpecialShots_*` |
| R-32 벽 튕김 | `GunStat.WallBounce`, `Projectile.WallBounceLeft`, `CombatWorld.BounceOffWall` | `SpecialPartTests.WallBounce_*`, `StatsTests.GunStats_ClampsToLimits_*` |
| R-33 같은 총의 부품을 보는 효과 | `IPartBuildSink`, `PerTagStatEffect`, `LeanBuildEffect`, `GunBuildCalculator`, `GunTextFormatter`(조건 줄·꺼짐 알림) | `SpecialPartTests.PerTag_*`, `LeanBuild_*`, `PartAwareEffects_*`, `TextFormattingTests.PartAwareEffects_*`, `GunCard_ShowsPartConditions_*` |
| R-39 공격 방식 | `FireMode`, `FireModeEffect`, `IPartBuildSink.TryClaimFireMode`, `GunBuildCalculator`, `GunBuild.FireMode`, `BuiltInParts.GasTorch`, `GunTextFormatter`(방식 줄·꺼짐·안 켜짐), `GunNamer.FireModeOf`, `CombatRenderer.DrawFlame`, `CombatAudio.PlayShot` | `FireModeTests.ModePart_*`, `OnlyTheFirstModePart_IsOn`, `OtherParts_StillMix_*`, `ModeEffect_*`, `GasTorch_*`(탄 DPS·열 그대로, 사거리 ×0.4), `Flame_PassesThroughACrowd_*`(관통·짧은 사거리), `Texts_*`(카드·미리보기·이름·꺼짐), `ContentTests.Content_KeepsMalfunctionAndInaccuracyOff`(묶음도 본다). 불길 모양과 소리는 플레이로 확인 |
| R-35 총 이름 | `GunNamer`, `GunDefinition.NamePrefix`, `UiText.GunNoun`, `GunTextFormatter.CreatePreview`(새 이름), `ScreenModelFactory`(HUD·결과) | `GunNamingTests` 전체 |
| R-36 엘리트 | `CombatRules.Elite*`, `CombatWorld.SpawnElites`, `Enemy.MakeElite/IsElite`, `CombatEventType.EliteSpawned`, `CombatRenderer`(금색 고리·체력 막대), `HudViewModel.EliteAlive` | `EnemyBehaviorTests.Elites_*` |
| R-43 분열 | `EnemyDefinition.SplitInto/SplitCount`, `CombatWorld.QueueSplit`, `PendingSpawn.Push`, `CombatRules.SplitPopDistance`, `BuiltInEnemies.Toaster/Toast` | `EnemyBehaviorTests.Splitter_BreaksIntoPieces_ThatPopApart` |
| R-44 방패 | `EnemyShield`, `EnemyDefinition.Shield`, `ShieldBearerBehavior`, `CombatWorld.Hit`, `CombatEventType.ShieldBlocked`, `CombatRenderer.DrawShield`, `CombatAudio`(높은 튕김 소리), `BuiltInEnemies.ServingBot` | `EnemyBehaviorTests.Shield_BlocksShotsFromTheFront_AndStopsThem`, `Shield_DoesNotCoverItsBack` |
| R-45 숨기 | `Enemy.IsBurrowed/IsTargetable`, `AmbushBehavior`, `CombatWorld`(칸·조준·접촉·밀어내기), `CombatEventType.EnemySurfaced/EnemyBurrowed`, `CombatRenderer.DrawBurrow`, `BuiltInEnemies.Sprinkler` | `EnemyBehaviorTests.Ambusher_HidesUntouchable_ThenSurfacesAndSpraysARing` |
| R-46 자폭 | `KamikazeBehavior`, `IEnemyContext.SelfDestruct`, `CombatEventType.EnemyExploded`, `CombatRenderer`(붉은 고리·파편·흔들림), `CombatAudio`(낮은 폭발), `BuiltInEnemies.Microwave` | `EnemyBehaviorTests.Kamikaze_TicksThenBlows_HurtingThePlayerAndNeighbors_WithoutJunk` |
| R-47 고침 | `HealerBehavior`, `IEnemyContext.HealAllies`, `CombatEventType.EnemyHealed`, `CombatRenderer`(초록 고리), `BuiltInEnemies.WirelessCharger` | `EnemyBehaviorTests.Healer_PulseMendsNearbyAllies_ButNotBossesOrFarOnes` |
| R-48 바닥 위험 지대 | `FloorHazard`, `TrailBehavior`, `IEnemyContext.LeaveHazard`, `CombatWorld.UpdateHazards`, `CombatRules.MaxHazards`, `CombatRenderer.DrawHazards`, `BuiltInEnemies.Iron` | `EnemyBehaviorTests.Trail_LeavesHotPatches_ThatHurtThePlayer_AndCoolDown` |
| R-51 튕길수록 세지는 탄 | `GunStat.RicochetDamageBonus`, `Projectile.ArmRicochet`·`Ricochet`, `CombatWorld.Hit`·`BounceOffWall`, `BuiltInParts.SuperBall` | `SynergyPartTests.Ricochet_EachPierceAddsTheBonusToLaterHits`, `Ricochet_CountsBouncesToOtherEnemies_AndScalesWithTheCrit` |
| R-52 젖음 | `OnHitSoakEffect`, `SoakTrigger`, `IHitContext.ApplyWet`·`DealShockDamage`, `ChainTrigger`, `Enemy.WetTimer`, `CombatEventType.WetShock`, `CombatRenderer`(물방울·고리), `BuiltInParts.SprayBottle` | `SynergyPartTests.Soak_WetsTheHitEnemy_ForItsDuration`, `Soak_AlsoWetsNeighboursWithinItsRadius`, `WetEnemies_TakeDoubleChainDamage_WhoeverWettedThem` |
| R-53 무게를 힘으로 | `PerWeightStatEffect`, `IPartBuildSink.OtherPartWeight`, `GunTextFormatter`(조건 줄), `BuiltInParts.BarbellPlate` | `SynergyPartTests.PerWeight_*` |
| R-54 치명타 폭발 | `OnCritExplosionEffect`, `CritExplosionTrigger`, `BuiltInParts.Matchbox` | `SynergyPartTests.CritExplosion_BlowsUpOnlyOnCriticalHits` |
| R-55 처치 효과(연쇄) | `IKillTrigger`, `KillInfo`, `OnKillBurstEffect`, `KillBurstTrigger`, `Enemy.LastHitGun`, `CombatWorld.QueueKillTriggers`·`ResolveKills`, `BuiltInParts.Popcorn` | `SynergyPartTests.KillBurst_ChainsThroughWeakNeighbours_ButStopsAtTheEdgeOfItsRadius`, `KillBurst_OnlyFiresForTheGunThatLandedTheLastDamage` |
| R-56 증기 폭발 | `GunStat.OverheatBlastRatio`, `GunStats.OverheatBlastDamage`, `GunRules.OverheatBlastRadius`, `CombatWorld.SteamBlast`, `CombatEventType.SteamBlast`, `BuiltInParts.SteamValve` | `SynergyPartTests.SteamBlast_HitsEnemiesAroundThePlayer_WhenTheGunOverheats` |
| R-57 느려진 적에게 더 아프게 | `GunStat.SlowedDamageBonus`, `CombatWorld.Hit`, `BuiltInParts.IcePick` | `SynergyPartTests.SlowedBonus_AddsDamage_OnlyWhileTheEnemyIsSlowed` |
| R-58 불 번지기 | `OnHitSpreadBurnEffect`, `SpreadBurnTrigger`, `IHitContext.SpreadBurn`, `CombatEventType.BurnSpread`, `BuiltInParts.Bellows` | `SynergyPartTests.SpreadBurn_CopiesTheTargetsBurnToNeighbours` |
| R-59 태그 가짓수 | `PerDistinctTagEffect`, `IPartBuildSink.CountOtherDistinctTags`, `GunTextFormatter`(조건 줄), `BuiltInParts.OddSocks` | `SynergyPartTests.PerDistinctTag_CountsEachOtherTagOnce` |
| R-60 탄이 늘수록 한 발이 세게 | `GunStat.PelletDamageBonus`, `GunBuildCalculator`(계산 끝), `BuiltInParts.Funnel` | `SynergyPartTests.PelletBonus_AddsDamagePerExtraProjectile_AndNothingForASingleShot` |
| R-61 기름 | `OnHitOilEffect`, `OilTrigger`, `IHitContext.ApplyOil`, `Enemy.OilTimer`, `CombatWorld.TickBurn`, `BuiltInParts.CookingOil` | `SynergyPartTests.OiledEnemies_BurnTwiceAsHard`, `Oil_CoatsTheTargetAndNeighboursWithinItsRadius` |
| R-62 형광 표시 | `OnHitMarkEffect`, `MarkTrigger`, `IHitContext.ApplyMark`, `Enemy.MarkTimer`, `CombatWorld.Hit`, `BuiltInParts.Highlighter` | `SynergyPartTests.Mark_MakesTheEnemyTakeMoreBulletDamage_FromEveryGun` |
| R-63 열 여유를 피해로 | `GunStat.HeadroomDamageBonus`, `GunStats.HeatHeadroom`, `GunRules.HeadroomStep`, `GunBuildCalculator`(늦은 피해, 배수 앞), `BuiltInParts.DryIce` | `SynergyPartTests.HeadroomBonus_TurnsSpareCoolingIntoDamage`, `LateDamageBonuses_GoBeforeMultipliers_LikeOtherFlatDamage` |
| R-64 밀려나 부딪힘 | `GunStat.KnockbackImpactRatio`, `Enemy.ImpactDamage`, `CombatWorld.ResolveImpact`·`ApplyKnockback`, `CombatEventType.KnockbackImpact`, `BuiltInParts.BowlingBall` | `SynergyPartTests.KnockbackImpact_HurtsTheKnockedEnemyAndTheOneItBumps`, `KnockbackImpact_AgainstAWall_HurtsOnlyTheKnockedEnemy` |
| R-65 화상 피해 묶어 알리기 | `CombatWorld.TickBurn`·`ReportBurn`, `Enemy.BurnUnreported`·`BurnReportTimer`, `CombatRules.BurnReportInterval`, `CombatEventType.BurnDamage`, `CombatRenderer`(→ `DamageNumbers`, `DamageNumberKind.Burn`) | `CombatWorldTests.BurnDamage_IsReportedEveryHalfSecond_AndAddsUpToTheBurn`(0.5초마다·합이 실제 화상 피해·Hit 없음·불붙인 총), `BurnDamage_ReportsWhatIsLeft_WhenTheEnemyBurnsDown`(0.5초 전에 타 죽어도 남은 몫). 숫자 모양은 Unity로 본다 |
| R-51~64 문구 | `PartTextFormatter`(설명기), `GunTextFormatter`(트리거 이름·특수 줄·미리보기 줄) | `SynergyPartTests.Texts_DescribeTheNewEffects`, `ContentTests.EveryEffectType_HasADescription`, `ContentTests.EveryShownNumber_IsAWholeNumber` |
| R-39 두 번째 방식 부품 | `BuiltInParts.Flamethrower`(사거리 −6을 묶음 안에) | `FireModeTests.GasTorch_SecondOneOnTheSameGun_DoesNotCutTheRangeAgain` |
| R-49 바뀌는 것은 고르는 화면에, 전부는 총 정보에, 값만 색칠 | `GunTextFormatter.CreatePreview`(`BasicChanges`·`SpecialChanges`), `GunTextFormatter.CreateCard`(`BasicStats` 여섯·`SpecialLines` 기본값에서 달라진 것·`SummaryText`, 과열 풀리는 열 줄), `GunStatLineViewModel`, `ImGuiDraw.PreviewBody`·`BasicStatGrid`·`StatLineText`·`ColorNumbers`·`EffectLine`·`GunSummary`, `RewardScreen`, `GunInfoScreen`, `HudScreen`·`StagePreviewScreen`·`WorkbenchScreen`(DPS 없음) | `TextFormattingTests.GunPreview_ShowsBeforeAndAfter`(바뀐 피해만·관통은 특수로), `GunCard_NamesHitEffects_AndThePreviewAddsTheNewOne`(총 정보 기초 여섯·관통 0은 없음), `GunCard_ExplainsSpecialShots_*`, `GunCard_ShowsPartConditions_AndPreviewWarnsWhenOneSwitchesOff`, `FireModeTests.Texts_*`, `ScreenModelFactoryTests.Workbench_PreviewsEveryBagPartOnEveryGun`. 색칠은 목업과 Unity로 본다 |
| R-50 실제로 준 피해(총마다, 총 정보에서만) | `CombatWorld.ApplyDamage`(총 자리 받음)·`DamageDealtBy`, `Enemy.BurnGunIndex`, `RunStatistics.DamageDealtBy`·`AddGunDamage`, `RunSession.RecordCombat`, `GameFlow.LiveCombatWorld`·`ToggleGunInfo`(결과 화면에서도), `GunInfoState.Enter`, `ScreenModelFactory.CreateGunInfo`(진행 중 전투 더함), `GunDamageViewModel`, `GunInfoScreen.DrawDamage`(몫 막대) | `CombatWorldTests.DamageDealtBy_CountsEachGunSeparately`, `DamageDealtBy_CountsBurnForTheGunThatLitIt`, `DamageDealtBy_LeavesOutOverkill`, `RunSessionTests.RecordCombat_AddsUpDamageByGun`, `ScreenModelFactoryTests.GunInfo_ShowsEachGunsRunDamageAndShare`, `GunInfo_AddsDamageOfTheFightInProgress`, `Result_LeavesGunDamageToGunInfo`, `GameFlowTests.PlayerDeath_ShowsDefeat`(결과 화면에서 총 정보 열고 닫기). 화면 배치는 Unity로 본다 |
| ~~R-66 방어구~~ | ~~`Armor`, `BodyContribution`, `BodyBuild`, `BodyRules`, `RunSession.Armor`·`ArmorSlot`·`TakeRewardToArmor`·`TryAttachFromBagToArmor`·`TryReinforceArmor`, `CombatSetup.Body`, `PlayerAvatar`(방어력·재생·줍는 범위), `CombatWorld.HurtPlayer`·`Regenerate`·`RefreshBody`, `CombatState.OnUncovered`, `RewardState`·`WorkbenchState`(번호 3), `ArmorTextFormatter`, `ScreenModelFactory.CreatePreviews`·`CreateGunAndArmorCards`·`CreateReinforceOptions`, `RewardScreen`·`WorkbenchScreen`(4칸), 생존 측정 `ci/TapedLoaded.Balance/Survival.cs`·`KiteBot.cs`~~ | ~~`ArmorTests`(13개), `ScreenModelFactoryTests.Workbench_PreviewsEveryBagPartOnEveryGun`·`Shop_PreviewsUnsoldParts_AndDropsThePreviewOnceSold`, `GameFlowTests`(총 정보 4칸)~~ → 2026-12-07에 없앴다. 테스트 13개도 지웠다 |
| R-67 종류별 등장 상한 | `EnemyDefinition.MaxAlive`, `CombatWorld.SpawnWave`·`CountAlive`, `BuiltInEnemies.Sprinkler/Washer` | `CombatWorldTests.WaveSpawns_StopAtPerKindCap_WhileOthersKeepComing`, `CombatWorldTests.BuiltInContent_HeavyShooters_AreCapped` |
| R-72 몸 능력치 부품 | `GunStat.BodyHealth`·`BodyDefense`·`BodyRegen`, `GunBuildCalculator`(과적 배율), `CombatWorld.ApplyBody`·`Regenerate`·`HurtPlayer`, `CombatRules.DamageTakenMultiplier`, `PlayerAvatar.MaxHealth`·`Defense`·`RegenPerSecond`, `GunTextFormatter`("몸:" 줄, 미리보기 체력·방어력·재생), `BuiltInParts.WoodPlank`·`CorkCoaster`·`VitaminBottle`·`TrashLid`·`FryingPan`·`HardHat` | `BodyPartTests.BodyStats_*`·`Defense_CutsDamageTaken`·`Regen_HealsOverTime_UpToTheMax`·`AttachingMidCombat_RaisesTheMaxAndTheCurrentHealth`·`Preview_ShowsTheBodyChange_AndTheCardSumsItUp`·`BuiltInDefenceParts_GiveBodyStats_AndSomeAlsoAttack` |
| R-73 적중 회복 | `GunStat.LifeSteal`, `Projectile.HasLeeched`, `CombatWorld.Hit`·`HealPlayer`, `BuiltInParts.Dropper` | `BodyPartTests.LifeSteal_HealsOnlyOnTheBulletsFirstHit` |
| R-74 부수면 회복 | `GunStat.KillHeal`, `CombatWorld.Kill`·`HealPlayer`, `BuiltInParts.BandAids` | `BodyPartTests.KillHeal_HealsWhenThisGunBreaksAnEnemy` |
| R-77 방의 가장 이른 스테이지 | `RoomDefinition.EarliestStage`, `RouteGenerator.PickNext`(나올 수 없는 방 빼기), `BuiltInWorld`(창고 1) | `RunSessionTests.Route_KeepsARoomOut_UntilItsEarliestStage` |
| R-78 안정 태그는 이름을 정하지 않는다 | `GunNamer.TryDominantTag`(총 이름과 `GunLook` 탄 모양이 같이 쓴다) | `GunNamingTests.Reliability_NamesTheGun_OnlyWhenNothingElseIsAttached` |
| R-79 한 번에 쏘는 탄 수 상한 | `GunRules.MaxProjectiles`, `GunBuildCalculator`(깔때기 R-60 앞에서 자른다) | `GunBuildTests.ProjectilesPerVolley_AreCappedByTheRules` |
| R-81 거둘 상태가 걸린 적을 먼저 겨눈다 | `CombatWorld.FindTarget`(가장 가까운 적과 거둘 적을 한 번에 훑는다), `CombatRules.HarvestAimWindow`, `GunBuild.HarvestsWet`·`HarvestsOil`·`HarvestsSlow`(빌드를 만들 때 적중 효과를 보고 정해 둔다) | `SynergyPartTests.Aim_PrefersAMarkedEnemy_WithinTheWindow`, `Aim_StaysOnTheNearestEnemy_WhenTheMarkedOneIsTooFar_OrTheRuleIsOff`, `Aim_OnlyGunsThatHarvestAStatus_ChaseIt`. 젖음 배율 테스트(`WetEnemies_TakeDoubleChainDamage_*`)는 창을 0으로 두고 본다 |
| R-84 고르는 난이도 | `DifficultyDefinition`(배수 다섯), `CombatSetup.Difficulty` → `CombatWorld`(체력·받는 피해·적 속도·적 탄 속도), `WaveDirector`(등장 빠르기), `RunSession.Difficulty`, `BuiltInDifficulties`(연습·보통·야근·철야), `IContentCatalog.Difficulties` | `DifficultyTests`(보통은 그대로, 체력은 스테이지 성장 위에 곱, 받는 피해, 적 속도, 적 탄 속도, 등장 빠르기, 내장 단계의 순서와 가장 빠른 적 < 주인공) |
| R-85 보스 단계 | `EnemyStage`, `EnemyDefinition.Stages`, `Enemy.Stage`·`IsShifting`·`Behavior`·`StageName`, `CombatWorld.ApplyDamage`(문턱에서 멈춤)·`BeginStageShift`·`TickStageShift`(충격파, 다음 행동 시작), `ChargerBehavior`(돌진 뒤 탄 고리), `BouncerBehavior`(먼지 자국), `BuiltInEnemies`의 보스 셋, `HudViewModel.BossStageMarks`·`BossStageName`·`BossShifting` | `EnemyStageTests`(문턱에서 멈추고 무적 → 다음 행동, 충격파, 한 방이 문턱 둘을 넘어도 차례로, 잘못된 순서 거부, 돌진 뒤 탄 고리, 먼지 자국, 내장 보스 셋의 2단계), `ScreenModelFactoryTests.Hud_ShowsBossStage_MarksAndName` |
| R-86 고물상 주문 | `RunSession.ShopOrderTags`·`ShopOrderCost`·`TryOrderShop`, `Shop.Restock`, `EconomyRules.ShopOrderCost`, `ShopState.OnOrder`, `ShopViewModel.Orders`·`OrderCost`·`CanAffordOrder`, `ShopScreen.DrawOrders` | `RunSessionTests.ShopOrder_RestocksWithTheTagYouOwn_ForARisingPrice`, `ShopOrder_IsDeterministic_AndSmallTagsGiveWhatExists`, `GameFlowTests.Workbench_VisitsShop_AndLeavingReturnsWithoutUsingAStage`(주문할 갈래가 없을 때) |
| R-87 방 사건 | `StageTwist`, `StageNode.Twist`, `RouteGenerator.PickTwist`, `MapRules.TwistFromStage`·`TwistChance`, `RunSession.PickNextNode`(사건 난수 줄기), `CombatSetup.Twist` → `CombatWorld`(배수, `DropPickup`의 잡동사니, `EliteTimesFor`, `UpdateStrikes`·`GroundStrike`), `BuiltInTwists`, `IContentCatalog.StageTwists`, `StageRoomViewModel.TwistName`·`TwistDescription`·`TwistChanges`, `StagePreviewScreen.DrawCard` | `StageTwistTests`(이른 방·보스 방에는 없음과 연달아 같은 것 없음, 방 순서는 그대로이고 사건도 결정적, 난이도 위에 곱, 잡동사니 배수, 엘리트 때, 낙뢰는 선 자리에 예고되고 남아 있는 쪽만 맞음, 화면 셋의 표시, 내장 사건 일곱) |
| ~~R-76 압박~~, ~~R-80 후반 체력~~ | 시험만 하고 넣지 않았다(fun-research 8-2) | |
| R-75 반격 | `GunStat.RetaliateRatio`, `GunRules.RetaliateRadius`, `CombatWorld.Retaliate`, `CombatEventType.Retaliate`, `CombatRenderer`·`CombatAudio`(Retaliate), `BuiltInParts.BarbedWire` | `BodyPartTests.Retaliate_HitsEnemiesAroundThePlayer_WithThisGunsDamage` |
| R-69 붙인 부품이 보인다 | `GunLook`(`ShapeOf`·`TrailsOf`·`TryLumpTag`·`LumpSizeOf`, 대표 부품 표), `GunCostumes`, `GunSkins.TryGetPixels`, `SpriteFactory.Bullet`, `CombatRenderer`(`DrawGuns`·`NoticeAttachments`·`AttachFlashAlpha`, `DrawProjectiles`·`RefreshLook`·`SpawnTrails`·`PlaceBullet`, `MuzzleFlash`) | `GunLookTests` 전체(`Shape_FollowsTheMostCommonTag_LikeTheGunName`, `SignatureParts_ReplaceTheShape_FirstAttachedWins`, `Trails_StackFromEveryPartsTags`, `Lump_UsesTheFirstTag_AndGrowsWithWeight`, `SignatureParts_ExistInTheContent`, `EveryTag_ChangesTheBulletOrItsTrail_ExceptSplitAndReliability`). 그림은 Unity에서 본다 |
| 효과음(요구사항 규칙 21, NFR-07) | `SoundCue`, `ISoundEffects`, `SilentSoundEffects`, `GameStateBase.PlayResult`, 상태 객체들, `CombatViewGroup`, `CombatEventType.GunFired`, `SoundSynth`, `SoundBank`, `SfxPlayer`, `SoftClipper`, `CombatAudio`, `FlowSounds` | `GameFlowTests.Sounds_FollowWhatHappened_FromDepartToReward`, 흐름 테스트마다 마지막 신호 확인(거절·클리어·보강·패배·사기·승리), `GameFlowTests.CombatViewGroup_PassesEveryCallToEachView`, `CombatWorldTests.GunFired_ComesOncePerVolley_WithTheVolleyDamage`. 소리 자체는 같은 계산을 파이썬으로 돌려 들어 보고 확인했다(유니티 테스트 없음) |
| R-37 AI 그림 | `ArtLibrary`(`Get`, 모습 여럿 `GetLook`, `GetTile`, 그림자 `ShadowOf`, 부품 아이콘 `PartIconOf`), `PartCardViewModel.PartId`, `ImGuiDraw.PartIcon`·`PartCard`·`PartCardBody`(아이콘 칸), `ArtShadow`(그림을 재서 만든 픽셀 그림자), `GunSkins`(테이프만 칠한 총 그림), `GunMount.Aim`(겨눈 방향), `CombatRenderer`(그림·도형 고르기, 총·바닥 색 곱하기, 좌우 뒤집기, 잡동사니 모습 고르기, `DrawShadow`), `GameBootstrapper`, `tools/art/` | `ArtAssetTests.EveryEnemy_AndThePlayerSide_HaveArt`(id마다 그림 파일이 있다), `Junk_HasSeveralLooks`(잡동사니 모습이 둘 이상이다), `EveryPart_HasA32pxCardIcon`(부품마다 32px 카드 아이콘이 있다), `TextFormattingTests.Card_CarriesThePartId`(카드가 아이콘을 찾을 부품 id를 든다), `ArtTextures_ImportWithTheirOwnPixels`(2의 거듭제곱 맞추기·밉맵·압축 없이 점 필터로 들인다). 보이는 모양·크기·그리는 순서와 그림자의 크기·자리·진하기는 플레이로 확인 |
| R-40 도트 규칙과 손맛 연출 | `CombatRenderer`(`WorldPixelsPerUnit`, `ArtSize`, `Snap`, `ApplyCamera`·`Shake`, 걸음·들썩임, `FlashOf`·`IsFlashing`으로 번쩍임, `DrawBurn`·`HeatOf`로 불타는 적, 파티클, `HitNumberKind`, `DamageNumbers`(피해 숫자), `ScatterDecals`, 벽 타일, 비네트), `ArtLibrary.FlashOf`·`HeatOf`, `SpriteFactory`(`Disc`·`Dot`, 도트 원·고리, `Pixel`, `Vignette`, `Glow`), `DrawEnemyShots`(적 탄 빛 번짐), `tools/art/recipes.py`(32px 기준) | `CombatWorldTests.Burn_DoesNotKeepTheEnemyFlashing`(화상으로는 번쩍이지 않는다). 나머지는 Unity 화면 코드라 테스트 없음. `ArtAssetTests`가 새 그림(`wall`, `decal-*`)의 들이는 설정도 본다. 도트 크기·떨림·연출 세기는 플레이로 확인 |
| 화면 모양(픽셀 글꼴·도트 판·HUD, 4.3) | `PixelFonts`, `PixelFrames`, `ImGuiStyles`, `ImGuiDraw`(`Bar`·`SegmentBar`·`Panel`·`ShadowLabel`·`RarityStrip`), `HudScreen` | 플레이로 확인. 겨눈 방향은 `CombatWorldTests.GunMount_RemembersWhereItLastAimed` |
| 키보드 선택(요구사항 규칙 20) | `ImGuiScreenHost.ConsumeKey`, `ImGuiScreen`의 `KeyPressed/NumberPressed/ArrowPressed/ConfirmPressed`, 보상·작업대·상점의 `HandleKeys`, 다음 방 보기(Enter 출발)·결과 화면 | 없음(IMGUI라 플레이로 확인) |
| R-34 보강 | `Gun.Reinforce`, `GunBuildCalculator`, `EconomyRules.ReinforceCost`, `RunSession.TryReinforce`, `WorkbenchState.OnReinforce`, `WorkbenchScreen` | `EconomyTests.ReinforceCost_*`, `RunSessionTests.Reinforce_*`, `GunBuildTests.Reinforce_*`, `GameFlowTests.Workbench_Reinforce_*` |
| R-24·R-70 카드 분량(2줄), 붙이기 미리보기 | `PartTextFormatter.CreateCard`, `Gun.PreviewWith`, `GunTextFormatter.CreatePreview`, `RewardScreen`, `WorkbenchScreen`, `ShopScreen` | `ContentTests.EveryPart_HasAtMostTwoEffectLines`, `TextFormattingTests.RangedLine_*`, `GunPreview_*`, `GunBuildTests.PreviewWith_*` |
| R-71 고정 수치 | `BuiltInParts`(범위 도우미 없음) | `ContentTests.EveryPart_EffectsAreFixed` |
| R-26 부품별 희귀도, R-14 가격 | `PartDefinition.Rarity`, `BuiltInRarities`, `EconomyRules.ValueOf/PriceOf/SellValueOf`, `EconomyRules.ShopPriceRatio` | `GunBuildTests.Rarity_DoesNotScaleEffects`, `EffectRangeTests.RolledValue_IsAppliedAsIs`, `EconomyTests.ShopPrice_*`(희귀도 배율 뒤 0.6, 분해 가치와 부품 값 사이), `EconomyTests.SellValue_*`, `ContentTests.EveryPart_HasACatalogRarity_*` |
| NFR-02 결정성 | `SplitMix64Random`(`Keyed`: 줄기·번호별 흐름), `RunSession`(방·보상·고물상·전투 난수 줄기를 나눔, 다음 방을 정하는 때가 행동으로만 정해짐, R-68) | `RunSessionTests.SameSeed_ProducesSameRouteAndOffers`, `RunSessionTests.SameSeed_KeepsRoomsOffersAndShop_WhateverThePlayerDoes`, `RunSessionTests.Reroll_ShowsDifferentOffersFromTheSameRewardStream`, `RunSessionTests.Route_NextRoomIsFixedBeforeEntering_AndEnteringTwiceIsRejected` |
| NFR-03 테스트 가능성 | 순수 C# 계층 전체, CI(`ci/`의 .NET 프로젝트, `.github/workflows/ci.yml`) | Unity 없이 도는 EditMode 테스트 전체. 푸시마다 CI가 `ArtAssetTests` 4개를 뺀 283개를 돈다. 작업 환경에서는 `tools/localtest/run.sh`(NUnit 대역) |
