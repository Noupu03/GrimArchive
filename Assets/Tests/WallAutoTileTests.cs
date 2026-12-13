#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// 벽 AutoTile 에셋 — 벽 두께·배치와 상관없이 이웃 8칸의 모든 조합이 자기 모양의 조각을 골라야 한다(WallAutoTile.asset의 마스크를 잘못 건드리면 여기서 걸린다).
public class WallAutoTileTests
{
    const int SW = 1, S = 2, SE = 4, W = 8, Self = 16, E = 32, NW = 64, N = 128, NE = 256;

    GameObject _root;
    Tilemap _walls;
    AutoTile _tile;

    [SetUp]
    public void SetUp()
    {
        _tile = AssetDatabase.LoadAssetAtPath<AutoTile>("Assets/Art/Sprites/Tiles/WallAutoTile.asset");
        Assert.IsNotNull(_tile, "WallAutoTile.asset이 없습니다 — Tools(new)/맵/벽 오토타일 생성");
        _root = new GameObject("WallAutoTileTests", typeof(Grid));
        _walls = new GameObject("Walls", typeof(Tilemap)).GetComponent<Tilemap>();
        _walls.transform.SetParent(_root.transform);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    [Test]
    public void EveryNeighbourhood_PicksItsOwnPiece()
    {
        for (int neighbours = 0; neighbours < 256; neighbours++)
        {
            int mask = (neighbours & 15) | Self | (neighbours & 240) << 1;
            _walls.ClearAllTiles();
            for (int i = 0; i < 9; i++)
                if ((mask & 1 << i) != 0) _walls.SetTile(new Vector3Int(i % 3 - 1, i / 3 - 1, 0), _tile);
            Assert.AreEqual("Wall_" + VisibleMask(mask), _walls.GetSprite(Vector3Int.zero)?.name, $"이웃 마스크 {mask}");
        }
    }

    // 문 확장 공사처럼 벽 한 칸이 사라지면 옆 벽이 따로 새로 고치지 않아도 끝 모양으로 바뀐다.
    [Test]
    public void RemovingWall_UpdatesNeighboursByItself()
    {
        for (int x = -2; x <= 2; x++) _walls.SetTile(new Vector3Int(x, 0, 0), _tile);
        Assert.AreEqual("Wall_" + (W | Self | E), _walls.GetSprite(new Vector3Int(1, 0, 0)).name);

        _walls.SetTile(Vector3Int.zero, null);

        Assert.AreEqual("Wall_" + (Self | E), _walls.GetSprite(new Vector3Int(1, 0, 0)).name);
        Assert.AreEqual("Wall_" + (W | Self), _walls.GetSprite(new Vector3Int(-1, 0, 0)).name);
    }

    // 대각선 칸은 양옆이 모두 벽일 때만 그림에 영향을 준다(256조합 → 47조각).
    static int VisibleMask(int mask)
    {
        if ((mask & (N | W)) != (N | W)) mask &= ~NW;
        if ((mask & (N | E)) != (N | E)) mask &= ~NE;
        if ((mask & (S | W)) != (S | W)) mask &= ~SW;
        if ((mask & (S | E)) != (S | E)) mask &= ~SE;
        return mask;
    }
}
#endif
