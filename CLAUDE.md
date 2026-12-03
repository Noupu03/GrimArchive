# GrimArchive_Prototype

Unity 2D 탑다운 던전 크롤러 프로토타입. VContainer(DI) + Haare 프레임워크 기반으로 점진적 리팩토링 중.

## 대화 언어

**항상 한국어로 대답한다.** 코드/커밋 메시지/문서뿐 아니라 채팅 응답(설명, 요약, 작업 완료 보고 등)도
전부 기본값이 한국어 — "긴 기술 요약이라서", "큰 작업을 마친 뒤의 최종 요약이라서" 같은 예외를 두지
않는다. 사용자가 영어로 말을 걸면 그 턴만 맞춰 영어로 답하고, 다음 턴부터는 다시 한국어로 돌아간다.

## 작업 방식

기획 문서를 구현할 때 애매하거나 모호한 부분(수치 임계값이 명시 안 됨, 기존 코드 구조와 충돌,
구현 범위가 여러 갈래로 갈릴 수 있음 등)이 나오면 임의로 판단하고 넘어가지 말고 **반드시 사용자에게
먼저 질문한다.** 특히 다음 경우는 질문 우선:
- 문서가 수치/기준을 명시하지 않아 판단 근거를 새로 만들어야 하는 경우
- 기존 코드의 동작 방식(예: 특정 필드가 항상 즉시 갱신되는 것)을 문서 요구사항이 바꿔야 하는 경우
- 구현 범위가 "최소 스텁"과 "전체 리팩토링" 등으로 크게 갈리는 경우

## 대표 가중치 3종 시스템 (이해도 / 위험도 / 흥미도)

### 배경

인류 AI가 던전 내 대상/위치를 판단하는 핵심 값 3종을 구현한다. 근거 문서 2개(`Assets/문서/공식문서/가중치 관련/`):

- `GrimArchive_대표_가중치_3종_시스템_문서_v3.docx.md` — 배경/설계 의도 (구현 대상 아님, 판단 기준 참고용)
- `GrimArchive_대표가중치_연산공식_v0.7_양식정리.docx (1).md` — **실제 구현 대상**, 25개 장. "(1)"이
  최신 개정판(15/16/24장 세 곳만 원본과 다름).

구현 현황(장별 태그: ✅구현/🔶부분·수치만/❌미구현, 애매했던 부분의 판단 근거)은
`Assets/문서/구현현황/구현중/가중치_구현현황_2026-07-20.txt`(가장 최신본 — 같은 폴더의
`가중치_수정예정_2026-07-20.txt`도 같이 볼 것. 이전 버전들은 `구현현황/지난거/`에
이력으로만 남아있음)에 연산공식 문서 순서 그대로 기록되어 있고, 문서 맨 위에 "다음 우선순위 구현
후보" 섹션도 있다. 이 시스템을 다시 손댈 때는 그 문서를 먼저 확인할 것 — 매번 새로 조사하지 말고
이 문서를 갱신하는 방식으로 유지보수한다(날짜가 바뀌면 새 파일을 만들고 이전 파일을 `지난거/`로
옮기는 것이 지금까지의 관례).

### 핵심 설계 전제

이 프로토타입에는 아직 정식 "웨이브"/"던전 재입장" 게임 루프가 없지만, **파티 시스템**
(`Assets/Script/Unit/Party/Party.cs`, 2026-07-08)이 그 전제를 부분적으로 메운 상태다.
`WaveSpawner.SpawnWave()`가 몬스터 웨이브와 함께 인류 파티를 스폰하고, `GameSession.
CheckPartyWaveState()`가 유닛이 죽을 때마다 그 파티의 전멸/웨이브클리어 여부를 판정해서 6장(생존자
전역 반영)·13장(전멸 위험도)을 실제로 트리거한다 — "웨이브 클리어 시점 생존자"를 문서의 "생존/후퇴/
도주 성공 유닛"의 근사치로 쓴다. 다만 같은 `Party` 인스턴스가 여러 웨이브에 걸쳐 재사용되며 기억을
유지하는 흐름(5-2장)은 이 샘플 범위 밖 — `WaveSpawner`가 스폰마다 새 `Party`를 만든다.

`HumanKnowledgeBase.OnWaveEnd(survivors)`는 여전히 외부에서 명시적으로 호출 가능한 공개 API로도
남아있다 — 진짜 웨이브 루프가 생기면 그 종료 지점에서 이 API를 직접 호출해도 되고, 지금처럼
파티 전멸 판정에서 간접 호출돼도 된다.

다른 문서에 위임된 부분(지도 기록/저장 문서, 도감 문서, 전투 연산 문서, 소리/전파 문서, 기억/
네메시스 문서, 레벨 구조 미정 — 문서 자체가 "정확한 공식은 OOO 문서에서 작성한다"고 명시)은 그
문서들이 아직 없으므로 가장 단순하고 합리적인 기본값으로 스텁 구현했다.

### 파일 구조

```
Assets/Script/Unit/Weight/
  WeightEnums.cs          — WeightType/InfoType/MentalErrorState/EventId/DangerStage/InterestStage
  WeightEventTable.cs     — EventId → (이해도Δ, 위험도Δ), weight_events.json 로더
  PersonalWeightRecord.cs — 유닛 개인이 대상별로 들고 있는 임시 기록
  IncidentLog.cs          — 이벤트 발생 기록 (6장 중복 제거/병합의 입력)
  SpeciesWeightState.cs   — 종별/개별 누적값, 특수행동 누적 상한
  HumanKnowledgeBase.cs   — 전역 레지스트리 (순수 C#, VContainer Register<T>().AsSelf())
  PersonalMapKnowledge.cs — 인류 개인 지도 기록 (15~21장: 타일/오브젝트/방 위험도·흥미도, Human.personalMap)
  WeightMath.cs           — 순수 계산 함수 모음 (부수효과 없음, 테스트 용이)
Assets/Script/Unit/Party/
  Party.cs                — Id/Name/Members/WaveMonsters/WaveEnded, IsWiped/IsWaveCleared/GetSurvivors
Assets/Script/Map/
  InteractableObject.cs   — 루팅/시체/전멸흔적 오브젝트 엔티티 (Tags로 구분: Loot/Corpse/WipeoutTrace)
Assets/Data/weight_events.json      — 3장 이벤트 표 데이터
Assets/Data/units.json              — 유닛별 stats + weight(이해도/위험도 5필드) + visual 블록
Assets/Tests/WeightSystemTests.cs   — 문서에 나온 숫자 예시를 그대로 고정한 단위 테스트
```

`Unit.cs`에 `personalWeights`/`isSpecialUnit`/`isInterestTarget`/`baseInterest`/`baseDanger`/
`heavyHitThreshold`/`lastAttacker` 필드가 있고, `GameCompositionRoot.cs`에 `HumanKnowledgeBase`가
순수 C# 싱글턴으로 등록돼 있다. 자동 연결된 이벤트는 이제 "직접 경험(SELF)" 계층을 넘어 상당히
넓다 — 피격/처치(`UnitFunction`/`GameSession.RemoveDeadUnit`), 오브젝트 발견/회수(`InteractableObject`
+ `UnitFunction.CastRay`), 파티 전멸/웨이브클리어(`GameSession.CheckPartyWaveState`), 시체·전멸흔적
발견(같은 `CastRay` 지점, `InteractableObject.Tags`로 분기)까지 자동으로 돈다. **간접 파악(소리/전파)**은
2026-07-31 07_전파·소리·간접입력 시스템 구현으로 발동 지점이 생겼고, 2026-08-05에 E_HIT_HEAVY_INDIRECT
(`PropagationSystem.TryConfirmIndirectHit`, `TacticalFSMState.SoundAreaApproach`가 호출)/
E_MONSTER_KILL_INDIRECT(`PropagationSystem.OnMonsterCorpseDiscovered`, `UnitFunction.CastRay`의 몬스터
시체 발견 지점이 호출)를 실제 소리·시체 확인 결과와 연결하는 마지막 배선까지 끝났다(아래
"전파·소리·간접입력 시스템" 섹션 참고). 여전히 막힌 것은 **버프/디버프/소환**, **함정/방어건물**,
**오브젝트 "조사" 단계** 등 "이벤트를 발생시킬 하위 게임 시스템 자체가 없는" 경우들 — 최신 구현현황
문서의 "다음 우선순위" 섹션 참고.

### 다음에 이 시스템을 확장할 때

1. `Assets/문서/구현현황/구현중/가중치_구현현황_2026-07-20.txt`(또는 그 이후 최신본) 맨 위 "다음 우선순위
   구현 후보" 섹션부터 확인 — 작업량 순으로 이미 정리돼 있다.
2. 새로 구현/연결한 게 있으면 그 문서를 직접 갱신한다(장별 태그 업데이트 + 전체 집계 수정). 날짜가
   많이 지났거나 대규모로 갱신했다면 새 날짜의 파일을 만들고 이전 파일은 `구현현황/지난거/`로 옮긴다.
3. 소리/전파 이벤트 발생 지점은 이제 `Assets/Script/Unit/Propagation/PropagationSystem.cs`에 있다 —
   소리 확인 결과를 `HumanKnowledgeBase.RecordEvent(..., InfoType.Indirect)`로 잇는 마지막 연결(위
   문단 참고)만 아직 비어있다.

## 시야-인지-반응 시스템 (시야 범위 / 인지 판정 / 정보 실패 처리)

### 배경

유닛이 대상을 보고 인지하고 그 결과에 따라 행동을 바꾸는 판단 구조. 근거 문서
(`Assets/문서/공식문서/시야인지반응/`): `00_...상위구조`(구현 대상 아님, 문서 패키지 전체 지도),
`01_...개념`+`01-A_...연산공식`(시야 범위/인지 범위/가시성, 실제 구현 대상), `02_인지·정보판정·
실패처리_시스템_v0.2`(인지 판정 확률/정신력 보정/수상한 타일/공격자 정체 인지 등, 실제 구현 대상 —
00장이 예고한 "02_개념"+"02-A_연산공식" 두 문서가 하나로 합쳐져 실제 전달됨). `03_탐색반응·경계·조사·
함정대응_시스템`(경계/조사/함정대응/보호포메이션 등, 실제 구현 대상 — 아래 별도 안내 참고)과
`07_전파·소리·간접입력`(전파/소리/공격방향 간접입력, 2026-07-31 구현 — 아래 "전파·소리·간접입력
시스템" 섹션 참고)도 이미 존재한다. 00장 상위구조 문서는 이 전파·소리 문서를 "08_전파·소리"로
표기하지만 실제 폴더 파일명은 "07_..."이다(리네이밍 드리프트로 추정, 가리키는 대상은 동일). 04(탐색
반응·경계 확장)/05-A(은신·가시성 세부산식)/06(전투반응·기습)/09(명령·리더)/10(목표설정·경로) 문서는
여전히 없다.

구현 현황은 `Assets/문서/구현현황/구현중/시야인지반응_구현현황_2026-08-05.txt`(01/01-A/02문서 —
가장 최신본, 이전 버전은 `구현현황/지난거/`)에 장별로 기록돼 있고, 맨 위에 "다음 우선순위 구현 후보"와
"사용자 확인이 필요했던 판단" 섹션이 있다 — 가중치 시스템과 동일한 관례로 유지보수한다(다시 손댈 때
이 문서부터 확인, 새로 구현/갱신하면 이 문서를 직접 갱신, 대규모 갱신 시 새 날짜 파일 + 이전 파일
`지난거/` 이동). 03문서(탐색반응·경계·조사·함정대응)는 별도 `시야인지반응_03_구현현황_2026-07-27.txt`
(또는 그 이후 최신본)에 장별로 기록된다 — 03과 01/01-A/02/07은 서로 다른 구현현황 파일로 관리된다.

### 파일 구조

```
Assets/Script/Unit/Vision/
  VisionEnums.cs      — VisionDirectionReason(01-A) + PerceptionOutcome/MentalTier/PerceptionReactionCandidate(02)
  VisionMath.cs        — 01/01-A 순수 계산 함수 + ResolveObjectVisibility(02 6장)
  PerceptionMath.cs    — 02문서 순수 계산 함수(감지 보정/정신력 6단계/확률표/수상한 타일·간접 인지 상수)
  PerceptionRecord.cs  — 대상별 지속 인지 상태(Outcome/WasInRange/PendingSuspiciousInvestigation)
Assets/Script/Unit/Propagation/ — 07_전파·소리·간접입력(아래 별도 섹션 참고)
Assets/Tests/
  VisionSystemTests.cs        — 01/01-A 숫자 예시 고정 테스트
  PerceptionSystemTests.cs    — 02문서 숫자 예시 고정 테스트
  PropagationSystemTests.cs   — 07/07-A 숫자 예시 고정 테스트
```

`Unit.cs`에 `spotting`/`stealth`/`baseVisibility`/`attackVisibilityBoostTimer`(01-A) +
`perceptionRecords`/`IsAlert`/`CanPerceive`/`GetMentalVisibilityCorrection`(02) 필드/프로퍼티가
있다. `UnitFunction.CastRay`/`UpdateFOV`가 매 턴 시야·인지 범위를 계산하고, 인지 판정은 트리거
시점(최초 진입/재진입/완전 차단 후 재등장/수상한 타일 2칸 재접근/피격 시)에만 확률표를 다시 굴려
`perceptionRecords`에 지속 저장한다(매 턴 반복 재판정 아님 — 02문서 4장). 공격자 정체 인지 게이팅
(`IsAttackerIdentified`/`ForceReidentifyAttacker`)은 피격 즉시 공격자를 알던 예전 동작을 대체해,
인지 판정 성공 시에만 정체 기반 가중치 이벤트를 기록한다.

**적을 AccuratePerception으로 인지한 시점의 개인 지식 기록(목격 위치·방 확인 유닛·보스방 승격·"아는 공격범위" 게이트)은
`UnitFunction.RecordSpottedEnemyKnowledge`가 담당한다**(`ProcessTile`의 `AddPersonalSpottedEnemy` 바로 뒤에서 호출,
2026-10-02). 예전엔 `IVisionTileHandler`/`UnitPerceptionHandler` 등 핸들러 3종에 있었지만 2026-07-24부터 호출이 끊긴 죽은
코드였고 같은 날 삭제했다 — 인지 시점에 기록할 새 지식이 생기면 핸들러를 부활시키지 말고 이 메서드(또는 `ProcessTile`)에
넣을 것. 기능이 "호출되는지"는 `PersonalMapKnowledge` 메서드를 직접 부르는 테스트로는 증명되지 않는다 — 진입점
테스트(`WeightSystemTests`의 `SpottedEnemy_*`)로 확인한다.

### 다음에 이 시스템을 확장할 때

1. `Assets/문서/구현현황/구현중/시야인지반응_구현현황_2026-08-05.txt`(또는 그 이후 최신본) 맨 위
   "이번 반영 내역" → "이전 이력" → "다음 우선순위 구현 후보" 순으로 확인.
2. 새로 구현/연결한 게 있으면 그 문서를 직접 갱신한다(장별 태그 업데이트 + 전체 집계 수정). 대규모
   갱신이면 새 날짜 파일을 만들고 이전 파일은 `구현현황/지난거/`로 옮긴다.
3. 04(탐색반응·경계 확장)/06(전투반응·기습)/09(명령·리더)/10(목표설정·경로) 문서가 생기면 그 문서가
   담당하는 후보(반응 후보 실제 선택·실행, 수상한 타일 실제 이동, 공격 형태별 방향 정보 세부, 전투
   중 소리 기반 새 타겟 탐색, 09-A 11장 합류 5초 초과 처리)를 그 시점에 연결. 시야 방향 전환 후보와
   간접 인지(소리) 발생 지점은 07 구현으로 이미 연결됐다(아래 섹션 참고).

## 전파·소리·간접입력 시스템 (전파 / 소리 / 공격 방향 간접입력)

### 배경

유닛이 직접 인지하지 못한 정보(전파·소리·공격 방향)를 얻는 구조. 근거 문서
(`Assets/문서/공식문서/시야인지반응/`): `07_전파·소리·간접입력_개념_v0.2`(개념, 실제 구현 대상),
`07_A_...연산공식_v0.2`(연산공식, 실제 구현 대상). 2026-07-31에 구현했고, 기존 03문서(탐색반응·경계·
조사·함정대응)가 "07 문서 부재"로 근사 처리해뒀던 지점들(파티원 사망 재전파, 함정/코어 발견 공유,
보호 포메이션 참여 트리거)도 이때 실제 구현으로 교체됐다.

구현 현황은 `Assets/문서/구현현황/구현중/시야인지반응_구현현황_2026-08-05.txt`(01/01-A/02문서와 같은
파일 — 07문서 전용 섹션이 그 안에 있다)에 기록돼 있다. 다시 손댈 때는 그 문서의 "07문서 장별 구현
현황"/"03문서 근사치 교체 내역"/"다음 우선순위" 섹션부터 확인할 것.

### 파일 구조

```
Assets/Script/Unit/Propagation/
  PropagationEnums.cs      — SoundType(6종: 이동/공격실행/피격발생공격음/피격비명/사망/함정작동)
                              + AttackShape(근접/투사체/광역)
  PropagationMath.cs       — 07-A 순수 계산 함수(공간판정/거리BFS/전파범위/소리범위/감지범위/추정지역/
                              소리우선순위/유효시간/합류판정)
  PropagatedInfoRecord.cs  — PropagatedInfoRecord(전파정보)/PendingSoundReaction(일시간접입력)/
                              PendingAttackDirection(17장)
  JoinCombatWaitState.cs   — 07-A 9장 전투 합류 대기 하위 상태
  PropagationSystem.cs     — 부수효과 있는 호출부(소리 발생 시 즉시 범위 스캔+R3 통지/UniTask 유예
                              타이머/전파 조건/합류 판정/상호작용 정보 전파) — PartyDeathSystem과 동일 성격
Assets/Script/Unit/Core/PropagationComponent.cs — 유닛별 저장소(PerceptionComponent와 동일 패턴)
Assets/Tests/PropagationSystemTests.cs — 07/07-A 숫자 예시 고정 테스트 + PropagationSystem 통합 테스트
```

`Unit.cs`에 `Propagation`(컴포넌트 접근 프로퍼티) + `Human.currentJoinCombatWait` 필드가 있다. 소리
이벤트는 `UnitFunction.Move()`(이동음)/`SkillAction.BeginAttackCast`(공격실행음)/`UnitFunction.
RecordHitWeightEvent`(피격발생공격음·피격비명)/`GameSession.RemoveDeadUnit`(사망음)/`TacticalFSMState.
TrapPass`(함정작동음)에서 발생한다. **2026-08-05 재설계(사용자 피드백)**: 예전엔 `EmitSound`가 소리를
5초짜리 `_activeSounds` 목록에 넣어두고 모든 인류가 0.1초 틱마다 그 목록을 훑는 폴링 방식이었는데,
이러면 "소리 자체가 5초 동안 월드에 남아있다가 나중에 범위 안으로 걸어 들어온 유닛까지 뒤늦게
주워듣는" 문제가 있었다(07-A 7-3장의 "일반 소리 유효시간 5초"는 소리의 수명이 아니라 그 순간 감지한
인류 개인의 확인 행동 시작 유예시간이었음). 지금은 `EmitSound`가 호출된 그 자리에서 범위 스캔까지
끝내고, 그 순간 조건을 만족한 인류에게만 R3 `Subject`(`PropagationSystem.OnSoundPerceived`)로
통지한다 — 나중에 들어온 유닛은 그 사건 자체를 못 받는다. 5초 유예시간은 통지받은 인류 각자의
`PendingSound`에 대해 `UniTask.Delay` 타이머(`ExpireAfterDelay`)로 개별 적용된다(다른 시스템의 틱
호출 유무에 기대지 않는 명시적 만료). `UnitFunction.OnUpdate`의 반복 폴링(`TickSoundPerception`)은
삭제됐다. `EmitSound`의 범위 스캔은 `session.units` 전체 대신 `PropagationSystem`의
`(층, roomId)` → 인류 인덱스(`_humansByRoom`)만 훑는다 — `GameSession.RegisterUnitPos`/
`UnregisterUnitPos`(스폰/이동/사망 시 이미 호출되는 기존 유닛 그리드 관리 지점)가 이 인덱스도
함께 유지해줘서 별도 폴링이 필요 없다. 최종 거리 판정은 여전히 `Vector2Int.Distance` 좌표 수학
그대로다(공간 분할은 스캔 후보를 줄이는 역할이지 거리 계산 자체를 대체하지 않음).
반응은 기존 `AlertSearchState`를 확장해 재사용한다(`IsSoundResponse` 등 필드 추가 — 03문서가 이미
`IsDeathSearch`로 같은 방식을 썼던 전례를 따름). 전투 진입 시 위험도 2단계 이상 + 비근거리(>2칸)면
`TacticalBehaviorType.JoinCombatWait`(신규, Panic 바로 다음 우선순위)로 즉시 전투 대신 합류 대기를
거친다 — `CombatFSMState.GetPriority`가 진입점.
E_HIT_HEAVY_INDIRECT/E_MONSTER_KILL_INDIRECT 연결(2026-08-05)은 `PropagationSystem.
TryConfirmIndirectHit`(`TacticalFSMState.SoundAreaApproach`의 인지 판정 시점에서 호출)와
`PropagationSystem.OnMonsterCorpseDiscovered`(`UnitFunction.CastRay`의 몬스터 시체 발견 지점에서
호출)가 담당한다 — `HumanKnowledgeBase.RecordEventByKey`(target Unit 대신 스냅샷 키를 직접 받는
경로, `RecordEvent`가 이제 이 메서드의 얇은 래퍼)가 죽어서 Destroy된 몬스터도 안전하게 기록할 수
있게 한다. 검증을 돕는 임시 시각화(`PropagationDebugVisualizer` — 전파 범위 원 + `OnSoundPerceived`
구독 기반 소리 발생 위치 짧은 표시, `GameSession`이 `ThreatTileRenderer`와 동일하게 매 프레임 호출,
`DebugInfoPanel`의 "시야 표시" 토글과 동일한 방식으로 우측 상단 OnGUI 버튼으로 켜고 끔)도 이때 함께
추가했다 — 실제 플레이 검증이 끝나면 지워도 되는 임시 코드다.

### 다음에 이 시스템을 확장할 때

1. `시야인지반응_구현현황_2026-08-05.txt`(또는 그 이후 최신본)의 "07문서 장별 구현 현황" → "다음
   우선순위 구현 후보" 순으로 확인.
2. 08(리더·명령)/09(목표·경로)/06(전투반응·기습)/함정 시스템 문서가 생기면 그 문서가 담당하는 부분
   (물리적 전파 이동, 합류 5초 초과 처리, 전투 중 소리 기반 새 타겟 탐색, 함정 피해·흔적 가중치 수치)을
   연결 — 지금은 전부 CLAUDE.md 관례대로 스텁.

## 새 데모 — 코어/문/명령 체계 전면 개편 (기초문서.md 피드백, 2026-08-22)

### 배경

`Assets/문서/공식문서/송성현구본훈데모/기초문서.md`(플레이테스트 피드백 4개: 첫 웨이브 시간/
디펜스-오펜스 자연스럽게/모든 곳에 코어/문도 방어건물)를 반영해 게임 루프 핵심 3곳을 갈아엎었다.
구현현황은 `Assets/문서/구현현황/구현중/새데모_구현현황_2026-08-22.txt`(장별 상세 + "다음 우선순위"
섹션) — 이 시스템을 다시 손댈 때는 그 문서부터 확인할 것(기존 가중치/시야인지반응 문서와 동일 관례).

### 핵심 변경 요약

> **⚠️ 2026-10-19 갱신 — 아래 "코어" 항목(체력 0 → 방 소유권 전환·반피 회복, 모든 방이 코어 보유, 플레이어의 코어 공격 명령, 웨이브 승리 = 코어 점령)은 코어 점령 설계명세서 v0.2로 대체됐다. 최신 규칙은 이 문서 맨 아래 "코어 · 점령" 섹션을 따를 것. 문 규칙·채널링 데미지·클릭 관례는 그대로 유효하다.**

- **코어**: 예전엔 1층 보스방에 1개, HP 없이 "인류 리더가 조사해서 회수"하는 웨이브 목표물
  (방 점령과 무관)이었다. 지금은 **모든 방(야생+점령된 방 전부, 0층 제외)이 항상 코어를 보유**하고
  체력제다 — `GameSession.SpawnAllRoomCores`가 시작 시 배치, `Room.CoreObjectId`/`CorePosition`으로
  추적. 코어 체력이 0이 되면 막타친 유닛 진영으로 그 방 소유권이 즉시 전환되고(`OffenseProcessor.
  OnCoreDestroyed` — 이제 이 메서드가 방 점령의 유일한 진입점, 예전 유닛 전멸/빈방 입성 기반 로직은
  전부 제거) 코어는 사라지지 않고 반피로 회복돼 계속 뺏고 뺏기는 대상으로 남는다.

  **⚠️ 자동 오브젝트(코어/문) 공격은 인류 전용 — 플레이어 몬스터는 절대 자동으로 하지 않는다**
  (2026-08-22 하드 룰로 확정). 최초 구현 당시 `TacticalBehaviorType.CoreAttack`은 "인류/몬스터
  공통"이었는데, 사용자 신고("이동 명령중이고 앞에 막힌게 없는데도 문 앞에서 멈춤" — 2*2 통로에
  일부러 남겨둔 마지막 상대 진영 문 하나를 플레이어 몬스터가 이동 중 자기 판단으로 발견하고 파괴를
  시도하다 막힌 것으로 추정)로 사용자가 명시적으로 확정했다: "플레이어 측 몬스터는 절대, 스스로
  문이나 코어를 파괴하려 시도해서는 안돼. 반드시 플레이어의 명령으로만 시도 하게. 자동 오브젝트
  공격은 오직 인류만의 로직이야." `TacticalFSMState.FindHostileRoomCore`도 `FindHostileExitDoor`와
  동일하게 `if (!(unit is Human)) return false;`로 인류 전용이 됐다 — 플레이어 몬스터가 코어/문을
  부수려면 **반드시** `PlayerCommandFSMState.ExecutePlayerAttackObject`(플레이어 우클릭 명령)를
  거쳐야 하고, 스스로 판단해서 공격하는 경로는 존재하지 않는다. 이 시스템을 다시 손댈 때 절대
  플레이어 몬스터용 자동 코어/문 공격 조건을 추가하지 말 것 — 필요하면 반드시 사용자에게 먼저
  확인한다.

  코어 공격은 `TacticalFSMState`의 `TacticalBehaviorType.CoreAttack`(인류 전용, 위 하드 룰 참고) +
  `UnitFunction.OnUpdate`의 채널링 데미지로 이뤄진다. 채널링 데미지는 2026-08-22부터 공격자의
  physicalAttack 스탯과 무관한 **고정 초당 비율**이다(사용자 요청 "공격 시도중인 유닛 마리 수 당
  추가" — `GameSession.CoreAttackDamagePerSecond`/`DoorSystem.DoorAttackDamagePerSecond`, 둘 다
  자리표시자 20) — 채널링 중인 유닛마다 독립적으로 이 값을 적용하므로 별도의 "인원 수 세기" 없이
  동시 공격 인원수만큼 자연히 합산된다. 같은 블록에서 채널링 중엔 항상 대상(코어/문) 방향으로
  `currentDir`을 매 프레임 갱신하고 `Generate.UpdateUnitSpriteForDirection`도 짝지어 호출한다
  (사용자 요청 "코어 공격 중일때는 코어를 바라보면서" — 처음엔 `currentDir`만 갱신하고 스프라이트
  갱신 호출이 빠져있어서 "여전히 부자연스럽다"는 후속 신고가 있었다, 2026-08-22 수정 — 자동 AI/
  플레이어 명령 두 경로 모두 이 공유 블록을 거치므로 자동 적용). **인류 웨이브의 승리
  조건도 "목표 방(보스방) 코어 파괴"로 바뀌었다** — 예전 "루팅 오브젝트 운반-탈출"(`HumanWaveManager`
  의 `DummyTargetState`) 메커니즘은 완전히 제거.
- **문**: 자동 배치(모든 방, 야생 포함)는 그대로지만 2026-08-22에 두 차례(체력/파괴 → 진영 기반
  개폐) 전면 개편됐다. 문은 이제 자신이 물리적으로 속한 방의 `Room.RoomFaction`을 "보유 진영"으로
  삼고(`DoorSystem.GetDoorOwnerFaction`, 코어 파괴로 방 소유권이 바뀌면 즉시 반영), **기본은 항상
  닫힘**이다. 원안은 진영별 색상 틴트(`OffenseProcessor.GetRoomOwnerColor`)도 있었지만, 방 바닥과
  같은 색으로 칠해져 문이 안 보이는 문제로 2026-08-22 후속 피드백("문색깔과 방 진영색이 동일해서
  아예 안 보여")에서 제거했다 — 문은 항상 기본 색(흰색)이고, 소유 진영은 클릭 시 뜨는 정보 패널
  (`BuildingControlPanel.ShowForObject`, 아래 참고)로 확인한다. 개폐 트리거는 2026-08-22에
  한 번 더 재조정됐다(사용자 요청 "1칸 접근시 열리는 형식이 아닌, 문 인접 칸에서 문에 접근 시도시
  열리는 방식으로") — 처음엔 문 타일 반경 1(3x3) 안에 보유 진영 유닛이 "존재"하면 열렸지만, 지금은
  `UnitFunction.Move`가 인접 칸에서 문 타일로 "넘어가려는 시도"를 하는 그 순간(`DoorSystem.
  NotifyApproachAttempt`, 이동 성공 여부 무관)에만 열리고 시도가 끊기면 다음 프레임에 다시 닫힌다
  (`DoorSystem.UpdateProcess`가 매 프레임 그 표시를 비움). 이건 순수 코스메틱이고, **실제 통행 가능
  여부는 `DoorSystem.IsBlockedByClosedDoor`가 항상 "문의 소유 진영 == 이동하려는 유닛의 진영"으로만
  판정**한다(단 2026-10-25부터 플레이어가 자기 진영 문을 클릭해 "열어 둔"(`InteractableObject.DoorManualOpen`) 문과 인류 문이 인류의 접근으로 자동으로 열린(`DoorAutoOpen`) 동안은 누구나 통과한다 — "코어 · 점령" 절의 문 제어·인류 문 자동 개폐 참고)
  (`UnitFunction.CanMove`/`AStarMovement.IsTileWalkable`이 직접 호출 — 문 타일은 더 이상
  `Tile.isStructureExist`를 건드리지 않는다). 다른 진영은 파괴(`InteractableObject.DoorHp`)해야만
  지나갈 수 있고, 파괴되면 재설치 전까지 아무나 통과 가능하며 재설치는
  `ObjectPlacementController.EnterDoorRepairMode`(원래 게이트 자리에만 가능)로만 할 수 있다. 옛
  "방 유닛 구성이 야생 제외 한 진영이 되면 영구히 열림" 규칙(`CloseAllDoorsForWaveStart`/
  `RefreshRoomGateStates`)은 완전히 폐기. **문 소유권은 방 점령과 분리**돼 있다(2026-08-22 후속
  피드백, 사용자 요청 "점령으로 인해서 문의 소유권을 바뀌지 않아. 부수고 다시 재설치하는게
  원칙임") — `InteractableObject.DoorOwnerFaction`(생성/재설치 시점에 고정)이 진실의 원천이고,
  `DoorSystem.GetDoorOwnerFaction`은 더 이상 `Room.RoomFaction`을 실시간 조회하지 않는다. 최초
  스폰(`SpawnDoors`)은 그 순간 방 소유 진영을 스냅샷하고, 파괴 후 재설치(`RebuildDoorAt`)는 항상
  `FactionType.Player`로 고정된다(재설치는 `ObjectPlacementController`를 통해 플레이어만
  실행하므로). 코어는 이 규칙의 예외다 — "코어 파괴 = 방 점령" 설계 자체가 방 소유권과 코어
  소유권을 하나로 묶어야 성립하므로 그대로 `Room.RoomFaction`을 따른다. 문 재설치는 원래 debug
  메뉴에 있었다가 "설치" 메뉴(유닛/자원 생산 건물·함정과 같은 줄)로 옮겨졌고, `ResourceManager.
  DoorRepairStoneCost`(자리표시자 100)를 소모하는 유료 설치로 바뀌었다(원래는 무료였다).
- **명령 체계**: R키 몬스터 배치 프리셋 모드(방 단위 배치, 진입 시 `Time.timeScale`을 거의 0으로
  낮춰 게임을 멈추던 것)를 통째로 제거했다(`MonsterPlacementController`/
  `MonsterDefensePlacementSystem`/`MusterFSMState` 파일 자체 삭제, `Unit.isMustered`/
  `defenseStartPosition` 필드 제거). 대신 기존 "명령 취소"/"집결 및 정지"와 동급인 **"제자리 공격"**
  토글이 추가됐다 — 이동은 절대 하지 않지만 사거리 내 적은 공격한다(`StandGroundAttackFSMState`,
  `HaltFSMState`와 동일하게 `UnitFSM.SelectState`가 강제 배정하는 고착 상태). "정지"와 동일하게
  위협 반응(회피/점멸)도 차단된다 — `UnitFunction.OnReactToThreat`이 `isHalted`와 함께
  `isStandGroundAttack`도 확인한다(2026-08-22, 처음엔 안 막았다가 사용자 신고 "제자리 공격중
  회피및 점멸 여전히 존재함"으로 "제자리에서 절대 이동하지 않는다"는 조건에 예외가 없다는 뜻임을
  확정) — 제자리 공격 중에는 회피/점멸로도 전혀 움직이지 않는다. 바라보는 방향은
  `CombatFSMState.ExecuteCombat`과 동일하게 매 틱 즉시 대상 방향으로 `currentDir`을 갱신한다 —
  한때 `IdleFSMState`와 동일한 2~4초 주기로 갱신을 늦추는 타이머(`Unit.standGroundNextFaceTime`)를
  뒀었지만(사용자 요청 "대기 상태와 동일한 바라보는 방향 전환 시간을 가져야 해"), 그러면 이미 있는
  `UnitFunction.ResolveVisionDirection`(01-A 11장 시야 방향 전환 우선순위 — 스킬 사용/인접 대상/
  소리 감지/경계 등 여러 후보 중 가장 급한 방향으로 매 틱 currentDir을 자동 갱신하고, 후보가 없으면
  "그 틱에 이미 세팅된 currentDir"을 최하위 폴백으로 유지하는 시스템, `GameSession.ProcessUnitAction`
  이 모든 유닛에 매 틱 자동 적용)의 폴백 값이 얼어붙어 오히려 부자연스러워졌다(사용자 재신고
  "자연스러운 시선 전환이 구현 안됨... 소리나 피격 등으로 인지해서 그 방향을 바라봐야 함") — 타이머를
  완전히 제거하고 매 틱 즉시 갱신으로 되돌렸다. 그 값이 `ResolveVisionDirection`의 폴백 후보가 되어
  "평소엔 공격 대상을 보고, 소리/피격 등 더 급한 일이 생기면 그쪽을 본다"가 별도 코드 없이 자동으로
  성립한다(2026-08-22). 추가로 **오브젝트(코어/
  문) 공격 명령**(2026-08-22 추가) — 유닛을 선택하고 코어/문을 우클릭하면(`Unit.
  playerAttackObjectTarget`) `PlayerCommandFSMState.ExecutePlayerAttackObject`가 접근~채널링을
  담당한다. 코어 자동 공격(`TacticalFSMState.CoreAttack`)과 이 채널링 필드(`Unit.
  currentAttackObjectTarget`, 코어 전용에서 코어+문 공용으로 일반화)를 공유한다 — 자동 AI(코어든
  문이든)는 인류 전용이고(위 "⚠️ 자동 오브젝트 공격은 인류 전용" 하드 룰 참고), 플레이어 몬스터는
  이 우클릭 명령으로만 코어/문을 공격할 수 있다. **인류 전용 "전술(문 공격)"**(2026-08-22
  추가, 사용자 요청 "인간쪽에만 적용되는 fsm인데, 방을 점령하고 난 다음, 다른 방으로 향하는 다른
  진영 문이 발견되었으면 공격하고, 탐험을 이어나가는 로직으로 바꿔줘") — `TacticalBehaviorType.
  DoorAttack`(CoreAttack과 정반대 방향: 자기 진영이 이미 점령한 방에 있을 때, 그 방 경계 게이트 중
  아직 다른 진영 소유인 문을 찾아 부순다, `TacticalFSMState.FindHostileExitDoor`). 문이 파괴되거나
  이미 아군 소유가 되면 조건이 자연히 꺼져 다음 우선순위(조사 등 기존 탐험 로직)로 넘어가므로
  "탐험 재개"용 별도 코드는 없다. 플레이어 몬스터/야생에는 적용되지 않는다. **2*2 통로처럼 문
  타일이 문턱 줄 전체를 차지하는 좁은 통로**에서는 아직 재설치 전인 "내 편" 경계 문이 체비셰프
  거리 1 이내 모든 칸을 막아버려 목표 문에 정확히 거리 1로는 영원히 못 붙는 경우가 있다(사용자
  신고 "접근은 하는데 채널링이 안 걸림", 2026-08-22) — `MoveToDoorAttack`이 `MoveTowardsPos`가
  더 가까워질 수 없다고 판단했을 때 반경 2 이내면 그 자리에서 채널링을 시작하는 폴백을 한때 추가했다.
  **2026-08-24에 이 반경 2 폴백을 완전히 제거했다** — 데미지 적용부(`UnitFunction.OnUpdate`)가 매
  프레임 반경 1만 인정하도록 바뀌면서(사용자 요청 "원거리에서 문이나 코어 파괴 안되도록... 반드시
  인접 1칸"), 반경 2에서 시작한 채널링이 데미지가 붙기도 전에 곧장 취소되고 매 틱 반경 2 조건이 다시
  성립해 시작→취소가 끝없이 반복되는 버그가 생겼다(사용자 신고 "마법사 같은 유닛들이 계속 코어나 문
  파괴를 원거리로 한다" — 회피/점멸과 무관하게 인류끼리만 있어도 재현). 채널링 시작 조건도 반경 1로
  통일했고, 반경 1까지 정말 못 붙는 좁은 통로 케이스는 `Unit.tacticalObjectAttackStuckTurns`(연속
  4틱 실패 시 경계 상태로 전환, `AIBehaviorConfig.tacticalObjectAttackStuckTurnLimit`)가 대신
  처리한다 — 얼어붙는 대신 경계로 전환했다가 알림 만료 후 재시도한다. 이 조사 과정에서 더 근본적인
  버그도
  드러났다(사용자 신고 "2*2 문을 부술때 멀리 있는 문부터 부수려고 시도하는데... 가까운 것부터
  부숴야 해") — `FindHostileExitDoor`가 게이트 문턱 두 줄(가까운 쪽/먼 쪽) 중 `GetGateDoorTiles`가
  반환하는 배열 순서상 "먼저 찾은 것"을 그냥 목표로 삼았는데, 그 순서는 기하학적("왼쪽/아래 청크가
  A") 규칙일 뿐 실제로 어느 쪽이 지금 방과 인접한 "가까운 쪽"인지와 무관했다. 이제는 모든 후보를
  모아 지금 위치에서 체비셰프 거리가 가장 가까운 것 하나만 고른다 — 가까운 문이 남아있는 한 항상
  먼저 선택되고, 그게 파괴돼 더 다가갈 수 있게 되면 그때 자연히 먼 쪽 문으로 넘어간다. 오브젝트
  공격 명령은 발행 시
  `Unit.isManualMoveCommand`를 `true`로 켠다(`RoomConfinedMovement`가 "플레이어 명령 중"으로만
  방 경계·문 타일 제한을 우회시켜주기 때문 — 2026-08-22 버그 수정: 이 플래그가 꺼져 있으면 플레이어
  몬스터가 자기 진영 문 타일조차 못 밟고 그 앞에서 멈췄다). `ExecutePlayerAttackObject`가 명령
  종료(대상 무효화) 시 다시 `false`로 되돌린다. 자기 진영 문은 공격 대상에서 제외된다
  (`PlayerCommandFSMState.IsPendingObjectAttackValid`가 문이 속한 방의 소유 진영과 유닛 진영이
  같으면 false — 2026-08-22 재조정, 사용자 요청 "자기 진영의 문은 우클릭시 공격 대상이 되면 안돼")
  — 이 경우 `InputManager.ExecuteRightClickCommand`가 자동으로 일반 이동 명령으로 넘어가 그 문
  위치로 이동해서 서는 동작이 된다(자기 진영 문은 항상 통과 가능하므로). **클릭 관례 전면 개편**(2026-08-22 추가,
  사용자 요청 "어떤 기능이든 좌클릭은 선택, 우클릭은 실행으로 두자. 설치나 명령 전반 모두 포함") —
  원래 좌클릭=선택+공격/우클릭=이동으로 나뉘어 있던 것("우클릭으로는 문을 공격할 수 없다"는 구조적
  불일치가 있었음)을 **좌클릭=오직 선택, 우클릭=모든 실행**(이동/유닛 공격/오브젝트 공격/배치 확정)
  으로 통일했다. `InputManager.DoClickSelect`는 이제 선택 전용이고, 신규 `ExecuteRightClickCommand`
  가 우클릭 시 적 유닛 공격 → 코어/문 공격(`PlayerCommandFSMState.IsPendingObjectAttackValid`, 자기
  진영 문은 대상에서 제외 — 이 경우 자동으로 일반 이동으로 넘어가 그 문 위치에 가서 선다) → 일반
  이동 순으로 판정한다. `BuildPlacementController`/`ObjectPlacementController`의 설치 확정 입력도
  `GameInputScheme.PrimaryDown`에서 `SecondaryDown`으로 옮겼다. 일반 이동 명령이 목표 지점 자체는
  안 붐비는데 가는 길 중간의 상대 진영 문에 막히면, 기존 "혼잡 판정" 휴리스틱(`FindNearbyOpenTile`/
  `HasAnyStructurallyOpenNeighbor`(2026-10-02 호출처 없어 삭제), 목표 지점 주변만 확인)이 "곧 풀릴 혼잡"으로 오판해 8틱 동안 문
  앞에서 얼어붙어 보이다 뒤늦게 포기했다(사용자 신고 2026-08-22 "이동 명령중이고 앞에 막힌게
  없는데도 문 앞에서 멈춤") — 이 증상에 대해 한때 이 절이 `PlayerCommandFSMState.
  IsBlockedByHostileDoorNearby`(인접 8칸 문 즉시 포기)를 적어 뒀지만 그 함수는 코드에 들어간 적이 없었다
  (검증 04-03, 2026-10-01 — git 이력상 CLAUDE.md 문구로만 존재). 실제 원인은 목표가 문 바로 뒤처럼
  유닛에서 2칸 이내일 때 `FindNearbyOpenTile`(정적 통행 가능성만 봄)이 닿을 수 없는 대체 칸을 계속 뽑고
  그때마다 막힘 카운터가 0으로 리셋돼 포기 조건에 영영 못 닿던 것이다. 지금은 `ExecutePlayerMove`가
  이동이 실패한 틱마다 카운터를 올리고(대체 칸 재지정은 리셋하지 않고 다음 틱 이동이 성공해야 0),
  `playerCommandStuckTurnLimit`(8틱)에 닿으면 대체 칸이 있어도 "이동 불가" 표시와 함께 포기한다
  (판정은 순수 함수 `MovementMath.ResolveMoveFailure`). 구조적으로 완전히 막힌 경우의 종료에도 같은
  표시가 붙는다. 이동 명령으로 상대 진영 문을 억지로 통과하는 기능 자체는 없다 — 지나가려면 오브젝트 공격
  명령으로 파괴해야 한다. **오브젝트 정보 조회**(2026-08-22
  추가, 사용자 요청 "모든 오브젝튼 이제 클릭을 통해 정보를 볼 수 있어(건물처럼)") — 코어/문/함정/
  전리품/시체/전멸흔적 등 모든 `InteractableObject`를 좌클릭하면 건물 클릭과 동일하게
  `BuildingControlPanel.ShowForObject`가 정보 패널(체력이 있으면 체력, 진영 소유 가능하면 소유
  진영, 기본 정보)을 띄운다 — 새 프리팹 없이 기존 `BuildingControlPanel`의 `_current`(건물)/
  `_currentObject`(오브젝트) 두 상태를 상호 배타로 관리해 겸용시켰다(에디터 실행 불가 환경이라 새
  프리팹 GUID를 안전하게 발급할 수 없어서 — `DoorSystem.GetDoorOwnerFaction`과 동일한 방식으로
  오브젝트가 속한 방의 `Room.RoomFaction`을 조회).

### 다음에 이 시스템을 확장할 때

1. `새데모_구현현황_2026-08-22.txt`(또는 그 이후 최신본) 맨 위 "다음 우선순위 구현 후보" 섹션부터
   확인 — 수치(코어/문 최대체력 등 전부 자리표시자) 튜닝, 웨이브 목표 방을 보스방 고정에서 WaveData
   설정 가능하게 확장하는 순서로 정리돼 있다. 자동 AI가 문도 스스로 공격하게 하려면
   `TacticalFSMState.CoreAttack`과 대칭인 `DoorAttack` 행동을 추가하면 된다(패턴은 이미 검증됨).
2. 문 공격 트리거가 정해지면 `TacticalFSMState`의 `HasCoreAttackTarget`/`MoveToCoreAttack`/
   `CoreAttackPerform` 3종 + `UnitFunction.OnUpdate`의 코어 채널링 블록을 그대로 본떠 `DoorAttack`
   계열로 만들면 된다(트랩 파괴 → 코어 공격에 이어 이미 두 번 검증된 채널링 패턴).
3. 새로 구현/연결한 게 있으면 구현현황 문서를 직접 갱신한다(가중치/시야인지반응 문서와 동일 관례 —
   대규모 갱신 시 새 날짜 파일 생성 + 이전 파일은 `구현현황/지난거/`로 이동).

## 스킬/공격 시스템 (아키타입 라우팅 / 투사체 / 광역 판정, 2026-08-23)

### 배경

"마법사 파이어볼이 근접공격처럼 나간다"는 신고에서 출발해 스킬 데이터 파이프라인과 공격 판정
기반을 손봤다. 구현현황은 `Assets/문서/구현현황/구현중/스킬시스템_구현현황_2026-08-23.txt`
(장별 상세 + "다음 우선순위" 섹션) — 이 시스템을 다시 손댈 때는 그 문서부터 확인할 것.

### 핵심 규칙

- **런타임 스킬의 진실의 원천은 skills.json이 아니라 프리팹이다**
  (`UnitSpriteManager.GetSkills` → `UnitVisualDefinition.BuildSkillActions`). JSON만 고치면 게임에
  전혀 반영되지 않는다 — 반드시 `Assets/Prefabs/Units/*.prefab`의 `skills` 블록까지 같이 고칠 것.
- **프리팹을 다시 뽑을 때는 `Tools(new)/유닛/JSON -> 유닛 프리팹 생성`
  (`JsonToUnitPrefabConverter`)만 쓴다.** 프리팹 컨텍스트 메뉴의
  `UnitVisualDefinition.LoadDataFromJson`은 한때 `projectilePrefab`/`hitEffectPrefab` 참조를 날렸지만
  2026-09-05부터 컨버터와 같은 `FindAssetByName`으로 이름을 해석한다 — 다만 footprint/engageDistance/
  stats/skills만 덮어쓰고 무기·이펙트·가중치·인구수는 건드리지 않는 부분 갱신이다. 컨버터는 프리팹을
  루트부터 새로 만들므로, 다시 뽑으면 보스 골렘의 손 오브젝트·`visualScaleIgnoresFootprint`가 사라진다
  — `Disposable/유닛/`의 보스 골렘 도구 2종을 다시 실행하고 손 스프라이트 2장을 직접 재지정할 것.
- `skillArchetype`이 비어있으면 `SkillAction_Generic`으로 폴백한다 — 몬스터 기본 스킬은 이게
  정상이지만, 값이 있는데 `switch`의 case에 없으면 `Debug.LogWarning`이 뜬다. 2026-08-23에 클래스
  프리팹 8종 전부가 이 필드를 잃어버린 채 전원 Generic으로 돌던 사고가 있었다.
- **스킬 타겟팅은 서로 독립적인 두 축이다**(`SkillTargeting.cs`, 2026-08-23 신설, 사용자 제안).
  `SkillOrigin`(판정을 어디에 만드는가 — `SelfArea`/`Projectile`/`TargetArea`)과
  `SkillAffinity`(누구를 대상으로 하는가 — `Enemy`/`Ally`)를 **한 enum으로 합치지 말 것.** 처음엔
  4분류 하나로 만들었다가 `Support`만 대상 진영이라 축이 섞여, "아군 좌표 기준 광역 힐" 같은 조합을
  표현할 수 없어 같은 날 다시 나눴다. 효과의 성격(피해/회복/버프/디버프)은 또 다른 축이므로 필요해
  지면 세 번째 enum을 나란히 두면 된다 — 기존 두 축에 끼워넣지 말 것.
- **새 스킬을 만들면 두 축을 반드시 확인할 것** — 기본값이 `SelfArea` + `Enemy`라, 아군 대상 스킬에서
  `Affinity`를 빠뜨리면 "적이 사거리에 있어야만 발동"하는 옛 버그가 그대로 재현된다.
- 대상 선정과 사거리 판정은 `SkillAction.ResolveTarget`(진영 축) → `CanExecuteAgainst`(판정 축)
  두 단계로 통합돼 있고, `CombatFSMState`/`StandGroundAttackFSMState`/`PlayerCommandFSMState` 세 곳이
  모두 이 순서로만 호출한다 — 게이트 로직을 세 곳에 복붙하던 예전 방식으로 되돌리지 말 것.
  `Execute`가 받는 `target`은 이제 "`ResolveTarget`이 돌려준 대상"이라 아군일 수도 있다.
- **`SkillAction` 인스턴스는 같은 유닛 타입 전체가 공유한다** — 스킬 안에 캐시나 상태를 두려면
  반드시 소유자(`unit`)를 키에 포함할 것(`SkillAction_Heal`의 1틱 대상 캐시가 그 예). 개인 상태는
  원칙적으로 유닛 쪽(`unit.CombatState.State` 등)에 저장한다.
- 파이어볼은 **투사체가 아니라 지정 좌표에 지연 착탄하는 메테오**다(2026-08-23 사용자 확정 —
  "유닛에게서 발사되는 형식이 아님 / 그 지점에 생성되는 방식임 / 좌표 선택 후 일정 시간이 지난 뒤에
  떨어지는 느낌이지, 공격하자마자 범위 판정과 공격이 동시에 일어나면 안 됨"). 흐름은
  `SkillAction_GroundAoE`가 담당한다 — 시전 순간 대상 중심 좌표를 클로저에 캡처해 굳히고(대상이
  이동해도 따라가지 않는다, 즉 회피 가능) 그 자리에 위협 타일을 띄운 뒤, `baseDelayMs`(파이어볼
  1500ms)가 지나야 범위 판정과 피해가 실행된다. `SkillAction_Fireball`은 그 위의 얇은 상속이다.
  한때 투사체 방식으로 구현했다가 위 정정으로 전부 되돌렸으니, 다시 투사체로 바꾸지 말 것.
- **시전 상태(`castTimer` 등)는 `OnThreatCreated` 통지보다 먼저 세팅해야 한다**
  (`SkillAction.BeginAttackCast`). 위협 타일이 화면에 떠 있는 시간을 `GameSession`의 구독부가
  공격자의 `castTimer`에서 읽어가기 때문이다 — 순서가 반대면 항상 0.5초 폴백이 쓰여, 시전이 긴
  스킬은 예고가 착탄 한참 전에 사라진다(2026-08-23 수정).
- **위협 타일은 "예고"와 "잔상" 두 종류다**(`ThreatTileRenderer`의 `holdUntilImpact`, 2026-08-23
  사용자 요청 "공격범위가 파티클 생성타이밍부터 피해순간까지로 남아있게"). 시전이 있는 공격
  (`castTimer > 0`)은 예고라서 색이 옅어지지 않고 그대로 있다가 **피해가 들어가는 순간 사라지고**,
  시전 없는 즉발 공격은 표시 시점에 이미 피해가 끝나 있으므로 종전대로 0.5초에 걸쳐 페이드된다.
  구분은 `GameSession`의 `OnThreatCreated` 구독부가 자동으로 하므로 스킬마다 지정할 필요가 없다.
- `Hitbox.CalculateOverlapRatio`의 분모는 **두 히트박스 중 작은 쪽 면적**이다(2026-08-23 수정).
  예전처럼 공격 히트박스 면적으로 나누면 범위가 넓을수록 데미지가 깎이고(3x3이면 1/9), 대상 면적
  으로만 나누면 대형 유닛이 작은 공격에 덜 맞는 정반대 문제가 생긴다. 이 값을 다시 손대려면 두
  경우를 모두 확인할 것 — 두 경우는 `Assets/Tests/HitboxOverlapTests.cs`가 고정한다(2026-10-02, 예전
  로그 출력용 `AreaBasedDamageValidator`를 대체 — 그 도구는 예시 기대값이 틀려 있었다).

### 다음에 이 시스템을 확장할 때

1. `스킬시스템_구현현황_2026-08-23.txt`(또는 그 이후 최신본) 맨 위 "다음 우선순위 구현 후보"부터
   확인 — 파이어볼 착탄 지연(1500ms 자리표시자) 튜닝, 낙하 오브젝트 연출, 광역기 데미지 재튜닝,
   `SkillData.damageType` 필드 신설(지금은 물리/마법이 아키타입별 하드코딩) 순서로 정리돼 있다.
2. 새로 구현/연결한 게 있으면 그 문서를 직접 갱신한다(다른 구현현황 문서와 동일 관례).

## 점유 충돌 시스템 — 대기 vs 우회 / 비켜 주기 / 좁은 통로 통과 순서 (검증 04-05~04-07, 2026-10-01)

### 배경
행동경로·목표결정 04번 문서 5~8장을 구현했다(검증 기록: `Assets/문서/구현현황/구현중/행동경로목표결정_검증_2026-09-25.txt`의 04-05~04-07, 계획 승인 후 구현). 예전엔 점유 타일이 A*에서 벽이라 다음 걸음이
점유되면 우회가 아무리 길어도 곧바로 우회했고, 우회가 없으면 행동마다 따로 있는 정체 인내(4~8틱)가 포기로 끌고 갔다.

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- **진입점은 두 곳뿐이다.** ① `AIMovementHelper.MoveTowardsPos` 맨 앞의 `OccupancySystem.TryHold(unit, dest)` — true면 "이번 주기는 대기(또는 비켜서기)로 썼다"(이동 안 함)로 true 반환, false면 기존 동작. ②
  `GameSession.ProcessUnitAction`의 `JudgeState()` 뒤·`ExecuteAction()` 앞 `OccupancySystem.TryHonorYield(u)` → `ShouldHold(u)` — 대기 중이면 **이번 행동 주기의 ExecuteAction만 건너뛴다**(FSM 전환은 그대로). 새 이동 호출부를 만들 때
  TryHold를 따로 부를 필요는 없다(MoveTowardsPos를 거치면 자동).
- **대기 = 행동 틱 스킵.** 대기 중엔 각 행동의 리프가 호출되지 않아 정체 카운터가 돌지 않고, 대기 시작 때 `Unit.ResetNonCombatStuckCounters()`가 비전투 정체 카운터(조사·탐색·함정 접근·코어/문 공격 접근·플레이어 이동 명령·경계 접근·Human 대기)를 0으로
  되돌린다 — **새 "정체 카운터"를 추가하면 이 메서드(Unit/Human override)에도 넣을 것**, 안 그러면 정당한 대기가 포기로 이어진다.
- **판단 로직은 `OccupancyMath`(순수, 하니스로 실행 가능)에, 세션·유닛 상태를 읽는 부분은 `OccupancySystem`에 있다.** 점유자 분류(이동 중·상호작용 중(남은 시간)·교전/대기 중·제자리 대기) → 대기 예상시간 → 구조 경로(점유 무시, `AStarMovement.IgnoreAllUnits`
  쌍둥이 — `CreateStructuralTwin`이 종류별로 복제, 방 제한/공격 범위 회피 알고리즘 포함) 길이와 실제 우회 길이 비교. **`IgnoreAllUnits`는 구조 경로 조회용 쌍둥이에만 켠다 — 실제 이동 인스턴스에 켜면 Move()가 점유 타일을 거부해 유닛이 얼어붙는다.**
- **적용 범위는 비전투 이동뿐**(사용자 확정). 적 인지·피격·시전·Combat 상태·던전 입구 시퀀스 중에는 TryHold가 즉시 false라 예전 "점유=벽" 즉시 우회 그대로다. 전투 추격 쪽에 이 시스템을 넓히려면 `combatChaseStuckTurns` 등 자체 정체 처리와의 상호작용부터 검증할 것.
- **kill-switch**: `AIBehaviorConfig.occupancyArbitrationEnabled`(false면 전체가 예전 동작), `gatePassOrderEnabled`(통과 순서·마주 막힘만). 이 시스템이 원인으로 의심되는 이동 이상은 먼저 이 스위치를 꺼서 확인한다.
- **좁은 통로 = 게이트 문턱 타일**(`DoorSystem.TryGetGateKeyAt`, `Floor.gates` 기반이라 문이 파괴돼도 성립). 통과 우선순위는 역할(전방 근접 → 근접 지원 → 원거리 공격 → 원거리 지원) → HP 비율 → `Unit.PassTieBreak`(유닛당 한 번 뽑아 유지 — 매번 재추첨하면 순서가 흔들린다) → Id.
- 6초(`occupancyWaitMaxSeconds`) 넘게 시간을 모르고 우회도 없는 대기는 포기하고 기존 정체 인내로 넘긴다(교착 방지) — 시간을 아는 대기(상호작용 남은 시간)는 끊지 않는다.

### 알려진 한계 / 미검증
Unity 실제 플레이 검증을 아직 하지 않았다(순수 판정만 하니스로 실행). `currentWait`가 있는 Human·플레이어 명령 중 유닛은 비켜 주기를 하지 않으며, 게이트 경쟁 판정은 상대의 캐시된 경로 앞 3~4칸에 의존하는 근사다. 플레이 확인 체크리스트는 검증문서 04-05 항목에 있다.

## 경로 지식 = 개인 지도 / 경로 평가 — 전체 길 미확인·통행 불가 구분 (검증 04-08, 2026-10-01)

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- **A*는 진영 공용 `discoveredMap`이 아니라 유닛이 아는 지형을 읽는다**(`IKnownTerrain` — 인류 `personalMap`, 몬스터 `monsterMap`; `AStarMovement.IsKnownWall`, 모든 탐색 진입점이 `BeginSearch`로 지식 소스를 정함). 공용 `discoveredMap`은 맵 크기·null 폴백과
  kill-switch(`AIBehaviorConfig.personalMapPathingEnabled=false`) 폴백용으로만 남았고 **쓰기는 전부 그대로**다(건물/코어 동기화 포함). 미확인(0)은 **계획에서만 낙관적으로 통행 가능**으로 보고 지도에는 기록하지 않는다 — 실제 이동은 걸음마다 `CanMove`가 판정한다.
- **조사 후보 선정은 `RouteAssessment.Assess`로 "닿을 수 있는가 + 거리"를 판정한다**(`RouteMath` 순수 + `RouteContext`): FullyKnown / PartlyUnknown(문서 9장 공식 = 프론티어까지 실제 걸음 수 + 프론티어→목적지 체비셰프의 최솟값, `AStarMovement.TryComputeFrontierSteps` BFS) /
  TrapBlocked(**후보 유지** — 제외하면 접근 시도에서 03-13 막힘 신호가 안 나와 함정 대응 재개가 끊긴다) / Unreachable(점유 무시 구조 쌍둥이·함정 끈 쌍둥이로도 길 없음 → 후보 제외). 도달 기준은 목적지 **인접 1칸**(`acceptRange`, 조사의 실제 도착 조건 —
  목표 타일이 서 있을 수 없는 칸이어도 닿는다). 함정 목표(`targetIsTrap`)는 정확한 타일까지이고, 통행 불가여도 직선거리로 근사한다(큰 값이면 `TrapPartySystem.BeginWaitingFor`의 대기 기한이 비정상적으로 길어짐).
- **통행 불가 판정 메모**(`Unit.unreachableRouteMemo`)는 성능용 캐시일 뿐 행동 상태가 아니다 — 서명(층·`TerrainRevision`·아는 함정 수·`DoorSystem.StateVersion`)이 같으면 유효, 바뀌어도 판정 직후 `routeRecheckMinSeconds`(2초) 안엔 유효. **새 "길에 영향을 주는 정보"가 생기면 서명에 넣을 것.**
- 새 벽을 알게 되면 `IMovementAlgorithm.OnTileBecameWall`(← `UnitFunction.ProcessTile`)이 그 타일이 캐시 경로 위일 때만 이동 캐시를 지운다 — 전역 지도 개정으로 무효화하면 탐험 중 매 프레임 지워져 A* 폭주 방지 캐시가 무의미해진다.
- **탐험이 닿지 못한 미탐색 목표는 지형을 벽으로 위조하지 않고 "막힘 기록"으로 남긴다**(2026-10-02, 검증 04-08 발견 5, 04번 9장 "막힘 기록과 재시도 조건"): `NavigationFSMState.RandomExplore`가 A*로 목표에 한 걸음도 못 다가가면 `RouteAssessment.MarkExploreBlocked`가 `Unit.exploreBlockedTargets`에 (서명, 시각)을 남기고, `RouteAssessment.CreateExploreBlockFilter`가 만든 필터를 프론티어 선택(`PersonalMapKnowledge.TryGetNearestFrontierTile[InBounds]`의 `exclude`)과 몬스터 BFS가 쓴다. 서명·유효 규칙은 조사 후보의 통행 불가 메모와 같다(`RouteMath.IsUnreachableMemoValid`). **리더의 막힘 기록 필터는 `Party.IsRoomActivityComplete`의 "방 안 프론티어 없음" 근사에도 넘어간다** — 예전엔 벽 위조가 그 프론티어를 지도에서 지워 같은 효과였고, 위조만 빼면 닿을 수 없는 프론티어가 Explore 파티의 방 탐색 완료를 영구히 붙들기 때문이다(문서 규정이 아니라 예전 동작 보존용 근사). 이 필터를 빼고 프론티어를 세는 새 코드를 만들지 말 것. 점유는 서명에 없어 점유만 원인이면 아는 정보가 바뀔 때까지 건너뛴다.
- kill-switch: `personalMapPathingEnabled`, `unreachableCandidateExclusionEnabled`, `exploreBlockedRecordEnabled`(끄면 탐험이 예전처럼 닿지 못한 타일을 벽으로 기록). 이동 이상이 의심되면 먼저 이것들로 확인한다.

### 알려진 한계 / 미검증
Unity 실제 플레이 검증 안 함(실제 A*·RouteAssessment 코드를 스크래치패드 하니스로 44개 단정 실행, `Assets/Tests/RouteAssessmentTests.cs` 17건은 Test Runner 미실행). 문 상태·점유는 여전히 실시간 실제값을 읽는다(개인 지식화 미착수). "통행 불가 제외"는 **조사 후보 선정에만** 적용 —
탐험·문/코어 접근·함정 접근의 포기 후 같은 대상 재선택은 그대로다(탐험의 닿을 수 없는 프론티어는 위 "탐험 막힘 기록"이 처리). 몬스터도 개인 지도 기반이 돼서, 방 제한 몬스터가 플레이어 명령으로 안 가본 방을 지날 때 미확인을 낙관 가정으로 걷는다 — **단 플레이어 몬스터의 클릭 이동 명령은 2026-11-04부터 예외**로 실제 지형으로 계획한다(아래 "클릭 이동 길찾기" 절). **또 2026-12-03부터 플레이어 소속 몬스터는 유닛별 지도 대신 '플레이어가 아는 지형'(`PlayerKnownTerrain`)을 읽는다(스위치 `playerSharedTerrainEnabled`) — 맨 아래 "지도" 절.**

## 클릭 이동 길찾기 — 실제 지형으로 미리 구해 보관 + 아군 막힘은 기다렸다 진행 (2026-11-04)

사용자 요청: "플레이어의 클릭으로 이동시, 시야에 의존하기보다 전역 맵에서 찾은 길을 미리 보관" + "다른 유닛으로 인한 막힘은 2~3초 기다리다가 뚫리자마자 바로 가는 걸로 하자(뭉쳐서 이동할 때 먼 길을 돌아가는 현상)". 사용자 확정: 전역 맵 = **실제 지형 전체**(미탐색 구역 포함), 적용 = **플레이어 몬스터의 클릭 이동 명령만**(일반 이동·집결 및 정지·제자리 공격 이동; 인류 입구 시퀀스·AI 자율 이동·공격 추격은 그대로), 대기 규칙도 클릭 이동 유닛만, 시간 초과 시 우회.

### 원인 (코드로 확인)
① 길 계획이 유닛이 시야로 아는 지형이라 안 가본 칸을 낙관적으로 통행 가능으로 보고 막다른 길로 들어갔다 돌아 나옴. ② A*가 경로 어디에 있든 다른 유닛을 전부 벽으로 계산 → 뭉친 유닛 반대편으로 크게 돎. ③ 기존 점유 대기 시스템(`OccupancySystem.TryHold`)은 막은 유닛이 가만히 서 있으면 `OccupancyMath.Decide`가 "비워질 시간 모름"이라 우회로가 있기만 하면 길이와 무관하게 우회를 고르고, 적이 시야에 있으면(`IsEligibleMover`) 판단 자체를 건너뜀.

### 구조 (다시 손댈 때 먼저 볼 것)
- **`Unit.UsesGlobalClickPathing`**(파생 프로퍼티, 플래그 없음) = `isManualMoveCommand && playerMoveTarget.HasValue && IsPlayerMonsterFaction && globalClickPathingEnabled`. 명령이 끝나면 저절로 꺼지고 공격·오브젝트 공격 명령(`playerMoveTarget=null`)과 인류는 해당 없다. `Unit.PathTerrain` = 참이면 `GlobalTerrain`(`CreateMap.IsStaticTileWalkable` 래퍼 — `UnitFunction.CanMove`와 같은 기준이라 A*와 `Move()`가 어긋나지 않음, `GameSession.GlobalTerrain`이 cmap별로 하나만 생성), 아니면 기존 `KnownTerrain`.
- **`AStarMovement`**: `BeginSearch`가 `unit.PathTerrain`을 읽고(구조 경로 쌍둥이·`TryGetPathLength` 등 모든 조회가 같은 지형), 전역 모드는 캐시 5초 만료·목표 3칸 허용을 쓰지 않고 명령이 끝날 때까지 보관(목표가 바뀌면 새로 계산), 캐시 키에 `_cacheGlobal`·`_cacheIgnoreAllies` 포함, `OnTileBecameWall`은 전역 모드에선 캐시를 안 버린다. **`Unit.SetMoveCommand`가 클릭 순간 `TryGetNextStep`을 한 번 불러 경로를 미리 보관**한다(일시정지 중 경로 미리보기가 쓰는 기존 패턴과 같고 명령 경로 시각화가 즉시 전체 경로를 그린다).
- **아군 무시 계획**: `Unit.ClickPathIgnoresAllies`(= 클릭 이동 && `clickMoveBlockerWaitEnabled` && 우회 구간 아님)이면 `IsTileWalkable`/`IsCoordBlocked`가 **같은 편(`!IsEnemy`) 유닛만** 벽으로 보지 않는다. 적은 계속 벽. 보관 경로가 "뭉친 유닛을 돌아가는 먼 길"이 아니라 실제 최단 경로가 된다.
- **`OccupancySystem.TryClickMoveHold`**(TryHold 맨 앞 분기, 기존 `occupancyArbitrationEnabled`와 독립, `IsEligibleMover`의 적 시야 제외 미적용): 보관 경로의 다음 칸을 아군이 막으면 `Wait`(한 행동 주기씩 쉬며 재확인 — `ShouldHold`가 점유자가 떠나는 즉시 대기를 푼다 = 뚫리자마자 진행), 연속 `clickMoveBlockerWaitSeconds`(1.5초 — 2026-11-12 사용자 요청 "3초는 너무 길다"로 3초에서 단축; 설정 에셋이 없으면 `OccupancySystem`의 `?? 1.5f` 폴백이 실제 값이니 `AIBehaviorConfig` 기본값과 같이 바꿀 것)를 넘기면 `clickMoveDetourSeconds`(5초) 동안 `clickDetourUntil`을 세워 점유를 벽으로 본 기존 A*로 우회, 구간이 끝나면 다시 아군 무시 최단 경로. 적이 막았거나 목적지 2칸 이내면 대기하지 않고 기존 대응(`ExecutePlayerMove`의 대체 칸 재지정이 즉시 동작하도록). 순수 판단은 `OccupancyMath.ClickMoveBlockedDecision`. 설정(`AIBehaviorConfig`): `globalClickPathingEnabled`·`clickMoveBlockerWaitEnabled`·`clickMoveBlockerWaitSeconds`·`clickMoveDetourSeconds` — 이상 동작이 의심되면 먼저 스위치를 꺼서 확인한다.
- **정보 노출**: 플레이어 몬스터가 안 가본 구역의 지름길을 아는 것처럼 간다(사용자가 선택). 걸으며 FOV로 지도를 밝히는 것·접촉 학습은 그대로.

### 알려진 한계 / 미검증
- 우회 구간(5초)이 끝나 아군 무시 경로로 돌아갔을 때 아직 막혀 있으면 1.5초 대기가 반복될 수 있다. 영구히 서 있는 유닛이 외길을 막고 우회로도 없으면 예전처럼 정체 처리(`playerCommandStuckTurnLimit`)로 끝난다. 좁은 통로에서 클릭 이동 유닛끼리 마주 보면 서로 1.5초씩 기다린 뒤 우회 못 하고 정체로 끝날 수 있다(기존 `IsHeadOn` 양보는 이 분기에 연결하지 않음).
- 한 번에 여러 기를 클릭하면 유닛마다 A* 1회가 한 프레임에 돈다(예전엔 첫 틱에 분산).
- **검증**: 컴파일(전체 재빌드 오류 0·경고 71)과 **Unity 배치 테스트(프로젝트 사본, 에디터가 열려 있어도 가능)**로 확인 — `GlobalClickPathTests` 9건(실제 `AStarMovement` + 가짜 지도: 전역 경로는 틈으로, 시야 지형은 벽으로 직진 / 전역 캐시는 새 벽을 알아도 유지 / 모드 전환 시 캐시 무효 / `UsesGlobalClickPathing` 조건표 / `ClickMoveBlockedDecision` 경계값 2.99·3.00초 — 2026-11-12에 대기 1.5초로 바꾸며 테스트를 1.49·1.50초로 고쳤고 컴파일만 확인, Unity 테스트는 재실행 전) 전부 통과, `OscillationTests`·`SpeechSystemTests`·`TrapAvoidanceTests` 통과, 전체 스위트는 신규 포함 1049건 중 실패 30건이 기준선과 같은 8개 픽스처뿐(건수까지 동일, 회귀 0). **미확인**: 아군 점유(`unitGrid`)는 세션이 필요해 A* 테스트로 못 닫았다 — `TryClickMoveHold`의 실제 대기·우회, 클릭 즉시 명령 경로 선 표시, 다수 유닛 뭉쳐 이동은 Unity 플레이 확인이 필요하다.

## 집결 → 문 앞 진형 → 문 파괴 → 순차 입장 (플레이 로그 분석, 2026-10-01)

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- **집결은 "전원이 자기 자리에 설 때까지 대기"다.** 파티원마다 집결지(리더 자리) 근처 **개별 자리**(`Party.PickGatherSlot` — 같은 방·점진 확장)를 받고, 도착해도 대기를 유지한다. 완료는 도착한 유닛이 아니라 `Party.CheckRallyComplete`가 **위치로 전원 도착을 매번 재확인**해 일괄 해제한다(전투로 밀려난 유닛 대응). 예전의 "4틱 정체 = 도착 간주"는 폐기(kill-switch `rallyGatherNearbyEnabled`).
- **집결 완료 뒤 방 이동은 `Party.AdvancePlan`(FormingUp → Breaching → Entering)이 소유한다.** 파일 분담(`Assets/Script/Unit/Party/`): `PartyAdvancePlan`(데이터) / `PartyAdvanceSystem`(공개 API `Begin`·`Tick`·`Abort`, 단계 전이, 진형·입장 자리 배정, 종료) / `PartyBreachCommand`(돌파 단계의 리더 파괴 지시) / `PartyAdvanceSteps`(유닛 한 틱 + 공통 `SlotSeek`) / `PartyDiagnostics`(로그 문자열) / `PartyFormationMath`(순수 계산) / `Party.Rally.cs`(집결 시작·완료·쿨다운·진단 — `Party`는 partial). `HumanWaveManager.UpdatePartyDestination`이 `Begin`/`Tick`을 부르고 유닛은 `WaitReason.FormingUpAtDoor/BreachingDoor/EnteringNextRoom`으로 `TacticalFSMState.ExecuteWait`→`PartyAdvanceSteps.StepMember`를 탄다. 코어 처리 경로(`hasPendingCore`)·`Begin`이 false(게이트·파티원 없음)·`partyAdvanceFormationEnabled=false`만 예전 `AdvancingToNextRoom`(`IssueCoMovementAdvance`).
- **0층 입구 진형은 집결처럼 유닛마다 자리를 받아 걸어가서 선다**(2026-10-21, 사용자 신고 "0층에서 진격 중 벽을 무시하고 유닛들이 너무 연출로서 움직임… 벽과 바닥에 맞춰 진형 재배치", 요청 "집결과 유사하게"). 원인: 예전 `DungeonEntranceSystem`은 진형 전체를 이상 자리(랭크·레인) 좌표로 한 칸씩 순간이동시켰고 벽·바닥 확인이 없어, 이전 웨이브 생존자가 합류해 인원이 많아지면 한 랭크의 레인이 0층 로비 폭(외벽 제외 10칸)을 넘어 벽 속에 놓였다(스폰도 한 행 5칸뿐이라 한 점에 겹쳐 섰다). 지금은 `PartyFormationMath.AssignEntranceSlots`가 이상 자리를 먼저 모두 확정하고(앞 랭크 자리를 뒤 랭크의 넘친 인원이 가로채지 않게) 벽·로비 밖·행진 목적지 앞인 자리만 집결 자리와 같은 점진 확장(`TryPickNearestFreeTile`)으로 가까운 빈 바닥 칸에 넣고, 유닛은 `SetMoveCommand`로 직접 걸어가며(도착 반경은 집결의 널널한 기준 `rallyArrivalRadius`) 전원이 서면 기존 10초 대기를 시작한다 — 이동 명령이 끝났거나 막혀 포기돼도 선 자리에서 인정하고, 상한은 가장 먼 유닛이 걷는 시간×2+5초다. 숨은 청크 스폰 자리(`HumanWaveManager.FindSpawnPosInHiddenChunk`)도 같은 점진 확장으로 빈 바닥 칸을 고른다. 컴파일(오류 0·경고 71)과 순수 판정 테스트 5건(`PartyFormationTests`, 콘솔 하니스 67건 통과)까지만 확인했고 **Unity 플레이는 미확인**이다 — 확인 포인트: 큰 파티(근접 14+원거리 13쯤)에서 벽 속·겹침 없이 서는지, 걸어오는 모양, 진입 타이밍이 웨이브 게이지와 어긋나지 않는지. 방 문 앞 진형(`PartyAdvanceSystem`)은 처음부터 같은 점진 확장으로 자리를 골라 이번엔 건드리지 않았다.
- **진형 규칙은 0층 입구 진형(`DungeonEntranceSystem`)과 한 정의를 공유한다**(`PartyFormationMath` — 근접 0랭크·리더 1랭크·원거리 2랭크, 랭크 간격 2). 한쪽만 바꾸지 말 것.
- **문 파괴는 리더 지시로만 시작하며 기존 `DoorAttack`(인류가 점령한 방 안에서만 발동)과 별개다**(사용자 확정). 현재 방 소유 진영과 무관하게 0랭크가 인접 1칸에서 채널링한다. 단 진형 **대기** 자리는 문서(05번 3장)대로 문 앞 통과 구간(문 타일에서 체비셰프 거리 2 미만, `PartyFormationMath.DoorClearance`)을 비우고, 파괴 단계(`StepBreach`)에서만 문 인접 1칸으로 접근한다(2026-10-01 사용자 결정). 진입로 확보 = **near·far 두 행(방 쪽 문 오브젝트 줄)이 모두 `DoorSystem.IsBlockedByClosedDoor`로 통행 가능**(`PartyBreachCommand.ResolveRow`/`IsPassable`, 레인 개념은 문이 1×2 묶음이 되며 폐기). 기존 `DoorAttack`/`FindHostileExitDoor`를 이 흐름에 맞춰 고치려는 제안이 나오면 사용자 확정 사항이니 먼저 확인할 것.
- **돌파는 "자리가 남는 만큼 최대한 많은 인원"이 리더 지시로 달라붙는다**(사용자 확정 2026-10-01). `PartyBreachCommand.Assign`이 목표 행 문 타일에 인접 1칸인 서 있을 수 있는 칸을 전부 공격 자리로 모으고(`PartyFormationMath.AttackSlotsAround`) 우선순위(근접 → 원거리 → 리더) 단계별로 같은 단계 안에서는 "전체에서 가장 가까운 (멤버, 자리) 쌍"부터 자리를 준다(`AssignNearest` — 2026-10-02: 멤버를 입력 순서로 하나씩 처리하면 자리 정면에 선 멤버가 아니라 옆·대각선 멤버가 자리를 받아 좁은 문 앞에서 모서리 규칙으로 대각선 진입이 막히고, 정면에 남은 멤버가 길을 막아 far 문을 한 명만 치던 정체가 났다. 그리디 뒤에 자리를 못 받은 멤버를 늘리는 증가 경로 보강이 있어 `isAllowed`로 막힌 자리 때문에 "모두 받을 수 있는데 한 명이 남는" 배정은 생기지 않고, 앞 단계가 차지한 자리는 건드리지 않는다). 받은 자리가 유효하면 유지하고, 재지시는 행 변경(near → far)·자리 포기(`WaitState.RejectedSlots`, 3초)·3초 주기에 일어난다. 자리를 못 받은 인원은 진형 자리에서 대기한다. 채널링 데미지는 인원 × 고정 초당 값이라 모일수록 빨라진다. **공격 자리 수가 곧 동시 투입 상한**이라 좁은 통로에서는 나머지가 대기한다(의도). **자리 후보는 문 줄 "자기 쪽"만이다**(`AttackSlotsAround`의 `forward` — `plan.Forward` 방향 너머 칸은 뺀다, 2026-10-02): `CanMove`는 칸 하나만 봐서 닫힌 far 문 너머 칸도 "설 수 있다"고 답하므로, 빼지 않으면 far 단계 자리 6개 중 4개가 닿을 수 없는 문 너머였고 그 자리를 받은 인원(우선순위가 낮은 리더 포함)이 3초마다 포기·재배정을 반복하며 낙관적 길찾기로 돌아가는 길로 헤맸다.
- 안전장치(전부 기존 `doorApproachMaxBlockedSeconds` 기반, 내부 판단): 개별 30s 정체 → 그 유닛만 포기(`IsParked`), 문 파괴 외 단계 60s 초과 → 못 선 인원을 현재 위치에서 인정하고 진행, 목표 행 문 체력 30s 무진행 → **진형 복귀 후 재돌파**(아래 중단 정책). 코어 확인·퇴각 전환 시 계획 폐기.
- **교전·경계 중에는 위 시간 제한이 멈춘다**(2026-10-01 문서 일치화, 03번 13항 804줄·05번 2장 161줄: 전투 후 10초 경계를 마친 뒤 기존 집결·이동 재개). `PartyEngagement.IsEngaged`(전투 상태·경계·전투 합류 대기·인지한 적)인 계획 구성원이 한 명이라도 있으면 `PartyAdvanceSystem.ApplyEngagementPause`가 경과 시간만큼 `PhaseStartTime`·`LastProgressTime`·`RetryNotBefore`를 뒤로 밀고, 집결은 `Party.ApplyRallyEngagementPause`가 `RallyStartTime`을 민다. 멈춰 주는 시간 상한은 단계(집결)마다 `PartyEngagement.PauseCap`(= 4 × `doorApproachMaxBlockedSeconds` = 120초, 사용자 확정)이고 닿으면 시간이 다시 흐른다. 유닛 개별 30s 시계는 `SlotSeek.Step`이 이전 Step과의 간격(`WaitState.LastStepTime`)이 `max(3초, 3 × 걸음 시간)`을 넘으면 새로 시작한다(교전·경계·함정 대응·점유 대기로 대기 로직이 안 돈 시간을 세지 않음). Panic·함정 대응은 정지 신호에 넣지 않았다(개별 간격 리셋과 단계 상한이 받음).
- **자리를 못 잡는 유닛은 "구역 안이면 선 자리에서 인정"한다**(2026-10-01 좁은 길 정체 수정). 집결·진형·입장 자리 재선택은 ① 막혀 포기한 자리를 `WaitState.RejectedSlots`에 기억해 다시 고르지 않고 ② 집결지가 아니라 **이 유닛에서 가장 가까운** 구역 안 빈 타일(지금 다른 유닛이 서 있는 타일 제외)을 고르며 ③ 자기 타일이 뽑히면 그 자리에서 대기/집결 처리한다. 구역 = 자리 배정에 실제로 쓴 반경(`Party.RallyZoneRadius`, `PartyAdvancePlan.FormRadius/EntryRadius`, `PartyFormationMath.ZoneRadius/IsWithinZone`). 예전엔 "집결지에서 가까운 빈 자리"를 매번 새로 골라 좁은 길 양 끝을 무한히 오갔고, 자리 교체가 막힘 시계를 리셋해 안전장치도 못 걸렸다. 집결은 시작 60초(`doorApproachMaxBlockedSeconds`×2) 뒤 남은 파티원을 현재 위치에서 인정한다. **이 "구역 안이면 선 자리에서 인정"과 60초는 공식문서에 없는 근사다**(문서는 미집결자 → 대기·수색 → 포기 시 대기 대상 제외이고 시간은 후속 "정신력·도주·후퇴" 문서가 정한다 — 사용자가 2026-10-01에 현재 방식 유지를 확정). 문서 규정처럼 설명하지 말 것.
- **집결 자리 배정·도착은 널널한 기준이 기본이다**(2026-10-03, 사용자 요청 "집결 자리배정 처리 좀더 널널한 기준으로… 왔다갔다하는데 너무 많은 시간이 소요"; 플레이 로그에서 10명 집결이 자리 재선택과 6초 점유 대기를 반복). kill-switch `AIBehaviorConfig.rallyLenientSlotEnabled`(false면 아래 4가지가 전부 예전 동작), 반경 `rallyArrivalRadius`(2). ① 도착 = 자리에서 체비셰프 `rallyArrivalRadius`칸 이내 — 단 리더와 같은 방 안일 때만(`Party.RallyArrivalRadiusFor`/`IsRallyArrived`, 벽 너머 다른 방은 기본 반경 1). `SlotSeek.Step`·`CheckRallyComplete`·`ParkStragglersAfterTimeLimit`·진단 로그가 한 함수를 공유하며 진형·입장 도착 반경(`ArrivalRadius`=1)은 그대로다(`PartyFormationMath.IsAtSlot`의 선택 인자 `radius`). ② 막혀서 `Stuck`이 되면 이미 집결 구역(`IsInRallyZone`) 안일 때 자리를 다시 고르지 않고 곧바로 선 자리에서 정착(`RetargetRally` 맨 앞) — 예전엔 구역 안에서도 "빈 칸 재선택"을 먼저 시도해 자리를 오갔다. 구역 밖이면 예전 재선택 흐름 그대로. ③ `OccupancySystem.TryHold`는 같은 파티의 집결 대기 파티원이 이미 자리에 섰거나 정착했으면(`IsSettledRallyMember`) 기다리지 않고 기존 이동(우회→정체 처리)에 넘긴다 — 집결 완료까지 안 움직이는 점유자라 6초를 기다려도 비워지지 않는다. ④ `Party.PickGatherSlot`은 지금 누가 서 있지 않은 칸을 먼저 고르고 없으면 점유 무시로 고른다. 이 4가지는 공식문서가 아니라 사용자 체감 피드백으로 정한 내부 판단이다. 도착 반경을 3 이상으로 키우면 파티원이 너무 퍼져 이후 진형 편성 시간이 늘 수 있다(플레이 확인 체크리스트 A10).
- **방 이동 때 문을 못 지난 구성원이 옛 방에 낙오되지 않게 한다**(2026-10-03, 사용자 신고 "방이동할때 안따라가고 방에 유닛들이 남는" + 플레이 로그). kill-switch `AIBehaviorConfig.entryStragglerFollowEnabled`. 원인은 둘이 이어진 것이었다 — ① 입장 구역(`PartyAdvancePlan.EntryCenter`=far 줄 가운데, 반경=입장 자리까지 최대 5칸)은 문 바깥 입구 칸 중심의 정사각형이라 `IsWithinZone`(반경+1=6)이 **문 뒤 옛 방 쪽 6칸까지** 포함한다. `RetargetPlanSlot`의 "구역 안에 빈 자리가 없으면 선 자리에서 정착(`IsParked`)" 분기가 입장에도 적용돼 주술사가 문 6칸 뒤 (4,42)에서 정착했고, 입장 단계는 정착한 유닛을 "끝난 것"으로 세므로(`TickEntering`의 `allDone`) 계획이 끝났다. ② 계획이 끝나면 낙오자는 옛 방(`lastKnownRoom`)에 묶인 개인이 되는데, 마지막 확인 리더 위치는 문을 지나기 전의 낡은 값이고 문은 파괴돼 "아는 문" 목록에서 빠져 `HumanIdleSystem`이 따라갈 곳이 없다(옛 방의 다른 문 주변에서 대기할 가능성이 높다 — 코드 추론이며 플레이 미확인). 새 방의 집결 명령은 같은 방·전파 범위여야 전달되므로(`IsReachedByLeaderCommand`) 이 낙오자는 "미집결자"가 되고 60초 뒤 포기된다. 수정: ① `RetargetPlanSlot`이 입장(`entering`) 중에는 구역 안 정착 분기를 쓰지 않는다 — 문 쪽으로 계속 시도하고 영구 정체는 개별 30초 포기·단계 60초 상한이 끊는다(진형 단계는 그대로). ② `PartyAdvanceSystem.InformStragglersOfGate`가 입장 단계 종료 직전(`TickEntering`) 문을 못 지난 구성원(`PartyFormationMath.NeedsGateHint`)의 `knownLeader`를 "파티가 지나간 통과 지점(`FarAnchor + Forward`)"으로 갱신한다 — 집결 명령이 집결 위치를 `knownLeader`로 알리는 것과 같은 방식이고(사용자가 2026-10-03에 이 해석을 확정), 입장 명령 이후(`plan.EntryCommandTime`) 리더를 직접 보거나 전파받은 구성원은 더 최신이라 건드리지 않는다. 그 뒤는 기존 합류(`HumanIdleSystem`/코어 보고 이동의 목적지 해석)가 문 너머로 데려가고, 새 방에 들어서면 방 제한(`lastKnownRoom`)이 새 방으로 바뀌어 이후 집결 명령도 받는다. **알려진 한계**: 이미 시작된 집결에는 늦게 따라온 낙오자에게 집결 명령을 뒤늦게 전달하는 경로가 없다(`TickPendingRallyRelease`는 해제 전용) — 미집결자로 최대 60초 기다린 뒤 포기되고 다음 집결부터 합류한다. 낙오자에게 방 안 할 일(탐색·조사)이 남아 있으면 그것을 먼저 하고 나서 따라간다(05번 8장 "할 일 없는 개인의 합류" 규정 그대로).
- **입장은 "문을 지난 유닛부터 즉시 개인 행동"이다**(사용자 확정 2026-10-01 "다음 방 진입 판정 후 바로 개인 행동"). `Entering`에서 **04번 8장 4단계 역할 순**(전방 근접 0 → 근접 지원 1 → 원거리 공격 2 → 원거리 지원 3, `plan.EntryTiers` = `OccupancyMath.EntryRank`, 리더도 자기 역할 단계 — 진형·입장 *자리 기하*(`plan.Ranks` 3랭크)와는 따로다)으로 출발하되 각 유닛은 문 먼 쪽 줄을 지난 순간(`PartyFormationMath.HasPassedGate`) `PartyAdvanceSystem.ReleaseIfEntered`가 그 유닛의 대기를 풀고, 전원이 풀리거나 포기하면 계획이 끝난다. **출발은 유닛별 간격이다**(2026-10-02, 사용자 확정 "한 유닛씩 순서대로는 좋은데 템포가 너무 느리다" → "유닛별 간격 출발"): `PartyAdvanceSystem.ReleaseNextInOrder`가 아직 출발하지 않은 유닛 중 통과 우선순위(`OccupancySystem.PassKeyOf` — 문턱 중재가 쓰는 같은 키: 역할 → HP 비율 → 유지되는 무작위 → Id)가 가장 높은 한 명을 `AIBehaviorConfig.entryReleaseIntervalSeconds`(기본 0.5초)마다 출발시킨다. 예전 단계 장벽(앞 역할 단계 전원이 문을 *완전히* 지나야 다음 단계 출발, 단계마다 뒤쪽 진형 자리에서 걸어와 빈 시간이 쌓임)은 04번 8장이 요구한 적 없는 이중 강제였고(문서는 좁은 통로의 통과 순서만 정하며 실시간 순서는 `OccupancySystem.TryGateOrderHold`가 이미 같은 키로 중재), `entryReleaseIntervalSeconds ≤ 0`이면 `ReleaseByRoleTier`로 그대로 남아 있다. 앞 유닛이 막혀도 시계가 흘러 뒤 유닛이 영구히 붙들리지 않는다. **입장 중인 유닛은 앞 유닛에 막혀도 돌아가지 않고 기다린다**(2026-10-02, 사용자 요청 "대기하다 입장할 때 유닛에 막혀서 뱅 돌아가는 현상 막아줘 — 앞 유닛이 완전히 들어간 후 들어가도록"): 실제 A*는 점유를 벽으로 보므로 문 통로를 앞 유닛이 막으면 다른 문·방을 거치는 긴 우회를 골랐다(`TryHold`는 구조 경로의 *바로 다음 걸음*만 보므로 앞 유닛이 아직 멀면 우회를 막지 못했다). `OccupancySystem.TryEntryStep`(`TryHold` 맨 앞, `PartyAdvanceSystem.EnteringPlanOf`가 대상 판별 = 출발 허가를 받고 문 먼 쪽 줄을 아직 못 지난 유닛)이 구조 경로(점유 무시)의 다음 걸음을 직접 내딛고, 그 걸음이 같은 진영 유닛에 막혔을 때 막은 유닛이 문 가까운 줄 이후(`PartyFormationMath.IsAtOrBeyondRow` — 통로 안·다음 방 쪽)에 있으면 우회 없이 점유 대기 hold로 기다린다(제자리 아군이면 비켜 달라고 요청, 문턱 통과 순서 `TryGateOrderHold`는 먼저 확인). 막은 유닛이 진형 쪽(문 앞)이면 짧은 비켜 가기로 충분해 기존 판단(대기 vs 우회)에 맡긴다. 6초 미확인 대기 포기가 없고 영구 대기는 입장 단계 상한(60초, `ParkStragglersAtLimit`)이 끊는다. 04번 6장의 "예상 시간 비교 후 대기/우회 선택"을 입장 중에는 "항상 대기"로 바꾼 사용자 결정이다. kill-switch `entryWaitForUnitAheadEnabled`. 다음 방 안쪽 자리에 전원이 모일 때까지 붙들지 않는다(입장 자리는 문을 지나는 방향을 정하는 목적지일 뿐). **입장 이동의 도착 반경은 0이고(`StepGoToSlot`의 `entering`), 입장 단계의 `IsMemberDone`은 대기가 남은 유닛을 항상 "미완료"로 본다**(2026-10-02 플레이 로그) — 입장 자리가 문 먼 쪽 줄 바로 다음 칸(맨 뒤 랭크, 아는 타일이 문 근처뿐일 때)이면 반경 1에서 문 위에 서서 "도착"하고, 통과 전이라 뒤 역할 단계가 영구히 막혔으며 단계 상한·진단 로그도 그 유닛을 "끝낸 것"으로 건너뛰었다.
- **입장 중에는 전투가 진형 유지·문 통과를 덮지 못한다**(2026-10-17, 사용자 신고 "대치거리 때문에 진입하지 않는건지… 원거리 유닛들의 진입이 막히는 문제 지속", 방식은 사용자 선택 "진형 유지 + 문 통과 우선"). 원인(플레이 로그): 열린 문 너머 적이 보이면 Combat(100)이 입장 대기(Tactical 50)를 덮고, 원거리는 사거리 안이면 제자리 사격(`RangedSpacingMath` Hold)이라 마법사(파이어볼 사거리 5)는 문 줄(y=47)까지 가서, 아처(7)는 문 앞에서 서서 통로를 막았다 — 점유 판정이 전투 중 유닛을 '비워질 시간 모름(Busy)'으로 분류해 뒤 유닛이 6초 기다렸다 포기·우회·왕복(`[점유]`·`[진동진단]` 로그)했고 사용자가 수동 이동 명령으로 밀어 넣었다. 입장 정체 진단(15초)은 교전 중 계획 시계가 멈춰 한 번도 찍히지 않았다. 수정: `CombatFSMState.ExecuteCombat` 맨 앞이 `PartyAdvanceSteps.StepInCombat`을 부른다 — 출발 허가 전엔 진형 자리를 지키고(도착하면 이동 없음), 허가 후엔 문 먼 쪽 줄을 지날 때까지 입장 이동(`StepMember`, 시전 없음), 지나면 `StepClearExit`이 출구 구간(far 줄 문 타일 체비셰프 2 미만)을 유닛당 한 번만 벗어나게 한 뒤 일반 전투(`plan.ExitCleared` — 후퇴 ↔ 전진 왕복 방지). 못 나아간 틱(HoldInPlace)에는 원거리(`rangedSkillMinRange` 이상 스킬 보유)만 `EngageTarget(allowMovement:false)`로 그 자리에서 쏘고, 근접은 앞이 적에게 막혔을 때 접근해야 하므로 일반 전투다. `OccupancySystem.TryHold`는 입장 중 유닛이면 전투 상태여도 `TryEntryStep`(앞 유닛 대기)을 쓴다(`IsEligibleMover(allowCombat)`). 포기(IsParked)한 유닛과 입장이 끝난 유닛은 일반 전투. kill-switch `entryPassBeforeCombatEnabled`. 컴파일(오류 0·경고 71)만 확인했고 **플레이 미확인**이다 — 순수 판정 테스트 3건(`PartyFormationTests`)은 추가했지만 미실행(에디터가 열려 있어 `BatchTestRunner`를 못 돌렸다). 확인 포인트: 입장 중 마법사·아처가 문 앞에 서지 않는지, 문을 지난 뒤 출구에서 비키는지, 근접이 막혔을 때 정상 교전하는지.
- **진형·입장 단계는 상한(60초)에서 계획을 중단하지 않고 못 선 인원을 현재 위치에서 인정해 진행한다**(집결과 같은 규칙, 2026-10-01 3차 로그). **돌파 실패(목표 행 문 체력 30초 무진행)는 계획을 중단하지 않는다**(2026-10-01 문서 일치화, 사용자 확정 "진형 복귀 후 재돌파" — 05번 1장 71·73줄: 집결 후에는 흩어지지 않고 진형을 유지) — `PartyAdvanceSystem.RegroupAfterStall`이 같은 계획을 `FormingUp`으로 되돌려 전원이 진형 자리로 물러나게 하고, `RetryNotBefore`(30초 쿨다운)가 지난 뒤 `TickFormingUp`이 다시 `Breaching`을 시작해 리더가 공격 자리를 새로 지시한다(`plan.BreachCycles`가 횟수, 매 사이클 로그). 못 나아갈 때의 계속/후퇴 판단은 후속 리더·후퇴 문서 몫이라 그 전까지는 진형을 유지한 채 재시도를 반복한다. 예전의 "2회째 진형 없이 직행 돌파"(`plan.Direct`)와 "한도 소진 시 개인 행동 복귀 + 쿨다운 재집결"은 문서와 어긋나 폐기했다. `Abort(retry=true)`는 **비정상 중단**(진행할 파티원 없음 등)만 맡는다 — 시도(`Party.AdvanceAttempts`)가 `PartyAdvanceSystem.MaxAttempts`(2) 미만이면 `ReadyToAdvance`를 되살려 다시 지시하고, 한도에 닿으면 `Party.GiveUpAdvance`로 재집결 잠금(`AdvanceFromRoom`)·시도 횟수를 풀고 쿨다운(`RallyBlockedUntil`, 30초) 뒤 집결부터 다시 한다(Begin ↔ Abort 무한 재시작 방지용 안전밸브 — 중단 뒤 `ReadyToAdvance`가 소비된 채 `AdvanceFromRoom`만 남아 파티가 영구 정지하던 문제, 로그 101~107줄). 예전 `AdvancingToNextRoom` 폴백은 문이 적 소유 방에서 `DoorAttack`이 발동하지 않아 문이 안 부서져 쓰지 않는다. 리더 없음·퇴각은 `retry=false`.
- **리더 명령의 전달 범위는 한 규칙이다**(05번 4장, 검증 05-03): `Party.IsReachedByLeaderCommand(리더, 구성원)` — 같은 방이면 거리와 무관하게(방이 있고 같은 방이어야 함, 방 없는 유닛끼리는 같은 방이 아님 — `PartyFormationMath.IsSameRoomForCommand`), 다른 방이면 `PropagationSystem.CanPropagate`를 통과해야 한다. 집결 명령·코어 처리 집결 해제·방 이동 지시(`PartyAdvanceSystem.CollectMembers`와 예전 공동 이동 `HumanWaveManager.IssueCoMovementAdvance`)가 모두 이 헬퍼를 쓴다 — 방 이동 지시는 문서 4장 표가 범위를 명시하지 않아 집결 명령의 연장으로 해석했다. 못 받은 구성원은 개인 행동으로 남고 코어 처리 경로는 매 틱 재발행돼 범위에 들어오면 받는다. 집결 해제를 못 받은 구성원은 `Party.TickPendingRallyRelease`가 같은 방이 되거나 전파 범위에 들어올 때 해제를 전달한다(대기 객체를 기억해 그 사이 바뀐 대기는 건드리지 않음).
- **집결 명령·방 이동 계획 편입·공동 이동 대기 배정을 받으면 상호작용을 시작하기 전 대상으로 이동 중이던 조사는 접는다**(05번 4장 245줄·03번 1장 181줄, 검증 05-04): `Human.ReleaseUnstartedInvestigation()` — `currentInvestigation`은 대상 "선택" 순간부터 채워져 그 유무로는 시작 여부를 알 수 없으므로 `PartyFormationMath.IsInvestigationStarted(PenaltyActive, Progress01)`로 가른다(진행 중이거나 진행도가 남은 중단된 조사는 시작한 것 — 기존 유지·중단 조건대로 끝내고 합류). 접힌 대상은 개인 지도에 남아 나중에 다시 후보가 된다. 집결 자리(`PickGatherSlot`)도 문 앞 통과 구간(`AIMovementHelper.IsWithinDoorClearance`)을 비운다.
- **발견한 문은 파티가 전파하는 정보다**(05번 7장 408·454~456줄, 검증 05-06): `UnitFunction.CastRay`가 문 타일을 시야로 확인하면 `Party.KnownDoorObjects`(문 Id → 위치)에 올리고, `PropagationSystem.TickOngoingObjectPropagation`의 `PropagateKnownDoors`가 코어·함정과 같은 지속 재전파로 아직 모르는 파티원에게 `CanPropagate`가 성립할 때 개인 지도에 등록한다. 리더의 다음 이동 문 후보(`AIMovementHelper.TryFindKnownDoorInCurrentRoom`)는 `PropagationSystem.KnowsDoor`(오브젝트로 등록했거나 문 타일을 직접 확인)로 "아는 문"을 판정하므로 구성원이 본 문을 리더가 쓸 수 있다. 알게 되는 것은 개인 지도 등록뿐이고 방 이동 명령은 리더 결정이다. 파괴된 문은 `objectGrid`에서 사라지므로 다음 이동 후보에서 빠진다(관찰 — 방 경로 선정은 후속 리더·명령 문서 몫).
- **코어 때문에 집결을 해제한 파티는 코어 처리 뒤 곧바로 다시 집결한다**(05번 2장 165~172줄 표 첫 행, 검증 05-02): `Party.OnLeaderLearnsCore`가 진행 중이던 집결·이동 계획을 해제할 때 `ResumeRallyAfterCore`를 켜고, `TryStartRally`가 코어 처리 뒤 방 활동 종료 기준(`IsRoomActivityComplete`) 없이 재집결한다(다른 집결 불가 조건은 그대로). 집결이 없던 상태에서 탐색 중 코어를 처리하면 켜지 않아 기존 파티 종류별 종료 기준을 따른다(표 둘째 행).
- **집결 대상은 생존 파티원 전원이다**(05번 5장 295~307줄, 검증 05-05): `Party.CollectUnaccountedAbsentees`가 명령을 받지 못한 생존 구성원과 리더가 모르는 사망(`PartyDeathRecord.InfoKnownUnits`에 리더 이름 없음)을 미집결자로 보고 집결 완료를 막는다. 기다림의 상한은 기존 집결 60초 근사(교전·경계 중 정지)이고 포기한 이름은 `_givenUpAbsent`로 기억해 다음 집결에서 다시 기다리지 않는다(수색·포기 뒤 진행/후퇴는 후속 문서 몫). kill-switch `rallyAbsenteeWaitEnabled`.
- **입장 자리는 아는 타일에서만 고른다**(04번 0장 12~14줄, 검증 05-06 관찰 4): `PartyAdvanceSystem.IsSlotFree(..., knowledge)` — 입장 자리는 리더(`BeginEntering`)·본인(`RetargetPlanSlot`)의 개인 지도로 바닥이 확인된 타일만. 없으면 방향 목적지/문 먼 쪽 줄 다음 칸. kill-switch `entrySlotKnowledgeEnabled`.
- **개인은 임의로 다음 방에 들어가지 않는다**(04번 10장 578줄·05번 1장 53줄·01번 585줄, 검증 05-01): `Human.TryGetExplorationBounds`가 `lastKnownRoom`(`UnitFunction.SyncRoomAffiliation`) 사각형을 돌려주고, 인류의 프론티어 탐색(`NavigationFSMState`)·무작위 배회·조사 후보(`Unit.ComputeInvestigateTarget`)가 그 방 안으로 제한된다. 방 안에 할 일이 없으면 `HumanIdleSystem`(05번 8장)이 합류한다 — 목적지 해석(아는 리더 → 유효한 집결 위치 → 현재 방의 아는 문 주변 대기 자리(통과 구간 밖) → 시야 넓히기 → 허용 위치 대기)·부재 확인·막힘 기억은 코어 보고 이동과 같은 `PartyCoreReportSystem.StepTowardDestination`을 쓰고(상태는 `Human.idleWait`, `currentWait`가 아님), 리더를 최근 확인했고 곁이면 유지한다. **합류할 리더가 없는 인류(파티 없음·리더 없음·리더 사망)는 방 제한을 받지 않는다**(`Human.TryGetExplorationBounds`가 false — 안 그러면 방 탐색 뒤 영구 정지, 검증 05-07). 예외: 계단 자동 이동, 리더 지시 공동 이동·진형 입장, 코어 처리, 전투 추격(전투 검증 영역). 개인 `DoorAttack`은 유지(문만 부수고, 부순 뒤 이동은 집결 → 리더 결정 → 입장). 안전 해치 `Party.LeaderMayExploreBeyondRoom`: 리더가 `ReadyToAdvance`인데 문을 10초 넘게 못 찾으면 리더만 방 밖까지 탐색. kill-switch `roomBoundExplorationEnabled`.
- **방 경로는 리더가 아는 방 그래프로 정한다**(04번 1장 30~35·47줄, 검증 05-06 관찰 2): `LeaderRoutePlanner`(+순수 `RoomRouteMath`)가 리더가 아는 게이트(파괴된 통로 포함)로 ① 목표 방 직행 ② 구성원이 아직 들어가 보지 않은 방(`Party.HasVisitedRoom`) ③ 막다른 방이면 방문한 방들을 BFS한 되돌이 게이트를 고르고, 고를 게 없으면 예전 `TryFindKnownDoorInCurrentRoom`으로 폴백한다. 이미 열린 게이트는 계획이 돌파 없이 입장한다. kill-switch `leaderRoutePlannerEnabled`. 방 선택의 세부 기준은 문서가 리더 문서에 맡겼으므로 같은 순위 안의 판단은 목표 방 중심 거리 휴리스틱을 그대로 쓴다.
- **보호 포메이션(`Formation`)은 꺼져 있다**(사용자 결정 2026-09-04 "더 자세히 논의해야 해" — `TacticalBehaviorPriorityConfig` `Formation.enabled=false`, 폴백 BT도 주석): 참가 조건(상호작용 시작 순간 `NotifyInteractionStarted` 토큰을 받은 파티원만)·시야 방향은 03번 6장대로 휴면 상태로 남아 있고, 검증 05-08(2026-10-02)에서 두 가지를 고쳤다 — ① 집결 명령·방 이동 계획 편입·공동 이동·문 찾기 추종 배정 시 `Human.currentFormation`을 비운다(05번 9장 526·572줄, 안 비우면 대기가 풀린 뒤 새 모집 확인 없이 호위 재개) ② 호위 자리는 `EscortSlotMath`(03번 6-4·6-5장: 근접 전방 → 좌우 → 가장 가까운 이동 가능 타일, 원거리 후방 2칸 이상 → 좌우 후방 → 가장 가까운 비점유 타일)로 같은 대상 호위 전원을 차례로 배정한다. 둘 다 플레이 미확인 — 다시 켜기 전에 확인할 것.
- **리더의 입장 순서는 문서가 정한 그대로다**(2026-10-02 조사): 04번 8장 337·361줄 "리더도 자신의 역할 순서를 따르며 무조건 맨 앞에 세우지 않는다" — 근접 리더는 근접 단계라 먼저 문을 지나고 지난 즉시 개인 행동으로 풀린다(05번 1장 "방 진입 후에는 개인 탐색·임무 판단으로 전환"). 문서에 "리더는 마지막에 입장"·"리더가 입구에서 파티를 기다림" 같은 규칙이 없어 추가하지 않았다(사용자 지시: 문서에 없으면 넣지 말 것) — 같은 요청이 다시 나오면 문서 근거부터 확인한다.
- **리더의 1초 집결 확인은 입구 시퀀스·층 이동 중에는 건너뛴다**(`Party.TickRoomActivityCheck`, 2026-10-02): 집결 "시도"는 의도가 아니라 리더 `OnUpdate`의 1초 폴링이고, 사전 스폰으로 파티가 0층에 생길 때부터 돌아 `TryStartRally`의 첫 게이트(입구 시퀀스)에서 매번 거절돼 "집결 불가" 로그만 반복됐다. 구성원이 입구 시퀀스 중이거나 리더가 계단 이동 중이면(진행 중 집결이 아닐 때) 호출 자체를 하지 않는다. 전투 후 스윕이 끝난 유닛이 `TryStartRally`를 직접 부르는 경로는 그대로다.
- **대기·집결은 경계에 밀린다**(BT 순서 `Alert` → `Wait`, 문서 03 시스템 v0.6 4-15도 사망 수색이 대기·집결을 중단시킨다고 규정). 유닛이 자리를 못 지키면 먼저 `PartyDiagnostics.DescribeMember` 진단 로그(집결 진행 중 줄·진형 15초 로그)의 경계 종류·보이는 적을 본다 — `GetSubLabel`은 대기를 경계보다 먼저 판정해 경계 중에도 "전술(대기)"로 보인다.
- `AIMovementHelper.FindDoorWaitSlot`은 문이 속한 방 안에서만 자리를 고른다 — 반경 안이라는 이유만으로 문 반대편(닫힌 적 문 너머)을 뽑던 버그(검증문서 "플레이 로그 분석 → 집결 개선" ④).

### 알려진 한계 / 미검증
Unity 플레이 검증을 하지 못했다(컴파일 + `PartyFormationMath` 순수 함수 하니스 38건까지 — 리더 지시 배정·교전 중 시간 정지·진형 복귀 후 재돌파·4단계 입장 흐름은 플레이로만 확인된다). 전투 중인 유닛이 있으면 집결·FormingUp이 그 전투가 끝날 때까지 기다린다. 입구 문을 다음 문으로 잘못 고르는 문제(`TryFindKnownDoorInCurrentRoom`)는 그대로다. 플레이 확인 체크리스트는 검증문서 같은 항목에 있다.

## 인류 방 이탈 금지 + 집결 무한대기 수정 (2026-10-05)

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- **인류는 리더 지시 이동·낙오자 합류·계단/입구 시퀀스 외에는 지금 방을 떠나지 못한다**(사용자 확정 "리더의 명령, 플레이어의 명령 제외, 방을 이탈 불가하게" — 몬스터의 `RoomConfinedMovement`("플레이어 명령 외 방 이탈 불가")와 같은 규칙을 인류에 적용). 예전 `Human.TryGetExplorationBounds`는 탐색·조사 후보·무작위 배회만 방 안으로 가두는 계획 단계 제한이었고 이동 자체는 안 막았다 — 그건 그대로 두고 그 위에 **이동 자체를 막는 하드 제약**을 얹었다.
- **판정은 한 곳**: `RoomConfinementMath`(순수 — 예외 묶음 `Exemptions`·`IsLeaderOrderWait`·`IsLeaveBlocked`) + `Human.IsRoomConfinedNow`/`IsRoomLeaveBlocked(tile)`(프레임 캐시). **적용은 세 곳, 셋이 같은 결론이어야 한다**: `UnitFunction.Move`(실제 걸음 하드 스톱), `AStarMovement.IsTileWalkable`(경로 계획 — 어긋나면 막힌 걸음을 반복하며 얼어붙는다), `DefenseSystem.IsBlockedByRoomConfinement`(회피·점멸은 `ForceMove`라 `Move`를 안 거친다). A* 이동 캐시 키에도 제한 여부가 들어 있다(`_cacheConfined`).
- **`UnitFunction.CanMove`에는 넣지 말 것.** `CanMove`는 "그 칸에 설 수 있는가"를 묻는 자리 선택·후보 평가(집결·진형·입장 자리, 회피 후보 등)도 쓰는데, 명령받은 유닛이 다른 방 자리를 못 고르게 돼 자리 배정이 깨진다(처음 구현했다가 설계 중 되돌림).
- **예외는 "그 틱에 명령을 수행하는 리프"가 연다**(`Human.GrantRoomLeave()` — 그 프레임만 유효): `TacticalFSMState.ExecuteWait`(대기 사유가 `IsLeaderOrderWait`일 때: 집결·방 이동·진형·돌파·입장·문 찾기 추종·문 앞 접근·퇴각), `NavigationFSMState.MoveToStairs`(계단), `HumanIdleSystem.Step`(낙오자 합류). 상태 기반 예외는 입구 시퀀스·플레이어 명령·kill-switch·"따라갈 리더 없음"(파티 없음/리더 없음·사망/리더 본인의 `LeaderMayExploreBeyondRoom`, 기존 영구 정지 방지 규칙)뿐이다. **대기 사유만 보고 풀지 않는 이유**: 집결 대기가 남은 채 전투·경계가 우선한 틱에도 풀리면 전투 추격·소리 접근이 방을 나간다.
- **예외가 아닌 것(금지, 사용자 확정)**: 코어 보고 이동(`ReportingCoreToLeader` — 리더와 다른 방·전파 범위 밖이면 보고하러 걷지 못하고 정박, 보고 의무는 유지), 전투 추격(방 경계에서 멈추고 `combatChaseStuckTurns`로 그 대상을 6초 배제), 소리·간접 인지 접근, 경계 접근, 회피/점멸. 전투 *대상 선정*은 건드리지 않았다 — `AIMovementHelper.IsRoomConfined`(몬스터 전용, 방 밖 적 무시)를 인류까지 넓히면 옆방에서 쏘는 적에게 반격을 못 하므로 일부러 쓰지 않는다.
- **소리 반응 접근에 정체 가드를 넣었다**(`TacticalFSMState.StepSoundApproach`, 인류 한정): 소리 반응 접근은 시간 제한이 없고(워치독 제외) 경계가 대기·집결보다 앞서므로, 방 이탈 금지로 옆방 소리에 닿을 수 없으면 방 경계에서 영구히 서 있게 된다. 거리가 줄지 않는 턴이 `indirectEnemyApproachStuckTurns`(4)를 넘으면 소리 반응을 포기한다.
- 공황·도주 문서가 나오면 이 예외 목록을 재고한다(사용자 지시). kill-switch: `AIBehaviorConfig.humanRoomConfinementEnabled`(false면 예전 소프트 제한만).

### 집결 무한대기 수정
- **원인**: 집결 명령 수신자(`Party._rallyRecipients`)가 집결 시작 순간에 고정돼, 그때 다른 방·전파 범위 밖이던 낙오자는 나중에 같은 방에 와도 명령을 못 받고(`TickPendingRallyRelease`는 해제 전용) 끝까지 미집결자로 남아 파티 전체를 상한까지 붙잡았다. 상한(60초)은 교전·경계 정지로 밀려 최악 180초였고, 코어 보고자는 상한 자체가 없었다. 로그: `디버그 로그.txt` 마지막 "집결 진행 중 — 8명 도착, 미집결자 2명(마법사·주술사)".
- **수정**: ① `Party.TickLateRallyDelivery`(리더 1초 틱) — 시작 뒤 같은 방·전파 범위에 들어온 낙오자에게 집결 명령을 뒤늦게 전달(수신자 처리를 `DeliverRallyCommand`/`GiveRallySlot`으로 뽑아 시작과 공유) ② `EnforceRallyAbsoluteLimits` — 미집결자 대기 절대 상한 `AIBehaviorConfig.rallyAbsenteeMaxSeconds`(60, 정지로 늘리지 않음 — 실제 경과 `_rallyRealStartTime` 기준), 최종 강제 완료(개별 상한 60 + `PartyEngagement.PauseCap` 120초: 자리 미도착·코어 보고자·미집결자 무관, 보고 의무는 유지). 자리 이동 중인 구성원의 개별 상한과 교전 정지는 기존 그대로다.
- 컴파일(오류 0·경고 71)·`RoomConfinementMath` 하니스 21건까지 확인했고 **Unity 플레이는 미확인**이다(체크리스트는 `플레이확인_체크리스트_2026-10-02.txt`의 H 항목).

## 원거리 간격 유지(아처 떨림) + 함정 대응 보완 (2026-10-05)

### 원거리 간격 유지 — 후퇴/접근 사이에 '제자리' 구간
- **증상/원인**: 사용자 신고 "아처가 거의 모든 상황에서 앞뒤·좌우로 빠르게 왔다갔다". `CombatFSMState.ExecuteCombat`의 원거리 이동이 완충 없는 on/off 제어였다 — 스킬 준비 중엔 적이 `HitRange/2`(아처 3칸) 이내면 후퇴, 쿨다운 중엔 거리가 정확히 `HitRange/2+1`(4칸)이 아니면 접근·후퇴해 적이 한 칸만 움직여도 매 행동 틱 앞뒤 왕복(정밀 사격은 지연 200ms·쿨다운 1초라 아처가 특히 심했다). 또 `MoveAwayFromTarget`이 "적 반대편 N칸" 좌표를 A*로 향해, 그 좌표가 벽이면 가장 가까운 도달 노드(옆쪽)로 새 좌우로 떨었다.
- **수정**: `RangedSpacingMath.Decide(dist, 위험거리 HitRange/2, 사거리)` — 위험 거리 이내=후퇴, 사거리 안=**제자리**(쿨다운 중에도 기다렸다 쏜다), 밖=접근. 준비·쿨다운 두 분기가 같은 판정을 쓴다. `MoveAwayFromTarget`은 8방향 이웃 중 적 반대 방향에 가장 가깝고 거리가 실제로 늘며 갈 수 있는 칸을 고르는 한 걸음 후퇴(`RangedSpacingMath.TryChooseRetreatStep`)이고 bool을 돌려준다 — 반대 방향 성분이 없는 옆걸음은 안 고르고 몰리면 false(그 자리에서 싸움). **A*를 안 거치는 걸음이라 방 제한 몬스터(`RoomConfinedMovement`)가 방을 나가지 않게 `LeavesConfinedRoom`으로 같은 규칙을 직접 적용하고, 인류는 `IsRoomLeaveBlocked`를 쓴다.** 영향은 `HitRange ≥ rangedMin(4)` 스킬을 가진 모든 유닛(마법사·주술사 포함)이다. 쿨다운 중 원거리가 4칸까지 접근하지 않고 사거리 안에 머무르므로 교전 거리가 예전보다 멀다.
- **비전투 떨림은 원인 미확정**이다(사용자도 상태·상황을 특정 못 함). 코드로 증명되는 위 전투 원인만 고쳤고, 나머지(점유 충돌 우회↔복귀, 집결·진형 자리 재선택, 합류 목적지 전환, 막힌 목표의 무작위 배회 폴백 등은 후보일 뿐)는 **`OscillationDiagnostics`(임시 진단, `AIBehaviorConfig.oscillationDiagnosticsEnabled`)가 `[진동진단]` 로그**로 잡는다 — 인류 유닛이 최근 6초에 8회 이상 이동하면서 서로 다른 타일이 3개 이하면 그때의 라벨·대기 사유·경계 종류·함정·조사·탐험 목표·전투 대상 거리를 유닛당 10초에 한 줄 남긴다(동작 불변). 원인이 확정돼 고쳐지면 지워도 되는 임시 코드다.
- **2026-11-04 재발 — 전투 중 원거리·지원(아처·사제·주술사)이 공격 없이 좁은 타일을 왕복한다**(사용자 신고 "여전히 아처가 전투 중 공격 안 하고 위아래로 왔다갔다"). 같은 날 Editor.log의 `[진동진단]` 9건이 증거였다: 라벨은 전부 "전투", 6초에 8~16회 이동·타일 2~3개, 적 `근접 탱커`와 거리 2~4 — **아처만의 문제가 아니라 원거리·지원 전체**다. 10-05 수정은 "모든 스킬 쿨다운" 분기(`EngageTarget`의 else)에만 제자리 구간을 넣었고, **"스킬 사용 가능" 분기(키팅 후퇴 → `CanExecuteAgainst` false면 `ChaseTarget`)에는 제자리 구간·히스테리시스가 없다**(후보 H1). 그 밖의 후보: 지원 접근(`TryGeneralHealApproach`/`TryEmergencyProtectApproach`)↔후퇴(H2), 회피 ForceMove(H3), 전투 우선순위/대상 교체 깜빡임(H4). 코드만으로 확정하지 못해 **원인 확정용 계측부터 넣었다(1단계, 동작 불변)**: `CombatDecisionTrace`(`Assets/Script/Unit/Movement/`)가 유닛당 최근 12개 판단(후퇴/후퇴불가/발사/추격(스킬불가)/쿨다운후퇴·접근·대기/근접접근/치유·보호접근/진형입장·유지/차단물파괴/대상교체/회피/점멸/상태 전환)을 남기고 `[진동진단]` 줄 끝에 `최근판단=[-2.0s 후퇴(d3)[정밀 사격] | -1.8s 추격(스킬불가)(d4)[정밀 사격] | …]`로 붙는다(연속 동일 판단은 ×n으로 합침). **2단계 수정은 이 로그 패턴을 받은 뒤에 한다** — 후퇴↔추격(스킬불가) 왕복이면 "스킬 가능" 분기에도 Hold 구간 + 후퇴 직후 접근 금지 시간, 지원 접근↔후퇴면 위험 거리 안 접근 보류, 회피 반복이면 연속 회피 제한, 상태·대상 교체면 전투 유지/대상 고정 시간. 로그 없이 짐작으로 고치지 말 것(이 영역은 단발 수정이 이미 두 번 어긋났다). 주의: `[진동진단]`의 이동 횟수는 유닛 자신의 행동 틱 안에서 바뀐 위치만 센다(`GameSession.ProcessUnitAction`) — 비동기 회피 ForceMove는 거기 안 잡힐 수 있어 판단 목록의 "회피"로 따로 본다. 컴파일(오류 0·경고 71)과 콘솔 하니스 11건(실제 `CombatDecisionTrace` 코드)까지 확인했고 Unity 테스트(`OscillationTests` 신규 6건)와 재현은 미확인이다.
- **2026-11-04 재발 원인 확정 + 수정 — ㄱ자 모퉁이에서 "후퇴 → 시야 상실 → 전파적접근" 왕복**(사용자 신고 "여전히 왔다갔다, 주로 ㄱ자 길에서의 적 조우"). 새 `[진동진단]` 로그의 `최근판단`이 원인을 확정했다: `아처형 … 최근판단=[상태[전투>전술(조사)] | 후퇴(d3) | 상태[전술(경계)>전투] | 상태[전투>전술(조사)] | 후퇴(d3) | …]`, 약 0.5초 주기. 사슬: ① 위험 거리(`HitRange/2`=3) 안이라 `EngageTarget`이 한 걸음 후퇴(시야 조건 없음) → ② ㄱ자 모퉁이에서 물러나자 적이 벽에 가려 `personalSpottedEnemies`가 비고 `Combat.GetPriority`=0이라 FSM이 Tactical로 내려감 → ③ 다른 파티원이 적을 계속 보고 있어 `PropagateEnemySighting`이 매 틱 적 위치를 갱신해 주므로 `CanStartIndirectEnemyApproach`(적 시야에 없을 때)가 통과해 "전파적접근"이 적 쪽으로 한 걸음 → ④ 다시 보여 전투 → d3 → 후퇴. 후보 H1(스킬불가 추격)·H2(지원 접근)·H3(회피)는 이 로그에선 해당 없었다(H4 상태 깜빡임이 결과였고 원인은 후퇴가 시야를 잃게 하는 것). **수정(사용자 확정 "시야를 잃는 후퇴는 하지 않는다")**: `RangedSpacingMath.TryChooseRetreatStep`에 `keepsSight` 술어와 `out RetreatRefusal`(None/Cornered/WouldLoseSight) 오버로드를 더했고, `AIMovementHelper.MoveAwayFromTarget(unit, target, out refusal)`이 후보 칸에서 적까지 직선(`SkillAction.HasClearLineFrom` — `HasClearLineTo`를 출발 좌표로 일반화, 시야와 같은 불투명 규칙)이 열려 있는 칸만 허용한다. 시야를 유지하는 칸이 없으면 후퇴를 포기하고 그 자리에서 싸운다(쿨다운 분기는 제자리 대기) — 기존 "몰림" 경로와 같다. **현재 칸에서 이미 직선이 막혀 있으면 시야 조건을 적용하지 않는다**(모든 후보가 거절돼 영구히 못 물러나는 것 방지). kill-switch `AIBehaviorConfig.rangedRetreatKeepSightEnabled`. 계측 `CombatDecisionTrace`는 그대로 두고 거절 이유를 `후퇴불가[시야유지|몰림|회피쿨다운]`로 남긴다. **알려진 한계**: 시야(대칭 섀도캐스팅)와 직선 판정(브레젠험)이 타일 모서리에서 달라 드물게 시야를 잃을 수 있고, 대신 적이 더 가까이 붙은 채 싸운다. "후퇴 직후 N초 전파 접근 억제" 같은 상태 전환 완충은 넣지 않았다(재발하면 새 `최근판단`으로 판단). **검증**: 전체 재빌드 오류 0·경고 71, `RangedSpacingTests` 22건(신규 5건: 로그 기하 그대로의 ㄱ자 격자에서 시야를 잃는 후퇴 거절 / 시야 조건 없으면 예전처럼 후퇴 / 같은 열 직선 복도는 후퇴 / 시야 유지 칸과 잃는 칸이 섞이면 유지 칸 선택 / 몰림과 시야 상실 구분) 포함 프로젝트 사본 Unity 배치 테스트 전체 1054건 중 실패 30건이 기준선과 같은 8개 픽스처뿐(회귀 0). **미확인**: 실제 ㄱ자 복도 재현(Unity 플레이)과 `AIMovementHelper`의 "현재 칸이 이미 막혔으면 조건 미적용" 분기는 유닛·세션이 필요해 테스트로 못 닫았다 — 사용자가 같은 시나리오를 다시 돌려 새 `[진동진단]` 줄을 확인해야 한다.

### 함정 대응 보완
- **다른 함정 대응 중인 발견자는 새 함정으로 덮어쓰지 않는다**(`TrapPartySystem.OnTrapDiscovered`): 예전엔 `BeginDiscovererResponse`가 `currentTrapInteraction`을 통째로 새로 만들어 해제 진행도·담당 상태를 잃고 그 함정을 기다리던 파티원이 기한 만료까지 멈췄다. 새 함정은 개인 지도 등록·전파(3×3 회피)까지만 하고 조율 기록에 `Deferred`+`DeferredBusy`로 남긴다. 한가해진 같은 방 유닛이 `TickAdoptBusyDeferred`(`UnitFunction.OnUpdate` 0.1초 틱)로 이어받는다 — 집결·공동 이동·전투·경계·조사 중이면 안 받고(03번 8장), 같은 방 제한은 인류 방 이탈 금지와 맞춘 것이다. **집결·이동 때문에 보류한 기존 `Deferred`에는 이어받는 틱이 없다**(기존 동작·문서 유지).
- **해제·파괴 중 함정을 바라본다**(`TacticalFSMState.FaceTrap` — `MoveToTrap` 도착·`TrapDisarmPerform`·`TrapDestroy`): 이동 마지막 방향이 함정을 안 향한 채 해제하던 부자연스러움. 코어·문 채널링과 같은 패턴(방향+스프라이트 짝)이고 `ResolveVisionDirection`의 최하위 폴백 후보(Moving: currentDir)가 유지한다.
- **0→1층 입구에서 먼저 올라온 유닛이 파티원 도착 전에 바로 해제하는 것은 문서 규정대로이며 사용자가 현행 유지로 확정했다**(03번 8장: 웨이브 시작 전 최고 성공률 유닛이 직접 발견하면 응답 대기 생략, 입구 구간 보류 규정 없음 — 집결·공동 이동 중 해제 담당 금지만 있다). 보류를 넣자는 제안이 다시 나오면 이 확정부터 확인할 것.
- 컴파일(오류 0·경고 71)·실제 NUnit 테스트 파일 39건(`RoomConfinementTests`·`RangedSpacingTests`·`OscillationTests`를 NUnit 대용 껍데기로 콘솔 실행)까지 확인했고 **Unity 플레이는 미확인**이다(체크리스트 I 항목).

## 문 구조 — 방 쪽 줄(1×2) 묶음이 문 오브젝트 하나 (2026-10-01)

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- **문 오브젝트 = 게이트의 한 줄(폭 2 → 1×2).** 게이트당 두 개(A방 쪽·B방 쪽)이고, 묶는 기준은 `GetGateDoorTiles`의 줄 순서가 아니라 **각 타일이 실제 속한 방**(`DoorGeometry.GroupByRoom` + `DoorSystem.GetGateDoorGroups`가 `roomGrid`를 연결 — `MapRandering.ExcludeOwnGateDoorTiles`와 같은 이유로 순서는 기하학적 규칙일 뿐 방과 무관). 한 방이 두 줄을 다 차지하는 비정상 데이터는 줄 단위로 분리한다.
- **체력·개폐·소유 진영·파괴·재설치가 묶음 단위로 한 번에 처리된다.** 체력은 묶음당 `DoorMaxHp`(300 — 한 레인을 뚫는 데 필요한 near+far 600은 예전과 같다), 재설치 비용 `DoorRepairStoneCost`(100)도 묶음당이다. 묶음의 어느 칸이든 접근 시도·보유 진영 유닛이 있으면 문 전체가 열린다. `RemoveDoor(pos)`는 pos가 어느 칸이든 묶음 전체를 제거한다. 소유 진영은 **그 묶음이 붙은 방**의 최초 방 소유 스냅샷(파괴+재설치로만 바뀜 — 기존 규칙 그대로).
- **멀티 타일 오브젝트는 별칭으로 등록한다**: `InteractableObject.OccupiedTiles`의 모든 타일이 `objectGrid`에서 같은 오브젝트를 가리키고(`GameSession.SpawnObject`), 제거도 별칭 전부(`ObjectSpawner.CollectObject`). 그래서 타일 키로 조회하는 코드(`IsBlockedByClosedDoor`, 시야 차단, 클릭 선택, `GetObjectVisual`, `IsDoorTile`)는 수정 없이 어느 칸에서나 동작한다. `Position`은 대표 타일(가장 작은 좌표). **`objectGrid.Values`를 순회하는 코드는 문이 두 번 나온다**(현재 `TryFindKnownDoorInCurrentRoom`·`ComputeInvestigateTarget`(문 제외)·`HasKnownRecoverableInRoom`(전리품만)은 무해 — 새 순회를 추가할 때 확인).
- **인접 판정은 "오브젝트의 어느 타일에든"이다**(`InteractableObject.IsAdjacentTo`/`NearestTileTo`): `UnitFunction.OnUpdate` 채널링 블록, 플레이어 우클릭 공격(`ExecutePlayerAttackObject`, 클릭한 칸이 아니라 가장 가까운 칸으로 접근), 진형 돌파(`StepBreach`). `FindHostileExitDoor`는 원래 가장 가까운 타일을 고르므로 그 칸 인접 = 문 전체 인접이라 그대로다. 코어/함정은 한 칸이라 기존과 같다.
- **비주얼은 로직과 달리 두 장이다**(사용자 확정 2026-10-01 "기존처럼 양쪽으로 젖혀지는듯이, 2개의 스프라이트가 존재하게 — 2개를 묶어서 1개처럼 동작"): 문 오브젝트(체력·개폐·파괴·소유 진영·통행·채널링 판정)는 하나이고, 비주얼 루트 하나(중심, 회전 없음 — 진행 막대와 파괴 이펙트가 두 짝 중앙에 붙음) 아래에 **칸마다 자식 스프라이트 한 장 + `ShadowCaster2D`**(`GameSession.CreateDoorLeaves`, `DoorLeafVisual` 표식)를 둔다. 각 짝은 예전 한 칸 문과 똑같이 자기 타일 중심에서 수평 게이트 90도 회전으로 그려지고, `DoorSystem.UpdateProcess`가 열림/닫힘 스프라이트를 **짝 전부에 같이** 바꾼다. 늘려 그리는 방식(`StretchScale`)은 폐기. 재설치 고스트도 `PlacementGhost.UpdateTiles`로 칸마다 한 장씩 보여 준다. **뒤쪽 짝은 좌우 반전한다**(`DoorGeometry.IsMirroredLeaf` — 앞쪽 절반 그대로·뒤쪽 절반 반전): `door_open` 아트는 왼쪽 7열에만 문짝이 있어서 같은 스프라이트를 그대로 두면 두 짝이 같은 방향으로 젖혀진다. 반전하면 두 문짝이 바깥 양 끝으로 갈라지는 양쪽 여닫이가 된다(수직 게이트는 왼→오른쪽, 수평 게이트는 90도 회전이라 아래→위쪽 순서로 같은 규칙). 반전은 `flipX`가 아니라 로컬 스케일 x=-1로 해서 `ShadowCaster2D`도 같이 뒤집히게 한다. 재설치 고스트(`PlacementGhost.UpdateTiles`)도 같은 규칙을 쓴다.
- **방 도달성(`IsGatePassableForFaction`)은 두 방 쪽 문이 모두 통행 가능해야 한다**(예전엔 한 줄의 첫 타일만 대표로 봐 반대쪽 문이 막혀 있어도 "도달 가능"으로 판정할 수 있었다).

### 알려진 한계 / 미검증
Unity 플레이로 눈 검증을 못 했다(컴파일 + `DoorGeometry`/`InteractableObject` 헬퍼 하니스 14건 — 늘린 스프라이트·그림자·진행 막대 위치·재설치 고스트·한 칸만 접근해도 두 칸이 같이 열리는지는 플레이로만 확인). 한 줄이 한 번에 부서지므로 예전의 "2*2 통로에 한 칸만 뚫린 상태"는 더 이상 생기지 않는다.

## Assets 폴더 구조 (2026-10-02 정리)

**에셋(그림·프리팹·데이터)은 종류별로, 스크립트는 기능별로 둔다**(2026-10-02 사용자 확정, 3단계 정리 —
미사용 삭제 → Resources·Editor 정리 → 종류별 재배치). 새 에셋은 아래 자리에 둘 것.

| 폴더 | 넣는 것 |
|---|---|
| `Art/Sprites/{Units/Human, Units/Monster, Death, Weapons, Objects, Tiles, UI, VFX}` | 스프라이트, 스프라이트 라이브러리 |
| `Art/Animations/`, `Art/Materials/`(VFX용은 `VFX/`), `Art/Shaders/` | 애니메이터·클립, 머티리얼, 셰이더 |
| `Prefabs/UI/` | Haare UI 패널 전부(Addressables로 로드) |
| `Prefabs/Units/` | 유닛 타입 프리팹(Addressables 주소 `Units/{타입명}`, 라벨 `Units`) |
| `Prefabs/VFX/` | VFX, 투사체, 횃불(코드가 로드하는 것은 Addressables 주소 `Prefabs/VFX/...`) |
| `Data/` | `units`/`skills`/`weight_events.json`, `map.json`, `WaveData`, `AI/`(FSM+BT 설정), `Encyclopedia/`, `MapThemes/` |
| `Resources/` | **`DOTweenSettings`만**(DOTween이 Resources에서 찾는다) — 새 에셋을 넣지 말 것(아래 "에셋 로딩 = Addressables" 참고) |
| `Editor/{Tools, Disposable, Misc, Inspectors, Auto}` | 에디터 스크립트 — 앞 셋은 아래 메뉴 3분류와 1:1, 메뉴 없는 인스펙터·자동 실행 훅은 뒤 둘 |
| `Script/`, `Tests/`, `Scenes/`(빌드: Title, ssh), `Settings/` | 그대로 |
| `Haare/`, `Plugins/`, `Packages/`, `TextMesh Pro/`, `AddressableAssetsData/` | 외부 — 정리 대상 아님 |

- **옮길 때는 파일과 `.meta`를 반드시 같이 옮긴다**(또는 Unity 안에서 옮긴다) — GUID가 유지돼야 씬·프리팹
  참조가 안 끊긴다. 에디터가 이 프로젝트를 열고 있을 때 밖에서 옮기지 말 것.
- **위치에 묶여 있어 옮기면 코드도 고쳐야 하는 것**: `Data/units.json`·`skills.json`·`weight_events.json`(`"Assets/Data/..."`·`Application.dataPath`로 직접 읽음 —
  `JsonToUnitPrefabConverter`, `UnitVisualDefinition`, `WeightEventTable`), 씬 이름 `ssh`(`TitlePresenter`·
  `GameSettingsPanel` 상수), 에디터 툴의 `"Assets/..."` 경로 상수. Addressables는 주소가 경로와 무관해 자유롭게 옮겨도 된다.
- **옛 경로 대응**(지난 구현현황 문서에 남아 있음): `Sprite/Char`·`Sprite/Mon` → `Art/Sprites/Units/Human`·`Monster`,
  `Sprite/{Death, Weapon, obj}` → `Art/Sprites/{Death, Weapons, Objects}`, `VFX/Sprite` → `Art/Sprites/VFX`,
  `VFX/Material` → `Art/Materials/VFX`, `VFX/Shader` → `Art/Shaders`, `VFX/Prefab` → `Prefabs/VFX`, `Asset/*` → 종류별,
  `Resources/Prefabs/<UI 패널>` → `Prefabs/UI`, `Resources/Themes` → `Data/MapThemes`, `Resources/Atras.png` →
  `Art/Sprites/Tiles`, (Addressables 전환) `Resources/Units` → `Prefabs/Units`, `Resources/Prefabs/VFX` → `Prefabs/VFX`,
  `Resources/obj` → `Art/Sprites/Objects`, `Resources/{Tile_StoneWall, FloorTexture, Tile/TileSpriteLibrary}` →
  `Art/Sprites/Tiles`, `Resources/attackZone` → `Art/Sprites/VFX`, `Resources/UI` → `Art/Sprites/UI`,
  `Resources/{Data/map.json, WaveData}` → `Data`, `Resources/MapColorTheme_FloorAssignments` → `Data/MapThemes`,
  `Resources/FSM+BT` → `Data/AI`, `Script/Editor`·`Script/Wave/Editor`
  → `Editor/...`, `Script/Encyclopedia/*.asset` → `Data/Encyclopedia`.
- **일부러 남긴 것**: 참조가 없지만 팀원이 만든 에셋(LJR·SampleScene 씬, `VFX_Bang`/`VFX_GuardBreak`, 미사용 머티리얼 2개,
  몬스터 아트 Dullahan/Warewolf/WindupKnight, `Haare/Demo`)은 사용자 결정으로 지우지 않았다. `문서/`도 Assets 안에
  그대로 둔다(사용자 결정). 루트의 `DefaultVolumeProfile.asset`·`UniversalRenderPipelineGlobalSettings.asset`은 URP
  패키지의 기본 위치(`UniversalRenderPipelineGlobalSettings.defaultPath = Assets/...`)라 `Settings/`로 옮기지 않는다.
- 저장소 루트(Assets 밖)는 `.gitignore`가 빌드 결과물(`/*.build/`, `/*.build.zip`)과 IDE 솔루션(`*.slnx`)을 막는다 —
  빌드·작업용 임시 파일은 루트에 커밋하지 말 것(2026-10-02에 08.26 빌드 212MB·에이전트 작업물 등을 걷어냈다).

## 에셋 로딩 = Addressables (Resources 금지, 2026-10-02)

**코드가 에셋을 불러올 때는 항상 Addressables를 비동기로 쓴다**(2026-10-02 사용자 확정 — "앞으로의 모든 작업물도
똑같이 적용"). `Resources.Load`/`Resources.LoadAll`, Addressables의 `WaitForCompletion` 같은 블로킹 로드는 쓰지 않는다.
`Assets/Resources/`에는 `DOTweenSettings`(DOTween 요구)만 남았고 새 에셋을 넣지 않는다.

### 새 에셋을 코드에서 불러오는 절차
1. 에셋을 위 "Assets 폴더 구조"의 종류별 폴더에 둔다.
2. Addressables 그룹(`Default Local Group`)에 주소를 등록한다 — Unity에서 Addressable 체크 후 주소 입력, 또는 에디터
   툴이 만드는 에셋이면 저장 직후 `AddressablesEntryUtil.EnsureEntry(경로, 주소, 라벨)`(`Assets/Editor/Tools/`)을 부른다
   (JsonToUnitPrefabConverter·FSM+BT 설정 생성·Map Generator·타일 색상 테마 창이 이미 그렇게 한다). 에디터가 닫혀
   있을 때 직접 할 때는 `Default Local Group.asset`의 `m_SerializeEntries`에 GUID 오름차순, 비ASCII 주소는 `"\uXXXX"`
   이스케이프로 넣는다(Unity가 저장하는 형식). 라벨을 새로 쓰면 `AddressableAssetSettings.asset`의 `m_LabelNames`에도 추가.
3. 주소 문자열은 `AssetKeys`(`Assets/Script/AssetLoading/AssetKeys.cs`)에 상수로 추가한다 — 코드에 주소 리터럴을 흩뿌리지 말 것.
4. `GameAssets`(같은 폴더)로 불러온다: `LoadAsync<T>(key)`, 스프라이트는 `LoadSpriteAsync(key[, 서브스프라이트 이름])`
   (Sprite Mode가 Multiple인 텍스처도 동작하도록 `IList<Sprite>`로 받아 고른다 — `LoadAsync<Sprite>`를 직접 쓰지 말 것),
   라벨 전체는 `LoadByLabelAsync<T>(label)`. 같은 주소는 한 번만 로드되고 게임 수명 동안 유지되며, 한 번 읽고 버릴
   큰 에셋만 `Release<T>`한다(맵 json).

### 언제 await하나 (사용자 확정: "소유 시스템 Initialize에서 await 적재")
- **이벤트 시점에 한 번 쓰는 것**(VFX 재생, 설치 모드 고스트, UI 스프라이트)은 그 메서드를 async로 만들어 그 자리에서
  await한다. 로드 중에 상황이 바뀌었을 수 있으니 await 뒤에 "아직 유효한가"를 확인할 것(예: `Unit.StartAttackObjectVfxAsync`,
  `PlacementGhost.ShowAsync`의 `stillWanted`). 두 번째부터는 캐시돼 같은 프레임에 끝난다.
- **매 틱·스폰 순간처럼 await할 수 없는 곳에서 읽는 것**(유닛 프리팹·AI 설정·오브젝트/문/안개 스프라이트 등)은 그
  에셋을 쓰는 시스템이 async 초기화에서 미리 await해 필드에 들고 있는다. 지금은 `GameSession.Initialize` 맨 앞의
  `UniTask.WhenAll(...)`이 그 지점이다(`AIConfigLoader.LoadAsync`, `UnitSpriteManager.LoadAsync`, `DoorSystem`/`FogOfWarSystem`의
  `LoadAssetsAsync` 등) — 새 시스템이 스폰·틱 중에 동기로 읽을 에셋이 생기면 여기에 `LoadAssetsAsync`를 추가한다.
  유닛 생성·오브젝트 스폰 흐름 자체를 async로 바꾸지 않는다(사용자 확정 — 스폰 직후 로직이 깨질 위험만 있고 이득이 없다).
- `NativeRoutine.Initialize`에서 `await base.Initialize(cts)` 뒤에 로드를 await하면 `isInitialized`는 이미 true다 —
  로드 완료를 다른 시스템이 기다려야 하면 그 시스템이 직접 같은 Load를 await하게 한다(GameAssets가 같은 로드를 공유).

### 알려진 사항
- 에디터 Play는 `AddressablesPlayModeSetup`이 "Use Asset Database"로 고정해 Addressables 빌드 없이 돈다. 플레이어 빌드는
  Addressables 콘텐츠 빌드가 함께 돌아야 한다(설정 `m_BuildAddressablesWithPlayerBuild: 0` = 에디터 환경설정 기본값,
  기본은 플레이어 빌드 때 같이 빌드).
- 2026-10-02 전환 시점에 Unity 플레이 검증은 못 했다(Unity 없이 `dotnet build`로 Assembly-CSharp·Editor 컴파일만 확인).
  `Assets/Tests`는 Assembly-CSharp 안에 있어 `UnityTest`(UnityEngine.TestRunner)를 못 쓴다 — 로드가 필요한 테스트는
  `MapRandering.DoRandering`(동기 렌더링, 미적재 시 단색 폴백)처럼 로드와 처리를 나눠 동기 경로를 테스트한다.

## 유니티 상단 메뉴 구조 (Tools(new) / Disposable / Tools, 2026-10-02)

**에디터 툴은 세 최상위 메뉴로 나눈다**(2026-10-02 사용자 확정 — 분류 근거와 툴별 판정은
`Assets/문서/요약및 재정리/에디터툴_정리_2026-10-02.md`):

| 메뉴 | 넣는 것 | 현재 항목 |
|---|---|---|
| `Tools(new)/` | 게임이 읽는 데이터를 **만들거나 조회**하는, 계속 쓰는 도구 | `유닛/`(JSON → 유닛 프리팹 생성, FSM+BT 설정 에셋 생성), `맵/`(Map Generator, 타일 색상 테마), `맵 뷰` |
| `Disposable/` | 한 번 돌리고 끝나는 일회용 도구(기존 에셋 패치, 프리팹·씬 1회 생성) | `유닛/`(보스 골렘 2종), `VFX/`(ParticleLifetimeController 부착, 투사체 세팅기), `UI/`(타이틀·설정·키 가이드·Haare UI 생성, 빈 패널 프리팹 5종, UI 어드레서블 연결, Fix GameCompositionRoot) |
| `Tools/` | 그 외 | `GrimArchive/오펜스 시스템 디버그 툴`, `Haare/Addressables: Use Asset Database`, `Demigiant/`(DOTween, 옮길 수 없음 — 아래 2번) |

- **새 툴을 만들 때 먼저 어느 쪽인지 정할 것.** 계속 쓰는 생성·조회 도구면 `Tools(new)/<그룹>/`,
  일회성이면 `Disposable/<그룹>/`. 파일도 같은 이름의 폴더(`Assets/Editor/Tools/<그룹>/`,
  `Assets/Editor/Disposable/<그룹>/`, `Tools` 메뉴는 `Assets/Editor/Misc/`)에 둔다. `Tools(new)`의 유닛 그룹은 하위에 몬스터/인간을 두기로 했다
  (`units.json`의 `unitClass` 기준 — Monster·Wild는 몬스터, Human은 인간). 지금은 몬스터/인간
  전용 메뉴 툴이 없어 하위 메뉴를 만들지 않았다.
- 메뉴 경로를 옮기면 그 경로를 안내하는 주석·로그 문구도 같이 고칠 것(예: `GameSession`의 맵 로드
  실패 로그가 Map Generator 위치를 안내한다).

### 이전 이력 (2026-09-27, Tools / Tools(new))

**핵심 사실 — "Tools"는 이름을 바꿀 수 있는 별도 객체가 아니다.** Unity는 `[MenuItem("Tools/...")]`
처럼 문자열이 "Tools/"로 시작하는 게 하나라도 있으면 그 이름의 최상위 메뉴를 자동으로 만든다.
"Tools를 다른 이름으로 바꾼다"는 건 결국 그 문자열들을 전부 바꾸는 것과 동일하다.

같은 날 안에서 두 번 뒤집힌 결정이라 순서를 남겨둔다:
1. 처음엔 기존 `Tools/*`·`GrimArchive/*` 항목 전부(24개 파일, 29개 `[MenuItem]`)를
   `Tools(old)/...`로 옮겨 `Tools`와 분리했다.
2. `Assets/Plugins/Demigiant/DOTween/Editor/DOTweenEditor.dll`에 미리 컴파일된
   `Tools/Demigiant/DOTween Utility Panel`은 소스가 아니라 바이너리 안의 문자열이라 옮길 방법이
   없다(`Menu.RemoveMenuItem` 비공개 API + 리플렉션 우회안은 있지만, DOTween 업데이트 시 깨질 수
   있어 사용자가 기각) — 즉 `Tools`라는 최상위 메뉴 자체는 DOTween 때문에 절대 완전히 없어지지
   않는다.
3. 그럴 거면 굳이 `Tools(old)`로 나눠둘 이유가 없다고 판단해(사용자: "으악. 그럼 tools old에
   있는 내용들을 전부 tools에 넣자") **다시 전부 `Tools/...`로 되돌렸다** — 최종 상태는 기존
   그대로: GrimArchive 관련 항목은 `Tools/GrimArchive/...`, 나머지는 `Tools/...` 그대로이고
   `Tools/Demigiant/...`(DOTween)와 그냥 공존한다.

당시 관례는 "새 에디터 툴의 `[MenuItem]`은 `Tools(new)/...` 아래에 만든다"였고, 2026-10-02에 위
3분류로 확장됐다. 다만 "실행 한 번으로 끝나는 일회성 에셋 준비" 성격이 강해 사용자가 굳이 메뉴가 필요 없다고 판단한
경우(예: 벽 자동 타일 스프라이트 라벨 슬롯 — 아래 섹션 참고)는 GUI 없이 코드만 추가하고 끝내기도
한다. 다시 "old/new로 나누자"는 제안이 나오면 위 1~3번 히스토리부터 공유할 것(같은 시행착오를
반복하지 말 것).

## 벽 자동 타일 연결 + 색상 테마 (회의록 2026-09-27)

### 배경

정림(아트)·송성현(사용자) 회의록(`Assets/문서/공식문서/회의록 09.27.md`) 기반 2가지 작업.
구현현황은 `Assets/문서/구현현황/구현중/벽자동타일_색상테마_구현현황_2026-09-27.txt`(또는 그 이후
최신본) — 이 시스템을 다시 손댈 때는 그 문서부터 확인할 것(다른 구현현황 문서와 동일 관례).

1. **벽 자동 타일 연결**: 벽 타일을 배치하면 주변 8방향 연결 상태를 보고 10종(직선 2 + 외곽 모서리
   4 + 안쪽 모서리 4) 중 적절한 스프라이트를 자동 선택한다. 순수 판정 함수는
   `Assets/Script/Randering/WallAutoTileMath.cs`(`WallVariant` enum + `SelectVariant`, 우선순위:
   안쪽 모서리 > 바깥쪽 모서리 > 직선 > 예외 Horizontal 폴백), 단위테스트는
   `Assets/Tests/WallAutoTileTests.cs`. `MapRandering.RenderFloor`가 Wall 타일마다 `BuildWallMask`
   (기존 셰도우캐스터용 헬퍼 재사용)로 만든 층 전체 bool 격자에서 8방향을 샘플링해 판정하고,
   `wallShapeTiles[10]`(각 변형의 실제 Tile)에서 골라 배치한다 — 기존 `PickRandomVariant`(완전
   랜덤)를 대체했다(바닥 타일은 그대로 랜덤 유지, 이번 변경과 무관). 실제 스프라이트는
   `Assets/Art/Sprites/Tiles/TileSpriteLibrary.spriteLib`의 "Wall" 카테고리에서
   `WallAutoTileMath.GetSpriteLibraryLabel`이 반환하는 라벨(`Wall_Horizontal`/`Wall_Outer_TL` 등
   회의록에 명시된 이름 그대로)로 조회한다. 사용자가 명시적으로 "tools에 넣지 말고"라고 확정해서
   별도 EditorWindow/메뉴 없이 코드+슬롯 준비까지만 했다 — **10개 라벨 자체는 2026-09-27에 이미
   `TileSpriteLibrary.spriteLib`를 직접 편집해 만들어뒀다**(기존 "Base" 라벨 1개를 10개로 교체,
   전부 당장은 기존 wallSprite(Tile_StoneWall)를 임시로 가리킴 — 라벨을 새로 만들 필요는 없고, 이제
   정림이 Sprite Library Editor(Window > 2D > Sprite Library Editor)에서 그 10개 라벨 각각의
   스프라이트만 실제 아트로 교체하면 코드 변경 없이 바로 반영된다). `.spriteLib`는 YAML이지만
   `SpriteLibrarySourceAssetImporter.OnImportAsset`이 라벨 `m_Hash`를 신뢰하지 않고 `m_Name`에서
   항상 새로 계산하므로(`Library/PackageCache/com.unity.2d.animation@.../Editor/SpriteLib/
   SpriteLibrarySourceAsset/SpriteLibrarySourceAssetImporter.cs` 확인) 손으로 편집해도 해시를 맞출
   필요가 없다 — 다만 이건 이 자산의 구조를 직접 확인하고 내린 예외적 판단이고, 일반적으로는 여전히
   "Unity Editor 환경" 메모의 원칙(프리팹 등은 손으로 YAML 편집 금지, 메뉴 툴을 거칠 것)을 따른다.
2. **색상 초기값 테마**: 런타임 조정이 아니라 "같은 스프라이트로 다른 테마 표현"용 생성 시점 틴트
   (정림 확정: "RGB 초기값만... 런타임 변경이 당장 필수가 아녀서"). `MapColorTheme`
   (`Assets/Script/Randering/MapColorTheme.cs`, `[CreateAssetMenu]` ScriptableObject —
   themeName/wallColor/floorColor)를 여러 개 만들어 보관한다. **층별로 다른 프리셋을 배정할 수
   있다**(2026-09-27 같은 날 후속 요청 "층별 색깔 프리셋 지정 가능하게 바꾸자" — 처음엔 "활성 테마"
   1개만 전 층 공통 적용이었다가 교체) — `MapFloorColorThemes`
   (`Assets/Script/Randering/MapFloorColorThemes.cs`, defaultTheme + 층별 리스트)가
   `Assets/Data/MapThemes/MapColorTheme_FloorAssignments.asset` 단일 인스턴스로 저장되고,
   `Tools(new)/맵/타일 색상 테마`(`Assets/Editor/Tools/Map/MapColorThemeWindow.cs`)의 "층별 테마 배정" 섹션
   (이 프로젝트는 `FloorId` 0~3 고정 4개 층이라 "기본값"+"0~3층" 5개 `ObjectField`)이 이 에셋을
   편집한다. `MapRandering`은 이제 벽/바닥 Tile을 전 층 공유가 아니라 층마다
   `GetOrBuildFloorTileSet(floorIndex)`로 따로 구워 캐시한다 — 그 층에 명시 배정이 없으면
   `defaultTheme`, 그것도 없으면 흰색(원본 그대로) — 다음 맵 생성부터 반영, 실시간 반영 아님. 이
   층별 캐시(`_floorTileSets`)는 `BuildTileCache`가 매 맵 생성(재생성 포함)마다 비우므로, 배정을
   바꾼 뒤 맵을 다시 생성하면 바로 반영된다(세션을 새로 시작할 필요 없음 — 처음엔 세션당 한 번만
   굽고 재사용해 재생성해도 안 바뀌는 문제가 있었는데, 이 확장 작업 중 같이 고쳤다).

### 다음에 이 시스템을 확장할 때

1. `벽자동타일_색상테마_구현현황_2026-09-27.txt`(또는 그 이후 최신본) 맨 위 "다음 우선순위 구현
   후보" 확인 — 실제 벽 아트 10종은 아직 없고, 색상 테마도 층별 배정을 다시 해줘야 하는 상태다
   (기존 "테스트" 프리셋 자체는 안 사라짐, 재연결만 필요)라고 적혀 있다.
2. T자/십자/벽 끝부분(`Wall_End_*`/`Wall_T_*`/`Wall_Cross`)이 필요해지면
   `WallAutoTileMath.SelectVariant`의 예외 폴백 분기부터 확장할 것 — 지금은 전부 Horizontal로
   뭉뚱그려진다.
3. 새로 구현/연결한 게 있으면 구현현황 문서를 직접 갱신한다(다른 구현현황 문서와 동일 관례).

## 유닛 애니메이션 슬롯 — 프리팹에 클립을 꽂는 자리 (2026-10-09)

### 배경
옛 `UnitAnimationController`(Idle/Walk)는 어떤 프리팹에도 붙어 있지 않던 죽은 코드였고 `Char.controller`는 전이가 없어 Walk가 재생된 적이 없다.
팀원의 본 리깅 샘플(`Assets/Asset/SampleCharacter.psb`, 경로 `bone_1/...`)이 올라온 시점에, "유닛별로 각 상황의 애니메이션 자리를 코드로 다 만들어 두고 나중에 다른 작업자가 클립만 꽂는" 구조로 새로 만들었다.
구현현황은 `Assets/문서/구현현황/구현중/애니메이션슬롯_구현현황_2026-10-09.txt`(슬롯 표·훅 위치·작업자 안내·플레이 확인 체크리스트) — 다시 손댈 때 그 문서부터 확인할 것.

### 핵심 규칙
- **슬롯은 컨트롤러 에셋이 아니라 프리팹의 `UnitAnimationDriver` 컴포넌트 필드다**(사용자 확정). 슬롯 목록(`AnimSlot` 14종 + 스킬명별 `Skill`)은
  `AnimSlotCatalog.SlotsFor`가 정하고, 메뉴 `Tools(new)/유닛/애니메이션 슬롯 동기화`(`AnimationSlotSync`)가 units.json 기준으로 16개 프리팹에 만든다.
  재실행해도 꽂은 클립은 보존한다 — **프리팹을 새로 뽑는 컨버터가 아니라 이 메뉴로 갱신할 것**(컨버터 재실행은 보스 골렘 손 오브젝트를 지운다).
  컨버터도 같은 `AnimationSlotSync.ApplyTo`를 호출하므로 다시 뽑아도 슬롯 구성은 같다.
- **클립이 비어 있는 슬롯은 아무것도 안 한다.** 원샷 트리거는 무시되고 폴링 슬롯은 다음 후보로 떨어진다(`UnitAnimMath.ResolveLoopSlot`). 그래서 슬롯만 만들어 둔 지금은 동작이 안 바뀐다.
- **판정은 순수 함수에 있다**: `UnitAnimMath`(루프 슬롯 선택·트리거 우선순위·시전 시간에 클립 맞춤·크로스페이드 가중치) + `AnimMoveTracker`. 우선순위 표는 `AnimSlotCatalog`(한곳). 테스트 `Assets/Tests/UnitAnimMathTests.cs`.
- **상태는 AI FSM(7종)과 1:1이 아니다.** 신체 상태에서 뽑는다: 이벤트(스킬·피격·회피·점멸·사망·등장·계단·줍기)는 훅이 `Trigger`하고, 기절·채널링·함정 해제·조사·걷기는 드라이버가 매 프레임 유닛 필드를 읽는다.
  훅: `SkillAction.BeginAttackCast`(스킬 18종 전부 경유), `UnitGenerate.TriggerHitEffect`, `DefenseSystem`, `TacticalFSMState.PickUpObject`, `NavigationFSMState.CrossStairs`, `UnitGenerate.SetupUnitVisual`, `GameSession.RemoveDeadUnit`.
  새 상황 슬롯을 추가하려면 enum + `AnimSlotCatalog` 표 + 훅(또는 `ReadInputs`)을 같이 고치고 동기화 메뉴를 실행한다.
- **시전 시간이 있는 스킬은 클립 전체가 시전 시간(`castMs`)에 맞춰 재생된다**(0.5~3배속 클램프) — 타격 프레임은 클립 끝. 즉발 스킬(0ms)은 1배속이고 피해는 이미 적용된 상태.
- **Animator는 드라이버가 전담한다.** Awake에서 프리팹 안 첫 Animator(없으면 루트에 생성)의 컨트롤러를 비우고 `PlayableGraph`로 재생한다. 클립 경로는 그 Animator의 GameObject 기준.
  반복 슬롯은 클립의 Loop Time 플래그가 아니라 슬롯 종류로 감는다.
- **사망 연출 유지는 Death 클립이 있는 유닛만**: 로직(시체 생성·파티 사망 기록)은 즉시 처리하고, **클립의 마지막 프레임이 곧 시체다**(2026-11-10 회의록, 사용자 확정 — 클립이 끝나면 별도 `corpseSprite`로 갈아끼우지 않는다. 예전엔 유닛 비주얼을 지우고 시체 오브젝트가 타일 중앙 기준으로 corpseSprite를 그려 발 기준 비주얼과 어긋나 시체가 위로 떠 보였다). `GameSession.RemoveDeadUnit`이 시체 오브젝트 자신의 스프라이트를 끄고 `UnitGenerate.RemoveVisualKeepAsCorpse`가 클립 길이만큼 뒤에 유닛 비주얼을 시체 비주얼의 자식으로 넘긴다(무기·그림자 끔, 정렬값을 시체 기준 5로 내림 — 산 유닛 몸은 100, 시체가 회수·파괴되면 함께 사라짐, 시체가 옆 타일로 밀렸으면 같은 만큼 이동, `CorpseVisualMath`). 클립이 없는 유닛은 예전과 같다(비주얼 즉시 파괴 + corpseSprite 시체). 헤드리스 플레이로 주술사(클립 있음)와 야생 몬스터 A(없음) 모두 확인했고 사람 눈으로 본 모습은 미확인.
- **방향은 스프라이트와 같이 적용한다**: `UpdateUnitSpriteForDirection`이 자식의 모든 `SpriteResolver`에 방향 라벨을 건다. 리졸버 1개(기존 유닛)는 예전 그대로(카테고리=변형·flipX), 여러 개이거나 `mirrorRoot`가 있는 리그는 부위별 카테고리를 유지하고 라벨만 바꾸며 좌우 반전은 `mirrorRoot` 스케일 x로 한다.
  **스킨드 스프라이트의 flipX 비호환은 미확인**이라 실제 리그로 확인할 것.
- **스프라이트 방향은 4방향이다**(2026-11-09 회의록 `Assets/문서/공식문서/회의록 11.09.txt`, 정림 아트 시트 개편): 예전 5종 라벨(Up/Down/Left/UpLeft/DownLeft)을 **반측면 정면(`DownLeft`) + 반측면 후면(`UpLeft`) 2종 + 좌우 flip**으로 줄였다. 환산은 순수 `SpriteFacingMath.Resolve(Dir, 직전 flip)`(`Script/Unit/Visual/`) 한 곳이고, 몸 스프라이트(`UnitGenerate.ApplyFacingToResolvers`)와 무기 포즈(`WeaponAttachment.UpdatePose(SpriteFacing)`)가 같은 결과를 쓴다. **`Dir`은 여전히 8방향이다 — 시야·전투·이동 논리는 안 건드렸고 "그림을 고르는 단계"에서만 접는다.** 규칙(사용자 확정): 위쪽 성분(UP·UP_*)이면 후면, 나머지는 정면(순수 LEFT/RIGHT도 정면) / 오른쪽 성분(RIGHT 계열)이면 flip / **순수 UP·DOWN은 좌우가 없으니 그 유닛이 직전에 적용한 flip을 유지**(`VisualCache.FacingFlipX`, 스폰 직후 기본은 왼쪽). 스프라이트 라이브러리의 라벨은 기존 `DownLeft`/`UpLeft`를 그대로 쓰므로 에셋 이름 변경은 필요 없고, 옛 `Up`/`Down`/`Left` 라벨은 코드가 더 이상 읽지 않는다(라이브러리에 남아 있어도 무해). 무기는 `poses`의 `DOWN_LEFT`/`UP_LEFT` 항목만 읽고 오른쪽은 미러링한다(프리팹 13종 모두 두 항목을 이미 갖고 있어 프리팹 수정 없음, `UP`/`LEFT`/`DOWN` 항목은 쓰이지 않는 직렬화 데이터). 횃불(`TorchVisual`)은 벽 방향 기반이라 이 규칙과 무관하다. 새 라벨/방향 규칙을 바꾸려면 `SpriteFacingMath`와 `SpriteFacingTests`만 고치면 된다. **미확인**: 새 반측면 시트가 들어간 뒤 실제 모습(특히 순수 가로 이동이 정면으로 보이는 것, 후면 시트의 좌우 뒤집힘 — 정림이 시트에서 따로 처리하기로 함), 리깅 캐릭터의 `mirrorRoot` 반전, 애니메이션 클립이 `SpriteResolver` 라벨을 직접 키잡하는 방식(회의록 "스프라이트 라이브러리와 리졸버를 활용해 클립 1개로 여러 시트 관리")과 `ApplyFacingToResolvers`의 `SetCategoryAndLabel` 호출이 충돌하는지 — 애니메이션 쪽 방식이 정해지면 확인할 것.

### 알려진 한계 / 미검증
Unity 플레이 검증을 하지 못했다(컴파일 + 순수 함수 테스트 23건을 NUnit DLL 콘솔 러너로 실행). PlayableGraph 재생·동기화 메뉴·사망 연출·방향은 체크리스트(구현현황 문서)로 확인한다.
옛 `UnitAnimationController.cs`·`Char.controller`·`Char_Idle/Walk.anim`·units.json의 `animatorController`는 새 구조 확인 뒤 한 번에 지우기로 해서 아직 남아 있다(프리팹의 Char 참조는 동기화 메뉴가 끊는다).

## 공황(Panic) 행동 임시 비활성 (2026-10-02)

**⚠️ 2026-10-13 갱신 — 이 절의 "다시 켤 때" 절차는 폐기됐다.** 도주·후퇴 문서(`후퇴도주10.13`)가 도착했고, 그 문서는 공황을 무작위 걸음이 아니라 **전투 불이익 + 개인 도주 판정**으로 정의한다(아래 "후퇴·도주 시스템" 절). `panicBehaviorEnabled`는 켜지 말 것(폐기 예정), `panicMentalRatio`는 삭제됐고 공황 임계값은 `MentalMath.IsPanic`(원수치 −70 미만) 한 곳이다. 아래 내용은 당시 증상의 기록으로만 읽을 것.

**공황 행동은 지금 꺼져 있다** — `AIBehaviorConfig.panicBehaviorEnabled`(기본 `false`). 판정의 단일 출처는 `TacticalFSMState.IsPanic`이고 `PlayerCommandFSMState.IsPanicMode`가 그걸 부른다(스위치도 여기서만 본다). 플레이 테스트에서 공황이 너무 쉽게 걸려 대부분의 행동이 막혀서(사용자 요청 "공황 잠시 꺼줘... 나중에 도주·후퇴 관련 더 나오면 키자") 껐다.

- **왜 그렇게 쉬웠나**: 인류 10종 시작 정신력이 40/100(`units.json`·프리팹), 임계값 `panicMentalRatio` 30% 미만, 03번 4-12장 사망 정보로 −10(직접 발견)/−5(전파 수신) — 사망 사건 두세 번이면 공황이고, **정신력을 회복시키는 코드가 없어** 영구다. 공황 동작은 BT 최상위의 무작위 걸음(50%/틱)이라 경계·조사·집결 대기·코어/문 공격·함정 대응이 전부 가려지고 집결도 60초 상한까지 끌린다.
- **문서 근거는 없다**: 행동경로·목표결정 00~07번 문서에 "공황"이 없고, 03번 v0.6이 "공황·도주 판정"을 아직 없는 06 위기반응·도주·후퇴 시스템으로, 00/05번이 후퇴·도주의 체력·정신력 기준을 "정신력·도주·후퇴 [차후 작성 예정]"으로 미뤘다. 임계값·무작위 걸음·영구 지속은 전부 내부 임시 값이다(기준도 코드 세 곳이 다르다 — 행동 30%, 가중치 정보 오차 25%, 인지 보정 17%).
- **꺼도 그대로인 것**: 정신력 감소(03번 4-12장 −10/−5), 정신력 단계별 인지 보정(02번 9장) — 이 둘은 `IsPanic`과 무관하게 정신력 비율로 따로 계산된다. (가중치 정보 오차의 공황 ±25%는 2026-10-25에 후퇴도주 명세서 3-2장에 따라 제거했다 — `WeightMath.InfoError`.)
- **다시 켤 때**: 도주·후퇴 문서가 나오면 ① `panicBehaviorEnabled = true` ② 시작 정신력 40·임계값 30%·영구 지속·무작위 걸음을 그 문서 기준으로 교체(회복 규칙 포함) ③ 세 곳의 공황 기준을 한 값으로 정리 ④ 03번 9-14장 "공황 도주 중 함정 통과 기준"(현재 공황 무작위 이동은 함정을 그대로 밟음)을 같이 연결한다. 그 전에 그냥 켜지 말 것 — 이전 증상이 그대로 재현된다.

## 적 발견 합류 대기 임시 비활성 (2026-10-02, 검증 06-01)

**전투 합류 대기(`TacticalBehaviorType.JoinCombatWait` — 위험도 2단계 이상 + 2칸 초과 거리에서 합류 의사 응답 2초·실제 합류 최대 5초, 07-A v0.2 9장)는 꺼져 있다** — `AIBehaviorConfig.joinCombatWaitEnabled`(기본 `false`), 단일 진입점 `PropagationSystem.ShouldDeferForJoinWait`가 꺼져 있으면 항상 false라 적을 정확 인지하는 즉시 전투하고 적 정보 전파(`PropagateEnemySighting`)는 병행된다. 현재 문서 세트(03번 v0.12 391·419줄 "별도 합류 대기를 두지 않는다", 06번 설정값 표가 "삭제된 적 발견 응답·합류·연장 대기"로 명시, 07번 03-08 "2초 응답 대기와 기본·추가 5초 도착 대기를 만들지 않는다")가 이 대기를 삭제했기 때문이다. 시야인지반응 폴더의 07-A v0.2는 아직 이 규칙을 정의하고 있어(문서 간 충돌) 코드는 지우지 않고 휴면으로 남겼다 — 07-A가 개정되면 합류 대기 코드·상수·테스트를 삭제한다. 다시 켜기 전에 문서 세트 기준부터 확인할 것(03-07·03-08 검증이 옛 07-A 기준으로 ✅ 처리했다가 정정된 전례). 같은 검증에서 인류 공격 대상 교체를 "1.2배 이상"으로 맞추고(`CombatScoreMath.ShouldSwitchAttackTarget` — 동점·양쪽 0은 유지, 부동소수 오차용 `CombatScoreMath.MeetsSwitchRatio`(허용 오차 포함), 비전투 `PartyGoalMath`에도 동일 적용), 어디서도 읽지 않던 설정 필드 4개(`postCombatAlertSeconds`·`unidentifiedAttackSearchSeconds`·`investigatePenaltyRatio`·`investigateDurationSeconds`)를 `config ?? ExplorationMath 상수`로 연결했다.

## 후퇴·도주 시스템 (2026-10-13)

### 배경
`Assets/문서/공식문서/후퇴도주10.13/`(핵심본 = 기획 의도 참고, **설계명세서 = 구현 대상**, 순서도 .drawio/.html은 코드화 대상 아님)의 구현이다. 1차(2026-10-13 오전)는 "계산·상태 기반", 2차(같은 날, 사용자 위임 "너 확인하에 진행해줘")는 문서에 따른 세부 구현이다 — 파티/개인 후퇴 이동, 거점 휴식, 휴식 뒤 출구/재탐험/재출격, 생환자 기록 전달, 정신력 단계 전투 효과. 구현현황·장별 태그·다음 우선순위는 `Assets/문서/구현현황/구현중/후퇴도주_구현현황_2026-10-13.txt` — 다시 손댈 때 그 문서부터 확인한다(다른 구현현황 문서와 같은 관례).

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- 코드는 `Assets/Script/Unit/Retreat/`에 **역할별 static 클래스**로 나뉜다. 순수 판정: `MentalMath`·`FleeRollMath`·`PartyRetreatMath`·`EncounterShockMath`·`RetreatPathMath`(+`RallySearchMath`). 부수효과: `RetreatSystem`(켜짐 스위치·설정·상태 질의·관찰 틱) · `MentalSystem`(정신력 변경 단일 진입점) · `FleeSystem`(개인 도주·조우 충격·도주 목격) · `PartyRetreatSystem`(파티 후퇴 시작·명령 전달·거점 도착·휴식 완료·출구/재탐험/재출격 전이) · `RetreatBases`(거점 후보·휴식 자리·도착·안전한 진출 방) · `RetreatBlockResolver`(기준 경로 vs 실제 경로로 막힘 판정·식별) · `RetreatMovement`(이동 한 틱·차단 대응) · `RetreatExit`(계단으로 던전 밖 이탈 + 이탈 마무리 `Complete`). 상태: 유닛 `RetreatComponent`(`Unit.Retreat`), 파티 `Party.Retreat`(`Party.Retreat.cs`, partial).
- **정신력은 원수치 −100~+100으로 저장한다**(`BaseStat.mental`). units.json·프리팹의 `mental/maxMental`은 "비율 저작 스케일(0~max, 인류 40/100 = 40% = 원수치 −20)"이고 로딩 때 `MentalMath.FromAuthoringScale`이 환산한다(`UnitVisualDefinition.ApplyStatsTo`) — 프리팹·JSON을 고치지 않는다. 기존 소비처는 `MentalMath.ToRatioPercent`로 환산해 경계를 유지한다. 비율 = (원수치+100)/2.
- **정신력을 바꾸는 코드는 반드시 `MentalSystem.ApplyChange`(변화량)/`SetForced`(−71·−100 강제 설정)를 거친다.** `BaseStat.mental +=` 직접 변경 금지 — 범위 제한·안정 단계 ×0.95·공황 구간 감소 집계·도주 판정이 여기서 이어진다. 사건당 한 번만 부른다.
- **kill-switch `AIBehaviorConfig.retreatFleeSystemEnabled`(기본 true, 2026-10-19부터 상시 켜짐 — 에셋이 없어도 켜진다)**: 꺼짐 = 정신력 범위 제한 + 기록 전달·이탈 마무리 같은 구조 변경만(아래 "꺼져 있어도 바뀐 것"), 켬 = 감소 보정·도주 판정·후퇴 시작 판정·후퇴 이동·거점 휴식·정신력 단계 전투 효과 전부. 이상 동작이 의심되면 먼저 이 스위치부터 끄고 확인한다.
- **후퇴 이동은 전용 FSM 상태 `RetreatFSMState`가 맡는다**(`UnitFSM.SelectState`가 Halt/StandGround와 같은 방식으로 `RetreatSystem.WantsRetreatState`일 때 강제 배정, 전투·전술보다 우선). 개인 도주·개인 후퇴·파티 후퇴 이동 단계(명령을 받았고 거점 미도착 또는 출구 이동 단계)의 인류만 들어온다. **거점에 도착해 쉬는 인원은 이 상태가 아니라 평소 상태(Tactical `Rest` 분기, 설정 에셋에 항목이 없어도 Alert 바로 아래에 자동 삽입)** — 그래서 전투가 나면 Combat이 우선하고(후퇴 목적 거점에 도착한 병력은 현장 전투 참여), 휴식 회복(HP 재생력×2·정신력 +1/초)은 `RetreatSystem.IsRecovering`(전투·인지한 적 없음)일 때만 `UnitFunction.OnUpdate`가 처리한다.
- **차단 대응(명세서 5장)**: `RetreatBlockResolver.Evaluate`가 0.5초마다 기준 경로(적 점유·함정 제외한 스크래치 `AStarMovement`)와 실제 경로(적 점유·알려진 함정·닫힌 문을 반영한 **평범한 A\* 스크래치** — 유닛의 이동 알고리즘을 쓰지 말 것: 원거리·지원 역할은 교전을 겪으면 `AttackRangeAvoidingMovement`로 승급되고 그쪽은 알려진 적 사거리 타일마다 비용 100000이라 사거리를 피하려 아주 긴 우회를 고른다. 그 길이를 "막혀서 돌아간 것"으로 세면 막히지도 않았는데 한도를 넘어 길을 막지 않은 적과 교전한다, 2026-10-13 재검증)를 비교한다. 실제 − 기준 > 추가 우회 한도(기본 6칸, 같은 차단 구간은 이미 걸은 칸을 합산해 한도를 초기화하지 않음 `RetreatMoveState.SegmentBaseline/SegmentWalked`)이거나 실제 경로가 없으면 막힘 → 문(자동 개방 없이 파괴)·적(통과에 필요한 만큼만 `CombatFSMState.EngageBlocker`)·함정(우회 → 파괴 → 예상 피해를 알고 통과 후 HP > 0일 때만 강행)·그 밖(목적지 유지, 길 정보를 기다림). 함정 회피는 `TrapMoveMode.Retreat`(함정 타일만 막고 인접 구역은 자유)이다. 문서의 "우회 불가 시 통과에 필요한 대응"을 위해 후퇴·도주는 일반 함정 해제를 새로 시작하지 않는다(`TrapEndReason.Retreat`, `TrapPartySystem.IsCommittedToPartyMovement`).
- **방 이탈 금지(CLAUDE.md "인류 방 이탈 금지") 예외**: 후퇴 이동 리프가 `GrantRoomLeave()`로 그 틱만 푼다. 이동이 아닌 **경로 "조회"**(거점 후보·도달성)는 `Human.SuspendRoomConfinement()/ResumeRoomConfinement()`로 조회 동안만 푼다(안 풀면 지금 방에 갇힌 경로만 나와 모든 거점이 닿지 못한다).
- **한 번 시작한 후퇴·도주는 취소하지 않는다**(명세서 2-2·3-4·7-1장). 개인 도주 확정은 즉시 파티 평균에서 제외되고 리더에게 자동 전달되지 않는다(직접 보고 있던 파티원은 정신력 −5, `FleeSystem.NotifyWitnesses/TickWitnessing`). 파티 후퇴는 리더가 죽어도 계속된다(`Party.RetreatDriver`가 구동) — **⚠️ 2026-11-01 갱신: 이 문장은 리더 명령 설계명세서 v0.15가 대체했다. 지금은 리더가 사망·개인 도주를 확정하면 파티 후퇴 명령이 즉시 끝나고(`PartyRetreatSystem.EndByLeaderLoss`), 후임이 없으면 HP 20% 이하 개인 후퇴만 한다(맨 아래 "리더 명령" 섹션).** 후퇴가 시작되면 진행 중이던 집결·방 이동 계획을 중단하고(`Party.AbortActivitiesForRetreat`) 후퇴 중엔 새 집결을 시작하지 않는다. 새 침공(실제 던전 밖 이탈)에서만 도주 확률·조우 이력·도주 확정을 초기화한다(`RetreatExit.Complete` → `FleeSystem.ResetForNewInvasion`).
- **던전 밖 이탈과 기록 전달(명세서 10장)**(⚠️ 2026-12-03 갱신: 아래 `RetreatExit.Complete`는 이제 0층 **도착** 마무리이고 `DeliverRecords`·지도 보고 접수는 0층에서 던전 바깥(숨은 대기 청크)으로 걸어 들어갈 때 `OutsideExitSystem.CompleteOutside`가 한다 — 맨 아래 "지도" 절. 파티 제외·침공 초기화·잔해 반출은 도착 때 그대로): 이탈의 공통 마무리는 `RetreatExit.Complete`(웨이브 승리 퇴각 `HumanWaveManager.RetreatMemberToFloor0`도 같은 경로) — 기록 전달(`HumanKnowledgeBase.DeliverRecords`, 같은 사건을 여러 생존자가 늦게 전달해도 사건 단위 중복 제거·증가분만 반영), 파티에서 제외(`Party.OnMemberExited`, 이탈자가 있으면 남은 인원이 전부 죽어도 전멸이 아님 `Party.ExitedCount`), 침공 초기화. 웨이브 종료는 "이탈자가 있고 던전 안에 산 파티원이 없으면"(전원 이탈, 또는 일부 이탈 뒤 나머지 사망) 처리된다(`HumanWaveManager.MonitorWave` — 죽은 유닛은 `Members`에 남고 `IsWiped`는 이탈자 때문에 false라, 이 조건이 없으면 코어 파괴 전엔 웨이브가 영영 안 끝난다). `OnWaveEnd`는 항상 불려 웨이브 번호·전멸 흔적 수명을 올린다. 예전 "몬스터 전멸 = 웨이브 클리어 → 생존자 즉시 반영" 근사는 없앴다(`GameSession.CheckPartyWaveState`).
- **몬스터 조우 충격은 Lv→대응 단계 표가 확정되기 전엔 발동하지 않는다** — 명세서가 "표가 없으면 격차를 임의로 계산하지 말 것"이라 명시했고 `EncounterShockMath.LevelToResponseStage`가 비어 있다. 임의 표를 채우지 말고 사용자에게 먼저 확인할 것. 발동 지점은 `UnitFunction.RecordSpottedEnemyKnowledge`(직접 정확 인지)·`CombatFSMState.OnExit`(조우 묶음 종료)에 이미 연결돼 있다.
- 위험도 단계는 두 벌이다: 가중치 시스템 `DangerStage`(5단계)와 명세서 4-1장 6단계(`EncounterShockMath.DangerOrdinal`). 정본이 정해지지 않았으니 한쪽을 조용히 합치지 말 것. 정신력 단계도 같다(인지 보정표 6단계 비율 경계 ≠ 명세서 7단계 원수치 경계).
- 거점 = 점령 파티가 기초 시설을 완공한 방(0층 제외, 같은 층만) — **2026-10-19부터 거점은 방 소유(`RoomFaction`)가 아니라 `Room.BaseStage`(기초/방어) 두 단계이고 후퇴 목적지는 방어 거점 > 기초 거점 > 던전 밖이다**("코어 · 점령" 섹션). "닿을 수 있는가·가까운 순"은 기준 경로(적 점유 제외) 길이로 판정한다(적이 잠깐 길을 막았다고 거점을 포기하지 않음).
- SprintSpeed 전용 스탯이 없어 걷기 속도 × `fleeSprintSpeedMultiplier`(자리표시자 1.5). 통과 순서는 `OccupancySystem.PassKeyOf`가 `RetreatSystem.ResolvePassRank`로 바꾼다(파티 후퇴 = 평소 입장 순서의 역순, 개인 도주 = 예상 탈출 시간 순이며 항상 일반 순위보다 먼저).
- 정신력 단계 전투 효과: 공격력 = `UnitFunction.TakePhysical/MagicalDamage`(공격자 기준), 선딜 = `SkillAction.BeginAttackCast`, 방어 성공률 = `DefenseSystem` 회피·패링(단위: 확률 포인트 −20 → −0.20). 반응시간은 연결할 단일 지점이 없어 미연결.
- 애니메이션 슬롯 `AnimSlot.Rest`(휴식)/`Flee`(도주 달리기) 추가 — **프리팹에 슬롯을 만들려면 Unity에서 `Tools(new)/유닛/애니메이션 슬롯 동기화`를 한 번 실행해야 한다**(클립은 비워 두면 기존 연출 그대로).

### 꺼져 있어도(스위치 off) 바뀐 것
정신력 범위 −100~+100 제한 / 사망 정보 정신력 감소(−10/−5)가 원수치 단위로 적용(비율로는 예전의 절반) / `HumanKnowledgeBase.DeliverRecords`로 이탈 시점 기록 전달 + `OnWaveEnd` 항상 호출 + 몬스터 전멸 시 즉시 반영 제거 / `Party.IsWiped`의 `ExitedCount` 조건 / `HumanWaveManager`의 전원 이탈 종료 / `AIBehaviorConfig.panicMentalRatio` 삭제.

### 알려진 한계 / 미검증
컴파일(오류 0·경고 71)과 하니스(실제 `RetreatSystem`/`MentalSystem`/`FleeSystem`/`PartyRetreatSystem`/`RetreatBases`/`Party.Retreat` + 실제 `HumanKnowledgeBase`를 최소 스텁으로 실행 165건, `UnitAnimMath` 25건, 인지 보정 9건)까지 확인했다. 2026-10-13 재검증에서 **실제 `AStarMovement`·`TrapAvoidance`와 실제 `RetreatMovement`·`RetreatBlockResolver`·`RetreatExit`·`RetreatBases`·`PartyRetreatSystem`을 격자 지도에서 실행하는 시나리오 56건**(긴 복도 도주·적/문/함정 막힘·사거리 회피형 이동·점유 대기 중 우회·파티 후퇴 전 흐름·거점 상실·리더 사망·한 출구 동시 이탈)도 통과했다 — 이 방식으로 결함 4건(일부 이탈 뒤 사망 시 웨이브 미종료, 사거리 회피 우회를 막힘으로 오판, 닿을 곳 없음 상태의 탐색 부하, 점유 대기 틱을 걸은 칸으로 세어 우회 한도 소진 — `MoveTowardsPos`의 true는 "움직였다"가 아니라 "이번 틱을 이동 또는 점유 대기로 썼다"이니 이동 여부는 위치 변화로 볼 것)을 찾아 고쳤다. **2026-10-17에 에디터를 닫은 상태로 배치 모드 실제 Unity 런타임 검증을 했다**(구현현황 문서 "실제 Unity 검증" 절): 후퇴 관련 테스트 202건 통과, 게임 씬을 헤드리스 플레이 모드로 돌려 `RetreatFSMState`·`UnitFSM` 강제 배정·Tactical `Rest`·`OccupancySystem.TryHold`를 포함한 문서 흐름(거점 휴식·완료·재탐험·재후퇴·개인 도주·전원 이탈·웨이브 재합류·리더 사망·휴식 중 전투)이 동작함을 확인했다. **같은 검증에서 나온 결함 D1~D3(D1 맹점 벽 동결·D2 두 줄 게이트 먼 줄 문 선택·D3 아군 밀집이 거점 도달성을 뒤집음)은 같은 날 사용자 위임으로 고치고 같은 방식으로 재검증했다**(D4 거점 슬롯 점유는 추정이었고 예방적 조치만 했다). 새로 생긴 규칙: ① **접촉 학습** — `AIMovementHelper.MoveTowardsPos`가 실패한 걸음마다 막은 정적 벽을 `Unit.LearnBlockedWall`로 개인 지도에 벽으로 올린다(A*는 미확인 칸을 낙관 통행으로 계획하고 시선은 이동에 성공해야 바뀌어 시선 밖 미확인 벽에 영원히 갇혔다) — **후퇴 스위치와 무관하게 모든 유닛 이동에 적용**, kill-switch `AIBehaviorConfig.bumpLearnWallEnabled`. ② 막는 문은 `AStarMovement.IgnoreClosedDoors`(조회 전용, 이동 인스턴스에 켜지 말 것) 경로를 따라 **처음 만나는 닫힌 문**으로 정한다(`RetreatBlockResolver.IdentifyStructural` — 게이트는 문이 두 줄이라 목적지에 가까운 문을 고르면 안 된다). ③ "이용 가능한 거점인가" 조회(`TryGetBaselineLength`)는 **아군 점유까지 무시한 구조 경로**로 한다(밀집이 거점을 뒤집지 않게) — 이동 중 막힘 판정(`Evaluate`)의 기준 경로는 예전대로 적 점유만 뺀다. 이 프로젝트의 `Assets/Tests`는 asmdef 없이 `Assembly-CSharp`에 컴파일돼 **Unity Test Runner가 발견하지 못한다**("No tests were executed"); 에디터가 닫혀 있으면 영구 도구 `Assets/Editor/Auto/BatchTestRunner.cs`(메뉴 없음)를 `Unity -batchmode -nographics -projectPath <경로> -executeMethod BatchTestRunner.Run -testOut <결과파일> -quit [-fixtures A;B]`로 돌린다(전체 764건 중 30건 실패가 기준선 — 맵 생성·스킬 피해·벽 코너 등 후퇴와 무관한 기존 실패). 헤드리스 플레이 시나리오 드라이버는 내부 필드를 직접 건드리는 시나리오 전용이라 쓰고 나서 지웠다(2026-10-17 사용자 지시 — 보존용 `후퇴도주_검증도구/*.cs.txt` 사본도 삭제, 필요하면 같은 방식으로 새로 짠다). **그 뒤 남은 결정 5건은 2026-10-17 사용자 위임으로 판단했다**(구현현황 문서 "남은 결정 처리"): ① **점령 파티 쪽은 확장하지 않는다** — 점령은 초기 구현(트리거 미정·파티 종류 무작위 스텁·점령 문서 부재)이라 재출격의 "안전한 진출 방"·거점 대기와 웨이브 종료의 연결은 명세서 문구 그대로 두고, 폴백(미탐색 방을 안전으로 보기·대기 상한)은 점령·웨이브 문서가 생길 때 정한다(지금은 거점 대기 중 점령 파티가 있으면 코어 파괴 전엔 웨이브가 안 끝난다). ② **후퇴 중 반격 예외는 만들지 않는다** — 맞기만 하던 원인은 D1·D2 구현 결함이었고 5-1·5-3장은 "추가 경계·참전으로 정지하지 않음/통과에 필요한 대응만"이다. ③ **던전 밖 회복**: 다음 웨이브에 합류하는 생환자를 `RetreatSystem.RecoverOutsideDungeon`이 거점 휴식 완료 기준(HP 60%·정신력 40%)까지 올린다(문서 미정이라 새 수치 없이 기존 기준 재사용, 후퇴 스위치가 켜졌을 때만, `AIBehaviorConfig.outsideRecoveryEnabled`) — HP는 원래 재생력으로 어느 층에서나 자연 회복되므로(`UnitFunction.OnUpdate`) 실제로 비어 있던 건 정신력이다. ④ 웨이브 종료 로그 문구는 전원 이탈이면 "전원이 …"로 따로 나온다. 사람 눈 플레이(연출·애니메이션)와 함정 강행/우회는 미확인. 미구현: 미집결자 수색 실행(명세서 6장이 가리키는 별도 "집결·수색 규칙" 문서 필요), 유물 운반, 방어 시설 건설·거점 정원/수 상한 [거점 내 정보 전달·대사 연출·도주 보고는 이후 구현 — 아래 2026-10-25 절], 정상 귀환 사유(행동경로 05), 반응시간 효과. 현재 리더 선정은 생존자가 있으면 항상 리더를 만들어 "리더 없는 인류"는 파티 없는 인류뿐이다(리더 문서 대기).

**이 시스템은 이제 상시 켜져 있다**(2026-10-19, 사용자 요청 "상시로 켜놔"): `RetreatSystem.Enabled`의 폴백이 `true`이고 `retreatFleeSystemEnabled` 기본도 `true`라 설정 에셋이 없어도 켜진다. 그 전에는 `Assets/Data/AI/AIBehaviorConfig.asset`이 저장소에 없어 `AIConfigLoader.Behavior`가 null → 항상 꺼져 있었고(위 "기본 꺼짐" 서술은 이 날 이전 상태), 검증은 전부 `EnabledOverride`로 켠 것이었다. 끄는 방법은 설정 에셋(`Tools(new)/유닛/FSM+BT 설정 에셋 생성`)에서 체크 해제(debug 메뉴의 ON/OFF 토글은 2026-10-21 사용자 요청으로 뺐다 — 세션만 끄고 싶으면 `RetreatDebug.ToggleSystem`이 남아 있으니 메뉴에 다시 연결하면 된다) — 사용자가 끄라고 하기 전에 다시 기본 꺼짐으로 되돌리지 말 것. 또 명세서 7-1장 정신력 감소 입력 6종 중 자연 플레이에서 실제로 깎이는 건 파티원 사망 확인뿐이다 — HP 피해·낮은 HP는 "전투 02" 문서(저장소에 없음)에 수치가 있어 미연결, 정신 공격은 `TakeMentalDamage` 호출처가 없고, 조우 충격은 Lv→대응 단계 표가 비어 휴면이다(구현현황 "정신력 감소 입력 6종 연결 현황"). 수치를 임의로 채우지 말 것.

**2026-10-25 문서 대조 후속**(구현현황 후퇴도주 문서의 같은 날짜 절 — 컴파일만 확인, Unity 플레이 미확인): ① **판단용 수치 랜덤 오차에 정신력 상태가 관여하지 않는다**(명세서 3-2·8-2장) — `WeightMath.InfoError`는 공포·공황 오차를 더하지 않고(정보 유형 오차 표만 남음), 정보 유형 오차까지 포함한 모든 판단 오차는 `WeightMath.JudgementErrorEnabled`(기본 꺼짐)가 막는다. 다시 넣지 말 것. ② **도주 사실은 보고로도 전해진다** — `FleeSystem.TickReports`가 같은 파티의 도주를 아는 파티원 곁(일반 전파 조건 `CanPropagate`)에 있는 파티원에게 알리고, 수신자는 직접 확인과 같은 이력(`WitnessedFlees`)으로 1회 정신력 감소를 받으며(`MentalSystem.OnFleeKnown`) 리더가 알면 집결 대기에서 도주자를 뺀다. ③ **거점 안 정보 전달** — 거점에 도착한 후퇴 인원이 방 안 다른 파티 인류와 `BaseInfoSharing.Tick`(0.5초)에서 방문당 한 번 지도를 양방향 병합(`PersonalMapKnowledge.MergeSharedFrom` — 지형·오브젝트·함정·몬스터 목격(간접)·방 기록·공격범위; 내가 아는 것은 유지). `HumanKnowledgeBase`(외부 기록 전달·경험치)는 건드리지 않는다. ④ 후퇴 시작·도주 확정·후퇴/도주 이탈·정상 귀환 시작을 notice로 플레이어에게 알리던 `RetreatSystem.NotifyPlayer`는 2026-11-04 사용자 요청("~가 빠져나갔습니다.. 등을 notice 시스템에 넣지 마")으로 함수째 삭제했다 — 이 사건들은 로그(`LogHelper`)와 말풍선으로만 남고 notice에는 넣지 말 것. 후퇴 거점이 같은 층만인 것은 맵의 계단이 0층·다음 층 보스방으로만 이어져 일부러 확장하지 않았다.


## 머리 위 대사 연출 — 말풍선 (2026-10-19, 2026-11-04 개편)

유닛의 머리 위 텍스트 연출이다(사용자 요청 "캡슐화해서 유닛 객체 머리 위에 텍스트 연출을 띄우는 시스템"). 구현현황은 `Assets/문서/구현현황/구현중/대사연출_구현현황_2026-11-04.txt`(연결 지점 표·삭제한 대사 목록·문구 출처·한계; 이전 버전은 `지난거/`) — 다시 손댈 때 그 문서부터 확인한다.

- **⚠️ 말풍선은 "리더의 명령"과 "개인의 변화"가 기본이고, 사용자가 되살리라고 한 "개인 반응" 4종만 예외다(2026-11-04 사용자 확정 "쓸데없는 말풍선도 없애, 너무 많아" → "소리 반응, 적이다! 외침, 조사, 줍기는 있어도 될듯").** 대사는 45종·호출 41곳 — 리더 명령 24종(집결·이동·돌파·진입·후퇴 지시, 승계, 전술 명령 7종 집중 공격/차단물 파괴/강공격/제압/보호/보호(자기)/상위 공동 공격)과 개인의 변화 13종(도주·공황 진입·HP 25% 아래 하락·동료/리더 사망·지휘 붕괴·미집결 언급 — 정신력 긴장·공포 단계, HP 50% 하락, 공황 중 피격 비명은 삭제. 체력·동료 사망 문구는 "체력이 너무 낮아졌어!"·"동료가 죽었어.."처럼 직관적으로), 개인 반응 8종(소리 감지 5종·"적이다!!!" 외침 — 문구는 이 한 마디로 통일하고, 적 위치 전파를 실시하는 비리더 파티원만 외친다(받는 쪽 무관, `PropagationSystem.PropagateEnemySighting`)·조사 도착·전리품 줍기; 왕관 없음·순위 20~50이라 리더 명령에 밀림). 그 밖의 행동 해설(스킬 시전·함정·전투 진입/종료·공사·계단·코어/문 공격 시작·완공/파괴 알림 등 34종)은 삭제했다 — **새 대사를 추가하기 전에 "리더가 파티에 내리는 지시인가, 그 사람 자신의 상태 변화인가"를 확인하고, 둘 다 아니면 만들지 말 것.** 지금은 인류만 말한다.
- **리더 명령 대사는 말풍선 위에 왕관이 붙고, 노란 테두리가 둘리며, 30% 더 크다**(2026-11-04 후속 요청). `SpeechEntry.LeaderOrder`(카탈로그의 `Order(...)` 헬퍼)가 켜진 항목을 실제 지휘자(소속 파티의 현재 리더 또는 상위 지휘관)가 말할 때만 적용된다(`SpeechMath.ShouldShowCrown`) — 승계 전 다른 파티원이 대신 말하면 같은 대사여도 일반 말풍선이다. 테두리는 반투명 배경 때문에 통짜 판이 아니라 띠 4장이고, 왕관 스프라이트는 `UnitSpeechBubble.CreateCrownSprite`가 코드로 그린 자리표시자다. 리더 사망 알림은 시체 발견자마다가 아니라 사망 순간 가장 가까운 파티원 한 명이 한 번 말한다(`LeaderSuccessionSystem.PickDeathWitness`).
- **진입점은 `SpeechSystem.Say(유닛, SpeechId[, 대상 이름])` 하나다.** 문구·표시 시간·순위·쿨다운은 `SpeechCatalog`, 순수 판정은 `SpeechMath`, 표시는 `UnitVisual` → `UnitSpeechBubble`(상태 라벨·체력바와 같은 월드 TextMesh 방식). 새 대사는 `SpeechId` + 카탈로그 항목을 추가하고 행동 시스템에서 `Say` 한 줄만 부른다.
- **대사는 연출 전용이다 — 게임 상태를 바꾸지 말 것**(후퇴도주 명세서 4-3·7-3장: 전파·사망·도주 정보가 아님). 대사로 개인 지도·가중치·정신력·도주 확정을 만들면 안 되고, "OO가 없는데?"처럼 사실을 단정하지 않는 문구("죽었다/도망쳤다" 금지)를 쓴다. 명세서가 직접 적은 문구는 그대로 두고, 나머지는 새로 쓴 연출 문구라 기획이 `SpeechCatalog`에서 자유롭게 바꿔도 된다.
- 합창 방지: 같은 대사는 유닛별 + 전체 쿨다운이 있고, 말풍선은 유닛당 하나이며 순위가 같거나 높은 대사만 덮어쓴다. 안개 방의 유닛은 숨긴다. (debug 메뉴의 "대사 연출" 토글과 "대사 테스트" 버튼은 2026-10-21 사용자 요청으로 뺐다 — 끄려면 `SpeechSystem.Enabled`, 대사 전체를 훑어보려면 `SpeechSystem.Say(유닛, id, 이름, ignoreCooldown: true)`로 직접 부른다.)
- 틱마다 불리는 호출부가 있을 수 있으니 새 호출부도 `Say`의 쿨다운에 기대되, 쿨다운이 짧은 대사는 말이 잦아진다. **놓친 사건은 놓친 것이다** — 전체 쿨다운에 막혔거나 더 높은 순위 말풍선 때문에 못 띄운 유닛은 유닛 쿨다운을 소비해(`Suppress`) 나중에 뒤늦게 말하지 않는다(안 그러면 낡은 대사가 줄 서서 "밀려서" 뜬다). 대사는 사건이 일어난 시점(이동·명령 시작, 상태 전환)에 한 번 부르는 곳에 둘 것 — 대상 이름이 필요한 문구는 `{S}`/`{S가}`/`{S를}`/`{S이다}` 토큰을 쓰고 호출부가 대상을 넘겨야 한다. **리더의 전술 명령 대사는 명령 대상(집중 공격·강공격·제압할 적, 보호할 아군)을 항상 밝힌다** — 대상 이름이 주어지면 `{S…}`가 든 문구만 후보가 되고(`SpeechMath.PickLine`), 대상 없는 문구는 대상을 못 구했을 때의 폴백이다(대상 전용 문구만 있는 항목은 `AbsentMember`뿐 — 전술 명령 대사에는 폴백을 하나씩 섞어 둔다).
- 컴파일(오류 0·경고 71) + 순수 로직 하니스 477건(카탈로그 줄 길이·치환·왕관 분류·순위, 왕관 도형 대칭)까지 확인했고 **Unity 테스트와 플레이로 왕관 크기·위치·말풍선 위치·말의 빈도는 미확인**이다.

## 코어 · 점령 (2026-10-19)

`Assets/문서/공식문서/코어, 점령/`(설계명세서 v0.2 = 구현 대상, 핵심본·순서도 = 참고, 회의록 10.19)의 구현이다. 구현현황·장별 태그·자리표시자 표·플레이 확인 체크리스트·다음 우선순위는 `Assets/문서/구현현황/구현중/코어점령_구현현황_2026-10-19.txt` — 다시 손댈 때 그 문서부터 확인한다(다른 구현현황 문서와 같은 관례). 이 섹션은 위 "새 데모 — 코어/문/명령 체계"의 코어 서술을 대체한다.

### 규칙 (이걸 다시 손댈 때 먼저 볼 것)
- **방 확보·코어·인류 거점은 서로 별개다.** 플레이어의 방 확보(`Room.RoomFaction == Player`) = 방 클리어(적대 생존 0, 은신 포함, 플레이어 유닛이 서 있는 방) — `RoomClearSystem`이 0.5초마다 판정한다. **코어 파괴도, 인류의 기초 시설 완공도 방 소유권을 바꾸지 않는다**(예전 `OnCoreDestroyed` 소유권 전환 삭제 — 되살리지 말 것; 1-1·12-2장: 인류 시설 완공이 플레이어의 확보·건설 권한을 제거하지 않는다). 방 소유를 바꾸는 곳은 `OffenseProcessor.ApplyRoomOwnership` 하나이고 호출자는 `RoomClearSystem`뿐이다. 인류 거점은 `Room.BaseStage`(None/Basic/Defense)로 따로 표현한다(`FactionType.Human` 방 소유는 0층 로비 전용). **방 윤곽선(색 + 펄스)은 플레이어 방 확보(`RoomFaction`) 전용이다**(2026-10-22 사용자 결정 "플레이어의 방 확보와 인류의 거점 둘 다 방 테두리 색을 쓰니 거점 테두리 연출은 없애야") — 예전엔 거점이 있으면 인류 파랑으로 덮고 완공 때 펄스·공사 중 진행도 채움까지 테두리를 썼지만, 확보와 연출이 같은 채널이라 구분이 안 돼 전부 걷었다(`RefreshRoomOutline`·`SetRoomBuildProgress` 삭제). 거점은 현장 상징물(천막·망루)·방 정보 패널·알림으로 보인다. 그 결과 확보한 방에 인류 거점이 서도 테두리는 플레이어 빨강 그대로고, 미확보 방의 거점은 야생 검정 테두리다. 테두리에 거점 표시를 다시 얹지 말 것. 플레이어가 확보를 잃는 경로는 아직 없다(부산물 장치) — 확보한 방이 0개가 되면 알림+로그만 남긴다(패배 처리는 문서에 없음).
- **코어 상태**: 불완전 활성화(초기) → 완전 활성화(보스 처치 + 코어 방 클리어 + 플레이어가 코어 정보 패널에서 실행) / 파괴 / 부산물 결합(구조만). 상태 값은 `InteractableObject.CoreEverActivated/CoreDestroyed`, 판정은 순수 `CoreMath`, 전이는 `CoreSystem`(`GameSession.Core`). **인류는 `완전 활성화 이력 && 파괴 아님`인 코어만 공격한다**(`CoreMath.IsAttackable`, `TacticalFSMState.IsRoomCoreStillHostile` 한 곳). 파괴된 코어는 그 자리에 남고 회복하지 않으며 수복 명령(돌 300 자리표시자)으로만 돌아온다. 활성화 이력은 수복 뒤에도 유지.
- **⚠️ 플레이어 몬스터는 코어를 공격하지 않는다**(`PlayerCommandFSMState.IsPendingObjectAttackValid`의 코어 분기는 항상 false — 우클릭은 일반 이동). 플레이어의 코어 행동은 완전 활성화·수복뿐이다. 이 하드 룰을 되돌리려면 먼저 사용자에게 확인할 것.
- **⚠️ 2026-11-12 갱신 — 코어 파괴 중에도 확보한 방의 건설·수리·강화·철거·시설 이동은 가능하다(생산·자원·연구·정제만 정지). 아래 서술 중 "건설 명령이 막히고"는 대체됐다(맨 아래 "건설 — 시설 시공" 절).**
- **코어가 파괴된 층은 건설·생산·함정/문 재설치 명령이 막히고 진행 중 생산·자원 틱은 진행도를 유지한 채 정지한다**(수복하면 같은 자리에서 재개, 전투 기능은 유지). 게이트는 `BuildingManager.AreCoreFunctionsActive(floor)` 한 곳 — **새 건설·생산·업그레이드 같은 작업 기능을 만들면 이 게이트를 쓸 것.** 담당 범위는 층 전체(층당 단일 코어, 분할 코어는 `CoreSystem.TryGetFloorCore`/`AreFunctionsActive`의 조회 한 곳만 바꾸면 된다).
- **웨이브 승리 = 코어 파괴 → 잔해 획득 → 던전 밖 반출.** 잔해(`CoreSalvage.Tag`)는 코어 파괴 시 곁에 생기고, 파괴한 인류 파티 중 한 명이 줍고(`TacticalFSMState`의 CoreAttack 항목이 공유하는 잔해 분기 — 상주하는 점령 파티는 줍지 않는다), 파티가 퇴각해(`HumanWaveManager.UpdateSalvageObjective`) 출구로 나가면 반출 기록(`CoreSalvage.ExportWaves`, `RetreatExit.Complete`). 운반자가 죽으면 잔해가 사망 위치 근처에 다시 놓이고 퇴각이 풀린다. **완전 활성화 전 웨이브는 코어를 공격할 수 없어 후퇴·도주·전멸로만 끝난다**(사용자 확정 — 새 귀환 규칙을 만들지 않음). 부산물 장치 연구·결합은 없다(반출 웨이브 번호만 기록). **운반 규칙은 "개인 도주 확정 시 현재 타일에 내려놓기"(`FleeSystem.ConfirmFlee` → `CoreSalvage.OnCarrierFled`, 후퇴도주 R41) 하나뿐이다**(사용자 선택 2026-10-20). 후퇴도주 5-3 "운반 유물"의 이동속도 ×0.7·공격 불가·회피/막기 ×0.5·파티 후퇴 중 피격 시 내려놓기는 적용하지 않는다 — 같은 표 아래에 "코어 부산물·장치의 운반은 별도 아이템 규칙"이라 적혀 있고 잔해가 거기 속하는지 문서에 없으므로, 확장하려면 사용자에게 먼저 확인할 것.
- **인류 점령**: 점령 파티(`PartyType.Occupy`, 1층 코어 활성화 전엔 무작위 배정 제외 — debug "점령 파티 스폰")는 웨이브와 따로 던전에 상주한다. 웨이브가 던전 도착을 확인하면 `OccupationSystem.Adopt`로 넘기고 그 웨이브는 끝낸다(`HumanWaveManager.TryHandOffToOccupation` — 생존자 기록 반영·0층 귀환 없음). `OccupationSystem.Tick`이 ① 현재 방에 기초 시설 건설(`BaseConstruction`, `WaitReason.ConstructingBase`: 리더의 건설 명령(`BaseConstruction.AssignBuilders`)으로 자리를 받아 **정확히 그 칸에 가만히 선** 인원 수만큼 진행. **자리 배정(2026-10-22): 근접 역할(`BaseSiteMath.IsGateGuardRole` — 전방 근접·근접 지원)은 문·목책 둘레 정확히 1칸에 게이트별로 고르게(`TryFindGuardSlot` — 서 있는 인원이 적은 게이트부터, 자리 기준은 `RoomGate.FenceSites`라 목책이 아직 없어도 같다), 그 밖(원거리 공격·지원)은 천막 둘레 1칸에 서고, 문·목책 곁이 다 차면 근접도 천막 둘레를 쓴다.** 도착 판정도 정확히 배정 칸이다(예전엔 1칸 안이면 도착으로 쳤다) — 자리가 다른 유닛에게 막혀 4틱 못 다가가면 서 있는 곳에서 일한다. **파티원 누구든(어느 방이든) `PartyEngagement.IsEngaged`(전투·경계·합류 대기·적 인지) 중이거나 방금 맞았으면(`Unit.SecondsSinceLastHit` < `OccupationMath.HitPauseSeconds` 2초, 자리표시자) 파티 전체의 공사가 멈추고 진행도는 남는다**(`OccupationSystem.IsConstructionDisturbed`, 기초·방어 공사 공통. 피격은 `UnitFunction.MarkHit`이 시각을 남긴다 — `isHitThisTurn`은 한 행동 틱만 켜져 프레임 단위 공사 틱이 놓칠 수 있다. 이력: 리더의 인지만 → 2026-10-21 "그 방의 파티원" → 2026-10-22 파티 전체 + 피격 시각). 재개는 교전이 끝나고 경계까지 마친 뒤). **기초 시설 = 방 쪽 인류 문 + 문 안쪽 목책이고, 문 소유권을 바로 바꾸지 않는다**(2026-10-22 사용자 요청 "기존의 문을 부수고 인류가 다시 설치하는 형태", 예전 `SetRoomDoorsOwner` 즉시 전환은 삭제): 공사 전에 **철거 단계**(`OccupationSystem.TickDemolition`)가 먼저 돈다 — 방 쪽 문 중 인류 소유가 아닌 것이 남아 있으면 리더가 가장 가까운 문부터 한 개씩 **집결 뒤 문 파괴와 같은 리더 지시 돌파**로 부순다(2026-10-25 사용자 요청 "실제 집결후 문 파괴 동작과 동일한 로직으로 유닛이 직접 붙어서" — `PartyAdvanceSystem.BeginDemolition`이 `PartyAdvancePlan`(`Demolition=true`)을 돌파 단계로 바로 세우고, 공격 자리 총동원 배정(`PartyBreachCommand`)·`PartyAdvanceSteps.StepBreach` 채널링·교전 중 시계 정지를 그대로 쓴다. 다른 점: 진형 대기·입장 없음, 점령할 방 쪽 near 줄만 대상(`ResolveRow`), 문이 열리면 계획 종료 → 같은 프레임에 다음 문 또는 공사, 계획 중 합류한 인원도 편입(`EnrollLateDemolishers`), 30초 무진행이면 `RetryDemolition`이 같은 문에 지시를 다시 냄). 예전의 파티원 개별 `DoorAttack`(`TryFindDemolitionDoor`)과 90초 뒤 `RemoveDoor`로 허무는 강제 철거(`DemolitionForceSeconds`)는 **없앴다 — 유닛이 안 붙은 채 문만 사라지는 모습이 원인이었으니 다시 넣지 말 것**(문에 못 닿으면 공사가 시작되지 않고 재시도만 반복한다). 다 부서지면 공사(150 인-초)가 시작되고 그동안 **문 줄과 목책 줄 칸마다 설치 청사진**(`BaseGateBlueprint`, 진행도만큼 채워짐 — 설치할 때만 보이고 완공하면 옅어지며 사라진다)이 깔린다. 완공하면 `DoorSystem.InstallHumanGates`가 빈 자리에 인류 문과 목책을 세우고(debug 즉시 거점은 인류가 아닌 문을 부수고 곧바로 세움) 기초 거점(`BaseStage`)이 된다. 통행은 문·목책 소유 진영으로만 정해지므로 플레이어 몬스터는 파괴해야 지나감. ② 집결(`Party.IsRoomActivityComplete(Occupy)` = 기초 거점; 임무 수량으로는 집결하지 않음) → ③ 안전한 이웃 방 선정(`OccupationMath.PickAdvance`) → ④ `PartyMissionDriver`가 문 앞 진형·돌파·입장을 진행한다. 점령 파티는 코어 처리 우선 규칙에서 빠진다(`PartyCoreReportSystem.OnCoreDiscovered` — 안 그러면 활성화된 코어를 알게 될 때 집결·이동 계획이 폐기돼 멈춘다). **`PartyMissionDriver`는 `HumanWaveManager.UpdatePartyDestination`의 비퇴각 부분과 같은 로직의 복제다 — 한쪽을 고치면 다른 쪽도 확인할 것.**
- **거점**: 기초 거점 후퇴·휴식 가능, 방어 거점(예정 방어 시설 완공 — 지금은 기능 없는 표식 오브젝트) 우선. **방 쪽 인류 문과 목책이 모두 사라져야 거점 자격을 잃는다**(`ValidateBases` — 플레이어가 문·목책을 모두 부수거나 문을 자기 문으로 재설치, 2026-10-22 사용자 결정 "문과 목책이 모두 사라지면"). 상실하면 방어 시설·천막을 포함해 거점 전체가 무너진다(`LoseBase`) — **방어 시설(망루 오브젝트)을 따로 철거하는 수단은 아직 없다**(사용자 답 "지금 철거 가능한 방어 시설이 없지 않나? 문, 목책 제거되면 방어시설이라도 그냥 기초거점까지 파괴된 모습으로"). 철거 가능한 방어 시설이 생기면 그때 문과 같은 우클릭 채널링 파괴로 붙이고 방어 → 기초 강등 규칙을 사용자와 정할 것. 주둔 거점 상한 2, 출구에 가까운 쪽이 후방·먼 쪽이 전방(`OccupationMath.ClassifyRearFront`). 정원 가득 + 여유면 가장 가까운 기초 거점을 방어 거점으로 지정(`Room.DefenseDesignated`)하고, 후퇴·휴식을 마친 점령 파티가 그 방에서 방어 시설을 지은 뒤에야 재출격한다(`PartyRetreatSystem.TickRest` → `OccupationSystem.EnsureDefenseBuilt`). 후퇴 목적지 선택은 `RetreatBases.ChoosePreferred`(방어 > 기초), 거점 판정은 `RetreatBases.IsUsable` = `BaseStage != None`. 후퇴도주 문서의 "점령 파티 쪽은 확장하지 않는다" 결정은 이 구현으로 해제됐다.
- **목책(2026-10-22)**: 기초 시설의 임시 오브젝트(명세서는 "인류 문·목책 등"만 적고 외형·위치·체력을 정하지 않아 전부 연출·수치 판단 — 사용자가 동작을 선택했다: **통행 차단 + 문처럼 철거 가능**). `InteractableObject`(태그 `DoorSystem.FenceTag`="Object/Fence", 체력 `FenceMaxHp` 200 자리표시자)이고 문 코드가 가정하는 것(게이트 문턱·방 이탈 판정 `IsDoorTile`·진형 문 줄·`TryFindKnownDoorInCurrentRoom`)을 오염시키지 않으려고 **`DoorTag`를 재사용하지 않았다** — 체력(`DoorHp`)·소유 진영(`DoorOwnerFaction`)·채널링 파괴 경로만 문과 공유하고, 공유 지점은 `DoorSystem.IsBarrier`(문 또는 목책) 한 곳이다: `IsBlockedByClosedDoor`(= `UnitFunction.CanMove`/`AStarMovement`의 이동 차단), `UnitFunction.OnUpdate` 채널링, `PlayerCommandFSMState.IsPendingObjectAttackValid`(우클릭 철거 — 자기 진영 목책은 대상 아님), `RemoveDoor`, `BuildingControlPanel`(이름·체력·소유 진영), `CanFactionReachRoom`(문 안쪽 목책도 통행 조건). **자리**: 방 쪽 문 묶음(1×2)의 문 줄을 방 안쪽으로 한 칸 민 두 칸(`DoorGeometry.TryGetInward` — 문 타일의 이웃 중 같은 방인 쪽; 안쪽을 못 정하거나 칸이 바닥이 아니거나 다른 오브젝트가 있으면 그 칸은 세우지 않음)에 묶음 하나로 선다(`DoorSystem.CollectRoomGates`가 문과 목책 한 벌의 자리를 모은다, `RoomGate`). 비주얼은 `FenceVisual`(코드로 그린 16×16 말뚝 자리표시자, 칸마다 한 장), 시야를 막지 않는다(`IsFullyBlocking=false`). 건물은 목책 칸에 못 짓는다(`BuildingManager` 1-1b). 조사 후보에서 제외(`Unit.ComputeInvestigateTarget`). **⚠️ 통행을 막으므로 점령 파티가 플레이어 방(게임 시작 방 포함)에 거점을 세우면 그 방의 플레이어 몬스터가 문 + 목책에 갇힌다** — 우클릭으로 목책→문 순서로 부숴야 나온다(사용자가 위험을 듣고 차단을 선택했다).
- **자리표시자/해석(전부 구현현황 문서에 있음)**: 코어 HP 1000·수복 돌 300·건설 150 인-초·정원 = 처음 출격 인원·진출 시 미확인 방 허용(`OccupationSystem.AllowUnknownAdvance`, 기본 OFF — 2026-10-21 사용자 결정으로 ON에서 변경, 핵심본 6장과 같은 방향. 꺼두면 이웃 방 위험도 기록이 생길 때까지 점령 파티가 진출하지 못하고 후퇴 뒤 재출격의 안전한 진출 방 판정도 같은 값을 따른다; debug 메뉴 토글로 켠다). 인류 문으로 바뀐 방에서도 플레이어는 건설할 수 있으나 인류 문은 파괴해야 지나갈 수 있어, 점령 파티가 플레이어 방(게임 시작 방 포함)에 거점을 세우면 그 방의 플레이어 몬스터가 갇힐 수 있다. 건설 불가 안내는 `BuildBlock`(코어 파괴/미확보 방/지형)별로 나뉜다. 방 라벨은 인원 제한(N/M)만 보여 주고, 소유 진영·방 확보 진행(남은 적)·인류 거점 단계와 공사 진행·코어 상태는 라벨을 좌클릭하면 뜨는 방 정보 패널(`BuildingControlPanel.ShowForRoom`, 문구는 `RoomStatusText`)에서 조회한다(2026-10-21 사용자 요청 — 라벨 아래에 유닛·건물·오브젝트가 있으면 그쪽 클릭이 우선하고 현재 선택은 유지, 판정은 `GameSession.TryGetRoomLabelAt`). 기절 중에는 코어·문 채널링이 멈춘다. **거점 공사 연출(2026-10-21)**: 명세서엔 공사 연출 규정이 없어(12장 "현장 유닛이 시간을 들여 수행", 19장 "거점 단계 구분 표시"뿐) 전부 연출 판단이다 — 세 겹이다(2026-10-21 재설계 — 처음엔 문마다 안쪽 칸에 울타리 표식 + 진행 막대를 뒀지만 사용자가 마음에 들지 않아 전부 교체했다. 같은 날 넷째 겹이던 "방 테두리가 진행도만큼 인류 색으로 채워짐"은 2026-10-22에 걷었다 — 위 "방 윤곽선은 플레이어 방 확보 전용" 참고): ① 방 안 빈자리에 바닥 청사진(3×3 점선+격자, 진행도만큼 아래에서 채워짐)과 건설물(기초=천막, 방어=망루, 25%마다 한 단 올라감)을 세우고(`BaseSiteVisual`, `InteractableObject` 로직이 없는 순수 비주얼이라 이동·인지에 영향 없음, 자리표시자 스프라이트, 안개 속 방은 숨김) 일꾼은 그 둘레(`AIMovementHelper.TryFindWorkSlot`)에 선다 ② 일하는 인원 발치에 먼지, 건설물에 망치 불꽃(교전으로 공사가 멈추면 멈춘다) ③ 완공 상징물(사용자 요청 2026-10-21 "기초 거점에 상징물 두고싶어", 순수 비주얼로 확정): 기초 시설을 완공하면 청사진이 걷히고 건설물(천막)이 불꽃과 함께 자리 잡아 그 자리에 계속 남는다(`BaseConstruction.Complete(room, defense: false)` → `BaseSiteVisual.Settle`). 방어 시설 공사 중에는 같은 칸에 망루가 올라가므로 천막을 숨기고, 방어 시설을 완공하면 현장이 번쩍이며 사라지고 천막은 걷히며 같은 칸에 서는 방어 시설 오브젝트의 스프라이트가 주황 자리표시자 대신 망루로 바뀐다(`BaseSiteVisual.ApplyDefenseEmblem` — 방어 거점의 상징물은 오브젝트 자신이라 따로 비주얼을 겹치지 않는다). 거점을 잃으면 천막을 걷고 방어 시설 오브젝트도 함께 철거한다(`Reset` + `OccupationSystem.RemoveDefenseFacility`, 사용자 요청 — 예전엔 방어 시설 오브젝트가 거점을 잃어도 남았다). **건설물·상징물은 크고 진한 색으로 그린다**(2026-10-22 사용자 요청 "천막 크기 색 키우자, 방어 거점도 동일" — 테두리를 거점에서 뺀 뒤 상징물이 거점을 알리는 주된 표시라서): 청사진(3×3)이 선 현장은 `BaseSiteMath.StructureScale` = 2.4배(영역 ±1.5칸 안에 들어가는 한도 — 키우면 이웃 칸을 덮는다), 1×1 자리는 1배를 지킨다(겹침 방지가 사용자 요구). 천막은 인류 파랑 줄무늬 + 금빛 깃발, 망루는 석조에 주황 흉벽·띠·큰 깃발(방어 = 주황, 공사 중 청사진·불꽃 색과 같은 계열)이고 둘 다 실루엣에 어두운 외곽선을 둘러 바닥 위에서 묻히지 않게 했다. 스프라이트는 여전히 코드로 그린 16×16 자리표시자라 확대하면 도트가 굵다(전용 아트가 생기면 교체). 방어 시설 오브젝트는 `ApplyDefenseEmblem(비주얼, 현장 반경)`으로 같은 배율로 키운다. 천막은 오브젝트가 아니라 칸을 막지 않으므로, 상징물이 덮는 영역(크게 그린 3×3 자리면 둘레 한 겹까지, `IsEmblemFootprintBlocked`)이 건물·구조물이나 시체가 아닌 오브젝트(함정·전리품)로 3초 넘게 막히면 다른 자리로 옮긴다 — 3×3 자리를 먼저 찾고 없으면 1×1로 줄여 한 칸 크기로 옮긴다(`TickEmblems`/`RelocateEmblem`). **현장 자리는 `BaseSiteMath.TryPickSite`가 정한다**: 영역 안 모든 칸이 방 안이고 걸을 수 있는 바닥(`IsStaticTileWalkable` — 벽·계단·건물·코어 제외)이며 오브젝트·문·문 앞 통과 구간·방 인원 라벨(`room.Bounds.center`에 놓이는 `N/M` TextMesh) 아래가 아니어야 하고, 가능하면 둘레 한 칸도 계단·건물·코어·오브젝트에 닿지 않는 곳을 고른다. (3×3·여유) → (3×3) → (1×1·여유) → (1×1) 순으로 완화하며 그래도 없으면 현장 연출 없이 일꾼이 예전처럼 문 곁에 선다(공사 진행은 방 정보 패널의 "건설 N%"로만 보인다). 자리는 방마다 기억하고 3초 넘게 막히면(플레이어가 영역에 건물을 짓는 등) 다른 자리로 옮기며 일꾼은 새 자리를 다시 배정받는다. 방어 시설 오브젝트(`SpawnDefenseFacility`)도 같은 자리 한가운데에 선다(예전엔 방 중앙이 계단 칸이어도 그 위에 섰다). **방 중앙 근처에 새 연출을 놓을 땐 이 겹침 규칙(계단·건물·코어·오브젝트·문·라벨)을 같이 볼 것.** 기초 공사는 착공·절반·완공 알림을 내며, 말풍선은 리더가 착공 때 하는 건설 지시(`SpeechId.BaseBuildStart`)뿐이다(일꾼 작업 소리·완공 말풍선은 2026-11-04에 삭제 — "머리 위 대사 연출" 절 참고).
- **미구현**: 14장 충원·후방 이동(후속 파티 편입 규칙·정원 수치 확정 필요), 11장 시설 인수(야생 생성 정원 규칙·10장 조사 단계는 2026-10-25 구현), 12-1장 확인 결과 기반 진출 판단, 8장 플레이어 잔해 회수, 7장 부산물 장치 연구·결합(관련 필드·상태는 쓰는 곳이 없어 제거 — 구현 때 `CoreMath`/`InteractableObject`에 다시 넣을 것), 5장 감시 화면, 18장 외출자 성장, 16·17장 시체 회수·자율 탐색.
- 컴파일(오류 0·경고 71) + 순수 판정 하니스 44건(`CoreSystemTests`·`OccupationTests`)까지만 확인했고 **Unity 플레이는 미확인**이다(건설 현장 자리·문 소유 전환 후 통행·웨이브 인수인계·잔해 줍기·반출·후퇴 목적지 선택).
- **문 제어(2026-10-25, 사용자 요청 "일단 플레이어가 문을 클릭했을 때 자기 진영의 문 열기·닫기")**: 문 정보 패널(`BuildingControlPanel.DrawDoorControls`)의 "문 열기/닫기"가 `DoorSystem.TrySetManualOpen`을 부른다. 열어 둔 문(`InteractableObject.DoorManualOpen`)은 닫을 때까지 누구나 통과하고 시야도 열린다(`IsBlockedByClosedDoor`가 진영 판정을 건너뜀). 판정은 순수 `DoorControlRules`: 플레이어 소유 문만(인류·야생 문은 제어 불가 — 원래 던전 문은 생성 시점 방 소유 진영으로 고정돼 대부분 야생이라 부수고 재설치하기 전엔 못 쓴다), 담당 코어 파괴 중엔 불가, 닫기는 문 앞·뒤 2칸(`DoorGeometry.ClearanceTiles` — 문 폭 그대로의 직선 구역)에 어느 진영이든·은신 포함 유닛이 없을 때만(버튼 회색 + "문 근처에 유닛이 있어 현재 문을 닫을 수 없습니다."). **확정(2026-10-25 사용자)**: 기존 던전 문은 플레이어가 제어하지 않는다 — 부수고 플레이어 문으로 다시 설치해야 제어할 수 있다("기존 던전 문도 확보한 방에서 제어"(4장 표)는 만들지 않음, 문 소유는 방 점령과 분리 규칙 유지). 정신력 감소 입력(HP 피해·낮은 HP)도 아직 건드리지 않는다. 문 앞·뒤 비움 규칙은 한 곳(`DoorControlRules`·`DoorGeometry.ClearanceTiles`)에 있으니 재사용할 것. 문 열기/닫기 클릭은 사용자가 직접 확인했다("잘 되는듯").
- **인류 문 자동 개폐(2026-10-25, 5-1·6장)**: 인류 소유 문은 인류가 접근하면(`NotifyApproachAttempt`) 실제로 열리고(`InteractableObject.DoorAutoOpen`) 열린 동안 몬스터도 통과한다(`IsBlockedByClosedDoor`/`DoorSystem.IsHeldOpen`) — 후퇴 인류를 따라 들어올 수 있다. 문 앞·뒤 2칸에 어느 진영이든 유닛이 없으면 `TickAutoClose`가 닫는다(0.25초 검사·최소 0.5초 열림). 같은 기초 시설의 목책은 `LinkedGateDoor`로 문 열림을 따라간다(2026-10-22의 "목책은 통행 차단"에 대한 예외 — 싫으면 대입만 지운다). **플레이어 문은 자동으로 열리지 않는다**(클릭 제어만). kill-switch `AIBehaviorConfig.humanDoorAutoControlEnabled`.
- **코어 조사 단계(2026-10-25, 10-1장)**: 인류 파티는 코어를 공격하기 전에 먼저 조사한다 — 코어 방에서 조사자(리더가 방에 있으면 리더, 없으면 12초 뒤 이 방의 첫 파티원)가 `TacticalFSMState.TryStartCoreInvestigation`으로 `Human.currentInvestigation`(IsPartyGoalTarget)을 만들고, 이동·8초 진행·중단(본인 피격 시 50% 손실)·5초 경계 뒤 재개는 일반 조사 경로를 그대로 탄다. 완료하면 `Party.InvestigatedCoreIds`에 기록하고(코어는 파괴되지 않음) 그때부터 `HasCoreAttackTarget`이 참이 되어 파티원 전원이 공격한다. 조사 전 나머지는 제자리 대기(`CoreInvestigationWait`). 코어는 `obj.IsInvestigated`(전리품·전역)를 쓰지 않고 파티 기록만 쓴다(다른 파티는 따로 조사). 파티 없는 인류는 조사 없이 공격.
- **시야 범위 표시(2026-10-25, 5-2장)**: 플레이어 몬스터를 하나만 선택하면 그 시야·인지 범위가 선택이 바뀔 때까지 표시된다(`UnitGenerate.RefreshSelectionVisual`, 여러 마리 선택은 표시 안 함). **판단용 수치 오차는 전부 꺼져 있다**(`WeightMath.JudgementErrorEnabled=false`가 `HumanKnowledgeBase.ApplyInfoValueNoise/ApplyHiddenInfoNoise`를 막음 — 정보 유형 오차·이해도 숨은 정보 오차 포함, 사용자 결정 2026-10-25).
- **계단 개방(2026-10-25)**: `CoreSystem.TryActivate`가 보스방 코어를 처음 활성화하면 그 방의 다음 층 계단 데이터(`CreateMap.OpenStair`)를 연다. 연출은 없고 `NavigationFSMState.CrossStairs`는 `stairIsOpen`을 확인하지 않아 실제 이동 제한은 걸려 있지 않다. **야생 생성 정원**: `WildBaseSpawnerComponent`가 `Room.MaxPopulation` 기준(`WildSpawnMath.CanSpawn`), 방 클리어 집계는 야생 거점 유닛을 세지 않는다. **재출격 현장 인원**은 방 정보 패널에 표시(`OccupationSystem.ResortieText`).

## 리더 명령 (2026-11-01)

`Assets/문서/공식문서/리더명령/`(설계명세서 v0.15 = 구현 대상, 요약본·순서도 = 참고)의 구현이다. 구현현황·장별 태그·자리표시자 표·L01~L30 대응·플레이 확인 체크리스트는 `Assets/문서/구현현황/구현중/리더명령_구현현황_2026-11-01.txt` — 다시 손댈 때 그 문서부터 확인한다. 「파티 구성 설계 명세서」(v0.4)는 2026-11-11에 도착해 컨셉 편성은 이제 `PartyPlanner`가 한다(아래 "파티 구성" 절). 상위 지휘관 편성과 점령 병력 충원 합류는 여전히 스텁이다.

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- 코드는 `Assets/Script/Unit/Command/`에 역할별로 나뉜다. 순수 판정: `LeaderMath`·`CommandSelectionMath`·`StrikeTriggerTracker`(콘솔 하니스로 실행 가능). 부수효과: `LeaderSuccessionSystem`(선정·지휘 상실·10초 승계) · `CommandIssueSystem`(0.25초 발령 판단) · `CommandSkillSelector`(행동 우선 명령 중 기술 선택) · `FocusAttackSystem`(개인 수행·추적·차단물) · `LeaderBuffSystem`(기본 버프) · `DeathShockSystem`(사망 충격) · `ExpeditionCommandSystem`(상위 지휘관·상위 공동 공격). 상태: 유닛 `LeaderComponent`(`Unit.LeaderState`), 파티 `Party.Command`(`PartyCommandState`, `Party.Command.cs` partial). 켜짐 스위치는 `LeaderCommandSettings.Enabled`(`AIBehaviorConfig.leaderCommandSystemEnabled`, 기본 켜짐) — 이상 동작이 의심되면 먼저 끄고 확인한다.
- **통솔력은 단일 스탯이다**: 기본 `BaseStat.leadership`(리더 선정·기본 버프 자격) / 현재 `LeaderState.CurrentLeadership`(새 명령 자격·전파 반경·버프 강도·정신력 완화, 일시 보정 `SetLeadershipModifier`). 예전 `charisma`/`leadershipRange`는 프리팹에 직렬화돼 있어 필드만 남고 아무도 읽지 않는다. **기본 통솔력·보유 명령·명령↔스킬 연결은 프리팹이 아니라 `Assets/Data/leader_commands.json`(자리표시자)에 있다** — 문서가 클래스별 값을 후속 콘텐츠로 미뤘고 임의 수치로 채우지 말라 했기 때문에 값은 기획이 확정할 때까지 임시다.
- **리더 승계는 즉시가 아니다**: 사망·개인 도주를 확정하면 그 즉시 명령·버프·집결·공동 이동·진형·파티 후퇴가 끝나고(`LeaderSuccessionSystem.OnLeaderLost`) `Party.Leader`가 null이 된다. 파티 공통 10초(사망=실제 사망 시각, 도주=소속 생존 파티원의 최초 확인 시각 — `MentalSystem.OnFleeKnown`이 알림) 뒤 `Resolve`가 그 시점의 생존·기본 통솔력≥10·도주 미확정 중 후임을 고른다(기본 통솔력 → 등급 → `Unit.PassTieBreak`). **`Party.AssignLeaderIfNeeded`는 초기 선정·정상 이탈 재선정·안전망 전용이고 승계 대기 중엔 아무것도 하지 않는다 — 리더를 즉시 다시 채우는 호출을 새로 넣지 말 것.** 대기 중(`Command.SuccessionPending`)엔 개인 후퇴도 시작하지 않는다(`RetreatSystem.EvaluatePersonalRetreat`). `Party.Leader`는 이 10초 동안, 후임이 없으면 계속 null일 수 있으니 새 코드는 null을 가정할 것.
- **명령의 흐름**: 리더(`Party.Leader == human`)가 `CommandIssueSystem.Tick`에서 8장 순서(고유 → 상위 → 집중 → 행동 우선)로 하나만 발령 → 현재 통솔력 전파 반경 + `PropagationSystem.InPropagationRange` 안의 파티원에게 `FocusOrder`/`ActionOrder`를 사본으로 준다(같은 `CommandId` 재전달은 시간 연장 없음). 쿨타임(`Party.Command.CooldownUntil`)은 파티 쪽에 있어 리더가 죽어도 흐르고 후임이 이어받는다. 집중 공격 수행은 `CombatFSMState.SelectAttackTarget`이 지정 적을 선반환(개인 이동 한도 면제), 놓치면 Tactical `FocusPursuit`(`TacticalBehaviorType` 맨 뒤 값, 설정 에셋에 없어도 경계 위에 자동 삽입)이 5초 추적. 행동 우선 명령은 `CombatFSMState.EngageTarget`의 스킬 선택 루프 앞에서 `CommandSkillSelector.TryPickActive`가 연결 기술을 먼저 고르고, 못 고르면 기존 선택을 그대로 한다.
- **기본 버프·사망 충격은 `StatModifierLedger`로 한다**: 출처 키별 가산 델타를 장부에 기억해 정확히 되돌리는 방식(`SkillAction_PartyBuff`와 같은 원리). `CombatStat`/`BaseStat`/`VisionStat`의 세부 스테이터스 12종만 건드리고 파생 능력치는 `CalculateDerivedStats`가 새로 계산한다. 새 일시 능력치 효과를 만들면 `Stats.Set(출처키, ...)`/`Remove`를 쓸 것(직접 더하고 빼지 말 것).
- **집결 기한(5-2장)**: 8초 / 가장 늦은 도착 예정+3초 / 기한 뒤 마지막 위치를 아는 미집결자 5초 수색 / 위치를 모르면 이번 대기에서 제외(`Party.ApplyRallyRules`). 리더가 직접 본 파티원 위치(`PartyCommandState.LeaderLastSeen`)가 '마지막 위치를 안다'의 기준이다. 기존 60초·절대 상한은 교착 방지 안전장치로 남았고 `leaderRallyRulesEnabled`로 끈다. 공동 이동 진형에서 리더는 자기 전투 역할 랭크를 따른다(`PartyFormationMath.ResolveRoleRank` — 옛 `ResolveRank`의 리더 1랭크는 시스템을 끈 폴백).
- 검증: `dotnet build` 오류 0·경고 71, 순수 판정 콘솔 하니스 45건 통과(수정 전 기준), 신규 Unity 테스트 71건 통과(`Assets/Tests/LeaderCommand*.cs`), 전체 스위트 981/30(실패는 기준선 8개 픽스처뿐). 콘솔 하니스는 `LEADER_HARNESS`를 정의해 Unity 의존 픽스처를 뺀다. **2026-11-04에 에디터를 닫고 헤드리스 플레이(임시 드라이버, 삭제함)로 실제 게임 흐름을 확인했다**: 웨이브에서 강공격·제압·집중 공격이 자연 발령되고(간격 ≥10초·적용 5초 전부 일치), 겸임 상위 지휘관 사망 → 즉시 지휘 종료·10초 뒤 후임·버프 재계산(통솔력 ±20 추종)·사망 충격, 리더 도주 → 첫 확인 0.2초 뒤 시계 시작·정확히 10초 뒤 후임, 검사 15~43건 통과·예외 0건. 말풍선 위치 같은 연출·스킬 시전 방향·상위 공동 공격(파티 2개 필요)은 눈 확인이 남아 있다. **같은 날(2026-11-04) 남은 미구현을 사용자 위임("남은 결정 너가 임의로 결정")으로 구현했다**: ⑪ 전파 범위 안에 수신자가 0명이면 어떤 전술 명령도 내리지 않는다(`CommandSelectionMath.HasRecipient`, `CommandIssueSystem.Tick`의 공통 가드 — 예전엔 행동 우선 명령만 가드가 없었다) ⑫ **강공격 계기는 강공격을 실제로 낸 때만 소비한다**(`ConsumesStrikeTriggers`) — 제압·보호가 먼저 나가도 강공격 계기는 근거가 유효한 동안 남는다(5-1-표2) ⑬ **미집결자 수색 이동**(순서도 P02): 집결 기한 뒤 마지막 위치를 아는 미집결자 중 집결 명령을 받지 못한 쪽으로 리더가 나가(`WaitReason.SearchingAbsentee`, `Party.StepSearchAbsentee` → `SlotSeek.Step`) 도착 후 5초 관찰 → 시야로 다시 보면 집결 명령 전달(`ResolveFoundBySearch`) → 못 찾으면 미확인 제외 → 집결지 복귀 후 집결 완료. 이 단계는 `Party.ApplyRallyRules`의 `RallySearchPhase`(None/Travel/Observe/Finished)가 정하고, `Party.RallyClock`이 테스트용 시계 주입점이다. **(2026-11-12 정정 — 파티 구성 8-1장 3·4번·순서도 P02 "우선 위치로 공동 이동" 반영)**: 예전엔 "리더만 나선다(대원은 집결 자리를 지킴)"로 해석했지만 문서는 "모인 인원이 해당 위치를 관찰할 수 있는 유효 지점으로 함께 이동하고 전방·후방·좌우를 나눠 5초 수색"이라 정했다. 지금은 집결 지점에 자리를 잡고 선 파티원이 리더와 같은 `WaitReason.SearchingAbsentee`(대원은 `WaitState.SearchFollower`)로 함께 나가고(`Party.SendGroupToSearch`), 각자 수색 위치가 직선으로 보이는 서로 다른 칸·시체 점유 칸 제외(`PickSearchSlot`, `RallyGroupSearchMath.IsObservationTile`)로 가며, 전원이 도착(또는 이동 상한 20초)한 뒤부터 5초 관찰하는 동안 `RallyGroupSearchMath.FacingVector`로 전방·우·후방·좌를 나눠 본다. 끝나면 전원 집결 자리로 돌아온다(`ReturnSearchersToRally`). 우선 위치는 알려진 경로 기준 도착 예상시간(`EstimateRallyWalkSteps`)이 짧은 곳, 동률이면 최근 확인(`LeaderMath.PickRallySearchTarget`, 8-1장 2번). kill-switch `LeaderCommandSettings.RallySearchGroupMoveEnabled`(끄면 리더만 나서는 예전 동작 — 기존 수색 테스트 4건이 이 상태를 고정한다). **문서에 없어 내가 정한 값이니 기획이 바꿔도 된다**: 이동 상한 20초, 아직 집결 지점으로 오는 중이거나 다른 대기를 하는 사람은 따라나서지 않는다. 컴파일·순수 테스트만 확인했고 플레이 미확인. 새 대기 사유(`SearchingAbsentee`)를 만들었으니 대기 사유를 나열하는 곳(`IsRallyOrAdvanceWait`·`RoomConfinementMath.IsLeaderOrderWait`·`TrapPartySystem.IsCommittedToPartyMovement`·`CanInvestigate`)에 같이 넣을 것. 헤드리스 플레이로 리더가 실제로 나가 관찰하고 돌아와 집결이 끝나는 것을 확인했다(발견 경로는 단위 테스트만).
- **검증에서 찾은 결함은 2026-11-02에 수정했다**(`리더명령_검증_2026-11-01.txt` 5·8장): ① 접근 제한 거리는 `CombatFSMState.ChaseTarget` → `FocusAttackSystem.AllowsChaseStep`이 집중 공격 지정 적을 쫓는 근접 인원의 현재 A* 경로를 걷기 직전에 검사한다(기본 0이라 꺼짐, "다른 허용 경로 탐색"은 없는 근사) ② 제압·보호 CC는 `CommandSkillSelector.AimAt`으로 겨눌 적 쪽 방향을 맞춰 판정·시전 ③ 파티 집중 공격 지정은 개인 지정 소지자가 없고 리더가 못 보면 끝나고 리더 정상 이탈도 `CommandIssueSystem.OnLeaderLost`를 부른다 ④ `UnitFunction.OnUpdate`에서 `ExpeditionCommandSystem.Tick`(상위)이 `CommandIssueSystem.Tick`(일반)보다 먼저다 — **8장 순서는 판정 함수가 아니라 이 호출 순서이니 바꾸지 말 것**(테스트 전용이던 `SelectTier`는 삭제) ⑤ `LeaderBuffSystem.Tick`은 시스템이 꺼져도 불러야 이미 건 버프가 되돌아간다. F6(전파 반경이 현재 통솔력을 따름 = 13-1장)·F9(이름 문자열 식별)·F10(가산 장부의 버프·충격 겹침 근사)은 결함이 아니라 설계 결과라 그대로 두었다. 같은 날 재감사(검증 문서 9장)에서 더 고친 것: ⑥ 상위 공동 공격 지정도 소지자 0명+지휘관 미확인이면 끝난다(`ExpeditionCommandSystem.UpdateSuperiorFocusValidity`) ⑦ **강공격은 `StrikeTriggerTracker.CanJudge` — 리더가 교전 중인 적을 직접 볼 때만 판단한다**(5-1장 그대로, 계기는 소비되지 않고 남음) ⑧ 상위 지휘관이 지휘를 잃거나 던전 밖으로 나가면 직책·상위 지정을 비운다(`OnSuperiorLeftExpedition`, `Party.OnMemberExited`가 호출). **2026-11-03에 근사 두 가지를 풀었다**: ⑨ 집결 도착 예정 시각(`Party.ApplyRallyRules`)의 걸음 수는 이제 직선 거리가 아니라 실제 경로 길이다(`Party.EstimateRallyWalkSteps` → `RetreatBlockResolver.TryGetBaselineLength`의 구조 경로, 다른 층이거나 길을 못 찾으면 예전처럼 직선) ⑩ **상위 지휘관 사망은 같은 원정의 다른 소속 파티원에게도 전파된다**(`PartyDeathRecord.DeadWasSuperior`/`OwnerParty`, `PartyDeathSystem.CollectAffectedMembers` — 점령 파티는 원정이 아니라 제외, `ExpeditionCommandSystem.InSameExpedition`이 판정). 같은 수정에서 **리더 사망 효과(−20/−10·능력치 충격)는 `PartyDeathSystem.LeaderDeathApplies`가 "죽은 리더의 파티원 또는 상위 지휘관이었다면 같은 원정원"에게만 적용**한다 — 예전엔 아무 파티의 발견자나 다른 파티의 리더 시체를 보면 −20과 충격을 받았다(18-2장 "관련 없는 다른 파티는 일반 사실 정보만 기록"; 지금은 일반 사망 감소 −10뿐). 상위 지휘관 사망의 *전파* 경로(`PropagateFrom`·`TickOngoingPropagation`의 전파 범위 판정)는 맵이 필요해 단위 테스트로 못 닫았다 — 플레이 확인 대상이다.


## 자원 경제 · 유닛 생산 (2026-11-05)

`GrimArchive 자원 경제와 유닛 생산 설계명세서 v0.2 개정 (2026-10-29)`의 구현이다. 장별 구현 현황(`✅/🔶/❌`), 자리표시자 단가 표, 68건+보조 3건 자동화 검증 결과, 플레이 확인 체크리스트는 `Assets/문서/구현현황/구현중/자원경제생산_구현현황_2026-11-05.txt` — 자원·시설·생산·시체 정제·연구·진화·코어 수복을 다시 손댈 때 그 문서부터 확인한다. 이 섹션은 앞선 절들의 레거시 `Wood/Stone`, 처치 즉시 자원 지급, 건물 즉시 설치, 코어 즉시 수복(`RestoreStoneCost = 300`) 서술을 대체한다.

### 규칙 (이걸 다시 손댈 때 먼저 볼 것)
- **자원 체계와 정산 단일 창구**: 자원은 `ResourceType.LifeEnergy`(생명 에너지)와 `ResourceType.SoulShard`(영혼 파편) 2종뿐이다(`Wood`/`Stone` 재도입 금지). 모든 잔고 조회·예약·차감·환급·표시는 `Assets/Script/Production/ResourceAccount.cs`(`ResourceAccount`·`ResourceTransaction`·`EconomyMath`)를 거친다 — 내부 잔고는 `double` 소수 유지, 소수 비용 결제는 정수 올림(`CeilCost`), UI 표시는 정수 버림 + 미차감 예약 병기(`N (-M)`), 환급·시설 해체·야생 전리품·아군 시체 회수 보조금은 `CumulativeEarned`(외부 누적 획득량)에 합산하지 않는다(`CountsTowardCumulativeEarned`). 영혼 파편 소비와 `연구시설` 건설은 첫 코어 완전 활성화 시 영구 해금된다(`ResourceManager.UnlockSoulShardAndAdvancedSystems`, 코어가 일시 파괴되어도 해금 이력은 유지).
- **처치 즉시 보상 없음 · 시체 회수·정제 경제**: 인류·야생 처치 순간 자원을 바로 지급하지 않는다(`HumanFactionBehavior`/`WildMonsterBehavior` 즉시 보상 제거, `GameSession.DespawnCorpsesForNewWave` 비활성화). 시체(`InteractableObject.CorpseEconomyData`, `CorpseRecord`)는 시간이 지나도 변하지 않는다(**시체 부패 시스템은 2026-12-03 회의록 12.02로 제거됐다** — `Decay01`·`FullDecayDurationSeconds`·`TickFieldOrCarryDecay`·`GameSession.TickCorpseDecay`·운반 중 부패 낙하 알림·부패 % 표시 삭제, 정제 가능 여부는 종류 `IsSpeciesRefinable`만 본다). `시체 보관·정제 통합시설`(`CorpseRefineryState`)에 입고된 시체는 우선순위(영혼 파편 보유 → 생명 에너지 → 도착 순서 = 고유 번호)대로 자동 정제 완료 시점에 보상이 지급된다 — 부패가 우선순위에서 빠졌어도 코드는 원래부터 이 순서였다. 진화 완료 몬스터의 시체에는 누적 기준 진화 영혼 파편의 20%가 추가된다.
- **⚠️ 2026-11-12 갱신 — 손상 시설의 "일반 기능 정지"는 건설 설계명세서 v0.2가 대체했다: 손상 효율 e로 계속 가동하고 실제 수리 중에만 멈춘다(맨 아래 "건설 — 시설 시공" 절).**
- **현장 작업자 진행 · 손상 정지 · 차액 수동 승인**: 건설·업그레이드·수리·코어 수복·분해/재설치·생명 에너지 채취·유닛 생산·시체 정제·연구는 모두 작업자가 상하좌우 인접 타일에 붙어 진행한다(`WorkSpeedMath`, 최대 4기 공동 배율 `1.0 / 0.7 / 0.5 / 0.3`). 청사진은 착공 시점에 비용을 차감한다. 완공 시설의 현재 HP가 최대 HP 미만이면 최대 HP 수리 완료 전까지 일반 가동과 업그레이드가 멈춘다. 수리(`RepairSession`)와 코어 수복(`CoreRestoreSession`, `CoreSystem.RestoreLifeEnergyCost = 300`, 코어방 내 미회수 `CoreSalvage` 선택 시 50% 감면) 도중 추가 피해가 발생하면 차액을 자동 결제하지 않고 진행을 멈추며 UI 수동 승인을 기다린다.
- **유닛 생산 · 전역 연구 원장 · 개체 진화 · 분해 이동**: 유닛 생산(`FacilityProductionQueue` + 방 단위 `SpawnArbitrator`)은 1~99 묶음 예약·선두 1기만 비용 선점·진행도 100% 조건 미충족 시 `생산 완료 · 출현 대기` 보존 규칙을 따른다. 연구 진척은 시설이 아니라 `GlobalResearchLedger` 전역 원장에 남으며(수동 취소=환급+진척 보존, 파괴·철거=지불 상태+진척 보존 후 타 연구시설 0비용 재개), 완료된 종족 강화와 개체 수동 진화(`EvolutionSession`) 능력치 변경은 모두 `StatModifierLedger`를 통해서만 반영한다. 시설 1타일 분해 이동은 `RelocationSession`과 `InteractableObject.CoexistingObjects`(시체·포장물 타일 공존)를 쓴다.
- **일시정지 및 입력 불변식**: 이 프로젝트의 일시정지는 `Time.timeScale = 0.0001f` + `GameSession.isPaused = true`를 쓰므로 모든 경제·작업·진화 틱 가드는 `Time.timeScale < 0.01f || isPaused`로 막는다(일시정지 중 진행 0, 예약 입력만 허용). 좌클릭=선택·조회 전용 / 우클릭=이동·작업·운반·배치 확정 전용 규칙과 아군 몬스터 코어 공격 금지 규칙은 그대로 유지한다.
- **검증**: 순수 C# 엔진(`Assets/Script/Production/*.cs`)과 `Assets/Tests/EconomyProductionSystemTests.cs`(명세서 `23-표1` 27건 + `24-표1` 31건 + `24-2-표1` 10건 + 보조 3건 = 71건)가 런타임/에디터 빌드 오류 0개 및 콘솔 NUnit 러너 104/104(기존 `CoreSystemTests`/`DefeatTests` 포함) 통과까지 확인됐다. Unity 에디터 실플레이 연출·체감 확인은 구현현황 문서의 체크리스트를 따른다.


## 파티 구성 — 출발 편성·유닛 배분·거점 충원 (v0.9, 2026-11-27 개정 반영)

`Assets/문서/공식문서/파티구성11.11/`(설계명세서 **v0.9**(2026.11.19) = 구현 대상, 핵심본 v0.9 = 참고. v0.4(2026.10.19)는 파일이 교체됨)의 구현이다. v0.9는 구판의 집결·진형·보호·코어·후퇴·리더 상실 장을 각 담당 문서(파티 이동·집결·보고 / 탐색반응·경계 / 후퇴·도주 / 코어·점령 / 리더 명령)로 이관하고 **'누가 어떤 구성으로 몇 파티가 출발하는가(편성 계산)와 점령 병력 충원'만** 다룬다. 구현현황·장별 태그·자리표시자·미구현·검증은 `Assets/문서/구현현황/구현중/파티구성_구현현황_2026-11-27.txt`, 구판↔개정판 대조는 `리뉴얼_대조_배치모드_파티구성_2026-11-27.txt` — 다시 손댈 때 그 문서부터 확인한다.

### 규칙 (이걸 다시 손댈 때 먼저 볼 것)
- **사용자 확정(2026-11-27)**: ① 튜토리얼은 **편성표 신설**(`party_composition.json`의 `tutorial`) ② 범위는 **다중 파티 웨이브 + 점령 충원까지 전부**(이전 "웨이브당 원정 파티 1개" 확정은 이번 v0.9로 해제됨) ③ 초기 리더 기본 통솔력 10~19는 **개체 값 덮어쓰기**(클래스 표 `leader_commands.json`은 그대로). 문서가 콘텐츠 표로 미룬 모든 수치(위험도별 파티 수·클래스 비율·강한 유닛 비율·거점 정원 등)는 `party_composition.json` **자리표시자**다.
- **임무(`PartyType`/`MissionKind`)와 컨셉(`PartyConcept`)은 다른 축이다.** `MissionKind`(탐색·회수·일정 수량 소탕·특정 몬스터 소탕·점령·보스·코어 파괴)가 편성이 구분하는 임무고 `PartyType`으로 환산한다(소탕 둘은 `MopUp`; 특정 소탕은 `PartyPlan.TargetSpecies`/`Party.TargetSpecies`로 그 종류 처치만 센다 — `HumanWaveManager.SpeciesKillCount`).
- **튜토리얼 → 정규 전환**: 1층 첫 인류부터 **첫 점령 파티 출발까지**는 기획자의 회차별 편성표를 쓰고(`PartyPlanner.BuildTutorialPlan`, 위험도 기반 자동 편성 없음), 점령 파티 회차(`requiresActivatedCore`)는 1층 코어 완전 활성화 전이면 **직전 회차를 되풀이하고 회차를 올리지 않는다**. 표를 다 쓰면(`TutorialComplete`) 다음 침공부터 정규 편성이다. 부랑자·도망자는 **리더 없이·치료 역할(사제) 없이** 나오고(`Party.IsIndependentGroup`), 첫 정식 파티는 초기 리더를 포함하며 그 리더의 기본 통솔력을 10~19로 덮어쓴다(`GameSession.ApplyInitialLeadership` — 나머지 파티원은 그 아래로 눌러 기본 통솔력 최고 후보가 지정 리더가 되게 한다). 초반 웨이브는 승리 조건(코어 파괴) 없이 전멸·개인 후퇴·전원 이탈로만 끝날 수 있다(리더 없는 파티).
- **정규 침공 편성 순서**(`PartyPlanner.BuildRegularPlan`, 순수): ①~② 위험도로 **출발 파티 수**(`PartyCountMath`, 1파티 확률 0%면 최소 2파티) → ③~④ 보스 재공략·새 점령 **우선 배정**(`PriorityMissionMath`; 한 자리 경쟁은 비중으로, 점령 역전·보고된 진척 감소 허용) 후 남은 일반 파티는 **웨이브당 한 번 정한 일반 임무를 전원이 공유**(`GeneralMissionMath` — 소탕 몫 = 위험도/(위험도+흥미도), 탐색·회수 비교값, 소탕 M/T) → ⑤ 컨셉(임무별 방향표 + **같은 컨셉 연속 출발 시 기본 비중의 10%씩 감소**, `PartyConceptSelector`/`ConceptHistory`)·인원·**유형(단일/편중/혼합)**·클래스별 인원(위험도 기준점 선형 보간 `PartyDangerMath`)·**힐러 상한(총인원÷3, 2인 최대 1명)**(`PartyShapeMath`; 구성이 불가능한 인원·컨셉은 후보에서 제외) → ⑥ **강한 유닛**(`StrongUnitMath` — 최소 규모 평균 총인원×비율, 최대 규모는 80%, 소수 올림 확률 정수화, 첫 배정 분산 → 빈자리 후보 비율 합산 배정) → ⑦ 유닛 확정 → 외부 충원. **컨셉 출발 기록(⑧)은 계획이 아니라 실제 출발 때**(`HumanWaveManager.RecordPlanDeparture`) 남긴다 — 계획 중에는 기록 복사본으로 같은 침공 앞 파티만 반영한다. 순수 계산은 전부 `Assets/Script/Wave/`의 `*Math`/`PartyConceptSelector`, 데이터는 `PartyCompositionTable`(JsonUtility라 사전은 `[{key,value}]` 배열).
- **웨이브당 원정 파티는 1~8개다.** `WavePlan.Parties`를 `WaveSpawner.SpawnWave(IReadOnlyList<PartyPlan>)`가 파티마다 스폰하고, `HumanWaveManager`는 단일 `activeParty` 대신 **파티별 `WaveRun`**(퇴각·잔해 기준선·문 찾기 상태, 종료 여부)을 든다 — 목표 방(보스방)·탈출 지점·`stagingUnits`는 웨이브 전체가 공유한다. 0층 입구 시퀀스는 **한 번에 한 파티씩 차례로**(`_entranceQueue`, 앞 파티가 계단으로 떠나면 다음 파티가 나선다; 차례를 기다리는 파티는 `isInDungeonEntranceSequence`로 던전 안 판단이 안 시작되게 둔다), 웨이브는 **모든 파티가 끝나면**(`FinishRun`) `EndWave`가 웨이브 경계(생존자 기록·번호·전멸 흔적 수명)를 한 번 처리한다. 이전 웨이브 생존자는 **여러 파티의 빈자리를 같은 종류부터** 채우고(`PartyCompositionMath.DistributeSurvivors`) 넘치면 첫 파티에 합류한다. 같은 침공의 비점령 파티는 `ExpeditionCommandSystem` 기준 같은 원정이고, 파티 수가 `superiorMinParties` 이상이면 첫 파티 리더가 상위 지휘관으로 지정된다.
- **일반 임무 입력은 일부 근사다**: 던전 위험도·흥미도는 `HumanKnowledgeBase`의 전역 기록이 비어 있으면(`GetDungeonInterest`는 0 스텁) json `regular.fallbackDanger/fallbackInterest`를 쓰고, 회수 가능 흥미도는 미회수 전리품 수×`lootInterest`, 소탕 위험도 합은 살아 있는 몬스터 종류별 `baseDanger`(없으면 1) 합이다(`PartyPlanContextBuilder`). 보스 재공략(`regular.bossEnabled`)은 보스 임무 절차가 후속 콘텐츠라 기본 꺼져 있다.
- **점령 충원**(4장): 새 점령 파티 = 편성 규칙(우선 배정)으로 출발하고, **외부 충원**은 같은 컨셉의 첫 주둔 거점 건설 시작 뒤 정규 침공 2회마다(`ReinforcementMath.IsExternalCycle`, `OccupationSystem.FirstConstructionInvasion`) 같은 컨셉 거점 정원 합계 20%(소수 버림, 부족분이 있으면 최소 1인구) 한도 안에서 전방 → 후방 순·충족률 낮은 거점·`have/target`이 낮은 클래스 순·큰 유닛이 못 들어가면 같은 클래스의 작은 유닛으로 계획해 같은 컨셉의 정규 파티가 **함께 데려간다**(`PartyPlan.Reinforcements`). 충원병은 `WaveStart`에 목표 층 계단 도착 지점에 서서(`ReinforcementSystem.Dispatch`) `WaitReason.JoiningGarrison`으로 점령 병력의 **현재 전방 거점**(전진·후퇴에 따라 시스템이 목적지를 갱신)으로 걸어가 도착한 순서대로 점령 파티에 편입된다(`OccupationSystem.EnrollReinforcement`, 전투·경계가 우선한 틱엔 멈춤, 길이 막혀 40틱 못 다가가면 합류를 포기해 개인 행동으로). 도착 예정 인구는 부족분 계산에 한 번만 들어간다(`ReinforcementSystem.IncomingPopulation`). **후방 파티 전출(60%)은 순수 계산만 있다** — 점령 병력이 전방/후방 파티로 나뉘는 모델(코어 점령 14-4 후방 이동)이 없어 `OccupationSystem.CollectGarrisons`는 전방 거점 하나만 만든다. 거점 정원은 여전히 처음 출격 인원 자리표시자(`garrison.capacityPerBase`로 덮어쓸 수 있다)다. 리더 재선정은 기존 `Party.AssignLeaderIfNeeded` 규칙만 쓴다(충원 리더가 먼저 편입하는 경우의 "아직 이동 중인 충원병에서 재선정"은 미구현).
- **장비 편성(5장)은 구현하지 않았다** — 인류 장비 개념(무기·방어구·카운터 장비)이 코드에 없고 문서도 "공격 속성·기술 디버프, 장비, 위험도별 착용 인원 순으로 콘텐츠 표를 작성한다"고 했다. 임무 수량은 임무 문서(파티 목표) 소관으로 이관됐지만 `PartyMissionQuota`(발급 시 고정·처음 달성 1회 소비)는 그대로 유효하다.
- 검증: `dotnet build` 오류 0·경고 71(기준선), **순수 엔진 하니스(`PartyEngineTests` 37건)·플래너 하니스(`PartyCompositionTests` 14건, `JsonUtility`를 System.Text.Json으로 대체)는 콘솔에서 실제 실행해 통과**. 새 NUnit은 Unity 배치 테스트러너로 **미실행**(시스템 메모리 부족), 다중 파티 입구 시퀀스·웨이브 종료·충원 편입·상위 지휘관 지정·튜토리얼 전환의 **실제 플레이는 미확인**이다.

## 배치모드 (2026-11-11, 2026-11-27 개정 반영)

`Assets/문서/공식문서/배치모드/`(설계명세서 v0.2 = 구현 대상, 핵심정리 = 참고)의 구현이다. 구현현황·장별 태그·해석 표·플레이 확인 체크리스트는 `Assets/문서/구현현황/구현중/배치모드_구현현황_2026-11-11.txt` — 다시 손댈 때 그 문서부터 확인한다. 유닛을 타일에 놓는 것은 **방어 위치를 저장**하는 일이고, 지금 그곳으로 보내려면 [이동 적용] 뒤 시간을 재개해야 한다 — **저장·이동 명령·실제 도착은 서로 다른 시점**이다.

### 규칙 (이걸 다시 손댈 때 먼저 볼 것)
- **⚠️ 배치모드 안에서만 좌클릭으로 배치한다**(사용자 확정 2026-11-11 — 일반 화면의 '좌클릭=선택, 우클릭=실행' 관례의 의도된 예외). 좌클릭 = 유닛 선택·빈 유효 타일에 순서 첫 유닛 배치·UI 버튼·회전 화살표 선택, 저장 위치 유닛 두 번 클릭 = 미배치. 우클릭·ESC는 열린 회전 UI·인원 목록을 먼저 닫고 → 임시 선택 해제 → (ESC만) 모드 종료. 일반 화면·건설·명령 입력은 그대로 우클릭 실행이다 — 이 예외를 배치모드 밖으로 넓히지 말 것.
- **시간**: 진입하면 자동 일시정지(`GameSession.isPaused=true` + `Time.timeScale=0.0001`, 프로젝트 일시정지 방식 그대로), 종료해도 정지를 유지하고 진입 전 배속으로 복구하지 않는다. 모드 중 Space/1~4는 받지 않는다(`InputManager.Update`가 모드에 위임하고 반환). 하단 [설치]를 눌러도 모드는 유지되고 건설 미리보기가 마우스를 쓴다(ESC는 미리보기만 닫음).
- **상태는 `DefensePlacementSystem`(세션 서비스, `GameSession.Defense`, VContainer 싱글턴 + 정적 `Instance`)이 든다**: `DefenseRecord`(유닛당 전역 하나 — 방·층·타일·방향·재지정 필요)·`IssuedMove`(발행 순간의 목적지·방향 — 이후 저장 변경이 바꾸지 않음)·`_holds`(도착 뒤 `IdleFSMState`가 흩어지지 않고 서는 자리). 층별 임시 선택·남은 순서는 `PlacementSelectionStore`가 모드 안에서만 기억하고 완전 종료하면 전부 지운다(저장한 방어 계획과 분리해 다시 열 때 이전 유닛이 잘못 선택되지 않게).
- **⚠️ 2026-11-27 개정(명세 v0.2, 2026.11.19) — 방 인원수는 '방 내부 + 이동 중 + 진화로 늘어날 인원'이고 한 모듈(`RoomPopulation`/`RoomPopulationMath`, `Placement/`)만 쓴다**: 타 방 이동(= 플레이어 이동 명령 `isManualMoveCommand`+`playerMoveTarget`, 이동 적용·우클릭 이동·작업 이동·자동 복귀 전부)을 **승인하는 즉시 출발 방에서 빼고** 목적 방의 '이동 중'에 더한다(실제 위치·충돌은 그대로, 같은 방 안 이동·경유는 인원이 늘지 않음, 건설에 막혀 기다리는 방어 이동도 `DefensePlacementSystem.TryGetWaitingRoom`으로 계속 포함). `Room.CurrentPopulation`(물리 소속)은 이 계산에 쓰지 않는다 — 방 라벨 '방 정원 (3/5)'(`RoomStatusText.Population`), 호버·클릭 상세 '방 내부 1 · 이동 중 2'(`PopulationDetail`, 라벨 클릭 방 패널·일반 화면 `InputManager.DrawRoomPopulationTooltip`·배치모드 방 패널 위 툴팁), 유닛 생산 정원(`BuildingManager`의 `RoomPopulationContext`), 진화 시작 검사, 일반 우클릭 이동(`InputManager.IssueMoveCommand`)·명령 취소(`CancelSelectedUnitsCommands`)·작업 명령(`BuildingManager.RoomAllowsWorkCommand`)이 전부 같은 값을 읽는다. 새 정원 검사를 만들면 `RoomPopulation.CanAdmit`을 쓸 것. '방어 배치 N/M'(저장 계획)은 배치모드 UI에서만 따로 보인다.
- **이동 적용**(`DefensePlacementSystem.ApplyMoves`): 유닛별 자격 검사(생존·아군·진화 연출 중 제외·현재 방과 저장 목적 방의 코어 권한(`BuildingManager.AreCoreFunctionsActive`)·몸체 지형·문 폭(`CanEntityEnterRoom`)·방 도달성(`CanFactionReachRoom`))로 이동 불가 유닛을 제외한 뒤 **남은 후보 전체를 `RoomPopulation.CanAdmit`으로 한꺼번에 정원 검사하고, 한 방이라도 모자라면 이번 새 명령 전체를 거절한다**("방 정원이 부족합니다.", 예상 이동 시간 순으로 일부만 고르지 않음 — 개정 전 `AcceptWithinRemaining` 부분 수용은 삭제). 줄기만 하는 방은 검사하지 않아 양쪽 5/5 맞교환은 통과한다. 통과하면 `Unit.SetMoveCommand` — 작업 해제·운반물 내려놓기는 `BuildingManager.NotifyWorkerCommandChanged`가 이미 처리한다(진행도·지불 보존). 정원이 생겨도 자동 재시도하지 않는다. 이동 중 전투는 기존 플레이어 이동 명령 FSM(우선순위 200 고착)을 그대로 쓴다.
- **자동 복귀는 단일 작업 종료 때만**(1-6 표2): `BuildingManager`의 건설·업그레이드·수리·철거·연구 대기열 소진 지점이 `OnWorkTaskEnded`를 부른다. 반복 자원 작업(생명 에너지·연구 시설 작업자)은 복귀하지 않는다. 직접 발행한 이동은 미배치로 돌려도 유지하고 자동 복귀만 해제한다. **새 단일 작업 종류를 만들면 `FinishSingleTaskWorkers`(BuildingManager)로 끝을 알릴 것.** 시체 정제 운반·코어 수복(`CoreSystem.CompleteCoreRestoration`)·분해 이동(재설치) 종료도 같은 훅(`OnWorkTaskEnded`)을 부른다(2026-11-12). 연속 건설 큐는 프로젝트에 개념이 없다. 정원의 "실제 유입" 검사는 이동 유입에 진화 연출 중 유닛의 추가 확보 인구(`EvolutionReservedExtra`)를 더해 계산한다(명세 1-5).
- **훅 위치**(바꾸면 같이 볼 것): 사망(`GameSession.RemoveDeadUnit/DespawnUnit` → `OnUnitDied`)·진화 완료(`UnitFunction.OnUpdate` → `OnUnitEvolved` — 결과 몸체·인구가 저장에 안 맞으면 그 유닛의 저장만 해제)·다른 플레이어 명령(`NotifyWorkerCommandChanged` → `OnPlayerCommandReplaced`, 자기 발행은 `_issuing`으로 거름)·도착/포기(`Unit.FinishMoveCommand/AbortMoveCommand`)·건설 청사진 충돌(0.5초 실시간 `Tick` → `ResolveBlockedMoves`). **발행된 이동의 최종 몸체가 건설 예약과 겹치면 취소하지 않는다**(1-4 표2): 같은 목적 방에서 원래 목표와 가까우며 몸 전체가 들어가고 갈 수 있는 빈 위치(다른 유닛의 저장·이동 목적지와 겹치지 않음, 가까운 순 12곳까지 A* 도달성 확인)로 이동을 바꾸고(저장 위치·방향은 그대로, 저장 위치가 같이 겹쳤으면 `FlagReassignNeeds`가 '재지정 필요' 표시), 그런 위치가 없으면 걷기 명령만 접고 제자리에서 기다리되(`IssuedMove.WaitingForSpace`, `_foldingCommand`로 `OnMoveAborted`가 기록을 안 지움) 목적 방 '이동 중' 인원에 계속 포함하며 자리가 나면 이어 간다. **코어 파괴는 이미 승인한 직접 이동·자동 복귀 모두 멈추지 않고 목적지까지 수행한다**(1-11, 개정 전의 "자동 복귀 중단" 삭제) — 새 배치 명령·새 자동 복귀만 코어 권한을 검사하고 수복만으로 새 이동을 시작하지 않는다. 진행 중인 자동 복귀를 미배치로 중단할 때는 현재 방 정원을 먼저 검사해 부족하면 기존 복귀를 유지한다(`Unplace`, 향후 복귀는 해제).
- **문 [열기]/[닫기]는 일시정지 중 예약이다**(1-11 표1): `DoorSystem.ReserveManualOpen` — 같은 문의 마지막 지시만 남기고 현재 상태와 같으면 예약 삭제, 시간이 재개되는 첫 프레임에 적용하며 닫기가 막히면 사유를 `NoticeCenter`로 한 번 알린다(`BuildingControlPanel.DrawDoorControls`가 `isPaused`면 예약 경로). 닫기가 막히는 조건은 문 전체 폭 앞 2줄·뒤 2줄에 어느 진영이든 유닛 **몸체가 걸칠 때**(`unitGrid`가 풋프린트 전 칸을 등록해 충족)와 **문 확장 작업이 진행 중일 때**(`DoorControlBlock.UnderWork`, `BuildingManager.IsDoorUnderWork` — 문 수리·체력 강화 작업은 개념이 아직 없다)다. 기존 던전 문은 플레이어가 제어하지 않는다는 확정(코어·점령 절)은 그대로다.
- **성능 규칙(2026-11-11 리팩토링)**: `RoomPopulation`의 방별 집계와 `DefensePlacementSystem`의 '방어 배치' 집계(`PlannedPopulation`)는 프레임당 한 번만 계산해 캐시하고(이동 명령을 새로 발행·취소한 직후엔 `RoomPopulation.Invalidate()`), 월드 오버레이는 OnGUI의 Repaint 이벤트에서만 그리며(`PlacementWorldView.BeginFrame`이 타일→화면 좌표를 두 점 투영의 아핀 매핑으로 한 번 구한다), 방 라벨·문구 문자열은 값이 바뀔 때만 다시 만든다. 새 오버레이·집계를 추가해도 같은 방식을 따를 것. 파일은 `Placement/`(모델·순수 판정·시스템·`PlacementUnitStatus`·`RoomPopulation`)와 `UI/`(`PlacementModeUI`·`PlacementWorldView`)로 나뉜다. **2026-11-27 개정 반영은 컴파일·순수 계산 하니스(`RoomPopulationTests` 13건)까지만 확인했고 Unity 플레이·배치 테스트는 미확인이다**(구현현황 `배치모드_구현현황_2026-11-27.txt`).
- **UI는 기존 규칙을 따른다**(`UI/PlacementModeUI.cs`): OnGUI + `GUIMenuStyleUtil.DrawFlatButton/DrawPanelBox`·`GUIMouseUtil`(`IsPointerOverAnyPanel`에 `PlacementModeUI.Active.IsMouseOverUI()` 포함)·`BottomLeftPanelStack`(미배치 카드 스트립)·`GameInputScheme` 입력·**새 프리팹 없음**(에디터 없이 GUID를 발급할 수 없다). 월드 표시(저장 위치 표현·홀로그램·예상 시야/공격 범위·회전 화살표·재지정 표시)도 월드→화면 좌표로 타일 사각형을 직접 칠한다. '오른쪽 미니맵 위' 요소들(범위 ON/OFF·배치 순서 칸·공통 버튼)은 우하단 열에 쌓는다 — 2026-12-03에 던전 미니맵(`MinimapPresenter`)이 생겨 `MinimapPresenter.ReservedHeight`만큼 위로 올렸다. 실제 UI 시안은 별도 UI 작업이 확정한다(명세 4장). 모드는 하단 바의 "배치" 버튼이 토글한다(`InputManager.TogglePlacementMode`).
- **범위 표시는 표시 전용이다**(1-10장): `DefensePlacementMath.ExpectedVisionTiles`(실제 `UpdateFOV`와 같은 대칭 쉐도우캐스트 + 120도 콘, 벽 종류와 닫힌 문만 불투명)·`ExpectedAttackTiles`(체비셰프 + 공격선). 실제 시야·인지·개인 지도를 건드리지 않는다. 상태는 `PlayerPrefs`(try/catch, 최초 ON). **표시 형태(2026-11-12)**: 시야·인지 범위는 칸 사각형이 아니라 실제 유닛 선택 때와 같은 부채꼴 윤곽선으로 그리되(`PlacementWorldView.DrawVisionOutline` — `UnitVisual`의 색·굵기, 원점은 비주얼 기준점 = 발밑) **선은 벽 종류·닫힌 문에서 잘려야 한다**(`DefensePlacementMath.RayClipDistance`) — 이 차단은 1-10장 규정이라 빠뜨리면 문서와 어긋난다(처음 윤곽선으로 바꿀 때 한 번 빠뜨려 고쳤다). 인지 범위 부채꼴은 문서에 없는 추가 표시다. 배치 대상으로 고른 유닛은 실제 맵 위에서 강조한다(`DrawSelectedUnits` — 다음 유닛 초록 펄스·나머지 순서 번호). 방 위 패널은 줌 배율(`WorldUiScale`)로 크기가 바뀐다. 배치모드 중에는 `UnitGenerate.RefreshSelectionVisual`이 일반 선택 유닛의 명령 경로선·목적지·호버 마커를 그리지 않는다(명세 1-1). 저장 위치의 유닛에서 시작한 드래그를 하단 미배치 영역(`PlacementModeUI.UnplaceZoneRect`)에서 놓으면 그 유닛만 미배치로 돌아가고(명세 1-2), 다른 곳에서 놓으면 박스 선택이다(`PlacementMode.DragStartUnit`).
  **자동 방어 복귀는 전투·경계에 밀린다**(2026-11-12, 명세 1-6 표1): 자동 복귀도 수동 이동 명령(`SetMoveCommand`)이지만 `Unit.isDefenseAutoReturn` 표식으로 구분돼 `UnitFSM`의 강제 고착(`Unit.HasForcedPlayerMove`)과 Idle·전투 후 경계 억제 판정에서 빠진다. 새 FSM 상태 `DefenseReturnFSMState`(Combat·Tactical 아래, Idle 위)가 복귀를 이어 가므로 복귀 중 적을 인지하면 전투에 참여하고, 끝나면 전투 후 경계(`postCombatAlertSeconds`=10초)를 마친 뒤 자동으로 재개된다(별도 타이머 없음, 유입 인구 예약 유지). **방 이탈 제한 우회는 `Unit.MayLeaveRoomNow`로 읽을 것** — 수동 플래그만 보면 전투·경계 중에도 방을 나간다(`RoomConfinedMovement`·`AIMovementHelper.LeavesConfinedRoom`·`Unit.ForceMove`). 직접 [이동 적용]은 표식이 없어 예전처럼 "지정 위치 이동 우선"이다. 새로 "수동 이동 명령이 걸려 있다"를 판정하는 코드를 만들 때 전투·경계가 끼어들어야 하는 곳이면 `isManualMoveCommand`가 아니라 `HasForcedPlayerMove`를 쓴다. kill-switch `AIBehaviorConfig.defenseReturnYieldsToCombatEnabled`. 실행·플레이 미확인.
- **R키 회전(2026-11-13, 사용자 요청)**: 놓는 중에는 다음 배치의 방향(`PendingFacing`), 놓은 유닛을 골랐으면 그 유닛들의 방향을 시계 방향 45도 돌린다(`PlacementMode.UpdateRotateKey`, 방향 이름은 `DefensePlacementMath.DirName`). 커서 아래에 방향과 키 안내가 뜬다. R 입력은 `GameInputScheme.RotatePressedThisFrame` 한 곳이고 시설 이동·건설 미리보기의 R(`BuildPlacementController`)도 같은 값을 쓴다 — 안내 상자는 `GUIMenuStyleUtil.DrawCaptionBox`.
- **현재 보는 층은 `CameraController.CurrentFloor`다** — `InputManager.Update`의 `currentFloor = 1` 고정값은 기존 선택·명령 입력의 것이고 이 모드는 쓰지 않는다.
- 검증: `dotnet build` 오류 0·경고 71, `DefensePlacementTests` 32건(문서 표의 순서·정원·유입·ETA 수용·범위·층별 선택·사유 문구), Unity 배치 테스트 전체 1177 통과/30 실패(기준선, 회귀 0). 헤드리스 플레이(서비스 직접 호출)로 진입/종료 일시정지 유지·저장 → 이동 적용 → 도착 → 대기 자리 유지·DI 등록을 확인했다. **OnGUI 레이아웃·마우스 입력 경로·홀로그램·카드/순서 칸 드래그·회전 화살표 위치는 Unity 플레이로 눈 검증을 하지 못했다**(체크리스트는 구현현황 문서). 저장/불러오기는 프로젝트에 유닛 상태 저장이 없어 연결하지 않았다.

## 건설 — 시설 시공 (건설 설계명세서 v0.2, 2026-11-12)

`Assets/문서/공식문서/건설11.12/`(설계명세서 = 구현 대상, 핵심정리 = 참고)의 구현이다. 구현현황·장별 태그·자리표시자·다음 우선순위는 `Assets/문서/구현현황/구현중/건설_구현현황_2026-11-12.txt` — 다시 손댈 때 그 문서부터 확인한다. **1→3단계 순차 구현이 사용자 확정**이고(1단계 규칙 정정 / 2단계 홀로그램 계획·연속 건설·작업자 목록·작업 현황 UI / 3단계 정면 출현 구역·문 양 끝 확장·내부 작업자 입출) 현재는 **1·2·3단계 구현 완료**(2026-11-13에 내부 작업 입장·퇴장과 문 확장 개구부까지 연결 — 전투 시설 정지(전투 건물 없음)·세이브(세이브 매니저 없음)·문 수리/체력 강화 작업(규칙·수치 없음)은 제외)다. 다른 문서 폴더 이름이 바뀌었다(리더명령10.28·배치모드11.11·파티구성11.11·코어, 점령11.22·후퇴도주10.13) — 위 절들의 옛 폴더 경로는 이 이름으로 읽을 것.

- **손상 효율**: 시설은 HP가 줄어도 멈추지 않고 e = 0.5 + 0.5×HP비율(`ConstructionRules.DamageCoefficient`)로 가동한다 — 생명 에너지(속도·회당 산출), 정제(속도·보상), 연구·유닛 생산(속도)에 적용하고 외부 건설·수리 속도엔 쓰지 않는다. 시설이 멈추는 건 **실제 수리·강화·철거·분해가 진행되는 동안**(`BuildingData.FieldWorkActive`)과 담당 코어 파괴뿐이다. 등록만 됐거나 접근 중이거나 차액 승인 대기·작업자 전원 이탈이면 가동한다.
- **작업자 피격·전투**: 배정·진행·지불·목적지를 보존하고 전투에 참여한 뒤 전투 후 경계(10초)를 마치면 `BuildingManager.TickWorkerResume`이 작업 자리로 돌려보낸다. 작업 이동은 기존 자동 방어 복귀 장치(`isDefenseAutoReturn` + `DefenseReturnFSMState`)를 재사용한 "전투·경계에 밀리는 자동 이동"이다. **같은 작업을 같은 유닛에게 재지시하면 "작업 우선"** — `Unit.workPriorityActive` + 정지(`isHalted`)로 그 일이 끝날 때까지 자동 공격·추격·회피를 멈춘다(`ReleaseWorkPriority`가 풀 때만 해제).
- **건설 HP**: 착공 시 시공체는 건설 단계 최대 HP(자리표시자 10%), 신규 건설 완료는 완성 시설 최대 HP로 **전부 회복**(강화·문 확장은 HP 비율 승계 — `ConstructionRules.HpAfterMaxChange`). 피해와 완료가 같은 틱이면 피해를 먼저 판정한다.
- **시설 이동**: 분해·운반·재설치 모두 무상, 분해 도중 시설 피격은 취소가 아니라 작업·지불 보존, 운반 중 직접 피격은 분해물(또는 시체)을 내려놓고 전투·경계 뒤 자동 회수, 저장·정제 시설은 비우지 않고 옮긴다. 90도 회전(R)·재설치 단계 시공체 HP·목적지 변경·미완성 건설 이동도 구현돼 있다.
- **새 "정체 카운터"·"작업 상태"를 만들 때**: 시설 가동 여부는 `FieldWorkActive`(이번 틱 실제 작업) 하나로 정하고, 새 현장 작업 종류가 생기면 `TickBuildingFieldTask`의 케이스에서 그 값을 갱신할 것. 새 작업 이동은 `IssueInternalEconomyMove`(전투에 밀리는 자동 이동)를 쓰고 직접 `SetMoveCommand`로 고착 이동을 만들지 말 것 — 고착 이동은 전투 참여를 막는다.
- **2~3단계 구조(2026-11-12 후속)**: `BuildingManager`는 partial(`.WorkPlan.cs` 작업자 목록·연속 건설 큐·계획 위치 변경·작업 현황·시체 반출, `.Facility.cs` 정면 출현 구역). 연속 건설은 `Unit.workQueue`(현재 건설 `assignedWorkBuilding` 뒤의 순서)와 `BeginContinuousSession/EndContinuousSession`(`BuildPlacementController`가 미리보기에 맞춰 호출)·`ToggleWorkerFromList`·`AdvanceWorkQueue`로 돌고 직접 명령은 `NotifyWorkerCommandChanged`가 큐를 지운다. **단 2026-11-18 사용자 요청으로 시설 건설 예약이 성공하면 미리보기 모드가 바로 끝나므로(`TryOrderBuilding`의 `ExitMode()`) 미리보기에서 계획을 연달아 놓는 연속 지정은 지금 닿지 않는다**(함정·문 재설치는 원래 성공 시 해제, 실패하면 모드 유지 — 명세 2-1-표1과 어긋나는 사용자 결정이니 되돌리려면 그 한 줄만 뺀다). **건설·수리·강화를 끝낸 작업자는 항상 배정이 풀린다**(건설 작업자 ≠ 내부 작업자 — 예전엔 생명 에너지·연구 시설 작업자로 남았다). 시설 이동은 목적지·방향 지정(우클릭, R 회전)→분해→운반→**재설치 몸체**(`PlaceReinstallBody` — 건설 단계 HP로 서서 피해를 받고 `CompleteReinstall`이 남은 비율을 환산)이고, `CheckInstallAt(…, ignore, rotation)`은 이동 중 시설 자신의 점유를 무시한다. 생산시설은 몸체+정면 구역(`GetFrontZone`, 깊이 2 자리표시자)을 함께 검사·표시하고 `SpawnArbitrator`가 구역 안에서만 출현 위치를 찾으며(`UseFrontZone`, 구역이 안 되는 옛 배치는 시설 둘레로 폴백) 출현 직후 구역 밖으로 걷는다. UI는 `BuildingControlPanel`의 작업자 목록과 하단 바 [작업 현황](`WorkStatusPanel`, 런타임 부착·새 프리팹 없음). `FacilityRules.cs`(`InternalWorkRules`·`DoorExpansionSession`·`FloorCorpseOrder`·`CombatFacilityStopRules`)는 순수 규칙·테스트이고 `CombatFacilityStopRules`만 전투 건물이 없어 연결되지 않았다. `BuildingManager`는 이제 `.Internal.cs`(내부 작업)·`.DoorExpansion.cs`(문 확장)·`.ProgressBar.cs`(진행 바) partial도 있다.
- **내부 작업(2026-11-13, `BuildingManager.Internal.cs`)**: 생명 에너지·연구 시설에 배정된 내부 역할 작업자(`Unit.assignedWorkIsInternal`)는 둘레에 도착하면 시설 안으로 들어가 유닛 격자(`unitGrid`)·비주얼·선택·외부 행동과 시야에서 빠진다(`Unit.insideFacility`; `GameSession` 루프가 `OnUpdate`만 돌려 중독 같은 지속 효과는 진행하고, 시야·투사체·광역 판정이 `unitGrid`로 대상을 찾으므로 자연히 타깃에서 제외된다). **외부 현장 작업자(`CollectAssignedWorkers`)와 내부 작업자(`CollectInternalWorkers`)는 역할이 다르다 — 새 코드가 `assignedWorkBuilding`을 읽을 땐 어느 역할인지 확인할 것**(`CountAssignedWorkers`는 시설의 현재 모드 기준). 퇴장 원인은 코어 파괴(배정 유지)·전투 대응('대응' 설정 + 같은 방 적대 유닛 또는 시설 피격 2초, 작업 우선 중엔 안 나옴)·분해/철거 착수(분해는 배정 유지, 철거는 해제 — 안에 살아 있는 인원이 다 나오기 전엔 착수하지 않음)·배정 해제/직접 명령이고, 수리·강화는 안에 있던 인원을 내보내지 않고 새 입장만 막는다. 퇴장 공간이 없으면 순간이동 없이 퇴장 대기하며 출구를 막은 대기 아군이 비켜 준다(작업·전투 중이면 강제로 취소하지 않는다). 내부 사망 시체는 인접 빈 칸으로 배출하고 없으면 `PendingInsideCorpses`에 대기하며, 시설이 파괴되면 안의 생존 유닛은 시설 영역으로 나오고 시체는 소멸한다. 정원·면적·비켜주기 시간은 자리표시자(구현현황 문서 참고).
- **문 확장(2-9)**: `CreateMap.TryGetGateExpansionWalls`/`ApplyGateExpansionTiles`(벽→바닥, `Gate.width`+2 — 문 중심은 폭에서 다시 계산되므로 고정) → `GameSession.OnGateTilesOpened`(타일맵·벽 모양·안개·지식 캐시) → `DoorSystem.ApplyGateExpansion`(두 방 쪽 문을 새 폭으로 재건, 확장한 쪽만 최대 HP ×1.5). 작업은 `BuildingManager.DoorExpansion.cs`의 `DoorExpansionTask`(`Unit.assignedDoorExpansion` — 건설 배정과 별개)이며 첫 실제 작업에서 비용 100(자리표시자)을 한 번 차감하고 문이 열린다. **문 수리·체력 업그레이드 작업은 없다**(명세에 작업 규칙·수치가 없다 — 문 종류 문서 소관).
- **그 밖(2026-11-13)**: 시설 하단 진행 바(`FacilityProgressBar`), 겹친 시체 선택 순서(`FloorCorpseOrder`/`PickFloorCorpseAt` — 같이 겹침 목록의 시체를 회수해도 필드에서 안 지워지던 결함을 고쳤다), 출현 구역 방어 위치 저장 금지(`PlacementBlock.FrontZone`), 코어 파괴 중 새 생산 예약·연구 선택 허용(`BuildingData.CanTakeReservations`).
- **구조(2026-11-13 정리)**: 작업 역할 판정은 `BuildingData.IsInternalWorkMode`/`IsWorkerInCurrentRole`, 유닛 상태 판정은 `Unit.IsStunnedOrEvolving`/`IsHaulingCorpseOrPackage`/`IsInCombatOrAlertState`, 작업 복귀는 `ShouldReturnToWorkSpot`, 설치 검사에서 빼 줄 시설은 `ignore` 인자(숨은 필드 금지), 시설별 월드 표시는 `PerBuildingViews<T>`다. **유닛·시설을 키로 하는 딕셔너리를 `BuildingManager`에 두지 말고 소유 객체(`Unit`/`BuildingData`) 필드로 둘 것** — 정리 경로가 빠져 쌓이던 3건을 옮겼다.
- **작업 중 대기 배회·회전·취소 입력(2026-11-13 후속)**: ① 작업 배정이 있는 유닛(`Unit.IsOnWorkDuty`)은 `IdleFSMState`가 움직이지 않는다 — 새 작업 종류가 유닛에 배정 필드를 두면 이 프로퍼티에 넣을 것(안 넣으면 배회로 작업 자리를 벗어나 멈췄다 재개되기를 반복한다). ② 회전은 별도 작업이 아니라 목적지가 현재 위치인 이동이다(`RelocationSession.IsRotationOnly`) — 이름·문구는 `DescribeTaskName`이 "회전"/"이동"으로 나누고, 방향은 시설 둘레 방향 버튼(`BuildPlacementController.EnterRotateMode`)으로 고른다. 방향이 의미 없는 시설(`ConstructionRules.RotationMatters` 거짓)은 회전하지 못한다. ③ **새 배치·선택 모드는 취소 경로 세 가지를 반드시 갖출 것**: ESC(`InputManager.Update`의 조기 반환 분기가 `HandleGameSpeedShortcuts`를 부르는지 확인 — 건설·오브젝트 미리보기는 이 분기를 타서 ESC가 닿지 않던 사고가 있었다), 다른 모드 진입 시 `ClearModeState`, 시설 정보창을 닫거나 대상이 바뀔 때 `CancelModesFor`. ④ 작업자 목록의 "다른 작업 중"(`WorkerCandidate.BusyElsewhere`)은 `DescribeCurrentWork` 한 곳이 정한다.
- **IMGUI 라벨 hover 색(2026-11-13)**: 라벨 스타일을 `new GUIStyle(GUI.skin.label)`로 만들고 평상시 글자색만 정하면 마우스를 올릴 때 스킨의 hover 색이 보여 글자가 미세하게 변한다 — 새 라벨 스타일은 평상시 글자색을 정한 직후 `GUIMenuStyleUtil.LockStateColors(style)`를 부를 것(글자색을 프레임마다 바꾸는 스타일은 바꿀 때마다, 예 `NoticeCenter`). 새 라벨은 `GUIMenuStyleUtil`의 공용 스타일을 쓰면 이미 적용돼 있다.
- **OnGUI 글자 넘침 규칙(2026-11-13)**: 버튼은 `GUIMenuStyleUtil.DrawFlatButton`(폭에 맞춰 줄이고 …로 자르는 Clip)·`DrawFlatButtonLayout`(글자 길이로 폭을 요청하지 않음 — 새로 만들 때 `GUILayoutUtility.GetRect(GUIContent, style)`로 글자 폭을 최소 폭으로 요청하지 말 것, 스크롤 영역이 가로로 늘어난다), 고정 칸 한 줄 글자는 `DrawClippedLabel`(색은 `richColor` 인자 — 태그를 먼저 붙이고 자르면 깨진다), 목록 한 줄은 `DrawListRow`를 쓴다. 패널 높이를 내용에 맞출 땐 `MeasureContent`로 Repaint에서 잰 값을 다음 프레임에 쓴다(`BuildingControlPanel`·`WorkStatusPanel`이 예). 글자 폭 측정(`Ellipsize`)은 Repaint에서만 하고 컨트롤 호출 순서는 이벤트와 무관하게 같게 유지할 것(Layout/Repaint 사이에 달라지면 IMGUI 예외).
- 검증: 컴파일(오류 0·경고 71), Unity 배치 테스트 전체 1237 통과/31 실패(기준선 30 + 이전 세션의 `LeaderOrderTests.RallySearchGroup_MemberStillWalkingToTheRallyPoint_IsNotPulledAlong` 1건 — 같은 31건이라 새 실패 없음, 신규 `ConstructionRulesTests` 16건·`FacilityRulesTests` 11건·`FacilityRulesTests2` 5건 포함). 헤드리스 스모크는 연속 건설·수리·회전 이동·정면 구역 출현(11-12), 내부 작업 입장·코어 파괴 퇴장 후 재입장·전투 대응/무시·시설 피격·목록 해제·내부 사망 배출/배출 대기, 문 확장 완료(한 명이 양 끝 작업·비용 한 번 차감·폭 2→4·새 문 두 줄 재건)까지 통과했다. **시스템 메모리 부족으로 스모크가 중단돼 미실행**: 퇴장 막힘 비켜주기·시설 파괴 시 내부 유닛 배출·겹친 시체 회수 흐름·진행 바·전투 뒤 작업 복귀(구현현황 문서 '검증' 참고). **사람 눈 플레이(OnGUI 레이아웃·진행 바·입장 연출)는 미확인.**


## 지도 — 공용 지도 / 미니맵 / 인류 화면 (지도 설계명세서 v0.1, 2026-12-03)

`Assets/문서/공식문서/지도12.02/`(설계명세서 v0.1 = 구현 대상, 핵심본·순서도 = 참고)의 구현이다. 구현현황·장별 태그·자리표시자·플레이 확인 체크리스트·다음 우선순위는 `Assets/문서/구현현황/구현중/지도_구현현황_2026-12-02.txt` — 다시 손댈 때 그 문서부터 확인한다. **사용자 확정(2026-12-03)**: ① 0층 퇴장 = 0층 도착 뒤 숨은 대기 청크(x<12)로 **걸어 들어가면** 퇴장 ② 몬스터는 문서대로 플레이어 공통 지형(스위치 포함) ③ 인류 화면은 지도 전용 최소 화면 ④ 승인 뒤 끝까지 한 번에.

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- **사실 모델 `Assets/Script/MapKnowledge/`**: `MapFacts`(레코드 — 타일 지형·안전, 대상, 문 발견·개방·통과, 계단, 방 소속, 거점) · `MapFactMath.IsPreferred`(**실제 관측 시각이 늦은 쪽, 같으면 직접 경험 > 직접 목격 > 간접**, 수신·퇴장·정산 시각은 무시) · `MapFactStore`(항목별 독립 병합·멱등, 부재 확인은 (대상, 위치) 비석으로 남겨 옛 존재 보고가 되살리지 못하게 함, 다른 위치의 부재는 알려진 위치를 지우지 않음). 개인 지도(`PersonalMapKnowledge.Facts`)·접수된 보고·공용 지도·출정 스냅샷이 모두 이 저장소다.
- **개인 지도는 병행 기록**이다 — 길찾기·경계·위험도 같은 기존 판단용 필드는 그대로 두고 관측 시각·출처만 `Facts`에 같이 남긴다. ⚠️ `RevealTile`의 반환값은 이제 "이 유닛이 처음 **직접 본** 타일"(탐색 집계: `ObserveRoomTileRevealed`·`Party.OnTileRevealedInRoom`·`Quota.CountTile`의 근거)이고, 공용 기록·전달로 알게 된 지형은 `LearnTile`(알지만 본 것은 아님)이다. **프론티어도 직접 본 타일 기준**(`UpdateFrontierAfterSeen`)이다 — 안 그러면 출정 스냅샷 타일 때문에 `Party.IsRoomActivityComplete`의 프론티어 근사가 실제로 보지 않고 방 탐색 완료로 판정한다(지도 명세 10장 "실제로 본 타일만 집계").
- **전파 호출부는 원래 관측 시각을 유지한다**: `RegisterObject(obj, InfoType.Indirect, MapObservation.OriginalTimeOf(sender, id))` 패턴(`PropagationSystem` 8곳·`TrapPartySystem`·`TacticalFSMState`)과 `MergeSharedFrom`의 `Facts.MergeFrom(other.Facts, Indirect)`. 새 전파 경로를 만들면 같은 패턴을 쓸 것(수신 시각으로 덮어쓰지 말 것). 위험 수치·개인 의심·소리 방향은 사실로 올라오지 않는다.
- **관측 기록 호출부는 `MapObservation`**(`UnitFunction.CastRay`의 `ProcessTile`이 가시 타일마다 `NoteTileSeen` — 방 소속·거점 표본(2초 스로틀)·시설 목격(인지 판정 없이 "보이면 안다", 내부 판단)·이미 아는 대상의 재확인/부재 확인, `UnitFunction.Move`의 문 통과, `DoorSystem`의 문 개방, `NavigationFSMState.CrossStairs`의 계단 연결). 건물이 막은 칸은 길찾기엔 벽이지만 보고엔 바닥(`structureOnly`).
- **접수 경계 = 0층 바깥 퇴장**: `RetreatExit.Complete`는 0층 **도착** 마무리(파티 제외·침공 초기화·반출)이고 `OutsideExitSystem.OnArrivedFloor0`이 퇴장 대기로 만든다. 0층 도착 인류는 `OutsideExitFSMState`(`UnitFSM.SelectState` 강제 배정, `RetreatFSMState`와 같은 패턴)로 숨은 청크(`HumanWaveManager.OutsideWaitChunkSize`)로 걸어가 `CompleteOutside`가 `DeliverRecords`(수치 사건) + 지도 보고 `Accept`를 한다(걷기 상한 60초 자리표시자, kill-switch `outsideExitWalkEnabled` — 끄면 도착 즉시 퇴장). `HumanKnowledgeBase.OnWaveEnd`는 퇴장 대기 중인 대원(`OutsideExitSystem.IsExitPending`)의 사건을 지우지 않고 전달 장부를 `LateReportRetentionWaves`(3)웨이브 보존한다(마감 뒤 늦은 보고의 차액 계산).
- **정산·출정 지급**: `MapSettlementSystem`(VContainer 싱글턴, `GameSession.MapSettlement`) — `Accept`(같은 (대원, 퇴장 이벤트)는 1건) → 보관 → **그 웨이브 소속 전원이 결정(퇴장 또는 사망)되면, 아니면 다음 정규·특수(비점령) 파티 출정 직전에** `SettleThrough`로 공용 지도(`HumanSharedMap`) 갱신, 마감 뒤 늦은 보고는 원래 관측 시각으로 즉시 병합(이미 출발한 파티엔 소급 안 함), 접수 0건이면 지도 유지. `MapSortieSystem.DepartParty`가 `HumanWaveManager.OnDungeonEntranceArrivedAtStairs`(입구 연출 없는 즉시 스폰 폴백도)에서 불려 불변 스냅샷을 구성원 개인 지도에 지급한다 — **개인 지도 구조에는 지형·안전·함정·회수물만, 코어·몬스터·시설·시체·문·계단·방 소속은 사실 기록으로만**(처음 인지 때 발동하는 코어 보고·함정 대응 조율을 건너뛰지 않게, 위험도·흥미도 수치는 넘기지 않음). 웨이브 번호는 `HumanWaveManager.WaveNumber`(입구 시퀀스가 `StartWave`보다 먼저 끝나면 +1).
- **수치 병합**: `HumanKnowledgeBase.ReflectDelivered`가 이제 감소분도 반영한다(사례 04 반대 순서 −0.6, 최종 2.4). 위험도 감소 하한(`MinDangerFloor` 일반 3·보스 10)은 감소 *이벤트* 규칙이라 늦은 보고의 차액 보정(`isCorrection`)에는 적용하지 않는다.
- **공용 지도 표기 규칙은 `HumanSharedMap`/`HumanMapRender`에서 강제**한다 — 보고된 타일만, 시체·전멸 흔적·인류 측 구조물·사라진 대상은 그리지 않음(시체는 `HasRecoverableCorpse`로 회수 판단에만), 문은 통과했거나 문 너머 타일이 보고돼야 연결 확인(아니면 짧은 선 + 물음표), 거점 깃발은 방마다 마지막 보고. 화면 코드가 실제 던전 상태를 직접 읽지 않게 할 것(방 번호 같은 정적 구조 조회만 예외).
- **미니맵(`MinimapPresenter`)·플레이어 지형(`PlayerKnownTerrain`)**: 방 단위 "알려짐(영구)"·"지금 보임(소유 방 + 아군이 있는 방과 그 인접 방, 닫힌 문 포함)", 0층은 항상. 유닛 점은 지금 보이는 방 안에서 은신 50 미만이거나 아군이 직접 인지한 적만(`MinimapMath.IsUnitShown`, 50은 초기 검증값). 클릭·드래그는 `CameraController.FocusOn`만 부르고 `BottomMenuBar.IsMouseOverUI`가 월드 클릭을 막는다. 우하단에 있어 배치모드 열은 `ReservedHeight`만큼 위로 올렸다.
- **인류 화면(`HumanScreenUI`)·공용 지도 창(`HumanMapWindow`)**: 연구 창 1행의 [인류 화면] 탭(좌측 층 패널 항목·독립 전체 화면은 2026-12-03 사용자 요청으로 없앴다 — `HumanScreenUI`는 이제 MonoBehaviour가 아니라 `ResearchWindow`가 들고 그리는 내용 클래스이고, 하위 탭 [지도]·[출정 정보]·[방해]는 각각 연구로 해금하며 잠긴 탭은 마쳐야 할 연구를 안내한다. 탭 해금 `IsHumanIntelUnlocked` = 기존 연구 `res_human_intel_basic`) → [지도]는 별도 연구 `res_human_map_view`(자리표시자 비용, 선행 = 정찰 해석)로 해금. 열람 중 시간은 흐른다. 보고자·수치·관측 시각·웨이브 목록은 표시하지 않고 지도 클릭을 인류 지시·도감으로 잇지 않는다. 아이콘은 코드로 그린 자리표시자(`MapIconTextures`). debug 메뉴 "지도 확인 → 인류 화면·지도 열람 즉시 해금"으로 연구를 건너뛴다.
- **몬스터 공통 지형(`Unit.KnownTerrain`)**: 플레이어 소속 몬스터는 `PlayerKnownTerrainView`(알려진 방의 실제 벽/바닥), 야생은 기존 `monsterMap`. 이상 동작이 의심되면 먼저 `playerSharedTerrainEnabled`를 끄고 확인한다.

### 알려진 한계 / 미확인
컴파일(오류 0·경고 71)·Unity 배치 테스트(`MapKnowledgeTests` 25건·`MapScreenTests` 22건, 전체 스위트 회귀 없음)·헤드리스 플레이 스모크까지만 확인했다. **미니맵·인류 화면·공용 지도 창의 실제 모습·조작감, 0층 대기 공간으로 걸어 나가는 모습, 몬스터 공통 지형의 이동 변화는 사람 눈으로 확인하지 못했다.** 미구현: 점령대 외출자 경로(코어·점령 §18 미구현 — 보고 경계만 `CompleteOutside`로 열어 둠), 보스 공략대 전멸의 별도 마감 시점, 소탕 후보·회수 판단 입력을 공용 지도 보고로 잇기(§10 — `RetreatBases`는 아직 실제 `BaseStage`를 읽음), 다른 파티 간 일반 사실 전파, 저장·불러오기(프로젝트에 세이브 없음), 함정 해제 상태(`Disarmed`) 기록 경로(지금은 오브젝트가 사라지면 부재로 기록).


## 인류의 회수물 소지 한도 · 시체 회수 · 비전투 시설 공격 (회의록 12.02, 2026-12-03)

`Assets/문서/공식문서/회의록 12.02.txt`(행동경로 01·03·05 문서 변경 요약 — 정식 명세가 아니라 회의 메모)의 구현이다. 구현현황·자리표시자·판단 근거·미확인 목록은 `Assets/문서/구현현황/구현중/회의록1202_구현현황_2026-12-03.txt` — 다시 손댈 때 그 문서부터 확인한다. **사용자 확정(2026-12-03)**: 시설 피해 = 문·코어와 같은 고정 초당 채널링 / 파괴된 시설은 회수물 1개를 남기고(풋프린트 2×2 이상이면 2개분) / 인류·몬스터 시체 모두 회수 가능, 시체 1구 = 일반 회수물 1개분 / 정제 순서는 영혼 파편 → 고유 번호(부패 제거).

### 규칙 (이걸 다시 손댈 때 먼저 볼 것)
- **소지 한도는 `Human.carriedUnits`(0~3)다.** 판정은 순수 `CarryMath`(일반 회수물 1·시체 1·2×2 이상 시설 회수물 2, `InteractableObject.CarryUnits`)이고 호출부는 `TacticalFSMState.PickUpObject`다. 들 수 없으면 줍지 않고 `LeaveRecoverableBehind`가 조사 완료 상태로 남기며 같은 파티 대원에게 위치·상태를 전파한다(`KnownInvestigatedObjects` + `RegisterObject(Indirect, 원래 관측 시각)`). 더 들 수 있는 대원은 `Unit.IsRecoverableLeftover`로 "조사는 끝났지만 아직 회수되지 않은 물품"을 조사 후보로 이어받는다 — `ComputeInvestigateTarget`의 `IsInvestigated` 제외 조건이 이제 이것으로 풀린다. 던전 밖으로 나가면(`RetreatExit.Complete`) 소지가 0이 된다. **전리품을 줍으면 곧바로 계단 이동을 시작하는 기존 스텁(`pendingStairTargetFloor`)은 그대로라 실제로는 한 번에 3개를 채우기 전에 퇴각하는 경우가 많다** — 문서(행동경로 05 정상 귀환)가 나오면 정할 것.
- **시체 회수**: 인류·몬스터 시체 모두 조사 후보다(예전엔 몬스터 시체·전멸 흔적이 모두 제외돼 있었다 — 전멸 흔적만 계속 제외). 몬스터 시체는 사망 원인 확인이 필요 없어 조사 단계 없이 바로 줍고(`InvestigatePerform`에서 `IsInvestigated`로 표시), 인류 시체는 기존대로 조사(사망 원인 확인) 뒤 줍는다. 시체를 줍으면 오브젝트가 필드에서 사라지고 임무 수량(`Quota.OnRecovered`)에는 세지 않는다. 시체가 파티 사망 기록(`DeathRecords`)에서 사라지는 것은 문제없이 처리되는지 플레이로 확인할 것(미확인).
- **비전투 시설 공격**(`TacticalBehaviorType.FacilityAttack`, 인류 전용, 탐색·회수·소탕 파티만 — `FacilityAttackMath.CanPartyTypeAttackFacilities`): 조사 정보를 확보한 시설 = 개인 지도 사실(`Facts`, 분류 Facility, `MapObservation.ObserveFacility` — 시야로 보면 안다, 같은 파티 대원에게 첫 목격을 전파)이다. 각 대원이 리더 승인 없이 개별 판단하고 소속은 유지한다. **새 대상은 이미 회수할 수 있는 물품(조사 후보)이 없을 때만 고른다** — "회수 가능 물품 먼저, 없으면 시설을 파괴한 뒤 회수". 공격 중에는 더 높은 점수의 시설을 보아도 현재 대상을 유지하고(`FacilityAttackMath.ChooseTarget`), `currentWait`(집결 명령 등)가 걸리거나 전투(Combat 진입 시 `OnEnter`가 대상을 비우고 전투 후 경계를 5초로 지정)가 끼면 중단된다. 중단된 뒤 대상이 비면 5초 경계가 끝난 다음 현재 임무를 다시 판단한다. 채널링 피해는 `UnitFunction.OnUpdate`에서 `FacilityAttackSystem.ApplyChannelDamage`가 주고(공격 행동이 0.6초 안에 돌았고 풋프린트 어느 칸에든 인접해 있을 때만), 부서지면 `GameSession.SpawnFacilityLoot`이 회수물을 남긴다. 시설 시스템에는 "공격 스킬" 개념이 없어 스킬은 쓰지 않는다(문서의 "시설에 유효한 공격 스킬 사용"은 미구현 — 아래 한계). kill-switch `AIBehaviorConfig.facilityAttackEnabled`(기본 켜짐). 정식 설치된 시설(`IsFormallyInstalled`)만 대상이고 더미·건설 중·이동 중 시설은 아니다.
- 시체 부패는 **완전히 제거**됐다 — 되살릴 때는 사용자에게 먼저 확인할 것(자원경제 v0.2 명세는 부패를 규정하지만 회의 결정이 우선).

### 알려진 한계 / 미검증
컴파일(오류 0·경고 71)과 순수 판정 단위 테스트(`CarryAndFacilityAttackTests`)까지만 확인했다. 시설 점수는 흥미도가 시설별로 없어 거리만 가르는 단순형(자리표시자), 피해량 20/초·유예 0.6초·5초 경계는 모두 자리표시자다. **실제 플레이(인류가 시설을 부수고 회수물을 3개까지 들고 나가는 흐름, 시체 회수 흐름, 소지 한도 초과 전파)는 확인하지 못했다.**


## 연구와 오브젝트 업그레이드 (연구 명세 v0.2, 2026-12-03)

`Assets/문서/공식문서/연구12.02/`(설계명세서 v0.2 = 구현 대상)의 구현이다. 구현현황·자리표시자 표·미완 목록은 `Assets/문서/구현현황/구현중/연구_구현현황_2026-12-03.txt` — 다시 손댈 때 그 문서부터 확인한다. 이 절은 자원경제 절의 "연구시설 대기열·선행 예약 허용" 서술을 대체한다. **사용자 확정(2026-12-03)**: 인류 진영 = 연구 구조 + 출정 정보·방해(야전도감 화면 없음), 건설 한도 시스템 신설, 층별 문명 자리표시자 + 샘플 연구, 새 연구 창(IMGUI).

### 구조 (이걸 다시 손댈 때 먼저 볼 것)
- 코드는 `Assets/Script/Research/`다. 연구 정의·예약 검사 결과 모델은 `ResearchModels.cs`, 전역 원장은 `GlobalResearchLedger.cs`, 시설 대기열은 `FacilityResearchQueue.cs`(예전 `ResearchAndEvolutionEngine.cs`에서 옮긴 뒤 `ResearchEngine.cs` 한 파일이던 것을 2026-12-03에 나눴다 — 개체 진화만 `ResearchAndEvolutionEngine.cs`에 남았다), 순수 규칙은 `ResearchRules`(공개·선행 AND/OR·배타·층·할인)·`ResearchStartArbiter`(특화 같은 순간 착수 중재)·`ResearchReservationService`(예약 옮기기), 효과는 `ResearchEffectBook`(완료 연구가 열어 둔 능력치·최대 체력·건설 한도·강화 해금·경제 배율·할인·인류 기능), 샘플 콘텐츠와 검증기는 `ResearchCatalog`(값은 전부 자리표시자 — 실제 연구명·수치는 후속 기획).
- **선행은 '완료' 기준이다**(명세 §2-1·§13-1). 예전 "선행이 예약·진행 중이면 후속 예약 허용" 규칙은 폐기됐다 — 되살리지 말 것. 예약 검사 순서는 공개 → 층 → 선행 완료 → 배타 → 중복 → 자원이고, 미정 값(비용·작업량 비어 있음)은 무료·즉시로 해석하지 않고 거부한다(`ResearchDefinition.IsDefined`). 구 `TryEnqueue` 시그니처는 래퍼로 남아 있다.
- **원장 틱**: `BuildingManager.UpdateProcess`가 일시정지가 아닌 프레임마다 `GlobalResearchLedger.BeginTick()` → 공개 갱신 → `ResearchStartArbiter.Resolve`를 부른다. 특화의 '가동 중' 판정(`IsRunning`)은 이 카운터라서 일시정지 중엔 호출하지 말 것(연구 중단으로 세지 않는다 — §7).
- **특화(서로 반대)**: 착수하면 반대의 미시작 예약을 자동 취소(선점 해제 + 알림, 플레이어가 재등록)하고, 반대가 착수 후 **가동 중**일 때만 임시 차단(내부 해석 — 중단하면 풀림), 완료하면 반대를 영구 차단하고 반대의 실제 지불액을 한 번 환급한다. 같은 순간 착수는 최초 예약 순번이 빠른 쪽(시설을 옮긴 예약은 순번 유지, 취소 후 재등록은 새 순번).
- **최대 체력 연구**는 `DetailStat`에 없어 `Unit.ApplyResearchMaxHp`(출처별 1회) → `pendingMaxHpBonus` → `GameSession.UpdateProcess`가 **사망 판정 직전**에 hp·maxHp를 같은 양 올린다. 피해가 hp를 0 아래로도 깎기 때문에 "연구 → 피해 → 사망" 순서가 성립한다(사례 6).
- **건설 한도**: `BuildLimitTable`(연구시설 층당 2, 나머지는 넉넉한 자리표시자) + `BuildBlock.CountLimit`(`CheckInstallAt`는 새 건설에서만 검사, 이동·회전(`ignore`)은 제외). 수량 증가 연구는 생산·운영 묶음에만 작동하고 연구시설은 제외. 건설 메뉴 라벨에 현재 층의 현재/최대가 붙는다. 방어 건물·함정 묶음은 소비처가 없어 값 저장만. 스위치 `ResearchSettings.BuildLimitEnabled`.
- **개별 강화 게이트**: `BuildingManager.GetUpgradeBlockReason`이 연구로 해금한 단계(`ResearchEffectBook.IsUpgradeUnlocked`)까지만 강화 명령을 허용한다 — 예전엔 누구나 강화할 수 있었다. 스위치 `ResearchSettings.UpgradeGateEnabled`.
- **경제 배율**은 `BuildingManager` 틱의 기존 인자(생명 에너지 산출 비율·정제 속도/산출·생산 속도/비용·연구 속도)에 주입되고, 연구 비용 할인은 자원별 합산 후 `CommitAll`의 올림 한 번이다(생산 대기열은 자원별 할인을 받지 못해 생명 에너지 할인율 하나만 쓴다).
- **연구 창**(`ResearchWindow`, IMGUI, `BottomMenuBar`가 부착, **진입은 두 곳이다(2026-12-03 사용자 요청)** — 하단 바 [연구] 버튼(도감처럼 좌측 하단 UI, 서브메뉴 없는 `ResearchWindow.Toggle()`, 연구시설이 없으면 안내만)과 연구시설 정보 패널의 [연구 열기](`ResearchWindow.ToggleFor(시설)` — 그 시설을 선택한 채로 열고 같은 시설이 이미 열려 있으면 닫는다). 건물 패널 진입은 한 번 뺐다가 사용자 요청으로 되살렸으니 다시 빼지 말 것. 겹침 방지: 창은 좌측 층 패널·우상단 자원 패널(`StatusInfoPanel.RightReservedWidth`)·상단 웨이브 게이지·하단 바(`BottomMenuBar.FloorPanelRightEdge/BottomBarReservedHeight`)를 비운 가운데 구역(`ComputePanelRect`)에 앉고, 배경은 불투명, `GUI.depth=-500`으로 다른 OnGUI 패널보다 위에 그리며 창 위 마우스 입력은 `Use()`로 끝낸다(`NoticeCenter`는 -600이라 창 위에도 보인다). 하단 바의 다른 메뉴를 열면 연구 창은 닫힌다. 정찰 연구를 마치면 1행에 [인류 화면] 탭이 생기고(연구시설이 없어도 인류 화면이 해금돼 있으면 [연구] 버튼이 그쪽으로 열린다), 카메라 줌 차단은 창 위에 마우스가 있을 때만이다(`CameraController`). 새 큰 창을 만들 땐 이 규칙(영역·depth·입력 차단)을 따를 것. 순수 `ResearchViewModel`(카드 상태)·`ResearchTreeLayout`(열 = 공개된 선행 깊이). 미공개 연구는 그리지 않고, 새 점은 실제 화면에 보인 항목만 창을 닫을 때 지운다. 점령 구역(인류 장치가 결합된 방) 시설의 상태는 `PlayerKnownTerrain`으로 안 보이면 숨기고 미시작 예약만 취소·이동할 수 있다.
- **인류 진영**: `IntelView`(기존 정찰 연구)·`MapView`·`FieldGuide`(플래그만)·`DispatchInfo`(`HumanScreenUI` [출정 정보] — 성문 앞 대원의 병종, 장비는 '미정')·`Disruption`(`HumanDisruptionSystem` — 웨이브당 한 종류, 수치는 자리표시자). **사용 창구는 `HumanWaveManager.TryUseDisruption` 하나이고 출정 전(대기 중이며 어느 파티도 성문을 떠나지 않음, `CanUseDisruption`)에만 열린다.** 도착 지연은 쓰는 순간 웨이브 타이머와 입구 대기(`DungeonEntranceSystem.Delay`)를 늘려 **웨이브 게이지가 뒤로 밀리는 것이 사용자가 고른 표현**이다(계단 이동 예약을 늦추는 예전 방식으로 되돌리지 말 것 — 게이지에 안 보이고 걷는 시간과 겹쳐 지연이 짧아진다). 체력 약화·정신력 교란은 `OnDungeonEntranceArrivedAtStairs`에서 적용한다.

### 알려진 한계 / 미확인
저장·불러오기, 스킬·특성 효과 적용, 문명 기록·타이틀 수집, 야전도감 화면, 인류 장비 데이터는 구현하지 않았다. **연구 창·인류 화면 확장의 OnGUI 모습과 조작, 최대 체력 연구의 실제 플레이 반영, 인류 방해의 실제 적용, 개별 강화 게이트로 기존 강화 흐름이 막히는 점은 Unity 플레이로 확인하지 못했다.**
