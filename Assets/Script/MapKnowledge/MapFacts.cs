using System.Collections.Generic;
using UnityEngine;

// 지도 설계명세서 v0.1(2026-12-02) 2·3·11장 — "누가 무엇을 언제 관측했는가"를 항목별 사실로 보관하는 레코드 모음.
// 개인 지도(PersonalMapKnowledge.Facts)와 인류 공용 지도(HumanSharedMap)가 같은 레코드와 같은 병합 규칙(MapFactMath)을 쓴다.
// 모든 사실은 실제 관측 시각(ObservedAt)과 출처(Source = 직접 경험 / 직접 목격 / 간접)를 들고 있고, 수신·퇴장·정산 시각은 여기 들어오지 않는다.

// 지도에 올라가는 대상의 분류. 화면 표기(8장)와 회수 판단(10장)이 이 분류로 갈린다.
public enum MapObjectCategory
{
	Monster,       // 던전 측 몬스터(마지막으로 식별된 위치)
	Trap,          // 함정
	Facility,      // 플레이어 시설(건물)
	Loot,          // 일반 회수물
	Corpse,        // 시체 — 회수 판단에만 쓰고 공용 지도에는 그리지 않는다(8장)
	WipeoutTrace,  // 전멸 흔적 — 공용 지도에서 생략(8장)
	Core,          // 코어 — 좌표만 알려져도 아이콘만 그린다(사례 09)
	HumanSide,     // 인류 측 구조물(목책·방어 시설 등) — 공용 지도에 그리지 않는다(거점 깃발만, 8장)
	Other,
}

// 대상의 마지막으로 확인된 상태. Present 외 상태는 "더는 그 자리에 없다/쓸 수 없다"는 확인이며 아이콘을 거둔다.
public enum MapObjectState
{
	Present,    // 그 자리에 있음
	Absent,     // 그 자리가 비었음을 직접 확인(이동·사라짐) — 새 위치는 따로 확인될 때까지 비어 있다(3-1장)
	Destroyed,  // 파괴 확인
	Collected,  // 회수 확인
	Disarmed,   // 함정 해제 확인(아이콘은 남고 상태만 바뀐다)
}

// 타일 한 칸의 지형·안전 확인. 지형을 아는 것과 안전하다고 확인한 것은 별개 항목이라 시각도 따로 든다(2장).
public struct TileFactRecord
{
	public Vector3Int Pos;
	public byte Terrain;            // 0=미확인, 1=바닥, 2=벽
	public float TerrainAt;
	public InfoType TerrainSource;
	public bool HasSafety;          // 안전/위험 판단 기록이 있는가
	public bool Safe;               // true=안전 확인, false=위험을 새로 확인함
	public float SafetyAt;
	public InfoType SafetySource;
}

// 몬스터·함정·시설·회수물·시체·코어의 위치·상태. Id는 오브젝트 Id / 몬스터 인스턴스 이름 / 시설 번호 문자열.
public class ObjectFactRecord
{
	public string Id;
	public MapObjectCategory Category;
	public string TypeName;         // 식별된 종류(비어 있으면 미식별 — 공통 분류 아이콘만)
	public Vector3Int Tile;
	public MapObjectState State;
	public float ObservedAt;
	public InfoType Source;

	public ObjectFactRecord Clone() => (ObjectFactRecord)MemberwiseClone();
}

// 문: 발견·개방·통과를 따로 보관한다(2장 — 개폐 상태나 행동 이력을 지도 기호로 나누지는 않는다, 8장). 시각 <0 은 그 사실이 없다는 뜻.
public class DoorFactRecord
{
	public string Id;
	public List<Vector3Int> Tiles = new List<Vector3Int>();
	public float FoundAt = -1f, OpenedAt = -1f, PassedAt = -1f;
	public InfoType FoundSource, OpenedSource, PassedSource;

	public bool Found => FoundAt >= 0f;
	public bool Opened => OpenedAt >= 0f;
	public bool Passed => PassedAt >= 0f;

	public DoorFactRecord Clone()
	{
		var copy = (DoorFactRecord)MemberwiseClone();
		copy.Tiles = new List<Vector3Int>(Tiles);
		return copy;
	}
}

// 계단: 위치와 "건너서 확인한 층 연결"을 구분한다(2장 — 위치를 알아도 개방·통행은 별개).
public struct StairFactRecord
{
	public int Floor;               // 이 기록이 가리키는 층(계단이 있는 층)
	public int TargetFloor;
	public Vector3Int Tile;
	public bool ConnectionConfirmed;
	public float ObservedAt;
	public InfoType Source;
}

// 방 소속(마지막 보고한 방 소유 진영). Unknown은 소속 미상으로 공용 지도에서 중립 처리한다.
public struct RoomOwnerFactRecord
{
	public int Floor;
	public int RoomId;
	public FactionType Owner;
	public float ObservedAt;
	public InfoType Source;
}

// 후퇴·휴식 가능한 인류 거점 여부(기초/방어). 병력 이동·충원 지정만으로 옮기지 않는다(8장).
public struct RoomBaseFactRecord
{
	public int Floor;
	public int RoomId;
	public BaseStage Stage;
	public float ObservedAt;
	public InfoType Source;
}
