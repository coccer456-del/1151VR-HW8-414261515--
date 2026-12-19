using UnityEngine;

// Shared responsive IMGUI art direction: navy glass, cream and honey accents.
public sealed class UITheme : MonoBehaviour
{
    public Texture2D darkPanel, creamPanel, goldPanel, starIcon, catIcon, flagIcon;
    public Font bodyFont, titleFont;
    public static readonly Color Ink = new Color32(29, 53, 80, 255);
    public static readonly Color Cream = new Color32(255, 247, 224, 255);
    public static readonly Color Mist = new Color32(187, 215, 233, 255);
    public static readonly Color Honey = new Color32(255, 208, 112, 255);
    GUIStyle dark, cream, gold;

    public Matrix4x4 Begin()
    {
        Matrix4x4 original = GUI.matrix;
        float s = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280*s)/2, (Screen.height - 720*s)/2, 0),
                                   Quaternion.identity, new Vector3(s,s,1));
        if (dark == null)
        {
            dark = Skin(darkPanel); cream = Skin(creamPanel); gold = Skin(goldPanel);
        }
        return original;
    }
    GUIStyle Skin(Texture2D texture) => new GUIStyle
    {
        normal = { background = texture },
        border = new RectOffset(19, 19, 19, 19)
    };
    public void End(Matrix4x4 matrix) { GUI.matrix = matrix; GUI.color = Color.white; }
    public void Panel(Rect r, int type = 0) => GUI.Box(r, GUIContent.none, type == 1 ? cream : type == 2 ? gold : dark);
    public void Label(Rect r, string value, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            font = bold ? titleFont : bodyFont,
            fontSize = size,
            alignment = align,
            normal = { textColor = color },
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0)
        };
        GUI.Label(r, value, style);
    }
    public void Line(Rect r, Color color)
    {
        Color prev = GUI.color; GUI.color = color;
        GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = prev;
    }
    public void Image(Rect r, Texture tex, Color tint)
    {
        if (tex == null) return;
        Color prev = GUI.color; GUI.color = tint;
        GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit, true); GUI.color = prev;
    }
    public bool Button(Rect r, string value, bool primary = true)
    {
        GUIStyle style = new GUIStyle(primary ? gold : dark)
        {
            font = titleFont, fontSize = 17, alignment = TextAnchor.MiddleCenter,
            normal = { textColor = primary ? Ink : Cream },
            hover = { background = primary ? creamPanel : goldPanel, textColor = Ink },
            active = { background = creamPanel, textColor = Ink }
        };
        return GUI.Button(r, value, style);
    }
}
