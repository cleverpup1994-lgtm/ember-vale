using UnityEngine;

public enum ZoneAction { LoadScene, Cutscene, Caption }

/// <summary>Invisible level trigger: load a scene, start a cutscene or show a story caption.</summary>
[RequireComponent(typeof(BoxCollider))]
public class TriggerZone : MonoBehaviour
{
    public ZoneAction action;
    public string sceneName;
    [TextArea] public string captionText;
    public float captionSeconds = 4f;
    public CutsceneDirector cutscene;
    public bool once = true;

    bool fired;

    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (fired && once) return;
        if (!other.CompareTag("Player")) return;
        fired = true;
        switch (action)
        {
            case ZoneAction.LoadScene: StoryUI.I.LoadSceneWithFade(sceneName); break;
            case ZoneAction.Cutscene: if (cutscene) cutscene.Play(); break;
            case ZoneAction.Caption: StoryUI.I.Caption(captionText, captionSeconds); break;
        }
    }
}
