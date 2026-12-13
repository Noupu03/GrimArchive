using UnityEngine;
using VContainer;
using System.Text;
using TMPro;
using Haare.Client.Routine;
using Haare.Client.UI;

// 부팅 시 DebugInfoPanel/도감 패널을 띄우던 역할은 GameUIPresenter로 옮겨졌다 — 이 클래스는 이제
// OnGUI() 오버레이(게임 속도/일시정지 표시)와 플로팅 텍스트만 담당한다. Haare 패널은 VContainer
// 컨테이너에 등록되지 않아 생성자 주입을 못 받으므로, 소비처는 정적 Instance 접근을 쓴다.
[PanelAttribute("Prefabs/UIManager")]
public class UIManager : MonoRoutine, ICustomPanel
{
    public static readonly Color DodgeTextColor = new Color(0f, 0.78f, 1f);
    public static readonly Color BlinkTextColor = new Color(0.05f, 0.35f, 1f);
    public static readonly Color BlockTextColor = new Color(0.88f, 0.90f, 0.94f);
    public static readonly Color ParryTextColor = new Color(1f, 0.42f, 0f);
    public static readonly Color DamageTextColor = new Color(1f, 0f, 0f);

    [SerializeField] private TMP_FontAsset floatingTextFont;

    public SceneUIManager uiManager { get; set; }
    public GameObject panel { get; set; }

    // Unit.UI 프로퍼티(Unit.cs) 등 정적 접근이 필요한 소비처가 쓴다.
    public static UIManager Instance { get; private set; }

    private GameSession _gameSession;
	private int _combatTextLane;
	private FloatingTextPool _impactTextPool;
	private FloatingTextPool _generalTextPool;

    [Inject]
    public void Construct(GameSession gameSession)
    {
        _gameSession = gameSession;
    }

    protected override void Constructor()
    {
        base.Constructor();
        Instance = this;
		Onfinalize = () =>
		{
			if (_impactTextPool != null) Destroy(_impactTextPool.gameObject);
			if (_generalTextPool != null) Destroy(_generalTextPool.gameObject);
			return Cysharp.Threading.Tasks.UniTask.CompletedTask;
		};
    }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
        panel = gameObject;
    }

    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }

    public void BindEvent() { }

    void OnGUI()
    {
        UIScale.Begin();
        if (_gameSession == null) return;

        DrawTopLeftUI();
	}

	// 두 줄의 실제 렌더 크기를 각각 측정해 박스를 그 최대 폭에 맞춰 동적으로 그린다 — 고정폭이면
	// 큰 글씨일 때 잘리거나 작은 글씨일 때 빈 공간이 남는다.
	private const int SpeedIndicatorFontSize = GUIMenuStyleUtil.LabelFontSize;
	private const int SpeedIndicatorHintFontSize = 13;
	private static GUIStyle _speedIndicatorStyle;
	private static GUIStyle _speedIndicatorHintStyle;

	private GUIStyle GetSpeedIndicatorStyle()
	{
		if (_speedIndicatorStyle == null)
		{
			_speedIndicatorStyle = new GUIStyle(GUI.skin.label) { fontSize = SpeedIndicatorFontSize, font = LevelUpFontTheme.BoldFont, fontStyle = FontStyle.Normal, richText = true };
			_speedIndicatorStyle.normal.textColor = UITheme.Text;
			GUIMenuStyleUtil.LockStateColors(_speedIndicatorStyle);
		}
		return _speedIndicatorStyle;
	}

	private GUIStyle GetSpeedIndicatorHintStyle()
	{
		if (_speedIndicatorHintStyle == null)
		{
			_speedIndicatorHintStyle = new GUIStyle(GUI.skin.label) { fontSize = SpeedIndicatorHintFontSize, font = LevelUpFontTheme.SemiBoldFont, richText = true };
			_speedIndicatorHintStyle.normal.textColor = UITheme.TextDim;
			GUIMenuStyleUtil.LockStateColors(_speedIndicatorHintStyle);
		}
		return _speedIndicatorHintStyle;
	}

	private void DrawTopLeftUI()
    {
        int y = 50; // 좌상단 FPS 카운터(CoreCanvas의 FPSText, y 10~40)와 안 겹치게 그 아래부터 시작.

        string line1 = $"게임 속도: {_gameSession.currentGameSpeed}x {(_gameSession.isPaused ? "<color=red>[일시정지]</color>" : "")}";
        const string line2 = "Space: 일시정지 | 1/2/3/4: 배속(0.5x/1.0x/1.5x/2.0x)";

        GUIStyle line1Style = GetSpeedIndicatorStyle();
        GUIStyle line2Style = GetSpeedIndicatorHintStyle();
        Vector2 size1 = line1Style.CalcSize(new GUIContent(line1));
        Vector2 size2 = line2Style.CalcSize(new GUIContent(line2));

        const int paddingX = 16;
        const int paddingY = 12; // Thin 프레임(두께 8) 안쪽 여백
        const int lineGap = 2;
        float width = Mathf.Max(size1.x, size2.x) + paddingX * 2;
        float height = size1.y + size2.y + lineGap + paddingY * 2;

        Rect rect = new Rect(10, y, width, height);
        GUIMenuStyleUtil.DrawPanelBox(rect, GUIMenuStyleUtil.PanelKind.Thin);
        GUI.Label(new Rect(rect.x + paddingX, rect.y + paddingY, size1.x, size1.y), line1, line1Style);
        GUI.Label(new Rect(rect.x + paddingX, rect.y + paddingY + size1.y + lineGap, size2.x, size2.y), line2, line2Style);
    }

	// 함정 해제 성공/실패 결과 문구용. 유닛이 아니라 임의의 월드 좌표(함정 위치 등)에 띄워야 해서 별도 오버로드로 뒀다.
	public void ShowFloatingTextAt(Vector3 worldPos, string message, Color color, float duration = 0.5f, float characterSize = 0.049f, bool impact = false, Room sourceRoom = null)
	{
		duration = Mathf.Max(0.1f, duration);
		FloatingTextPool pool = GetFloatingTextPool(impact);
		Color.RGBToHSV(color, out float hue, out float saturation, out float value);
		Color fill = Color.HSVToRGB(hue, saturation, Mathf.Clamp(value, 0.68f, 1f));
		fill.a = color.a;
		pool.Show(worldPos, FormatDecimalFractions(message), fill, duration, characterSize, sourceRoom);
	}

	private FloatingTextPool GetFloatingTextPool(bool impact)
	{
		FloatingTextPool pool = impact ? _impactTextPool : _generalTextPool;
		if (pool != null) return pool;
		GameObject poolObject = new GameObject(impact ? "ImpactTextPool" : "GeneralTextPool");
		pool = poolObject.AddComponent<FloatingTextPool>();
		pool.Initialize(LevelUpFontTheme.GetTextFont(impact, floatingTextFont));
		if (impact) _impactTextPool = pool;
		else _generalTextPool = pool;
		return pool;
	}

	private static string FormatDecimalFractions(string message)
	{
		if (string.IsNullOrEmpty(message)) return message;
		var formatted = new StringBuilder(message.Length);
		for (int i = 0; i < message.Length; i++)
		{
			if (i > 0 && i + 1 < message.Length && (message[i] == '.' || message[i] == ',') &&
				char.IsDigit(message[i - 1]) && char.IsDigit(message[i + 1]))
			{
				formatted.Append("<size=50%>");
				do { formatted.Append(message[i++]); } while (i < message.Length && char.IsDigit(message[i]));
				formatted.Append("</size>");
				i--;
			}
			else formatted.Append(message[i]);
		}
		return formatted.ToString();
	}

	// 유닛의 실제 층 오프셋을 포함한다. 방어 결과는 위, 피해 숫자는 아래에 띄워 동시 표시를 구분한다.
	public void ShowUnitCombatText(Unit unit, string message, Color color, bool defense)
	{
		if (unit == null) return;
		var grid = unit.Session?.roomGrid;
		var cell = new Vector3Int(unit.position.x, unit.position.y, unit.currentFloor);
		Room room = null;
		grid?.TryGetValue(cell, out room);
		if (room != null && !room.FogRevealed) return;
		Vector3 pos = VFXManager.GetWorldPos(unit);
		pos.y += defense ? 0.75f : 0.48f;
		int lane = _combatTextLane++ % 3;
		pos.x += (lane - 1) * 0.12f;
		pos.y += lane * (defense ? 0.1f : 0.07f);
		ShowFloatingTextAt(pos, message, color, 0.85f, defense ? 0.036f : 0.046f, true, room);
	}

}
