# **지도 설계명세서**

그림 아카이브    /    시스템 기획    /    v0.1    /    2026.12.02

누가 무엇을 알게 되었고, 그 사실이 어느 시점의 지도와 행동에 쓰이는지를 정의한다.  
아래 절 번호로 기록·정산·표시 규칙과 해당 검증 사례를 찾아갈 수 있다.

[1 종류](#bookmark=id.rtd3w76yax4x)    [2 개인 기록](#bookmark=id.xll06lly27gq)    [3 상태 변경](#bookmark=id.prglmi1p97pw)    [4 현장 전파](#bookmark=id.2ey3x2aokrhu)    [5 외부 보고](#bookmark=id.ap7mwom4h739)    [6 병합](#bookmark=id.kyjcx7ng016k)

[7 인류 화면](#bookmark=id.q0vhwajnyzhm)    [8 표시 항목](#bookmark=id.ive7868xt3vv)    [9 미니맵·진영](#bookmark=id.eyosvw2vri0x)    [10 행동](#bookmark=id.7q87jcktf7id)    [11 저장](#bookmark=id.7r6w45r3m4kv)    [12 검증](#bookmark=id.j1hqq49wwpn8)    [13 기준](#bookmark=id.lxdle1mbqaqw)    [주석](#bookmark=id.r1hx6zl5ci2s)

[지도 핵심본 열기](https://drive.google.com/open?id=1oF37_qNKlV8riBPtPHJSim6vx96Ogbo4)

# **1\. 지도 종류와 사용 주체.**

**기획의도**  같은 던전을 보더라도 플레이어와 각 유닛이 행동에 쓸 수 있는 정보의 범위를 분명히 한다.

플레이어는 던전에서 미니맵을 보고, 인류 화면에서 인류 공용 지도[\[1\]](#bookmark=id.uuymhob5b11z)를 열람한다.  
인류 대원은 각자의 개인 지도[\[2\]](#bookmark=id.3h9tgw4zojt2)로 움직이며 재출전할 때 자기 기억을 함께 사용한다.

**1-표1. 사용자별 정보의 범위**

| 종류 | 누가 사용하는가 | 무엇으로 채우고 어디에 쓰는가 |
| :---- | :---- | :---- |
| **인류 개인 지도** | 해당 대원 | 출정 때 받은 공용 기록, 개인 기억, 현장에서 보거나 전달받은 사실. 이동·탐색·후퇴에 쓴다. |
| **인류 공용 지도** | 인류 진영과 출정 파티열람 연구 후 플레이어 | 밖에서 접수한 보고를 종합한다. 인류는 출정 준비에 쓰고, 플레이어는 인류 화면에서 보고 범위를 확인한다. |
| **던전 미니맵** | 플레이어 | 현재 층의 알려진 지형과 현재 보이는 유닛을 살핀다. 클릭·드래그로 던전 카메라를 이동한다. |
| **몬스터의 지형 인지** | 플레이어 소속 몬스터 | 플레이어가 아는 지형을 공통으로 쓴다. 적·숨은 함정·시설의 현재 상태는 각 유닛의 인지 조건을 따른다. |
| **야생의 지형 인지** | 야생 유닛 | 배치된 방, 직접 관찰, 허용된 무리 내 전달 범위에서 행동한다. |

파티의 방 탐색 완료는 리더가 집결을 판단하는 결과다. 대원별 지도와 진영의 공용 기록은 각자 취득한 내용으로 갱신한다.

## **1-1. 게임 시작과 연구 해금.**

던전 미니맵은 시작부터 쓴다.  
첫 코어의 완전 활성화로 연구 계통을 연 뒤 인류 화면을 해금하고, 별도 인류 지도 열람 연구를 마치면 인류 화면에서 공용 지도를 연다.[\[3\]](#bookmark=id.6nbmo3g50e78)  
연구 이전에도 인류는 탐사·보고·지도 활용을 계속한다. 연구 완료 시점에 이미 누적된 공용 기록을 볼 수 있다.

# **2\. 개인 지도에 기록하는 조건.**

**기획의도**  길을 본 대원과 함정까지 살핀 대원이 같은 타일을 다르게 취급할 수 있게 한다.

층·방·통로는 실제로 확인한 범위에서 이어 그린다.  
타일 지형을 아는 것, 안전하다고 판단한 것, 수상해서 더 확인하려는 것은 서로 다른 상태다.

**2-표1. 대상별 취득 조건**

| 항목 | 개인이 아는 내용 | 후속 처리 |
| :---- | :---- | :---- |
| **층·방·통로·벽** | 확인한 층, 방 안에서 보인 지형, 통로의 범위와 확인한 연결. | 갈림길 입구만 보이면 뒤의 모양·길이·연결 방은 미확인으로 둔다. |
| **타일 지형** | 타일의 존재와 보이는 지형을 직접 확인하거나 구체적인 위치를 전달받는다. | 지형을 알아도 안전 확인은 별도다. 지형을 다시 보는 것만으로 안전 기록을 초기화하지 않는다. |
| **안전 확인**[\[4\]](#bookmark=id.a5vfibyrf7s2) | 인지 판정에서 타일을 안전하다고 확인했거나 해당 안전 정보를 유효하게 전달받는다. | 숨은 함정을 식별하지 못하면 실제 함정과 안전 기록이 어긋날 수 있다. 새 위험을 확인하면 해당 기록을 수정한다. |
| **수상한 타일** | 대원이 개인적으로 의심하는 지점을 보관한다. | 확인 행동의 근거로 쓴다. 의심만으로 공용 지도에 함정이나 위험 표시를 만들지 않는다. |
| **문·계단** | 문 발견, 실제 개방, 통과를 각각 기록한다. 계단 위치와 확인한 층 연결도 구분한다. | 문만 보고 건너편을 채우지 않는다. 계단 위치를 알아도 실제 개방·통행 조건이 필요하다.[\[5\]](#bookmark=id.x4fuwv5v6rzv) |

받은 정보의 범위를 지킨다. 동료가 “갈림길이 있다”고만 전하면 개인 지도에는 그 입구까지만 생긴다.

## **2-1. 출정 당시 기록과 재출전 기억.**

대원은 출정 직전의 공용 기록을 받는다. 생환 후 재출전한 대원은 자신이 계속 보유하는 사실·개인 의심도 활용한다.[\[6\]](#bookmark=id.bu72machjsmt)  
같은 사실이 다르면 실제 관측 시각을 비교한다. 수신 시각과 재출전 시각으로 원래 관측 시각을 덮어쓰지 않는다.  
현장에서 행동을 유도한 일시적 가중치는 다음 출정의 지도 사실로 넘기지 않는다.

# **3\. 대상의 위치·부재·상태 변경.**

**기획의도**  플레이어가 배치를 바꾸었을 때, 인류의 마지막 기록과 던전의 실제 상태가 달라질 수 있게 한다.

적·시설·함정은 마지막으로 유효하게 확인한 위치와 상태를 보유한다.  
새로 확인한 사실만 고친다. 같은 방을 다시 보거나 점령했다는 이유로 방 전체를 새 정보로 교체하지 않는다.[\[7\]](#bookmark=id.vzib2arl1uv6)

**3-표1. 재관측이 바꾸는 범위**

| 관측 상황 | 갱신 내용 | 추론할 수 없는 내용 |
| :---- | :---- | :---- |
| **식별한 적이 다른 타일에 나타남** | 같은 개체임을 확인하면 새 위치를 마지막 위치로 쓴다. | 소리의 방향이나 미식별 피격만으로 적 좌표를 만들 수 없다.[\[8\]](#bookmark=id.nw29b5vh02xm) |
| **시설이 있던 자리를 확인함** | 그곳이 비었다는 사실을 실제로 확인하면 오래된 위치 표시를 거둔다. | 다른 방으로 옮겼는지 파괴됐는지는 각각의 관측이 필요하다. |
| **이동·파괴·해제 상태를 확인함** | 확인한 시설 위치·파괴 상태 또는 함정 해제 상태를 고친다. | 다른 시설이나 같은 종류의 모든 함정에 일괄 적용하지 않는다. |
| **방 점령·거점 상태가 바뀜** | 관측한 방 소속 또는 후퇴·휴식 가능 여부를 해당 항목에 기록한다. | 방 전체의 새 지형·시설 정보나 현재 주둔 인원까지 얻지 않는다. |
| **시체·회수 가능한 물건을 확인함** | 실제로 식별한 대상·위치·회수 가능 사실을 기록한다. | 일반 회수물과 시체의 지도 표시는 다르다. [§8 표시 항목](#bookmark=id.ive7868xt3vv)을 따른다. |

숨은 대상이 잠시 보이지 않았다는 이유로 부재를 확정하지 않는다. 이전 위치가 비었음을 확인할 수 있었는지도 함께 판단한다.

## **3-1. 시설을 옮긴 경우.**

정찰병은 10시 서쪽 방에서 시설을 봤고, 보병은 10시 15분 동쪽 방에서 같은 시설을 식별했다.  
정찰병의 보고가 나중에 도착해도 최종 위치는 동쪽이다.  
보병이 서쪽의 빈자리만 확인했다면 서쪽 표시만 사라지고 동쪽에는 아무것도 그리지 않는다. 예전 서쪽 관측을 뒤늦게 전해 들어도 아이콘을 되살리지 않는다.[\[9\]](#bookmark=id.d7tfnwk72jz9)

# **4\. 개인 간 전달과 파티 탐색 결과.**

**기획의도**  발견자가 사망하더라도 전달이 된 사실만 다른 대원의 판단과 외부 보고에 남게 한다.

일반 사실은 송신자와 수신자가 모두 비전투이고 전파 조건을 충족할 때 전달한다.[\[10\]](#bookmark=id.hdiymua36vgk)  
같은 편의 다른 파티도 조건을 충족하면 실제로 받은 내용을 개인 지도에 기록한다.

**4-순서도1. 기록을 보유한 대원의 외부 보고   [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=map-field#G1j_ELdfdgqWB8vXWsrbe5Q-0o225qyDpO)   [\[Word 그림 갱신\]](https://drive.google.com/uc?export=download&id=1Zn7q_nG7JDfpxM326tLPaCnvbQvJax56)**

![한 대원이 받은 정보는 발견자의 생사를 따라 사라지지 않는다. 두 대원이 모두 보고해도 동일 수치 사건은 한 번만 계산한다.][image1]

한 대원이 받은 정보는 발견자의 생사를 따라 사라지지 않는다. 두 대원이 모두 보고해도 동일 수치 사건은 한 번만 계산한다.

**4-표1. 어떤 정보가 어디까지 가는가**

| 경우 | 판정과 기록 |
| :---- | :---- |
| **일반 전파**[\[11\]](#bookmark=id.uuo56rxw9jai) | 전파 거리 \= min(7, 3 \+ ⌊현재 통솔력 ÷ 25⌋)칸. 열린 문·파괴된 문·통로를 따라 도달해야 한다. 벽·닫힌 문이 막아도 범위 안에 열린 우회로가 있으면 그 경로로 판정한다. |
| **재전파** | 같은 버전을 같은 수신자에게 거듭 보내지 않는다. 새로 알거나 갱신된 사실만 이어 전하며 원래 관측 시각을 유지한다. |
| **집결·명령·코어 보고** | 방 지형 확인 완료[\[12\]](#bookmark=id.uf9ydp3unehf)는 리더의 집결 판단에 쓴다. 리더 명령은 지정 내용을 전달한다. 코어 발견 보고는 코어 위치만 전한다. 다른 대원의 미확인 타일까지 복사하지 않는다. |
| **일시 판단과 소리** | 위험 수치 자체·개인 의심은 일반 사실 전파에서 제외한다. 교전 발견·사망·명령·소리는 각자 정해진 인지·전파 규칙을 쓴다. |

예를 들어 동료가 들은 것이 코어 좌표뿐이면 받은 대원은 그 좌표를 알 수 있다. 사이 통로는 자기 지도로 확인한 범위까지만 경로에 쓴다.

# **5\. 외부 보고와 출정 시점.**

**기획의도**  대원이 실제로 던전을 벗어난 시점과 다음 파티가 가져가는 지도의 기준 시점을 고정한다.

정상 귀환·후퇴·도주, 점령대 외출자[\[13\]](#bookmark=id.gk6fatadrq2q) 모두 **0층에서 바깥으로 완전히 퇴장할 때** 보유 내용을 접수한다.[\[14\]](#bookmark=id.2stolbse0n9u)  
1층에서 0층에 도착하거나 내부 거점에서 휴식하는 동안에는 개인 기록으로 남는다.

**5-순서도1. 웨이브 결과 종합과 다음 파티 출발   [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=map-wave#G1j_ELdfdgqWB8vXWsrbe5Q-0o225qyDpO)   [\[Word 그림 갱신\]](https://drive.google.com/uc?export=download&id=1Zn7q_nG7JDfpxM326tLPaCnvbQvJax56)**

![생환·사망이 모두 결정되면 접수분을 종합한다. 억류·잔류로 결과가 미정이면 다음 정규·특수 파티 중 먼저 출정하는 파티의 출발 직전까지 접수된 보고로 마감한다.][image2]

생환·사망이 모두 결정되면 접수분을 종합한다. 억류·잔류로 결과가 미정이면 다음 정규·특수 파티 중 먼저 출정하는 파티의 출발 직전까지 접수된 보고로 마감한다.

**5-표1. 예외와 늦은 귀환**

| 시점 | 공용 지도와 다음 파티 |
| :---- | :---- |
| **접수된 보고 0건** | 유지 중인 공용 기록을 그대로 사용한다. 미보고를 대상 부재나 방 안전의 근거로 쓰지 않는다. |
| **마감 후 추가 생환** | 새로 들어온 위치·상태는 원래 관측 시각으로 병합한다. 수치는 같은 사건의 이미 반영한 값과의 차액만 반영한다. 이미 출발한 파티에는 소급하지 않는다. |
| **외출자 귀환 경로** | 점령대 외출자가 아는 경로를 따라 밖으로 나가다가 실제로 새 갈림길을 봤다면 보고한다. 외출을 위해 미확인 경로를 추가 탐색하지 않는다. |
| **보스 공략대 전멸**[\[15\]](#bookmark=id.ca1tamjub52) | 전멸 판정 기한은 다음 정규 웨이브 기준을 따른다. 해당 위험도 \+30은 1회 반영하며 늦은 생환으로 취소하지 않는다. 지도 정산 때문에 중복 지급하지 않는다. |

인류 진영은 마감 후 갱신되는 공용 지도를 보유한다. 출정한 대원은 출발 시점에 받은 기록과 이후 실제 현장에서 알게 된 내용으로 움직인다.

# **6\. 사실 기록과 대표 가중치 병합.**

**기획의도**  서로 다른 보고가 들어와도 지도에는 한 장소가 남고, 같은 사건으로 수치가 중복 상승하지 않게 한다.

위치·상태는 같은 대상·항목에서 실제 관측 시각이 더 늦은 사실을 채택한다.[\[9\]](#bookmark=id.d7tfnwk72jz9)  
시각까지 같으면 직접 경험, 직접 목격, 간접 정보 순이다. 수신·퇴장·정산 시각은 이 우선순위를 바꾸지 않는다.

**6-순서도1. 사실과 수치를 종합하는 순서   [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=map-merge#G1j_ELdfdgqWB8vXWsrbe5Q-0o225qyDpO)   [\[Word 그림 갱신\]](https://drive.google.com/uc?export=download&id=1Zn7q_nG7JDfpxM326tLPaCnvbQvJax56)**

![장소는 좌표를 평균하지 않는다. 대표 가중치는 같은 사건에서 실제로 확보한 정보 유형의 대표 변화량을 사용한다.][image3]

장소는 좌표를 평균하지 않는다. 대표 가중치[\[16\]](#bookmark=id.jg8w0gtsze08)는 같은 사건에서 실제로 확보한 정보 유형의 대표 변화량을 사용한다.

## **6-1. 수치의 분모와 늦은 보고.**

동일 사건·이벤트·대상·가중치·정보 유형·변화량은 한 건으로 처리한다.  
한 유형의 대표 변화량은 사건표에서 읽는다. 직접 경험 5, 직접 목격 3, 간접 2 중 접수된 유형의 비율값만 분모에 넣는다. 저장은 소수로 유지하고 게임 적용 시 원 연산 규칙에 따라 소수점 아래를 버린다.

**6-표1. 같은 사건으로 늦게 보고가 들어온 계산 예**

| 순서 | 계산과 전역 반영 |
| :---- | :---- |
| **간접만 먼저 보고** | 사건표의 예시 변화량이 간접 \+1.5라면 전역 \+1.5를 반영한다. 같은 간접 보고가 한 번 더 와도 추가량은 0이다. |
| **직접 목격 \+3이 늦게 도착** | (3 × 3 \+ 1.5 × 2\) ÷ (3 \+ 2\) \= 2.4. 이미 1.5를 더했으므로 \+0.9만 반영한다. |
| **반대 순서로 도착** | 직접 목격 \+3만 먼저 반영했다면 최종값 2.4에 맞춰 −0.6을 반영한다. |

같은 함정을 동·서로 다르게 보고한 경우에는 숫자 병합을 사용하지 않는다. 원래 관측 시각이 같은 직접 목격과 간접 정보라면 직접 목격한 위치를 사용한다.

# **7\. 인류 화면에서 공용 지도 열람.**

**기획의도**  플레이어가 인류의 입장에서 다음 침공에 알려진 길을 살펴보고 다시 전장으로 돌아가게 한다.

층 전환 목록에서 인류 화면으로 들어간 뒤 지도를 연다.  
인류 화면과 별도 지도 열람 연구가 필요하다. 공용 기록의 생성은 플레이어의 열람과 무관하게 진행한다.

**7-표1. 진입부터 닫기까지의 조작**

| 행동·조건 | 화면 반응 |
| :---- | :---- |
| **지도 열기·층 선택** | 보고로 알려진 층을 선택해 그 층의 공용 기록을 표시한다. 아직 보고가 없으면 빈 상태를 안내한다. 미도달 층의 번호·구조를 미리 노출하지 않는다. |
| **휠 확대·축소** | 작은 배율에서는 공통 분류 아이콘을 사용한다. 확대하면 보고를 통해 식별된 종류까지 구분한다. 여러 기록을 묶어 표시하는 수는 기록 건수다. |
| **지도 드래그** | 보고된 지도를 옮겨 본다. 신규 보고가 들어오더라도 보고 있던 위치를 강제로 옮기지 않는다. |
| **방 또는 아이콘 클릭** | 선택 지점 가까이에 작은 정보창을 연다. 다른 대상을 누르면 내용을 바꾸고, 빈 곳이나 Esc를 누르면 열린 정보창을 닫는다. |
| **탐사 상태 보기** | 기본은 꺼짐이다. 켜면 지형만 본 타일과 안전까지 확인한 타일을 구분한다. 개인의 의심이나 확인하지 않은 함정은 표시하지 않는다. |
| **닫기** | 지도 창을 닫고 인류 화면으로 돌아간다. 열람 중에도 출정·이동·던전 시간이 계속 흐른다. |

플레이어는 지형과 마지막 보고를 읽을 수 있다. 지도 클릭을 인류 이동·지시나 야전도감 열기로 연결하지 않는다.

## **7-1. 정보창과 열람 범위.**

방을 누르면 보고된 방 소속과 확인된 거점 여부 등 그 방에서 허용한 정보만 읽는다.  
대상을 누르면 식별된 이름·분류와 마지막으로 알려진 상태를 읽는다. 보고자, 수치 가중치, 관측 시각, 웨이브별 변화 목록은 표시하지 않는다.  
플레이어는 현재의 공용 지도를 열람한다. 대원별 개인 지도 열람과 과거 웨이브별 다시 보기는 이번 범위에서 제공하지 않는다.

# **8\. 인류 공용 지도에 그리는 항목.**

**기획의도**  공용 지도가 인류가 보고한 탐사 기록이라는 점을 지도 이미지와 아이콘으로 읽히게 한다.

층마다 인류가 아는 방·통로·물체 위치만 겹쳐 그린다.  
확인된 정보와 지도 화면에 공개할 항목을 각각 판정한다. 시체처럼 행동에 쓰되 화면에 그리지 않는 기록도 있다.

**8-표1. 보고 내용과 지도 표기**

| 보고된 항목 | 화면 표기 | 범위와 예외 |
| :---- | :---- | :---- |
| **층·방·통로** | 알려진 지형을 지도 이미지로 표현한다. | 미개방·미확인 방은 안개로 가린다. 방마다 새 장식 무늬를 부여하지 않는다. |
| **문·갈림길** | 문 위치와 확인된 연결을 그린다. 문 너머가 미확인이면 짧은 선 끝에 물음표를 붙인다. | 발견·열기·통과는 내부에 보관한다. 개폐 상태나 행동 이력을 지도 기호로 나누지 않는다. |
| **방 소속·인류 거점** | 마지막 보고의 방 소속을 윤곽으로, 소속 미상을 중립으로 처리한다. 후퇴·휴식 가능한 인류 거점은 깃발로 표시한다.[\[17\]](#bookmark=id.cenbyoza3e3c) | 뒷방이 계속 거점이면 앞방과 뒷방에 모두 깃발을 둔다. 병력 이동·충원 지정만으로 깃발을 옮기지 않는다. |
| **몬스터·함정·시설·회수물** | 마지막으로 식별된 던전 측 대상을 분류 아이콘으로 그린다. 알려진 종류까지 표시한다. | 이미 알려진 층에서 정확한 위치만 보고되면 빈 지형 위에 아이콘만 둔다. 주변 길을 새로 그리지 않는다. |
| **인류 유닛·방어 건물·함정** | 인류 측 지도 기호는 거점 깃발만 쓴다. | 개별 인원·이동 위치·인류 방어 건물·인류 함정을 표시하지 않는다. |
| **시체·전멸 흔적·미식별 공격** | 아이콘과 방 정보창의 안내에서 생략한다. | 회수 가능한 시체도 일반 회수물 아이콘으로 우회 표시하지 않는다. 소리 방향·미식별 피격만으로 적 위치를 만들지 않는다. |

확인되지 않은 지형과 보고된 대상 좌표를 분리하면, 멀리 있는 코어를 전해 들어도 그곳으로 가는 길까지 드러나지 않는다.

## **8-1. 마지막 확인 정보의 표시.**

공용 지도는 마지막 유효 기록을 사용한다. 출처·관측 시각은 병합에 보관하되 지도에 시각표나 이전 존재·부재 목록을 붙이지 않는다.  
위치가 더는 유효하지 않다고 확인·보고되면 이전 아이콘을 거둔다. 새 위치가 알려진 경우에만 그곳에 다시 표시한다.

# **9\. 던전 미니맵과 진영별 지형 인지.**

**기획의도**  플레이어가 방어해야 할 방으로 빠르게 시점을 옮기고, 몬스터와 야생이 사용할 수 있는 위치 지식의 범위를 유지한다.

던전 미니맵은 기본 던전 화면 우측에 현재 층을 표시한다.  
소유 방의 지형 전체와 아군이 있는 방에 문·통로로 직접 연결된 인접 방[\[18\]](#bookmark=id.7na9vctjlwje)의 지형을 표시한다. 닫힌 문도 인접 관계에 포함한다.

**9-표1. 던전 미니맵의 노출과 조작**

| 대상·입력 | 허용 범위 |
| :---- | :---- |
| **지형·안개** | 현재 보이는 방은 현재 지형을, 기존에 알았으나 현재 보이지 않는 곳은 어둡게 표시한다. 한 번도 알지 못한 방은 안개로 남는다. |
| **유닛·주요 구조** | 현재 보이는 유닛은 진영색 점으로, 입구·계단·코어·알려진 문은 주요 구조 기호로 표시한다. 점을 겹친 유닛 수로 환산하지 않는다. |
| **은신·함정·시설** | 가시성 판정을 통과하지 못한 유닛·숨은 함정은 보이지 않는다. 일반 함정·시설을 미니맵 아이콘으로 늘어놓지 않는다. |
| **클릭·드래그** | 같은 층의 지정한 지점으로 카메라를 이동한다. 안개 속도 지정할 수 있다. 배치 모드에서 기존 선택·명령은 유지하고 부대 이동이나 시야 개방을 일으키지 않는다. |
| **0층과 입구 계단** | 0층은 항상 볼 수 있다. 배치할 수 없으며 던전 입구 계단은 인류만 이용한다. 0층 진입과 던전 바깥 퇴장은 별도 사건이다. |

닫힌 문 너머의 지형이 알려져 있어도 숨은 적의 현재 위치나 함정은 여전히 인지 조건을 따르며, 실제 이동에는 문 통행 조건이 적용된다.

## **9-1. 몬스터와 야생.**

**몬스터**는 플레이어가 파악한 지형 전체를 사용한다. 신규 생산·배치된 몬스터도 같은 소유 방·인접 방 지형을 안다. 개인별 지형 탐사 이력을 다시 쌓지 않는다.  
적 위치·은신·함정·시설 작동 상태, 전투 목표 획득은 해당 유닛의 인지·전파·명령 규칙을 따른다. 비인접 방의 현재 배치·시설 상태는 원격 갱신하지 않으며, 화면에 표시된 유닛도 몬스터의 자동 공격 후보가 되려면 직접 인지 조건을 충족해야 한다.

**야생 유닛**은 배치된 방과 직접 관측했거나 같은 무리에서 유효하게 전달받은 내용으로 행동한다. 기존 활동 범위를 지키며 인류 공용 지도·몬스터 공통 지형을 받지 않는다.

# **10\. 지도 정보가 인류 행동에 미치는 영향.**

**기획의도**  탐사 기록이 다음 침공의 선택을 바꾸되, 실제 진입·전투·점령 판정과 충돌하지 않게 한다.

각 대원은 자기에게 알려진 길과 목적지로 경로를 고른다.[\[19\]](#bookmark=id.ua76i5d02a74)  
지도를 열거나 위치를 기록한 것만으로 임무·조사·이해도·위험도·장비 성장의 별도 사건을 완료하지 않는다.

**10-표1. 행동별 지도 사용**

| 행동 | 지도에서 참조하는 값 | 실제로 필요한 판정 |
| :---- | :---- | :---- |
| **탐색·집결** | 방의 지형 확인 범위와 이미 수행한 탐색을 참조한다. | 실제로 본 타일만 지형 탐색에 집계한다. 같은 타일은 중복 집계하지 않는다. 리더는 방 확인 완료를 집결 판단에 쓴다. |
| **소탕 후보** | 외부에 보고된 몬스터 발견과 확인된 문·접근 경로를 쓴다. | 조우한 방만으로 출발 방까지 특정하지 않는다. 발급 가능 임무와 확률을 비교해 편성한다. |
| **이동·재탐색** | 개인 지도상 이어지는 길로 접근한다. 목적지 좌표만으로 미확인 복도를 생성하지 않는다. | 막힌 문, 새 벽, 몸체 크기·통과 조건을 현장에서 만나면 문 조작·파괴·우회 등 기존 경로 판정을 따른다. |
| **점령·후퇴·휴식** | 확인된 적·방어 시설·야생 생산 시설과 통로의 함정 등 해당 위치의 정보를 참조한다. | 새 위험을 확인한 범위만 수정한다. 방 전체의 기존 탐사 결과를 일괄 지우지 않는다. 거점의 후퇴·휴식 가능 여부는 점령 규칙에 따른다. |
| **충원·거점 이동** | 새 출정 파티는 출정 시점의 공용 기록을 받는다. 현장 대원은 개인 지도와 유효한 전달을 사용한다. | 배정된 충원병의 합류 목적지가 갱신돼도 모르는 통로·병력 배치까지 생기지 않는다.[\[20\]](#bookmark=id.ca9ha2jkns4b) |
| **회수·성장** | 이미 확인·보고된 회수물·시체는 회수 판단에 쓸 수 있다. 거점 외출자는 나가는 길에 본 사실을 보고할 수 있다. | 조사·운반·반출·장비 성장의 성립은 담당 규칙을 따른다. 지도 아이콘을 보고 물품이나 보상을 지급하지 않는다. |
| **계단·다음 층** | 계단의 알려진 위치·연결은 경로에 쓴다. | 계단이 있는 보스방을 클리어하고 그 방 코어를 완전 활성화해야 다음 층 계단이 열린다. 이미 열린 계단은 코어 파괴로 다시 닫히지 않는다. |

합류할 때 리더 위치는 현재 목적지로 갱신된다. 대원은 개인 지도에서 거기까지의 경로를 찾는다. 방 테두리와 인류 깃발은 마지막 보고를 읽는 기호다. 플레이어의 건설 권한·실제 소유권·전투 목표 지정은 담당 시스템에서 판정한다.

예시  정찰병이 다른 방의 코어 좌표를 들었더라도 닫힌 문 뒤의 길을 모르면 아는 마지막 지점부터 탐색한다. 보고한 생환자가 나오면 다음 파티도 그가 실제로 확인한 연결까지만 이용한다.

# **11\. 저장 항목과 재처리 기준.**

**기획의도**  도중 저장·불러오기, 귀환 지연, 같은 보고 재접수 후에도 지형과 수치가 같은 결과를 내게 한다.

아래는 결과를 재현하기 위해 유지할 논리 항목이다.  
실제 던전 상태, 개인 기억, 밖에서 접수한 보고, 이미 출발한 파티가 받은 기록을 독립적으로 복원할 수 있어야 한다.

**11-표1. 보관 단위와 갱신 기준**

| 보관 단위 | 필수 정보 | 기존 값을 바꾸는 시점 |
| :---- | :---- | :---- |
| **위치·상태 사실** | 층·방·타일 또는 문·연결, 대상 식별 정보, 항목·값, 실제 관측 시각, 출처, 동일 사실의 버전. | 같은 대상·항목의 최신 유효 관측을 채택한다. 부재를 확인한 위치도 오래된 보고를 판별할 수 있게 남긴다. |
| **대원 개인** | 출발할 때 받은 사실, 보유·전달받은 범위, 개인 의심, 문 발견·개방·통과, 실제 확인한 안전 상태. | 직접 관측 또는 유효한 전달 때 변경한다. 사망자의 미전달 정보는 다른 대원이나 공용 기록에 복사하지 않는다. |
| **외부 접수·웨이브** | 보고 주체, 웨이브, 퇴장 여부, 접수된 내용, 생사·잔류, 마감 여부와 시점. | 0층 밖 퇴장에서 접수한다. 동일 귀환 재처리는 접수 1회로 취급한다. |
| **인류 공용·출정 기록** | 공용 최신 사실과 출정 파티가 실제 받은 시점의 내용. 동일 사건의 이전 기여량. | 정산과 늦은 보고로 공용 기록을 변경한다. 이미 출발한 대원의 기존 보유분을 원격 갱신하지 않는다. |
| **수치 사건** | IncidentID·EventID·TargetID·WeightType·InfoType·ChangeValue. 유형별 대표 변화량과 이전 전역 반영값. | 입력 중복을 제거하고 새 전역 반영값과 기존값의 차액을 저장한다. 소수 저장값을 유지한다. |

문·함정·거점처럼 한 지점에 여러 사실이 있어도 항목별로 갱신한다. 문을 나중에 보았다고 같은 방의 함정이나 거점 상태까지 최신으로 바꾸지 않는다.

## **11-1. 같은 시점의 정산과 출정.**

출정 직전까지 접수된 보고를 먼저 마감하고, 그 결과를 출정 파티에 지급한 뒤 출발을 확정한다.  
저장·불러오기나 재시도로 이 구간을 다시 지나도 같은 파티에 다른 출정 기록을 지급하거나 같은 사건을 두 번 가산하지 않아야 한다.  
공용 지도 갱신은 이후 출정에 쓰인다. 이미 입장한 대원은 현장에서 유효하게 전달받은 사실을 추가할 수 있다.

# **12\. 구현 검증 사례.**

**기획의도**  지도 상태·인류 행동·플레이어 표시가 서로 어긋나기 쉬운 상황을 재현 가능한 사례로 고정한다.

각 행은 새 판 또는 명시한 저장 지점에서 독립적으로 실행한다.  
판정 시 개인 지도, 공용 기록, 화면 표기, 사건별 전역 반영량을 해당 행에 맞춰 대조한다.

**12-표1. 발견·보고·병합 검증**

| 사례 | 준비와 행동 | 기대 결과 |
| :---- | :---- | :---- |
| **01 · 발견자 사망** | 가가 갈림길과 함정을 본 뒤 나에게 갈림길만 전달한다. 가는 사망하고 나만 0층 밖으로 나간다. | 나의 보고에 갈림길만 남는다. 함정·건너편 지형·안전 상태를 추가하지 않는다. |
| **02 · 0층 경계** | 가가 1층에서 0층에 올라온 뒤 저장·불러오기한다. 이후 밖으로 나간다. | 0층에는 미접수, 퇴장 뒤 접수 1건이다. 재처리해도 1건이다. |
| **03 · 미결 대원과 특수 출정** | 가가 보고하고 나가 억류된 상태에서 특수 파티가 먼저 출발한다. 이후 나가 생환하고 다음 정규 파티가 출발한다. | 특수 파티는 가의 정보로 출발한다. 공용 지도·다음 정규 파티에 나의 새 사실이 반영된다. 특수 파티의 보유 정보는 그대로다. |
| **04 · 늦은 수치·중복** | 같은 사건을 간접 \+1.5로 정산한 뒤 직접 목격 \+3, 같은 직접 목격 사본을 순서대로 접수한다. 반대 순서도 실행한다. | 최종 2.4. 추가 반영은 \+0.9와 0이다. 반대 순서의 추가분은 −0.6이다. |
| **05 · 빈자리와 옛 소식** | 시설의 서쪽 존재, 그 자리가 비었다는 더 늦은 확인, 첫 존재 보고 사본 순으로 접수한다. | 서쪽 아이콘이 사라진다. 옛 보고가 이를 복구하지 않으며 새 위치는 확인될 때까지 비어 있다. |
| **06 · 보고 없는 마감** | 출정 전에 전원 사망 또는 전원 미귀환으로 외부 접수분이 0인 상태를 만든다. | 공용 지도는 직전 상태다. 아무도 보고하지 않은 새 길·전멸 장소가 생기지 않는다. |
| **07 · 점령대 외출** | 외출자가 기존 귀환 경로를 지나며 새 갈림길 입구를 직접 보고 0층 밖으로 퇴장한다. | 본 입구까지만 접수한다. 옆길 안쪽이나 추정 목적지는 알지 못한다. |

03번은 정규 파티가 먼저 출발하는 순서로도 반복한다. 02번은 외출자와 일반 귀환자 모두 같은 퇴장 경계를 쓰는지 확인한다.

# **12-1. 화면과 행동 검증.**

**12-1-표1. 지형·표시·행동 검증**

| 사례 | 준비와 행동 | 기대 결과 |
| :---- | :---- | :---- |
| **08 · 안전과 미식별 함정** | 함정이 있는 타일을 가가 안전하다고 판단한다. 단순히 지형을 한 번 더 보고, 이후 함정을 실제 발견·보고한다. | 다시 보기만 하면 안전 기록이 유지된다. 발견·보고 뒤 해당 타일의 위험 정보만 갱신된다. |
| **09 · 문과 원격 좌표** | 문 위치와 멀리 있는 코어 좌표만 전달받은 대원이 생환한다. 이미 알려진 층의 공용 지도를 연다. | 문 끝에 짧은 선과 물음표가 보인다. 코어는 아이콘만 보이고 사이 지형과 이동 경로는 생기지 않는다. |
| **10 · 거점 둘과 시체** | 앞·뒷방이 모두 이용 가능한 거점으로 보고된 뒤 병력이 앞으로 이동한다. 회수 가능한 시체도 보고한다. | 두 깃발이 남는다. 인류 유닛·인류 방어 시설·시체는 화면에 나타나지 않는다. 인류는 시체 보고를 회수 판단에 쓸 수 있다. |
| **11 · 미니맵과 안개** | 배치 모드에서 유닛을 선택하고 안개 속을 클릭·드래그한다. 닫힌 문으로 연결된 인접 방에 미탐지 은신 적을 둔다. | 현재 층 카메라만 움직인다. 선택과 기존 명령이 유지된다. 인접 방 지형은 알지만 숨은 적의 점·자동 목표는 생기지 않는다. |
| **12 · 대원 기억과 소속** | 같은 방에서 소속에 대한 같은 시각의 간접·직접 목격과 다른 시각의 실제 관측을 준비한다. 재출전 대원의 개인 기록과 대조한다. | 최근 실제 관측이 우선이다. 같을 때 직접 목격이 간접보다 앞선다. 한 방 소속만 바뀌고 나머지 지형은 보존된다. |
| **13 · 연구와 보고 0건** | 첫 보고보다 먼저 지도 열람 연구를 끝낸 경우와, 보고가 먼저 쌓인 뒤 연구를 끝낸 경우를 각각 연다. | 전자는 빈 상태다. 후자는 누적된 보고를 즉시 본다. 공개 전에도 인류 파티는 출정 때 받은 기록을 쓴다. |
| **14 · 계단 개방** | 계단이 있는 보스방을 클리어하고 코어 완전 활성화 전후를 비교한다. 열린 뒤 코어를 파괴한다. | 클리어 직후에는 잠김, 완전 활성화 후 열린다. 파괴 뒤에도 개방은 유지된다. 인류 지도에는 따로 확인·보고한 연결만 생긴다. |

같은 순서를 출정 직전 저장으로 한 번 더 재현한다. 확인 범위, 표기 항목, 수치 반영량이 첫 실행과 같아야 한다.

# **13\. 연계 규칙과 적용 위치.**

**기획의도**  다른 시스템 문서에서 무엇을 넘겨받는지, 지도 규칙의 변경이 어디에 반영되어야 하는지 명시한다.

아래 문서명은 해당 기준 문서로 연결된다.  
대상별 수치·보상·전투 판정은 원문에서 관리하고 이 문서는 사실 보유·보고 시점·지도 표시를 관리한다.

**13-표1. 기준 문서와 연결**

| 주제 | 지도에 적용하는 기준 |
| :---- | :---- |
| **개인 탐색·집결** | 실제 관측 범위, 개인 지도와 방 지형 확인 완료를 구분한다. |
| **인지·전파** | 일반 사실·소리·명령·사망 전달의 유효성을 판정한다. |
| **병합·수치** | 사실은 관측 시각으로, 사건별 수치는 출처 유형별로 처리한다. |
| **귀환·점령·외출** | 0층 밖 퇴장, 내부 거점 전달, 점령 이후 개인 지도 유지, 외출자의 보고를 연결한다. |
| **미니맵·경로·계단** | 소유·인접 방의 관찰, 크기와 문 통과, 보스방 코어 완전 활성화를 각각 판정한다. |
| **충원·전멸** | 현재 합류 목적지와 개인 경로를 구분하고 보스 공략대 전멸의 별도 마감 시점을 따른다. |

문·계단을 화면에 표시하는 시점과 실제 통과 가능한 시점은 별개다. 화면 작업은 §7\~9를, 이동·점령 처리는 §10과 위 담당 원문을 함께 본다.

**개인 탐색·집결**    [파티 목표와 개인 지도 §4](https://docs.google.com/document/d/15b1fk34uoS3WAqh_aOy0e-rB8fYe3CvDVmNP4NS5-sQ/edit?tab=t.0#heading=h.udkrqyc88g6m)    [파티 이동·집결·보고 §7](https://docs.google.com/document/d/1ah1hRzFYmsVrGNiKC8DYlV3tg9eztAbSjK6V1eqNMpk/edit?tab=t.0#heading=h.17643mk7n2dw)

**인지·전파**    [인지·정보판정](https://docs.google.com/document/d/1EIhE7f_noF01UMQHUQxorgvcbtR77GwB/edit)    [전파·소리·간접인지](https://docs.google.com/document/d/1-oug_Mi0EFkP38XqCrdPSwTa4JFYXu0Y/edit)

**병합·수치**    [대표 가중치 §§8\~10](https://docs.google.com/document/d/1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl/edit)    [연산공식 §6](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.31p6j4fxwgm5)    [§24](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.ag2qpcq4cfdi)

**귀환·점령·외출**    [후퇴·도주 §7-2](https://docs.google.com/document/d/1D1CzLmywYrdkWLHijLsANmKT_rWOzsO5udBDAKZUjUg/edit?tab=t.0#heading=h.5vh9o82vdlq7)    [코어·점령 §17-1](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.2wgufk0wtd1)    [§18](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.lpnc9l3xtch2)

**미니맵·경로·계단**    [코어·점령 §5](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.1gtxeioc69pg)    [이동 경로 §§9\~10](https://docs.google.com/document/d/1v2Z5AsPoplE2SOJllUWIvmyOUc2l8U8lmplWid7CijA/edit?tab=t.0#heading=h.3q1a7kbe807)    [코어·점령 §3](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.y9tcjq8drmcw)

**충원·전멸**    [파티 구성 §3-2](https://docs.google.com/document/d/1fhf0QR9FKO71PgBwbhJMbGvPZZSrsP-m/edit?tab=t.0#heading=h.qv2ktoihrms4)    [코어·점령 §14-2](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.cewknl3kraap)

# **주석**

[\[1\]](#bookmark=id.mna5a6fe62h8)  공용 지도는 인류 진영이 밖으로 전달받아 종합한 탐사 기록이다.  [대표 가중치 §10 전역 반영](https://docs.google.com/document/d/1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl/edit?tab=t.0#heading=h.dso7eksyg231)  [코어·점령 §18 외부 기록](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.lpnc9l3xtch2)

[\[2\]](#bookmark=id.fgbryvyppgfz)  개인 지도는 한 대원이 직접 알았거나 실제로 전달받은 위치·상태 기록이다.  [파티 목표 §4 개인 지도](https://docs.google.com/document/d/15b1fk34uoS3WAqh_aOy0e-rB8fYe3CvDVmNP4NS5-sQ/edit?tab=t.0#heading=h.udkrqyc88g6m)

[\[3\]](#bookmark=id.d4h1ng4xa72f)  출정 정보와 인류 지도 열람은 서로 다른 연구 기능이다. 인류 화면의 시간은 던전과 함께 진행한다.  [코어·점령 §3 인류 진영 확인 연구](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.y9tcjq8drmcw)

[\[4\]](#bookmark=id.38lcf96kidwm)  안전 확인은 관찰자의 인지 결과다. 식별에 실패한 함정이 실제 타일에 남을 수 있다.  [인지·정보판정 §§19\~23](https://docs.google.com/document/d/1EIhE7f_noF01UMQHUQxorgvcbtR77GwB/edit)

[\[5\]](#bookmark=id.szfayc3ouowk)  계단이 있는 보스방 코어를 플레이어가 완전 활성화하면 다음 층 계단이 열린다.  [코어·점령 §3 코어 완전 활성화](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.y9tcjq8drmcw)

[\[6\]](#bookmark=id.awu8epjdmkdm)  재출전 대원은 출정 때 받은 공용 지도와 개인 기억을 함께 사용한다. 같은 사실은 실제 관측 시각을 비교한다.  [대표 가중치 연산공식 §5](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.yfm2eymvbgqm)  [같은 문서 §24](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.ag2qpcq4cfdi)

[\[7\]](#bookmark=id.yhsyo09u7xun)  점령 뒤에도 개인 지도는 보존한다. 문·벽·시설은 새로 알게 된 부분부터 갱신한다.  [코어·점령 §17-1 개인 지도 갱신](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.2wgufk0wtd1)

[\[8\]](#bookmark=id.mx00u21yh356)  소리로 얻은 방향·추정 지역은 확인 행동의 근거다. 소리만으로 대상의 좌표를 만들지 않는다.  [전파·소리·간접인지 §§13\~17](https://docs.google.com/document/d/1-oug_Mi0EFkP38XqCrdPSwTa4JFYXu0Y/edit)

[\[9\]](#bookmark=id.blrqj0lmyc8l)  위치와 상태는 마지막 실제 관측 시각과 정보 출처를 기준으로 병합한다.  [대표 가중치 §8-4](https://docs.google.com/document/d/1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl/edit?tab=t.0#heading=h.dam4qczgwya1)  [대표 가중치 연산공식 §24](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.ag2qpcq4cfdi)

[\[10\]](#bookmark=id.owc4lvlh9aui)  전파는 상대가 받을 수 있는 거리와 연결 경로에서 보유한 사실을 전달하는 일이다.  [전파·소리·간접인지 §§5\~9·11\~13](https://docs.google.com/document/d/1-oug_Mi0EFkP38XqCrdPSwTa4JFYXu0Y/edit)

[\[11\]](#bookmark=id.1fv71qnz8vzz)  07\_A 전파 연산공식이 거리·도달을 판정한다. 일반 사실, 사망 정보, 명령은 각자의 전파 조건을 쓴다.  [전파·소리·간접인지 §§6\~13](https://docs.google.com/document/d/1-oug_Mi0EFkP38XqCrdPSwTa4JFYXu0Y/edit)

[\[12\]](#bookmark=id.vn5ivoj6awvb)  방 지형 확인 완료는 파티원이 본 범위를 합친 결과다. 리더는 집결 판단에 이 결과를 쓴다.  [파티 목표 §7-2 방 확인 완료](https://docs.google.com/document/d/15b1fk34uoS3WAqh_aOy0e-rB8fYe3CvDVmNP4NS5-sQ/edit?tab=t.0#heading=h.1fchncuoehek)  [파티 이동·집결·보고 §7](https://docs.google.com/document/d/1ah1hRzFYmsVrGNiKC8DYlV3tg9eztAbSjK6V1eqNMpk/edit?tab=t.0#heading=h.17643mk7n2dw)

[\[13\]](#bookmark=id.r0t06xxjea4q)  점령대 외출자는 성장 연출로 잠시 던전 밖에 나갔다가 다음 파티와 재입장하는 주둔 대원이다.  [코어·점령 §§18-1\~2 장비 성장과 외출](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.xr9l3kdsj8d7)

[\[14\]](#bookmark=id.oc4f181f3ncx)  지도 보고의 외부 이탈 경계는 0층 바깥 퇴장이다. 거점에서의 정보 전달은 현장 전파다.  [후퇴·도주 §7-2](https://docs.google.com/document/d/1D1CzLmywYrdkWLHijLsANmKT_rWOzsO5udBDAKZUjUg/edit?tab=t.0#heading=h.5vh9o82vdlq7)  [층 구조 및 점령 규칙 §6](https://docs.google.com/document/d/16AycF_jxvti5ym52rgO4dvnSh1ov4aEs/edit)

[\[15\]](#bookmark=id.c9tt53v2ter1)  보스 공략대의 전멸 판정 기한과 위험도 가산은 지도에 담길 발견 사실과 따로 적용한다.  [파티 구성 §3-2](https://docs.google.com/document/d/1fhf0QR9FKO71PgBwbhJMbGvPZZSrsP-m/edit?tab=t.0#heading=h.qv2ktoihrms4)  [대표 가중치 연산공식 §13-1](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.l7qylzd4771o)

[\[16\]](#bookmark=id.lnbwg7y3jzvl)  대표 가중치는 이해도·위험도·흥미도다. 같은 사건의 변화량은 보고에 있는 출처별로 병합한다.  [대표 가중치 연산공식 §6 생존자 전역 반영](https://docs.google.com/document/d/1gYdj-1qJAdwvscXeXj938vMbmK1gl_IM/edit?tab=t.0#heading=h.31p6j4fxwgm5)

[\[17\]](#bookmark=id.js5up41837m0)  기초 거점과 방어 거점은 인류가 후퇴·휴식할 수 있는 곳이다. 주둔·충원 지정은 따로 관리한다.  [코어·점령 §12-1](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.bmqswm8gn9ih)  [코어·점령 §§14-3·14-6\~7](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.xx1c9saidw64)

[\[18\]](#bookmark=id.m4e1q9y3sg73)  아군이 있는 방에 문·통로로 직접 연결된 방은 인접 방이다. 닫힌 문도 이 연결 관계를 유지한다.  [코어·점령 §§5\~5-1](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.1gtxeioc69pg)  [시야·인지범위·가시성 §1](https://docs.google.com/document/d/1l8NAxmaDledyNaBlslKFR05RxQ_GPvHq/edit)

[\[19\]](#bookmark=id.sz5yy59oaih)  인류는 개인 지도에서 경로를 찾고, 실제 이동 시 몸체·문·장애물·방 진입 조건을 확인한다.  [이동 경로 §§9\~10](https://docs.google.com/document/d/1v2Z5AsPoplE2SOJllUWIvmyOUc2l8U8lmplWid7CijA/edit?tab=t.0#heading=h.3q1a7kbe807)  [파티 목표 §4](https://docs.google.com/document/d/15b1fk34uoS3WAqh_aOy0e-rB8fYe3CvDVmNP4NS5-sQ/edit?tab=t.0#heading=h.udkrqyc88g6m)

[\[20\]](#bookmark=id.xkar63ozttnw)  이미 배정된 충원병의 합류 목적지는 시스템이 갱신한다. 실제 경로는 대원이 아는 지형에서 찾는다.  [코어·점령 §14-2](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.cewknl3kraap)  [파티 구성 §4-5](https://docs.google.com/document/d/1fhf0QR9FKO71PgBwbhJMbGvPZZSrsP-m/edit?tab=t.0#heading=h.npg4o077b5bm)

[image1]: <data:image/png;base64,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> "현장에서 얻은 정보의 외부 보고"

[image2]: <data:image/png;base64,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> "공용 지도 정산과 출정"

[image3]: <data:image/png;base64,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> "위치 기록과 수치 보고의 병합"