using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Player health plus the two choice-driven abilities: Ember Sword (strike) or Moon Amulet (calm).</summary>
public class PlayerCombat : MonoBehaviour
{
    public float maxHealth = 100f;
    public float health;
    public GameObject swordModel;
    public GameObject amuletModel;
    public float swordRange = 5f, swordDamage = 7f, swordCooldown = 0.45f;
    public float calmRange = 10f, calmRate = 14f;
    [HideInInspector] public bool showHUD;

    public bool Channeling { get; private set; }

    DragonBoss boss;
    CharacterAnim anim;
    HeroChoice shown = (HeroChoice)(-1);
    float nextSwing, swingTimer, hurtFlash;
    bool dead;
    GUIStyle label;

    HeroChoice Effective
    {
        get
        {
            if (GameState.Choice == HeroChoice.None && boss != null) return HeroChoice.Sword;
            return GameState.Choice;
        }
    }

    void Start()
    {
        health = maxHealth;
        boss = FindFirstObjectByType<DragonBoss>();
        anim = GetComponent<CharacterAnim>();
        RefreshItem();
    }

    void RefreshItem()
    {
        shown = Effective;
        if (swordModel) swordModel.SetActive(shown == HeroChoice.Sword);
        if (amuletModel) amuletModel.SetActive(shown == HeroChoice.Amulet);
    }

    void Update()
    {
        // Dev/demo shortcut in the lair: F1 = Ember Sword run, F2 = Moon Amulet run (before the dragon wakes)
        var dk = Keyboard.current;
        if (boss != null && !boss.Active && dk != null)
        {
            if (dk.f1Key.wasPressedThisFrame) { GameState.Choice = HeroChoice.Sword; StoryUI.I.Objective("Defeat Vyrnax with the Ember Sword"); }
            if (dk.f2Key.wasPressedThisFrame) { GameState.Choice = HeroChoice.Amulet; StoryUI.I.Objective("Calm Vyrnax with the Moon Amulet"); }
        }
        if (Effective != shown) RefreshItem();
        if (hurtFlash > 0f) hurtFlash -= Time.deltaTime;
        Channeling = false;

        if (!dead && boss != null && boss.Active && !PlayerController.InputLocked)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            float dist = Vector3.Distance(transform.position, boss.transform.position);
            if (Effective == HeroChoice.Sword)
            {
                bool attack = (k != null && k.spaceKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
                if (attack && Time.time >= nextSwing)
                {
                    nextSwing = Time.time + swordCooldown;
                    swingTimer = 0.25f;
                    if (anim) anim.OneShot("Attack", 0.5f);
                    if (dist <= swordRange + boss.hitRadius) boss.TakeHit(swordDamage);
                }
            }
            else if (Effective == HeroChoice.Amulet)
            {
                bool hold = (k != null && k.eKey.isPressed) || (m != null && m.rightButton.isPressed);
                if (hold && dist <= calmRange + boss.hitRadius)
                {
                    Channeling = true;
                    boss.AddCalm(calmRate * Time.deltaTime);
                }
            }
        }
        Animate();
    }

    void Animate()
    {
        if (swordModel && !anim)
        {
            if (swingTimer > 0f)
            {
                swingTimer -= Time.deltaTime;
                float a = 1f - swingTimer / 0.25f;
                swordModel.transform.localRotation = Quaternion.Euler(Mathf.Lerp(-70f, 95f, a), 0f, 0f);
            }
            else swordModel.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        }
        if (amuletModel)
        {
            float s = Channeling ? 0.38f + Mathf.Sin(Time.time * 14f) * 0.08f : 0.25f;
            amuletModel.transform.localScale = Vector3.one * s;
        }
    }

    public void TakeDamage(float amount)
    {
        if (dead) return;
        health -= amount;
        hurtFlash = 0.25f;
        if (anim && health > 0f) anim.OneShot("Hit", 0.35f);
        CameraFollow.Shake(0.2f, 0.12f);
        if (boss) boss.OnPlayerHurt();
        if (health <= 0f)
        {
            dead = true;
            if (anim) anim.Die();
            StartCoroutine(DieRoutine());
        }
    }

    IEnumerator DieRoutine()
    {
        PlayerController.InputLocked = true;
        StoryUI.I.Caption("You fall... but the Vale grants you another chance.", 3f);
        yield return new WaitForSeconds(2.5f);
        StoryUI.I.LoadSceneWithFade(SceneManager.GetActiveScene().name);
    }

    void Bar(Rect r, float v, Color c)
    {
        var old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Texture2D.whiteTexture);
        GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;
        if (hurtFlash > 0f)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 0f, 0f, hurtFlash * 1.2f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }
        if (!showHUD || boss == null) return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            label.normal.textColor = Color.white;
        }
        label.fontSize = Mathf.RoundToInt(24 * Mathf.Max(0.5f, h / 1080f));

        GUI.Label(new Rect(0, h * 0.02f, w, h * 0.04f), boss.bossName, label);
        Bar(new Rect(w * 0.25f, h * 0.065f, w * 0.5f, h * 0.022f), boss.Health01, new Color(0.85f, 0.15f, 0.1f));
        if (Effective == HeroChoice.Amulet)
        {
            GUI.Label(new Rect(0, h * 0.095f, w, h * 0.035f), "CALM", label);
            Bar(new Rect(w * 0.3f, h * 0.13f, w * 0.4f, h * 0.016f), boss.Calm01, new Color(0.4f, 0.85f, 1f));
        }
        Bar(new Rect(w * 0.03f, h * 0.93f, w * 0.25f, h * 0.025f), health / maxHealth, new Color(0.25f, 0.85f, 0.35f));
        string hint = Effective == HeroChoice.Amulet ? "Hold [E] / Right-click near Vyrnax to calm it" : "[Space] / Click to strike when close";
        GUI.Label(new Rect(w * 0.3f, h * 0.92f, w * 0.68f, h * 0.045f), hint, label);
    }
}
