using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Shows the ending that matches the player's choice and outcome. R restarts the story.</summary>
public class EndingScreen : MonoBehaviour
{
    public Vector3 orbitCenter = new Vector3(0f, 2f, 0f);
    public float orbitRadius = 14f;
    public float orbitHeight = 5f;

    GUIStyle titleStyle, bodyStyle, hintStyle;
    int sh = -1;
    float t;

    void Awake() { StoryUI.I.Objective(""); }

    void Update()
    {
        t += Time.deltaTime;
        var cam = Camera.main;
        if (cam)
        {
            float a = t * 0.12f;
            cam.transform.position = orbitCenter + new Vector3(Mathf.Sin(a) * orbitRadius, orbitHeight, -Mathf.Cos(a) * orbitRadius);
            cam.transform.LookAt(orbitCenter);
        }
        var k = Keyboard.current;
        if (t > 2f && k != null && k.rKey.wasPressedThisFrame)
        {
            GameState.Reset();
            StoryUI.I.LoadSceneWithFade("Village");
        }
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;
        if (titleStyle == null || sh != Screen.height)
        {
            sh = Screen.height;
            float s = Mathf.Max(0.5f, h / 1080f);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(64 * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), alignment = TextAnchor.UpperCenter, wordWrap = true };
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), alignment = TextAnchor.MiddleCenter };
        }

        string title, body;
        Color accent;
        if (GameState.DragonTamed)
        {
            title = "ENDING: THE DRAGON TAMER";
            body = "You chose the Moon Amulet and the path of peace.\nVyrnax now guards the Ember Vale instead of burning it, and the villagers whisper your name with wonder.";
            accent = new Color(0.55f, 0.9f, 1f);
        }
        else if (GameState.DragonDefeated)
        {
            title = "ENDING: HERO OF THE VALE";
            body = "You chose the Ember Sword and faced Vyrnax head-on.\nThe Cinder Wyrm has fallen, and Elder Maren carves your name into the village stone.";
            accent = new Color(1f, 0.75f, 0.3f);
        }
        else
        {
            title = "THE END";
            body = "Your story in the Ember Vale has ended... for now.";
            accent = Color.white;
        }

        float a = Mathf.Clamp01(t / 2f);
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
        GUI.DrawTexture(new Rect(0, h * 0.22f, w, h * 0.5f), Texture2D.whiteTexture);
        GUI.color = old;

        titleStyle.normal.textColor = new Color(accent.r, accent.g, accent.b, a);
        bodyStyle.normal.textColor = new Color(1f, 1f, 1f, a);
        hintStyle.normal.textColor = new Color(1f, 1f, 1f, a * (0.6f + 0.4f * Mathf.Sin(t * 3f)));

        GUI.Label(new Rect(0, h * 0.27f, w, h * 0.12f), title, titleStyle);
        GUI.Label(new Rect(w * 0.15f, h * 0.42f, w * 0.7f, h * 0.2f), body, bodyStyle);
        GUI.Label(new Rect(0, h * 0.62f, w, h * 0.05f), "Press [R] to play again", hintStyle);
        GUI.Label(new Rect(0, h * 0.9f, w, h * 0.05f), "The Ember Vale  -  a Unity story demo by Abel Rios / Habex Studios", hintStyle);
    }
}
