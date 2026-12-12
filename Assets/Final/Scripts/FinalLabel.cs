using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Based on the course handout Assets/S30_Final/FinalLabel.cs.
// 채점 대상 오브젝트 위에 이름표를 띄움
// Game 뷰: Play 중 L 키로 켜고 끔
// Scene 뷰: Scene 뷰 위쪽의 Gizmos 버튼으로 켜고 끔
public class FinalLabel : MonoBehaviour
{
    [SerializeField] string label = "코드 메시: 별 기둥";
    [SerializeField] Vector3 offset = new Vector3(0f, 1.5f, 0f);

    [SerializeField, Min(-1)] int screenRow = -1;

    static Font gameFont;
    GUIStyle gameStyle;

    static bool show = true;          // Game 뷰 이름표: 모든 이름표가 함께 씀
    static int lastToggleFrame = -1;  // 한 프레임에 한 번만 바뀌도록

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetGameView()
    {
        show = true;
        lastToggleFrame = -1;
        gameFont = null;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame
            && lastToggleFrame != Time.frameCount)
        {
            show = !show;
            lastToggleFrame = Time.frameCount;
        }
    }

    // Game 뷰 (Play 중)
    void OnGUI()
    {
        if (!show || Event.current.type != EventType.Repaint) return;
        Camera cam = Camera.main;
        if (!cam) return;

        Vector3 anchor = cam.WorldToViewportPoint(transform.position + offset);
        if (screenRow < 0 && anchor.z <= 0f) return;

        float scale = 1f;
#if UNITY_EDITOR
        // Game view projection uses pixels, while IMGUI uses points on Retina.
        scale = EditorGUIUtility.pixelsPerPoint;
#endif
        Rect pixels = cam.pixelRect;
        var view = new Rect(pixels.x / scale, (Screen.height - pixels.yMax) / scale,
            pixels.width / scale, pixels.height / scale);
        float margin = Mathf.Clamp(view.width * .025f, 12f, 24f);
        var safe = new Rect(view.x + margin, view.y + margin,
            view.width - 2f * margin, view.height - 2f * margin);
        if (safe.width < 80f || safe.height < 80f) return;

        if (gameStyle == null)
        {
            if (!gameFont)
                gameFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR" }, 20);
            gameStyle = MakeStyle(GUI.skin.label);
            gameStyle.font = gameFont;
            gameStyle.padding = new RectOffset(10, 10, 4, 4);
            gameStyle.wordWrap = true;
        }

        gameStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(view.height * .024f), 12, 24);
        var content = new GUIContent(label);
        float width = Mathf.Min(gameStyle.CalcSize(content).x, safe.width);
        float height = gameStyle.CalcHeight(content, width);
        float rowStride = 2f * gameStyle.lineHeight + gameStyle.padding.vertical + 5f;
        float x;
        float y;
        if (screenRow >= 0)
        {
            x = safe.xMin;
            y = safe.yMin + screenRow * rowStride;
        }
        else
        {
            float px = view.x + anchor.x * view.width;
            float py = view.y + (1f - anchor.y) * view.height;
            if (!view.Contains(new Vector2(px, py))) return;
            float top = safe.yMin + 2f * rowStride;
            if (top + height > safe.yMax) return;
            x = Mathf.Clamp(px - width / 2f, safe.xMin, safe.xMax - width);
            y = Mathf.Clamp(py - height / 2f, top, safe.yMax - height);
        }
        if (y + height > safe.yMax) return;
        var box = new Rect(x, y, width, height);
        gameStyle.normal.textColor = new Color(.07f, .12f, .19f);
        Color previousColor = GUI.color;
        GUI.color = new Color(.98f, .98f, 1f, .96f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = previousColor;
        GUI.Label(box, content, gameStyle);
    }

#if UNITY_EDITOR
    // Scene 뷰 (Play 중이 아니어도 보임)
    void OnDrawGizmos()
    {
        GUIStyle style = MakeStyle(EditorStyles.boldLabel);
        Handles.Label(transform.position + offset, label, style);
    }
#endif

    static GUIStyle MakeStyle(GUIStyle baseStyle)
    {
        GUIStyle style = new GUIStyle(baseStyle);
        style.fontSize = 18;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.yellow;
        style.alignment = TextAnchor.MiddleCenter;
        return style;
    }
}