using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Talkable NPC: walk up, press E, read lines, then make a story choice that branches the game.</summary>
public class NPCDialogue : MonoBehaviour
{
    public string npcName = "Elder Maren";
    [TextArea(2, 4)] public string[] lines;
    [TextArea(2, 3)] public string choiceQuestion;
    public string[] choiceOptions;
    [TextArea(2, 4)] public string[] afterChoiceLines;
    [TextArea(2, 4)] public string[] repeatLines;
    public float talkRange = 3.5f;
    public StoryGate gateToOpen;
    public CharacterAnim anim;

    Transform player;
    readonly Queue<string> queue = new Queue<string>();
    bool talking, choosing, done;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p) player = p.transform;
    }

    void Update()
    {
        if (anim) anim.Loop("Idle");
        if (!player) return;
        var k = Keyboard.current;
        bool interact = k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);

        if (!talking)
        {
            if (Vector3.Distance(player.position, transform.position) < talkRange)
            {
                StoryUI.I.Prompt("[E] Talk to " + npcName);
                if (interact) Begin();
            }
            return;
        }

        if (!choosing && interact) Next();
    }

    void Begin()
    {
        talking = true;
        PlayerController.InputLocked = true;
        Vector3 to = player.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);

        queue.Clear();
        var src = done ? repeatLines : lines;
        if (src != null) foreach (var l in src) queue.Enqueue(l);
        Next();
    }

    void Next()
    {
        if (queue.Count > 0)
        {
            StoryUI.I.ShowLine(npcName, queue.Dequeue());
            return;
        }
        if (!done && choiceOptions != null && choiceOptions.Length > 0)
        {
            choosing = true;
            StoryUI.I.ShowChoices(npcName, choiceQuestion, choiceOptions, OnChose);
            return;
        }
        End();
    }

    void OnChose(int i)
    {
        choosing = false;
        done = true;
        GameState.Choice = i == 0 ? HeroChoice.Sword : HeroChoice.Amulet;
        if (gateToOpen) gateToOpen.Open();
        if (anim) anim.OneShot("Spell", 1.4f);
        if (afterChoiceLines != null && i < afterChoiceLines.Length) queue.Enqueue(afterChoiceLines[i]);
        Next();
    }

    void End()
    {
        talking = false;
        StoryUI.I.Hide();
        PlayerController.InputLocked = false;
    }
}
