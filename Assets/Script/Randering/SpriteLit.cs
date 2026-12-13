using Cysharp.Threading.Tasks;
using UnityEngine;

// 코드로 만드는 스프라이트·타일맵의 공용 머티리얼(2D 조명을 받는다). GameSession.Initialize가 미리 적재한다.
// AddComponent<SpriteRenderer>()만 하면 기본 머티리얼이 에디터는 조명용, 빌드는 조명 없는 것으로 갈려 빌드 화면이 달라진다.
public static class SpriteLit
{
	public static Material Material { get; private set; }

	public static async UniTask LoadAsync() => Material = await GameAssets.LoadAsync<Material>(AssetKeys.SpriteLitMaterial);

	// 게임 코드에서 SpriteRenderer를 붙일 때는 항상 이것을 쓴다(SpriteLitTests가 검사한다).
	public static SpriteRenderer AddSpriteRenderer(this GameObject go)
	{
		var renderer = go.AddComponent<SpriteRenderer>();
		if (Material != null) renderer.sharedMaterial = Material;
		return renderer;
	}
}
