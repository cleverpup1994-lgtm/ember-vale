using UnityEngine;

// The Web platform defaults to the "Mobile" quality level (Forward, 4 lights per object),
// which leaves the lantern-lit night scenes nearly black. Use the PC level (Forward+) instead.
public static class WebQuality
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++)
            if (names[i] == "PC") { QualitySettings.SetQualityLevel(i, true); break; }
#endif
    }
}
