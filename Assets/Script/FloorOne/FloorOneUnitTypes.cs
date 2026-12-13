using UnityEngine;

// 1층 장난감 왕국(1층관련12.13) 유닛 종류 — WaveSpawner가 typeName을 리플렉션으로 찾으므로 종류마다 서브클래스가 있어야 한다.
// 실제 능력치·스킬은 프리팹(units.json → 변환기)이 진실의 원천이고 footprint는 참고값이다.

// ── 장난감(플레이어·야생 공용, 진영은 배치 때 정한다) ──
public class ToyTumblerGuard : UnitType { public ToyTumblerGuard() { typeName = "오뚜기 근위병"; footprint = new Vector2(1, 1); } }
public class ToyBlockSignaler : UnitType { public ToyBlockSignaler() { typeName = "블록 신호수"; footprint = new Vector2(1, 1); } }
public class ToyNutcracker : UnitType { public ToyNutcracker() { typeName = "호두까기 인형"; footprint = new Vector2(1, 1); } }
public class ToyBallerina : UnitType { public ToyBallerina() { typeName = "발레리나 인형"; footprint = new Vector2(1, 1); } }
public class ToyMatryoshka : UnitType { public ToyMatryoshka() { typeName = "마트료시카"; footprint = new Vector2(1, 1); } }
public class ToyBandageAmbulance : UnitType { public ToyBandageAmbulance() { typeName = "반창고 구급차"; footprint = new Vector2(1, 2); } }
public class ToyKing : UnitType { public ToyKing() { typeName = "장난감 왕"; footprint = new Vector2(1, 1); isBoss = true; } }
public class ToyRagGolem : UnitType { public ToyRagGolem() { typeName = "누더기 골렘"; footprint = new Vector2(3, 3); } }
// 구슬 망루는 방어건물이지만 사격·피격·수리를 유닛 전투 체계로 처리하는 구조물 유닛이다(FloorOneUnitState.isStructure).
public class ToyMarbleTower : UnitType { public ToyMarbleTower() { typeName = "구슬 망루"; footprint = new Vector2(1, 2); } }

// ── 인류 1~5차 고정 침입 14종(1층 인류 유닛 컨셉 2~3장) ──
public class F1Fugitive : UnitType { public F1Fugitive() { typeName = "도망자"; footprint = new Vector2(1, 1); } }
public class F1ConvoySpearman : UnitType { public F1ConvoySpearman() { typeName = "지방 호송병"; footprint = new Vector2(1, 1); } }
public class F1WoodShieldBearer : UnitType { public F1WoodShieldBearer() { typeName = "나무 방패잡이"; footprint = new Vector2(1, 1); } }
public class F1NoviceSwordsman : UnitType { public F1NoviceSwordsman() { typeName = "초보 검사"; footprint = new Vector2(1, 1); } }
public class F1NoviceArcher : UnitType { public F1NoviceArcher() { typeName = "초보 궁수"; footprint = new Vector2(1, 1); } }
public class F1AxeChief : UnitType { public F1AxeChief() { typeName = "도끼잡이 두목"; footprint = new Vector2(1, 1); } }
public class F1ClubBandit : UnitType { public F1ClubBandit() { typeName = "몽둥이잡이"; footprint = new Vector2(1, 1); } }
public class F1HuntingBowBandit : UnitType { public F1HuntingBowBandit() { typeName = "사냥활 산적"; footprint = new Vector2(1, 1); } }
public class F1Herbalist : UnitType { public F1Herbalist() { typeName = "산채 약초꾼"; footprint = new Vector2(1, 1); } }
public class F1LittleLord : UnitType { public F1LittleLord() { typeName = "꼬마 영주"; footprint = new Vector2(1, 1); } }
public class F1Squire : UnitType { public F1Squire() { typeName = "수습 기사"; footprint = new Vector2(1, 1); } }
public class F1HealerMercenary : UnitType { public F1HealerMercenary() { typeName = "힐러 용병"; footprint = new Vector2(1, 1); } }
public class F1CrossbowMercenary : UnitType { public F1CrossbowMercenary() { typeName = "쇠뇌 용병"; footprint = new Vector2(1, 1); } }
public class F1ScimitarMercenary : UnitType { public F1ScimitarMercenary() { typeName = "곡도 용병"; footprint = new Vector2(1, 1); } }

public static class FloorOneUnitNames
{
	public const string Tumbler = "오뚜기 근위병", Signaler = "블록 신호수", Nutcracker = "호두까기 인형", Ballerina = "발레리나 인형";
	public const string Matryoshka = "마트료시카", Ambulance = "반창고 구급차", King = "장난감 왕", RagGolem = "누더기 골렘", Tower = "구슬 망루";
	public const string Fugitive = "도망자", Convoy = "지방 호송병", WoodShield = "나무 방패잡이", NoviceSword = "초보 검사", NoviceArcher = "초보 궁수";
	public const string AxeChief = "도끼잡이 두목", Club = "몽둥이잡이", HuntBow = "사냥활 산적", Herbalist = "산채 약초꾼";
	public const string LittleLord = "꼬마 영주", Squire = "수습 기사", HealerMerc = "힐러 용병", CrossbowMerc = "쇠뇌 용병", ScimitarMerc = "곡도 용병";

	// 편집기 배치 종류 → 유닛 종류
	public static UnitType FromLayoutType(string type)
	{
		switch (type)
		{
			case "toy_guard": return new ToyTumblerGuard();
			case "toy_signal": return new ToyBlockSignaler();
			case "toy_nutcracker": return new ToyNutcracker();
			case "toy_ballerina": return new ToyBallerina();
			case "toy_matryoshka": return new ToyMatryoshka();
			case "toy_ambulance": return new ToyBandageAmbulance();
			case "toy_king": return new ToyKing();
			default: return null;
		}
	}

	// [임시 차단 2026-12-13] 1×2 몸체 유닛(지금은 반창고 구급차)의 스폰을 막는다 — 지금 움직임·모양이 부자연스러워 나중에 다시 풀기로 했다.
	// 다시 풀려면 이 값을 false로. 막히는 곳: 레이아웃 배치·소환 등 FloorOneSpawner.Spawn(null 반환), 시계탑/공방 생산 목록(FloorOneBuildings.CreateToyRules).
	// 레이아웃 JSON(floor1_layout.json의 toy_ambulance)·유닛 정의·프리팹은 그대로 둔다. 구조물인 구슬 망루는 1×2여도 대상이 아니다.
	public static bool TwoTileUnitSpawnBlocked = true;

	public static bool IsSpawnBlocked(UnitType type)
		=> TwoTileUnitSpawnBlocked && type != null && !(type is ToyMarbleTower)
			&& Mathf.RoundToInt(type.footprint.x) == 1 && Mathf.RoundToInt(type.footprint.y) == 2;

	// 시계탑 일반 생산 목록에서 빠지는 종류(누더기 골렘 — 데이터테이블 3-표1, 구조물인 망루).
	public static bool IsProductionExcluded(string typeName) => typeName == RagGolem || typeName == Tower;

	// 1층에서 새로 생긴 유닛 23종 — 리소스 연결 도구가 스프라이트 라이브러리를 교체해도 되는 범위.
	public static readonly string[] All =
	{
		Tumbler, Signaler, Nutcracker, Ballerina, Matryoshka, Ambulance, King, RagGolem, Tower,
		Fugitive, Convoy, WoodShield, NoviceSword, NoviceArcher, AxeChief, Club, HuntBow, Herbalist,
		LittleLord, Squire, HealerMerc, CrossbowMerc, ScimitarMerc,
	};
}
