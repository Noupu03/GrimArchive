#if UNITY_INCLUDE_TESTS
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 에디터와 빌드의 화면이 같도록 코드로 만드는 스프라이트는 SpriteLit.AddSpriteRenderer를 거쳐야 한다.
public class SpriteLitTests
{
	[Test]
	public void RuntimeCode_CreatesSpriteRenderers_OnlyThroughSpriteLit()
	{
		string[] offenders = Directory.GetFiles("Assets/Script", "*.cs", SearchOption.AllDirectories)
			.Where(path => Path.GetFileName(path) != "SpriteLit.cs" && File.ReadAllText(path).Contains("AddComponent<SpriteRenderer>"))
			.ToArray();
		CollectionAssert.IsEmpty(offenders, "AddComponent<SpriteRenderer>() 대신 AddSpriteRenderer()를 쓴다: " + string.Join(", ", offenders));
	}
}
#endif
