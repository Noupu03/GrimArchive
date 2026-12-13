# **1층 장난감 왕국 방별 레벨디자인**

방별 설계 상세본   /   검토용 초안 v0.1   /   2026.12.10

**기획의도** : 플레이어가 직접 뚫은 방을 고쳐 다음 인류공략대를 막게 한다.

바로가기　[초기 배치](#bookmark=id.mwu6gjy3f3w2)　[층 구조](#bookmark=id.lre035m1i2o)　[클리어·해금](#bookmark=id.6boeet43zrff)　[1·2번](#bookmark=id.gevtjcyah1kg)　[3·4번](#bookmark=id.ksa81q3vfcbk)　[5·6번](#bookmark=id.isxnmx24c8x1)　[인류공략대](#bookmark=id.pm0pkxfitzzj)　[도면 작성란](#bookmark=id.b96hboxba1bl)　[변경점](#bookmark=id.pnsc0zho9td4)　[검증](#bookmark=id.46t4ny28h4md)

# **1\. 여섯 방의 초기 배치.**

**기획의도** : 생산된 한 유닛과 싸운 뒤, 뒤쪽 방에서는 전열·사격·치료와 방어시설을 함께 상대하게 한다.

2\~6번 방에는 건설·파괴 가능한 조립 블록 성벽을 두며, 벽의 칸 수와 모양은 프리셋별로 정한다.

**1-표1. 방별 병력과 건물·함정**

| 방 | 배치·등장 병력 | 초기 건물 | 함정·특수 배치 |
| :---- | :---- | :---- | :---- |
| **1 시작** | 아군 · 오뚜기 근위병 1기 고정인류 · 도망자 1명, 시작 즉시 진입 | 초기 건물 지정 없음 | — |
| **2 생산** | 초기 야생 0기 → 블록 신호수 1기 생산 | 행진 시계탑·회전목마 각 1개 | — |
| **3 시체 정제** | 야생 3기 | 서랍식 수선소 1개 | — |
| **4 방어** | 야생 4기 | 구슬 망루 1개 | 덮이는 그림책 1개 |
| **5 선택 유물** | 근접 2기·원거리 2기·힐러 1기(반창고 구급차) | 구슬 망루 1개 | 깜짝 상자·폭발 레고·유물 각 1개 |
| **6 보스** | 장난감 왕 1기 | 소환 건물 0개 | 첫 코어, 하층 계단, 궁극기 출현 지점 |

1번 방에서는 게임 시작과 동시에 오뚜기 근위병을 조작해 도망자를 상대한다.  
6번의 인형과 누더기 골렘은 전투 중 소환되며, 팝업 설계실은 코어 완전 활성화 뒤 건설한다.

**1-표2. 3\~5번 방의 야생 유닛 기본 편성(기)**

| 방 | 오뚜기근위병 | 호두까기인형 | 발레리나인형 | 마트료시카 | 반창고구급차 | 합계 |
| :---- | :---: | :---: | :---: | :---: | :---: | :---: |
| **3 시체 정제** | 1 | 1 | 1 | 0 | 0 | 3 |
| **4 방어** | 1 | 1 | 1 | 1 | 0 | 4 |
| **5 선택 유물** | 1 | 2 | 1 | 0 | 1 | 5 |

표의 기본 편성에 따라 유닛을 배치하고 시작 칸과 방향은 프리셋마다 정한다.　[**방별 출현 유닛 1-표1**](https://docs.google.com/document/d/1d2YwQsnP56cDLNvsna4br70b8tXUtxh6UaTW7hbGFOA/edit)　[**1층 방 배치 편집기**](https://chatgpt.com/library?file_id=libfile_fde3_f-d55e5874a9d88191847e5450279f9096_8e288d26d2948191bd7064791d3a5566&account_id=personal)

## **1-1. 층의 크기와 연결.**

방은 8×8타일짜리 청크를 묶어 7×7청크(56×56타일) 안에 배치한다.  
실내 크기는 외벽 안의 가로×세로 타일 수다.

**1-1-표1. 방 크기와 연결문**

| 방 | 실내 | 청크 | 이어지는 방 | 공간을 쓰는 이유 |
| :---- | :---- | :---- | :---- | :---- |
| **1 시작** | 6×6 | 1 | 입구 · 2 | 짧은 거리에서 조작과 첫 교전을 익힌다. |
| **2 생산** | 6×6 | 1 | 1 · 3 | 시계탑 정면과 회전목마 작업 자리를 확보한다. |
| **3 시체 정제** | 10×6 | 2 | 2 · 4 | 교전 자리에서 수선소까지 시체를 운반한다. |
| **4 방어** | 12×6 | 2 | 3 · 5 · 6 | 벽을 돌아 방어선을 뚫은 뒤 갈 길을 고른다. |
| **5 선택 유물** | 6×6 | 1 | 4 한 곳 | 한 문으로 진입해 유물까지 싸우고 되돌아온다. |
| **6 보스** | 14×14 | 4 (2×2) | 4 · 하층 계단 | 열린 중앙에서 장난감 왕과 왕이 직접 소환한 인형을 상대한다. |

**1-1-그림1. 여섯 방의 실내 크기와 연결 면　[\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=room-sizes#G1Bo651Th_rxkqxxiltGcEsjUP4g_zJgZ6)**

![사각형의 크기는 실내 비례이고, 실제 청크 좌표·문 칸은 기획자가 입력한다. \| https\://app.diagrams.net/?mode=google\&lang=ko\&page-id=room-sizes\#G1Bo651Th\_rxkqxxiltGcEsjUP4g\_zJgZ6][image1]

사각형의 크기는 실내 비례이고, 실제 청크 좌표·문 칸은 기획자가 입력한다.

3번에서 보면 맞은편이 보스문이며, 옆면의 유물방은 같은 문으로 돌아온다.[\[1\]](#bookmark=id.ykixnlb8yufs)

## **1-2. 야생 방의 클리어 조건과 해금.**

**기획의도** : 처치한 몬스터를 다음 전투에 쓰고, 직접 뚫은 방어시설과 함정을 방 클리어 뒤 자기 던전에 짓게 한다.

4번 방에서 아군이 마트료시카를 처음 처치하면 다른 적이 남아 있어도 마트료시카 생산이 열린다.  
구슬 망루와 덮이는 그림책을 건설할 수 있는 시점은 그 방의 마지막 적이 사라졌을 때다.[\[2\]](#bookmark=id.wbl076lyv7nz)

**1-2-표1. 해금 시점과 방 클리어 조건**

| 언제 | 1층에서 적용할 기준 |
| :---- | :---- |
| **몬스터를 처치한 즉시** | 플레이어 측 몬스터·방어건물·함정이 처치한 야생 몬스터 종류의 생산을 해금한다.다른 진영의 처치나 시체 정제만으로는 열리지 않는다. |
| **적대 생존 유닛 0명** | 은신 중이거나 이미 출현한 적까지 포함해 적대 생존 유닛이 0명이면 클리어한다.시체·건물·함정은 남아 있어도 된다.마지막 적의 사망과 다음 야생 유닛 출현이 겹치면 클리어가 우선이다. |
| **방을 클리어한 순간** | 그 방에 있었던 던전 건물·함정·건설 가능한 내부 벽의 건설을 해금한다.이미 파괴한 종류도 포함한다.남은 던전 시설·함정의 통제권은 아군에게 넘어가며, 인류 건설물은 두 대상에서 제외한다. |
| **방을 확보할 때** | 방 클리어 뒤 담당 범위에 인류의 코어 부산물 장치가 없으면 방을 확보한다.장치가 남아 있어도 시설 종류의 건설은 클리어 순간에 해금된다. |

**1-2-표2. 방별로 처음 접하는 생산·건설 대상**

| 방 | 처치 해금·첫 등장 유닛 | 클리어로 열리는 건설과 별도 진행 |
| :---- | :---- | :---- |
| **1 시작** | 시작 아군 · 오뚜기 근위병 1기 | 게임 시작 즉시 도망자 1명이 진입한다.인류를 처치해도 야생 몬스터의 생산은 해금되지 않는다. |
| **2 생산** | 블록 신호수 | 행진 시계탑, 회전목마, 조립 블록 성벽. |
| **3 정제** | 호두까기 인형, 발레리나 인형 | 서랍식 수선소(시체 저장·정제시설). |
| **4 방어** | 마트료시카 | 구슬 망루(방어건물), 덮이는 그림책(함정). |
| **5 선택 유물** | 반창고 구급차 | 깜짝 상자와 폭발 레고(함정). 유물 자체는 인류가 회수하는 대상이다. |
| **6 보스** | 누더기 골렘은 보스 궁극기로만 소환된다.보스를 처치하면 행진 시계탑에서 일반 유닛보다 많은 자원을 들여 장난감 왕 본체를 생산할 수 있다.왕이 부르는 일반 인형 세 종류는 3·4번 방에서 먼저 등장한다. | 방을 확보한 뒤 코어를 완전히 활성화하면 하층 계단이 열리고 팝업 설계실을 건설할 수 있다. |

2\~5번의 생산 항목은 아군이 해당 종류를 처음 처치한 경우에 열린다.  
이미 배운 건설 종류는 다음 방에서 다시 등장할 수 있다.[\[3\]](#bookmark=id.oazdf0h29bbs)

# **2\. 시작방과 생산방.**

## **2-1. 1번 방에서 첫 인류를 발견한다.**

**기획의도** : 적 한 명을 상대로 발견, 이동, 공격과 스킬 사용을 한 전투 안에서 익힌다.

오뚜기 근위병의 시작 칸과 도망자의 진입 칸 사이에 서로 접근할 거리를 둔다.

**2-1-표1. 시작방의 첫 교전**

| 장면 | 플레이어가 겪는 일과 배치 기준 |
| :---- | :---- |
| **시작** | 플레이어는 6×6 시작방에서 오뚜기 근위병 1기를 바로 조작한다. |
| **첫 침입** | 게임 시작과 동시에 구속된 도망자 1명이 입구로 들어온다.근위병으로 도망자에게 다가가거나 앞길을 선점해 공격한다. |
| **관찰** | 조작 제한 없이 도망자를 찾는 시간과 첫 교전 시간을 합해 15초 이상인지 확인한다. |

## **2-2. 2번 방에서 생산된 첫 유닛과 싸운다.**

**기획의도** : 시설에서 적이 나오는 모습을 먼저 보고, 같은 시설을 확보해 자기 유닛을 생산하는 데 쓴다.

시계탑은 크기 조건에 맞는 층 내 해금 유닛을 고르면 작업자 없이 생산한다.  
회전목마로 가는 길과 추가 건설 자리도 남긴다.[\[4\]](#bookmark=id.y5mfe912dufg)

**2-2-표1. 생산방 진입 전후**

| 시점 | 레벨에 구현할 장면 |
| :---- | :---- |
| **층 시작** | 6×6 실내에 행진 시계탑(유닛 생산), 회전목마(생명 에너지 생산), 조립 블록 성벽을 놓는다.처음부터 서 있는 야생 유닛은 0기다. |
| **첫 진입** | 첫 블록 신호수가 생산 중이면 완료되어 시계탑 정면에 나온다.이미 나와 있으면 그 1기와 맞닥뜨린다.출현 칸과 방 안쪽으로 빠져나올 길을 남긴다. |
| **확보 후** | 시계탑의 야생 생산을 끝낸다.플레이어는 시계탑에서 해금 유닛을 생산하거나, 회전목마에 작업자를 보내 생명 에너지를 생산할 수 있다. |
| **다시 입장** | 나온 신호수와 확보·생산 진행 상태를 이어간다.이미 처리한 첫 출현은 재입장·불러오기로 반복되지 않는다. |

# **3\. 시체 정제방과 방어방.**

## **3-1. 3번 방에서 전투 뒤의 시체를 운반한다.**

**기획의도** : 적을 처치하고 남긴 시체를 직접 옮겨, 전투가 자원 생산으로 이어지는 과정을 경험한다.

수선소를 문 옆에 고정하지 않는다.  
기획자는 프리셋마다 시작 위치를 옮길 수 있고 플레이어는 확보한 시설을 같은 층에서 옮겨 다시 설치할 수 있다.[\[5\]](#bookmark=id.6482mpn3iym6)

**3-1-표1. 정제시설과 운반 동선**

| 구간 | 배치와 플레이 |
| :---- | :---- |
| **진입과 전투** | 10×6 실내에 야생 유닛 3기, 서랍식 수선소 1개와 내부 벽을 둔다.쓰러진 자리에 시체가 남는다. |
| **정제 체험** | 서랍식 수선소는 시체 저장과 정제를 함께 한다.플레이어가 아군에게 운반을 맡기면 시체에 접근해 수선소에 입고하고, 시설이 정제한다. |
| **방어와 병행** | 시체가 생긴 쪽에서 입고 자리까지 연결된 길을 남긴다.인류가 다가오면 전투 인원을 남겨 두거나, 먼저 시체를 옮길 수 있다. |

## **3-2. 4번 방에서 함정과 망루가 겹치는 길을 읽는다.**

**기획의도** : 함정이 이동을 붙드는 자리에서 망루의 공격이 이어지는 이유를 체험하고 확보한 방의 방어선을 다시 설계한다.

공격할 수 없는 외벽과 따로, 2\~6번 방에는 건설·파괴 가능한 조립 블록 성벽이 항상 있다.  
벽과 닫힌 문으로 가린 시야에서 망루가 그림책 너머를 맞힐 것으로 계산하지 않는다.[\[6\]](#bookmark=id.qbpj961gz3n1)

**3-2-표1. 방어선과 두 출구**

| 구간 | 배치와 플레이 |
| :---- | :---- |
| **첫 방어선** | 야생 유닛 4기, 구슬 망루 1개, 덮이는 그림책 1개(1×2타일), 조립 블록 성벽을 놓는다.그림책에 걸린 위치까지 망루의 사거리와 시야가 닿아야 한다. |
| **문 발견** | 인류공략대가 3→4 문턱에 섰을 때 내부 벽이 맞은편 보스문 표식을 가린다.방 안으로 이동하면 표식을 볼 자리가 있다.벽의 모양과 돌아가는 길은 프리셋별로 정한다. |
| **확보 후** | 플레이어는 남은 방어시설을 활용하거나 방어건물·함정·벽을 다시 배치한다.옆문의 5번 유물방을 시도하거나 맞은편의 6번 보스방으로 간다. |

# **4\. 선택 유물방과 보스방.**

## **4-1. 5번 방은 싸울지 지나칠지 선택한다.**

**기획의도** : 힐러가 가세한 전투에서 배운 전술을 다시 쓸지, 보스에게 곧바로 갈지 선택하게 한다.

4번의 옆문으로 들어가는 6×6 실내에서 반창고 구급차와 두 종류의 새 함정이 유물까지의 길을 지킨다.

**4-1-표1. 유물방의 선택과 대가**

| 항목 | 레벨에 구현할 장면 |
| :---- | :---- |
| **야생 병력** | 근접 2기·원거리 2기·힐러 1기(반창고 구급차)를 두어 전열을 줄이거나 힐러를 먼저 노릴 여지를 둔다. |
| **방어와 유물** | 구슬 망루 1개, 깜짝 상자 1개, 폭발 레고 1개, 내부 벽, 유물 자리를 둔다.상자가 밀어낼 빈칸과 서로 맞닿은 레고의 폭발 범위를 도면에서 확인한다. |
| **진입과 복귀** | 4번과 연결된 문 하나로 드나든다.유물은 정해 둔 자리에서 인류가 회수하는 대상이며, 방 클리어로 플레이어에게 지급하지 않는다. |

## **4-2. 6번 방의 열린 중앙에서 장난감 왕과 싸운다.**

**기획의도** : 왕궁 중앙에서 왕을 계속 공격할지, 왕이 방금 소환한 인형부터 상대할지 판단하게 한다.

야생 보스와 소환수는 6번 안에 머물며, 열린 문 너머도 실제 시야와 사거리가 닿으면 공격할 수 있다.[\[7\]](#bookmark=id.wwvzoq8kcxk3)

**4-2-표1. 보스방에서 읽어야 할 자리**

| 자리 | 배치와 전투 결과 |
| :---- | :---- |
| **중앙 전장** | 타일 이음매가 드러난 바닥판과 조립 블록 성벽으로 왕궁을 표현한다.1×1칸인 장난감 왕이 싸울 중앙을 비워 둔다. |
| **일반 인형의 출현** | 왕이 별도 소환 건물 없이 마트료시카, 호두까기 인형, 발레리나 인형을 각각 직접 소환한다.세 종류는 각각 1×1칸을 차지한다. |
| **궁극기 자리** | 왕실 가족의 누더기 골렘은 기획자가 지정한 3×3칸의 빈자리에 출현한다.몸 전체가 전장으로 나갈 수 있도록 이동로를 확보한다. |
| **전투 후** | 왕이 죽으면 소환 인형과 누더기 골렘이 사라진다.남은 적을 정리해 방을 확보하고 코어를 완전히 활성화하면 계단이 열린다.팝업 설계실을 지을 자리를 비워 둔다. |

# **5\. 인류공략대가 방어를 시험하는 순서.**

**기획의도** : 한 방에서 계속 생산하는 동안에도 인류가 와서 공략과 방어에 쓸 병력을 나누게 한다.

인류공략대의 차수는 도착 순서이며, 1차는 게임 시작 즉시 1번 방에 들어온다.  
2차부터는 일반 침공 타이머에 따라 오며, 맞이하는 방은 플레이어의 진도에 따라 달라진다.

**5-표1. 인류공략대별 변화와 대응**

| 차수 | 초반 편성 | 플레이어가 읽을 변화 |
| :---- | :---- | :---- |
| **1차 · 1명** | 구속된 도망자 | 오뚜기 근위병으로 도망자를 찾아 접근하고 첫 공격을 지시한다. |
| **2차 · 2명** | 지방 호송병 2명 | 둘이 압박할 때 한 명에게 공격을 모으거나 각각 막아 본다. |
| **3차 · 4명** | 초보 모험가 4명 | 근접 3명과 원거리 1명이 온다.전열을 줄이거나 후방에 접근한다. |
| **4차 · 5명** | 산적단 | 도끼잡이 두목·몽둥이잡이·사냥활 산적 2명·산채 약초꾼이 온다.치료와 사격 중 먼저 끊을 쪽을 고른다. |
| **5차 · 5명** | 꼬마 영주 · 수습 기사힐러·쇠뇌·곡도 용병 | 영주를 노리거나 호위·치료부터 약화한다. |
| **6차 이후** | 일반 편성은 시스템이 결정 | 임무·위험도·사건에 따라 다음 편성이 달라진다. |

**5-순서도1. 플레이어의 보스방 확보와 인류 점령 파티 출정　[\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=boss-and-raids#G1Bo651Th_rxkqxxiltGcEsjUP4g_zJgZ6)**

![위는 플레이어가 보스방을 확보하는 과정이다. 아래 오른쪽은 인류가 코어 잔해를 반출한 뒤 점령 파티가 출정하는 순서다. \| https\://app.diagrams.net/?mode=google\&lang=ko\&page-id=boss-and-raids\#G1Bo651Th\_rxkqxxiltGcEsjUP4g\_zJgZ6][image2]

위는 플레이어가 보스방을 확보하는 과정이다.  
아래 오른쪽은 인류가 코어 잔해를 반출한 뒤 점령 파티가 출정하는 순서다.

보스 공략대는 추후 작성한다.  
등장 조건과 편성은 후속 기획에서 정한다.[\[8\]](#bookmark=id.ld4huavsered)

1층 코어 완전 활성화 후 인류가 코어를 파괴하고 잔해 반출에 성공하면 정규 침공 2회를 기다린다.  
특수 습격을 제외한 3번째 정규 침공에 점령 파티가 장치를 가져온다.[\[9\]](#bookmark=id.uv1fpi95549n)

# **6\. 방을 실제 타일에 그릴 때.**

**기획의도** : 같은 방의 새 배치를 추가해도 방의 역할, 연결문과 실제로 할 수 있는 행동을 보존한다.

프리셋은 방의 초기 배치 한 가지다.  
3\~5번 방의 야생 유닛은 1-표2의 기본 편성을 따른다.

**6-표1. 프리셋에 공통으로 적용할 조건**

| 확인 대상 | 도면과 플레이에서 지킬 조건 |
| :---- | :---- |
| **방과 문** | 맞닿은 방은 깊이 1타일의 문을 공유한다.층 도면에서 문을 옮기면 양쪽 방의 모든 프리셋에 반영한다. |
| **4↔6번 문** | 처음은 1×2이며, 중심을 유지하고 양끝을 한 칸씩 넓히면 1×4가 된다.다른 연결문의 초기 폭은 각각 기입한다. |
| **방별 정원** | 3·4번은 각각 2청크로 방마다 정원 7명분을 시험한다.1청크인 5번에는 야생 5기를 두며, 반창고 구급차(1×2)는 1명분이다.1청크와 4청크의 정원은 추후 정한다. |
| **문 통과와 소환** | 문이 열려 있어도 아군 몬스터는 플레이어의 명령을 받아야 건넌다.소환수는 정원에서 제외해도 몸 전체가 들어갈 자리가 필요하다. |
| **출현과 막힘** | 6번 방의 궁극기 지정 자리가 막히면 같은 방에서 전장과 연결된 가장 가까운 3×3칸의 빈자리에 소환한다. |
| **초기 배치와 이동** | 시설·함정·내부 벽·유닛의 시작 위치와 방향은 프리셋마다 직접 정한다.플레이 중 소유한 시설 등은 허용 조건에 따라 같은 층에서 분해·운반·재설치한다. |

아래 양식을 복사해 기획자가 프리셋 종류·수와 선택 방식을 채운다.[\[10\]](#bookmark=id.8hhl0jatefl4)

**6-표2. 기획자용 프리셋 작성란**

| 작성 항목 | 입력란 |
| :---- | :---- |
| **방 번호 · 프리셋 이름 · 실내 규격** |  |
| **연결 방 · 문 칸 · 문 폭 · 들어오는 방향** |  |
| **시설 · 유닛 · 함정 · 내부 벽의 칸과 방향** |  |
| **출현 · 작업 · 운반 · 시야 확인 자리** |  |
| **층 전체 PNG · 방 확대 PNG · 편집 원본** |  |

층 PNG에는 청크 위치와 연결문을, 방 PNG에는 타일·배치물·방향·범례를 표시한다.  
두 그림은 같은 도면에서 출력한다.　[방 배치 편집기 열기](https://chatgpt.com/library?file_id=libfile_fde3_f-d55e5874a9d88191847e5450279f9096_8e288d26d2948191bd7064791d3a5566&account_id=personal)

# **7\. 이전 자료와 달라진 점.**

**기획의도** : 검토자가 기존 원문을 그대로 적용했을 때 달라지는 장면과, 이번에 처음 기록한 1층의 배치 조건을 찾을 수 있게 한다.

이전 배치도 예시는 4번의 3번 문과 5번 문을 서로 마주 보게 그렸다.  
이번 도면에서는 3번 문과 6번 보스문이 마주 보고 5번 문은 옆면에 온다.[\[11\]](#bookmark=id.9u0uiqm8m5hn)

**7-표1. 이전 기준과 이번 초안의 차이**

| 항목 | 이전 자료 또는 논의 | 이번 1층 초안에 반영한 내용 |
| :---- | :---- | :---- |
| **처음 운영하는 방** | 플레이 루프 1-1에서는 생산·정제와 작업 유닛을 한 방에 소개한다. | 2번은 생산시설 둘과 생산된 첫 신호수, 3번은 수선소와 야생 3기로 경험을 나눈다. |
| **인류 도착** | 웨이브 주기 1-1은 첫 코어 전 침입을 방 공략 진행에 맞춘다. | 1차는 게임 시작과 동시에 진입한다.2차부터는 방 확보와 무관하게 일반 침공 타이머에 따라 들어온다. |
| **층의 분기** | 방 생성 알고리즘은 유물방을 1×1청크로 둔다. | 선택방을 포함해 총 여섯이다.2번과 5번은 각각 실내 6×6타일, 1청크다.5번은 4번과만 연결한다. |
| **몸체와 정원** | 기존 게이트 문서는 정사각형 몸체를 전제로 한다.편집기 인수인계에는 청크별 정원 값이 비어 있다. | 5번 힐러는 1×2이면서 1명분이다.2청크 7명분은 3·4번 방의 시험값이다.5번의 1청크 정원은 추후 정한다. |
| **생산 대상** | 기존 유닛 생산 문서는 시설별 생산 가능 목록을 사용한다. | 1층 시계탑은 일반 생산이 가능한 해당 층 유닛 중 해금·크기 조건을 충족한 종류를 생산한다. |
| **보스방 배치** | 기존 인수인계에는 장난감 왕과 특정 궁극기 소환체 이름이 있다. | 장난감 왕(1×1)은 일반 인형 세 종류를 직접 소환한다.누더기 골렘은 3×3칸을 차지한다. |

## **7-1. 도면 확정 전 남은 결정.**

**기획자가 입력**　각 방의 청크 원점, 실제 문 칸, 시설과 벽의 모양, 유닛의 시작 칸과 방향, 프리셋의 종류와 이미지를 정한다.

**플레이테스트로 조정**　1차 전투의 발견 포함 시간, 정규 침공 간격, 2청크 7명분과 실제 통행 여유를 확인한다.  
1·4청크 정원은 정하지 않았다.

**컨셉 입력 대기**　유물 세부 효과는 시나리오 논의에서 정한다.

# **8\. 플레이테스트에서 볼 장면.**

**기획의도** : 첫 공략, 다른 경로 선택, 재방문에서 각각 의도한 장면을 재현한다.

실제 빌드에서는 발견 시점과 통과 여부, 경로가 막힌 칸을 기록한다.

**8-표1. 시작 조건과 기대 장면**

| 시험 | 시작 조건과 행동 | 기대 결과 |
| :---- | :---- | :---- |
| **1\. 첫 침입과 다음 침공** | 게임 시작 직후를 확인한다.첫 교전 뒤 1번에서 대기할 때와 2번을 확보할 때를 비교한다. | 시작 즉시 근위병 1기를 조작할 수 있다.동시에 도망자 1명이 들어온다.두 경우 모두 2차는 타이머에 따라 한 번만 온다. |
| **2\. 생산방 첫 방문** | 생산 완료 전·후에 2번을 처음 연다.확보 뒤 재입장하거나 저장을 불러온다. | 첫 신호수가 시계탑에서 한 번만 나온다.초기 0기인 방에서도 첫 교전을 경험한다. |
| **3\. 처치와 클리어** | 4번에서 아군이 첫 마트료시카를 처치한 뒤, 망루를 부수고 마지막 적을 잡는다. | 마트료시카 생산은 처치 즉시, 부서진 망루와 남은 그림책의 건설은 클리어 순간 열린다. |
| **4\. 정제시설 운반** | 3번 전투 뒤 수선소를 옮기기 전후에 시체를 운반한다. | 두 배치 모두 운반자가 시체와 입고 자리에 닿아 정제를 시작한다. |
| **5\. 4번 시야와 화력** | 3→4 문턱과 안쪽의 인류 시야, 그림책 자리까지의 망루 사격선을 확인한다. | 입구에서는 보스문 표식이 가려지고 이동 뒤 보인다.망루는 벽을 관통하지 않고 함정 자리를 공격한다. |
| **6\. 선택 경로와 통행** | 4→6 직행과 4→5→4→6 이동 후 각 방의 정원과 문 양끝 확장을 확인한다. | 유물방을 거치지 않고도 보스방에 닿는다.5번의 6×6 안에서 야생 5기·유물·방어시설을 배치하고 같은 문으로 복귀할 수 있다.확장 후 4↔6 문은 1×4다. |
| **7\. 왕의 소환과 코어** | 6번에서 왕의 일반 소환 기술 세 가지를 각각 사용해 출현을 확인한다.전투 뒤 코어 활성화 전후를 비교한다. | 각 기술에 해당하는 인형이 한 기씩 나타나고 왕이 죽으면 소환수가 사라진다.방을 확보한 뒤 코어를 완전히 활성화하면 계단이 열린다. |
| **8\. 코어 잔해와 점령 파티** | 코어 잔해를 반출한 뒤 정규 침공 사이에 특수 습격이 있는 경우를 시험한다. | 정규 침공 2회가 지난 뒤 3번째 정규 침공에 점령 파티가 출정한다.특수 습격으로 정규 침공 대기 횟수가 줄지 않는다. |

## **8-1. 우선 재현할 위험.**

**8-1-표1. 우선 확인할 배치 위험**

| 리스크 | 원인 | 가능성 | 영향 | 대응 | 검증지표 |
| :---- | :---- | :---- | :---- | :---- | :---- |
| **첫 전투 생략** | 2번 초기 0기 | 중 | 높음 | 완화 · 생산 전후 비교 | 첫 신호수 1회 출현 |
| **진행 불가** | 4번 벽·문 중첩 | 중 | 높음 | 완화 · 분기별 이동 | 두 경로 모두 6번 도달 |

# **주석**

[\[1\]](#bookmark=id.utnt59clqmi7)　2번과 5번의 실내는 각각 6×6타일이다.  
편집기 인수인계는 맞닿은 방 사이의 문과 선택 분기를 참고하는 자료다.  
좌표가 있는 층 도면과 방 안의 도면은 같은 배치에서 출력한다.　[1층 방 배치 편집기 인수인계 2절](https://chatgpt.com/library?file_id=libfile_fde3_f-b25a12067b1481919b9967c80534b531_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[기존 1층 배치도](https://chatgpt.com/library?file_id=libfile_fde3_f-541dfde5fde88191a7ac1b6c76d50a5c_8e288d26d2948191bd7064791d3a5566&account_id=personal)

[\[2\]](#bookmark=id.t32onobro5s4)　생산 해금의 처치 주체와 시설 건설 해금은 유닛 생산 2절, 적대 생존 유닛의 판정과 남은 시설의 통제권은 코어·점령 11\~11-2절을 따른다.　[유닛 생산 2-표1 · 유닛과 시설의 생산 자격](https://docs.google.com/document/d/1aaX36HdhPkTsDWrhicgb8RrtI7zaGGx2/edit)　[코어·점령 11절 · 방 클리어와 시설 통제권](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit)　[게임 플레이 루프 2절 · 해금한 선택지에 자원을 투자한다](https://docs.google.com/document/d/1I9fV9w4btkUxHG-wWJTQgS0YrZM_mHeF3z98WsnrG5A/edit)

[\[3\]](#bookmark=id.krghowvrzsna)　방별 첫 등장 대상은 방별 출현 유닛 1-표1을 따르며, 6번 보스와 소환수는 캐릭터 컨셉 기획서 3절을 따른다.　[방별 출현 유닛 1-표1 · 방별 용도와 처음 소개할 대상](https://docs.google.com/document/d/1d2YwQsnP56cDLNvsna4br70b8tXUtxh6UaTW7hbGFOA/edit)　[장난감 왕국 캐릭터 컨셉 기획서 2·3절](https://docs.google.com/document/d/13cl2TiOqh02d7jwGsbRQApDrSDYGlEdy26A46hA_S_k/edit#heading=h.g7ntbe8ft029)

[\[4\]](#bookmark=id.ydn6f4dx3o2w)　생산 완료에는 몸 전체가 들어갈 출현 칸과 이탈 경로가 필요하다.  
1층 생산 대상은 이번 논의의 해금·크기 조건을 적용한다.　[1층 방 배치 편집기 인수인계 2절](https://chatgpt.com/library?file_id=libfile_fde3_f-b25a12067b1481919b9967c80534b531_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[유닛 생산 설계명세서 2·2-1절](https://docs.google.com/document/d/1aaX36HdhPkTsDWrhicgb8RrtI7zaGGx2/edit)　[건설 설계명세서 2-6·2-9·2-10절](https://docs.google.com/document/d/1fPd2wNXvqMrRTzNwjHmBT5bT9geQbpQhBaxvqgdRym4/edit)

[\[5\]](#bookmark=id.m7fzbrno6jkt)　기존 운반·정제와 재설치 규칙을 3번 방에 적용한다.  
어느 칸에 설치하든 운반 유닛이 입고 지점까지 갈 수 있어야 한다.　[1층 방 배치 편집기 인수인계 2절](https://chatgpt.com/library?file_id=libfile_fde3_f-b25a12067b1481919b9967c80534b531_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[자원·경제 설계명세서 12·13절](https://docs.google.com/document/d/1TqjWUEdLQXfaoFsKkcAbO4wxO7wRUOVv/edit)　[건설 설계명세서 2-6·2-9·2-10절](https://docs.google.com/document/d/1fPd2wNXvqMrRTzNwjHmBT5bT9geQbpQhBaxvqgdRym4/edit)

[\[6\]](#bookmark=id.ke4c85dx16jk)　4번 시야 검사는 3번에서 들어오는 인류를 기준으로 한다.  
이 벽은 4번 방의 초기 내부 배치다.　[1층 방 배치 편집기 인수인계 2절](https://chatgpt.com/library?file_id=libfile_fde3_f-b25a12067b1481919b9967c80534b531_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[Footprint·게이트·계단 규칙 4·6절](https://docs.google.com/document/d/1n1j9eQKpHO5rMBYN-R_trlj1K7VuO8NQ/edit)

[\[7\]](#bookmark=id.b22fedmbamst)　장난감 왕이 일반 인형 세 종류를 직접 소환한다.  
누더기 골렘의 출현 자리와 이동로는 3×3칸 몸체를 기준으로 도면에서 확인한다.　[1층 방 배치 편집기 인수인계 2절](https://chatgpt.com/library?file_id=libfile_fde3_f-b25a12067b1481919b9967c80534b531_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[장난감 왕국 캐릭터 컨셉 기획서 2·3절](https://docs.google.com/document/d/13cl2TiOqh02d7jwGsbRQApDrSDYGlEdy26A46hA_S_k/edit#heading=h.g7ntbe8ft029)　[코어·점령 설계명세서 1·3·11절](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit)

[\[8\]](#bookmark=id.q6q12pwxja1)　지도에는 문 발견과 통과를 구별해 기록한다.  
보스 공략대의 등장 조건은 추후 작성한다.　[지도 설계명세서 2·4절](https://chatgpt.com/library?file_id=libfile_fde3_f-168e8f5d22ac8191820dde61ae7a6d61_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[웨이브 주기 초안 1-1·1-3절](https://docs.google.com/document/d/1aJtFvwtm2MIrv0ftxL-XOzywdbGYtQ_F/edit)

[\[9\]](#bookmark=id.kyteog3phtt7)　점령 파티가 장치를 가져오는 기준 사건은 코어 잔해의 실제 반출이다.　[코어·점령 설계명세서 7·12절](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit)

[\[10\]](#bookmark=id.wpjfx5wqo6tf)　전투 중 방 이동에는 목적지 정원, 문 폭과 점유 조건이 함께 적용된다.  
방 안 적 인원, 방문 중인 인류, 몸이 차지하는 타일 수는 서로 다른 값이다.　[1층 방 배치 편집기 인수인계 2절](https://chatgpt.com/library?file_id=libfile_fde3_f-b25a12067b1481919b9967c80534b531_8e288d26d2948191bd7064791d3a5566&account_id=personal)　[Footprint·게이트·계단 규칙 4·6절](https://docs.google.com/document/d/1n1j9eQKpHO5rMBYN-R_trlj1K7VuO8NQ/edit)　[배치모드 설계명세서 1-5·2-1절](https://docs.google.com/document/d/12-LOU-ghvPUtUUU2Wu6QvFIDAF77WgJa-rTmok9t9dQ/edit)

[\[11\]](#bookmark=id.4al3beyelm0p)　기존 문구를 비교한 위치다.  
이 표는 1층 초안에서 무엇을 채택했는지 보여 주는 검토 기록이다.　[게임 플레이 루프 1-1·1-2절](https://docs.google.com/document/d/1I9fV9w4btkUxHG-wWJTQgS0YrZM_mHeF3z98WsnrG5A/edit)　[웨이브 주기 초안 1-1·1-3절](https://docs.google.com/document/d/1aJtFvwtm2MIrv0ftxL-XOzywdbGYtQ_F/edit)　[방 생성 알고리즘 3·4-3절](https://docs.google.com/document/d/1s_TxjRARfD88pj0plFels7iGcEWrOj0O/edit)　[유닛 생산 설계명세서 2·2-1절](https://docs.google.com/document/d/1aaX36HdhPkTsDWrhicgb8RrtI7zaGGx2/edit)　[Footprint·게이트·계단 규칙 4·6절](https://docs.google.com/document/d/1n1j9eQKpHO5rMBYN-R_trlj1K7VuO8NQ/edit)　[기존 1층 배치도](https://chatgpt.com/library?file_id=libfile_fde3_f-541dfde5fde88191a7ac1b6c76d50a5c_8e288d26d2948191bd7064791d3a5566&account_id=personal)

[image1]: <data:image/png;base64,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>

[image2]: <data:image/png;base64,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>