using UnityEngine;
using Haare.Client.Routine;
using Haare.Client.UI;

[PanelAttribute("Prefabs/StatusInfoPanel")]
public class StatusInfoPanel : MonoRoutine, ICustomPanel
{
    public SceneUIManager uiManager { get; set; }
    public GameObject panel { get; set; }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
        panel = gameObject;
    }

    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }

    public void BindEvent()
    {
    }

    // 우측 상단 보유 자원 표시(명세서 v0.2 2·3항): 내림 정수 표기 및 선점분 괄호 병기("1000 (-800)").
    private const int PanelWidth = 352;
    private const int PanelY = 50;
    // 큰 창(연구 창 등)이 이 패널과 겹치지 않게 비워 둘 오른쪽 폭(패널 폭 + 오른쪽 여백 + 간격).
    public const float RightReservedWidth = PanelWidth + 10f + 10f;
    private const float MinPanelHeight = 116f;
    private float _contentHeight; // 지난 Repaint에서 잰 내용 높이 - 안내 줄이 붙으면 패널이 늘어난다

    private void OnGUI()
    {
        UIScale.Begin();
        float height = Mathf.Max(MinPanelHeight, _contentHeight + 28f + 8f);
        Rect rect = new Rect(UIScale.W - PanelWidth - 10, PanelY, PanelWidth, height);
        GUIMenuStyleUtil.DrawPanelBox(rect, GUIMenuStyleUtil.PanelKind.Main);

        GUILayout.BeginArea(new Rect(rect.x + 18, rect.y + 14, rect.width - 36, rect.height - 28));
        GUILayout.BeginVertical();

        ResourceManager rm = ResourceManager.Instance;
        if (rm != null)
        {
            GUILayout.Label($"생명 에너지: {rm.FormatResourceDisplay(ResourceType.LifeEnergy)}", GUIMenuStyleUtil.LabelStyle);
            GUILayout.Label($"영혼 파편: {rm.FormatResourceDisplay(ResourceType.SoulShard)}", GUIMenuStyleUtil.LabelStyle);
            if (!rm.IsSoulShardSpendUnlocked)
                GUILayout.Label("※ 첫 코어 완전 활성화 후 영혼 파편 사용 해금", GUIMenuStyleUtil.BodyLabelStyle);
        }

        GUILayout.EndVertical();
        GUIMenuStyleUtil.MeasureContent(ref _contentHeight);
        GUILayout.EndArea();
    }
}
