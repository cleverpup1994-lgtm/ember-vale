using System.Collections;
using UnityEngine;

/// <summary>Opening caption for a scene; can react to the player's earlier choice.</summary>
public class SceneIntro : MonoBehaviour
{
    public bool resetStory;
    [TextArea] public string introCaption;
    [TextArea] public string swordLine;
    [TextArea] public string amuletLine;
    public float delay = 1.2f;
    public string objective;
    public string amuletObjective;

    void Awake()
    {
        if (resetStory) GameState.Reset();
        var _ = StoryUI.I;
    }

    IEnumerator Start()
    {
        string obj = (GameState.Choice == HeroChoice.Amulet && !string.IsNullOrEmpty(amuletObjective)) ? amuletObjective : objective;
        if (!string.IsNullOrEmpty(obj)) StoryUI.I.Objective(obj);
        yield return new WaitForSeconds(delay);
        string text = introCaption;
        if (GameState.Choice == HeroChoice.Sword && !string.IsNullOrEmpty(swordLine)) text += "\n" + swordLine;
        if (GameState.Choice == HeroChoice.Amulet && !string.IsNullOrEmpty(amuletLine)) text += "\n" + amuletLine;
        if (!string.IsNullOrEmpty(text)) StoryUI.I.Caption(text, 5f);
    }
}
