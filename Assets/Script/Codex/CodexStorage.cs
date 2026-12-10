using System;
using System.IO;
using Haare.Util.Logger;
using UnityEngine;

// 도감 기록만 담는 파일(회차를 넘어 남는다). 게임 진행 저장은 없다.
public static class CodexStorage
{
	private const string FileName = "codex_save.json";

	// 테스트가 실제 저장 파일을 건드리지 않게 폴더를 바꾼다.
	public static string DirectoryOverride;

	public static string FilePath => Path.Combine(DirectoryOverride ?? Application.persistentDataPath, FileName);

	public static CodexSaveData Load()
	{
		string path = FilePath;
		if (!File.Exists(path)) return new CodexSaveData();
		try
		{
			CodexSaveData data = JsonUtility.FromJson<CodexSaveData>(File.ReadAllText(path));
			if (data != null) return data;
		}
		catch (Exception e)
		{
			LogHelper.Warning(LogHelper.GAME, $"[도감] 저장 파일을 읽지 못했습니다: {e.Message}");
		}
		// 읽지 못한 파일은 덮어쓰기 전에 옆에 남긴다.
		try { File.Copy(path, path + ".broken", true); }
		catch (Exception e) { LogHelper.Warning(LogHelper.GAME, $"[도감] 손상 파일 보관 실패: {e.Message}"); }
		return new CodexSaveData();
	}

	public static bool Save(CodexSaveData data)
	{
		try
		{
			string path = FilePath;
			string temp = path + ".tmp";
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(temp, JsonUtility.ToJson(data));
			File.Copy(temp, path, true);
			File.Delete(temp);
			return true;
		}
		catch (Exception e)
		{
			LogHelper.Warning(LogHelper.GAME, $"[도감] 저장 실패: {e.Message}");
			return false;
		}
	}
}
