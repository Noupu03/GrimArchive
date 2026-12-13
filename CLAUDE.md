# GrimArchive_Prototype

Unity 2D 탑다운 던전 크롤러 프로토타입. VContainer(DI) + Haare 프레임워크 기반으로 점진적 리팩토링 중.

## 대화 언어

**항상 한국어로 대답한다.** 긴 기술 요약·최종 완료 보고도 예외 없다. 사용자가 영어로 말을 걸면 그 턴만 영어로 답하고 다음 턴부터 한국어로 돌아간다.

## 작업 방식

기획 문서를 구현할 때 애매하거나 모호한 부분이 나오면 임의로 판단하지 말고 **반드시 사용자에게 먼저 질문한다.** 특히:
- 문서가 수치/기준을 명시하지 않아 판단 근거를 새로 만들어야 하는 경우
- 문서 요구사항이 기존 코드의 동작 방식을 바꿔야 하는 경우
- 구현 범위가 "최소 스텁"과 "전체 리팩토링" 등으로 크게 갈리는 경우

## 문서 관례

- 기획 문서: `Assets/문서/공식문서/`. 구현현황: `Assets/문서/구현현황/구현중/`.
- **시스템을 손대기 전에 그 시스템의 구현현황 문서부터 읽는다**(맨 위 "다음 우선순위" 섹션). 구현·연결하면 그 문서를 갱신하고, 대규모 갱신이면 새 날짜 파일을 만들고 이전 파일은 `구현현황/지난거/`로 옮긴다.
- 아직 없는 문서에 위임된 부분은 가장 단순한 기본값으로 스텁 구현한다. 문서에 없는 수치는 전부 자리표시자다.
- 이 파일에는 **지켜야 할 규칙만** 짧게 적는다. 배경·원인 분석·검증 기록은 구현현황 문서에 쓴다. 2026-12-10 축약 전의 전문은 `Assets/문서/요약및 재정리/CLAUDE_상세기록_2026-12-10.md`.

## 검증

- 컴파일: `dotnet build Assembly-CSharp.csproj` — 기준선 오류 0·경고 71.
- `Assets/Tests`는 asmdef 없이 Assembly-CSharp에 컴파일돼 Unity Test Runner가 발견하지 못한다(`UnityTest`도 못 씀). 에디터가 닫혀 있을 때 `Unity -batchmode -nographics -projectPath <경로> -executeMethod BatchTestRunner.Run -testOut <결과파일> -quit [-fixtures A;B]`. 기존 실패가 30건 안팎 있으므로 변경 전 실패 목록과 비교한다.
- 최근 시스템 대부분은 Unity 플레이로 눈 확인을 못 했다 — 체크리스트는 각 구현현황 문서에 있다.

## Assets 폴더 구조

**에셋은 종류별, 스크립트는 기능별.**

| 폴더 | 내용 |
|---|---|
| `Art/Sprites/{Units/Human, Units/Monster, Death, Weapons, Objects, Tiles, UI, VFX}` | 스프라이트, 스프라이트 라이브러리 |
| `Art/Animations/`, `Art/Materials/`(VFX는 `VFX/`), `Art/Shaders/` | |
| `Prefabs/UI/`, `Prefabs/Units/`, `Prefabs/VFX/` | UI 패널 / 유닛(주소 `Units/{타입명}`) / VFX·투사체·횃불 |
| `Data/` | `units`·`skills`·`weight_events.json`, `map.json`, `WaveData`, `AI/`, `Encyclopedia/`, `MapThemes/` |
| `Resources/` | **`DOTweenSettings`만** |
| `Editor/{Tools, Disposable, Misc, Inspectors, Auto}` | 에디터 스크립트 |
| `Haare/`, `Plugins/`, `Packages/`, `TextMesh Pro/`, `AddressableAssetsData/` | 외부 — 정리 대상 아님 |

- 파일은 `.meta`와 같이 옮긴다. 에디터가 프로젝트를 열고 있을 때 밖에서 옮기지 않는다.
- 경로가 코드에 박힌 것: `Data/units.json`·`skills.json`, 씬 이름 `ssh`, 에디터 툴의 `"Assets/..."` 상수.
- 참조가 없어도 팀원이 만든 에셋(LJR·SampleScene 씬 등)은 지우지 않는다. `문서/`는 Assets 안에 둔다. 루트의 URP 에셋 2개는 옮기지 않는다. 저장소 루트에 빌드 결과물·임시 파일을 커밋하지 않는다.
- 프리팹 등은 YAML을 손으로 고치지 말고 메뉴 툴을 거친다.

## 에셋 로딩 = Addressables

**`Resources.Load`/`LoadAll`, `WaitForCompletion` 금지. 항상 Addressables 비동기.**

1. 종류별 폴더에 두고 `Default Local Group`에 주소 등록(에디터 툴이 만든 에셋은 `AddressablesEntryUtil.EnsureEntry`).
2. 주소는 `AssetKeys`에 상수로 추가.
3. `GameAssets`로 로드: `LoadAsync<T>`, 스프라이트는 반드시 `LoadSpriteAsync`, 라벨은 `LoadByLabelAsync<T>`. `Release`는 한 번 읽고 버릴 큰 에셋만.

- **에디터에서 되는 것이 빌드에서 안 될 수 있다.** `Assets/` 경로를 런타임에 `File`로 읽지 않는다(json 표는 `DataTableSource`). URP 셰이더는 `Shader.Find`로 찾지 않는다(빌드에서 빠져 null) — 조명용은 `SpriteLit.Material`. 코드로 스프라이트를 만들 때는 `AddComponent<SpriteRenderer>()` 대신 `AddSpriteRenderer()`(기본 머티리얼이 에디터와 빌드에서 다르다). `Assets/Tests` 파일은 전체를 `#if UNITY_INCLUDE_TESTS`로 감싼다(빠지면 빌드 실패).
- 이벤트 시점에 한 번 쓰는 것은 그 자리에서 await하고, await 뒤에 아직 유효한지 확인.
- 매 틱·스폰 순간에 읽는 것은 `GameSession.Initialize` 맨 앞 `UniTask.WhenAll`에서 미리 적재. 유닛 생성·스폰 흐름 자체는 async로 바꾸지 않는다(사용자 확정).

## 에디터 메뉴

| 메뉴 | 용도 | 파일 위치 |
|---|---|---|
| `Tools(new)/<그룹>/` | 계속 쓰는 생성·조회 도구 | `Assets/Editor/Tools/<그룹>/` |
| `Disposable/<그룹>/` | 일회용 도구 | `Assets/Editor/Disposable/<그룹>/` |
| `Tools/` | 그 외(DOTween 때문에 이 메뉴는 없앨 수 없음) | `Assets/Editor/Misc/` |

## 전역 규칙

- **좌클릭=선택·조회, 우클릭=모든 실행**(이동·공격·설치 확정). 유일한 예외는 배치모드 안의 좌클릭 배치.
- **플레이어 몬스터는 코어를 공격하지 않는다. 문·목책은 플레이어의 우클릭 명령으로만 공격한다.** 자동 오브젝트 공격은 인류 전용이다. 바꾸려면 먼저 사용자에게 확인.
- 일시정지는 `Time.timeScale = 0.0001f` + `GameSession.isPaused`. 새 틱 가드는 `Time.timeScale < 0.01f || isPaused`.
- 일시 능력치 효과는 `StatModifierLedger`, 정신력 변경은 `MentalSystem.ApplyChange/SetForced`, 자원 입출은 `ResourceAccount`를 거친다.
- 대부분의 시스템에 kill-switch가 `AIBehaviorConfig`에 있다. 이상 동작은 먼저 꺼서 확인한다. 설정 에셋이 없으면 코드의 `??` 폴백이 실제 값이므로 기본값을 바꿀 땐 둘 다 바꾼다.

---

# 시스템별 규칙

## 가중치 (이해도 / 위험도 / 흥미도)

문서: `가중치 관련/…연산공식_v0.7… (1).md`(구현 대상). 현황: `가중치_구현현황_2026-07-20.txt`, `가중치_수정예정_2026-07-20.txt`.

- 코드 `Script/Unit/Weight/`. 전역 기록 `HumanKnowledgeBase`(순수 C# 싱글턴), 개인 기록 `PersonalMapKnowledge`, 계산 `WeightMath`, 이벤트 표 `Data/weight_events.json`.
- 전역 반영은 생존자가 던전 밖으로 나갈 때 `DeliverRecords`(사건 단위 중복 제거). `OnWaveEnd`는 항상 호출.
- **판단용 랜덤 오차는 전부 꺼져 있다**(`WeightMath.JudgementErrorEnabled=false`). 다시 넣지 않는다.
- 특수 유닛은 이해도를 종별·개별 양쪽에, 위험도를 개별에만 쌓는다.
- 위험도 단계(`DangerStage` 5단계 vs 후퇴 6단계)와 정신력 단계는 두 벌씩 있다. 임의로 합치지 않는다.

## 시야 · 인지 · 전파 · 소리

문서: `시야인지반응/`(00~03, 07). 현황: `시야인지반응_구현현황_2026-08-05.txt`(01·02·07), `시야인지반응_03_구현현황_2026-07-27.txt`(03).

- 코드 `Script/Unit/Vision/`, `Script/Unit/Propagation/`.
- 인지 판정은 트리거 시점(최초 진입·재진입·피격 등)에만 굴려 `perceptionRecords`에 저장한다. 매 턴 재판정이 아니다. 공격자 정체는 인지에 성공해야 안다.
- 적 인지 시점의 개인 지식 기록은 `UnitFunction.RecordSpottedEnemyKnowledge`에 넣는다. "호출되는지"는 진입점 테스트로 확인.
- 소리는 발생 순간에 범위 스캔 + R3 통지로 끝난다(폴링으로 되돌리지 않음). 5초는 들은 사람 각자의 행동 시작 유예다.
- `PropagationDebugVisualizer`는 임시 코드.

## 스킬 / 공격

현황: `스킬시스템_구현현황_2026-08-23.txt`.

- **런타임 스킬의 진실의 원천은 프리팹**이다. `skills.json`만 고치면 반영 안 된다.
- 프리팹 재생성은 `Tools(new)/유닛/JSON -> 유닛 프리팹 생성`만. 재생성하면 보스 골렘 손이 사라지므로 `Disposable/유닛/` 도구 2종 재실행 + 손 스프라이트 재지정.
- `SkillOrigin`(판정 위치)과 `SkillAffinity`(대상 진영)는 별개 축이다. 합치지 않는다. 기본값이 `SelfArea`+`Enemy`라 아군 스킬은 Affinity를 꼭 지정.
- 대상 선정은 `ResolveTarget` → `CanExecuteAgainst` 순서(호출부 3곳 공통).
- `SkillAction` 인스턴스는 유닛 타입 전체가 공유한다 → 상태는 유닛에 두거나 유닛을 키로.
- 파이어볼은 투사체가 아니라 **지정 좌표에 지연 착탄**(사용자 확정).
- 시전 상태(`castTimer`)는 `OnThreatCreated` 통지보다 먼저 세팅.
- `Hitbox.CalculateOverlapRatio`의 분모는 두 히트박스 중 작은 쪽 면적(`HitboxOverlapTests`).

## 이동 · 길찾기

기록: `행동경로목표결정_검증_2026-09-25.txt`, `행동경로목표결정_구현현황_2026-10-02.txt`.

- A*는 유닛이 아는 지형(`IKnownTerrain`)을 읽는다: 인류=개인 지도, 야생=`monsterMap`, 플레이어 몬스터=공통 지형(`playerSharedTerrainEnabled`). 예외: **플레이어 클릭 이동**은 실제 지형 + 아군이 막으면 1.5초 대기 후 우회(`globalClickPathingEnabled`, `clickMoveBlockerWaitEnabled`).
- 길에 영향을 주는 새 정보는 통행 불가 메모(`unreachableRouteMemo`) 서명에 넣는다. 못 닿은 탐험 목표는 벽으로 위조하지 말고 막힘 기록(`MarkExploreBlocked`); 프론티어를 세는 코드는 이 필터를 쓴다.
- 점유 충돌(대기 vs 우회)은 비전투 이동에만. 진입점은 `MoveTowardsPos`의 `OccupancySystem.TryHold`와 `GameSession.ProcessUnitAction`. **새 정체 카운터는 `Unit.ResetNonCombatStuckCounters()`에 추가.**
- `MoveTowardsPos`의 true는 "이번 틱을 썼다"(대기 포함)이다. 이동 여부는 위치 변화로 판단.
- `IgnoreAllUnits`·`IgnoreClosedDoors`는 조회용 A* 인스턴스에만 켠다.
- 원거리는 위험 거리 안=후퇴 / 사거리 안=제자리 / 밖=접근(`RangedSpacingMath`), 시야를 잃는 후퇴는 안 한다. 왕복 버그는 `[진동진단]` 로그를 근거로 고치고 짐작으로 고치지 않는다.
- "플레이어 이동 중"을 판정할 때 전투·경계가 끼어들어야 하면 `isManualMoveCommand`가 아니라 `HasForcedPlayerMove`, 방 이탈 허용은 `MayLeaveRoomNow`.

## 인류 방 이탈 금지

- 인류는 리더 지시 이동·낙오자 합류·계단/입구·후퇴 외에는 지금 방을 나가지 못한다(`humanRoomConfinementEnabled`). 따라갈 리더가 없으면 제한 없음.
- 적용은 `UnitFunction.Move`, `AStarMovement.IsTileWalkable`, `DefenseSystem`(회피·점멸) 세 곳이 같은 결론이어야 한다. **`CanMove`에는 넣지 않는다**(자리 선택이 깨짐).
- 예외는 명령을 수행하는 리프가 `GrantRoomLeave()`로 그 틱만 연다. 경로 조회만 할 때는 `SuspendRoomConfinement()` / `ResumeRoomConfinement()`.
- 코어 보고 이동·전투 추격·소리 접근·경계·회피는 예외가 아니다(사용자 확정).

## 파티 이동: 집결 → 진형 → 문 파괴 → 입장

- 코드 `Script/Unit/Party/`. 흐름: 전원 집결 → `FormingUp` → `Breaching` → `Entering`.
- 사용자 확정:
  - 이동 중 문 파괴는 리더 지시로만(개인 `DoorAttack`과 별개), 자리가 있는 만큼 최대 인원이 붙는다.
  - 돌파가 정체되면 중단하지 않고 진형 복귀 후 재돌파.
  - 입장은 역할 순으로 0.5초 간격 출발, 앞 유닛에 막히면 우회 말고 대기, 문 통과가 전투보다 우선, 지난 유닛부터 즉시 개인 행동.
  - "리더는 마지막 입장" 같은 문서에 없는 규칙을 넣지 않는다.
- 교전·경계 중에는 집결·계획의 시간 제한이 멈춘다.
- "구역 안이면 선 자리에서 인정"과 60초 상한은 문서 규정이 아니라 근사다.
- 명령 전달 범위는 `Party.IsReachedByLeaderCommand`(같은 방 또는 전파 범위).
- **새 `WaitReason`을 만들면** `IsRallyOrAdvanceWait`·`RoomConfinementMath.IsLeaderOrderWait`·`TrapPartySystem.IsCommittedToPartyMovement`·`CanInvestigate`에 반영.
- 진형 규칙(`PartyFormationMath`)은 0층 입구 진형과 공유.
- `PartyMissionDriver`(점령)는 `HumanWaveManager.UpdatePartyDestination`의 복제다. 한쪽을 고치면 다른 쪽도.
- 보호 포메이션은 사용자 결정으로 꺼져 있다.

## 문

- 문 오브젝트 하나 = 게이트의 방 쪽 줄(1×2). 게이트당 2개이며 체력·개폐·소유·파괴·재설치가 묶음 단위. 여러 타일이 같은 오브젝트를 가리키므로 **`objectGrid.Values` 순회 시 중복**된다. 인접 판정은 어느 칸이든. 비주얼은 두 장(양쪽으로 젖혀짐).
- 기본 닫힘, 통행은 `DoorSystem.IsBlockedByClosedDoor`. 소유 진영은 생성/재설치 때 고정 — 방 점령으로 안 바뀌고 부수고 재설치해야 바뀐다.
- 플레이어 문만 정보 패널에서 열기/닫기(일시정지 중엔 예약). 기존 던전 문은 제어 불가(확정). 인류 문은 인류가 접근하면 자동 개폐.
- 문·코어 파괴는 공격력 무관 고정 초당 피해 × 인원, **반드시 인접 1칸**.
- 목책은 문과 별도 태그(`DoorSystem.IsBarrier`로만 공유).

## 코어 · 점령

문서: `코어, 점령11.22/`. 현황: `코어점령_구현현황_2026-10-19.txt`. (옛 `새데모_구현현황_2026-08-22.txt`의 코어 규칙은 폐기)

- **방 확보(플레이어) · 코어 · 인류 거점은 서로 별개.** 확보=방 클리어(`RoomClearSystem`). 코어 파괴나 거점 완공은 방 소유권을 바꾸지 않는다.
- 방 윤곽선은 플레이어 확보 전용 — 거점 표시를 얹지 않는다.
- 코어는 플레이어가 완전 활성화해야 인류가 공격할 수 있고, 인류는 조사 후 공격한다.
- 코어가 파괴된 층은 생산·자원·연구·정제 정지(진행도 유지), 건설·수리·강화·철거·시설 이동은 가능. 새 작업 기능의 게이트는 `BuildingManager.AreCoreFunctionsActive`.
- 웨이브 승리 = 코어 파괴 → 잔해 → 던전 밖 반출. 잔해 운반 규칙은 "도주 시 내려놓기" 하나뿐(확장은 먼저 확인).
- 점령 파티는 상주한다: 기존 문을 직접 부수고(강제 철거 없음) 인류 문+목책을 세우면 거점. 둘 다 사라지면 상실. 목책 때문에 플레이어 몬스터가 갇힐 수 있는 것은 사용자가 알고 선택했다.
- 미확인 방으로의 진출은 기본 OFF(사용자 결정).

## 후퇴 · 도주

문서: `후퇴도주10.13/`. 현황: `후퇴도주_구현현황_2026-10-13.txt`.

- 코드 `Script/Unit/Retreat/`. **상시 켜짐**(`retreatFleeSystemEnabled`) — 요청 없이 끄지 않는다.
- 정신력은 원수치 −100~+100. units.json·프리팹 값은 비율 저작 스케일이라 로딩 때 환산한다.
- 시작한 후퇴·도주는 취소하지 않는다(단 리더를 잃으면 파티 후퇴 명령은 종료). 후퇴 중 반격 예외는 두지 않는다.
- 차단 판정의 실제 경로는 평범한 A*로 계산한다(유닛 이동 알고리즘 사용 금지).
- 조우 충격은 Lv→대응 단계 표가 비어 있어 휴면. 표와 정신력 감소 수치를 임의로 채우지 않는다.
- 후퇴·이탈 사건은 notice에 넣지 않는다(사용자 요청).
- **공황 무작위 걸음(`panicBehaviorEnabled`)은 켜지 않는다**(폐기 예정). 공황 기준은 `MentalMath.IsPanic`.
- 적 발견 합류 대기(`joinCombatWaitEnabled`)도 최신 문서에서 삭제돼 꺼둠.

## 리더 명령

문서: `리더명령10.28/`. 현황: `리더명령_구현현황_2026-11-01.txt`, `리더명령_검증_2026-11-01.txt`.

- 코드 `Script/Unit/Command/`(`leaderCommandSystemEnabled`). 수치는 `Data/leader_commands.json`.
- 통솔력은 `BaseStat.leadership`(기본)/`LeaderState.CurrentLeadership`(현재). `charisma`·`leadershipRange`는 안 쓴다.
- 리더 상실 후 승계까지 10초이고 후임이 없을 수도 있다 → **`Party.Leader`는 null일 수 있다.** 즉시 채우는 코드를 넣지 않는다.
- 발령 순서는 호출 순서다(`ExpeditionCommandSystem.Tick`이 `CommandIssueSystem.Tick`보다 먼저). `LeaderBuffSystem.Tick`은 시스템이 꺼져도 호출.

## 파티 구성

문서: `파티구성11.11/`(v0.9). 현황: `파티구성_구현현황_2026-11-27.txt`.

- 코드 `Script/Wave/`, 데이터 `party_composition.json`.
- 임무(`PartyType`/`MissionKind`)와 컨셉(`PartyConcept`)은 다른 축.
- 웨이브 타이머는 `GameBootstrapper` → `HumanWaveManager.OnSessionReady()` 뒤에만 흐른다. `WaveData.parties`(옛 명단)는 `useCompositionPlanner`를 껐을 때만 쓴다 — 계획 실패의 대체로 되살리지 않는다.
- `NativeRoutine`의 무한 루프는 타이틀로 나가도 저절로 멈추지 않는다 — `Finalize`에서 `_cts.Cancel()`(예: `HumanWaveManager`).
- 튜토리얼 편성표 → 이후 정규 편성. 웨이브당 원정 파티 1~8개, 파티별 `WaveRun`. 일반 임무는 파티마다 따로 추첨(사용자 확정).
- 미구현: 장비 편성, 점령 후방 파티 전출.

## 파티 임무 · 운반

문서: `파티임무달성결과12.11/`. 현황: `파티임무달성결과_구현현황_2026-12-11.txt`.

- 코드 `Script/Mission/`(`missionResultSystemEnabled`, 운반은 `missionCarryRulesEnabled`). 수치는 `party_composition.json`의 `missionResults`.
- 탐색·소탕 성공은 생환 보고로만, 회수 성공은 던전 밖 반출로만. 처치는 마지막 타격 파티에만 센다.
- 상위 병종은 누적 반출량과 자격만 기록한다. 문서가 미정으로 둔 보상·비율은 채우지 않는다.
- 바닥의 시설 회수물은 통행을 막는다 — `CanMove`와 A*가 둘 다 `IsBlockedBySalvage`를 본다. 바닥에 놓고 치울 땐 `CarrySystem.Place`/`Remove`만 쓴다(겹친 오브젝트 보존). 다시 놓는 실물은 새 `Id` + 같은 `ItemId`.

## 자원 경제 · 생산

현황: `자원경제생산_구현현황_2026-11-05.txt`.

- 자원은 `LifeEnergy`·`SoulShard` 2종뿐. 모든 조회·차감·환급은 `ResourceAccount`.
- 처치 즉시 보상 없음 — 시체를 회수·정제해야 얻는다. **시체 부패는 제거됨**(되살리려면 확인).
- 연구 진척은 시설이 아니라 `GlobalResearchLedger`에 남는다.

## 건설

문서: `건설11.12/`. 현황: `건설_구현현황_2026-11-12.txt`.

- 손상 시설은 효율을 낮춰 계속 가동한다. 멈추는 건 실제 수리·강화·철거·분해 중(`FieldWorkActive`)과 코어 파괴.
- 작업 이동은 `IssueInternalEconomyMove`(전투에 밀림)를 쓴다. `SetMoveCommand`로 고착 이동을 만들지 않는다.
- 외부 현장 작업자와 내부 작업자는 역할이 다르다. 새 작업 배정 필드는 `Unit.IsOnWorkDuty`에 넣는다.
- 유닛·시설을 키로 하는 딕셔너리를 `BuildingManager`에 두지 말고 소유 객체 필드로.
- 건설 예약에 성공하면 미리보기 모드 종료(사용자 요청).
- 새 배치·선택 모드는 취소 경로 3개 필수: ESC, 다른 모드 진입, 대상 패널 닫힘/변경.
- 문 재설치·함정 설치는 즉시 설치가 아니라 건설과 같은 현장 작업이다(`FacilityKind.DoorSite/TrapSite` 계획 객체 `IsSiteWork`, `BuildingManager.SiteWork.cs`). 시설 전체를 훑는 새 코드는 `IsSiteWork`를 제외하고, 즉시 설치 경로를 되살리지 않는다(debug 무제한 함정만 예외).

## 배치모드

문서: `배치모드11.11/`. 현황: `배치모드_구현현황_2026-11-27.txt`.

- 방어 위치 **저장 → 이동 명령 → 도착**은 서로 다른 시점. 진입하면 일시정지, 나가도 유지.
- 방 인원 = 내부 + 이동 중 + 진화 증가분. 정원 검사는 `RoomPopulation.CanAdmit`만 쓴다. 부족하면 새 명령 전체 거절.
- 자동 방어 복귀는 단일 작업이 끝날 때만(새 작업 종류는 `OnWorkTaskEnded` 호출), 전투·경계에 밀린다.
- 현재 보는 층은 `CameraController.CurrentFloor`.

## 지도

문서: `지도12.02/`. 현황: `지도_구현현황_2026-12-02.txt`.

- 코드 `Script/MapKnowledge/`. 병합은 실제 관측 시각이 늦은 쪽 우선 → **전파할 때 원래 관측 시각을 유지**(`MapObservation.OriginalTimeOf`).
- `RevealTile`은 직접 본 타일(탐색 집계·프론티어 기준), `LearnTile`은 전달받아 아는 타일.
- 인류의 보고는 0층에서 던전 밖 대기 공간으로 걸어 나갈 때 접수된다.
- 지도 화면은 실제 던전 상태가 아니라 보고된 사실만 그린다.

## 회수물 · 시설 공격

현황: `회의록1202_구현현황_2026-12-03.txt`.

- 인류 소지 한도 3개분(`CarryMath`). 인류·몬스터 시체 모두 회수 가능하고, 시체 1구·1몫이 3개분을 다 차지한다.
- 탐색·회수·소탕 파티는 비전투 시설을 공격해 회수물을 얻는다(`facilityAttackEnabled`).

## 연구

문서: `연구12.02/`. 현황: `연구_구현현황_2026-12-03.txt`.

- 코드 `Script/Research/`. 선행은 **완료** 기준(예약만으로는 후속 불가).
- `GlobalResearchLedger.BeginTick()`은 일시정지 중 호출하지 않는다.
- 연구 창 진입은 하단 바 [연구]와 연구시설 패널 두 곳 — 둘 다 유지. 인류 화면은 연구 창의 탭.
- 인류 방해는 출정 전에만(`HumanWaveManager.TryUseDisruption`). 도착 지연은 웨이브 게이지가 밀리는 방식(사용자 선택).

## 도감

문서: `도감12.10/`. 현황: `도감_구현현황_2026-12-10.txt`.

- 코드 `Script/Codex/`(`codexSystemEnabled`). 게임 사건은 `CodexSystem` 훅으로만 넘긴다. **기록 전용**(게임 상태·AI 변경 금지).
- 야전도감은 생환 보고를 한 대원이 아는 것만 반영하고, 한 번 연 글은 다시 잠그지 않는다.
- 원고는 `Data/codex_manuscripts.json`. 시설은 본 것을 조사로 간주한다(사용자 확정).

## 1층 장난감 왕국

문서: `1층관련12.13/`. 현황: `1층장난감왕국_구현현황_2026-12-13.txt`. 리소스: `문서/리소스요청/`(요청서·적용 가이드).

- **1층만** `Data/floor1_layout.json`(주소 `Data/floor1_layout`)으로 다시 짓는다(8타일 청크·6방). 2·3층은 map.json 그대로. 문서가 HTML 편집기 예시보다 우선.
- 레이아웃 층은 무작위 야생 배치·보스 골렘·옛 시작 시설을 건너뛰고 `FloorOneContent`가 문서 편성대로 놓는다. 시작은 오뚜기 근위병 1기(사용자 확정).
- 코드 `Script/FloorOne/`(`floorOneCombatRulesEnabled`·`floorOneTrapsEnabled`). 기존 코드에는 `FloorOneCombat` 한 줄 훅만 둔다 — 1층 규칙을 기존 시스템 안에 풀어 쓰지 않는다.
- **스킬은 전부 AI 자동**(플레이어 직접 사용 없음, 사용자 확정). 1층 스킬은 `F1*` 아키타입 → `FloorOneSkill.Create`. 스킬 선택은 `IsUsableNow`(잠금·마나 포함)로.
- 야생 소유 시설(`BuildingData.Owner`)은 방 확보 전 가동·예약 불가, 확보 때 넘어온다. 구슬 망루는 구조물 유닛(클리어 조건 제외, 확보 때 이관, 플레이어 몬스터 자동 대상 아님).
- 1~5차 인류는 `party_composition.json` tutorial 명단·`leaderUnitType` 고정, 6차부터 정규 편성(용병 3종 포함). 점령은 코어 잔해 반출 뒤 3번째 정규 침공부터(`FloorOneWaves`).
- 새 유닛 프리팹은 `Tools(new)/유닛/JSON -> 새 유닛 프리팹만 생성`(기존 프리팹 유지). 전체 재생성 메뉴는 보스 골렘 손 문제가 그대로다.
- 1층 방 안개는 청크가 아니라 실내+벽 한 겹(`FogFootprintMath`)이다. 방 사이 벽은 맞닿은 방이 모두 걷혀야 걷히고, 어느 방에도 안 드는 바위는 상시 안개다. 2·3층은 청크=방이라 종전 방식.

## UI (IMGUI)

- 새 프리팹 없이 OnGUI + `GUIMenuStyleUtil` 공용 함수를 쓴다.
- 라벨 스타일은 글자색 지정 직후 `LockStateColors`(hover 색 변화 방지).
- 넘침 방지: `DrawFlatButton(Layout)`·`DrawClippedLabel`·`DrawListRow`. 글자 폭 측정은 Repaint에서만, 컨트롤 호출 순서는 이벤트와 무관하게 같게.
- 큰 창은 연구 창처럼 다른 패널 영역을 비우고 depth·입력 차단을 처리한다.
- **UI 개편(2026-12-12, `UI개편_구현현황_2026-12-12.txt`)**: OnGUI 진입은 `UIScale.Begin()`(기준 1920×1080 배율). 레이아웃은 `UIScale.W/H`, 포인터 좌표는 `UIScale.ToGui`/`ToGuiRect` — `Screen.width/height`·`Input` 좌표를 직접 쓰지 않는다.
- 그림은 `UITheme.DrawSlice` + `GUIMenuStyleUtil`(`DrawPanelBox` Main 12·Thin 8·Inset 6 프레임 두께, `DrawHeader`, `DrawProgressBar`, `DrawTabButton`)로 그린다. 안쪽 여백은 프레임 두께 이상으로. 색은 `UITheme` 팔레트 — 새 `whiteTexture` 사각형·흰 테두리를 만들지 않는다(지도·월드 오버레이의 데이터 색은 예외).
- 테마 조각은 `Editor/Tools/UI/ThemeGen/gen_ui_theme.py`가 만든다(`UIThemeAtlasData.cs`는 자동 생성 — 직접 고치지 않음). 만든 뒤 `Tools(new)/UI/테마 아틀라스 적용`과 `uGUI 패널 리스킨`을 실행. uGUI 프리팹(타이틀·설정·키 가이드)은 `UIPrefabReskinTool`로만 바꾼다.

## 비주얼

- **벽 오토타일**(`벽오토타일_색상테마_구현현황_2026-12-13.txt`): 유니티 기본 AutoTile(`WallAutoTile.asset`)을 층별 벽 전용 Tilemap에 깐다 — 벽 모양 판정 코드를 따로 만들지 않는다. 아트는 `WallAutoTileSheet.png`를 같은 칸에 덮어 그린 뒤 `Tools(new)/맵/벽 오토타일 생성`의 "그림 유지"(`WallSample.png`는 원본이라 고치지 않음). 문 칸에는 바닥 밑에 벽 타일을 숨겨 깔아 벽을 문까지 잇는다(`MapRandering.SetDoorway`) — 문을 만들고 없애는 새 경로는 `DoorSystem.SpawnDoorGroup`/`RemoveDoor`를 거친다. 층별 색 테마는 `Tools(new)/맵/타일 색상 테마`.
- **애니메이션 슬롯**(`애니메이션슬롯_구현현황_2026-10-09.txt`): 프리팹의 `UnitAnimationDriver` 필드에 클립을 꽂는다. 빈 슬롯은 무동작. 단 동작형 시트(Idle·Walk1… 라벨) 유닛은 클립이 없으면 몸이 안 보인다 — `Tools(new)/유닛/리소스 자동 연결`이 공용 클립을 채운다(`UnitBodySpriteTests`). 갱신은 `Tools(new)/유닛/애니메이션 슬롯 동기화`(컨버터 아님). 새 슬롯 = enum + `AnimSlotCatalog` + 훅.
- 스프라이트 방향은 반측면 정면/후면 + 좌우 반전(`SpriteFacingMath`). 논리 방향 `Dir`은 8방향 그대로.
- **말풍선**(`대사연출_구현현황_2026-11-04.txt`): `SpeechSystem.Say` 단일 진입점, 연출 전용(게임 상태 변경 금지). **리더의 명령, 본인 상태 변화, 승인된 개인 반응 4종(소리·적 발견·조사·줍기)과 임무 대사 3종(대상 발견·사냥·운반) 외의 대사는 만들지 않는다.**
