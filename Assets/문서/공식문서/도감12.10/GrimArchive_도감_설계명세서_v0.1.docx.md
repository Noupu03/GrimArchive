# **도감 설계명세서**

그림 아카이브    /    시스템 기획    /    v0.1 검토 초안    /    2026.12.10

플레이어는 자기 진영의 인류 도감에서 상대의 전력을 확인하고, 인류 진영의 야전도감에서 생존자들이 자기 던전을 어떻게 기록했는지 읽는다.  
관찰·보고로 확보된 기록 중 각 도감의 공개 조건을 채운 부분이 화면에 나타난다.

[1  열람](#bookmark=id.eghs9tet41zf)     [2  인류 유닛·시설](#bookmark=id.73834c619ddb)     [3  스킬·내성](#bookmark=id.gtdl311fl6ex)     [4  생환 보고](#bookmark=id.wkekx6sok30n)     [5  대상별 기록](#bookmark=id.82emawwqlyzj)

[6  특수 개체와 원고](#bookmark=id.7suppg20v8e7)     [7  저장](#bookmark=id.reiybgsyvvir)     [8  담당 문서](#bookmark=id.vdkeavgppc77)     [9  검증](#bookmark=id.ut6xq7hf5gkw)     [주석](#bookmark=id.vq85215bn38m)

# **1\. 도감을 여는 위치**

**기획의도**   상대 전력을 살피는 화면과 인류가 던전을 해석한 기록을 읽는 화면을 각각의 진영에서 찾을 수 있게 한다.

열람 연구를 마치면 층 전환 메뉴에서 인류 진영으로 이동해 야전도감을 연다.[**\[1\]**](#bookmark=id.q80u0vgvp93k)

**1-표1. 열람 위치별 접근 조건과 정보**

| 열람 위치 | 접근 조건 | 플레이어가 읽는 것 |
| :---- | :---- | :---- |
| **플레이어 진영****인류 도감** | 게임 시작부터 | 직접 확인한 인류 유닛의 기본 수치·스킬·내성과 완공된 인류 시설의 정보 |
| **인류 진영****야전도감** | 첫 코어 완전 활성화 후 인류 진영 화면 해금 연구 완료 | 이번 회차에서 생환 보고로 공개된 몬스터·함정·시설 등의 그림, 특징, 본문과 증언 |
| **타이틀****누적 도감** | 메인 메뉴에서 열람 | 여러 회차에 걸쳐 수집한 양측 자료와 컨셉별 몬스터·건물·스토리[**\[2\]**](#bookmark=id.2fm427ps1tae) |

연구 전에도 인류는 배우고 보고한다.  
연구를 마친 회차에서는 그전에 이미 조건을 충족한 글까지 열람할 수 있다.

## **1-1. 목록과 상세 화면**

두 인게임 도감은 등록된 항목을 분류별로 모아 **기획자가 정한 순서**로 놓는다.  
진화형을 먼저 보고하면 그 형태만 보이며, 기본형도 등록되면 기본형 다음에 진화형을 배치한다.

대상을 고르면 왼쪽 위에 일러스트 또는 스프라이트 한 장을 놓는다.  
오른쪽 위에는 플레이어 인류 도감이면 공개된 기본 능력치, 인류 야전도감이면 보고된 특징을 둔다.  
아래로 스크롤해 여러 스킬 또는 기획자가 작성한 여러 기록을 읽는다.

인류 공용 지도와 출정 대원의 상세 정보는 각각의 연구와 화면에서 열람한다.[**\[3\]**](#bookmark=id.yppmgif9x59b)

# **2\. 인류 유닛과 시설의 등록**

**기획의도**   생환한 상대에게서도 전력을 알아내고, 실제로 본 인류 시설을 다음 전투 준비에 참고하게 한다.

플레이어가 인류 유닛과 조우한 전투가 끝나면 해당 종류의 그림을 등록한다.[**\[4\]**](#bookmark=id.z32als8lfh7w)  
인류 시설은 완공된 외형을 실제로 확인해야 등록한다.[**\[5\]**](#bookmark=id.ieln9cg3x5ao)

**2-순서도1. 대상과 관찰 시점에 따른 등록**    [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=player-entry#G1xqCR0ruaAVWYvENlZgv2qEbAcA69cn9V)

![인류 유닛은 전투 종료 뒤, 완공 시설은 발견한 상황에 맞춰 등록한다.][image1]

시설은 비전투 중이면 확인 즉시 등록된다.  
공사 중인 모습만 보고 시설이 파괴되면 같은 종류의 완공 모습을 확인할 때까지 등록을 기다린다.

## **2-1. 등급과 성장 단계**

같은 종류와 **전투 2회**를 마치거나 그 종류 **1명 처치**를 확인하면 기본 능력치를 공개한다.[**\[6\]**](#bookmark=id.8em9ind5azp4)  
같은 병종의 일반·엘리트는 한 페이지에서 등급을 선택하되 전투 횟수와 처치 수는 등급별로 센다.

일반 병종은 선택한 등급의 기본값을, 유니크 인류는 관찰한 성장 단계의 기본값을 표시한다.[**\[7\]**](#bookmark=id.4xal46hpydju)  
전투 중의 일시적 강화·약화로 바뀐 값은 해당 종류의 기본값을 갱신하지 않는다.

## **2-2. 인류 시설의 상세**

등록된 시설은 그림·명칭·분류와 설계된 성능을 표시한다.  
예를 들어 체력을 가진 시설은 최대 체력, 공격하는 시설은 실제 공격 효과와 피해 수치를 보여 준다.  
문이나 목책에 ‘통행을 막는다’처럼 외형만으로 알 수 있는 용도를 일괄로 붙이지 않는다.

# **3\. 인류의 스킬과 내성**

**기획의도**   상대가 실제로 무엇을 쓰는지 관찰해 전투 준비에 활용하도록 한다.

관찰된 스킬은 사용한 인류 유닛과 실제 효과에 귀속한다.  
스킬 사용 횟수와 그 스킬이 사망 원인인 처치 수는 각각 누적하고, 공개 결과는 전투 종료 후 반영한다.

**3-표1. 플레이어가 확인하는 정보별 공개 조건**

| 항목 | 집계 기준 | 도감에서 보이는 결과 |
| :---- | :---- | :---- |
| **사용형 스킬·발동형 패시브** | 실제 발동 5회 또는 그 효과로 플레이어 유닛 2명 처치 | 확인한 스킬과 효과를 공개 |
| **일반·엘리트의 공통 스킬** | 같은 병종에서 동일한 스킬·효과를 확인하면 두 등급의 사용 횟수와 처치 수를 각각 합산 | 그 스킬을 실제로 쓰는 모습이 확인된 등급에 공개 |
| **유니크와 고유 무기** | 성장·네메시스 재등장 전후에도 동일 스킬·효과는 합산.고유 무기로 달라진 스킬은 그 스킬의 실제 관찰로 집계 | 동일 스킬은 이어서 공개하고 새 스킬은 자체 조건 충족 시 공개 |
| **피해·상태 유형별 저항·면역** | 해당 유형의 판정 5회.한 번 발동할 때 같은 대상 종류·같은 정보 항목은 최대 1회 집계 | 판정을 확인한 유형의 내성만 공개[**\[8\]**](#bookmark=id.y4ml9hv881uz) |

기본 능력치와 내성의 미확인 항목은 미확인 상태로 둔다.  
공개 전인 스킬의 이름이나 개수로 아직 만나지 않은 기술을 미리 알리지 않는다.

## **3-1. 한 번의 사용으로 여러 결과가 생길 때**

한 번 발동한 광역·다단·지속 효과는 대상 수와 피해 발생 횟수에 관계없이 사용 1회다.  
한 번 사용해 플레이어 유닛 2명을 실제 처치하면 사용은 1회이고 처치는 2명이다.  
발동 전에 취소된 시전은 사용으로 집계하지 않는다.  
내성 관찰은 적용·저항·면역 중 실제로 판정된 결과를 세고, 판정 전 취소는 제외한다.

시야 밖에서 피격됐을 때는 사용자와 스킬을 식별한 범위만 귀속한다.  
발동 사건이 없는 상시 패시브는 지속 시간을 사용 횟수로 세지 않는다.  
상시형의 공개 횟수는 기존 논의의 채택 문구를 확인할 항목으로 남긴다.

## **3-2. 일반과 엘리트를 차례로 만난 예**

같은 병종의 일반과 엘리트가 한 전투씩 생환하면 양쪽 기본 능력치는 각각 1전 상태다.  
두 전투에서 같은 스킬을 일반이 3회, 엘리트가 2회 쓰면 그 스킬은 양쪽에 공개된다.  
무기에 따라 별개의 스킬을 갖는 경우는 유니크 유닛의 고유 무기에 한정한다.  
플레이어 도감에는 인류 유닛의 대사·사망 서사와 추천 대응 문구를 싣지 않는다.

# **4\. 생환 보고와 인류 야전도감**

**기획의도**   정찰병을 쓰러뜨려도 그가 본 사실이 동료에게 전해졌다면 인류 쪽 기록으로 남을 수 있게 한다.

대원은 직접 확인하거나 전달받은 사실을 개인 판단에 즉시 사용한다.[**\[9\]**](#bookmark=id.3p8rmxnl18no)  
인류 공용 기록에는 그 사실을 아는 생존자가 던전 바깥에 실제 보고한 범위만 들어간다.

**4-순서도1. 보고된 관찰로 야전도감 본문을 공개하는 순서**    [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=field-report#G1xqCR0ruaAVWYvENlZgv2qEbAcA69cn9V)

![생환 보고, 같은 사건 병합, 글에 필요한 보고와 이해도 확인, 공개 또는 대기.][image2]

그림과 이름의 첫 등록은 대상별 사건을 따른다(§5).  
순서도의 마지막 판정은 이해도와 관찰을 요구하는 본문에 적용한다.

## **4-1. 전달·중복·늦은 보고**

최초 목격자가 사망해도 목격 내용을 전달받은 동료는 자기가 아는 만큼 보고할 수 있다.  
파티 전멸, 던전 안 거점 잔류, 단순한 전투 종료만으로 공용 기록이 생기지 않는다.

여러 생존자가 같은 실제 사건의 같은 내용을 보고하면 글의 근거로 한 번만 사용한다.  
뒤늦은 보고가 다른 세부 사실을 보탠 경우에는 그 새 사실로 열 수 있는 글을 다시 판정한다.  
직접 경험·목격·간접 정보의 수치 병합은 가중치 연산의 결과를 받는다.[**\[10\]**](#bookmark=id.ibs2wr1s3ikn)

# **5\. 야전도감의 대상별 첫 기록**

**기획의도**   인류가 겉모습만 본 대상과 실제로 싸우거나 조사한 대상을 독자가 구별할 수 있게 한다.

아래의 관찰·처치·파괴·조사는 해당 사실을 아는 대원의 생환 보고가 공용 기록에 들어온 시점에 판정한다.[**\[11\]**](#bookmark=id.3x8vtoharh0i)  
대상 이름과 기본 본문은 각자의 공개 조건을 확인한다.

**5-표1. 인류 야전도감의 첫 등록과 이름 공개**

| 대상 | 첫 등록 | 이름·기본 정보 |
| :---- | :---- | :---- |
| **일반 몬스터·진화 완료형** | 외형 식별 보고로 그림 한 장과 ‘???’ | 같은 종류·형태를 처음 처치한 보고로 이름 공개 |
| **유니크·전설** | 해당 고유 개체의 외형 식별 보고로 독립 페이지 | 해당 고유 개체 자체를 처치한 보고로 이름 공개 |
| **방어 건물** | 외형 식별 보고로 그림 한 장과 ‘???’ | 해당 종류를 실제 파괴한 첫 보고로 이름 공개 |
| **함정** | 함정 외형을 식별한 보고로 그림 등록 | 실제 발동을 확인하거나 해제에 성공한 보고로 이름 공개[**\[12\]**](#bookmark=id.wer8em693wjf) |
| **코어** | 리더가 조사를 끝낸 사실을 아는 대원이 보고 | 그림·이름과 조사로 확인한 기본 설명 공개.단순 발견, 파괴, 잔해 반출은 각각 다른 사건 |
| **생산·자원·연구 건물** | 해당 종류의 최초 조사 결과 보고 | 조사한 시설 종류와 확인한 기능 등록.추가 관찰·파괴·반출은 별도 사건[**\[13\]**](#bookmark=id.o0w7pahae221) |
| **1층 5번 방 유물** | 조사 결과를 아는 생존자의 보고 | ‘유물’ 분류에 독립 페이지 등록.실물을 반출할 때의 보상은 별도 판정 |

일반 발자국, 정체가 불분명한 소리, 출처를 확인하지 못한 피해만으로 특정 몬스터나 방어 건물을 등록하지 않는다.

## **5-1. 기본 설명과 후속 본문**

몬스터의 기본 설명은 적용 이해도 **20**, 2단계 본문은 **40**, 3단계 본문은 **60**과 그 글에 필요한 관찰 보고로 공개한다.  
유니크·전설은 해당 고유 개체를 관찰한 보고가 필요하다.  
시설은 첫 조사로 밝혀지는 정보를 5-표1에 따라 표시한다.  
단계별 후속 본문은 이해도 40·60과 해당 글이 요구하는 조사·작동·파괴·반출 등의 관찰 보고로 공개한다.

함정 발동을 본 일, 직접 피해를 입은 일, 해제 성공, 파괴는 각각 다른 사실이다.  
어떤 사실에 별도의 증언을 쓸지는 각 함정의 원고에서 정한다.

# **6\. 페이지와 야전기록 원고**

**기획의도**   위협을 겪은 생존자의 시선을 남기고, 같은 종의 일반적 경험과 고유 개체의 일을 섞지 않는다.

일반 몬스터는 종별 페이지를 공유한다.  
진화는 끝난 형태마다 페이지를 두고, 같은 완료형인 여러 개체는 한 페이지를 쓴다.[**\[14\]**](#bookmark=id.adu7e5m8lq7e)  
유니크·전설은 일반 몬스터와 같은 목록에서 각각의 독립 페이지로 연다.

## **6-1. 첫 진화형과 돌아온 유니크**

인류가 처음 만난 일반 진화형은 첫 전투 동안 이해도 미상이다.  
그 전투가 끝나 가중치 시스템이 이전 형태의 이해도에서 계승값을 계산하면 도감은 그 값을 사용한다.  
새 형태 고유의 행동 기록은 실제 행동을 관찰해 생환 보고한 뒤에 연다.

개별 이해도는 보스·네메시스를 포함한 유니크에 적용된다.  
같은 회차에서 재생산 가능한 유니크가 같은 이름으로 돌아오면 인류가 그 이름에 대해 보유한 이해도를 사용한다.  
전설의 독립 페이지 여부만으로 별도 이해도 계산식을 만들지 않는다.

## **6-2. 원고 한 편을 등록할 때 필요한 내용**

**6-2-표1. 야전기록의 콘텐츠 입력 항목**

| 입력 항목 | 기획자가 지정할 내용 |
| :---- | :---- |
| **기록 대상** | 분류, 종·진화 완료형 또는 고유 개체, 목록 순서, 표시할 그림 한 장 |
| **공개할 내용** | 확인된 특징, 기본 설명·2단계·3단계 본문, 해당 항목에 실제로 넣을 생존자 증언 |
| **필요한 관찰** | 이 글과 관련된 실제 관찰·조사·처치·파괴 등의 보고와 적용 이해도 단계 |
| **표시 순서** | 해당 항목의 원고 순서와 추가 증언의 위치.당시의 잘못된 판단을 정정하는 글의 순서도 원고별로 결정 |

예를 들어 반출 증언은 그 증언을 쓰기로 한 항목에만 조건과 원고를 넣는다.  
전투 중 나온 말을 자동 전사하거나 공통 경고·공략 지시를 생성하지 않는다.

야전도감에는 몬스터의 스테이터스·스킬 수치, 인류의 이해도, 다음 글의 공개 조건을 숨긴다.  
1층 보스 관련 현장 외형 연출 뒤에도 이미 등록된 몬스터의 야전도감은 최초 기록 그림을 유지한다.

**표현 보류**  페이지의 종이 상태와 증언 필체를 위험도에 따라 바꿀지는 보류한다.[**\[15\]**](#bookmark=id.kkrespnxw2m)  
이번 초안의 기록 공개·저장 판정은 이 연출을 전제로 하지 않는다.

# **7\. 화면 갱신과 회차 보존**

**기획의도**   플레이어가 읽은 흐름을 지키고, 이전 회차의 수집과 이번 인류가 실제로 얻은 지식을 구별하게 한다.

새 관찰·보고는 정해진 전투 종료·생환 보고 시점에 반영한다.  
열어 둔 페이지의 내용과 스크롤 위치는 읽는 동안 유지한다.  
다른 페이지로 옮겼다가 돌아오거나 도감을 닫았다 다시 열면 최신 공개 내용을 표시한다.[**\[16\]**](#bookmark=id.2zbbuklg1m11)

**7-표1. 보존 위치별 복원과 이어받기**

| 상황 | 플레이어 진영 인류 도감 | 인류 야전도감과 타이틀 |
| :---- | :---- | :---- |
| **정상 종료 후 이어 하기** | 저장한 공개 정보와 미완성 관찰 횟수 복원 | 현 회차 공용 기록·연구 상태를 저장한 시점에서 이어 감 |
| **코어 저장으로 재시작** | 이미 수집한 공개 정보·미완성 횟수 보존.불러오기 자체로 관찰을 추가하지 않음 | 현 회차 공용 기록은 코어 저장 지점 상태로 복원[**\[17\]**](#bookmark=id.evw72wrq5jlv) |
| **새 게임 시작** | 공개 정보와 미완성 관찰 횟수를 이어서 집계 | 새 회차 인류는 다시 학습·보고.야전도감은 그 회차의 열람 연구로 접근 |
| **타이틀에서 열람** | 회차를 넘어 공개된 인류 유닛·시설 자료 열람 | 그 회차에서 열람 연구를 마쳐 볼 수 있었던 야전기록, 컨셉별 몬스터·건물·스토리 보존 |

한 회차에서 연구 전에 들어온 보고도 그 회차에 연구를 마치면 수록 대상이 된다.  
플레이어가 해당 글을 실제로 눌러 읽을 필요는 없다.

## **7-1. 이미 공개된 글과 미공개 기록**

인류 이해도가 내려가도 이미 읽을 수 있게 된 글은 보존한다.  
이미 획득한 장비·유닛도 유지된다.  
현재 이해도에 따른 인류의 내부 판단과 신규 대응 수단의 획득 자격은 가중치·성장 규칙에서 다시 판정한다.

고유 개체가 사망해도 조건을 채우지 못한 기록은 자동으로 열리지 않는다.  
다른 회차에 실제 조건을 충족하면 그 회차의 수집에 반영한다.  
컨셉별 몬스터·건물 수집은 해당 종류가 생산·건설 목록에 열린 시점에 인정한다.

# **8\. 연결하는 시스템과 기준 문서**

**기획의도**   같은 사건이 수치·행동·도감에 서로 다른 결과를 줄 때 각 담당자가 자기 시스템의 판정을 한 곳에서 고칠 수 있게 한다.

도감이 정하는 것은 항목·글의 공개 조건, 화면 표시, 해당 기록의 보존 범위다.  
다른 시스템에서 확정한 사건과 계산 결과를 받아 그 조건을 확인한다.

**8-표1. 도감이 받는 결과와 상세 규칙의 담당**

| 기준 문서 | 그 문서에서 판정하는 것 | 도감에 들어오는 결과 |
| :---- | :---- | :---- |
| **대표 가중치 §4·§§8\~10****연산공식 §§6\~9** | 이해도 배점·분류별 한도·감소, 종·개체 계산과 진화 계승, 내부 정보와 대응 자격 | 해당 대상의 적용 이해도와 병합을 마친 관찰 사실.도감은 본문 공개 여부를 판정 |
| **오브젝트 조사 §§2\~5****탐색·함정 대응 §§7-3·9** | 조사 완료 여부, 같은 종류 재조사, 함정의 발동·피격·해제·파괴, 회수물 생성과 반출 | 어느 대상에서 실제로 일어난 사건인지와 생환 보고가 전한 범위 |
| **코어·점령 §§10-1·12****행동전환 §13** | 리더의 코어 조사, 인류 거점 시설의 완공, 전투 종료 | 코어 조사 완료 보고, 플레이어의 완공 외형 확인, 조우 전투 종료 |
| **연구 §10·§11****지도 §7** | 인류 진영 화면과 지도·출정 정보의 연구 및 열람 위치 | 야전도감 열람 가능 여부와 그 회차에 읽을 수 있는 기록 |
| **인간 유닛 성장 §§4·6\~10****몬스터 진화 §§3\~4** | 기본 능력치·등급·실제 스킬·무기·성장 단계, 진화 완료형 | 표시할 기본값·스킬·대상 형태.등급별 공개 조건은 이 문서 §2\~3 |
| **목표 플레이 루프 §§4\~5****저장·이어 하기** | 새 게임, 코어 저장 복원, 컨셉 획득과 엔딩 분기 | §7에서 정한 수집·공개 정보 복원.타이틀에 표시할 획득 결과 |

예를 들어 시설을 파괴해도 사건 점수, 회수물 생성, 실제 반출은 각 담당 규칙이 따로 판정한다.  
도감에서는 그 사실을 요구하는 글만 공개 후보가 된다.

## **8-1. 이해도가 플레이에 미치는 영향**

확인된 약점을 아는 대원은 가중치 규칙에 따라 기존 스킬의 우선순위를 바꾼다.  
다음 원정대의 대응 장비와 병종 편성은 각각의 이해도와 관련 기록을 충족할 때 바뀐다.[**\[10\]**](#bookmark=id.ibs2wr1s3ikn)  
플레이어는 공개된 글로 인류가 무엇을 파악했는지 읽는다.  
글을 열어 보는 행동 자체는 인류의 능력치나 이해도를 올리지 않는다.

# **9\. 구현 검증 사례**

**기획의도**   같은 전투에서 두 도감이 다른 시점에 열리는지, 이미 수집한 글과 아직 공개되지 않은 정보가 섞이지 않는지 확인한다.

다음은 구현 후 재현할 시작 상태와 기대 결과다.  
각 사례는 관찰·보고·저장 시점을 실제로 통과시켜 확인한다.

**9-표1. 사건과 기대 결과**

| 시작 상태와 사건 | 관찰할 결과 |
| :---- | :---- |
| **미등록 인류 병종.****일반·엘리트가 서로 다른 전투에서 한 번씩 생환하고 같은 스킬을 3회·2회 사용.** | 두 등급의 기본 능력치는 각각 1전으로 미공개다.양쪽에서 관찰한 동일 스킬은 두 번째 전투 종료 후 양쪽에 공개된다. |
| **미등록 함정을 본 대원이 동료에게 외형만 전하고 사망.****동료가 귀환한 경우와 외부 보고 전에 전멸한 경우를 비교.** | 귀환하면 외형만 등록한다.전멸하면 공용 기록을 추가하지 않는다.해제 성공은 해당 사실을 별도로 보고해야 기록된다. |
| **같은 종 일반 몬스터와 고유 개체 외형을 이미 보고.****먼저 일반 몬스터만 처치 보고하고, 고유 개체의 3단계 관찰을 아직 보고하지 않음.** | 일반종 이름만 열린다.고유 개체 이름은 해당 개체 처치 보고가 필요하다.적용 이해도 60이어도 해당 관찰 보고 전에는 고유 개체의 3단계 글이 잠겨 있다. |
| **같은 종류 생산 건물을 다시 조사하지 않고 새 파괴·반출을 보고.****보고를 마친 뒤 도감을 계속 읽다가 다른 페이지로 이동해 돌아옴.** | 같은 종류 페이지를 유지한다.가중치에서 받은 이해도와 원고별 사건이 충족된 글만 재진입 때 표시한다. |
| **인류 시설은 공사 중에만 확인하고 파괴됨.****나중에 다른 방에서 같은 종류의 완공 시설을 비전투 중에 봄.** | 공사 중인 첫 관찰로는 등록하지 않는다.두 번째 장소의 완공 외형을 확인할 때 플레이어 도감에 등록한다. |

위의 공개 횟수는 플레이어가 실제로 확인한 사건을 기준으로 한다.  
같은 저장본을 반복해서 여는 동작은 새 사건이 아니다.

## **9-1. 같은 몬스터를 다음 회차에서 다시 보는 예**

첫 대원의 외형 관찰을 전해 들은 동료가 생환 보고하면 해당 종의 그림과 ‘???’가 등록된다.  
나중에 첫 처치가 보고되면 이름이, 이해도 20과 필요한 관찰 보고가 갖춰지면 기본 설명이 열린다.  
그 회차에서 인류 진영 화면 연구를 마쳤다면 타이틀에는 글이 남고, 새 게임의 인류 야전도감은 새 보고로 다시 채운다.

# **주석**

[**\[1\]**](#bookmark=id.xhe6o6naix0s)  첫 코어 완전 활성화 뒤 관련 연구를 선택할 수 있고, 인류 진영 화면과 기본 야전도감은 그 연구 완료 때 함께 열린다.  [연구와 오브젝트 업그레이드 §10](https://docs.google.com/document/d/1mbLvdiUpAnxHp1bspog4ADJ0XH-pw_sQ/edit)

[**\[2\]**](#bookmark=id.daevt6w09p2b)  타이틀 도감의 컨셉별 획득과 현 회차 연구로 열람할 수 있게 된 야전기록의 수록 기준이다.  [완성판 목표 플레이 루프 §§4\~5](https://docs.google.com/document/d/1mGhB1siJN57qub4BcjY67FzHOJps_XGHZG54rNovC-Y/edit)

[**\[3\]**](#bookmark=id.b7uflwk7ybtc)  인류 공용 지도는 별도 연구로 열람하며, 지도 아이콘을 눌러 도감으로 이동하는 조작은 사용하지 않는다.  [지도 설계명세서 §7](https://docs.google.com/document/d/1kvyqEPvWUFdNAqSDeZdMp40XgdHQ4xko/edit)

[**\[4\]**](#bookmark=id.toil7t5d8u3q)  전투 종료와 휴식 전환의 판정 시점은 행동 전환 시스템을 따른다.  [행동전환·중단·재개 §13](https://docs.google.com/document/d/1y-hqZdDMzKe2Hzb6dentXGWo7pB96uxOYpWn6Kp4kXw/edit)

[**\[5\]**](#bookmark=id.xaszhn66yx54)  코어 리더 조사와 실제 인류 거점 건설·완공은 코어·점령 시스템에서 판정한다.  [코어·점령 §§10-1·12](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit)

[**\[6\]**](#bookmark=id.9zk833axxj3y)  인류 유닛의 그림, 등급별 기본 능력치, 스킬 관찰의 귀속과 인류 시설의 등록 규칙이다.  [도감 논의본 §2](https://docs.google.com/document/d/1ehJElYp2SoRGrux1a5BgbVTD-2rlwAKp5J1nxGwXv90/edit#heading=h.7k43cys3omxz)

[**\[7\]**](#bookmark=id.yl5qqmxtawrn)  같은 클래스·등급은 기본 능력치를 공유하고, 일반과 엘리트의 성능과 성장폭은 구별한다.  [인간 유닛 성장 구조 §§4·6\~10](https://docs.google.com/document/d/1FU9DHEo_AkVli50Wbt-6yQor74URAD7b/edit)

[**\[8\]**](#bookmark=id.hd7on2e6uv2)  스킬·내성 집계 예외 및 미완성 관찰의 저장 범위를 다룬 사전 검토 자료다.  [도감 명세 누락 검토 §§2\~4](https://chatgpt.com/library?file_id=libfile_fde3_f-b694d4197b488191b293db756e457616_8e288d26d2948191bd7064791d3a5566&account_id=personal)

[**\[9\]**](#bookmark=id.byb0o64p4g6o)  개인 경험이 현장 판단에 쓰이는 시점과 생존자의 보고가 인류 공용 지식에 반영되는 시점을 다르게 둔다.  [대표 가중치 §§4-5·8\~10](https://docs.google.com/document/d/1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl/edit)

[**\[10\]**](#bookmark=id.g4onoqpk6z2p)  보고의 수치 병합, 진화·유니크의 적용 이해도, 총량 감소, 대응 자격은 가중치 연산에서 계산한다.  [대표 가중치 연산공식 §§6\~9](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit)

[**\[11\]**](#bookmark=id.rxbt0djqz3ub)  야전도감에서 대상별 첫 보고와 본문의 공개 조건을 확인한다.  [도감 논의본 §§3-1\~3-2](https://docs.google.com/document/d/1ehJElYp2SoRGrux1a5BgbVTD-2rlwAKp5J1nxGwXv90/edit#heading=h.f9ot3owb2jrw)

[**\[12\]**](#bookmark=id.us0l2l4egggb)  함정 발견, 발동, 피해, 해제 시도와 성공의 구분은 탐색·함정 대응의 판정을 따른다.  [탐색반응·경계·조사·함정대응 §§7-3·9](https://docs.google.com/document/d/1Aoe9PcHfhSxK5HzqPe5bNCPNZ4U8axPM/edit)

[**\[13\]**](#bookmark=id.lncyiaulug7)  시설 조사 결과의 전달, 같은 종류의 재조사, 파괴와 회수물 생성은 오브젝트 규칙을 따른다.  [오브젝트 조사 결과와 후속 행동 §§2\~5](https://docs.google.com/document/d/1fbDZWSTnvE44qsxjCC6E-73QSurvshmLnUcWxAHDisY/edit)

[**\[14\]**](#bookmark=id.tfdu1dvl1eiu)  진화 한 번의 연출 중간 단계와 진화 완료형을 구별한다.  [몬스터 진화 분기 및 단계 구조 §§3\~4](https://docs.google.com/document/d/1o4atzcX1StMszBqID8vBec20SEmh-TDf/edit)

[**\[15\]**](#bookmark=id.228yd2yv6kpx)  2026.12.10 최신 검토에서 위험도에 따라 종이·증언 필체를 바꿀지는 보류했다. 이전 시각안과의 비교 위치다.  [시각 문서 §2-2](https://docs.google.com/document/d/118ZF2GzPDdKcjdPBH84s9Tg2pCu5x6pYUj2hIP8XM7U/edit#heading=h.d4mwzdhbe4f5)

[**\[16\]**](#bookmark=id.84ego16x5vt8)  플레이어가 수집한 기록, 새 회차 인류의 학습, 코어 저장 복원의 범위를 구분한다.  [도감 논의본 §4](https://docs.google.com/document/d/1ehJElYp2SoRGrux1a5BgbVTD-2rlwAKp5J1nxGwXv90/edit#heading=h.mvbb8j4gatcx)

[**\[17\]**](#bookmark=id.kmcsgsiwthb0)  일반 종료 후 이어 하기와 패배 후 코어 저장 지점에서 재시작은 별개의 복원 경로다.  [얼리액세스 전체 플레이 루프 §6](https://docs.google.com/document/d/1Cz90oduXSHACGoQixeGLHBAQuJIZuiB4jt7qgmL0dIM/edit)

[image1]: <data:image/png;base64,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> "도감 / 플레이어 인류 도감의 등록"

[image2]: <data:image/png;base64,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> "도감 / 생환 보고와 야전도감 본문"