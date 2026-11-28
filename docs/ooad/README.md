# 설계 문서 (OOAD)

Taped & Loaded는 OOAD 순서대로 만들었다. 앞 단계에서 나온 것이 다음 단계의 입력이 된다.

| 단계 | 문서 | 답하는 질문 | 나오는 것 |
|---|---|---|---|
| 1. 요구사항 분석 | [01-requirements.md](01-requirements.md) | 무엇을 만드나 | 비전, 범위, 확정 규칙, 유스케이스(UC), 비기능 요구(NFR) |
| 2. 도메인 분석 | [02-domain-model.md](02-domain-model.md) | 게임 세계에 어떤 개념이 있나 | 개념 클래스, 용어집, 비즈니스 규칙(R), 불변식(I) |
| 3. 상위 설계 | [03-architecture.md](03-architecture.md) | 시스템을 어떻게 나누나 | 계층·어셈블리, 패키지 의존, 실행 모델, 결정성, 성능, 호환성 |
| 4. 상세 설계 | [04-design.md](04-design.md) | 누가 무엇을 책임지나 | 클래스·시퀀스·상태 다이어그램, 패턴, GRASP, SOLID, 확장 방법, 추적성 |
| 5. 구현 | [`Assets/_Project/Scripts`](../../Assets/_Project/Scripts) | | 코드 |
| 6. 검증 | [`Assets/_Project/Tests/EditMode`](../../Assets/_Project/Tests/EditMode) | 규칙대로 도나 | 테스트 |
| 다음 계획 | [05-roadmap.md](05-roadmap.md) | 다음에 무엇을, 왜 그 순서로 | 반복 계획, 위험, 미정 사항 |

## 번호 체계

| 접두어 | 뜻 | 정의한 곳 |
|---|---|---|
| `UC-xx` | 유스케이스 | 01 |
| `NFR-xx` | 비기능 요구 | 01 |
| `R-xx` | 비즈니스 규칙(공식) | 02 |
| `I-xx` | 불변식 | 02 |

코드 주석과 테스트도 같은 번호를 쓴다. 예를 들어 `grep -rn "R-08" Assets docs`를 하면 규칙 → 설계 → 코드 → 테스트를 한 번에 따라갈 수 있다.

## 따라가 보기: "폭발 피해는 적중 피해의 비율"

1. 기획에서 확정 → [01 §3](01-requirements.md#3-확정된-게임-규칙)
2. 규칙으로 정리 → [02 §4](02-domain-model.md#4-비즈니스-규칙)의 R-08(적중 처리 순서), R-09(폭발)
3. 책임 배정 → [04 §6.2](04-design.md#62-탄-적중--폭발r-08-r-09): `CombatWorld.Hit` → `ExplosionTrigger.OnHit` → `IHitContext`
4. 코드 → `Domain/Effects/OnHitExplosionEffect.cs`, `Domain/Combat/CombatWorld.cs`
5. 테스트 → `CombatWorldTests.Explosion_DamagesNeighbours_ByRatioOfHitDamage`(맞은 적 15, 옆 적 5)

## 규칙이 바뀔 때

1. 01·02 문서의 규칙을 먼저 고친다.
2. 그 규칙의 테스트를 고친다(이제 실패해야 정상이다).
3. 구현을 고쳐서 테스트를 통과시킨다.
4. 04의 추적성 표를 맞춘다.

수치만 바뀌면 문서는 건드리지 않아도 된다. 수치는 `GameRules`(규칙 수치)와 `Content`(콘텐츠 수치)에만 있다.

## 다이어그램

모두 Mermaid로 썼다. GitHub에서 바로 그림으로 보이고, 글자로 되어 있어서 코드처럼 리뷰하고 diff를 볼 수 있다.
