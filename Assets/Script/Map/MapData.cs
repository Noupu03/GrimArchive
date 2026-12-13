// ============================================================================
// MapData.cs — 던전 생성 시스템의 데이터 타입(열거형/구조체/팩토리)을 정의하는 순수 데이터 레이어.
// ============================================================================
using System;

// ── 층 식별자 ──
[Serializable]
public enum FloorId
{
	Floor_0 = 0,   // 0층: 입구/로비
	Floor_1 = 1,   // 1층: 7×7
	Floor_2 = 2,   // 2층: 8×8
	Floor_3 = 3    // 3층: 9×9
}

// ── 방 역할 ──
[Serializable]
public enum RoomRole
{
	None,
	StartRoom,
	NormalRoom,
	SubPurposeRoom,
	BossRoom
}

// ── 점령 상태 ──
[Serializable]
public enum OccupationState
{
	Neutral,            // 중립 (미점령) — 야생 방
	PlayerControlled,   // 플레이어(몬스터 진영) 점령
	Occupied,           // 적 점령
	Outpost,            // 전초기지
	HumanControlled     // 인류 소유 — 0층 로비 전체가 시작값으로 가짐
}

[Serializable]
public enum TileEffect
{
	None
	// 효과 종류는 필요에 따라 확장하세요.
}

// ── 청크 경계 벽면 방향 ── CreateMap.TileWall.cs/TorchVisual.cs 공용이라 이 파일에 둔다. Left는
// 전용 스프라이트가 없어 Right를 좌우 반전해 재사용한다.
public enum TorchWallSide { Top, Right, Bottom, Left }

// ── Footprint 크기 (정사각형 전용, 1~5) ──
[Serializable]
public enum Footprint
{
	Size1 = 1,
	Size2 = 2,
	Size3 = 3,
	Size4 = 4,
	Size5 = 5
}

// ── 방 사이 통로(Gate) 정보 ──
[Serializable]
public struct Gate
{
	// 연결되는 두 방의 ID
	public int roomA;
	public int roomB;
	// 통로가 위치한 청크 좌표 (A쪽, B쪽)
	public int chunkAX;
	public int chunkAY;
	public int chunkBX;
	public int chunkBY;
	// 통로 폭 (타일 수)
	public int width;
	// 방향: true=수평(좌우 인접), false=수직(상하 인접)
	public bool isHorizontal;

	// 미사용 필드 — DoorSystem 진영 기반 개폐로 대체됐지만 기존 맵 저장 파일 직렬화 호환을 위해 유지.
	// 실제 개폐 상태는 InteractableObject.DoorIsOpenVisual이 매 프레임 재계산한다.
	public bool isDoorClosed;

	// 고정 레이아웃 층(1층 12.13 문서)의 문 — 방 사이 벽이 1칸이라 문도 한 줄이다. true면 문 타일을 청크 공식 대신
	// (doorX, doorY)부터 width칸으로 읽는다(isHorizontal=true면 y로, false면 x로 늘어선다). 기존 맵 파일엔 없어 false.
	public bool fixedTiles;
	public int doorX;
	public int doorY;
}

// 고정 레이아웃 층의 계단 블록(청크 중앙 2×2 공식 대신 좌표·크기를 직접 둔다) — 1층 입구 통과선 1×5, 하층 계단 3×3.
[Serializable]
public struct StairBlock
{
	public int targetFloor;
	public int x, y, w, h;
	public UnityEngine.RectInt Rect => new UnityEngine.RectInt(x, y, Math.Max(1, w), Math.Max(1, h));
}

[Serializable]
public struct Tile
{
	// 타일 이름
	public string name;
	// 효과
	public TileEffect effect;
	// 점유 여부
	public bool isObjectExist;
	// 건물 존재 여부
	public bool isStructureExist;
	// 위험도
	public int dangerous;
	// 이해도
	public int understand;
	// 가중치
	public int weight;
	// 가시성
	public int visibility;
}

[Serializable]
public struct Chunks
{
	// 8x8 크기 tile 데이터
	public Tile[,] chunk;

	// 지형 프리팹 가져오기용
	public int landform;

	// 방 식별자
	public int roomId;
	public string roomName;

	// 방 역할 (시작방/일반방/서브목적방/보스방)
	public RoomRole roomRole;

	// 이 청크가 속한 층
	public int floorId;

	// 점령 상태
	public OccupationState occupationState;

	// 계단 연결 대상 층 (-1 = 계단 없음)
	public int stairTargetFloor;

	// 이 청크(방)에 진입 가능한 최대 Footprint 크기
	public int allowMaxFootprint;

	// 계단 개방 여부 (false면 잠김 상태)
	public bool stairIsOpen;

	// 인류 전용 계단 여부 (true면 인류만 통행 가능)
	public bool stairHumanOnly;
}

// ── 개별 층 데이터 ──
[Serializable]
public struct Floor
{
	public FloorConfig config;
	// 이 층의 청크 배열 (config.width × config.height)
	public Chunks[,] chunks;
	// 이 층의 모든 Gate(통로) 목록
	public System.Collections.Generic.List<Gate> gates;
	// 비어 있지 않으면 계단 위치·크기를 청크 공식 대신 여기서 읽는다(CreateMap.TryGetStairBlock).
	public System.Collections.Generic.List<StairBlock> stairBlocks;
}

[Serializable]
public struct Map
{
	// 층별 독립 데이터 (Floor_0 ~ Floor_3)
	public Floor[] floors;

}

// ── 층별 생성 설정 ──
[Serializable]
public struct FloorConfig
{
	public FloorId floorId;
	// 바운더리 크기 (청크 단위)
	public int width;
	public int height;
	// 방 개수 제한
	public int normalRoomCount;
	public int subPurposeRoomCount;
	// 보스방 형태 설명 (예: "2x2", "ㄷ7", "3x3")
	public string bossRoomFormat;
	// 외곽 벽 두께 범위 (타일 단위)
	public int wallThicknessMin;
	public int wallThicknessMax;
	// 일반방 1개당 최대 청크 수
	public int maxNormalRoomChunks;
	// 총 방 수 (시작방 + 일반방 + 보스방). 서브 목적방은 별도 카운트.
	public int totalRoomCount;
	// 청크 1개의 타일 한 변 크기(정사각형) — CreateMap/MapRandering/DoorSystem/FogOfWarSystem이 모두
	// 참조해 변경 시 영향 범위가 넓다.
	public int chunkSize;
}

// 타일 팩토리: 타일 종류별 기본값을 한 곳에서 관리합니다.
// 새로운 타일 종류(예: Water, Lava 등)를 추가하려면 여기에 메서드를 추가하세요.
public static class TileFactory
{
	public static Tile Wall()
	{
		return new Tile
		{
			name = "Wall",
			effect = TileEffect.None,
			isObjectExist = false,
			isStructureExist = false,
			dangerous = 0,
			understand = 0,
			weight = -1,
			visibility = 0
		};
	}

	public static Tile Floor()
	{
		return new Tile
		{
			name = "Floor",
			effect = TileEffect.None,
			isObjectExist = false,
			isStructureExist = false,
			dangerous = 0,
			understand = 0,
			weight = 1,
			visibility = 100
		};
	}

	public static Tile Stair()
	{
		return new Tile
		{
			name = "Stair",
			effect = TileEffect.None,
			isObjectExist = false,
			isStructureExist = true,
			dangerous = 0,
			understand = 0,
			weight = 1,
			visibility = 100
		};
	}

	// 확장 예시: 새 타일 종류를 추가할 때 아래처럼 메서드를 추가하세요.
	// public static Tile Water()
	// {
	//     return new Tile
	//     {
	//         name = "Water",
	//         effect = TileEffect.None,
	//         isObjectExist = false,
	//         isStructureExist = false,
	//         dangerous = 1,
	//         understand = 0,
	//         weight = 2,
	//         visibility = 0
	//     };
	// }
}

// ── Room ID Generator ──
// 방을 생성할 때 전역 고유 ID를 발급합니다.
// 사용법: RoomIdGenerator.Reset();
//        var id = RoomIdGenerator.GetNextId();
//        var name = RoomIdGenerator.FormatName(id);
public static class RoomIdGenerator
{
	private static int nextId = 0;

	public static int GetNextId() => nextId++;
	public static string FormatName(int id) => $"room{id}";
	public static void Reset() => nextId = 0;
}

// ── Floor Config 기본 설정 팩토리 ──
// 디자인 문서 기준 층별 기본 FloorConfig를 생성합니다.
public static class FloorConfigFactory
{
	public static FloorConfig[] CreateDefault()
	{
		return new FloorConfig[]
		{
			// Floor 0: 던전 입구 — 숨김 스폰 청크는 렌더링 분리 없이 CameraController 관찰 범위 제한만으로
			// 안 보이게 처리하므로, chunkSize를 바꾸면 HumanWaveManager의 손계산 상수도 같이 조정해야 한다.
			new FloorConfig
			{
				floorId = FloorId.Floor_0,
				width = 4, height = 1,
				normalRoomCount = 0, subPurposeRoomCount = 0,
				bossRoomFormat = "",
				wallThicknessMin = 1, wallThicknessMax = 1,
				maxNormalRoomChunks = 0,
				totalRoomCount = 1,
				chunkSize = 12
			},
			// Floor 1: 7×7
			new FloorConfig
			{
				floorId = FloorId.Floor_1,
				width = 7, height = 7,
				normalRoomCount = 4, subPurposeRoomCount = 1,
				bossRoomFormat = "2x2",
				wallThicknessMin = 1, wallThicknessMax = 2,
				maxNormalRoomChunks = 2,
				totalRoomCount = 6,
				chunkSize = 12
			},
			// Floor 2: 8×8
			new FloorConfig
			{
				floorId = FloorId.Floor_2,
				width = 8, height = 8,
				normalRoomCount = 5, subPurposeRoomCount = 2,
				bossRoomFormat = "ㄷ7",
				wallThicknessMin = 1, wallThicknessMax = 6,
				maxNormalRoomChunks = 3,
				totalRoomCount = 7,
				chunkSize = 12
			},
			// Floor 3: 9×9
			new FloorConfig
			{
				floorId = FloorId.Floor_3,
				width = 9, height = 9,
				normalRoomCount = 6, subPurposeRoomCount = 3,
				bossRoomFormat = "3x3",
				wallThicknessMin = 1, wallThicknessMax = 6,
				maxNormalRoomChunks = 5,
				totalRoomCount = 8,
				chunkSize = 12
			}
		};
	}
}

