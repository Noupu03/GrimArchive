using UnityEngine;
using UnityEngine.UI;

// uGUI 캔버스 배율을 OnGUI 배율(UIScale.Factor)과 같게 맞춘다 — 하이브리드 UI(캔버스 박스 + OnGUI 글자)와
// 타이틀·설정 패널이 어느 화면 비율에서도 같은 크기로 보이게 한다. 1920×1080에서는 기존 ScaleWithScreenSize와 같다.
[RequireComponent(typeof(CanvasScaler))]
public class UICanvasScaleSync : MonoBehaviour
{
    private CanvasScaler _scaler;

    private void Awake()
    {
        _scaler = GetComponent<CanvasScaler>();
        Apply();
    }

    private void Update() => Apply();

    private void Apply()
    {
        if (_scaler == null) return;
        if (_scaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPixelSize) _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        float f = UIScale.Factor;
        if (!Mathf.Approximately(_scaler.scaleFactor, f)) _scaler.scaleFactor = f;
    }

    // 씬에 있는 ScaleWithScreenSize 캔버스(CoreCanvas·타이틀 등)에 붙인다. 부팅 때와 패널을 다 띄운 뒤 두 번 부른다.
    public static void AttachToScene()
    {
        foreach (CanvasScaler scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            if (scaler.GetComponent<UICanvasScaleSync>() == null) scaler.gameObject.AddComponent<UICanvasScaleSync>();
        }
    }
}
