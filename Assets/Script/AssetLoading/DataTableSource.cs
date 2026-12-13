using Cysharp.Threading.Tasks;
using UnityEngine;

// 정적 데이터 표(파티 편성·리더 명령·가중치 이벤트)의 json 원문을 읽는 곳. 게임은 GameSession.Initialize가 Addressables로 미리 적재한다.
// Assets 폴더는 빌드에 들어가지 않으므로 파일 경로로 직접 읽으면 에디터에서만 동작한다.
public static class DataTableSource
{
	// 못 읽으면 null.
	public static async UniTask<string> LoadTextAsync(string address)
	{
		TextAsset asset = await GameAssets.LoadAsync<TextAsset>(address);
		return asset != null ? asset.text : null;
	}

	// 테스트·에디터 툴은 적재 단계를 거치지 않아 파일에서 바로 읽는다(주소 "Data/x" = Assets/Data/x.json).
	// 플레이 중에는 일부러 null을 돌려준다 — 적재를 빠뜨린 표가 에디터에서만 동작하는 일을 막는다.
	public static string ReadInEditMode(string address)
	{
#if UNITY_EDITOR
		string path = $"Assets/{address}.json";
		if (!Application.isPlaying && System.IO.File.Exists(path)) return System.IO.File.ReadAllText(path);
#endif
		return null;
	}
}
