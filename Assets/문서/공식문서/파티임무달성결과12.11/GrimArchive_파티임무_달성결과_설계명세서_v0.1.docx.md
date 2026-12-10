# **파티 임무 – 달성 결과**

**그림 아카이브    /    시스템 기획 설계명세서    /    검토용 초안 v0.1    /    2026.12.10**

인류 파티별로 출정 목표를 고정하고, 실제 탐색·처치·반출과 외부 보고로 달성 결과를 판정합니다.  
한 웨이브에서 같은 종류의 파티 둘이 각각 성공하면 해당 종류의 단계는 두 번 오릅니다.

# **1\. 임무의 역할과 발급.**

**기획의도** : 서로 다른 목적으로 들어온 파티를 막았을 때 다른 결과가 남도록 합니다.  
일반 파티 하나가 이번 출정에 맡은 임무[\[1\]](#bookmark=id.y57t52rrts30) 하나와 수량을 보관합니다.  
다른 파티의 성공으로 자기 목표를 완료하지 않습니다.

**1-표1. 편성에 넘길 일반 임무 후보와 발급값**

| 후보 | 외부에 알려진 정보와 예외 | 출정 때 고정할 값 |
| :---- | :---- | :---- |
| **탐색** | 보고된 일반 방·문·미확인 지형을 사용합니다.1층 초기 고정 출정은 튜토리얼 편성을 따릅니다. | 이 파티가 확인할 새 타일 수.첫 목표는 방 1개분으로 잡습니다. |
| **일반 소탕** | 외부에서 몬스터를 파악한 경우입니다.종류 보고가 없어도 전멸이 확인됐으면 일반 소탕을 후보에 남깁니다. | 이 출정의 처치 목표 수량.예외 자격은 종류가 보고될 때까지 유지합니다. |
| **특정 소탕** | 종류가 외부에 보고된 몬스터가 대상입니다.특정 소탕 발급 후 종류별 기록 위험도 합에 비례해 지정종을 추첨합니다. | 지정한 종류, 목표 수량, 종류별 처치 반영 배율. |
| **회수** | 위치가 보고된 회수 가능 대상이 후보가 됩니다.출정 후 새로 찾은 일반 시설 회수물과 회수 가능한 시체도 반출할 수 있습니다. | 이 파티가 던전 밖으로 가져갈 수량.구체 품목이 정해진 특수 대상은 그 콘텐츠 조건을 따릅니다. |

일반 파티 자리가 있으면 발급 가능한 일반 임무를 적어도 하나 보장합니다.  
가능한 종류가 하나면 그것을 배정합니다.

파티 구성은 보스·점령 우선 배정, 일반 임무 확률, 컨셉·클래스·인원을 정합니다.  
일반 자리가 여러 개면 각 파티에 별도 임무를 발급합니다.

[판정 순서](#bookmark=id.glka1i1f0xg0)     [탐색](#bookmark=id.8wg5qaewuikq)     [소탕](#bookmark=id.c7xmqto25cia)     [회수](#bookmark=id.aks6hrwi0ucm)     [운반](#bookmark=id.vh64wixg6sdr)     [구현](#bookmark=id.xrwl94fo5cwx)     [결과 비교](#bookmark=id.7f3ov190xrgs)     [검증](#bookmark=id.v4tavcyeavz1)     [변경·추가](#bookmark=id.gcxlheu4bvw6)     [주석](#bookmark=id.mrr7c7lpy7my)

# **2\. 현장 달성과 외부 반영.**

**기획의도** : 플레이어는 목표를 채운 파티라도 출구에 이르기 전에 막을 수 있습니다.  
탐색·소탕은 현장 수량과 외부 보고를, 회수는 현재 소지량과 실제 반출량을 구분합니다.

**2-순서도1. 파티의 현장 행동이 인류의 달성 단계를 올리는 시점    [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=mission-outcome#G1dERTi-XOXCRJ1JlFepFGunipa-mqosDs)**

![탐색·소탕은 달성 기록의 외부 보고, 회수는 파티의 실제 반출량으로 확인한다. 같은 종류 두 임무가 성공하면 두 단계를 올린다.][image1]

순서도[\[2\]](#bookmark=id.td3pr4dq82r6)의 회수 분기는 운반자가 0층에서 바깥으로 완전히 퇴장할 때 확인합니다.  
탐색·소탕 분기는 기록을 가진 생존자의 실제 외부 보고[\[3\]](#bookmark=id.x3yc6gnh5rh5)에서 확인합니다.

## **2-1. 한 출정의 수량과 다음 출정의 목표.**

종류별 단계 증가량은 이번에 새로 반영한 **서로 다른 성공 임무의 건수**입니다.  
일반·특정 소탕은 같은 소탕 단계를 사용합니다.  
출정 중인 파티의 목표는 다른 파티가 먼저 보고해도 그대로입니다.

미달성 출정의 수량을 다음 파티의 시작 수량에 보태지 않습니다.  
대신 실제로 보고된 지형·처치 기록, 대상별 이해도와 실제 반출 재료는 해당 규칙에 따라 남습니다.

## **2-2. 기록을 다른 대원이 가져온 경우.**

원래 파티가 전멸했어도 기록을 전달받은 생존자는 그 파티의 결과를 보고할 수 있습니다.[\[4\]](#bookmark=id.76k0oz4kf7u1)  
같은 임무의 보고는 서로 다른 타일·처치만 합쳐 달성을 확인합니다.  
일부 지형·처치만 전해졌다면 보고된 수량과 기본 지식만 반영합니다.

이미 적용한 성공을 두 번째 대원이 보고해도 단계와 보상은 다시 오르지 않습니다.  
반면 두 파티가 각각 완수한 임무 두 건은 한 생존자가 함께 보고해도 두 건으로 처리합니다.

# **3\. 탐색 임무 – 달성 결과.**

**기획의도** : 인류는 미확인 지형을 찾아 지도를 넓히고, 성공을 거듭하면 이후 출정의 비전투 탐색 능력을 키웁니다.  
파티원이 직접 시야로 새로 본 지형을 타일 단위로 셉니다.

## **3-1. 새 타일 집계.**

**3-1-표1. 같은 타일을 확인한 상황과 귀속**

| 상황 | 파티의 탐색 수량 | 지도에 남는 결과 |
| :---- | :---- | :---- |
| **직접 시야로 최초 확인** | 직접 밟지 않아도 파티에 \+1 | 본 대원의 개인 지도에 지형을 기록 |
| **같은 파티에서 재확인** | 여러 명이 봐도 같은 타일은 합계 \+1 | 새로 식별한 함정 등은 별도 관측 |
| **연락 전 두 파티가 직접 확인** | 양쪽에 미확인 타일이면 각 파티에 \+1 | 공용 지도에는 보고된 좌표 한 칸 |
| **기존 지형·전달만 받은 타일** | 입장 당시 알려졌거나 전달만 받으면 직접 탐색 수량 \+0 | 수신자는 실제 받은 정보를 보관 |

방 전체 확인은 집결·이동 기준이며 탐색 달성 수량에는 타일만 셉니다.[\[5\]](#bookmark=id.l727y95zdbs6)

## **3-2. 목표와 단계 보상.**

탐색의 첫 세 단계 목표는 **새 타일 60 → 70 → 80개**입니다.  
60타일은 1층 3번 방(10×6타일) 한 개의 실내 면적과 같습니다.  
여러 방에서 새로 본 타일도 합산합니다.  
네 번째 단계 이후 목표량은 별도로 정합니다.

획득할 보상은 단계별로 기획자가 배치하며, **기록된 길의 비전투 이동 속도**, **비전투 시 시야 거리**, **비전투 시 전파 거리** 중에서 돌려 씁니다.  
첫 단계는 비전투 시야 거리 \+1타일입니다.  
이후 단계에서 얻는 효과도 누적합니다.  
전파 거리 보정은 통솔력에 따른 기본 거리의 최대 7칸 위에 더합니다.

첫 목표 60타일을 받은 두 탐색 파티가 각각 달성해 보고하면, 다음 탐색 파티의 목표는 80타일입니다.  
단계별로 배치한 보상을 각각 한 번 적용하고, 출정이 끝난 뒤 다음 출정 대원에게 반영합니다.

탐색 임무 한 건의 최초 완료 보고마다 **비전투 시설 이해도 총량 한도 \+10**을 반영합니다.[\[6\]](#bookmark=id.7kzwqp7j5utr)  
첫 두 임무를 보고하면 한도는 240점에서 260점으로 늘고, 같은 정산의 시설 이해도는 그 뒤에 반영합니다.  
한도 증가만으로 시설 지식이 생기지는 않습니다.

# **4\. 소탕 임무 – 달성 결과.**

**기획의도** : 인류가 여러 몬스터를 상대해 넓게 배우는 출정과, 알려진 한 종류를 집중 연구하는 출정을 구분합니다.  
두 임무는 목표와 추가 이해도의 배분 방식이 다르고, 다음 목표를 정하는 소탕 단계는 공유합니다.

**4-표1. 일반 소탕과 특정 소탕의 목표와 보상**

| 항목 | 일반 소탕 | 특정 몬스터 소탕 |
| :---- | :---- | :---- |
| **시험 목표** | 5 → 6 → 7 | 3 → 4 → 5 |
| **수량 계산** | 해당 파티의 실제 처치 수를 셉니다. | 지정종 1마리는 1, 비지정종 1마리는 0.5로 셉니다.소수를 유지해 합산합니다. |
| **목표 충족** | 합계가 발급 목표 이상이면 현장에서 달성합니다. | 비지정종만 처치해도 반영 수량이 목표에 도달하면 달성합니다. |
| **보고 시 추가 이해도** | 첫 단계 \+5점을 목표 달성까지의 종별 처치 수에 비례해 나눕니다. | 첫 단계 \+5점을 지정종에 전부 줍니다. |

같은 단계의 일반·특정 소탕은 추가 이해도 총량이 같습니다. 첫 단계는 성공 임무 한 건당 5점입니다.  
목표를 채운 뒤의 추가 처치는 기본 보고에만 반영합니다.

## **4-1. 공동 공격과 기본 이해도.**

두 일반 소탕 파티가 한 몬스터를 함께 공격했으면 실제 사망을 확정한 마지막 타격 파티에만 1마리를 더합니다.  
처치 대상은 사망한 개체 기준으로 한 번 셉니다.  
이 귀속으로 다른 파티원의 실제 관찰·목격 기록을 지우지 않습니다.

기본 이해도[\[7\]](#bookmark=id.t0ifx5mokar3)는 확인한 사실의 출처에 따라 계산합니다.  
처치 사건의 기본값은 직접 처치 \+1, 직접 목격 \+0.5, 간접 파악 \+0.25입니다.  
특정 소탕에서는 비지정종의 처치 보고만 감산합니다. 감산율은 미정이며, 일반 교전·관찰에는 기존 기준을 적용합니다.  
비지정종 0.5는 처치 한 건이 특정 소탕 목표에 기여한 수량입니다.

## **4-2. 서로 다른 임무 두 건을 보고한 예.**

일반 소탕 파티가 몬스터 A 3마리와 B 2마리를 처치했고, 특정 소탕 파티도 지정종 C 3마리를 처치했습니다.  
두 파티가 보고하면 **다음 목표는 일반 7·특정 5**, 추가 이해도는 **파티별 5점씩**입니다.

추가 이해도 배분은 일반 소탕 A \+3·B \+2, 특정 소탕 C \+5입니다. 어느 파티가 먼저 보고해도 같습니다.

# **5\. 회수 임무 – 달성 결과.**

**기획의도** : 플레이어는 운반자를 막아 인류가 이후 출정에 더 강한 병종을 투입하는 시점을 늦출 수 있습니다.  
임무 수량은 해당 파티가 직접 던전 밖으로 가져간 서로 다른 대상 수입니다.  
**집어 들기·인계·거점 도착은 반출 전**입니다.

**5-표1. 반출 대상 한 단위가 바꾸는 값**

| 대상 | 회수 임무 수량 | 인류의 누적 반출량 | 대상별 효과 |
| :---- | :---- | :---- | :---- |
| **시설 회수물 1개** | 실제 반출 파티 \+1 | 물품당 \+1 | 원래 시설 종류의 이해도에 반영합니다.크기가 커도 실물 하나는 한 개입니다. |
| **몬스터 시체 1몫** | 실제 반출 파티 \+1 | 서로 다른 몫당 \+1 | 한 시체 기준 미반출 0, 일부 반출 누적 \+0.5, 전량 반출 누적 \+1의 종별 이해도입니다. |
| **인류 시체 1구** | 실제 반출 파티 \+1 | 0 | 전사자 수습, 플레이어의 정제 기회 차단.네메시스·유니크 장비와 연관 인물의 등장 조건에 반출 기록을 전달합니다. |

개별 인물의 재등장·장비 계승은 해당 인물의 조건을 따릅니다.  
목표 5개인 회수 파티가 인류 시체 5구만 반출하면 임무는 성공하고 인류 누적 반출량 증가분은 0입니다.

## **5-1. 누구의 수량이 오르는가.**

가 파티가 주운 물품을 나 파티가 이어받아 반출하면 가 파티는 0, 나 파티는 1입니다.  
나 파티에 회수 임무가 있을 때 그 수량에 더합니다.  
모든 파티가 반출한 시설 회수물과 몬스터 시체 몫은 인류 전체에 한 번씩 합산합니다.

시험 목표는 **5 → 6 → 7**입니다.  
한 파티가 시설 물품 10개를 반출하면 인류의 누적 반출량은 \+10, 성공한 임무는 1건입니다.

## **5-2. 누적 반출량과 다음 출정.**

인류의 누적 반출량은 여러 출정에서 반출한 시설 회수물 개수와 몬스터 시체 몫 수의 합입니다.  
이 합계를 병종별 필요량과 비교해, 조건을 채운 병종의 자리에 다음 출정부터 강한 종류를 편성할 수 있습니다.[\[8\]](#bookmark=id.jaae8kcjwjdv)

자격을 갖춘 병종은 낮은 위험도에서 기존·상위 종류를 섞고, 위험도가 오를수록 상위 종류의 등장 비율을 높입니다.  
모든 병종에 공통인 위험도 기준에 이르면 **자격을 갖춘 해당 병종 자리**를 전부 상위 종류로 편성합니다.  
이미 출정한 유닛은 현장 전환 대상에서 제외합니다.  
첫 상위 병종은 인류의 누적 반출량 10개부터 다음 출정의 후보가 됩니다.

# **6\. 운반과 귀환에서 필요한 판정.**

**기획의도** : 운반 중에는 플레이어가 시체와 물품을 되찾을 수 있습니다.  
현재 소지한 대상은 교전과 귀환 행동에 쓰고, 출구를 넘은 대상만 회수 결과에 씁니다.

## **6-1. 물품과 시체.**

이미 떨어진 회수물을 먼저 회수합니다.  
새 물품은 시설 파괴 후 생기며 같은 시설 종류는 같은 품목을 남깁니다.  
생산·자원·연구 건물은 한 채당 1개를 남기고, 벽·문은 제외합니다.  
인류 1명은 3개분을 듭니다.  
일반 물품은 1개분, 가로·세로가 모두 2타일 이상인 시설의 물품은 2개분입니다.

인류 시체 1구 또는 인류가 손질한 몬스터 시체 1몫은 인류 한 명의 3개분을 차지합니다.  
몬스터 시체는 생전 점유 타일당 한 몫입니다.  
인류 한 명이 먼저 손질해 자기 몫을 가져갈 수 있고 나머지는 현장에 남습니다.

**6-1-표1. 운반자의 크기와 죽은 몬스터의 크기**

| 크기 | 플레이어 몬스터의 소지 한도 | 그 크기의 몬스터 시체를 전부 가져갈 인류 |
| :---- | :---- | :---- |
| **1×1** | 3개분 | 1명 · 1몫 |
| **1×2 또는 2×1** | 3개분 | 2명 · 2몫 |
| **2×2** | 6개분 | 4명 · 4몫 |
| **3×3** | 9개분 | 9명 · 9몫 |

3×3 시체의 3몫 반출은 회수 수량 \+3, 인류 누적 반출량 \+3, 해당 종 이해도 \+0.5입니다.  
남은 6몫을 뒤에 모두 반출하면 이해도는 \+0.5만 추가하여 총 \+1입니다.

시체·손질한 몫에는 각각 HP가 있고 파괴할 수 있습니다.  
시간 경과에 따른 부패는 없습니다.  
시설 회수물에는 HP가 없고 파괴할 수 없으며 바닥에 놓인 칸은 이동을 막습니다.  
저장·정제시설 파괴 시 내부 시체 소멸은 자원·경제 기준입니다.[\[9\]](#bookmark=id.bvjmtwbbie8g)

인류 운반자가 사망하면 들고 있던 시설 회수물은 시체에 남습니다.  
다른 인류는 소지 한도 안에서 물품을 꺼낼 수 있습니다.  
시체 자체를 들면 남은 물품은 그 자리에 떨어집니다.  
플레이어가 이를 회수하면 원래 시설 비용의 20%를 해당 자원으로 얻습니다.

## **6-2. 교전·후퇴·도주.**

인류와 몬스터 모두 교전하면 짐을 근처의 빈 인접 바닥에 내려놓습니다.  
놓을 공간이 없으면 들고 싸우며, 들고 있는 동안 능력치가 40% 감소합니다.  
정상 귀환·파티 후퇴·개인 후퇴로 이동할 때는 동료 시체를 포함해 짐을 가지고 갑니다.  
개인 도주가 확정되면 그 대원이 들고 있는 짐을 전부 놓습니다.[\[10\]](#bookmark=id.r1rfsb2izrbp)

리더가 있는 일반 파티의 평균 HP 20% 이하 또는 평균 정신력 비율 15% 이하는 후퇴 조건입니다.  
유효한 리더가 없고 개인 HP가 20% 이하이면 개인 후퇴입니다.  
알려진 일반 방이 없고 보스방만 남았거나 회수 파티 생존자 전원의 소지 한도가 찼다면 목표 미달 상태에서도 정상 귀환할 수 있습니다.

# **7\. 프로그래머의 구현 범위.**

**기획의도** : 누가 기록을 보고하거나 물품을 반출했는지 알아야 파티마다 달성 결과를 정확히 돌려줄 수 있습니다.  
파티별 임무, 실물, 전역 단계를 각 주체에 보관하면 인계·늦은 보고·저장 후 재개 시 같은 결과를 재현할 수 있습니다.

**7-표1. 필요한 데이터와 갱신 시점**

| 보관 주체 | 필요한 값 | 읽고 쓰는 사건 |
| :---- | :---- | :---- |
| **출정 파티의 임무** | 웨이브·파티·임무 식별값, 종류, 발급 단계·목표·지정종·배율, 현장 달성 여부와 외부 반영 여부 | 출정 시 고정.파티가 달라지면 같은 종류·단계여도 별도 임무를 생성합니다. |
| **파티별 사건** | 직접 본 타일 집합, 사망 개체와 마지막 타격 파티, 달성까지의 종별 처치 수, 반출 물품·시체·몫 식별값 | 관련 사건이 들어올 때 갱신합니다.서로 다른 보고자의 같은 사건은 한 번만 셉니다. |
| **운반 대상·시체** | 원래 시설·시체의 종류와 개체, 몫의 번호·전체 몫 수, 현재 운반자, 실제 반출 여부 | 운반자가 바뀌어도 실물 식별값을 유지합니다.부분·전량의 이해도는 시체별로 차액만 반영합니다. |
| **기록 보유 대원** | 직접 확인하거나 실제로 전달받은 사건·파티 임무의 달성 기록 | 외부 완전 퇴장 시 보유한 내용만 보고합니다.다른 파티 기록의 원래 소속을 보존합니다. |
| **인류 전체** | 임무별 단계, 반영한 임무 식별값, 보유한 탐색 보상, 인류 누적 반출량, 시체별 반영 이해도 | 첫 성공 반영 시 해당 단계 \+1. 최초 반출 재료와 각 파티의 달성 보상을 따로 적용합니다. |

동시에 들어온 두 성공, 저장·불러오기, 늦은 생환에도 파티 성공 건수와 실제 실물 수가 보존되어야 합니다.  
필드 이름과 저장 형식은 구현에서 선택할 수 있습니다.

## **7-1. 다른 시스템과 주고받는 결과.**

행동경로에 현장 달성과 소지 상태를 넘깁니다. 리더는 전투·상호작용·집결·휴식을 고려해 다음 행동을 정합니다.  
달성 후의 추가 활동은 같은 임무에 속합니다. 초과 수량으로 새 임무나 보상을 지급하지 않습니다.

정상 귀환 중 발견한 새 비전투 대상은 기록·전파하고 귀환을 계속합니다.  
첫 거점 휴식을 마친 뒤의 재탐험·출구 이동과 재탐험 도중의 후퇴는 행동경로 05의 10항을 따릅니다.

지도에는 실제 보고된 지형·대상의 관측을, 가중치에는 처치·반출 사건과 임무별 추가 이해도를 넘깁니다.  
늦은 보고는 지도 명세의 정산 시점을 따르고, 이미 떠난 파티의 발급량·편성에는 소급하지 않습니다.

**7-1-표1. 파티 임무의 달성과 미달성에 따라 인류에 남는 결과**

| 임무 | 미달성 때도 반영하는 결과 | 파티가 목표를 채워 외부에 반영한 결과 |
| :---- | :---- | :---- |
| **탐색** | 보고한 새 타일을 공용 지도에 기록 | 탐색 단계 \+1, 비전투 보상, 비전투 시설 이해도 한도 \+10점 |
| **일반 소탕** | 보고한 교전·처치의 기본 이해도 | 소탕 단계 \+1, 첫 단계 추가 5점을 종별 처치 수에 비례 배분 |
| **특정 소탕** | 실제 만난 종의 교전·처치 기록 | 소탕 단계 \+1, 첫 단계 추가 5점은 지정종에 전부 배정 |
| **회수** | 시설 물품·몬스터 시체 몫의 반출 누적 | 회수 단계 \+1. 병종 등장 자격은 실제 누적 반출량으로 판정 |

## **7-2. 플레이어에게 보이는 것.**

**기획의도** : 플레이어는 던전에서 대원들의 행동을 보고 방어 대상을 고릅니다.  
인류 진영에서 연구로 열람하는 정보와 인류가 내부적으로 계산한 달성 수량은 따로 취급합니다.

**7-2-표1. 정보를 확인하는 화면과 시점**

| 위치 | 보이는 시점과 내용 |
| :---- | :---- |
| **던전 안의 대원** | 발견·공격·회수·귀환을 실제 선택한 때 말하는 유닛 곁에 ‘목표 찾았다’, ‘저놈들을 잡아야 해’ 같은 짧은 대사를 표시합니다.수량 달성만으로는 대사나 진행 막대를 띄우지 않습니다. |
| **인류 진영의 출정 장면** | 기본 화면 연구 뒤 출정 대원의 외형·인원을 보고, 출정 정보 연구 뒤 이번 파티의 임무 종류를 확인합니다.[\[11\]](#bookmark=id.f2ep37rcxmnf) |
| **인류 야전도감** | 등록·본문·증언은 도감이 해당 대상의 관찰 보고와 공개 조건으로 판단합니다.내부 이해도 수치와 다음 글의 조건은 숨깁니다.[\[12\]](#bookmark=id.3i4fmgefiamk) |

임무를 알아본 플레이어는 보고를 가져갈 대원과 실물을 든 대원 가운데 누구를 먼저 막을지 선택할 수 있습니다.

# **8\. 검증 사례.**

아래 표는 구현 후 확인할 기대 결과입니다.  
테스트에서는 발급 목표, 현장 수량, 실제 외부 보고·반출, 다음 출정값을 각각 기록해 비교합니다.

**8-표1. 복수 파티의 성공과 미달성**

| 시작 상황 | 사건 또는 입력 | 기대 결과 |
| :---- | :---- | :---- |
| **1\. 탐색 두 파티, 각 목표 60** | 연락 전 같은 새 타일을 각각 봅니다.각자 합계 60을 채워 보고한 뒤 같은 보고를 다시 접수합니다. | 해당 타일은 파티별 \+1, 공용 지도 한 칸.탐색 단계 \+2, 다음 목표 80, 연속 보상 2개, 시설 한도 \+20. 재보고 추가분 0\. |
| **2\. 일반 소탕 두 파티** | 가·나 파티가 같은 몬스터를 공격하고 나 파티가 마지막 타격을 가합니다. | 가의 소탕 수량 0, 나 \+1. 별도로 가 대원이 목격해 반출한 지식은 가중치의 기본 보고 규칙을 따릅니다. |
| **3\. 일반 5·특정 3** | 두 파티가 각각 목표를 달성하고 보고합니다.두 번째 보고 순서를 바꾸거나 저장 후 다시 접수합니다. | 소탕 단계 \+2, 다음 목표 일반 7·특정 5\. 첫 단계 추가 이해도는 각 임무에 5점씩.순서가 바뀌어도 총량과 대상은 같습니다. |
| **4\. 특정 소탕 목표 3** | 지정종을 만나지 못하고 다른 종만 6마리 처치해 보고합니다. | 목표 수량 6×0.5=3으로 달성.첫 단계 보상 \+5점은 지정종에 지급합니다.실제 처치 기록은 처치한 종에 남습니다. |
| **5\. 회수 두 파티, 각 목표 5** | 시설 회수물 반출 수량을 5·5, 5·4, 3·2로 바꾸어 같은 출정을 비교합니다. | 5·5 → 2건, 다음 7, 인류 누적 반출량 \+10.5·4 → 1건, 다음 6, 누적 \+9.3·2 → 0건, 다음 5, 누적 \+5. |
| **6\. 출정이 다른 두 회수 파티** | 첫 출정에서 3개, 다음 출정에서 2개의 시설 회수물을 반출합니다.두 목표는 모두 5입니다. | 두 임무 미달성.다음 파티는 0개에서 시작하고, 인류의 누적 반출량은 두 출정을 합해 \+5입니다. |

탐색 1건과 회수 1건을 함께 성공한 경우에는 탐색 \+1, 회수 \+1, 소탕 \+0도 확인합니다.

## **8-1. 보고자가 달라지는 경우.**

**7\.** 탐색 파티가 현장 달성 뒤 전멸하기 전에 다른 파티원 한 명에게 달성 기록을 전달합니다.  
그 수신자가 생환해 보고하면 원래 탐색 임무에 \+1입니다.  
전달 전에 기록 보유자가 모두 사망하면 외부 달성 보상은 0입니다.

발견 경로만 전달됐다면 외부에 도착한 경로만 지도에 반영합니다.  
시설물 위치를 보고해도 물품을 들고 나오지 않았다면 반출량은 0입니다.

## **8-2. 실물의 인계·손실·반출 검증.**

같은 실물이 바닥·대원·다른 파티를 거쳐도 반출은 한 번입니다.  
시체 한 구와 각 몫을 구분해 임무 수량·종별 이해도·정제 보상을 확인합니다.

**8-2-표1. 같은 실물에서 갈리는 결과**

| 시작 상황과 사건 | 임무·인류의 결과 | 플레이어 또는 후속 편성 결과 |
| :---- | :---- | :---- |
| **8\. 가 파티가 시설 물품을 들고 거점에서 쉬었다가 나 회수 파티에 넘깁니다.****나 파티가 반출합니다.** | 거점에서는 반출 0\. 반출 후 가 0, 나 \+1, 인류 누적 반출량 \+1. | 반출 뒤 그 물품을 던전 안에서 되찾을 수 없습니다. |
| **9\. 교전이 걸려 시설 물품을 내려놓습니다.****플레이어가 먼저 회수합니다.** | 인류의 실제 반출 0\. 회수 수량과 누적 반출량 모두 0\. | 원래 시설 비용 100의 자원이라면 해당 자원 20을 얻습니다. |
| **10\. 3×3 시체의 서로 다른 3몫을 반출합니다.****남은 6몫을 인류가 반출하는 경우와 플레이어가 정제하는 경우를 비교합니다.** | 회수 수량 \+3, 누적 반출량 \+3, 종별 이해도 \+0.5. 전량이면 총 9·9·+1. | 플레이어가 6몫을 정제하면 한 구 보상×(1/9)×6입니다.보상 90이면 60입니다. |
| **11\. 동료 시체를 들고 개인 후퇴합니다.****같은 상태에서 개인 도주가 확정되는 경우와 비교합니다.** | 후퇴하여 반출하면 회수 수량 \+1, 누적 반출량 0\. 도주해 놓고 나가면 반출 0\. | 시체가 남으면 플레이어에게 정제 기회가 남습니다.인물별 사건은 반출 기록을 받아 별도 판정합니다. |
| **12\. 빈 인접 칸이 없는 운반자가 교전합니다.****인류와 몬스터에 각각 시행합니다.** | 짐을 든 채 교전할 수 있고 운반 중 능력치 40% 감소.던전 안이므로 회수 반출 수량은 0\. | 내려놓을 칸이 있는 비교 상황에서는 짐을 먼저 놓고 교전합니다. |
| **13\. 누적 반출량 9에서 시설 회수물을 1개 반출해 첫 병종의 필요량을 채웁니다.****다른 병종은 필요량 미달로 두고, 공통 위험도 기준 전후로 새 파티를 편성합니다.** | 조건 충족 병종만 위험도에 따라 혼합되고 기준 이상이면 그 병종 자리 전부가 상위 종류입니다. | 미충족 병종은 기존 후보를 사용합니다.이미 던전에 있는 대원의 종류는 그대로입니다. |

시체 한 몫을 바닥에서 파괴한 경우에는 그 몫의 재확보·반출·정제 결과가 모두 0인지 확인합니다.

## **8-3. 플레이어에게 공개되는 정보.**

**14\.** 인류 진영에서 출정 정보 연구 뒤에만 이번 파티의 임무 종류가 보이는지 확인합니다.  
목표 발견 시 대원 곁에 대사가 뜨고, 수량만 채우면 목표량·이해도·도감 글은 표시되지 않습니다.

# **9\. 기존 문서와 대조할 변경·추가 사항.**

이 초안의 검토 대상은 일반 임무의 발급값·달성 수량·효과입니다.  
아래 표는 본문을 검토하면서 비교할 위치를 적은 것입니다.  
관련 원문에 들어갈 개정 문안은 초안 검토 뒤 작성합니다.

**9-표1. 본문에 추가한 규칙과 관련 문서의 담당**

| 담당 문서·위치 | 기존 기준 또는 확인할 지점 | 이번 초안과의 연결 |
| :---- | :---- | :---- |
| **파티 구성 v0.9****3-1\~3-3항·부록 C** | 웨이브당 1회 배정·공동 목표 예시 | 파티별 발급·목표 고정·성공 건수로 대조합니다.확률과 편성은 파티 구성이 담당합니다. |
| **행동경로 01****2·3·7\~10항** | 타일/방 탐색 분리, 공동 완료, 소지 시 회수 수량, 동료 시체 후퇴 드롭, 반출에 따른 공통 장비 강화 설명. | 통합 탐색, 마지막 타격, 직접 반출, 후퇴 시 운반, 이후 출정의 병종 등장으로 대조합니다.방 완료·집결·경로 선택은 행동경로에 둡니다. |
| **행동경로 05·06·07 / 후퇴·도주** | 현장 전달·거점 휴식·외부 퇴장, 회수 보유량 예시와 복수 파티 검증. | 현장 소지와 외부 반출을 구분해 예시·기대값을 대조합니다.후퇴 사유와 도주 확률은 담당 문서에 둡니다. |
| **지도 4\~6항 / 대표 가중치 4·10항** | 개인·공용 지도, 실제 보고, 사건 중복 제거, 시설 이해도 한도·배점. | 파티별 직접 탐색 결과와 공용 좌표를 구분합니다.가중치에는 달성 보상과 기본 보고의 출처, 한도 증가 순서를 전달합니다. |
| **도감 기획 대조 2절 / 연구 10항** | 이전 대조본은 물품을 들 때 회수 수량을 올렸습니다.현행 도감은 실제 반출 보고를 관련 글의 공개 조건에 씁니다. | 이전 대조본의 회수 문구를 검토합니다.도감 등록·본문 공개는 [9-1항](#bookmark=id.tpw2v6aqk8ol), 이번 파티의 임무 종류 공개는 연구가 담당합니다. |
| **성장·네메시스** | 기본 장비·위협별 대응 무장, 네메시스와 유니크의 장비 및 연관 인물 조건. | 인류 누적 반출량으로 병종별 등장 자격을, 위험도로 이후 출정의 상위 병종 비율을 정합니다.개별 사건에는 인류 시체 반출을 전달합니다. |
| **자원·경제 13\~14항** | 부패 삭제·남은 몫 정제·비용 20% 환원은 원문 반영 완료 | 기존 계산을 참조하고 회수 인용문의 반출 시점만 대조합니다. |
| **코어·점령 7\~14항 / 층별 콘텐츠** | 코어 잔해 반출, 점령 필수 시설 완공, 보스와 개별 유물의 전용 결과.[\[13\]](#bookmark=id.j4e4l9pqk8kd) | 이 사건을 일반 회수물과 같은 보상으로 일괄 환산하지 않습니다.전용 임무에 필요한 연결만 해당 문서에서 검토합니다. |

발급 확률식·이동 가중치·도감 글의 상세 기준은 각 담당 문서에서 관리합니다.

## **9-1. 같은 보고를 받는 임무·가중치·도감.**

한 번의 소탕 보고가 여러 시스템에 영향을 줍니다.  
지정종을 한 마리도 보지 못한 특정 소탕 파티가 비지정종 처치로 목표를 채운 경우를 기준으로 담당을 나눕니다.

**9-1-표1. 특정 소탕 한 건에서 각 문서가 정하는 결과**

| 문서 | 프로그래머가 구현할 판단 |
| :---- | :---- |
| **파티 임무 – 달성 결과** | 비지정종 6마리는 목표 수량 3입니다. 첫 단계 성공 보고면 지정종에 추가 이해도 5점을 줍니다. |
| **대표 가중치·연산공식** | 지정종 이해도에 추가분을, 실제 교전·처치에는 기본 배점을 적용합니다.해당 위협의 대응 장비와 대응 병종은 각각의 이해도 조건으로 해금할 수 있습니다. |
| **도감** | 해당 글에 필요한 관찰 보고와 이해도가 모두 있는지 확인합니다.지정종에 대한 새 관찰이 없으면 관찰을 지어내지 않으며, 이전에 받은 관찰이 조건을 충족했다면 해당 글을 열 수 있습니다. |
| **인류 화면·연구** | 허용된 화면에서 공개된 종류와 글을 보여 줍니다.던전 내 대사와 임무 연구가 내부 이해도나 다음 글의 조건을 노출하지 않도록 합니다. |

같은 원칙으로 시설 반출 시 임무는 물품 수량을 넘기고, 가중치는 출처별 배점을 적용합니다.  
생산·자원·연구 시설의 반출 \+10과 방어 건물 반출 \+1은 회수 임무 수량으로는 모두 1개입니다.

## **9-2. 특정 목표의 발급 기준.**

파티 구성 3-3항에서 소탕 중 특정 소탕의 비율은 지정 가능 종 중 가장 큰 기록 위험도 합을 일반 소탕 가능 몬스터 전체의 기록 위험도 합으로 나눈 값입니다. 특정 소탕으로 정해지면 각 후보 종의 합에 비례해 다시 추첨합니다. 두 종의 합이 각각 30·10이면 지정 확률은 75%·25%입니다.

후보가 한 종이면 그 종이 목표입니다. 복수 후보의 기록 위험도 합이 모두 0이면 균등 추첨합니다. 종류 보고가 한 건도 없으면 특정 소탕 후보가 없습니다. 전멸 확인 예외는 일반 소탕에 적용합니다.

추가 논의할 사항은 종류 보고 외에 교전 보고까지 요구할지, 두 파티에 같은 종을 지정할 수 있는지입니다.

일반 탐색은 새 타일 수, 일반 회수는 실제 반출 수를 정합니다. 구체 품목이 있는 유물은 개별 콘텐츠 조건을 따릅니다.

## **9-3. 밸런스와 콘텐츠로 남겨 둔 값.**

탐색 4단계 이후 목표량, 후속 탐색 보상의 순서·수치, 비지정종 처치 보고 감산율, 소탕 2단계 이후 추가 이해도, 첫 상위 병종 이후의 필요 반출량·기존/상위 병종 짝·혼합 비율·공통 위험도 기준을 조정합니다.  
특수 유물의 개별 효과와 네메시스·유니크 장비 승계 조건은 각 콘텐츠에서 정합니다.

# **주석**

번호는 본문의 해당 위치로 돌아갑니다.  
외부 링크로 원문을 연 뒤 표시된 항목 번호를 확인합니다.

[\[1\]](#bookmark=id.dink3grn92l8)  파티 임무는 인류 파티가 이번 출정에서 이루려는 목적이다.  
편성 컨셉과 개인의 현재 행동 대상은 따로 유지한다.  [파티 구성 v0.9, 2-4\~2-8·3-1\~3-3항 및 부록 C](https://drive.google.com/open?id=1fhf0QR9FKO71PgBwbhJMbGvPZZSrsP-m)

[\[2\]](#bookmark=id.98zca0awthmt)  순서도 원본에서 도형과 선을 편집할 수 있습니다.  
편집한 그림은 명세서와 같은 폴더에 GrimArchive\_MissionResults.drawio.png로 내보냅니다.  
Word에서 그림 필드를 업데이트한 뒤에도 이전 그림이 보이면 ‘그림 변경’으로 새 PNG를 선택합니다.  [순서도 원본 편집](https://app.diagrams.net/?mode=google&lang=ko&page-id=mission-outcome#G1dERTi-XOXCRJ1JlFepFGunipa-mqosDs)

[\[3\]](#bookmark=id.s2sigo5g4ixg)  외부 보고는 기록을 보유한 대원이 0층에서 던전 바깥으로 완전히 퇴장하여 그 내용을 전달하는 일이다.  [지도 설계명세서 v0.1, 4\~6·11항](https://drive.google.com/open?id=1kvyqEPvWUFdNAqSDeZdMp40XgdHQ4xko)

[\[4\]](#bookmark=id.4866xfgokrcm)  현장 전달·집결·휴식·귀환의 실행 순서와 추가 활동은 이동 문서에서 판단한다.  
보고받은 기록은 발견자의 사망 뒤에도 전달할 수 있다.  [행동경로 05, 5·7·10항 및 말미 연결표](https://docs.google.com/document/d/1ah1hRzFYmsVrGNiKC8DYlV3tg9eztAbSjK6V1eqNMpk/edit)

[\[5\]](#bookmark=id.w1m2nkj5wdub)  원문에는 공동 임무와 타일·방 두 탐색 유형이 남아 있다.  
이 초안에서 확인할 원문 위치는 2·3·7\~10항이다.  [행동경로 01, 파티 목표와 비전투 목표 선택](https://docs.google.com/document/d/15b1fk34uoS3WAqh_aOy0e-rB8fYe3CvDVmNP4NS5-sQ/edit)

[\[6\]](#bookmark=id.osynispnj84x)  코어·생산·자원·연구 건물의 이해도 합계에 적용하는 한도는 240점에서 시작한다.  
서로 다른 탐색 임무의 첫 완료 보고마다 10점씩 높인다.  [대표 가중치 3종, 4-9항 이해도 총량 한도](https://drive.google.com/open?id=1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl)

[\[7\]](#bookmark=id.4ek7547wprw)  이해도는 인류가 대상에 대해 축적한 지식의 수치다.  
정보의 출처와 중복 병합, 대상별 한도는 대표 가중치에서 정한다.  [대표 가중치 3종, 4·9\~10항](https://drive.google.com/open?id=1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl)  [연산공식 3-1항, 몬스터 처치](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit)

[\[8\]](#bookmark=id.z1bdufvxp2cw)  직업군의 성향과 위협별 대응 장비는 기존 성장 규칙을 쓴다.  
회수 누적량으로 이후 편성에 상위 종류를 넣는 조건은 이 초안의 [5-2항](#bookmark=id.dqn95yn0ldc5)에 있다.  [인간 유닛 성장 구조, 4·6\~8항](https://docs.google.com/document/d/16jjNaLEOfuqfg6MlAEDhFvlZueoxc1TIta2rwGJEAWc/edit)

[\[9\]](#bookmark=id.mzkcudxzpw5q)  정제는 플레이어가 시체 저장·정제시설에서 시체를 자원으로 전환하는 일이다.  
남은 몫의 보상과 시설 파괴 시 소멸은 자원·경제가 담당한다.  [자원·경제 설계명세서 v0.2, 10·13\~14항](https://drive.google.com/open?id=1TqjWUEdLQXfaoFsKkcAbO4wxO7wRUOVv)

[\[10\]](#bookmark=id.j2vpz7vkjlkb)  파티 후퇴·개인 후퇴는 상태 악화에 따른 행동이고, 개인 도주는 정신력 판정으로 확정된다.  
지휘 상실 시 기존 임무 소속이 유지된다.  [후퇴·도주 설계명세서, 0\~3항](https://docs.google.com/document/d/1D1CzLmywYrdkWLHijLsANmKT_rWOzsO5udBDAKZUjUg/edit)

[\[11\]](#bookmark=id.amraa5whssln)  인류 진영 화면을 해금하면 출정 모습을 볼 수 있다.  
후속 출정 정보 연구로 이번 파티의 임무 종류와 연구로 열린 대원 정보를 본다.  [연구와 오브젝트 업그레이드 v0.2, 10항 인류 진영](https://drive.google.com/open?id=1mbLvdiUpAnxHp1bspog4ADJ0XH-pw_sQ)

[\[12\]](#bookmark=id.z0ps8flwdsns)  인류 야전도감은 인류가 관찰해 남긴 글과 증언을 보여 준다.  
해당 종·개체의 보고, 글 공개 기준과 수치 비공개는 도감이 담당한다.  [도감 설계명세서 v0.1, 4\~5항 생환 보고와 대상별 첫 기록](https://docs.google.com/document/d/1Fs7k4slGyOdSNjohJRABwxQL1RCSm8cH/edit)

[\[13\]](#bookmark=id.m4vcfuqjkmcr)  코어 잔해 반출과 점령 시설 완공은 전용 진행 조건이 있다.  
일반 파티의 회수 수량만으로 점령을 판정하지 않는다.  [코어 점령 v0.2, 7\~9·11\~14·18항](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit)

[image1]: <data:image/png;base64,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> "파티의 임무 달성 결과"