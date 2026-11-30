using UnityEngine;
using System.Collections.Generic;
using System;
using Haare.Util.Logger;

namespace GrimArchive.Wave
{
    public enum SpawnMode
    {
        AroundTransform,
        ByRoomRole,
        ByRoomId
    }

    /// <summary>
    /// GameSession과 VContainer DI 시스템에 맞춰 웨이브 몬스터(진행 몬스터 엔티티)를 소환하는 스크립트.
    /// CreateMap의 방(Room) 데이터를 연동하여 지정된 위치 또는 방에 몬스터를 스폰합니다.
    /// </summary>
    public class WaveSpawner : Haare.Client.Routine.NativeRoutine
    {
        [Tooltip("소환할 웨이브 데이터")]
        public WaveData waveData;

        public override async Cysharp.Threading.Tasks.UniTask Initialize(System.Threading.CancellationToken cts)
        {
            await base.Initialize(cts);
            await EnsureWaveDataLoadedAsync();
        }

        // WaveSpawner는 씬 오브젝트/프리팹이 아니라 인스펙터로 waveData를 미리 꽂을 방법이 없고
        // Addressables(주소 "WaveData", 파일 Data/WaveData.asset)로만 채워진다. HumanWaveManager.Initialize()도
        // 별도 NativeRoutine이라 실행 순서가 보장 안 되므로, 로드 로직을 멱등 메서드로 빼서 양쪽 모두 await한다
        // (동시에 불려도 GameAssets가 같은 로드를 공유한다).
        public async Cysharp.Threading.Tasks.UniTask EnsureWaveDataLoadedAsync()
        {
            if (waveData != null) return;

            WaveData loaded = await GameAssets.LoadAsync<WaveData>(AssetKeys.WaveData);
            if (waveData == null) waveData = loaded;
            if (waveData == null)
            {
                LogHelper.Warning(LogHelper.GAME, $"WaveSpawner: WaveData 에셋(Addressables 주소 \"{AssetKeys.WaveData}\")을 찾지 못했습니다.");
            }
        }

        // humanPlan이 있으면 인류 파티를 계획대로 만든다(생존자 합류는 사전 스폰 경로만 한다).
        public List<Party> SpawnWave(IReadOnlyList<PartyPlan> humanPlans = null)
        {
            var created = new List<Party>();
            if (waveData == null)
            {
                LogHelper.Warning(LogHelper.GAME, "[WaveSpawner] waveData 참조가 할당되지 않았습니다.");
                return created;
            }
            if (GameSession.Instance == null || GameSession.Instance.unitGenerate == null)
            {
                LogHelper.Error(LogHelper.GAME, "[WaveSpawner] GameSession 또는 unitGenerate 인스턴스를 찾을 수 없습니다.");
                return created;
            }

            List<Monster> spawnedMonsters = new List<Monster>();
            List<Party> spawnedParties = new List<Party>();

            if (waveData.parties != null)
            {
                foreach (var config in waveData.parties)
                {
                    if (config == null || config.units == null) continue;
                    if (humanPlans != null && humanPlans.Count > 0 && config.faction == PartyFaction.Human) continue; // 인류는 아래에서 계획대로 만든다

                    if (config.faction == PartyFaction.Monster)
                    {
                        // 몬스터 그룹은 별도 Party 객체 없이 개별로 스폰. 스폰 위치는 몬스터용
                        // waveData.spawnMode/waveData.targetRoomRole/waveData.targetRoomId 설정에 따라 다름
                        foreach (var group in config.units)
                        {
                            if (string.IsNullOrEmpty(group.unitTypeName)) continue;
                            for (int i = 0; i < group.count; i++)
                            {
                                Monster monster = InstantiateMonster(group.unitTypeName);
                                if (monster != null) spawnedMonsters.Add(monster);
                            }
                        }
                    }
                    else // PartyFaction.Human
                    {
                        // 인류 파티는 "파티" 단위로 생성하고 몬스터 그룹의 스폰 모드와 무관하게 항상
                        // 시작방(StartRoom)에서 등장한다 — 보스방 반대편에 파티가 떨어지는 상황을 방지.
                        List<Human> members = new List<Human>();
                        foreach (var group in config.units)
                        {
                            if (string.IsNullOrEmpty(group.unitTypeName)) continue;
                            for (int i = 0; i < group.count; i++)
                            {
                                Human human = InstantiateHuman(group.unitTypeName);
                                if (human != null) members.Add(human);
                            }
                        }

                        if (members.Count == 0) continue;

                        string partyName = string.IsNullOrEmpty(config.partyName) ? "Party" : config.partyName;
                        Party party = GameSession.Instance.CreateParty(partyName, members);
                        spawnedParties.Add(party);
                    }
                }
            }

            if (humanPlans != null)
            {
                // 인류 파티 — 수동 편성과 같이 시작방에서 등장한다.
                foreach (var humanPlan in humanPlans)
                {
                    var members = new List<Human>();
                    foreach (var group in humanPlan.Members)
                    {
                        for (int i = 0; i < group.Count; i++)
                        {
                            Human human = InstantiateHuman(group.UnitType);
                            if (human != null) members.Add(human);
                        }
                    }
                    if (members.Count > 0) spawnedParties.Add(GameSession.Instance.CreateParty(humanPlan, members));
                }
            }

            // 스폰된 몬스터 전체를 파티 객체에 공유
            foreach (var party in spawnedParties)
                party.SetWaveMonsters(spawnedMonsters);

            LogHelper.Log(LogHelper.GAME, $"[WaveSpawner] 몬스터 {spawnedMonsters.Count}마리, 파티 {spawnedParties.Count}팀 소환 완료(모드: {waveData.spawnMode}).");
            created.AddRange(spawnedParties);
            return created;
        }

        private Type ResolveUnitType(string typeName)
        {
            Type t = Type.GetType(typeName);

            if (t == null)
            {
                foreach (Type type in System.Reflection.Assembly.GetExecutingAssembly().GetTypes())
                {
                    if (type.IsSubclassOf(typeof(UnitType)) && !type.IsAbstract)
                    {
                        try
                        {
                            UnitType tempInstance = (UnitType)Activator.CreateInstance(type);
                            if (tempInstance.typeName == typeName)
                            {
                                t = type;
                                break;
                            }
                        }
                        catch { }
                    }
                }
            }

            return t;
        }

        private UnitType CreateUnitTypeInstance(string typeName)
        {
            Type t = ResolveUnitType(typeName);
            if (t == null)
            {
                LogHelper.Warning(LogHelper.GAME, $"[WaveSpawner] '{typeName}' 클래스 또는 타입 이름을 찾을 수 없습니다.");
                return null;
            }

            try
            {
                return (UnitType)Activator.CreateInstance(t);
            }
            catch (Exception e)
            {
                LogHelper.Error(LogHelper.GAME, $"[WaveSpawner] '{typeName}' 인스턴스 생성 실패: {e.Message}");
                return null;
            }
        }

        private Monster InstantiateMonster(string typeName)
        {
            UnitType unitTypeInstance = CreateUnitTypeInstance(typeName);
            if (unitTypeInstance == null) return null;

            Vector2Int validPos = FindValidSpawnPosition(unitTypeInstance.footprint);

            Monster monster = GameSession.Instance.unitGenerate.GenerateUnitAtPos<Monster>(unitTypeInstance, validPos, waveData.targetFloor);
            if (monster != null)
            {
                GameSession.Instance.units.Add(monster);
                GameSession.Instance.RegisterUnitPos(monster, validPos);
            }

            return monster;
        }

        private Human InstantiateHuman(string typeName)
        {
            UnitType unitTypeInstance = CreateUnitTypeInstance(typeName);
            if (unitTypeInstance == null) return null;

            if (!TryFindPosByRoomRole(RoomRole.StartRoom, unitTypeInstance.footprint, out Vector2Int validPos))
                validPos = GameSession.Instance.unitGenerate.GetRandomFloorPos(unitTypeInstance.footprint, waveData.targetFloor);

            Human human = GameSession.Instance.unitGenerate.GenerateUnitAtPos<Human>(unitTypeInstance, validPos, waveData.targetFloor);
            if (human != null)
            {
                GameSession.Instance.units.Add(human);
                GameSession.Instance.RegisterUnitPos(human, validPos);
            }

            return human;
        }

        // 0층 사전 스폰(HumanWaveManager 웨이브 시작 전 대기 연출)용 — InstantiateHuman과 같은 생성
        // 로직이지만 시작방을 찾는 대신 호출부가 직접 지정한 위치/층에 놓는다(0층 로비에는 RoomRole.
        // StartRoom 방 단위 구획이 없어 TryFindPosByRoomRole을 못 씀).
        public Human InstantiatePreSpawnHumanAt(string typeName, Vector2Int pos, int floorIdx)
        {
            UnitType unitTypeInstance = CreateUnitTypeInstance(typeName);
            if (unitTypeInstance == null) return null;

            Human human = GameSession.Instance.unitGenerate.GenerateUnitAtPos<Human>(unitTypeInstance, pos, floorIdx);
            if (human != null)
            {
                GameSession.Instance.units.Add(human);
                GameSession.Instance.RegisterUnitPos(human, pos);
            }

            return human;
        }

        private Vector2Int FindValidSpawnPosition(Vector2 footprint)
        {
            UnitGenerate generator = GameSession.Instance.unitGenerate;

            if (waveData.spawnMode == SpawnMode.AroundTransform)
            {
                Vector2Int centerGridPos = new Vector2Int(Mathf.RoundToInt(waveData.spawnCenter.x), Mathf.RoundToInt(waveData.spawnCenter.y));
                for (int i = 0; i < 30; i++)
                {
                    int offsetX = UnityEngine.Random.Range(-waveData.spawnTileRadius, waveData.spawnTileRadius + 1);
                    int offsetY = UnityEngine.Random.Range(-waveData.spawnTileRadius, waveData.spawnTileRadius + 1);
                    Vector2Int cand = centerGridPos + new Vector2Int(offsetX, offsetY);

                    if (generator.IsAreaClear(cand, footprint, waveData.targetFloor))
                        return cand;
                }
            }
            else if (waveData.spawnMode == SpawnMode.ByRoomRole)
            {
                if (TryFindPosByRoomRole(waveData.targetRoomRole, footprint, out Vector2Int pos)) return pos;
            }
            else if (waveData.spawnMode == SpawnMode.ByRoomId)
            {
                if (TryFindPosByRoomId(waveData.targetRoomId, footprint, out Vector2Int pos)) return pos;
            }

            LogHelper.Log(LogHelper.GAME, "[WaveSpawner] 유효한 스폰 위치를 찾지 못하여 맵 전체에서 랜덤한 위치를 반환합니다.");
            return generator.GetRandomFloorPos(footprint, waveData.targetFloor);
        }

        private bool TryFindPosByRoomRole(RoomRole role, Vector2 footprint, out Vector2Int pos)
        {
            List<Vector2Int> chunks = CollectRoomChunks(c => c.roomRole == role);
            if (chunks.Count == 0)
            {
                LogHelper.Warning(LogHelper.GAME, $"[WaveSpawner] 조건에 맞는 방({role})을 찾지 못했습니다.");
                pos = default;
                return false;
            }
            return TryPickTileInChunks(chunks, footprint, out pos);
        }

        private bool TryFindPosByRoomId(int roomId, Vector2 footprint, out Vector2Int pos)
        {
            List<Vector2Int> chunks = CollectRoomChunks(c => c.roomId == roomId);
            if (chunks.Count == 0)
            {
                LogHelper.Warning(LogHelper.GAME, $"[WaveSpawner] 조건에 맞는 방({roomId})을 찾지 못했습니다.");
                pos = default;
                return false;
            }
            return TryPickTileInChunks(chunks, footprint, out pos);
        }

        private List<Vector2Int> CollectRoomChunks(Func<Chunks, bool> match)
        {
            var result = new List<Vector2Int>();

            CreateMap cmap = GameSession.Instance.cmap;
            if (cmap == null || cmap.map.floors == null || waveData.targetFloor < 0 || waveData.targetFloor >= cmap.map.floors.Length)
                return result;

            Floor floor = cmap.map.floors[waveData.targetFloor];
            if (floor.chunks == null) return result;

            int chunkW = floor.config.width;
            int chunkH = floor.config.height;
            for (int cx = 0; cx < chunkW; cx++)
            {
                for (int cy = 0; cy < chunkH; cy++)
                {
                    Chunks c = floor.chunks[cx, cy];
                    if (c.chunk == null) continue;
                    if (match(c)) result.Add(new Vector2Int(cx, cy));
                }
            }

            return result;
        }

        private bool TryPickTileInChunks(List<Vector2Int> validRoomChunks, Vector2 footprint, out Vector2Int pos)
        {
            UnitGenerate generator = GameSession.Instance.unitGenerate;
            int cs = GameSession.Instance.cmap.map.floors[waveData.targetFloor].config.chunkSize;

            for (int i = 0; i < 50; i++)
            {
                Vector2Int chunkPos = validRoomChunks[UnityEngine.Random.Range(0, validRoomChunks.Count)];
                int tx = UnityEngine.Random.Range(0, cs);
                int ty = UnityEngine.Random.Range(0, cs);

                Vector2Int globalPos = new Vector2Int(chunkPos.x * cs + tx, chunkPos.y * cs + ty);
                if (generator.IsAreaClear(globalPos, footprint, waveData.targetFloor))
                {
                    pos = globalPos;
                    return true;
                }
            }

            pos = default;
            return false;
        }
    }
}
