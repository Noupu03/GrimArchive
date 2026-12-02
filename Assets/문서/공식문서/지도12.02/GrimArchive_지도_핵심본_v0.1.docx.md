# **지도 핵심본**

그림 아카이브    /    시스템 기획    /    v0.1    /    2026.12.02

인류가 다음 침공에 가져오는 길은 누군가 살아서 밖까지 전한 길이다.  
플레이어는 인류가 어디까지 알아냈는지 공용 지도에서 읽고, 던전 미니맵에서는 지금 지켜볼 방으로 시점을 옮긴다.

[1\. 두 화면](#bookmark=id.f2ry9yqebqqt)    [2\. 발견과 보고](#bookmark=id.ju2ev94xznt4)    [3\. 다음 침공](#bookmark=id.dc4oeqo5r1h)    [주석](#bookmark=id.kq2en3xftiia)

[지도 설계명세서 열기](https://drive.google.com/open?id=1kvyqEPvWUFdNAqSDeZdMp40XgdHQ4xko)

# **1\. 플레이어가 보는 두 지도.**

**기획의도**  던전에서 지금 볼 수 있는 곳과 인류가 다음에 활용할 길을 각각 살펴 방어할 방을 고르게 한다.

던전 화면 우측의 미니맵은 게임 시작부터 사용한다.  
인류 공용 지도[\[1\]](#bookmark=id.dm6v0nhloflw)는 인류 화면과 지도 열람 연구를 해금한 뒤 층 전환 목록에서 인류 화면으로 들어가 연다.

**1-표1. 두 지도에서 할 수 있는 일**

| 구분 | 던전 미니맵 | 인류 공용 지도 |
| :---- | :---- | :---- |
| **목적** | 현재 층에서 방·유닛 위치를 살피고 카메라를 옮긴다. | 인류가 보고한 지형과 대상에서 다음 침공이 이용할 수 있는 길을 읽는다. |
| **볼 수 있는 범위** | 소유 방과 인접 방의 지형, 현재 보이는 유닛의 진영색 점.미개방·미확인 지형은 안개로 가린다. | 보고된 층의 방·문·통로, 확인된 던전 측 대상 아이콘, 인류 거점 깃발. |
| **조작** | 같은 층에서 클릭하거나 드래그해 카메라를 움직인다.안개 속도 지정할 수 있다. | 층 선택, 휠 확대·축소, 드래그 이동.방이나 아이콘을 누르면 선택 지점 옆에 정보가 열린다. |

두 화면에서 지도를 열거나 카메라를 움직여도 어느 진영의 탐사 기록도 추가되지 않는다.

## **1-1. 인류 화면을 읽는 예.**

문 너머를 확인한 보고가 없으면 문 앞에서 연결 표시가 끊기고 물음표가 남는다.  
지도를 확대해도 옆방 모양은 드러나지 않는다.  
탐사 상태 보기를 켜면 인류가 지형만 본 타일과 안전까지 확인한 타일을 구분할 수 있다.

세부 조작  [명세서 §7 인류 화면](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s7)    [§9 던전 미니맵과 진영별 지형](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s9)

# **2\. 한 대원이 본 길이 인류에게 전해지는 과정.**

**기획의도**  새 길을 본 인류를 막았더라도 누구에게 정보를 전했는지에 따라 다음 침공이 달라지게 한다.

대원은 개인 지도[\[2\]](#bookmark=id.5xtoki10fww7)에 자기가 본 지형과 전달받은 사실을 남긴다.  
같은 방을 함께 탐색해도 각자 알게 된 길과 함정이 다를 수 있다.

**2-순서도1. 누가 발견 기록을 밖으로 전할 수 있는가   [\[원본 편집\]](https://app.diagrams.net/?mode=google&lang=ko&page-id=map-field#G1j_ELdfdgqWB8vXWsrbe5Q-0o225qyDpO)   [\[Word 그림 갱신\]](https://drive.google.com/uc?export=download&id=1Zn7q_nG7JDfpxM326tLPaCnvbQvJax56)**

![발견자에게 들은 대원도 보고할 수 있다. 외부에 도달하는 사람이 가진 범위가 공용 지도에 들어간다.][image1]

발견자에게 들은 대원도 보고할 수 있다. 외부에 도달하는 사람이 가진 범위가 공용 지도에 들어간다.

## **2-1. 갈림길에서 발견자가 사망한 경우.**

정찰병은 갈림길과 그 안쪽의 함정을 발견한다.  
동료가 갈림길 위치만 전달받은 뒤 정찰병이 사망하면, 동료는 갈림길까지만 보고한다.  
옆 통로를 직접 보거나 함정 정보를 따로 받은 대원이 살아 돌아오면 그 내용도 반영할 수 있다.

## **2-2. 보고가 접수되는 경계.**

1층에서 0층 입구에 올라온 동안은 귀환 중이다.  
**0층에서 던전 바깥으로 완전히 퇴장할 때** 보유한 기록을 접수한다.[\[3\]](#bookmark=id.b10y6odevs3j)  
거점의 점령대 외출자[\[4\]](#bookmark=id.v80hu65s28ek)도 아는 길로 돌아가는 도중 실제로 새 갈림길을 봤다면 같은 경계에서 보고한다.

상세 규칙  [명세서 §4 현장 전달](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s4)    [§5 귀환과 출정](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s5)

# **3\. 다음 침공을 읽는 법.**

**기획의도**  어떤 정보가 밖으로 나갔는지 보고 인류가 다시 찾을 장소와 접근할 경로를 예상하게 한다.

인류는 웨이브 결과를 종합해 공용 지도를 갱신한다.  
억류·잔류자가 남으면 다음 정규·특수 파티 중 먼저 출정하는 파티의 출발 직전까지 접수된 보고를 사용한다.

**3-표1. 같은 장소를 서로 다르게 아는 경우**

| 상황 | 플레이어가 읽을 수 있는 결과 |
| :---- | :---- |
| **공용 지도 갱신 전에 파티가 이미 출정함** | 출정 파티는 출발 전에 받은 지도로 움직인다.늦은 생환자가 알려 준 길은 이후 출정이나 현장의 별도 전파를 통해 쓰인다. |
| **거점 병력이 앞방으로 이동함** | 뒤쪽 방도 마지막 보고상 후퇴·휴식 가능한 거점이면 두 방에 모두 깃발이 남는다.[\[5\]](#bookmark=id.9us9z1si4b8l) |
| **시체의 회수 가능 위치가 보고됨** | 인류는 다음 회수 판단에 위치를 쓸 수 있다.플레이어가 보는 공용 지도에서는 시체를 생략한다. |
| **플레이어가 시설을 옮김** | 인류 지도에는 마지막 확인 위치가 남는다.빈자리 또는 새 위치를 확인하고 보고하면 해당 기록이 바뀐다. |

재출전 대원은 출정 당시 공용 지도와 자신의 기억을 함께 쓴다. 장소·상태가 엇갈리면 실제로 더 늦게 관측한 기록을 사용한다.

몬스터는 플레이어가 아는 지형을 공통으로 사용한다.  
야생 유닛은 자기 배치 방에서 출발해 직접 관찰하거나 같은 무리에서 허용된 정보를 활용한다.

상세 규칙  [명세서 §6 보고 병합](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s6)    [§8 공용 지도 표기](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s8)    [§10 임무와 거점](http://GrimArchive_%EC%A7%80%EB%8F%84_%EC%84%A4%EA%B3%84%EB%AA%85%EC%84%B8%EC%84%9C_v0.1.docx#s10)

# **주석**

[\[1\]](#bookmark=id.wwils64wm7q9)  공용 지도는 인류 진영이 밖으로 전달받아 종합한 탐사 기록이다.  [대표 가중치 §10 전역 반영](https://docs.google.com/document/d/1KO7_zH2vP8i1HzCsqEFRk-A47Ha7KmHl/edit?tab=t.0#heading=h.dso7eksyg231)  [코어·점령 §18 외부 기록](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.lpnc9l3xtch2)

[\[2\]](#bookmark=id.eclz6bhpgo30)  개인 지도는 한 대원이 직접 알았거나 실제로 전달받은 위치·상태 기록이다.  [파티 목표 §4 개인 지도](https://docs.google.com/document/d/15b1fk34uoS3WAqh_aOy0e-rB8fYe3CvDVmNP4NS5-sQ/edit?tab=t.0#heading=h.udkrqyc88g6m)

[\[3\]](#bookmark=id.57j0syv2goqj)  지도 보고의 외부 이탈 경계는 0층 바깥 퇴장이다. 거점에서의 정보 전달은 현장 전파다.  [후퇴·도주 §7-2](https://docs.google.com/document/d/1D1CzLmywYrdkWLHijLsANmKT_rWOzsO5udBDAKZUjUg/edit?tab=t.0#heading=h.5vh9o82vdlq7)  [층 구조 및 점령 규칙 §6](https://docs.google.com/document/d/16AycF_jxvti5ym52rgO4dvnSh1ov4aEs/edit)

[\[4\]](#bookmark=id.5zxjtivnfrc8)  점령대 외출자는 성장 연출로 잠시 던전 밖에 나갔다가 다음 파티와 재입장하는 주둔 대원이다.  [코어·점령 §§18-1\~2 장비 성장과 외출](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.xr9l3kdsj8d7)

[\[5\]](#bookmark=id.azntdm9jwvv5)  기초 거점과 방어 거점은 인류가 후퇴·휴식할 수 있는 곳이다. 주둔·충원 지정은 따로 관리한다.  [코어·점령 §12-1](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.bmqswm8gn9ih)  [코어·점령 §§14-3·14-6\~7](https://docs.google.com/document/d/1q9LIpy3GOt7VfA7faLE-vccuZvuQlVkhHk_6Feis1lU/edit?tab=t.0#heading=h.xx1c9saidw64)

[image1]: <data:image/png;base64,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> "현장에서 얻은 정보의 외부 보고"