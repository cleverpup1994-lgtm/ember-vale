using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// One UI layer for the whole story: dialogue box, branching choices, captions,
/// interaction prompts and fade transitions between scenes.
/// </summary>
public class StoryUI : MonoBehaviour
{
    static StoryUI inst;
    public static StoryUI I
    {
        get
        {
            if (inst == null)
            {
                var go = new GameObject("StoryUI");
                inst = go.AddComponent<StoryUI>();
            }
            return inst;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var _ = I;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m) { var _ = I; }

    string speaker, line;
    string[] choices;
    Action<int> onChoice;
    string caption;
    float captionUntil;
    string prompt;
    int promptFrame = -10;
    float fade = 1f;
    bool loading;
    static string objective;
    float objectivePulse;
    GUIStyle objStyle, objLabelStyle;

    Texture2D px;
    GUIStyle nameStyle, bodyStyle, choiceStyle, captionStyle, promptStyle, hintStyle;
    int styleHeight = -1;

    public bool DialogueOpen => line != null;

    void Awake()
    {
        if (inst != null && inst != this) { Destroy(gameObject); return; }
        inst = this;
        px = new Texture2D(1, 1);
        px.SetPixel(0, 0, Color.white);
        px.Apply();
    }

    void Start() { StartCoroutine(FadeRoutine(0f, 1.2f)); }

    public void ShowLine(string who, string text) { speaker = who; line = text; choices = null; onChoice = null; }
    public void ShowChoices(string who, string text, string[] options, Action<int> cb) { speaker = who; line = text; choices = options; onChoice = cb; }
    public void Hide() { speaker = null; line = null; choices = null; onChoice = null; }
    public void Caption(string text, float seconds) { caption = text; captionUntil = Time.time + seconds; }
    public void Prompt(string text) { prompt = text; promptFrame = Time.frameCount; }
    public void Objective(string text) { objective = text; objectivePulse = 2.5f; }

    public void LoadSceneWithFade(string sceneName)
    {
        if (loading) return;
        loading = true;
        StartCoroutine(LoadRoutine(sceneName));
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        PlayerController.InputLocked = true;
        yield return FadeRoutine(1f, 1f);
        SceneManager.LoadScene(sceneName);
    }

    IEnumerator FadeRoutine(float target, float duration)
    {
        float start = fade, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        fade = target;
    }

    void Update()
    {
        if (choices == null || onChoice == null) return;
        var k = Keyboard.current;
        if (k == null) return;
        int picked = -1;
        if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) picked = 0;
        else if (choices.Length > 1 && (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)) picked = 1;
        if (picked >= 0) Pick(picked);
    }

    void Pick(int i)
    {
        var cb = onChoice;
        choices = null;
        onChoice = null;
        if (cb != null) cb(i);
    }

    void BuildStyles()
    {
        styleHeight = Screen.height;
        float s = Mathf.Max(0.62f, Screen.height / 1080f);
        nameStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * s), fontStyle = FontStyle.Bold };
        nameStyle.normal.textColor = new Color(1f, 0.78f, 0.35f);
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), wordWrap = true };
        bodyStyle.normal.textColor = Color.white;
        choiceStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(28 * s), alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
        choiceStyle.normal.textColor = Color.white;
        captionStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * s), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Italic };
        captionStyle.normal.textColor = new Color(1f, 0.92f, 0.75f);
        promptStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(28 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        promptStyle.normal.textColor = Color.white;
        hintStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(22 * s), alignment = TextAnchor.MiddleRight };
        objLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18 * s), fontStyle = FontStyle.Bold };
        objLabelStyle.normal.textColor = new Color(1f, 0.7f, 0.3f);
        objStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(24 * s), wordWrap = true };
        objStyle.normal.textColor = Color.white;
        hintStyle.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
    }

    void DrawRect(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, px);
        GUI.color = old;
    }

    void Shadowed(Rect r, string text, GUIStyle st, float alpha = 1f)
    {
        var old = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.85f * alpha);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
        st.normal.textColor = new Color(old.r, old.g, old.b, old.a * alpha);
        GUI.Label(r, text, st);
        st.normal.textColor = old;
    }

    void OnGUI()
    {
        if (nameStyle == null || styleHeight != Screen.height) BuildStyles();
        float w = Screen.width, h = Screen.height;

        // Caption (story beats, hints)
        if (!string.IsNullOrEmpty(caption) && Time.time < captionUntil)
        {
            float a = Mathf.Clamp01((captionUntil - Time.time) / 0.5f);
            float cw = w * 0.84f;
            float chh = captionStyle.CalcHeight(new GUIContent(caption), cw) + 6f;
            DrawRect(new Rect(0, h * 0.06f - 8f, w, chh + 16f), new Color(0f, 0f, 0f, 0.35f * a));
            Shadowed(new Rect(w * 0.08f, h * 0.06f, cw, chh), caption, captionStyle, a);
        }

        // Objective tracker (top-left)
        if (!string.IsNullOrEmpty(objective) && line == null)
        {
            if (objectivePulse > 0f) objectivePulse -= Time.deltaTime;
            float ow = w * 0.3f;
            float oh = objStyle.CalcHeight(new GUIContent(objective), ow - 24f);
            float lh = objLabelStyle.CalcHeight(new GUIContent("OBJECTIVE"), ow);
            Rect panel = new Rect(w * 0.015f, h * 0.2f, ow, lh + oh + 16f);
            float glow = objectivePulse > 0f ? 0.25f + 0.25f * Mathf.Sin(Time.time * 8f) : 0f;
            DrawRect(panel, new Color(0.05f, 0.04f, 0.08f, 0.7f));
            DrawRect(new Rect(panel.x, panel.y, 4f, panel.height), new Color(1f, 0.7f, 0.3f, 0.9f + glow));
            if (glow > 0f) DrawRect(panel, new Color(1f, 0.7f, 0.3f, glow * 0.4f));
            GUI.Label(new Rect(panel.x + 14f, panel.y + 6f, ow - 20f, lh), "OBJECTIVE", objLabelStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 6f + lh, ow - 24f, oh), objective, objStyle);
        }

        // Interaction prompt
        if (line == null && promptFrame >= Time.frameCount - 1 && !string.IsNullOrEmpty(prompt))
            Shadowed(new Rect(0, h * 0.8f, w, h * 0.06f), prompt, promptStyle);

        // Dialogue box (sized to its content so text and choices never overlap)
        if (line != null)
        {
            float pad = h * 0.025f;
            float boxW = w * 0.84f;
            float innerW = boxW - pad * 2f;
            float nameH = string.IsNullOrEmpty(speaker) ? 0f : nameStyle.CalcHeight(new GUIContent(speaker), innerW) + h * 0.012f;
            float bodyH = bodyStyle.CalcHeight(new GUIContent(line), innerW);
            float ch = Mathf.Max(h * 0.06f, choiceStyle.CalcHeight(new GUIContent("Ag"), innerW) + 8f), gap = h * 0.012f;
            float extraH = choices != null ? gap + choices.Length * (ch + gap) : h * 0.045f;
            float bh = pad + nameH + bodyH + extraH + pad;
            Rect box = new Rect(w * 0.08f, h - bh - h * 0.04f, boxW, bh);
            DrawRect(box, new Color(0.05f, 0.04f, 0.08f, 0.92f));
            DrawRect(new Rect(box.x, box.y, box.width, 3), new Color(1f, 0.7f, 0.3f, 0.9f));

            float y = box.y + pad;
            if (nameH > 0f)
            {
                GUI.Label(new Rect(box.x + pad, y, innerW, nameH), speaker, nameStyle);
                y += nameH;
            }
            GUI.Label(new Rect(box.x + pad, y, innerW, bodyH), line, bodyStyle);
            y += bodyH;

            if (choices != null)
            {
                y += gap;
                Vector2 mouse = Event.current.mousePosition;
                for (int i = 0; i < choices.Length; i++)
                {
                    Rect r = new Rect(box.x + pad, y, innerW, ch);
                    bool hover = r.Contains(mouse);
                    DrawRect(r, hover ? new Color(1f, 0.7f, 0.3f, 0.35f) : new Color(1f, 1f, 1f, 0.08f));
                    DrawRect(new Rect(r.x, r.y, 4, r.height), new Color(1f, 0.7f, 0.3f, 0.95f));
                    GUI.Label(new Rect(r.x + 16, r.y, r.width - 20, r.height), "[" + (i + 1) + "]   " + choices[i], choiceStyle);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Pick(i); break; }
                    y += ch + gap;
                }
            }
            else
            {
                GUI.Label(new Rect(box.x, box.yMax - h * 0.045f - pad * 0.5f, box.width - pad, h * 0.045f), "[E] Continue", hintStyle);
            }
        }

        // Fade overlay (scene transitions)
        if (fade > 0.001f) DrawRect(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, fade));
    }
}
