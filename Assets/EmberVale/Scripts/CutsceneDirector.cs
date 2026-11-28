using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class CutShot
{
    public Vector3 position;
    public Vector3 lookAt;
    public float duration = 3f;
    [TextArea] public string caption;
}

/// <summary>Scripted camera cutscene: blends through shots with captions, locks the player, then hands back control or loads the next scene. Esc skips.</summary>
public class CutsceneDirector : MonoBehaviour
{
    public CutShot[] shots;
    public string loadSceneAfter;

    bool playing;

    public void Play()
    {
        if (playing) return;
        playing = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        PlayerController.InputLocked = true;
        CameraFollow.Overridden = true;
        Transform cam = Camera.main.transform;
        bool skipped = false;

        foreach (var s in shots)
        {
            if (skipped) break;
            if (!string.IsNullOrEmpty(s.caption)) StoryUI.I.Caption(s.caption, s.duration);
            Vector3 p0 = cam.position;
            Quaternion r0 = cam.rotation;
            Quaternion r1 = Quaternion.LookRotation(s.lookAt - s.position);
            float blend = Mathf.Min(1.5f, s.duration * 0.6f);
            float t = 0f;
            while (t < s.duration)
            {
                t += Time.deltaTime;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / blend));
                cam.position = Vector3.Lerp(p0, s.position, a);
                cam.rotation = Quaternion.Slerp(r0, r1, a);
                var k = Keyboard.current;
                if (k != null && k.escapeKey.wasPressedThisFrame) { skipped = true; break; }
                yield return null;
            }
        }

        if (!string.IsNullOrEmpty(loadSceneAfter))
        {
            StoryUI.I.LoadSceneWithFade(loadSceneAfter);
            yield break;
        }
        CameraFollow.Overridden = false;
        PlayerController.InputLocked = false;
        playing = false;
    }
}
