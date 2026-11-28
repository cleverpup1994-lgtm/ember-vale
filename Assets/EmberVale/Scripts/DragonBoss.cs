using System.Collections;
using UnityEngine;

/// <summary>
/// Scripted boss encounter with an awakening event, two phases and two outcomes:
/// defeated (Ember Sword path) or tamed (Moon Amulet path).
/// </summary>
public class DragonBoss : MonoBehaviour
{
    public string bossName = "VYRNAX, THE CINDER WYRM";
    public float maxHealth = 100f;
    public float calmNeeded = 100f;
    public float activateDistance = 20f;
    public float hitRadius = 4.5f;
    public Transform mouth;
    public Material fireMaterial;
    public Renderer[] bodyRenderers;
    public Color baseColor = Color.white;                      // tint multiplier (white = original colors)
    public Color enragedColor = new Color(1.5f, 0.65f, 0.45f);
    public Color calmColor = new Color(0.55f, 1.1f, 1.35f);
    public CharacterAnim anim;
    public float hoverHeight = 0f;

    public bool Active { get; private set; }
    public float Health01 => health / maxHealth;
    public float Calm01 => calm / calmNeeded;

    float health, calm, nextFire, flash;
    bool phase2, finished, awakening;
    Transform player;
    PlayerCombat pc;
    Material[] mats;
    Color[] origColors;
    float baseY;

    bool AmuletRun => GameState.Choice == HeroChoice.Amulet;

    void Start()
    {
        health = maxHealth;
        baseY = transform.position.y;
        CacheMaterials();
        var p = GameObject.FindWithTag("Player");
        if (p) { player = p.transform; pc = p.GetComponent<PlayerCombat>(); }
        SetColor(baseColor);
    }

    void Update()
    {
        if (finished || !player) return;
        if (anim) anim.Loop("Fly");

        if (!Active)
        {
            if (!awakening && Vector3.Distance(player.position, transform.position) < activateDistance)
                StartCoroutine(Awaken());
            return;
        }

        if (hoverHeight > 0f)
        {
            Vector3 hp = transform.position;
            hp.y = baseY + Mathf.Sin(Time.time * 1.6f) * hoverHeight;
            transform.position = hp;
        }

        Vector3 to = player.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), (phase2 ? 90f : 50f) * Time.deltaTime);

        if (flash > 0f)
        {
            flash -= Time.deltaTime;
            if (flash <= 0f) SetColor(CurrentColor());
        }
        else if (AmuletRun) SetColor(CurrentColor());

        if (AmuletRun && calm > 0f && (pc == null || !pc.Channeling))
            calm = Mathf.Max(0f, calm - 2f * Time.deltaTime);

        if (PlayerController.InputLocked) return;
        if (Time.time >= nextFire)
        {
            nextFire = Time.time + (phase2 ? 1.3f : 2.2f);
            Breathe();
        }
    }

    IEnumerator Awaken()
    {
        awakening = true;
        PlayerController.InputLocked = true;
        CameraFollow.SetFocus(transform);
        StoryUI.I.Caption("VYRNAX AWAKENS!\nThe cavern shakes with its roar.", 3f);
        CameraFollow.Shake(1.4f, 0.25f);
        Vector3 s0 = transform.localScale;
        float t = 0f;
        while (t < 1.6f)
        {
            t += Time.deltaTime;
            transform.localScale = s0 * (1f + Mathf.Sin(t * 12f) * 0.03f);
            yield return null;
        }
        transform.localScale = s0;
        PlayerController.InputLocked = false;
        Active = true;
        nextFire = Time.time + 1.5f;
        if (pc) pc.showHUD = true;
        StoryUI.I.Caption(AmuletRun
            ? "Hold [E] near the dragon to calm it with the Moon Amulet. Dodge the fire!"
            : "Strike with [Space] or [Click] when close. Dodge the fire!", 4.5f);
    }

    void Breathe()
    {
        if (anim) anim.OneShot(phase2 ? "Attack2" : "Attack", phase2 ? 1.2f : 0.7f);
        Vector3 origin = mouth ? mouth.position : transform.position + Vector3.up * 5f;
        Vector3 target = player.position + Vector3.up * 0.5f;
        Vector3 dir = (target - origin).normalized;
        int count = phase2 ? 3 : 1;
        const float spread = 14f;
        for (int i = 0; i < count; i++)
        {
            float ang = (i - (count - 1) * 0.5f) * spread;
            SpawnFireball(origin, Quaternion.AngleAxis(ang, Vector3.up) * dir);
        }
    }

    void SpawnFireball(Vector3 pos, Vector3 dir)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Fireball";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.9f;
        if (fireMaterial) go.GetComponent<Renderer>().sharedMaterial = fireMaterial;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.5f, 0.1f);
        light.range = 6f;
        light.intensity = 3f;
        go.AddComponent<Fireball>().Init(dir, phase2 ? 13f : 10f, 15f, player, pc);
    }

    public void TakeHit(float dmg)
    {
        if (!Active || finished) return;
        health = Mathf.Max(0f, health - dmg);
        flash = 0.12f;
        Flash();
        if (anim && Random.value < 0.25f) anim.OneShot("Hit", 0.6f);
        CameraFollow.Shake(0.12f, 0.08f);
        if (!phase2 && health <= maxHealth * 0.5f) EnterPhase2();
        if (health <= 0f) StartCoroutine(Finish(false));
    }

    public void AddCalm(float amount)
    {
        if (!Active || finished) return;
        calm = Mathf.Min(calmNeeded, calm + amount);
        if (!phase2 && calm >= calmNeeded * 0.5f) EnterPhase2();
        if (calm >= calmNeeded) StartCoroutine(Finish(true));
    }

    public void OnPlayerHurt()
    {
        if (AmuletRun) calm = Mathf.Max(0f, calm - 10f);
    }

    void EnterPhase2()
    {
        phase2 = true;
        CameraFollow.Shake(0.8f, 0.2f);
        StoryUI.I.Caption(AmuletRun
            ? "Vyrnax hesitates... then its fear turns to fury!"
            : "Vyrnax is enraged! Its flames burn hotter!", 3.5f);
        SetColor(CurrentColor());
    }

    Color CurrentColor()
    {
        if (AmuletRun) return Color.Lerp(phase2 ? enragedColor : baseColor, calmColor, Calm01);
        return phase2 ? enragedColor : baseColor;
    }

    void CacheMaterials()
    {
        var list = new System.Collections.Generic.List<Material>();
        if (bodyRenderers != null)
            foreach (var r in bodyRenderers)
                if (r) list.AddRange(r.materials);
        mats = list.ToArray();
        origColors = new Color[mats.Length];
        for (int i = 0; i < mats.Length; i++)
            origColors[i] = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : Color.white;
    }

    void SetColor(Color tint)
    {
        if (mats == null) return;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i].HasProperty("_BaseColor"))
            {
                Color o = origColors[i];
                mats[i].SetColor("_BaseColor", new Color(o.r * tint.r, o.g * tint.g, o.b * tint.b, o.a));
            }
    }

    void Flash()
    {
        if (mats == null) return;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i].HasProperty("_BaseColor")) mats[i].SetColor("_BaseColor", Color.white);
    }

    IEnumerator Finish(bool tamed)
    {
        finished = true;
        Active = false;
        StoryUI.I.Objective("");
        if (pc) pc.showHUD = false;
        PlayerController.InputLocked = true;
        foreach (var f in FindObjectsByType<Fireball>(FindObjectsSortMode.None)) Destroy(f.gameObject);

        if (tamed)
        {
            GameState.DragonTamed = true;
            SetColor(calmColor);
            StoryUI.I.Caption("The Moon Amulet glows... Vyrnax lowers its head.\nThe dragon is calm.", 4f);
        }
        else
        {
            GameState.DragonDefeated = true;
            if (anim) anim.Die();
            StoryUI.I.Caption("With a final strike, Vyrnax falls.\nThe Ember Vale is safe.", 4f);
        }
        CameraFollow.Shake(0.6f, 0.15f);

        Vector3 p0 = transform.position;
        Quaternion r0 = transform.rotation;
        float t = 0f;
        while (t < 3f)
        {
            t += Time.deltaTime;
            if (tamed) transform.position = p0 + Vector3.down * Mathf.Min(t, 1f) * Mathf.Max(0.8f, p0.y - 0.2f);
            else if (anim) transform.position = p0 + Vector3.down * Mathf.Min(t * 2f, Mathf.Max(0f, p0.y));
            else
            {
                transform.position = p0 + Vector3.down * (t * 0.6f);
                transform.rotation = r0 * Quaternion.Euler(0f, 0f, t * 12f);
            }
            yield return null;
        }
        yield return new WaitForSeconds(1f);
        StoryUI.I.LoadSceneWithFade("Ending");
    }
}
