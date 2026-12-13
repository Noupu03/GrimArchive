using Cysharp.Threading.Tasks;
using Haare.Util.Logger;
using UnityEngine;

// 1층 고정 레이아웃 적용 — map.json을 역직렬화한 직후 1층만 레이아웃 파일로 다시 짓는다(2·3층은 그대로).
// 기획자가 편집기에서 저장한 JSON으로 Data/floor1_layout.json을 바꾸면 그대로 반영된다.
public static class FixedFloorLayoutLoader
{
	public static async UniTask<FixedFloorLayoutPlan> TryApplyAsync(CreateMap cmap)
	{
		FixedFloorLayout.Current = null;
		if (!(AIConfigLoader.Behavior?.fixedFloor1LayoutEnabled ?? true)) return null;
		TextAsset asset = await GameAssets.LoadAsync<TextAsset>(AssetKeys.Floor1Layout);
		string json = asset != null ? asset.text : null;
		GameAssets.Release<TextAsset>(AssetKeys.Floor1Layout);
		return Apply(cmap, json);
	}

	public static FixedFloorLayoutPlan Apply(CreateMap cmap, string json)
	{
		FixedFloorLayout.Current = null;
		int f = FixedFloorLayout.LayoutFloor;
		if (cmap == null || cmap.map.floors == null || f >= cmap.map.floors.Length) return null;
		RoomLayoutProject project = FixedFloorLayout.Parse(json);
		if (project == null)
		{
			LogHelper.Warning(LogHelper.GAME, "FixedFloorLayout: 1층 레이아웃(Data/floor1_layout)을 읽지 못해 map.json의 기존 1층을 씁니다.");
			return null;
		}

		var plan = new FixedFloorLayoutPlan { FloorIndex = f, Title = project.title };
		FixedFloorLayout.ParseCapacity(json, plan.CapacityByChunks);
		cmap.map.floors[f] = FixedFloorLayout.Build(project, f, cmap.map.floors[f], plan);
		cmap.ClearRoomCaches();
		FixedFloorLayout.Current = plan;

		foreach (var w in plan.Warnings) LogHelper.Warning(LogHelper.GAME, "FixedFloorLayout: " + w);
		LogHelper.Log(LogHelper.GAME, $"FixedFloorLayout: 1층을 '{project.title}' 레이아웃으로 지었습니다(방 {plan.RoomIdByLayoutRoom.Count}개, 문 {cmap.map.floors[f].gates.Count}개, 배치물 {plan.Placements.Count}개).");
		return plan;
	}
}
