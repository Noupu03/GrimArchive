**시스템 기획    /    설계명세서    /    v0.2**

# **연구와 오브젝트 업그레이드**

**연구시설에 몬스터와 자원을 배정하면 유닛을 강화하고 건설·인류 진영 기능을 열 수 있다.**

1\. 연구시설     2\. 트리와 공개     3\. 연구 화면     4\. 예약과 착수     5\. 시설 간 이동  
6\. 중단과 재개     7\. 특화     8\. 유닛과 운영     9\. 시설 강화     10\. 인류 진영  
11\. 저장·데이터     12\. 예약 검증     13\. 효과 검증

# **1\. 연구시설**

**기획의도**   코어방의 건설 자리, 연구에 쓸 자원과 작업자를 어디에 배분할지 선택하게 한다.

**게임에서 첫 코어를 완전 활성화하면 연구시설을 건설할 수 있다.\[1\]**  
플레이어가 코어방에 연구시설을 세우고 연구를 예약한 뒤, 시설 안에서 일할 몬스터를 배정한다.

**1-표1. 연구를 진행할 시설과 적용 범위**

| 구분 | 구현 기준 |
| :---- | :---- |
| **시설 종류** | 공통 연구시설 한 종류가 네 분류의 연구를 취급한다.연구시설마다 별도의 대기 순서와 작업자를 둔다. |
| **건설 위치·수량** | 코어방에 설치하며 같은 층의 모든 코어방을 합산한다.층당 2개는 현재 검토값이며 최종 건설 한도는 콘텐츠 데이터에서 정한다.**\[2\]** |
| **동시 진행** | 한 시설은 연구 한 건을 진행한다.작동 중인 여러 시설은 서로 다른 연구를 동시에 진행할 수 있다. |
| **중복 검사** | 같은 연구의 같은 단계는 현재 플레이 전체에서 한 번만 예약·진행하고 완료 효과도 한 번만 적용한다. |
| **시설의 가동** | 담당 코어·설치 상태와 시설 안에서 일할 수 있는 작업자를 확인한다.작업자의 인원과 몸체 크기 자격은 시설 데이터에서 읽는다.**\[3\]** |

여러 코어방이 있는 층에서도 연구시설 수량은 층 하나의 한도를 사용한다.

**종류별 강화\[4\]**는 해당 종류의 기존 개체와 앞으로 생산할 개체에 적용한다.  
**개별 업그레이드\[5\]**와 **개체 진화\[6\]**는 자격을 갖춘 시설이나 유닛 한 개를 선택해 지시한다.

# **2\. 연구 트리와 공개 조건**

**기획의도**   지금 획득한 콘텐츠에서 어떤 성장이 가능한지 보여 주고, 다음 층의 문명과 미발견 종류는 발견하는 순간에 소개한다.

연구 창은 **공통 연구**와 **현재 층의 문명별 연구**를 구분한다.  
각각 유닛, 건물·함정, 운영·경제, 인류 진영으로 연구를 나눈다.

**2-표1. 연구를 열람하고 예약할 수 있는 층**

| 연구 | 열람·예약·수행 | 선행 관계 |
| :---- | :---- | :---- |
| **공통 연구** | 어느 층의 연구시설에서도 같은 목록·연구 상태를 열람하고 예약한다. | 공통 연구 안에서 선행 관계를 정한다. |
| **문명별 연구** | 해당 문명의 층에서만 열람·예약·수행한다.문명의 첫 연구가 공개되면 문명명을 표시한다. | 공통 연구와 같은 문명의 연구를 선행으로 둘 수 있다.다른 문명의 연구는 필수 선행으로 쓰지 않는다. |

실행 가능한 층과 완료 효과의 대상은 각각 설정한다.  
공통 효과를 낼 때는 대상 종류·작업을 명시한다.

## **2-1. 발견과 선행 단계**

일반 몬스터는 해당 처치 조건으로, 시설은 관련 방 클리어로 종류를 획득한다.**\[7\]**  
종류를 획득하면 그 종류와 연결된 연구를 목록에 공개한다.  
아직 공개할 수 없는 연구는 이름·효과·해금 조건을 마우스를 올려도 보여 주지 않는다.

공개된 항목은 충족한 선행과 남은 선행을 구분한다.  
1단계가 예약·진행 중이어도 완료 전에는 2단계를 예약할 수 없다.**\[8\]**  
예를 들어 2단계를 누르면 “체력 1단계 연구를 먼저 완료해야 합니다.”라고 알린다.  
2단계 예약과 비용 선점은 발생하지 않는다.

**2-1-표1. 선행조건 조합**

| 조건 | 예약할 수 있는 시점 |
| :---- | :---- |
| **모두 완료** | 지정한 연구를 전부 완료했을 때. |
| **하나 이상 완료** | 지정한 연구 중 하나 이상을 완료했을 때. |
| **조합** | 예를 들어 공통 선행 한 건을 완료하고, 지정한 특화 둘 중 하나도 완료했을 때. |

모든 연구에는 마지막 단계가 있다.  
콘텐츠 입력 때 순환 연결과 양쪽 특화를 모두 요구해 도달할 수 없는 조건을 검사한다.

# **3\. 연구 화면과 입력**

**기획의도**   연구 카드만 보고 효과와 담당 시설을 파악하고, 다른 시설의 예약을 실수로 조작하지 않게 한다.

연구시설을 선택한 뒤 시설 옆 행동 메뉴의 **\[연구\]**를 누른다.  
창을 열기 전의 게임 시간·배속·일시정지를 유지한다.

## **3-1. 트리와 시설 선택**

창 상단에서 네 분류를 고른다.  
가로로 배치한 연구 상자를 선행 관계에 따라 선으로 잇는다.  
플레이어는 완료한 연구와 남은 공개 연구를 같은 트리에서 확인한다.  
연구시설을 전환하면 층·카메라와 다음에 예약할 시설이 함께 바뀐다.

**3-1-표1. 연구 카드와 시설 대기열**

| 상태·입력 | 항상 보이는 정보 또는 입력 결과 |
| :---- | :---- |
| **미공개** | 항목 세부가 보이지 않는다.마우스 오버나 선행 연결로 미발견 연구의 내용을 먼저 드러내지 않는다. |
| **새로 공개** | 연구 이름 옆에 작은 점을 붙인다.실제 화면에 보인 뒤 창을 닫으면 그 점을 지운다.스크롤 밖 항목의 점은 유지한다. |
| **공개·예약 가능** | 마우스를 올리면 효과·대상·비용·선행조건·실행 층·반대 특화를 본다.누르면 현재 선택한 연구시설의 대기열에 등록한다. |
| **이미 예약·진행** | 카드에 “연구시설 2 · 대기 2”처럼 시설 번호와 순서를 상시 표시한다.진행 중인 카드는 “연구 진행중”과 실제 완료 작업량에 비례한 게이지를 표시한다. |
| **가동 대기·중단** | 작업자 부재·코어 정지·수리 등 현재 가동을 막는 이유를 표시한다.실제로 다시 진행할 수 있을 때부터 게이지가 오른다. |
| **완료** | 카드에 완료 상태, 바뀐 점과 실제 사용 위치를 짧게 표시한다.기능 이용은 해당 화면의 기존 조작을 사용한다. |

시설 번호는 층이 달라도 서로 구별된다.  
카드의 시설·순서는 마우스를 올리지 않아도 읽을 수 있으며 방 위치를 이름 앞에 붙이지 않는다.

새 표시의 확인 상태는 공통 연구라면 전 층에서 공유하고, 문명별 연구라면 해당 문명의 연구시설에서 공유한다.  
다른 화면을 보고 있어도 연구는 현재 가동 조건에 따라 진행한다.  
완료 팝업이나 강제 화면 전환은 발생하지 않는다.

# **4\. 연구 예약과 실제 착수**

**기획의도**   미리 맡긴 연구의 자원을 확보하고, 연구 작업을 실제로 수행할 때 비용을 지불하게 한다.

연구를 누르면 **공개·층·선행 완료·배타·중복·사용 가능 자원**을 검사한다.  
모든 등록 조건을 통과하면 선택한 시설의 대기열에 넣고 필요한 자원을 선점한다.**\[9\]**

**4-순서도1. 공개된 연구를 예약하고 시작하는 조건**

![연구를 예약한 시설에서 실제로 시작하는 조건][image1]

[\[원본 편집\]](https://app.diagrams.net/#G1Q_OPCYTqZkFhZq-BugUMRdvu87p52npX)  [\[순서도 반영\]](http://update-diagrams.html)   그림은 선행 단계와 가동 조건의 분기다.  
층·중복·배타·자원도 등록할 때 함께 검사한다.

묶음의 diagrams 폴더에 수정한 원본을 같은 이름으로 저장한 뒤 \[순서도 반영\]을 누른다.

## **4-1. 비용 처리**

자원별 사용 가능량은 **현재 보유량 − 미시작 예약에 묶인 합계**다.  
등록 시 해당 자원별 비용을 확보하며 부족하면 필요한 양과 사용 가능한 양을 안내한다.  
예약 때 확보한 금액은 보유량에서 바로 차감하지 않는다.

시설 대기열의 맨 앞 항목이 착수 조건을 충족하면 선점을 풀고 실제 비용을 한 번 지불한다.  
해당 비용에 할인이 있으면 자원별로 합산한 할인율을 적용하고 최종 금액을 한 번 올림한다.  
대기 중 추가로 적용된 할인이 있으면 착수 때 실제 금액을 계산하고 차액을 풀어 준다.**\[10\]**

## **4-2. 작업자와 가동**

연구시설에 배정한 몬스터가 내부에 들어와 작업할 수 있어야 한다.  
앞 항목이 조건을 기다리면 뒤 항목이 자동으로 추월하지 않는다.  
한 연구가 끝나면 같은 시설이 자기 대기열의 다음 항목을 검사한다.  
다른 시설은 자기 순서를 따로 처리한다.

# **5\. 예약 이동과 코어 점령**

**기획의도**   시설 간 연구 계획을 옮기되, 이미 끝냈거나 확보한 연구와 점령지의 시야를 그대로 존중한다.

시설별 대기열에서 순서를 바꿀 수 있다.  
**\[예약 옮기기\]**는 아직 실제로 시작하지 않은 예약 한 건을 다른 연구시설로 보낸다.

**5-표1. 예약을 옮길 때 바뀌는 기록**

| 항목 | 결과 |
| :---- | :---- |
| **출발·도착 시설** | 원래 대기열에서 제거하고 대상 시설의 대기열 맨 뒤에 한 번만 추가한다.대상 시설이 해당 연구를 예약할 수 있어야 한다. |
| **층 범위** | 공통 연구는 다른 층까지 옮길 수 있다.문명별 연구는 해당 층 안에 있는 시설로만 옮길 수 있다. |
| **자원·우선순위** | 기존 선점을 한 번만 유지하고 최초 예약 순서를 보존한다.대상 시설에서 실제로 착수할 차례는 새로 들어간 대기열 순서를 따른다. |
| **원래 예약 취소** | 미시작 예약을 취소하면 그 선점을 풀어 즉시 다시 쓸 수 있게 한다.취소한 후 다시 등록하면 최초 예약 순서는 새 등록 시점으로 잡는다. |

시설 전환은 카메라와 입력 대상을 바꾸는 조작이다.  
건물 자체의 운반은 건설 명세의 시설 이동 규칙을 따른다.

## **5-1. 확보 방과 점령 구역**

**담당 코어만 파괴된 확보 방**에서는 연구를 예약하고 비용을 선점할 수 있다.  
실제 연구는 멈추며, 기존 내부 작업자는 배정을 유지한 채 퇴장하거나 출구에서 대기한다.  
코어 수복 후 작업자의 복귀·내부 작업·시설 상태를 검사한 뒤 진행한다.**\[11\]**

**인류 장치가 결합된 점령 구역**에서는 기존 시야 규칙을 따른다.  
아군 몬스터가 있는 방과 직접 인접하지 않은 방의 현재 시설 상태는 원격으로 볼 수 없다.  
점령 전 등록한 미시작 예약은 시설이 남아 있으면 다른 연구시설에서 취소하거나 허용된 시설로 옮길 수 있다.**\[12\]**

시설 자체가 파괴·철거된 경우에는 §6의 시설 손실 정산을 적용한다.  
연구시설의 물리적 이동은 같은 층 안에서만 가능하며, 분해·운반·재설치 중 편집 가능 범위는 건설 명세 §2-6을 따른다.

# **6\. 중단·취소와 재개**

**기획의도**   작업자를 다른 곳에 보내거나 시설을 잃어도 이미 쌓은 연구 진척을 다시 활용하게 한다.

진척은 현재 플레이의 해당 연구·단계에 보존한다.  
시설이 멈춘 이유와 실제 지불액의 환급 여부를 확인한 뒤 재개한다.**\[13\]**

**6-순서도1. 중단된 연구의 재개 비용**

![연구 중단 원인과 지불액에 따른 재개 비용][image2]

[\[원본 편집\]](https://app.diagrams.net/#G1Qn9Yc66ZKlCN-yz5fctTT8bcZaJN76_j)  [\[순서도 반영\]](http://update-diagrams.html)   시작한 연구는 지불액 환급 여부를 확인한다.  
미시작 예약은 아래 표의 사건별 기준으로 선점을 유지하거나 해제한다.

**6-표1. 멈춘 원인에 따른 대기열과 비용**

| 사건 | 진척·대기열 | 비용·재개 |
| :---- | :---- | :---- |
| **작업자 이탈·코어 정지·수리** | 진척과 순서를 보존하고 이유를 표시한다. | 지불 상태를 보존한다.가동·선행·배타 조건 회복 후 이어서 진행한다. |
| **직접 취소** | 대기열에서 제거하며 이미 쌓은 진척은 남긴다. | 미시작은 선점 해제, 착수 후는 실제 지불액을 환급한다.재등록 시 현재 비용을 확보하고 재개 때 지불한다. |
| **시설 파괴·철거 완료** | 미시작 예약은 해제한다.착수한 연구의 진척·지불은 보존한다. | 미시작 선점은 해제한다.가능한 시설의 같은 연구 카드에서 진척·지불을 확인하고 추가 지불 없이 재개한다. |
| **시설 이동·순서 변경** | 시작 연구의 진척·지불을 보존한다.시설 재설치 후 가동 조건을 검사한다. | 실제 지불한 비용은 이동·순서 변경만으로 다시 차감하지 않는다. |

완료와 직접 취소가 같은 순간이면 완료 효과를 적용하고 환급하지 않는다.

손상된 시설의 연구 속도 계수는 0.5 \+ 0.5 × 남은 체력 비율이다.  
체력 60%면 정상 속도의 80%다.**\[14\]**

# **7\. 특화 연구**

**기획의도**   운용 방식이 실제로 갈리는 문명에서 한쪽 성장 방향을 선택하고, 완료 전에 선택을 바꿀 수 있게 한다.

서로 배타적인 특화**\[15\]**는 시작 전 양쪽을 예약할 수 있다.  
모든 층·연구시설이 같은 배타 관계를 검사하며, 특화를 실제로 시작하면 반대편을 차단한다.

**7-순서도1. 서로 반대되는 특화의 첫 착수**

![서로 반대되는 특화가 예약된 상황에서 착수할 연구를 결정하는 순서][image3]

[\[원본 편집\]](https://app.diagrams.net/#G1VbNSvpnOnFwhudU_rR3BQwSLKXs8rRIV)  [\[순서도 반영\]](http://update-diagrams.html)   두 예약이 각각 해당 시설의 맨 앞에서 착수할 수 있는 순간을 비교한다.

**시작**   먼저 실제로 시작할 수 있는 특화가 진행된다.  
정확히 같은 순간이면 플레이어가 최초에 먼저 예약한 쪽을 시작한다.  
시설을 옮긴 예약은 원래 예약 순서를 유지하고, 취소 후 다시 등록하면 새 예약 순서를 사용한다.

**반대 예약**   반대 특화의 미시작 예약을 취소하고 그 선점을 풀어 준다.  
연결된 후속 예약도 차단된 특화를 반드시 거쳐야 하는지 확인한다.  
다른 선행 경로가 남은 공통 후속은 유지한다.  
미완료 필수 단계를 우회해 후속 단계를 예약할 수는 없다.

**중단·재개**   특화를 중단하거나 직접 취소하면 반대편의 임시 차단을 푼다.  
자동 취소한 예약은 플레이어가 다시 등록한다.  
재개 시 반대 특화의 진행·완료 여부와 지불 상태를 다시 검사한다.  
게임 전체 일시정지는 연구 중단으로 세지 않는다.

**완료**   반대편을 현재 플레이에서 영구 차단하고, 반대 특화의 미환급 실제 지불액을 한 번 돌려준다.

**문명 기록**   관련 연구를 완료하면 그 문명의 기존 기록이 공개된다.  
같은 배타 묶음은 어느 특화를 완료해도 연결된 공통 기록을 연다.  
컨셉 완료 대상인 기록은 타이틀 수집에서 한 건으로 센다.**\[16\]**

# **8\. 연구 종류와 완료 효과**

**기획의도**   어떤 유닛의 수치가 바뀌고 어느 화면에 명령이 생기는지 알 수 있게 한다.

완료한 연구는 연구시설을 잃어도 현재 플레이에 남는다.  
연구마다 적용할 종류·형태·작업·층과 기존·이후 대상의 범위를 정한다.

**8-표1. 연구 네 분류의 콘텐츠와 적용 단위**

| 분류 | 설계할 내용 | 완료 결과 |
| :---- | :---- | :---- |
| **유닛** | 종류별 능력치, 기존 스킬·특성, 역할별 작업 특화. | 지정 종류의 현재·이후 아군 개체에 적용한다.능력치와 스킬·특성은 별도 항목으로 작성한다. |
| **건물·함정** | 개별 업그레이드 단계 해금, 최대 건설 수량 증가. | 개별 시설의 명령을 열거나, 건설 화면의 해당 종류 한도를 올린다. |
| **운영·경제** | 대상 작업의 속도·산출량·비용. | 모든 층의 지정 작업에 §8-2의 시점부터 적용한다. |
| **인류 진영** | 진영 화면, 기본 야전도감, 지도·출정 정보, 인류 방해. | 플레이어가 이용할 화면·정보·행동을 연다.대원별 정보는 §10의 공개 범위를 따른다. |

연구 속도·연구 비용을 개선하는 연구는 유닛 작업 특화에도 두지 않는다.  
기존 작업자 특성·진화와 시설 손상은 연구 속도에 반영한다.

## **8-1. 유닛 체력과 진화 형태**

종류 공통 연구는 진화 후에도 이어받고, 스킬 연구는 지정한 스킬·진화 형태에 적용한다.  
최대 체력 연구는 완료 순간 살아 있는 대상에게 전투 중에도 적용한다.  
**최대·현재 체력을 같은 증가량만큼** 올린다.**\[17\]**

동시에 발생하면 **연구 효과 → 최종 피해 차감 → 사망 판정** 순서로 처리한다.**\[18\]**  
예를 들어 10/100에서 연구 \+20과 피해 10을 적용하면 20/120으로 생존한다.  
사망한 개체는 제외한다.

## **8-2. 진행 중인 작업**

속도·산출량 개선은 연구 완료 후 진행한 작업과 그 작업의 산출분에 적용한다.  
할인은 실제 지불 시 적용하며 이미 지불한 금액은 유지한다.  
시체 저장·정제시설에서는 시체가 원래 지급하는 생명 에너지·영혼 파편의 양만 늘어난다.

# **9\. 건물·함정의 성장**

**기획의도**   더 많이 지을지, 특정 시설 하나에 비용을 들여 강화할지 서로 다른 투자가 되게 한다.

수량 증가 연구는 조건에 맞는 종류의 건설 한도를 높인다.  
개별 강화 자격을 얻으면 플레이어가 대상 시설을 직접 선택하고 그 시설의 업그레이드 명령을 내린다.

**9-표1. 최대 건설 수량 증가 연구의 범위**

| 묶음 | 적용 대상과 시점 |
| :---- | :---- |
| **생산·운영시설** | 생명 에너지 생산시설, 시체 저장·정제시설, 몬스터 생산시설.영혼 파편 전용 상시 생산시설은 두지 않는다. |
| **방어시설** | 기본 최대 건설 수량이 있는 방어 건물과 함정. |
| **획득과 층** | 묶음 안에서 처음 종류를 획득하면 관련 연구가 나타난다.완료 효과는 그 시설을 지을 수 있는 현재·이후 층과, 나중에 획득한 대상 종류에도 적용한다. |
| **한도와 예외** | 두 묶음은 기본적으로 서로 배타적이지 않다.종류별로 층 한도를 계산하고 연구시설 자체는 수량 증가 대상에서 제외한다. |

건설 UI는 현재 층의 현재 수량/최대 수량을 표시한다.  
계획 확정 때부터 하나로 세며 분해·운반 중에는 같은 시설 한 개로 유지한다.

## **9-1. 개별 오브젝트 업그레이드**

종류·단계·방의 권한을 충족하면 손상된 시설에도 강화 명령을 내릴 수 있다.  
명령 시 비용을 선점하고 현장 착수 시 지불한다.  
작업자 접근 중에는 기존 가동을 유지한다.  
실제 현장 강화 중에는 가동을 멈추고 내부 배정·대기열·지불 상태를 보존한다.  
작업자가 전부 이탈하거나 작업이 끝나면 가동 조건을 다시 검사한다.

완료한 해당 시설은 **기존 체력 비율**을 새 최대 체력에 적용한다.  
예를 들어 40/100에서 최대 체력 200으로 강화하면 80/200이 된다.  
직접 취소하면 강화 비용을 환급하고 기존 시설을 유지한다.  
강화 중 시설이 파괴되면 그 강화 비용은 환급하지 않는다.

신규 건설·파괴 후 재건축은 기본 개별 단계로 시작한다.  
같은 층에서 기존 시설을 옮기면 해당 시설의 상태를 보존한다.  
개별 강화로 점유 크기·작업자 몸체 자격·생산 가능 몸체 크기를 바꾸지 않는다.  
문 크기는 건설의 문 확장 공사로 다룬다.

# **10\. 인류 진영**

**기획의도**   플레이어가 다음 출정을 직접 관찰하고, 필요한 정보 열람과 방해 기능에 연구를 투자하게 한다.

첫 코어 완전 활성화로 인류 진영 화면 해금 연구를 선택할 수 있다.  
완료하면 층 전환 메뉴에서 인류 진영을 열어 기본 야전도감과 출정 대원의 외형·인원을 확인한다.**\[19\]**

**10-표1. 연구와 실제 이용 위치**

| 연구로 열리는 기능 | 이용 방법과 공개 시점 |
| :---- | :---- |
| **기본 야전도감** | 인류 측은 연구 전에도 학습하고 생환 보고를 쌓는다.화면 해금 뒤에는 현 회차에서 이미 공개 조건을 채운 기록부터 읽는다.**\[20\]** |
| **인류 지도** | 기본 접근 이후 지도 열람 연구를 선택한다.인류가 수집·보고한 공용 지도를 인류 진영의 지도에서 본다. |
| **출정·장비·병종 정보** | 기본 접근 이후 출정 관련 정보 연구를 선택한다.지도 연구와 선택 순서는 자유다.이번 출정 파티의 임무 종류와, 대원 클릭 시 그 대원의 장비·병종 등 열린 항목을 확인한다. |
| **연구 완료와 성문** | 연구 완료 순간 성문 앞에 보이는 대원부터 클릭해 확인한다.이미 전원 떠났다면 다음 출정부터 확인한다.다른 화면을 보는 동안에도 출정은 진행한다.**\[21\]** |

플레이어가 기본으로 보는 인류 도감과 인류가 작성하는 야전도감은 별도다.  
이번 출정에 없는 전력이나 인류 전체 장비·병종 목록은 제공하지 않는다.

## **10-1. 인류 방해**

기능을 연구한 뒤 **다음 웨이브가 출정하기 전에** 인류 진영에서 한 종류를 사용한다.  
다음 웨이브 전체에 최대 한 번이다.  
도착 지연은 해당 파티의 이동시간을 늘린다.  
체력 약화·정신력 교란은 성문을 떠난 뒤 던전에 도착하기 전 이동 중에 적용한다.

체력 또는 정신력이 가득 찬 대상의 해당 값을 정해진 비율로 낮춘다.  
이번 설계에서는 출전 대원을 제거하지 않는다.  
도착 지연량·감소율·비용·사건 연출은 후속 밸런싱 및 컨셉 작업에서 채운다.

# **11\. 저장과 콘텐츠 입력**

**기획의도**   이어 하기에서 작업 상태와 자원 사용을 그대로 복원하고, 개별 문명에 맞춰 연구를 추가할 수 있게 한다.

연구 기록은 현재 플레이, 연구시설, 개별 대상에 나누어 보존한다.  
불러온 시점의 값을 복원한 뒤 실제로 발생하는 다음 사건부터 갱신한다.

**11-표1. 이어 하기에서 복원할 기록**

| 범위 | 데이터와 복원 결과 |
| :---- | :---- |
| **현재 플레이** | 연구·단계별 발견·완료·진척, 실제 지불액·환급 상태, 배타 묶음 선택, 공개한 문명 기록.새 점의 확인 상태는 공통/해당 문명 범위로 복원한다. |
| **연구시설과 예약** | 시설 번호·층·담당 코어·작업자, 현재 연구·대기 순서·선점·중단 사유, 최초 예약 순서.옮긴 예약도 최초 순서를 복원해 동시 착수 결과를 유지한다. |
| **유닛·개별 시설** | 현재·최대 체력, 이미 적용된 종류별 효과, 시설별 개별 강화 단계와 상태.복원 시 체력 증가나 환급을 다시 더하지 않는다. |
| **회차·타이틀** | 이어 하기는 저장 지점의 연구를 복원한다.새 게임은 새 연구 상태와 인류 학습 상태로 시작한다.기존 타이틀 수집 대상 기록은 회차 밖의 수집 규칙으로 열람한다. |

완료 효과·영구 차단·환급을 각각 한 번만 반영한다.  
시설 재건축이나 저장 불러오기로 지불·효과를 중복 처리하지 않는다.

## **11-1. 연구 항목 한 건의 작성 양식**

**11-1-표1. 콘텐츠에서 채울 값**

| 항목 | 작성 내용 |
| :---- | :---- |
| **정체·공개** | 연구·단계 식별자, 표시명, 공통/문명, 네 분류, 공개 조건, 적용할 층·종류, 최종 단계. |
| **선행·특화** | 모두/하나 이상 선행 묶음, 반대 특화, 대체 경로, 관련 문명 기록. |
| **비용·작업** | 자원 종류별 비용, 필요 작업량, 맡을 수 있는 시설과 작업자의 자격. |
| **결과·표시** | 직접 효과 또는 행동 자격, 대상 종류·형태·스킬·작업, 적용 시점·값, 완료 뒤 이용 위치 및 카드 설명. |

미정 값은 미정으로 유지한다.  
빈 비용·작업량을 무료·즉시 완료로 해석하지 않는다.**\[22\]**

# **12\. 검증 사례**

**기획의도**   플레이어의 조작 뒤 대기 순서·정보·자원·효과가 예상한 대로 바뀌는지 확인한다.

아래 수치는 판정 확인용 예시다.  
각 사례의 시작 상태를 준비한 뒤 입력·사건이 끝난 시점의 관찰 결과를 비교한다.

**12-표1. 공개·작업·예약의 검증**

| 사례 / 시작 상태 | 입력 또는 사건 | 기대 결과 |
| :---- | :---- | :---- |
| **1\. 발견과 새 표시****미획득 종류와 두 시설** | 종류 획득 전후 트리 열기.새 항목 일부만 보고 닫은 뒤 다른 시설에서 다시 열기. | 획득 전에는 마우스로도 내용이 새지 않는다.본 공통 항목의 점만 지워지고 스크롤 밖 항목에는 남는다. |
| **2\. 선행과 작업자****1단계 미완료·2단계 공개** | 1단계 예약 중·진행 중에 각각 2단계를 누른 뒤 1단계를 완료한다.빈 시설에 2단계를 예약하고 작업자를 입장시킨다. | 완료 전에는 선행 이름 안내, 2단계 예약·추가 선점 0\.완료 후 등록과 선점이 한 번 생기고 내부 작업자가 들어온 뒤 한 번 지불한다. |
| **3\. 점령 전 예약****시설 ①에 미시작 연구** | 코어만 파괴된 경우와 인류 장치로 점령된 경우를 비교한다.점령 후 시설 ②에서 기존 예약을 취소하거나 옮긴다. | 확보 방에서는 수복 전에도 예약 가능.점령 후 취소하면 선점 해제, 옮기면 대상 맨 뒤 한 건·같은 선점 총액.문명별 타 층 이동과 숨은 시설 상태 열람은 차단된다. |
| **4\. 특화 동시 착수****② 먼저, ① 나중 예약** | 두 시설에서 동시에 작업 가능하게 한다.② 예약을 ③으로 옮기고 저장·복원한 경우, 취소 후 재등록한 경우도 비교한다. | 처음에는 ②, 이동 후에는 ③의 특화가 시작된다.취소 후 재등록했다면 ①이 먼저다.반대편 예약의 선점은 한 번만 풀린다. |

1\~4번은 개인 시설의 순서와 플레이 전체에서 공유하는 상태를 함께 검사한다.

## **12-1. 중단과 비용**

비용 100을 지불한 연구가 60%일 때 직접 취소하면 실제 지불액 100을 환급하고 진척 60%를 보존한다.  
같은 상태에서 시설이 파괴되면 지불과 진척을 보존한다.  
조건에 맞는 새 시설에서 직접 지정하면 추가 결제 없이 60%부터 이어진다.

특화를 중단하면 반대 선택이 열리고 자동 취소했던 예약은 다시 등록해야 한다.  
반대편에 미환급 실제 지불액이 남은 채 특화를 완료한 뒤 저장·복원하면 차단·환급은 각각 한 번만 남아야 한다.

# **13\. 효과와 연계 검증**

**기획의도**   시설 전체에 적용되는 변화와 개별 대상의 결과를 나누어 비교해 잘못된 소급 적용을 찾는다.

효과 확인은 완료 순간부터 실제 이용 화면까지 이어서 실시한다.  
아래 표는 출정과 전투의 두 공통 판정을 포함한다.

**13-표1. 출정·전투·시설 효과의 검증**

| 시작 상태와 사건 | 기대 결과 |
| :---- | :---- |
| **5\. 성문 앞 세 대원 중 한 명이 떠났을 때 장비·병종 연구 완료.전원 퇴장 후 완료한 경우도 비교.** | 남은 두 대원만 클릭해 열린 정보를 확인한다.전원이 떠난 뒤에는 다음 출정부터 확인한다.이미 공개 조건을 채운 생환 보고는 기본 야전도감 해금 뒤 읽는다. |
| **6\. 체력 10/100에서 같은 순간 최대 체력 \+20 연구와 최종 피해가 적용됨.** | 피해 10이면 30/120에서 10을 차감해 20/120 생존.피해 30이면 체력 0으로 사망.이미 사망한 대상은 제외한다. |
| **7\. 같은 종류 시설 둘 중 체력 40/100인 한 개만 최대 200으로 강화.이후 파괴·재건축.** | 완료한 시설만 80/200. 다른 시설은 기존 단계, 재건축한 시설은 기본 단계.강화 자격은 보존한다. |
| **8\. 한도 연구 완료 뒤 해당 묶음의 다른 시설 종류와 새 층을 획득.** | 건설 가능한 각 층에서 해당 종류의 최대 수량이 오른다.각 종류의 한도는 별도로 유지하고 연구시설 한도는 그대로다. |
| **9\. 체력 60% 연구시설에서 작업 중 수리 시작·완료.** | 손상 상태의 연구 속도는 정상의 80%. 실제 수리 중에는 멈추고 끝난 뒤 가동 조건을 확인한다.최종 효과 크기는 같다. |
| **10\. 다음 웨이브 출정 전에 방해 한 종류를 사용하고 다른 종류를 다시 시도.** | 그 웨이브의 방해는 한 번만 적용한다.해당 대원에게 출정 이후 이동 도중 지정 효과가 발생하고 인원은 유지된다. |

검증에서 같은 연구를 다시 통과시키기 위한 불러오기는 저장값을 복원한다.  
비용·체력·문명 기록을 추가로 지급하는 사건으로 처리하지 않는다.

## **13-1. 다른 문서와 맞출 위치**

자원경제 §15의 이전 ‘선행 예약 중 후속 예약 가능’ 문구는 이 명세 §2-1의 필수 선행 완료 기준에 맞춘다.  
전투연산공식 §5에는 §8-1의 연구 우선 판정을, 인류 화면에는 §10의 성문 클릭 범위를 연결한다.  
개별 연구명·비용·시간·효과 수치와 실제 층별 콘텐츠는 후속 기획에서 채운다.

# **주석**

\[1\]  첫 코어의 완전 활성화로 건설이 열리는 연구 전용 건물이다.  
코어방에 설치한다.  
[코어·점령 설계명세서 §2\~4 · 성장 해금과 코어 담당 구역](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.y9tcjq8drmcw)     본문 복귀

\[2\]  같은 층에서 종류별 한도를 계산하며 연구시설은 그 층의 모든 코어방을 합산한다.  
[건설 설계명세서 §2-1-1 · 층별 건설 수량](https://docs.google.com/document/d/1fPd2wNXvqMrRTzNwjHmBT5bT9geQbpQhBaxvqgdRym4/edit?tab=t.0#heading=h.4zaovvtkibx)     본문 복귀

\[3\]  연구는 시설 안의 작업자가 수행하며, 인원·몸체 크기 조건은 시설 데이터에서 정한다.  
[자원경제 설계명세서 §15 · 연구 해금과 대기열](https://docs.google.com/document/d/1TqjWUEdLQXfaoFsKkcAbO4wxO7wRUOVv/edit#bookmark=id.m8s7yakt5xm8)     본문 복귀

\[4\]  종류별 강화는 그 종류의 기존 개체와 이후 생산할 개체에 공통 적용하는 성장이다.  
[유닛생산 설계명세서 §5 · 출현 개체의 상태](https://drive.google.com/file/d/1aaX36HdhPkTsDWrhicgb8RrtI7zaGGx2)     본문 복귀

\[5\]  플레이어가 자격을 연 뒤 선택한 시설 한 개에 별도 비용과 현장 작업을 들여 적용하는 강화다.  
[건설 설계명세서 §2-5 · 시설 변경과 강화](https://docs.google.com/document/d/1fPd2wNXvqMrRTzNwjHmBT5bT9geQbpQhBaxvqgdRym4/edit?tab=t.0#heading=h.vsxhewo8cjwp)     본문 복귀

\[6\]  진화 조건을 갖춘 유닛 한 개에 플레이어가 직접 지시하는 성장이다.  
[몬스터 진화 분기 및 단계 구조 §2·§5 · 조건과 시작](https://drive.google.com/file/d/1o4atzcX1StMszBqID8vBec20SEmh-TDf)     본문 복귀

\[7\]  몬스터 종류는 해당 처치 조건으로, 시설 종류는 관련 방을 클리어해 획득한다.  
[유닛생산 설계명세서 §2 · 생산 가능한 종류와 시설 획득](https://drive.google.com/file/d/1aaX36HdhPkTsDWrhicgb8RrtI7zaGGx2)     본문 복귀

\[8\]  필수 선행 단계가 미완료면 그 이름을 안내한다.  
후속 단계의 예약이나 자원 선점은 발생하지 않는다.  
연구 명세 누락 검토 §1 · 확정된 단계 연구 예약 조건   관련 규칙 §2-1     본문 복귀

\[9\]  선점은 예약 비용만큼 자원을 확보하여 다른 명령에서 사용하지 못하게 하는 처리다.  
[자원경제 설계명세서 §3 · 비용 선점과 자원 표시](https://docs.google.com/document/d/1TqjWUEdLQXfaoFsKkcAbO4wxO7wRUOVv/edit#bookmark=id.vupluuxzr5ma)     본문 복귀

\[10\]  진행 중 작업의 산출량은 작업 기여분에 따라 계산하고 비용 효과는 실제 결제 시점에서 처리한다.  
[자원경제 설계명세서 §3·§6-1·§15\~16 · 비용과 산출량](https://docs.google.com/document/d/1TqjWUEdLQXfaoFsKkcAbO4wxO7wRUOVv/edit#bookmark=id.hhhsfeyv5i1)     본문 복귀

\[11\]  코어만 파괴된 확보 방에서는 연구 예약이 가능하다.  
실제 가동은 코어 수복과 작업자 등 가동 조건을 확인한다.  
[코어·점령 설계명세서 §4-1·§5 · 정지와 감시](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.q6vdgvm39vx5)     본문 복귀

# **주석 (계속)**

\[12\]  점령 전에 건 미시작 예약은 다른 시설에서 취소·이동할 수 있다.  
구역의 현재 상태는 코어 시야 규칙을 따른다.  
연구 명세 누락 검토 §1 · 점령 전 예약의 취소와 이동   관련 규칙 §5-1     본문 복귀

\[13\]  중단해도 진척을 보존한다.  
재개 시 추가 지불 여부는 실제 지불액을 환급받았는지에 따라 갈린다.  
[자원경제 설계명세서 §15 · 사건별 연구비 정산](https://docs.google.com/document/d/1TqjWUEdLQXfaoFsKkcAbO4wxO7wRUOVv/edit#bookmark=id.m8s7yakt5xm8)     본문 복귀

\[14\]  시설 손상은 남은 HP 비율에 따라 가동 속도에 반영한다.  
수리 중의 가동은 건설 규칙을 따른다.  
[건설 설계명세서 §1-6·§2-3·§2-4 · 내부 작업·수리·손상](https://docs.google.com/document/d/1fPd2wNXvqMrRTzNwjHmBT5bT9geQbpQhBaxvqgdRym4/edit?tab=t.0#heading=h.gaod994n9g6k)     본문 복귀

\[15\]  서로 반대되는 특화는 한쪽이 연구 중이면 다른 쪽이 차단되고, 완료하면 현재 플레이의 선택이 확정된다.  
연구 명세 누락 검토 §1 · 확정된 특화 연구의 착수 순서   관련 규칙 §7     본문 복귀

\[16\]  컨셉 완료에 속하는 문명 기록은 기록 하나로 집계한다.  
타이틀 수집과 이번 회차의 실제 연구 상태를 구분한다.  
[완성판 목표 플레이 루프 · 컨셉 완료와 기록 수집](https://docs.google.com/document/d/1mGhB1siJN57qub4BcjY67FzHOJps_XGHZG54rNovC-Y/edit?usp=drivesdk)     본문 복귀

\[17\]  최대 체력 증가 연구와 최종 피해가 동시에 적용되면 연구를 먼저 반영하고 피해와 생사를 판정한다.  
연구 명세 누락 검토 §2 · 최대 체력 연구와 피해의 처리 순서   관련 규칙 §8-1     본문 복귀

\[18\]  최종 HP 피해를 차감한 결과가 0 이하면 체력을 0으로 두고 사망을 판정한다.  
[전투연산공식 §5 · 최종 처리 공식](https://docs.google.com/document/d/1ZUev6mxDPGroUtAamKxxYrx6iWZ_aaEG/edit?usp=drivesdk&ouid=116995224614136407967&rtpof=true&sd=true)     본문 복귀

\[19\]  출정 장면은 플레이어의 화면 전환과 관계없이 진행한다.  
도중에 들어가면 그 순간 성문에 있는 대원부터 보인다.  
인류 화면 설계 · 출정 중 화면 전환과 종료   관련 규칙 §10     본문 복귀

\[20\]  인류 야전도감은 인류의 학습·생환 보고를 반영한다.  
이번 회차에 이미 공개 조건을 채운 보고는 해금 후 열람한다.  
도감 명세 누락 검토 · 야전 기록 공개와 타이틀 수집   관련 규칙 §10     본문 복귀

\[21\]  장비·병종 확인 연구는 완료 순간부터 성문 앞에 보이는 출정 대원에게 적용한다.  
연구 명세 누락 검토 §2 · 출정 정보 공개 시점   관련 규칙 §10     본문 복귀

\[22\]  실제 연구명·단계 수·비용·작업량·효과 수치는 각 콘텐츠 기획과 밸런싱에서 정한다.  
연구 설계초안 §10 · 연구 하나를 작성할 때 필요한 항목   관련 규칙 §11-1     본문 복귀

[image1]: <data:image/png;base64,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> "연구를 예약한 시설에서 실제로 시작하는 조건"

[image2]: <data:image/png;base64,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> "연구 중단 원인과 지불액에 따른 재개 비용"

[image3]: <data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAkwAAADpCAIAAABZSP/gAAAiMklEQVR4Xu2dB5sUxdqGv59z9Hg8AyoGkCwiQRQURBBZCSthASVLkiAgIoogKEiSQxTJQUAFUUEQWUUBAUFQhCUtLEtez+GrpaQs6u2q6UndVTXPfT3XXtXV1TWz0/32vbVp/u8GAAAA4Cn/p3YAAAAAvgDJAQAA8BZIDgAAgLdAcgAAALwFkgMAAOAtkBwAAABvgeQAAAB4CyQHAADAWyA5AAAA3gLJAQAA8BZIDgAAgLdAcgAAALwFkgMAAOAtkBwAAABvgeQAAAB4CyQHAADAWyA5AAAA3gLJAQAA8BZIDgAAgLdAcgAAALwFkgMAAOAtkBwAAABvgeQAAAB4CyQHAADAWyA5AAAA3gLJAQAA8BZIDgDPKXyqPxJv1FMCIgSSA8Bn+E225PA5JMbAczECyQHgLTCcJcF6LkYgOQC8BYazJ5BcXEByAJh46flX2ccBhaPVHS4AydkTSC4uIDkAbuPPP/9k96NXe73Zu2DEDUgOyVIgubiA5AC4DXEz6tFmiPhRCiSHZBhILi4gOQBuQ9yMVixYfwMrOSRLgeTiApID4DbEzWj5fEgOyVogubiA5AC4DXEzKmozGN+uRLIVSC4uIDkAbuOL9d+898bc//3vf/yuhJVchvlozqptnxXT/rSze/uBrzbspP0iOzb/cOzAadovZ9+uXw/+8Bvtz10gubiA5ABQWbVo47Ce43kbkks1PQsHFnXsJzYb1X3qnden02ErF26gnTSyrob2HTPo5VHvjp/ZruWLopM9XOIf1VmESjeu+PLQj8foVHIKWndjU9H+3AWSiwtIDgATkFz4cNnIKSGSo2PESBrWz9ZbYi+VHNu1fMF63r73rlqD+4wuuSk5ec77/133wSr1TxwqZT07vtjNOyG5/AGSAyA5kFz4VLmjhiwt3UpuzNC3N6/dRvtFOrbp8f5bc1iDmUm4kEpOPoRvKis5eYxoQ3L5AyQHgLfEIjllZaaTnDKMhsopcCUnxhz+6Q8quclvzGj6SCs6JySXP0ByAHhL9JJjFtlffOT4L2eFTgIld9+/aj9W56l7/lmzcd2n6SRiKqVNJVf7gcZ1HmwixhR/vbfk9m9Xdu/Qb9TgCXROSC5/gOQA8JYoJbfu401MIb/9fJJvbl67jRtFkVxRx36sv3fXIXyz2aOt2ebwAePohGEkx9KlfW+utM3rvuE98kqODcZKLs+B5ADwliglJ2L47cpvNn0//4OlvC3/duXUCbPZ4k+Zp8a9j+7Y/ANvc40lyM/kAvP1p9/9uueE2KSyLIHk8glIDgBviUtybHW1eM5K1mCrqMBvV5aE+xOCxM0/DBBmClzJCf/JkX/xZNXijaznnn/WlG0HyeUPkBwA3hKl5LhIalZr+HiD1kWd+s/74OMTh0pLyLcrRcJIjs3w8H0NxZ/KBUqOBn8nB2QgOQC8JUrJ6SIkx38bxRB6rBJIDqQBJAeADwTeQ62SXOaB5EAaQHIA+EDhzf8lrdxJbZAcwgPJxQUkB4APCMnJqoPk7AkkFxeQHLAL5WaNZBh6t0ViCT01HkStXiuB5IBdOFQ8VhF49ymE5KyJZ1e1Q3UKyQG7cKh4rCLwi2tIzp54dlXTi81aIDlgFw4Vj1UEvmjxSq54675PV35F+3OUz9dsPfD9UbH53Vd7/jh4hg6LK4EnyF0cqlNIDtiFQ8VjP/FKbvzId595ooPYrF+jGf3bON2fxykDko5nqXZ3nUWzV8oz6P6QwDBJ7uLZVe1QnUJywC4cKh77iUZyS+aufn34pJKb8pg5ef6cqYtYe/o7cxXJBcbsG3kva+/59hAdw3cp4Z2Bkjt24LT5QXMUz65qh+oUkgN24VDx2I9VkmvR6DlqI4Nv+C7+TjqsvWrRRvaR/6uwwLC9I18ZL2+yR2zZtL085vutPwsFHt1XQifJXTy7qh2qU0gO2IVDxWM/tkku/L8+YVP9tOMga0wcO421N678UvTTwWKXvDdBVnJ0QJf2vek8OYpnV7VDdQrJAbtwqHjsJzLJNa7XsmtB5fu6MckxmbE2l5zsFd1Kbtn8dXROObKZdGFj1iz5nL+3nOiRJads8kybOLfqnQ/T2XIRz65qh+oUkgN24VDx2E9kkguzkgsfKkI59B9Xss5+RcN4mzW45wKtFmM8u6odqlNIDtiFQ8VjP/ZIjrrK7K3MI0uOPqIc+S1ecxfPrmqH6hSSA3bhUPHYjz2Sy3U6tulBc2Tv3+8PLicR4vufWY9nV7VDdQrJAbtwqHjsJxrJ6aJILvN3t2nTotOoQW/S/sDIKzm6i3bmOp5d1Q7VKSQH7MKh4rEfSI728120M9fx7Kp2qE4hOWAXDhWP/dgmOfrzMBb535SYA8nZg0N1CskBu3CoeOwnXskhcjy7qh2qU0gO2IVDxWM/kJw98eyqdqhOITlgFw4Vj/1AcvbEs6vaoTqF5IBdOFQ89gPJ2RPPrmqH6hSSA3bhUPHYDyRnTzy7qh2qU0gO2IVDxWM/kJw98eyqdqhOITlgFw4Vj/1AcvbEs6vaoTqF5IBd8OJxpX4sh7+S9IaLRB/PLmmHihSSAxbBK6fs9CWoLltAcjbEvyvZofKE5IAVCL0pcaiWrIW/hvTOi0QQX79cc+iTguRAzIi7ADWc7DlXKspOxGuIRB/1ZHiBQ58aJAdiQ9wFqNhoHCoqALzHoXqE5EA8hNeb4jlXSgsAj3GoEiE5EDUpLeBoHKouAHzFoTKE5ECkZKI3ESzpAIgXhwoQkgNRkOHqLTBQHQBx4VDpQXIg52Rdb3IcKjYAvMGhuoPkQA7JxQKOBks6ACJDlJscdZBNQHIgV0SgNzlO1BsAruOW4W5AciAXiKufqijXcaLqAHAaSA7kNXHpTcSV2gPAURwy3A1IDmSR2PUmx6EiBMA5HKovSA5kAXHFU9nEG4dKEQCHcKisIDmQKXbqTY5DBQmAEzhUU5AcSB/79SaCJR3wBnExIyLqayQByYF0ENcW1YnNSVoPANgMv4DLyy4icsx1HUpyVJtISlFfUMfhnxRViBPx9aQA7+HXLb3FI+VGzyWXHD+44tqfSNrRvfrO4bTelBiqAgALgeHM0ZVzEslBb9mK7gS4AleCN4bjgeeAQ0By5ujKGZKLKIGvvhN4qTc5utoAwCogOXN0hWySHD+G3q+RNKI7AZbjt95EHD07IK+A5MzRVTEkF1F0J8Ba+BPOB8OJOHeOQF4ByZmjq19ILqLoToCd5JveRITa1VcEgLiB5MzRVS4kF1F0J8AqxC2e3v3zKlAdsBBIzhxdzUJyEUV3AuwBelNi/ykDeQUkZ46uYCG5iKI7ATbAnxsMRyNeGfUlAyByIDlzdKUakeS+2vwN7VSyZdNW2pl2zpwspZ3ZSvHO3Tu3F9N+Q3QnIHZyobeNa75gHxP/qE53iXyxcZt5AE+YMeHToW3RsAFjaD/P1Ldnso/TJs1p37qr3A/VARuA5MzRFWmWJbfi47WTJrzP25cuXO7VdQBvs1sVHSzC9+rGsP7AKMP69Rrau2iQMmdg6FSBEwaGDxs9/M3B/UfRvYboTkCMiHs3vd2/MWoSfX0SGt+cOV527121xg5/W/Rwkcjj6SRUcqeOlT5au3mndj3kTt2D0ucW+Awb1m4ubyqSmzl1XpU7ahzae1TMWRYkOR4LzyDIKyA5c3QVmmXJvT1uSoe23Xj7wvmLiVvmEA3eFpH3ymPk6Pp5WjZ7nt7pzEcZdtGRgdN6IDmd3niY5J5s1Ib2B4a9Jr/sPfpQ1frCDYrkpk/+cN3yz3j7x+/2834uOZY1yzaKeQ789Ot7E2eJA+VJlOj6zcNkyTErM8MdO3ySjTl38qIYrJNcGZZ0IFbSkxy7qkv+OEn7eaZPmSOG0b00702aGWaweUDHdt1ffWW02GSLk4F9htNhqUZXm9mXHL9zifB+0VDacg/tF3tfH/W2kmWLV8ljykovtH2607MtOpw7WybPGRjDLl3++O1E1TsfrvBCcma98YSX3Jnj5+WVEI8iOdGQN5WVHFsLivbqpRvv+9dfm8qxyiRJowyTJSfv4m3+0SA5HqgOxEJSySUktYh2QpLc+DHvFBb0FFGG0QmP/XY8cbOilWmVnv4vDd25vZg11q3eaJiN9ysp10tON4kuuqrMvuR0KzmWJQtX8LZyFO+h/fJeQ8aOfIt9Sc7bXEXmowy7dHmuVedF85ZWOC45cXemN24lTHLV73mk14sDlNCRbJUm2olb2lAk92itJ+VDeD+XXKsnClhDHqxMpfSLFHXqy/Nsi46izaIMY4cvXbBabGZFcjxQHYiYzCWnLKGUYXK/3Lll01ZlmNhs1vCZHi/2U8bzBsu6VX85T0nzxm3kowySW75kDe3XRVeP0UlOjJHboodH6ed59ZUxgdFNOHnCNN7ZusULLHRC8XBK6Ej5EOVYtyQXXm+pZtzId0Q7oZEcb2/bvPO7bT+yxqIPl5eRlZzcljeVfppPVn5OO3nOnfyr2ESPQXJsF+8JKTmeeE8ryCvCSE6O6ExPcqWnz8l75Wl1R+n6lchPr1wjuY8XrmArFvM8SnTFmH3JyS9HIrTkAvtDpnnjtiy8/fTj7a5culqRwWw0I4eMe6hqfd7m07q1ksuR3njWrfjbMQm95FjYQrCocz+xaZDcqWOlYlOZpKxSXeXyBUYjz/n7oRL28ejB47zHIDnxMSXJlWFJB6IijORomzXaPNWxXavC8hQl98HUOb2LXgkcJjYfrf3k4H4jxSHysGeeLPhy01Z5QpZzZ8+zXUsXr/p6yzeswTxaHiS5/XsP8qlaNnu+yh01lEl00ZVhliWnSyItyfG1oCFiZMGzXXjPcy076R4lpQlFfj/yh9zP265ITtx/6a3ZEPqyyKHj3xo7VRz4XMtClkDJmcNk+cWGrbzNDuR/hMDbdHCYdO/YVxwrGoGS27x+a81qDUVPqpLjieX8grwibcmZV3IiymxvjJ444fXJdDZ5k7eHDBhVvHM3ayyev0wZr4T1XzhfLjar3lkpMEVyD1apLx/+QttubPN8aRmdTYmuBnMiufFjJik9ids9ce3K9cMHj0yfOuehex4Re+UxaST8nxCEH/PB1A+VMXzTCcmloTeaRR8ur/tQU9ovh70mWzd9e+9dtfr1GMp7qOQSRJY8yjw88i+hKGNEzp8K+HpF7H0gUU/e3Pf9Qb4pS27erCWsc9c3ld9B5T28kZ7kyrCkAzkmjOTkiE6z5JSGyPo1nz3/TOX6jw5TBk97d5b8MzY6gObkidM7tn43atgb3Tv3kSXHDpz9wXxlMBuZdMLyiCXXoklb2mlIInXJicHySeVp3/rF77Z/H2a2pGO2ffVt4CGWSy4reuMJIzkaKjka+ndygdGNCewP7JRj/mNwfnjakuOB6kCOSCq5wCTSlVzgXt6QB69e/on8G5vyr27qwqzWq+sAeZP+TK5c85QM0dWd85LTJemAkGMCD7FWclnUG4/NkuvcrqfcU/P+x1joSDkRSI4nmtMN8oowkqNiuOefNWXJJaT1wIXzlT/e1h3I0rNLfz6SLbzkYYGD5ZgH+CA5+XUUocNEaj/QiB9Fd+mSdHDSASHHKHmsbouKOCSX9Fg+f3YNV5au5M4cP1+m9xNPhpJjmTHlP/IF9tnaL+kYJWbJnfz9bFmWJFeGJR3INulJzhwxPuSBfFjSweYBOsmVnSuX14JskvCrw/KIJYfQ6E5ASMx3zFzoDclKzCcOgPB4L7kMoys0SC6i6E5ASMS9UplH9NDbK2JPMjz7ANwILbnA0JH0QNpJc7rkTJjB5gHz5iyeO2uR2ITkPIliqSyG3lIRCyPOl1pmAISjMITk8jm6+oLkIoruBIREEZvST2+piFWhJw6AVCmE5IzRlRgkF1F0JyAkhruk2EXvrYgN0Z04AFICkjNHV2jRSW7tyg38H25lMWxO2qlk65bttFMX8+AD+35J+1PQnYCQJD02es8l9L/3KAYcP3KK9gfmjVGTlJ4Rg8bRYTTy0wjzG5tJB2Qx4usP9WwBkDqQnDm6WsuJ5JSfef76y2+8U7wPTpgkyO/3V/t3HfOYa1eui3a/XkP527fSeehgMUwezGbgz3/vj/t5z/avd6b0KcjRnYAsIm6p9G6blShvQCps8f2OvcoZ57sSmUlOzG+OPCwNyU0Y8+4DiXpzpi2kIzMJ9AayDiRnjq7iciI5OUIbiWSSU/6EXBwYskfcXvmmWXIFbbrywcd/L5GnEoMb1Xuqxr0NxK6SP05V3JRc+9YvirdZSCm6E5B1cuc5RQ/KJu8R/3+SbwZKjv9/S55qd9dZtWR9WeqSE6dbZPb7CxTJyQ8k+uUBrD2k32t7ig+wRvNGbemjpJfIzjXIK3ItuZFDXi94tgvtl5Mw/tqkCP/XzGxC5R+syAn5/qvho6u73EqurPRCQpIcDx3G82SjNvImHcl6nmvVOXDMcy07LZ63TO40S44+K94j99Pxlq/kZPjDZdd2iRCSq3pnDXmTRxmmHMIbgZKjebBKfTGgT9EQ3vlYnRa8x7CSE/1JB2SSiM8yyCuyLrnE7YKRJdexXXceNoY3Ag/RzcbbsuSUQhZjDBOmGl315VZy7BO4evmaaJsNkQjyirz54YwF7ONH85fTMfJg3jZIbu3KDZ2e7xE4Q+CE50vL+KZDkuNk0XOlJZVfr8g9yubQ/qOfaPgs6/xx589iQOBKLnASKjlz3ps464FEXd7u3W1QnQcbl92SnPLEeOo81IQ3Avc+26JjGv/YRY74qkI9BwBkiSglpxujbIpOOQ3rNOfD6EpOPpy3AydML7oCzJXkPlv/BXv2B/YdEj0Jo+TeHDs5QazGG5cvXmHt6vf8/c1DsYs2xAAWneTGj5k0ZeIHgTOIzboPNalXo6nYxX+syCQnP3pK0Z2AXCNuvvS+nFLq13i81v2Nli5cI3oSki3693pVbLLGnuIDvGGWXKN6T3cpeJm3meT4a0uHBabpI63kH6TxA3UrOfZA8kjlgX7ZezTwqPCJ6+SCvCJ3khNFoUiuqLAvHUPnoeHDvJXctSvXE5XftnpY6U8YJcf2Mq8sX7JG7hHt4p275cFnT5UqY+TBvG1Yyc2dteilbgMDZ5AHi39OKh7duZWcIHPPJW5qgH+Ue1jee2c2O93yYLak4wMMkjv88+/ybPJKrkPbIkPeHP0uH8YOX7F43a/7K+fZvmVXmUZyygPRAbQnfOI9rSCvyK7kqt/boP9LQ7t2fFn00JUcK41vv9nFViByD52K9/MsWbhCDNNJTgw2TJhGdMWYfcnpwpRz6cJl2s/S9ulOzHAVQa4Soe85zsP31nrgMaEi3mmQHNewGCxPRQfL2bP757Jz5bQ/THQnIDL4E0hPdexl+Xj+KtYo6tR3ylszRCcdGT7s8LMnysRmqt+u5Fm77NO3xk4Rm1Ryv/9yQnkg+rRpT5iI11N9oQHIDVmU3NABryVuOWbYwL88pEiO7dq5vZg3HqnZTHTS2VYv/6Tk+Cl5AL+jssiSY/PLh4uRdML0oqvHXElOfJJyApdBz7bokLillqOHK7/o3rXjBz4DHaxEjLl6+Rpvr1r2ye5deyqMkhOdK5euFStO3iMPps9f9ymEie4EREyqqjtzvPLnkY3rPy162GaVOyp/uyRxuxvoa5XQrOT2/fBL4nbxlAVJrn3ryt+AfbxBq5e6vvJo7crv8t/3r7/fTJVl8dzlPQsHyD2K5LoUvEwfSHna6cWSswnyimxJjtemvDll4vTy2yXHOvf9tF+MaddKffdUOc0btxVtPoB/VFZyrHPtyg3dOvWmI7MSXVXmSnI0CY0hdmz9jnby8fLmrOnz+LlRIgaw9VmdBxvPeG8u3zRLruLmT91mvv/XYDFMN5jH3W9XKqSqusAkktkioZHc6GETaKciuZO/n6Xzd36+18CXR4jNaZPmPNmojTJGzvEjp2mnMu32LbvoAxli1XkEeUW2JKcL/XblwD7DaeiBx4+VzHh/bvnN98pJaCR38sTp7p378F0fLVguxvCPWYmuNuOXnC6Kb5jkWrd4gQ7TJanklOSV5DgZei6pG3SSCwxdybHDd3xZLDbZgoz18Heq40kqucAoT/u9d2Yn/UR4xFcG6usIQCRkV3LULlRydAztEf08F86Xi2FCcj/9sE8+kLVLz5znPboJ04iuPF2SnHgd5dADeSC5MIgbN72nJ00imRsSmUmOpf0zXcSJFn8DIMIkR6+HMM+KdiaNnacP5BW5lhwNHUN7AsOH0V88oWNCThgmuiKNTnJ5Ht0JsIFMVOd9xIujvmoARAskZ46uTiG5iKI7AfYAz9HYf9ZA/pB1yQUm6Rg6lS5myfGkNKE5umqF5CKK7gRYBX+SUF0Z9AbsI7uS8y+6moXkIoruBFhInqvOoTMF8gpIzhxd5UJyEUV3AqwlDz0n7K6+FgBYACRnjq54IbmIojsBNiNu+tQH/sXFEwTyCkjOHF0JQ3IRRXcC7Md7zwmXq585ADYByZmjq2JILqLoToATCA1QQzgd6A04BCRnjq6WTZK7cfNlpfdrJI0Evvpu4ZnndCUBgJ1AcuboKjqJ5G5gPZeNBL70jsKvB6dtpysGAGwGkjNHV9fJJXdDuq8h6UV9Qd2Hf17UH5bH4zMCvKcQkjNGV9qhJAcARQiDusTO6GoAACeA5MzRFTgkBzLCCc9hAQc8AJIzR1fgkBzIFMuXdNAb8AN+JdObO8KjK3NIDmQHC1WHBRzwDHhOF0OZQ3Igm1iiOrgNeIyoMkREfY0kIDmQffhlR90TQcJc9ACADHGoyiA5kBOEbKiHcheHCg8Ap3Go1iA5kEMiUx0WcABEiUMVB8mBnJNrz7lSbAD4gTCcE3UHyYEoECVBFZVJXCkzAHxClpz9BQjJgejIouqcqC4A/EMxnP1lCMmBqMnQc66UFgBeQiVneTFCciAGRG1Qh5ljf0UBkA84VImQHIiNlDznxNeMAOQJDhUjJAfiJOSSzqGKAiAfcKgkITkQPwbPYQEHgIU4VJWQHLAFZVXnUBXZj3htkeijngwvcOhTg+SAXXh/d4ge/mJWXPsTiT6+XswOfVKQHLALh4rHCaA3G+LfJe1QnUJywC4cKh77wRrOnnh2VTtUp5AcsAtLimfvDwf++K1E7ZVYNu8Ttcs+YDh7YsNVnUUsqdMwQHLALuIqntIz53sXjKi4XsE3Vy3e+P2OPby99uPP/h53i2E9x8ub65Zt4s987MDJcn+8QHL2JJarOnfEVadpAMkBu4ileOZNW7px1RbWeGv49J+K99+4XXKBz0eWnDJg/0+Hrl29LvfEBSRnTwKvIneJpU7TA5IDdhFL8ciPyNspSe7EsVPSnkomvTZT6YkFSM6eBF5F7hJLnaYHJAfsIpbiCZSceCaBz8ewkjuw5/D1W9/2jBdIzp4EXkXuEkudpgckB+wiluIJlFz4ldyli5f50+YZ3H2cNDBOIDl7EngVuUssdZoekBywi1iKp88LI/hP0X7c9fPsyYtvpCi5G9KYs6dKJ4+ZLe+KEUjOngReRe4SS52mByQH7CKu4mEP+uGUJeKhFcnJmfH2ghuQXOiMHv5mh7bdaL+cxD+q006W3kWDAkNHKtFNKNK5fY+RQ8bR/twllqs6d8RVp2kAyQG7sKR4ZMkFIiSnKFBk8axVtx8RA1FKbv2az6rdXbtX1wE8QjOy5FinEtFPJ5QjD5ZT7d911q7cwNu7i/cEThh4ICSXIZbUaRggOWAXlhRPeMnZTMSSq1ejqdgMlBzdG7ip5Mqlq1xy8+d8pOyC5OLCkjoNAyQH7MKS4qm4XvHfP/+r9kpcuXxV7bKPeCUnkonk+vQYzPZev1rBh1W/p4G8F5KLC0vqNAyQHLALh4rHfuKVHG/QldzyJWv4XnaIECGdkE/Sq+sAuWfl0rWsc+f2Yr7JJCdmkOeRJ+TfPn2kZjPeGDtiQgUklzEO1SkkB+zCoeKxn4glV+3u2uJ3QwySY7vqVm9y5NBvcg+dMEzCrOR4+vUaKm9CchniUJ1CcsAuHCoe+4lScrookuM/YKsI8R1FZYmmhI9JKjl6IMuUiR9AchniUJ1CcsAuHCoe+4lecu1bv6j0yJLbvetvDx0+eIQ6SZcL5y8GjkkqOV0guQxxqE4hOWAXDhWP/UQvOYNdLl+8oux9saBXedlFw1ENaj3BGzrJdWpXxLQqh/crg+mxa1as37Jpq9KZ03h2VTtUp5AcsAuHisd+rJKcIbqjhORSTVLJRR/PrmqH6hSSA3bhUPHYTyyS69LhJRo6UjmKdlbclBydKulsFWTC9J5VduPZVe1QnUJywC4cKh6rCHzdopdcemnRpC3tzCQtmz1PO+MNPTtOE3i92QkkB+zCoeKxCv66Ka+eK5LLh3h2VTtUp5AcsAv5Zo1kHnq3RWIJPTUeRK1eK4HkgHXQWkLSDr3bIrGEnhrXo9atrUByAPhA4N2nEJKzJg5ZwTMgOQB8IPCLa0jOntCzA6IBkgPAW2KRHP17AKWH/jdLOnjW9HmGMSxvj5tiGED/hODc2TI6bNlHq+mzzVEgubiA5ADwlggk9/7kWUoP1YZZcomb/0+y1gOPyYOp5JRJAiV37cp18e+h5bcR10nu1UFj6LPNUSC5uIDkAPAWeyT35eZtvMEjv1c4MxNrvDXuXf5PuTKRnG6wTnKs/967ag3uP4ruynogubiA5ADwlggkN6jvCKWHCkb5r5XySk7u5+1sSU7+15TcrPIM2776VmxWuaNG1TsfppNkN5BcXEByAHhLBJJjqhg+eKzSI7frVm/CGju3F7P21cvXKoySEyoKlNzC/3wsD9NJrnunPnwYfz9x3hYrOfYcEuQdxvfvPSgeOkeB5OICkgPAW6KRnOIGsckaPbv8/QQ2ffrllUtXK4ySEx8Vyc18f+6Al4fJg3UruYeq1ufDTp44zRrPPFnA5wz8dmWUgeTiApIDwFtyLTlmlBGDX695/2N88cST0noopOTErg1rP+c9gZK7dOGysqwcP2YSP1BIjh1liDJhFgPJxQUkB4C35FRyfXsOkRdtzHaiLQ8b2Hu4kuaN28orOa6fos59hw54TRwuS471FBb0VCYPlFyqWfbR6no1mtL+XASSiwtIDgBvyZ3kjh09PnbEBLlHvEO3IrnErR+hyVFWaSxNG7SSDxeSq1mt4f69B+UJx49+pyJFyQmVKoHk8gFIDgBvyZ3kDKGSo2MMUSSnCyQHQgLJAeAtlkhO/F22HHqgfDgkB7IFJAeAt8QiuZ3bi2lnqlmycMWA3q/SfpEPZywYMiDsH3G3aNK2rPQC7d+yaetL3QbS/lwEkosLSA4Ab4lFckhgILm4gOQA8BZIzp5AcnEByQHgLZCcPYHk4gKSA8BbIDl7AsnFBSQHgLdAcvYEkosLSA4Ab4Hk7AkkFxeQHADeAsnZE0guLiA5ALyF3VjhOUsCycUFJAeAz8BzNgSGixFIDgDP4Z5DYox6SkCEQHIA5AX0zotEEPU0gMiB5AAAAHgLJAcAAMBbIDkAAADeAskBAADwFkgOAACAt0ByAAAAvAWSAwAA4C2QHAAAAG+B5AAAAHgLJAcAAMBbIDkAAADeAskBAADwFkgOAACAt0ByAAAAvAWSAwAA4C2QHAAAAG+B5AAAAHgLJAcAAMBbIDkAAADeAskBAADwFkgOAACAt0ByAAAAvAWSAwAA4C2QHAAAAG/5fxurvn4JEPhrAAAAAElFTkSuQmCC> "서로 반대되는 특화가 예약된 상황에서 착수할 연구를 결정하는 순서"