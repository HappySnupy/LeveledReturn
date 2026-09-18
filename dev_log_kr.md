# LeveledReturn Dev Log

## 2026-06-30

이 문서는 이번 대화에서 조정한 레벨링/경험치 밸런스 내용을 정리한 기록이다.

## 레벨업 요구 경험치

레벨업 요구 경험치 공식은 기존보다 완만한 성장 곡선으로 조정했다.

```text
필요 경험치 = 500 + 50 * (현재 레벨 - 1) + 50 * (현재 레벨 - 1)^2
```

결정된 구현 식:

```csharp
long previousLevels = (long)level - 1L;
long requiredExperience = 500L + (50L * previousLevels) + (50L * previousLevels * previousLevels);
```

예시:

```text
Lv.1 -> Lv.2: 500
Lv.2 -> Lv.3: 600
Lv.3 -> Lv.4: 800
Lv.4 -> Lv.5: 1100
Lv.5 -> Lv.6: 1500
```

## 레벨업 스탯 포인트

레벨업 시 지급되는 스탯 포인트를 1개에서 3개로 변경했다.

```csharp
public const int StatPointsPerLevel = 3;
```

일반 경험치 레벨업과 개발자용 레벨 증가 처리 모두 이 값을 사용한다.

## 처치 경험치 공식

일반 NPC 처치 경험치는 체력, 공격력, 방어력을 기준으로 계산한다.

현재 체력 비중은 기존 `lifeMax / 5`, 즉 `lifeMax * 0.2`에서 75% 수준인 `lifeMax * 0.15`로 낮췄다.

```text
처치 경험치 = lifeMax * 0.15 + damage + defense * 2
```

결정된 구현 식:

```csharp
long lifeExperience = (long)Math.Max(0, experienceLifeMax) * 3L / 20L;
long damageExperience = Math.Max(0, experienceDamage);
long defenseExperience = (long)Math.Max(0, experienceDefense) * 2L;
```

## 보스 경험치

대화 중 결정한 방향:

```text
보스 첫 처치: 기본 처치 경험치의 5배
보스 재처치: 경험치 없음
```

이를 위해 플레이어별로 처치한 보스 키를 저장하는 `DefeatedBosses` 저장 데이터를 추가했다.

```csharp
private readonly HashSet<string> defeatedBosses = new HashSet<string>();
tag["DefeatedBosses"] = new List<string>(defeatedBosses);
```

보스 키는 모드 NPC면 `ModNPC.FullName`, 바닐라 NPC면 `Terraria:{netID}` 형태를 사용한다.

## 밸런스 테스트 기록

테스트 결과:

```text
Lv.11 0% 상태에서 보스를 처치했을 때 Lv.12 20% 정도까지 상승
```

이 결과는 보스 첫 처치 보상이 확실히 체감되지만 여러 레벨을 한 번에 건너뛰지는 않는 수준이라 적절하다고 판단했다.

현재 밸런스 성격:

```text
캐주얼하고 빠른 성장형 RPG 모드에는 적합
장기 진행형/느린 성장형 RPG 모드라면 다소 빠를 수 있음
```

추가 테스트 권장 구간:

```text
월 오브 플레시
기계 보스 3종
플랜테라
골렘 이후 보스
```

각 구간에서 첫 처치 후 레벨 상승량과 스탯 포인트 증가량이 다음 보스 난이도를 지나치게 낮추는지 확인하면 된다.
## 2026-06-30

이번 대화에서는 Calamity, Infernum, Infernum Master Patch 환경에서 과도하게 튀던 보스 난이도와 플레이어 스탯 보너스, 커스텀 UI 충돌 문제를 조정했다.

## NPC 레벨 보정

일반 몬스터와 보스의 체력/공격력 레벨 보정을 분리했다.

현재 일반 몬스터 보정:

```text
일반 몬스터 최종 체력 = 원래 체력 * (1 + 레벨 * 0.04)
일반 몬스터 최종 공격력 = 원래 공격력 * (1 + 레벨 * 0.015)
```

현재 보스 보정:

```text
보스 최종 체력 = 원래 체력
보스 최종 공격력 = 원래 공격력 * (1 + 레벨 * 0.0075)
```

결정 내용:

```text
보스 체력 보너스: 제거
보스 공격력 보너스: 일반 몬스터의 절반 수준으로 감소
보스 방어력 보너스: 제외
```

Calamity, Infernum, Infernum Master Patch 조합에서는 보스 체력과 공격력이 이미 크게 증폭되므로, LeveledReturn의 레벨 보정이 그대로 겹치면 클리어가 어려운 수준까지 올라갔다.

## 플레이어 스탯 보너스

스탯 마일스톤 기준을 10포인트마다에서 5포인트마다로 변경했다.

```csharp
public const int MilestoneSize = 5;
```

Vitality와 Power 보너스도 상향했다.

```text
Vitality 1당 최대 체력: +5 -> +7
Power 1당 데미지: +1% -> +2%
Power 5당 추가 데미지: +3% -> +4%
```

UI 설명도 실제 수치와 맞도록 수정했다.

```text
Max life +7, every 5 points: max life +5%
All damage +2%, every 5 points: all damage +4%
```

## Life Force 포션 호환성

플레이어 최대 체력을 직접 `statLifeMax`와 `statLifeMax2`에 대입하던 방식을 제거하고, tModLoader의 최대 스탯 전용 훅인 `ModifyMaxStats`를 사용하도록 변경했다.

기존 방식:

```csharp
Player.statLifeMax = MaxLife;
Player.statLifeMax2 = MaxLife;
```

변경 후:

```csharp
public override void ModifyMaxStats(out StatModifier health, out StatModifier mana)
{
	base.ModifyMaxStats(out health, out mana);
	health.Base += MaxLife - Player.statLifeMax;
}
```

이 변경으로 Life Force 포션의 20% 최대 체력 증가가 바닐라 체력 기준이 아니라 LeveledReturn으로 증가한 최대 체력 기준으로 적용되도록 했다.

또한 만피 상태에서 최대 체력이 증가했을 때 현재 체력도 새 최대 체력까지 차도록 `PostUpdate`에서 최대 체력 변화를 추적한다. 이미 체력이 깎인 상태에서는 공짜 회복처럼 동작하지 않도록 유지했다.

## 커스텀 리소스 UI

커스텀 체력/마나/경험치 바를 만들면서 바닐라 `"Vanilla: Resource Bars"` 레이어를 통째로 제거하던 문제가 있었다.

문제:

```text
바닐라 체력/마나 UI는 사라졌지만,
같은 레이어에 포함된 숨 게이지와 일부 UI도 같이 사라짐
```

수정:

```text
Vanilla: Resource Bars 레이어는 제거하지 않음
LeveledReturn 커스텀 리소스 바는 해당 레이어 앞에 추가
ModResourceOverlay로 바닐라 체력/마나 표시만 숨김
```

추가한 파일:

```text
Systems/LeveledResourceOverlay.cs
```

의도한 최종 UI 상태:

```text
LeveledReturn 커스텀 체력/마나/경험치 바: 표시
바닐라 체력 하트/마나 별: 숨김
숨 게이지: 표시
버프 창: 표시
```

## 빌드 확인

각 변경 후 `dotnet build`를 실행했다.

공통 결과:

```text
C# 컴파일 및 DLL 생성: 성공
.tmod 패키징: 실패
```

패키징 실패 원인:

```text
tModLoader가 LeveledReturn.tmod 파일을 사용 중이라 덮어쓸 수 없음
```

tModLoader를 종료하거나 인게임에서 모드를 비활성화한 뒤 다시 빌드하면 패키징까지 완료될 것으로 판단된다.

## 하드모드 NPC 스케일링

하드모드 진입 후 적의 체력과 공격력을 추가로 올리도록 `LeveledGlobalNPC`의 NPC 레벨 보정에 하드모드 전용 배율을 추가했다.

초기안은 일반 적 공격력과 보스 공격력을 더 높게 잡았지만, 스탯 포인트를 데미지에만 투자하지 못하게 만드는 목적이라면 공격력보다 체력을 더 크게 올리는 편이 낫다고 판단했다. 공격력이 너무 높으면 생존 스탯 투자를 유도하기보다 초반 하드모드에서 갑자기 죽는 느낌이 강해질 수 있기 때문이다.

최종 적용한 배율:

```csharp
private const float HardmodeLifeMultiplier = 2.5f;
private const float HardmodeBossLifeMultiplier = 2f;
private const float HardmodeDamageMultiplier = 1.5f;
private const float HardmodeBossDamageMultiplier = 1.35f;
```

적용 방식:

```text
하드모드 일반 적 체력: 기존 레벨 보정 후 2.5배
하드모드 일반 적 공격력: 기존 레벨 보정 후 1.5배
하드모드 보스/보스 파츠 체력: 기존 레벨 보정 후 2배
하드모드 보스/보스 파츠 공격력: 기존 레벨 보정 후 1.35배
```

밸런스 의도:

```text
데미지 몰빵 빌드는 적을 빨리 잡을 수 있지만 긴 전투와 피격 위험 때문에 불안정함
체력과 방어력에 투자한 빌드는 하드모드 전투를 더 안정적으로 진행 가능함
공격력 배율은 과도한 즉사감을 피하기 위해 체력 배율보다 낮게 유지함
```

테스트 시 확인할 기준:

```text
잡몹에게 2~3대만 맞아도 죽으면 공격력 배율이 과함
전투가 길지만 방어/체력 투자로 안정되면 의도에 맞음
데미지 몰빵이 빠르지만 위험한 선택지로 남으면 적절함
```

## 빌드 확인

하드모드 NPC 스케일링 변경 후 `dotnet build`를 실행했다.

결과:

```text
C# 컴파일 및 DLL 생성: 성공
.tmod 패키징: 실패
```

패키징 실패 원인은 이전과 동일하게 tModLoader가 `LeveledReturn.tmod` 파일을 사용 중이라 덮어쓸 수 없기 때문이었다.

## 2026-06-30

이번 대화에서는 2차 전직 시스템의 기본 방향을 정하고, 소서러 계열 2차 전직인 아크메이지와 블러드 메이지의 핵심 효과, 스킬 슬롯 구조, UI 크기 조정, 개발자용 초기화 아이템을 정리했다.

## 2차 전직 기본 방향

2차 전직은 60레벨 기준으로 진행하기로 했다.

```text
2차 전직 요구 레벨: 60
패시브 스킬 슬롯: 최대 3개
액티브 스킬 슬롯: 최대 1개
```

2차 전직 시 제공되는 핵심 직업 효과는 패시브 슬롯을 차지하지 않는 기본 패시브로 취급하기로 했다. 패시브 슬롯 3개는 이후 별도 선택형 패시브 스킬을 장착하는 용도로 남긴다.

현재 소서러의 2차 전직 선택지는 다음과 같다.

```text
Archmage
Blood Mage
```

## 아크메이지

아크메이지는 최대 체력을 크게 줄이는 대신, 마나 기반 보호막과 높은 마나 스케일링 화력을 가지는 방향으로 정했다.

핵심 효과:

```text
최대 체력: 50%
최대 마나: +20%
마법 피해: 최대 마나 25당 +1%
마나 보호막 최대치: 현재 최대 마나와 동일
```

마나 보호막은 별도 게이지로 관리하되, UI에서는 체력 게이지의 비어 있는 오른쪽 영역을 푸른 보호막으로 채우는 방식으로 표현한다.

액티브 스킬:

```text
Mana Shield Recharge
효과: 현재 마나 1당 보호막 1 충전
쿨타임: 10초
```

초기에는 쿨타임 5초를 고려했으나, 보호막 재충전의 안정성이 너무 높아질 가능성이 있어 10초로 조정했다.

## 블러드 메이지

블러드 메이지는 마나를 체력 자원으로 전환하고, 마법 사용 비용을 체력으로 지불하는 유지력 중심 마법 탱커 방향으로 정했다.

핵심 효과:

```text
최대 마나: 최대 체력으로 전환
마법 무기 마나 비용: 1.2배 체력 비용으로 대체
마법 피해: 10% 감소
받는 피해: 1.4배
마나 재생의 3%를 체력 재생으로 전환
마법 피해 흡혈: 입힌 마법 피해의 1%
흡혈 적용 방식: 3초에 걸쳐 지연 회복
```

마법 피해 흡혈은 하드캡을 두지 않는 대신, 즉시 회복이 아니라 3초 동안 나누어 회복하는 방식으로 정했다. 이렇게 하면 공격 속도가 빠른 약한 무기와 공격 속도가 느린 강한 무기의 흡혈 특성이 지나치게 동일해지는 문제를 줄이면서도, RPG식 성장으로 피해량이 커질 때 흡혈량도 자연스럽게 커진다.

마나 재생 전환율은 처음에는 10%도 검토했지만, 실제 캐릭터 기준 초당 마나 재생이 약 200까지 올라가 유지력이 과도하다고 판단했다. 이후 5%로 낮췄고, 최종적으로 3%로 조정했다.

## 스킬 슬롯 처리

아크메이지와 블러드 메이지의 현재 핵심 효과는 모두 기본 패시브로 돌렸다.

```text
Archmage 기본 효과: 패시브 슬롯 미사용
Blood Mage 기본 효과: 패시브 슬롯 미사용
Archmage 액티브: Mana Shield Recharge
Blood Mage 액티브: 없음
```

이 결정으로 2차 전직 자체의 정체성 효과와, 이후 추가될 선택형 패시브 3개 슬롯을 분리했다.

## 2차 전직 UI 조정

스킬 UI가 작고 오밀조밀하며, 일부 버튼에서 텍스트가 버튼 밖으로 튀어나오는 문제가 있었다.

수정 방향:

```text
전체 패널 크기 확대
버튼 폭과 높이 확대
텍스트 크기 일부 확대
탭 버튼 hover 시 과한 InventoryBack 계열 강조 제거
파란색 플랫 버튼 스타일 적용
선택된 탭은 하단 골드 라인으로 표시
```

커서를 올렸을 때 버튼이 지나치게 빛나는 방식은 제거했고, 현재는 버튼 배경이 살짝 밝아지는 정도로만 표시한다.

## 개발자용 2차 전직 초기화 아이템

정상적인 인게임 루트로는 얻을 수 없는 개발자용 2차 전직 초기화 아이템을 추가했다.

```text
아이템: Developer 2nd Class Reset
용도: 2차 전직과 스킬 로드아웃 초기화
획득: 레시피/드랍 없음
```

초기화 대상:

```text
SecondaryClass
해금된 스킬 목록
장착 패시브 스킬 목록
장착 액티브 스킬
아크메이지 보호막/쿨타임 상태
블러드 메이지 전환 체력/흡혈 대기 상태
```

## 최대 체력 흔들림 문제

블러드 메이지 적용 중 가만히 있어도 현재 체력이 1045와 1046 사이에서 반복적으로 흔들리는 문제가 있었다.

원인은 `ResetEffects()` 시점에 최종 장비/버프/직업 보정이 모두 적용되기 전에 현재 체력을 최대 체력으로 조기 clamp하던 로직이었다. Life Force 포션 관련 문제와 같은 계열의 최대 체력 계산 순서 문제로 판단했다.

수정 방향:

```text
ResetEffects()의 조기 체력 clamp 제거
최종 최대 체력 계산 이후 필요한 시점에서만 현재 체력 보정
```

## 빌드 확인 기준

이번 변경들도 기존과 동일하게 `dotnet build` 기준으로 확인한다.

예상되는 공통 결과:

```text
C# 컴파일 및 DLL 생성: 성공
.tmod 패키징: 실패 가능
```

`.tmod` 패키징 실패는 tModLoader가 `LeveledReturn.tmod` 파일을 사용 중일 때 발생하는 잠금 문제로, 코드 컴파일 실패와는 별개로 본다.

## 블러드 메이지 흡혈량 재조정

블러드 메이지의 마법 피해 흡혈량을 최종 피해량 기준으로 다시 조정했다.

조정 흐름:

```text
초기값: 최종 마법 피해량의 1%
1차 조정: 최종 마법 피해량의 3%
2차 조정: 최종 마법 피해량의 2%
최종 조정: 최종 마법 피해량의 1.5%
```

최종 적용값:

```csharp
public const float BloodMageLifeStealRatio = 0.015f;
```

현재 흡혈 동작:

```text
조건: 블러드 메이지 + 마법 피해 + 실제 피해량 1 이상 + 타겟 더미 제외
회복량: 최종 피해량 * 0.015
회복 방식: 3초(180틱)에 걸쳐 지속 회복
```

예시:

```text
최종 마법 피해 100  -> 총 1.5 회복
최종 마법 피해 500  -> 총 7.5 회복
최종 마법 피해 1000 -> 총 15 회복
```

UI 설명도 실제 수치와 맞도록 수정했다.

```text
Base drain: heal 1.5% magic damage over 3 seconds
```

수정 파일:

```text
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
```

이번 최종 1.5% 조정 이후에는 별도 빌드를 다시 실행하지 않았다. 직전 3% 조정 시점의 `dotnet build`에서는 C# 컴파일과 DLL 생성은 성공했지만, 실행 중인 tModLoader가 `LeveledReturn.tmod` 파일을 잡고 있어 `.tmod` 패키징 단계만 실패했다.

## 2026-06-30

이번 대화에서는 2차 전직의 전투 콘셉트를 전반적으로 확장했다. 워리어, 레인저, 서머너, 로그 계열의 2차 전직 명칭과 핵심 패시브, 액티브 스킬, 전용 UI 표시를 정리하고 구현했다.

## 워리어 2차 전직

워리어는 공격적인 버서커와 방어적인 가디언으로 방향을 나눴다.

현재 워리어 2차 전직:

```text
Berserker
Guardian
```

기존에 탱커, 템플러로 검토하던 명칭은 최종적으로 `Guardian`으로 변경했다. 이전 저장 데이터와 스킬 ID 호환을 위해 `templar.base`, `templar.shield`는 각각 `guardian.base`, `guardian.shield`로 정규화한다.

## 버서커

버서커는 가까이 붙어 때릴수록 강해지는 흡혈형 근접 딜러로 정했다.

핵심 효과:

```text
최대 체력: +25%
근접 피해: +15%
근접 공격 속도: +15%
받는 피해: +20%
```

Blood Rage:

```text
최대치: 100
일반 적 근접 타격: +5
보스/보스 파츠 근접 타격: +8
최대 중첩 시 근접 피해: +25%
최대 중첩 시 근접 공격 속도: +20%
최대 중첩 시 이동 속도: +50%
감소 시작 지연: 5초
감소량: 틱당 0.5
```

근접 거리 보너스:

```text
120px 이내: 근접 피해 +15%
120px ~ 300px: 거리 비례로 감소
300px 이상: 보너스 없음
```

흡혈:

```text
기본 흡혈: 가한 근접 피해의 1%
Blood Rage 최대 시 추가 흡혈: +2%
Blood Pact 최대 효율 시 추가 흡혈: +5%
흡혈량 상한 없음
```

액티브 스킬:

```text
Blood Pact
효과: 현재 체력의 절반을 소모하고, 소모 비율에 따라 피해/공속/흡혈 보너스 획득
최대 보너스 기준: 최대 체력의 50%를 소모했을 때
최대 피해 보너스: +25%
최대 공격 속도 보너스: +20%
최대 흡혈 보너스: +5%
지속 시간: 10초
쿨타임: 30초
```

UI:

```text
체력바 아래 Blood Rage 게이지 표시
플레이어 주변에 근접 보너스 범위를 옅은 원으로 표시
```

## 가디언

가디언은 딜을 낮추는 대신 체력, 방어력, 보호막으로 버티는 워리어 탱커로 정했다.

핵심 효과:

```text
최대 체력: +50%
방어력: +25%
가하는 피해: -25%
```

액티브 스킬:

```text
Guardian Shield
보호막량: 현재 방어력의 500%
지속 시간: 30초
쿨타임: 45초
보호막 유지 중 받는 피해: -20%
보호막 유지 중 체력 재생: 방어력 / 6
```

UI:

```text
체력바 아래 보호막 게이지 표시
보호막이 없고 쿨타임 중이면 남은 쿨타임 표시
```

## 레인저 2차 전직

레인저는 빠른 연사형 `Shooting Star`와 느린 정밀 사격형 `Marksman`으로 나눴다. 기존에 검토했던 건슬링어/헌터 명칭은 사용하지 않고, 이전 `gunner`, `hunter` 스킬 ID는 새 명칭으로 정규화한다.

현재 레인저 2차 전직:

```text
Shooting Star
Marksman
```

## 막스맨

막스맨은 치명타, 장거리 보너스, 표식 폭발을 중심으로 하는 정밀 사격 직업으로 정했다.

핵심 효과:

```text
치명타 확률: +10%
치명타 피해: +20%
100% 초과 치명타 확률 1%당 치명타 피해 +1%
```

거리 보너스:

```text
400px 이하: 추가 피해 없음
400px ~ 900px: 거리 비례로 증가
900px 이상: 원거리 피해 +15%
```

표식:

```text
직접 원거리 타격 시 표식 1개 부여
표식 지속 시간: 10초
최대 표식: 5개
5개 도달 시 폭발
폭발 피해: 표식이 쌓이는 동안 누적된 원거리 피해의 20%
```

액티브 스킬:

```text
Evade
효과: 2초간 피격 무적
쿨타임: 30초
회피 성공 시 5초간 원거리 피해 +10%
회피 중 캐릭터 투명도: 약 30%
```

UI:

```text
막스맨 거리 보너스 시작/최대 범위를 옅은 원으로 표시
표식은 바닐라 나무 화살 아이콘으로 적 체력바 아래에 표시
```

## 슈팅스타

슈팅스타는 낮은 한 방 피해 대신 높은 공격 속도와 주기적인 추가 투사체로 압박하는 연사형 레인저로 정했다.

핵심 효과:

```text
원거리 피해: -10%
원거리 공격 속도: +30%
이동 속도: +10%
100% 초과 치명타 확률 1%당 공격 속도 +1%
초과 치명타 공격 속도 보너스 최대치: +15%
```

추가 투사체:

```text
원거리 타격 5회마다 별똥별 투사체 발동
별똥별 피해: 발동 타격 피해의 30%
타격 카운트 유지 시간: 15초
같은 틱 다단히트는 과도하게 카운트되지 않도록 1틱 지연 적용
```

액티브 스킬:

```text
Star Dash
효과: 짧은 수평 대쉬
기본 쿨타임: 10초
적 1회 타격마다 쿨타임 1초 감소
쿨타임 감소 재적용 지연: 1초
```

이 구조에서는 10초 동안 공격을 계속 맞춰도 쿨타임 감소가 최대 5회 정도로 제한되어, 실전 쿨타임은 약 5초 수준까지 내려간다.

UI:

```text
다음 별똥별 발동까지 남은 원거리 타격 수를 탄환 아이콘으로 표시
```

## 서머너 2차 전직

서머너는 다수 소환수 운용형 `Swarm Lord`와 채찍 중심 지휘형 `Punisher`로 나눴다. 기존 퍼핏마스터 명칭은 채찍 느낌을 살리기 위해 `Punisher`로 변경했고, 액티브 스킬명도 `Execution Order` 대신 `Punishment`로 정했다.

현재 서머너 2차 전직:

```text
Swarm Lord
Punisher
```

## 스웜로드

스웜로드는 소환수 슬롯을 늘리고, 사용 중인 슬롯 수에 따라 피해가 다시 올라가는 군집형 서머너로 정했다.

핵심 효과:

```text
최대 소환수 슬롯: +2
소환 피해: -15%
사용 중인 소환 슬롯 1개당 소환 피해: +2%
슬롯 비례 피해 보너스 최대치: +24%
이동 속도: +10%
```

액티브 스킬:

```text
Hive Mind
효과: 8초간 소환 피해 +20%
소환수 공격 적중 시 주변 적에게 20% 스플래시 피해
스플래시 반경: 160px
쿨타임: 30초
```

## 퍼니셔

퍼니셔는 채찍으로 적을 지정하고, 소환수가 지정 대상을 더 강하게 공격하게 만드는 채찍 지휘형 서머너로 정했다.

핵심 효과:

```text
소환 피해: +10%
채찍 피해: +15%
채찍 공격 속도: +20%
채찍 사거리: +15%
```

채찍 표식:

```text
채찍 직접 타격 시 표식 부여
표식 지속 시간: 6초
표식 대상에게 소환수 피해: +15%
```

액티브 스킬:

```text
Punishment
효과: 지정 대상에게 6초간 소환수 집중 공격 보너스
피해 보너스: +20%
추가 치명타 확률: +15%
쿨타임: 25초
대상 지정: 커서 주변 우선, 없으면 마지막 채찍 표식 대상
```

대상이 죽거나 사라지면 근처 적에게 대상으로 이전되도록 처리했다.

## 로그 2차 전직

로그는 Calamity의 Rogue DamageClass를 우선 사용하고, 없을 경우 일반 DamageClass 기반으로 동작하도록 유지했다. 로그 전용 2차 전직은 빠른 기동/마나 폭딜형 `Wraith`와 독 누적/폭발형 `Venomancer`로 정했다.

현재 로그 2차 전직:

```text
Wraith
Venomancer
```

## 레이스

레이스는 체력을 낮추는 대신 이동성, 투사체 속도, 마나를 활용한 순간 강화 타격을 받는 로그로 정했다.

핵심 효과:

```text
최대 체력: 70%
이동 속도: +20%
로그 투사체 속도: +15%
최대 마나: +10%
```

액티브 스킬:

```text
Mana Infusion
충전 수: 5회
지속 시간: 15초
쿨타임: 45초
강화 타격마다 현재 마나의 20% 소모
소모한 마나 1당 최종 피해 +0.1%
최대 효율 기준 흡혈: 가한 로그 피해의 10%
```

중복 다단히트가 한 번의 강화 타격을 여러 번 소모하지 않도록 공격 ID를 추적한다.

## 베노맨서

베노맨서는 직접 피해를 낮추고, 독 누적과 독 폭발로 누적 피해를 회수하는 로그로 정했다.

핵심 효과:

```text
직접 로그 피해: -20%
Calamity 스텔스 재생: +15%
로그 타격 시 Toxin 부여
Toxin 적용 내부 쿨타임: 15틱
```

Toxin:

```text
지속 시간: 5초
피해 간격: 0.5초
스택당 총 피해: 적용 타격 피해의 20%
최대 스택: 5
대상 사망 시 남은 Toxin의 50%를 240px 내 가장 가까운 적에게 이전
```

액티브 스킬:

```text
Venom Pulse
효과: 플레이어 중심에서 확장되는 독 파동 생성
최대 반경: 480px
파동에 닿은 적의 Toxin을 소모
즉시 피해: 남은 Toxin 피해의 110%
쿨타임: 30초
```

UI:

```text
Toxin 스택은 바닐라 독 플라스크 아이콘으로 적 주변에 표시
Mana Infusion 충전 수는 플레이어 주변 아이콘으로 표시
```

## 스텔스 스트라이크와 근접 회피 판정 검토

Calamity 로그의 스텔스 스트라이크 여부는 플레이어의 현재 스텔스 수치가 아니라, 실제 발사된 투사체에 기록된 스텔스 스트라이크 플래그를 보는 방식이 적합하다고 정리했다.

검토 방향:

```text
직접 Calamity 참조를 추가할 경우: projectile.Calamity().stealthStrike 형태 사용 가능
현재처럼 약한 호환을 유지할 경우: 별도 호환 클래스 또는 reflection 필요
플레이어 현재 stealth만 보고 판정하는 방식은 발사 이후 상황과 어긋날 수 있음
```

적 투사체가 플레이어 근처로 스쳐 지나갔는지도 판별 가능하다고 정리했다.

권장 판정:

```text
hostile 투사체만 검사
현재 위치만 보지 않고 oldPosition -> Center 선분 기준으로 거리 계산
플레이어에게 실제 충돌한 투사체는 near miss로 처리하지 않음
투사체별 1회만 발동하고, 충분히 멀어진 뒤 재장전
레이저/특수 Collision 투사체는 별도 예외 처리 필요
```

이 판정은 이후 로그 계열 회피/반격형 패시브나 액티브의 기반으로 사용할 수 있다.

## 주요 수정 파일

이번 2차 전직 구현에서 주로 수정한 파일:

```text
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Skills/LeveledSkillRegistry.cs
Globals/LeveledGlobalNPC.cs
Globals/LeveledGlobalProjectile.cs
Projectiles/ShootingStarMeteorProjectile.cs
Projectiles/VenomPulseProjectile.cs
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## 빌드 확인

2차 전직 구현 후에는 패키징 잠금 문제를 피하기 위해 순수 컴파일 기준으로 확인했다.

```text
dotnet msbuild -t:Compile -p:BuildMod=true
```

결과:

```text
C# 컴파일: 성공
```

이번 `dev_log.md` 문서 정리 변경은 코드 변경이 아니므로 별도 빌드는 실행하지 않았다.

## 2026-06-30

이번 대화에서는 로그 계열 2차 전직 2종을 구체화하고 구현했다. `Wraith`는 마나를 소모해 짧은 시간 폭딜과 흡혈을 얻는 닌자형 로그로, `Venomancer`는 직접 피해를 낮추는 대신 Toxin 누적 피해와 폭발 회수로 싸우는 도트형 로그로 정했다.

## Wraith

Wraith는 최대 체력을 크게 낮추는 대신 이동 속도, 투사체 속도, 마나 기반 강화 타격을 받는 방향으로 정했다.

핵심 효과:

```text
최대 체력: -30%
이동 속도: +20%
로그 투사체 속도: +15%
최대 마나: +10%
```

액티브 스킬:

```text
Mana Infusion
쿨타임: 45초
다음 5번의 로그 공격 강화
강화 타격마다 현재 마나의 20% 소모
피해 공식: 기존 피해 * (1 + 소모 마나 * 0.001)
흡혈: 입힌 피해 기반, 소모 마나가 클수록 효율 증가
```

초기안은 최대 마나의 20%를 소모하는 구조였지만, 현재 마나의 20%를 소모하는 방식으로 변경했다. 이 방식은 마나를 많이 보유했을 때 첫 타격 효율이 높고, 이후 타격은 점점 약해지는 자연 감쇠 구조가 된다.

흡혈 계수에도 소모한 마나를 반영하기로 했다. 긴 쿨타임과 5회 제한이 있으므로 별도 상한 없이 적용하기로 정했다.

시각 효과:

```text
Mana Infusion 사용 시 플레이어 머리 위에 마나 별 5개 표시
강화 타격을 1회 소모할 때마다 별 1개 감소
남은 충전 수와 실제 전투 상태를 직관적으로 확인 가능
```

## Venomancer

Venomancer는 직접 피해를 낮추고, Toxin 누적과 Venom Pulse로 남은 도트 피해를 회수하는 구조로 정했다.

핵심 효과:

```text
직접 로그 피해: -20%
Calamity 스텔스 재생 속도: +15%
로그 공격 적중 시 Toxin 부여
```

Toxin:

```text
적중 피해의 20%를 5초에 걸쳐 피해로 적용
대상 하나당 최대 5중첩
치명타 없음
시전자별로 별도 계산
감염된 적 사망 시 남은 지속 피해의 50%를 주변 적에게 전염
```

전염 방식은 균등 분배가 아니라 240px 내 가장 가까운 적 하나에게만 적용하는 방식으로 정했다. 이 방식은 피해가 지나치게 퍼져 체감이 약해지는 문제를 줄이고, 독이 한 대상에서 다음 대상으로 옮겨가는 느낌을 더 명확하게 만든다.

액티브 스킬:

```text
Venom Pulse
쿨타임: 30초
플레이어 중심 원형 파동 방출
파동에 닿은 적의 Toxin 중첩을 소모
즉시 피해: 남은 Toxin 피해의 110%
```

구현상 Toxin은 대상 NPC에 저장하고, 플레이어별 스택을 따로 관리한다. Toxin 피해와 Venom Pulse 피해는 방어력에 다시 과하게 깎이지 않도록 실제 남은 피해량 기준의 직접 타격으로 처리한다.

## Calamity 로그 호환

로그 계열은 Calamity의 Rogue DamageClass가 있으면 우선 사용하고, 없으면 일반 DamageClass 기반으로 동작하게 유지했다.

Venomancer의 스텔스 재생 증가는 Calamity 직접 컴파일 참조 대신 reflection으로 처리했다.

```text
대상 CalamityPlayer 필드:
stealthGenStandstill
stealthGenMoving
```

이 방식은 Calamity가 없을 때도 모드가 로드될 수 있는 약한 호환 구조를 유지한다.

## 임시 검사 도구 오류

Calamity 내부 필드 확인 과정에서 임시 검사 프로그램 `inspect.exe`가 실행되며 .NET 예외 팝업이 발생했다.

```text
inspect.exe - 응용 프로그램 오류
예외 알 수 없는 소프트웨어 예외 (0xe0434352)
```

이 오류는 모드 실행 파일이 아니라 임시 검사 도구에서 발생한 것이며, 이후 임시 검사 프로젝트는 제거했다. 최종 모드 빌드와 구현 상태에는 영향이 없는 것으로 확인했다.

## 멀티플레이 점검 방향

이후 멀티플레이 안정성을 확인할 때는 다음 순서로 점검하는 것이 좋다고 정리했다.

```text
1. 플레이어 진행 상태 동기화
   - 레벨, 경험치, 스탯, 1차/2차 전직, 장착 액티브 스킬

2. 액티브 스킬 사용 요청 구조
   - 클라이언트가 서버에 사용 요청
   - 서버가 쿨타임/조건 검증
   - 서버 기준으로 효과 적용 및 필요한 상태 브로드캐스트

3. 전투 상태 서버 권위화
   - Wraith 강화 타격 소모
   - Venomancer Toxin 적용/틱 피해/전염
   - Venom Pulse 피해 처리

4. 시각 효과와 실제 피해 분리
   - 피해/회복/상태 변화는 서버 기준
   - 별, 독 아이콘, 파동 먼지 등 시각 효과는 클라이언트 표시 가능

5. 테스트 환경
   - Host & Play보다 dedicated server + 클라이언트 2개 기준으로 검증
```

중요 위험 요소는 클라이언트와 서버가 동시에 같은 추가 피해를 처리해 피해가 중복 적용되는 상황이다. 특히 Toxin 틱 피해와 Venom Pulse는 서버 단일 처리로 고정하는 것이 안전하다.

## 주요 수정 파일

이번 로그 2차 전직 구현과 검토에서 주로 관련된 파일:

```text
ModPlayers/LeveledPlayer.cs
Globals/LeveledGlobalNPC.cs
Systems/LeveledUISystem.cs
Skills/LeveledSkillRegistry.cs
Projectiles/VenomPulseProjectile.cs
build.txt
```

## 빌드 확인

로그 2차 전직 구현 후 `dotnet build` 기준으로 확인했다.

```text
dotnet build
```

결과:

```text
C# 컴파일: 성공
.tmod 패키징: 성공
경고: 0
오류: 0
```

## 2026-06-30

이번 대화에서는 멀티플레이 안정성 점검에서 시작해 경험치 분배, 보스 경험치, 진행 상태 동기화, UI 로컬라이징과 툴팁 표시 방식을 정리하고 구현했다.

## 멀티플레이 점검 우선순위

멀티플레이에서 먼저 확인해야 할 항목을 다음 순서로 잡았다.

```text
1. 플레이어 진행 상태 동기화
   - 레벨, 경험치, 스탯 포인트, 스탯 투자값
   - 1차/2차 전직 상태
   - 장착 액티브 스킬

2. 경험치 지급 주체 정리
   - NPC 처치 경험치는 서버 기준으로 계산
   - 클라이언트가 임의로 경험치를 중복 지급하지 않도록 정리

3. 전투 상태 동기화
   - Marksman 표식
   - Wraith 강화 공격
   - Venomancer Toxin과 Venom Pulse

4. UI와 실제 상태 분리
   - UI는 현재 상태를 표시
   - 실제 레벨/경험치/전직/스킬 상태는 동기화된 데이터 기준
```

2인 플레이 환경 검증은 현재 바로 진행할 수 없는 상태라서, 실제 멀티 접속 테스트가 필요한 항목은 뒤로 미루고 코드상에서 확인 가능한 부분부터 처리했다.

## 일반 몬스터 경험치 분배

일반 몬스터 처치 경험치는 같은 팀에 속한 근처 플레이어가 함께 받는 방향으로 결정했다.

여기서 팀은 Terraria 기본 멀티플레이 팀 색상, 즉 보석으로 나뉘는 팀을 의미한다.

결정된 조건:

```text
처치자 기준 같은 팀
거리 200타일 이내
일반 몬스터 경험치 공유
```

200타일은 화면 밖에서 어느 정도 같이 사냥하는 플레이어까지 포함할 수 있지만, 맵 전역 공유처럼 악용되지는 않는 중간값으로 판단했다.

## 보스 경험치 분배

보스는 멀티플레이에서 체력이 증가하기 때문에 기존 배율을 그대로 쓰면 경험치가 과하게 지급될 수 있다고 판단했다.

이에 따라 보스 경험치는 기본 처치 경험치의 20%만 지급하는 방향으로 조정했다.

```text
보스 경험치 = 기본 처치 경험치 * 0.2
```

보스 첫 처치 여부와 플레이어별 처치 기록은 유지하되, 실제 지급량은 보스 체력 스케일링으로 인한 과지급을 피하는 쪽으로 낮췄다.

## Marksman 표식 확인

Marksman 표식은 5스택이 되었을 때 폭발 효과가 발생하고, 폭발 후 표식 개수가 초기화되는지 확인했다.

확인한 방향:

```text
표식 누적
5스택 도달
추가 피해 발동
표식 스택 초기화
```

이 구조는 의도한 누적-폭발형 플레이에 맞다.

## 2차 전직 툴팁 방향

기존에는 2차 전직 버튼에 커서를 올리면 해당 직업의 스탯 수치 중심 설명이 표시됐다.

이를 직업의 역할을 더 직관적으로 알 수 있는 짧은 설명으로 바꾸는 방향을 논의했다. 이후 너무 추상적인 표현은 줄이고, 실제 플레이 방식이 바로 보이도록 문장을 조정했다.

예시 방향:

```text
Guardian: 방어와 생존에 특화된 전사
Berserker: 체력을 대가로 더 강하게 공격하는 전사
Marksman: 표식을 쌓아 강한 한 방을 노리는 원거리 딜러
Shooting Star: 별과 기동성으로 빠르게 싸우는 원거리 딜러
Swarm Lord: 소환수를 강화해 안정적으로 압박하는 소환사
Punisher: 직접 전투와 소환 보조를 함께 쓰는 소환사
Wraith: 체력을 낮추고 마나로 공격을 강화하는 로그
Venomancer: 독을 누적시키고 폭발시키는 로그
```

Shooting Star, Marksman, Wraith 설명에 들어가 있던 구체적인 수치는 제거했다. 직업 선택 단계에서는 정확한 배율보다 플레이 방향을 빠르게 이해하는 것이 더 중요하다고 판단했다.

## 영어/한국어 로컬라이징

UI와 스킬 설명을 영어와 한국어 양쪽에서 표시할 수 있도록 로컬라이징 구조를 정리했다.

적용 범위:

```text
스탯 이름
직업 이름
1차/2차 전직 설명
스탯 보너스 설명
패시브 스킬 이름과 설명
액티브 스킬 이름과 설명
UI 버튼과 안내 문구
비활성화 아이템 안내 문구
```

스킬 정의는 하드코딩 문자열 대신 로컬라이징 키를 기준으로 표시되도록 변경했다.

```text
Mods.LeveledReturn.Skills.{Key}.DisplayName
Mods.LeveledReturn.Skills.{Key}.Description
Mods.LeveledReturn.UI.{Key}
```

주요 로컬라이징 파일:

```text
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## 툴팁 배경 처리

커서 hover 시 표시되는 툴팁은 기본 텍스트만 표시되면 가독성이 떨어질 수 있어 커스텀 배경을 추가했다.

적용한 표시 방식:

```text
반투명 검은 배경
금색 테두리
긴 설명 자동 줄바꿈
마우스 위치 기준 표시
화면 밖으로 나가지 않도록 위치 보정
```

적용 대상:

```text
1차 전직 선택 버튼
2차 전직 선택 버튼
스탯 +/- 버튼
패시브 스킬 버튼
액티브 스킬 버튼
전직 확인/취소 버튼
```

기존 `Main.instance.MouseText(...)`에 직접 의존하던 방식 대신, UI 시스템 안에서 툴팁 텍스트를 큐에 넣고 패널 렌더링 마지막에 배경과 함께 그리는 구조로 바꿨다.

## 주요 수정 파일

이번 멀티 점검과 UI/로컬라이징 정리에서 주로 수정된 파일:

```text
Globals/LeveledGlobalNPC.cs
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Skills/LeveledSkillRegistry.cs
Globals/LeveledGlobalItem.cs
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## 빌드 확인

마지막 UI 툴팁 배경 및 로컬라이징 정리 후 `dotnet build --no-restore` 기준으로 확인했다.

```text
dotnet build --no-restore
```

결과:

```text
C# 컴파일: 성공
경고: 0
오류: 0
```

## 2026-06-30

이번 대화에서는 2차 전직 전반의 기본 능력 처리, 일부 전직의 전투 판정, 시각 효과, UI 표시 문제를 정리했다. 정확한 수치 조정이 필요한 항목 중 Wraith 마나 주입 흡혈량은 최대 10%로 확정했고, Shooting Star 별똥별 유도 성능은 약한 유도 방향으로 적용했다.

## 전직 공통 기본 능력 처리

2차 전직의 직업 고유 능력을 패시브 슬롯을 차지하는 스킬이 아니라 기본 능력으로 분리했다.

적용 방향:

```text
LeveledSkillType.Base 추가
각 2차 전직 base 스킬을 Passive에서 Base로 변경
기본 능력은 스킬 UI에서 별도 읽기 전용 영역으로 표시
패시브 슬롯에는 실제 선택형 패시브만 표시
기존 저장 데이터에 남아 있는 base 패시브는 패시브 목록에서 제외
```

직업 능력 설명에는 액티브 스킬 설명이 섞이지 않도록 정리했다. 각 직업의 기본 능력 설명은 해당 직업의 상시 전투 방향만 설명하고, Blood Pact, Star Dash, Evade, Hive Mind, Punishment, Mana Infusion, Venom Pulse 같은 액티브 효과 설명은 액티브 스킬 설명 쪽에만 남겼다.

## Berserker 조정

Berserker의 Blood Rage 누적 조건을 직접 근접 타격 기준으로 제한했다.

변경 전 문제:

```text
근접 계열로 분류되는 비직접 타격이나 투사체성 공격에서도 Blood Rage가 누적될 수 있음
근접 범위 표시가 긴 방사형 선처럼 화면 전체에 그려지는 문제가 있음
```

변경 후:

```text
아이템 직접 타격만 true melee로 처리
true melee 타격에서만 Blood Rage 누적
직접 타격이 아닌 projectile 기반 타격은 Blood Rage 누적 제외
Blood Rage 비율에 따라 이동 속도 증가
최대 이동 속도 보너스: +50%
```

근접 범위 표시는 선분 회전 방식 대신 작은 사각형 마커를 원 둘레에 찍는 방식으로 바꿨다. 이 변경으로 화면 전체를 가로지르는 붉은 방사형 선 문제가 발생하지 않도록 했다.

## Shooting Star 조정

떨어지는 별똥별 투사체에 약한 유도를 추가했다.

현재 적용값:

```text
지형 관통: 유지
유도 탐색 범위: 480px
유도 강도: 0.06
속도 크기는 유지하고 방향만 약하게 보정
```

유도는 가장 가까운 추적 가능한 NPC를 기준으로 작동한다. 강한 추적탄처럼 꺾이지 않고, 빗나가는 투사체를 약간 보정하는 정도를 목표로 했다.

## Marksman 시각 효과

Evade 액티브로 강화 상태가 되었을 때 플레이어가 강화되었다는 것을 시각적으로 확인할 수 있도록 했다.

적용 효과:

```text
강화 지속 중 플레이어 색조 변경
금색 빛 추가
GoldFlame 계열 dust 주기적 생성
```

## Swarm Lord / Punisher 시각 효과

액티브 스킬 지속시간 동안 효과가 켜져 있음을 알 수 있도록 시각 효과를 추가했다.

Swarm Lord:

```text
Hive Mind 지속 중 녹색 계열 색조
녹색 빛 추가
기존 포자 dust 효과 유지
```

Punisher:

```text
Punishment 지속 중 붉은 계열 색조
붉은 빛 추가
플레이어 주변 blood dust 추가
기존 대상 표시 dust 유지
```

## Wraith 조정

Mana Infusion UI와 소모 판정을 정리했다.

UI 변경:

```text
마나 주입 남은 타격 수 별 표시의 배경 제거
별 아이콘만 플레이어 위에 표시
```

소모 판정 변경:

```text
한 번의 공격에서 여러 투사체가 나가도 Mana Infusion은 1회만 소모
projectile 생성 계층에서 같은 공격 ID를 공유
같은 공격 ID는 중복 소모하지 않음
서버 보고 패킷에도 attackId를 포함
```

흡혈량은 사용자가 확정한 값으로 조정했다.

```text
Mana Infusion 최대 흡혈량: 5% -> 10%
```

흡혈량은 마나 주입으로 실제 소모한 마나가 기준 마나 소모량에 얼마나 가까운지에 따라 최대 10%까지 적용된다.

## Venomancer Toxin 표시

Venomancer의 Toxin 중첩을 적 주변에서 확인할 수 있도록 UI 표시를 추가했다.

표시 방식:

```text
로컬 플레이어가 Venomancer일 때 표시
Toxin이 걸린 NPC 위에 독 플라스크 아이콘 표시
중첩 수만큼 아이콘 표시
남은 시간이 짧으면 투명도 감소
```

멀티플레이 표시를 위해 NPC의 Toxin 상태를 네트워크 동기화하도록 했다.

동기화 대상:

```text
플레이어 인덱스
Toxin 스택 수
각 스택의 남은 피해량
각 스택의 남은 지속시간
```

Toxin 상태가 추가, 소모, 만료, 전염될 때 NPC netUpdate가 발생하도록 처리했다.

## 주요 수정 파일

이번 수정에서 주로 변경된 파일:

```text
Skills/LeveledSkillRegistry.cs
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Globals/LeveledGlobalNPC.cs
Globals/LeveledGlobalProjectile.cs
Projectiles/ShootingStarMeteorProjectile.cs
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

## 빌드 확인

코드 변경 직후에는 `dotnet build --no-restore` 기준으로 C# 컴파일 성공, 경고 0개, 오류 0개를 확인했다.

```text
dotnet build --no-restore
```

코드 변경 직후 결과:

```text
C# 컴파일: 성공
경고: 0
오류: 0
```

문서 정리 후 재확인 시에는 DLL 생성까지 진행된 뒤 `.tmod` 패키징 단계에서 실패했다.

```text
C# DLL 생성: 성공
.tmod 패키징: 실패
```

실패 원인:

```text
tModLoader가 LeveledReturn.tmod 파일을 사용 중이라 패키징 파일을 덮어쓸 수 없음
```

tModLoader를 종료하거나 게임 안에서 모드를 비활성화한 뒤 다시 빌드하면 패키징까지 진행될 것으로 본다.
## 2026-06-30

이번 대화에서는 2차 직업 전투 체감, 범위 표시, 액티브 스킬 UI, 강화 시각 효과, 일부 쿨다운과 중첩 제한을 조정했다.

## 범위 표시와 UI 레이어

Berserker와 Marksman의 전투 거리 보너스 범위를 게임 화면에 표시하도록 정리했다.

```text
Berserker 내부 원: 120px
Berserker 외부 원: 300px
Marksman 내부 원: MarksmanDistanceBonusStart
Marksman 외부 원: MarksmanDistanceBonusEnd
```

범위 원이 인벤토리, 미니맵, 체력바 등 UI 위에 올라오는 문제가 있어 `ModifyInterfaceLayers`에서 범위 표시 레이어를 가장 아래에 삽입하도록 바꿨다.

## 액티브 스킬 아이콘과 쿨다운 표시

액티브 스킬 아이콘 위치를 경험치 바 오른쪽으로 이동했다.

일부 직업의 스킬 아이콘이 검게 보이거나 쿨다운 오버레이가 비정상적으로 보일 가능성을 줄이기 위해 아이템 텍스처 로딩과 프레임 처리를 보강했다.

```text
Main.instance.LoadItem(itemId)
TextureAssets.Item[itemId]
Main.itemAnimations[itemId]?.GetFrame(icon) ?? icon.Frame()
```

쿨다운 오버레이는 남은 쿨다운과 전체 쿨다운이 모두 0보다 클 때만 그리도록 방어 조건을 추가했다.

## Archmage 조정

Mana Shield Recharge 쿨다운을 30초로 늘렸다.

```csharp
public const int ArchmageShieldRechargeCooldownTicks = 1800;
```

## Berserker 조정

Blood Rage 누적 방식은 “한 번의 휘두름” 판정 대신 내부 쿨다운 방식으로 정리했다.

```text
조건: DamageClass.Melee 피해 적중
True Melee 제한: 제거
Blood Rage 중첩 내부 쿨다운: 15틱
Blood Rage 감소 대기시간: 300틱
```

Blood Rage 흡혈은 기본 흡혈 + 강화 흡혈 구조로 바꿨다.

```text
기본 흡혈: 근접 피해의 1%
Blood Rage 100% 추가 흡혈: +2%
Blood Pact 최대 위력 추가 흡혈: +5%
최대 흡혈: 8%
```

Blood Pact 지속 중 강화 상태가 명확히 보이도록 붉은 dust burst, 붉은 조명, 플레이어 색상 강조, fullBright를 추가했다.

## Marksman 조정

Marksman 거리 보너스 범위를 Berserker처럼 화면에 표시했다.

Evade 성공 후 강화 상태가 잘 보이도록 GoldFlame dust burst, 금색 조명, 플레이어 색상 강조, fullBright를 추가했다.

## Shooting Star 조정

5번째 공격마다 떨어지는 별똥별 투사체가 지형에 막히지 않도록 `tileCollide = false`를 `AI()`에서도 고정했다.

5번째 공격 예고 UI를 추가했다.

```text
표시 위치: 플레이어 머리 위
표시 아이콘: Musket Ball
표시 개수: 현재 별똥별 카운터 1~4개
4개 표시 시 다음 유효 공격에 별똥별 발동
```

카운터가 15초 동안 소모되거나 갱신되지 않으면 사라지도록 만료 타이머를 추가했다.

```csharp
public const int ShootingStarMeteorHitExpireTicks = 900;
```

머스킷볼 뒤의 반투명 검정 배경은 제거하고 아이콘 크기를 16px로 키웠다.

## Wraith 조정

Mana Infusion 잔여 강화 공격 표시가 보이지 않는 문제를 수정했다.

```text
표시 위치: 플레이어 머리 위
표시 아이콘: Mana Crystal
표시 개수: ManaInfusionCharges
아이콘 크기: 16px
배경: 없음
텍스처 로딩: Main.instance.LoadItem(ItemID.ManaCrystal)
```

## Venomancer 조정

다중 투사체 무기로 Toxin이 한 번에 여러 중첩 쌓이는 문제가 있어 Toxin 적용에도 내부 쿨다운을 추가했다.

```csharp
public const int VenomancerToxinApplyCooldownTicks = 15;
```

```text
Venomancer + Rogue 피해 + 유효 대상 + Toxin 적용 쿨다운 0
→ Toxin 1회 적용
→ 15틱 동안 추가 Toxin 적용 차단
```

## Swarm Lord / Punisher 시각 효과 강화

Swarm Lord와 Punisher 강화 효과의 전투 중 가시성을 높였다.

```text
Swarm Lord: Hive Mind 중 초록 조명 강화, JungleSpore dust 증가, fullBright
Punisher: Punishment 중 붉은 조명 강화, Blood dust 증가, fullBright
```

공통 dust 생성은 플레이어 중심에서 바깥 방향으로 퍼지도록 `SpawnPlayerEmpowerDust` helper로 정리했다.

## 주요 수정 파일

```text
ModPlayers/LeveledPlayer.cs
Systems/LeveledUISystem.cs
Globals/LeveledGlobalProjectile.cs
Projectiles/ShootingStarMeteorProjectile.cs
```

## 빌드 확인

각 주요 변경 후 `dotnet build`로 확인했다.

```text
C# 컴파일 및 DLL 생성: 성공
.tmod 패키징: 실패
```

패키징 실패 원인은 실행 중인 tModLoader가 `tModLoader/Mods/LeveledReturn.tmod` 파일을 점유하고 있기 때문이다.

## 2026-06-30

이번 기록은 퍼블리싱된 현재 코드 상태를 다시 확인하고, 실제 빌드 결과와 함께 정리한 내용이다.

## 퍼블리싱 메타데이터

`build.txt` 기준 현재 퍼블리싱 정보는 다음과 같다.

```text
displayName = TerraStory
author = HappySnupy
version = 0.1
weakReferences = CalamityMod
```

모드 내부 네임스페이스와 코드 이름은 아직 `LeveledReturn`을 유지하고 있으며, 워크숍/표시 이름만 TerraStory로 공개되는 구조다.

## NPC 레벨과 경험치

NPC 레벨은 주변 플레이어 레벨을 기준으로 굴린다.

```text
일반 NPC 기준 플레이어 탐색 범위: 200타일
레벨 오프셋: 기준 레벨 -3 ~ +2
최소 레벨: 1
보스/보스 파츠: 모든 활성 플레이어 중 최고 레벨 기준
```

보스 파츠나 같은 타입의 보스 NPC는 이미 적용된 레벨을 공유하도록 처리되어, 다중 부위 보스에서 부위마다 레벨이 따로 흔들리지 않게 했다.

현재 NPC 스케일링:

```text
일반 NPC 체력: 레벨당 +2.5%
일반 NPC 공격력: 레벨당 +1.5%
일반 NPC 방어력: 레벨 / 4 추가
하드모드 일반 NPC 체력: 추가 1.5배
하드모드 일반 NPC 공격력: 추가 1.25배
보스 체력: 레벨당 +0.5%
보스 공격력: 추가 보정 없음
Calamity Aquatic Scourge 계열: 스탯 스케일링 제외
```

경험치는 레벨 보정 이후 수치가 아니라 원본 NPC 스탯 기준으로 계산한다.

```text
처치 경험치 = 원본 lifeMax * 0.15 + 원본 damage + 원본 defense * 2
보스 첫 처치: 기본 경험치 5배
보스 반복 처치: 기본 경험치 20%
일반 NPC 팀 경험치 공유 범위: 200타일
```

보스 경험치는 팀이 있는 경우 해당 보스와 상호작용한 팀원에게 지급하고, 일반 NPC 경험치는 같은 팀의 근처 생존 플레이어에게 공유한다.

## 전직과 스킬 구조

현재 전직 구조는 1차 전직 5종, 2차 전직 10종으로 정리되어 있다.

```text
1차 전직 요구 레벨: 30
2차 전직 요구 레벨: 60
장착 패시브 슬롯: 3
장착 액티브 슬롯: 1
액티브 사용 키: O
스탯 창 토글 키: P
```

2차 직업별 기본 능력은 `LeveledSkillType.Base`로 분리되어 패시브 슬롯을 차지하지 않는다. 실제 선택형 스킬은 액티브 중심으로 구성되어 있다.

```text
Guardian: Guardian Shield
Berserker: Blood Pact
Archmage: Mana Shield Recharge
Blood Mage: Blood Stasis
Shooting Star: Star Dash
Marksman: Evade
Swarm Lord: Hive Mind
Punisher: Punishment
Wraith: Mana Infusion
Venomancer: Venom Pulse
```

## 2차 직업 밸런스 기준

현재 퍼블리싱 코드 기준 주요 수치는 다음과 같다.

```text
Guardian: 최대 체력 +50%, 방어력 +25%, 피해량 0.75배
Guardian Shield: 방어력 * 5 보호막, 30초 지속, 45초 쿨다운, 받는 피해 20% 감소
Berserker: 최대 체력 +25%, 근접 피해 +15%, 근접 공속 +15%, 받는 피해 +20%
Blood Rage: 최대 100, 일반 +5, 보스 +8, 5초 후 초당 30 감소
Blood Pact: 10초 지속, 30초 쿨다운, 최대 체력 50% 소모 기준 피해 +25%, 공속 +20%, 흡혈 +5%
Archmage: 최대 체력 50%, 최대 마나 +20%, 최대 마나 25당 마법 피해 +1%
Blood Mage: 마법 피해 0.9배, 받는 피해 1.5배, 마나 비용을 1.2배 체력 비용으로 대체
Blood Mage 흡혈: 마법 피해의 1.5%를 3초에 걸쳐 회복
Shooting Star: 원거리 피해 0.9배, 원거리 공속 +30%, 이동 속도 +10%, 5번째 적중마다 직전 피해 30% 별똥별
Marksman: 원거리 치명타 +10%, 치명타 피해 +20%, 거리 보너스 최대 피해 +15%, 표식 폭발 20%
Swarm Lord: 소환 슬롯 +2, 소환 피해 -15%, 사용 슬롯당 피해 +2%, 최대 +24%
Punisher: 소환 피해 +10%, 채찍 피해 +15%, 채찍 공속 +20%, 채찍 사거리 +15%
Wraith: 최대 체력 70%, 이동 속도 +20%, 투사체 속도 +15%, 최대 마나 +10%
Mana Infusion: 5회 충전, 15초 지속, 45초 쿨다운, 현재 마나 20% 소모, 최대 흡혈 10%
Venomancer: 직접 피해 0.8배, 스텔스 회복 1.15배, Toxin 5초 동안 피해의 20%, 최대 5스택
Venom Pulse: 남은 Toxin 피해의 110% 즉시 피해, 30초 쿨다운
```

## UI와 전투 표시

커스텀 리소스 UI는 바닐라 리소스 바 레이어 앞에 삽입된다.

```text
체력 바
마나 바
경험치 바
장착 액티브 스킬 아이콘과 쿨다운 오버레이
Sorcerer 마나 부족 피해 보너스 게이지
Warrior 흡혈 쿨다운 게이지
Guardian 보호막 게이지
Berserker Blood Rage 게이지
Archmage 체력/마나 보호막 분할 바
Blood Mage 혈마법 상태 바
```

전투 중 표시 레이어는 게임 월드 좌표 기준으로 그린다.

```text
Berserker 근접 거리 보너스 범위
Marksman 거리 보너스 범위
Marksman 표식 스택
Shooting Star 별똥별 카운터
Wraith Mana Infusion 충전 수
Venomancer Toxin 스택
```

스탯/전직 패널은 `P` 키로 열고 닫으며, 리소스 바는 마우스로 드래그해 위치를 조정할 수 있다.

## 멀티플레이 동기화

진행 상태와 전투 상태를 별도 패킷으로 분리했다.

```text
진행 상태: 레벨, 경험치, 스탯 포인트, 스탯, 1차/2차 직업, 해금/장착 스킬, 보스 처치 기록
전투 상태: 보호막, Blood Rage, 직업 액티브 쿨다운, 표식/충전/독 상태 등
요청 패킷: 스탯 투자, 전직, 패시브 토글, 액티브 장착, 액티브 사용
보고 패킷: NPC 적중, 투사체 적중, 흡수 상태, Evade 발동
```

클라이언트에서 발생할 수 있는 공격 판정은 서버에 보고하고, 서버 기준으로 Toxin, Mana Infusion, Blood Rage, Marksman/Shooting Star 효과를 확정하는 방향으로 정리되어 있다. 패킷 파싱은 `IOException`을 잡아 잘못된 패킷을 무시하도록 방어 처리했다.

## 로컬라이징

UI, 직업 이름, 직업 설명, 스킬 이름, 스킬 설명은 영어/한국어 hjson 파일로 분리되어 있다.

```text
Localization/en-US_Mods.LeveledReturn.hjson
Localization/ko-KR_Mods.LeveledReturn.hjson
```

스킬 텍스트는 다음 키 구조를 따른다.

```text
Mods.LeveledReturn.Skills.{Key}.DisplayName
Mods.LeveledReturn.Skills.{Key}.Description
Mods.LeveledReturn.UI.{Key}
```

## 빌드 확인

현재 코드 기준으로 `dotnet build --no-restore`를 실행했다.

```text
dotnet build --no-restore
```

결과:

```text
C# DLL 생성: 성공
.tmod 패키징: 실패
경고: Image loading failed: unknown image type
오류: TML003
```

패키징 실패 원인:

```text
tModLoader가 C:\Users\HappySnupy\OneDrive\문서\My Games\Terraria\tModLoader\Mods\LeveledReturn.tmod 파일을 사용 중이라 새 .tmod 파일을 만들 수 없음
```

코드 컴파일과 DLL 생성은 통과했으므로, 현재 실패는 소스 컴파일 오류가 아니라 실행 중인 tModLoader의 파일 잠금 문제로 본다. tModLoader를 종료하거나 게임 안에서 모드를 비활성화한 뒤 다시 빌드하면 패키징까지 진행될 가능성이 높다.
