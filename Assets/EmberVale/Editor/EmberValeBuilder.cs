using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the whole Ember Vale demo (materials, 4 scenes, build settings) from code.
/// Menu: EmberVale > Build Demo Scenes. Safe to re-run: scenes are regenerated.
/// </summary>
public static class EmberValeBuilder
{
    const string Root = "Assets/EmberVale";
    const string MatDir = Root + "/Materials";
    const string SceneDir = Root + "/Scenes";
    const string Art = Root + "/Art";
    const string WarriorFbx = Art + "/Characters/Warrior.fbx";
    const string WizardFbx = Art + "/Characters/Wizard.fbx";
    const string DragonFbx = Art + "/Monsters/Dragon.fbx";
    static string Town(string n) => Art + "/Town/" + n + ".fbx";
    static string Nat(string n) => Art + "/Nature/" + n + ".fbx";
    static VolumeProfile postSpooky, postHell, postWarm;
    static AnimatorController heroCtrl, wizardCtrl, dragonCtrl, batCtrl, skelCtrl;
    const string BatFbx = Art + "/Monsters/Bat.fbx";
    const string SkeletonFbx = Art + "/Monsters/Skeleton.fbx";
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    [MenuItem("EmberVale/Build Demo Scenes")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolder("Assets", "EmberVale");
        EnsureFolder(Root, "Materials");
        EnsureFolder(Root, "Scenes");
        EnsureFolder(Root, "Settings");
        EnsureFolder(Root, "Animation");
        MakeMaterials();
        postSpooky = MakePost("PostSpooky", 0.7f, 30f, -32f, new Color(0.88f, 0.95f, 1.08f), 0.48f, 0.28f);
        postHell = MakePost("PostHell", 0.55f, 32f, -8f, new Color(1.12f, 0.86f, 0.78f), 0.5f, 0.3f);
        postWarm = MakePost("PostWarm", 0.45f, 14f, 12f, Color.white, 0.3f, 0f);
        var grim = TexMat("TownGrim", Art + "/Town/Textures/colormap.png");
        grim.SetColor("_BaseColor", new Color(0.62f, 0.56f, 0.55f));
        mats["TownGrim"] = grim;
        Mat("Ember", new Color(4f, 1.5f, 0.3f), true);
        Mat("Firefly", new Color(1.2f, 3.2f, 2.4f), true);
        ConfigureAnimatedModel(BatFbx, new[] { "Bat_Flying" });
        ConfigureAnimatedModel(SkeletonFbx, new[] { "Skeleton_Idle" });
        batCtrl = MakeController("Bat", BatFbx, new[] { ("Fly", "Bat_Flying") });
        skelCtrl = MakeController("Skeleton", SkeletonFbx, new[] { ("Idle", "Skeleton_Idle") });
        ConfigureAnimatedModel(WarriorFbx, new[] { "Idle", "Idle_Weapon", "Run", "Run_Weapon", "Walk" });
        ConfigureAnimatedModel(WizardFbx, new[] { "Idle", "Walk" });
        ConfigureAnimatedModel(DragonFbx, new[] { "Dragon_Flying" });
        heroCtrl = MakeController("Hero", WarriorFbx, new[] { ("Idle", "Idle"), ("Run", "Run"), ("IdleWeapon", "Idle_Weapon"), ("RunWeapon", "Run_Weapon"), ("Attack", "Sword_Attack"), ("Hit", "RecieveHit"), ("Death", "Death") });
        wizardCtrl = MakeController("Elder", WizardFbx, new[] { ("Idle", "Idle"), ("Spell", "Spell1"), ("Walk", "Walk") });
        dragonCtrl = MakeController("Dragon", DragonFbx, new[] { ("Fly", "Dragon_Flying"), ("Attack", "Dragon_Attack"), ("Attack2", "Dragon_Attack2"), ("Hit", "Dragon_Hit"), ("Death", "Dragon_Death") });

        string village = BuildVillage();
        string forest = BuildForest();
        string lair = BuildLair();
        string ending = BuildEnding();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(village, true),
            new EditorBuildSettingsScene(forest, true),
            new EditorBuildSettingsScene(lair, true),
            new EditorBuildSettingsScene(ending, true),
        };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(village);
        Debug.Log("EmberVale: 4 scenes built and added to Build Settings. Open Village and press Play.");
    }

    [MenuItem("EmberVale/Open Village")]
    static void OpenVillage() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SceneDir + "/Village.unity"); }

    [MenuItem("EmberVale/Open Dragon Lair")]
    static void OpenLair() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SceneDir + "/DragonLair.unity"); }

    // ---------- helpers ----------
    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static Material Mat(string name, Color c, bool unlit = false, float smooth = 0.2f)
    {
        string path = MatDir + "/" + name + ".mat";
        var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = shader;
        m.SetColor("_BaseColor", c);
        if (!unlit && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static void MakeMaterials()
    {
        Mat("Grass", new Color(0.21f, 0.30f, 0.16f));
        Mat("DarkGrass", new Color(0.09f, 0.15f, 0.09f));
        Mat("Path", new Color(0.55f, 0.45f, 0.32f));
        Mat("Stone", new Color(0.48f, 0.47f, 0.50f));
        Mat("DarkStone", new Color(0.17f, 0.15f, 0.17f));
        Mat("Wood", new Color(0.50f, 0.34f, 0.20f));
        Mat("Roof", new Color(0.66f, 0.20f, 0.15f));
        Mat("RoofBlue", new Color(0.20f, 0.30f, 0.55f));
        Mat("Leaves", new Color(0.20f, 0.48f, 0.22f));
        Mat("DarkLeaves", new Color(0.07f, 0.20f, 0.11f));
        Mat("Trunk", new Color(0.32f, 0.22f, 0.14f));
        Mat("Hero", new Color(0.20f, 0.36f, 0.85f));
        Mat("Skin", new Color(0.92f, 0.74f, 0.58f));
        Mat("Elder", new Color(0.45f, 0.25f, 0.65f));
        Mat("Dragon", new Color(0.45f, 0.08f, 0.06f), false, 0.55f);
        Mat("Bone", new Color(0.88f, 0.84f, 0.72f));
        Mat("Fire", new Color(3.2f, 1.4f, 0.25f), true);
        Mat("Lava", new Color(3.5f, 0.9f, 0.12f), true);
        Mat("Barrier", new Color(0.5f, 2.0f, 2.6f), true);
        Mat("Steel", new Color(0.86f, 0.88f, 0.92f), false, 0.85f);
        Mat("Gold", new Color(0.95f, 0.75f, 0.20f), false, 0.7f);
        Mat("Moon", new Color(1.0f, 2.2f, 2.8f), true);
        Mat("Glow", new Color(2.6f, 1.8f, 0.8f), true);
        Mat("Black", Color.black, true);
        Mat("Water", new Color(0.20f, 0.45f, 0.72f), false, 0.9f);
    }

    static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

    static string Save(Scene s, string name)
    {
        string path = SceneDir + "/" + name + ".unity";
        EditorSceneManager.SaveScene(s, path);
        return path;
    }

    static Transform Group(string name, Transform parent, Vector3 localPos, float rotY = 0f)
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        return g.transform;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat,
                           Vector3 localEuler = default, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = Quaternion.Euler(localEuler);
        g.transform.localScale = scale;
        if (mat != null && mats.TryGetValue(mat, out var m)) g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static Light PointLight(string name, Transform parent, Vector3 localPos, Color c, float range, float intensity)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.range = range;
        l.intensity = intensity;
        if (c.r > c.b) g.AddComponent<TorchFlicker>();
        return l;
    }

    static void InvisibleWall(Transform parent, Vector3 pos, Vector3 scale)
    {
        var w = Prim(PrimitiveType.Cube, "InvisibleWall", parent, pos, scale, null);
        w.GetComponent<MeshRenderer>().enabled = false;
    }

    static TriggerZone Zone(string name, Vector3 pos, Vector3 size, ZoneAction action)
    {
        var g = new GameObject(name);
        g.transform.position = pos;
        var bc = g.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = size;
        var z = g.AddComponent<TriggerZone>();
        z.action = action;
        return z;
    }

    static void SetupSun(Color c, float intensity, Vector3 euler)
    {
        var l = Object.FindFirstObjectByType<Light>();
        if (!l) return;
        l.color = c;
        l.intensity = intensity;
        l.shadows = LightShadows.Soft;
        l.transform.rotation = Quaternion.Euler(euler);
    }

    static void Fog(Color c, float density)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = c;
        RenderSettings.fogDensity = density;
    }

    // ---------- art pipeline ----------
    static VolumeProfile MakePost(string name, float exposure, float contrast, float saturation, Color filter, float vignette, float grain)
    {
        string path = Root + "/Settings/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)) AssetDatabase.DeleteAsset(path);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, path);
        var bloom = prof.Add<Bloom>(true);
        bloom.intensity.Override(1.4f);
        bloom.threshold.Override(0.9f);
        bloom.scatter.Override(0.72f);
        var tone = prof.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);
        var ca = prof.Add<ColorAdjustments>(true);
        ca.postExposure.Override(exposure);
        ca.contrast.Override(contrast);
        ca.saturation.Override(saturation);
        ca.colorFilter.Override(filter);
        var split = prof.Add<SplitToning>(true);
        split.shadows.Override(new Color(0.28f, 0.38f, 0.5f));
        split.highlights.Override(new Color(1f, 0.72f, 0.45f));
        split.balance.Override(-15f);
        var vig = prof.Add<Vignette>(true);
        vig.intensity.Override(vignette);
        vig.smoothness.Override(0.5f);
        if (grain > 0f)
        {
            var fg = prof.Add<FilmGrain>(true);
            fg.intensity.Override(grain);
        }
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
        return prof;
    }

    static void AddPost(VolumeProfile prof)
    {
        var g = new GameObject("PostFX");
        var v = g.AddComponent<Volume>();
        v.isGlobal = true;
        v.profile = prof;
        var cam = Camera.main;
        if (cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
    }

    static void Night(Color sun, float intensity, Vector3 euler, Color ambient, Color fog, float density)
    {
        SetupSun(sun, intensity, euler);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        Fog(fog, density);
        var cam = Camera.main;
        if (cam)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fog;
        }
    }

    static Mesh sphereMesh;
    static void Particles(string name, Vector3 pos, Vector3 box, string mat, float rate, float size, float lifetime, Vector3 velocity, float noise)
    {
        if (!sphereMesh)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
        }
        var g = new GameObject(name);
        g.transform.position = pos;
        var ps = g.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = size;
        main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = rate;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = box;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = velocity.x; vel.y = velocity.y; vel.z = velocity.z;
        var nz = ps.noise;
        nz.enabled = noise > 0f;
        nz.strength = noise;
        nz.frequency = 0.4f;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = sphereMesh;
        r.sharedMaterial = mats[mat];
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Bats(Transform parent, Vector3 center, int count, float radius, float height, int seed)
    {
        var rng = new System.Random(seed);
        for (int i = 0; i < count; i++)
        {
            var bat = Group("Bat", parent, center);
            var model = Model(BatFbx, bat, Vector3.zero, 0f, 0.7f);
            var anim = model.GetComponentInChildren<Animator>();
            if (!anim) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = batCtrl;
            anim.applyRootMotion = false;
            var orbit = bat.gameObject.AddComponent<BatOrbit>();
            orbit.center = center;
            orbit.radius = radius * (0.6f + (float)rng.NextDouble() * 0.6f);
            orbit.height = height + (float)rng.NextDouble() * 4f;
            orbit.speed = (rng.Next(2) == 0 ? -1f : 1f) * (0.35f + (float)rng.NextDouble() * 0.5f);
        }
    }

    static void Skeleton(Transform parent, Vector3 pos, float rotY)
    {
        var model = Model(SkeletonFbx, parent, pos, rotY, 0.62f);
        var anim = model.GetComponentInChildren<Animator>();
        if (!anim) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = skelCtrl;
        anim.applyRootMotion = false;
        var bc = model.AddComponent<CapsuleCollider>();
        bc.center = new Vector3(0f, 1.5f, 0f);
        bc.height = 3f;
        bc.radius = 0.6f;
    }

    static void ConfigureAnimatedModel(string path, string[] loopClips)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) { Debug.LogWarning("No importer for " + path); return; }
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = true;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            string shortName = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
            c.loopTime = loopClips.Contains(shortName);
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
    }

    static AnimatorController MakeController(string name, string fbx, (string state, string clip)[] map)
    {
        string path = Root + "/Animation/" + name + ".controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path)) AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
        bool first = true;
        foreach (var m in map)
        {
            var clip = clips.FirstOrDefault(c => c.name.EndsWith("|" + m.clip) || c.name == m.clip);
            if (!clip) { Debug.LogWarning("Clip not found: " + m.clip + " in " + fbx); continue; }
            var st = sm.AddState(m.state);
            st.motion = clip;
            if (first) { sm.defaultState = st; first = false; }
        }
        return ctrl;
    }

    static GameObject Model(string path, Transform parent, Vector3 localPos, float rotY, float scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject g = prefab ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : new GameObject("Missing_" + System.IO.Path.GetFileNameWithoutExtension(path));
        if (!prefab) Debug.LogWarning("Missing model " + path);
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        g.transform.localScale = Vector3.one * scale;
        if (path.Contains("/Town/") && mats.TryGetValue("TownGrim", out var grimMat))
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var arr = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = grimMat;
                r.sharedMaterials = arr;
            }
        return g;
    }

    static void BoxFromBounds(GameObject g)
    {
        var rends = g.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) return;
        Bounds b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        var bc = g.AddComponent<BoxCollider>();
        bc.center = g.transform.InverseTransformPoint(b.center);
        Vector3 ls = g.transform.lossyScale;
        bc.size = new Vector3(b.size.x / ls.x, b.size.y / ls.y, b.size.z / ls.z);
    }

    static Material TexMat(string name, string texPath)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        var m = Mat(name, Color.white, false, 0.25f);
        if (tex) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Skin(GameObject model, Material body, Material weapon, string weaponKey)
    {
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var m = r.name.Contains(weaponKey) ? weapon : body;
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = m;
            r.sharedMaterials = arr;
        }
    }

    static CharacterAnim Animate(GameObject host, GameObject model, AnimatorController ctrl)
    {
        var animator = model.GetComponentInChildren<Animator>();
        if (!animator) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;
        var ca = host.AddComponent<CharacterAnim>();
        ca.animator = animator;
        return ca;
    }

    static readonly string[] groundWalls = { "wall", "wall-window-shutters", "wall", "wall-window-small" };
    static readonly string[] upperWalls = { "wall-wood", "wall-wood-window-shutters", "wall-wood-detail-cross", "wall-wood-window-small", "wall-wood-detail-diagonal" };

    /// <summary>Assembles a house from Kenney modular pieces: stone ground floor, timber upper floors, gabled roof. Door faces local -Z.</summary>
    static void KHouse(Transform parent, Vector3 pos, float rotY, int w, int d, int floors, float S, int seed)
    {
        var h = Group("House", parent, pos, rotY);
        var rng = new System.Random(seed);
        int doorX = w / 2;
        for (int f = 0; f < floors; f++)
        {
            float y = f * S;
            for (int x = 0; x < w; x++)
                for (int z = 0; z < d; z++)
                {
                    Vector3 c = new Vector3((x - (w - 1) * 0.5f) * S, y, (z - (d - 1) * 0.5f) * S);
                    var set = f == 0 ? groundWalls : upperWalls;
                    if (x == 0) Model(Town(set[rng.Next(set.Length)]), h, c, 0f, S);
                    if (x == w - 1) Model(Town(set[rng.Next(set.Length)]), h, c, 180f, S);
                    if (z == d - 1) Model(Town(set[rng.Next(set.Length)]), h, c, 90f, S);
                    if (z == 0)
                    {
                        string piece = (f == 0 && x == doorX) ? "wall-door" : set[rng.Next(set.Length)];
                        Model(Town(piece), h, c, -90f, S);
                    }
                }
        }
        for (int x = 0; x < w; x++)
            for (int z = 0; z < d; z++)
            {
                Vector3 c = new Vector3((x - (w - 1) * 0.5f) * S, floors * S, (z - (d - 1) * 0.5f) * S);
                Model(Town("roof-gable"), h, c, 90f, S);
            }
        float doorLocalX = (doorX - (w - 1) * 0.5f) * S;
        PointLight("DoorLight", h, new Vector3(doorLocalX, 2.4f, -d * S * 0.5f - 0.8f), new Color(1f, 0.6f, 0.28f), 6f, 2.2f);
        if (floors > 1) PointLight("WindowLight", h, new Vector3(-doorLocalX * 0.5f, S + 1.6f, -d * S * 0.5f - 0.5f), new Color(1f, 0.7f, 0.35f), 4f, 1.4f);
        var bc = h.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, floors * S * 0.5f, 0f);
        bc.size = new Vector3(w * S, floors * S, d * S);
    }

    static readonly string[] brightTrees = { "tree_oak", "tree_default", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_pineDefaultA" };
    static readonly string[] darkTrees = { "tree_oak_dark", "tree_default_dark", "tree_detailed_dark", "tree_fat_darkh", "tree_pineDefaultB", "tree_pineTallA_detailed", "tree_pineTallA" };

    static void KTree(Transform parent, Vector3 pos, string name, float scale, float rotY)
    {
        var t = Model(Nat(name), parent, pos, rotY, scale);
        var bc = t.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.5f, 0f);
        bc.size = new Vector3(0.14f, 1f, 0.14f);
    }

    static void Decor(Transform parent, string name, Vector3 pos, float scale, float rotY, bool collider)
    {
        var g = Model(Nat(name), parent, pos, rotY, scale);
        if (collider) BoxFromBounds(g);
    }

    static void KLantern(Transform parent, Vector3 pos)
    {
        var l = Model(Town("lantern"), parent, pos, 0f, 1.8f);
        PointLight("LampLight", l.transform, new Vector3(0f, 1.35f, 0f), new Color(1f, 0.62f, 0.3f), 10f, 3.2f);
    }

    // ---------- characters ----------
    static GameObject MakePlayer(Vector3 pos)
    {
        var root = new GameObject("Hero");
        root.tag = "Player";
        root.transform.position = pos;
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.9f;
        cc.radius = 0.4f;
        cc.center = Vector3.zero;
        root.AddComponent<PlayerController>();
        var combat = root.AddComponent<PlayerCombat>();

        var model = Model(WarriorFbx, root.transform, new Vector3(0f, -0.95f, 0f), 0f, 0.63f);
        model.name = "WarriorModel";
        Skin(model, TexMat("WarriorSkin", Art + "/Characters/Warrior_Texture.png"), TexMat("WarriorSword", Art + "/Characters/Warrior_Sword_Texture.png"), "Sword");
        Animate(root, model, heroCtrl);

        var sword = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Contains("Sword"));
        if (sword)
        {
            combat.swordModel = sword.gameObject;
            PointLight("SwordGlow", sword, Vector3.zero, new Color(1f, 0.5f, 0.15f), 3f, 1.2f);
        }

        // ARPG-style hero light: the player always carries a pool of light
        var heroLight = PointLight("HeroLight", root.transform, new Vector3(0f, 3.2f, -0.5f), new Color(1f, 0.85f, 0.7f), 12f, 4.5f);
        Object.DestroyImmediate(heroLight.GetComponent<TorchFlicker>());

        var amulet = Prim(PrimitiveType.Sphere, "Amulet", root.transform, new Vector3(0f, 0.45f, 0.38f), Vector3.one * 0.25f, "Moon", default, false);
        PointLight("AmuletGlow", amulet.transform, Vector3.zero, new Color(0.5f, 0.9f, 1f), 4f, 2f);
        amulet.SetActive(false);
        combat.amuletModel = amulet;
        if (sword) sword.gameObject.SetActive(false);
        return root;
    }

    static Transform MakeElder(Vector3 pos, float rotY)
    {
        var elder = Group("Elder Maren", null, pos, rotY);
        var cap = elder.gameObject.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 1f, 0f);
        cap.height = 2f;
        cap.radius = 0.5f;
        var model = Model(WizardFbx, elder, Vector3.zero, 0f, 0.66f);
        Skin(model, TexMat("WizardSkin", Art + "/Characters/Wizard_Texture.png"), TexMat("WizardStaff", Art + "/Characters/Wizard_Staff_Texture.png"), "Staff");
        var ca = Animate(elder.gameObject, model, wizardCtrl);
        var staff = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Contains("Staff"));
        PointLight("OrbLight", staff ? staff : elder, staff ? Vector3.zero : new Vector3(0.6f, 2.2f, 0.3f), new Color(0.5f, 0.9f, 1f), 5f, 2.2f);
        PointLight("ElderLight", elder, new Vector3(0f, 3.2f, 1.2f), new Color(0.65f, 0.85f, 1f), 8f, 2.8f);
        var npc = elder.gameObject.AddComponent<NPCDialogue>();
        npc.anim = ca;
        return elder;
    }

    static void SetupCamera(GameObject player, Vector3 offset)
    {
        var cam = Camera.main;
        if (!cam) return;
        var cf = cam.gameObject.AddComponent<CameraFollow>();
        cf.target = player.transform;
        cf.offset = offset;
        cam.transform.position = player.transform.position + offset;
        cam.transform.LookAt(player.transform.position + Vector3.up);
        cam.farClipPlane = 400f;
        cam.fieldOfView = 50f;
    }

    // ---------- scenes ----------
    static string BuildVillage()
    {
        var s = NewScene();
        Night(new Color(0.5f, 0.58f, 0.85f), 0.45f, new Vector3(32f, -40f, 0f), new Color(0.17f, 0.18f, 0.24f), new Color(0.06f, 0.07f, 0.10f), 0.022f);
        var world = Group("World", null, Vector3.zero);

        Prim(PrimitiveType.Plane, "Ground", world, Vector3.zero, new Vector3(9f, 1f, 9f), "Grass");
        for (int i = 0; i < 17; i++) Model(Town("road"), world, new Vector3(0f, 0.01f, -30f + i * 4f), 0f, 4f);

        // plaza: fountain + market
        var fountain = Model(Town("fountain-round"), world, new Vector3(0f, 0f, 5f), 0f, 3.2f);
        BoxFromBounds(fountain);
        Model(Town("fountain-center"), world, new Vector3(0f, 0f, 5f), 0f, 3.2f);
        PointLight("FountainGlow", world, new Vector3(0f, 1.5f, 5f), new Color(0.6f, 0.85f, 1f), 6f, 1.2f);
        var stall1 = Model(Town("stall-red"), world, new Vector3(-5.5f, 0f, 10.5f), 90f, 2.6f); BoxFromBounds(stall1);
        var stall2 = Model(Town("stall-green"), world, new Vector3(5.8f, 0f, 0.5f), -90f, 2.6f); BoxFromBounds(stall2);
        Model(Town("stall-stool"), world, new Vector3(-4f, 0f, 9f), 0f, 2.6f);
        var cart = Model(Town("cart"), world, new Vector3(6.5f, 0f, -11f), 25f, 2.6f); BoxFromBounds(cart);
        Model(Town("banner-red"), world, new Vector3(-6.9f, 2.2f, 10.5f), 0f, 2.6f);

        // houses
        float S = 3.2f;
        KHouse(world, new Vector3(-11f, 0f, -18f), -90f, 2, 2, 2, S, 1);
        KHouse(world, new Vector3(-11f, 0f, -5f), -90f, 3, 2, 1, S, 2);
        KHouse(world, new Vector3(-11f, 0f, 15f), -90f, 2, 2, 2, S, 3);
        KHouse(world, new Vector3(-11f, 0f, 26f), -90f, 2, 2, 1, S, 4);
        KHouse(world, new Vector3(11f, 0f, -16f), 90f, 2, 2, 1, S, 5);
        KHouse(world, new Vector3(11f, 0f, -3f), 90f, 2, 2, 2, S, 6);
        KHouse(world, new Vector3(11f, 0f, 15f), 90f, 3, 2, 2, S, 7);
        KHouse(world, new Vector3(11f, 0f, 26f), 90f, 2, 2, 1, S, 8);

        for (int i = 0; i < 5; i++)
        {
            KLantern(world, new Vector3(-2.6f, 0f, -26f + i * 12f));
            KLantern(world, new Vector3(2.6f, 0f, -20f + i * 12f));
        }

        var rng = new System.Random(7);
        for (int i = 0; i < 70; i++)
        {
            float side = rng.Next(2) == 0 ? -1f : 1f;
            float x = side * (17f + (float)rng.NextDouble() * 17f);
            float z = -36f + (float)rng.NextDouble() * 72f;
            KTree(world, new Vector3(x, 0f, z), darkTrees[rng.Next(darkTrees.Length)], 5.5f + (float)rng.NextDouble() * 3f, (float)rng.NextDouble() * 360f);
        }
        for (int i = 0; i < 26; i++)
        {
            float x = -32f + (float)rng.NextDouble() * 64f;
            KTree(world, new Vector3(x, 0f, -35f - (float)rng.NextDouble() * 4f), darkTrees[rng.Next(darkTrees.Length)], 6f + (float)rng.NextDouble() * 3f, (float)rng.NextDouble() * 360f);
            if (Mathf.Abs(x) > 7f) KTree(world, new Vector3(x, 0f, 36f + (float)rng.NextDouble() * 4f), darkTrees[rng.Next(darkTrees.Length)], 6f + (float)rng.NextDouble() * 3f, (float)rng.NextDouble() * 360f);
        }
        string[] flowers = { "flower_redA", "flower_yellowA", "flower_purpleA", "plant_bushDetailed", "grass_large", "plant_bush" };
        for (int i = 0; i < 90; i++)
        {
            float side = rng.Next(2) == 0 ? -1f : 1f;
            float x = side * (3.2f + (float)rng.NextDouble() * 12f);
            float z = -32f + (float)rng.NextDouble() * 64f;
            if (Mathf.Abs(x) < 7f && z > -2f && z < 12f) continue;
            Decor(world, flowers[rng.Next(flowers.Length)], new Vector3(x, 0f, z), 3f + (float)rng.NextDouble() * 1.5f, (float)rng.NextDouble() * 360f, false);
        }
        for (int i = 0; i < 8; i++)
        {
            float side = rng.Next(2) == 0 ? -1f : 1f;
            Decor(world, i % 2 == 0 ? "rock_tallA" : "rock_largeB", new Vector3(side * (15f + (float)rng.NextDouble() * 4f), 0f, -30f + i * 8f), 2.5f, (float)rng.NextDouble() * 360f, true);
        }

        // boundary + north gate
        var walls = Group("Boundary", world, Vector3.zero);
        InvisibleWall(walls, new Vector3(-34f, 3f, 0f), new Vector3(1f, 6f, 72f));
        InvisibleWall(walls, new Vector3(34f, 3f, 0f), new Vector3(1f, 6f, 72f));
        InvisibleWall(walls, new Vector3(0f, 3f, -34f), new Vector3(72f, 6f, 1f));
        InvisibleWall(walls, new Vector3(-19.5f, 3f, 34f), new Vector3(29f, 6f, 1f));
        InvisibleWall(walls, new Vector3(19.5f, 3f, 34f), new Vector3(29f, 6f, 1f));
        var gateG = Group("NorthGate", world, new Vector3(0f, 0f, 34f));
        float B = 2.4f;
        foreach (float gx in new[] { -4.2f, 4.2f })
            for (int k = 0; k < 2; k++)
            {
                var blk = Model(Town("wall-block"), gateG, new Vector3(gx, k * B, 0f), 0f, B);
                BoxFromBounds(blk);
            }
        foreach (float gx in new[] { -2.4f, 0f, 2.4f })
            Model(Town("wall-block-half"), gateG, new Vector3(gx, 2f * B, 0f), 0f, B);
        Model(Town("banner-red"), gateG, new Vector3(-3f, 2.6f, -1.3f), -90f, 2.4f);
        Model(Town("banner-red"), gateG, new Vector3(5.4f, 2.6f, -1.3f), -90f, 2.4f);

        var barrier = Prim(PrimitiveType.Cube, "MagicBarrier", world, new Vector3(0f, 2.4f, 34f), new Vector3(6f, 4.8f, 0.3f), "Barrier");
        var gate = barrier.AddComponent<StoryGate>();
        var beacon = Group("ExitBeacon", world, new Vector3(0f, 0f, 37f));
        Prim(PrimitiveType.Cylinder, "Beam", beacon, new Vector3(0f, 15f, 0f), new Vector3(1.2f, 15f, 1.2f), "Glow", default, false);
        var bl = PointLight("BeaconLight", beacon, new Vector3(0f, 3f, -2f), new Color(1f, 0.75f, 0.4f), 18f, 5f);
        Object.DestroyImmediate(bl.GetComponent<TorchFlicker>());
        beacon.gameObject.SetActive(false);
        gate.beacon = beacon.gameObject;
        PointLight("BarrierGlow", barrier.transform, new Vector3(0f, 0f, -2f), new Color(0.3f, 0.9f, 1f), 9f, 2.5f);

        var exit = Zone("ExitToForest", new Vector3(0f, 1.5f, 37.5f), new Vector3(24f, 4f, 2f), ZoneAction.LoadScene);
        exit.sceneName = "ForestPath";

        var elder = MakeElder(new Vector3(4.3f, 0f, 8.6f), 210f);
        var npc = elder.GetComponent<NPCDialogue>();
        npc.npcName = "Elder Maren";
        npc.lines = new[]
        {
            "Ah... a traveler. You arrive at a dark hour for the Ember Vale.",
            "The dragon Vyrnax has woken beneath Cinder Peak. Its fire has already scorched our northern fields.",
            "Long ago, the founders of this village left two relics behind. Only one may be carried into the dragon's lair.",
        };
        npc.choiceQuestion = "Which relic will you take, hero?";
        npc.choiceOptions = new[] { "Take the Ember Sword  (fight the dragon)", "Take the Moon Amulet  (calm the dragon)" };
        npc.afterChoiceLines = new[]
        {
            "The Ember Sword... a warrior's choice. Strike true, and the Vale will remember your name. The barrier to the north is open.",
            "The Moon Amulet... a rare choice. Perhaps Vyrnax is no monster, only a creature in pain. The barrier to the north is open.",
        };
        npc.repeatLines = new[] { "Follow the forest path north to Cinder Peak. May the embers guide you." };
        npc.gateToOpen = gate;

        // graveyard by the village entrance
        var grave = Group("Graveyard", world, new Vector3(7f, 0f, -26f));
        for (int i = 0; i < 6; i++)
        {
            Model(Town(i == 2 ? "fence-broken" : "fence"), grave, new Vector3(-3.2f, 0f, -4f + i * 1.6f), 0f, 1.6f);
            Model(Town(i == 4 ? "fence-broken" : "fence"), grave, new Vector3(4.2f, 0f, -4f + i * 1.6f), 180f, 1.6f);
        }
        for (int i = 0; i < 6; i++)
        {
            var tomb = Model(Nat(i % 3 == 0 ? "statue_obelisk" : "stone_tallA"), grave, new Vector3(-1.5f + (i % 3) * 2.2f, 0f, -2.5f + (i / 3) * 3f), (i * 37) % 30 - 15, i % 3 == 0 ? 2.2f : 1f);
            BoxFromBounds(tomb);
        }
        KTree(grave, new Vector3(3f, 0f, 3.5f), "tree_detailed_dark", 6f, 40f);
        Skeleton(grave, new Vector3(-1f, 0f, 2.5f), 200f);
        PointLight("GraveGlow", grave, new Vector3(0f, 1f, 0f), new Color(0.35f, 0.9f, 0.7f), 7f, 1.6f);
        Particles("Wisps", new Vector3(7f, 0.8f, -26f), new Vector3(8f, 1.5f, 8f), "Firefly", 10f, 0.07f, 5f, new Vector3(0f, 0.15f, 0f), 0.6f);
        Bats(world, new Vector3(0f, 0f, 5f), 6, 11f, 11f, 3);
        Bats(world, new Vector3(7f, 0f, -26f), 3, 5f, 7f, 4);

        var player = MakePlayer(new Vector3(0f, 1f, -26f));
        SetupCamera(player, new Vector3(0f, 12f, -8.5f));
        AddPost(postSpooky);

        var dir = new GameObject("GameDirector").AddComponent<SceneIntro>();
        dir.resetStory = true;
        dir.introCaption = "THE EMBER VALE\nNight has fallen. Find Elder Maren in the village square.   [WASD] Move   [E] Talk";
        dir.objective = "Find Elder Maren by the fountain";

        return Save(s, "Village");
    }

    static string BuildForest()
    {
        var s = NewScene();
        Night(new Color(0.45f, 0.5f, 0.8f), 0.32f, new Vector3(30f, -20f, 0f), new Color(0.12f, 0.13f, 0.17f), new Color(0.035f, 0.045f, 0.065f), 0.02f);
        var world = Group("World", null, Vector3.zero);

        Prim(PrimitiveType.Plane, "Ground", world, new Vector3(0f, 0f, 60f), new Vector3(7f, 1f, 16f), "DarkGrass");
        Prim(PrimitiveType.Cube, "Trail", world, new Vector3(0f, 0.01f, 45f), new Vector3(3.6f, 0.02f, 104f), "Path", default, false);
        InvisibleWall(world, new Vector3(-9f, 3f, 45f), new Vector3(1f, 6f, 112f));
        InvisibleWall(world, new Vector3(9f, 3f, 45f), new Vector3(1f, 6f, 112f));
        InvisibleWall(world, new Vector3(0f, 3f, -8f), new Vector3(20f, 6f, 1f));

        var rng = new System.Random(11);
        for (float z = -10f; z < 108f; z += 2.6f)
        {
            for (int k = 0; k < 4; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f;
                float x = side * (9.5f + (float)rng.NextDouble() * 18f);
                KTree(world, new Vector3(x, 0f, z + (float)rng.NextDouble() * 2f), darkTrees[rng.Next(darkTrees.Length)], 7f + (float)rng.NextDouble() * 5f, (float)rng.NextDouble() * 360f);
            }
            if (rng.NextDouble() < 0.4)
            {
                float side = rng.Next(2) == 0 ? -1f : 1f;
                KTree(world, new Vector3(side * (5.5f + (float)rng.NextDouble() * 2.5f), 0f, z), darkTrees[rng.Next(darkTrees.Length)], 6f + (float)rng.NextDouble() * 2f, (float)rng.NextDouble() * 360f);
            }
        }
        string[] floor = { "rock_largeA", "rock_largeC", "log", "log_large", "stump_round", "plant_bushDetailed", "grass_large", "mushroom_tanGroup" };
        for (int i = 0; i < 60; i++)
        {
            float side = rng.Next(2) == 0 ? -1f : 1f;
            Decor(world, floor[rng.Next(floor.Length)], new Vector3(side * (2.6f + (float)rng.NextDouble() * 5.5f), 0f, (float)rng.NextDouble() * 100f), 2.5f + (float)rng.NextDouble() * 1.5f, (float)rng.NextDouble() * 360f, false);
        }
        for (int i = 0; i < 9; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            var pos = new Vector3(side * (3.4f + (float)rng.NextDouble() * 3f), 0f, 6f + i * 10f);
            Decor(world, "mushroom_redGroup", pos, 4f, (float)rng.NextDouble() * 360f, false);
            PointLight("ShroomLight", world, pos + Vector3.up * 0.8f, new Color(0.45f, 0.8f, 1f), 5f, 1.8f);
        }

        var peak = Group("CinderPeak", world, new Vector3(0f, 0f, 135f));
        Prim(PrimitiveType.Sphere, "Base", peak, Vector3.zero, new Vector3(80f, 40f, 60f), "DarkStone");
        Prim(PrimitiveType.Sphere, "Mid", peak, new Vector3(0f, 20f, 5f), new Vector3(50f, 40f, 40f), "DarkStone");
        Prim(PrimitiveType.Sphere, "Top", peak, new Vector3(0f, 38f, 8f), new Vector3(24f, 26f, 20f), "DarkStone");
        Prim(PrimitiveType.Cube, "CaveMouth", peak, new Vector3(0f, 3.5f, -29.6f), new Vector3(8f, 7f, 2f), "Black", default, false);
        for (int i = 0; i < 10; i++)
            Decor(peak, i % 2 == 0 ? "rock_tallA" : "rock_tallB", new Vector3(-22f + i * 4.8f, 0f, -27f - (float)rng.NextDouble() * 3f), 6f + (float)rng.NextDouble() * 4f, (float)rng.NextDouble() * 360f, false);
        PointLight("CaveGlow", peak, new Vector3(0f, 4f, -33f), new Color(1f, 0.4f, 0.1f), 18f, 5f);
        PointLight("SummitGlow", peak, new Vector3(0f, 52f, 8f), new Color(1f, 0.35f, 0.1f), 40f, 7f);

        Particles("Fireflies", new Vector3(0f, 1.6f, 48f), new Vector3(18f, 3f, 104f), "Firefly", 30f, 0.07f, 6f, Vector3.zero, 0.8f);
        Bats(world, new Vector3(0f, 0f, 35f), 4, 9f, 12f, 9);
        Skeleton(world, new Vector3(-4.2f, 0f, 55f), 120f);

        var player = MakePlayer(new Vector3(0f, 1f, -3f));
        SetupCamera(player, new Vector3(0f, 12f, -8.5f));
        AddPost(postSpooky);

        var c1 = Zone("Caption_Quiet", new Vector3(0f, 1.5f, 15f), new Vector3(18f, 4f, 2f), ZoneAction.Caption);
        c1.captionText = "The forest grows quiet...\nEven the birds have fled.";
        var c2 = Zone("Caption_Scorched", new Vector3(0f, 1.5f, 42f), new Vector3(18f, 4f, 2f), ZoneAction.Caption);
        c2.captionText = "Scorched bark. Ash on the wind.\nThe dragon's lair must be close.";

        var cs = new GameObject("Cutscene_CinderPeak").AddComponent<CutsceneDirector>();
        cs.shots = new[]
        {
            new CutShot { position = new Vector3(0f, 26f, 60f), lookAt = new Vector3(0f, 18f, 135f), duration = 4.5f, caption = "Beyond the forest rises Cinder Peak..." },
            new CutShot { position = new Vector3(7f, 7f, 92f), lookAt = new Vector3(0f, 4f, 105f), duration = 4.5f, caption = "...where Vyrnax, the Cinder Wyrm, waits in the dark." },
        };
        cs.loadSceneAfter = "DragonLair";
        var cz = Zone("Trigger_Cutscene", new Vector3(0f, 1.5f, 75f), new Vector3(18f, 4f, 2f), ZoneAction.Cutscene);
        cz.cutscene = cs;

        var dir = new GameObject("GameDirector").AddComponent<SceneIntro>();
        dir.introCaption = "THE WHISPERING WOODS";
        dir.objective = "Follow the forest path north to Cinder Peak";
        dir.swordLine = "The Ember Sword hums in your grip.";
        dir.amuletLine = "The Moon Amulet glows softly against your chest.";

        return Save(s, "ForestPath");
    }

    static string BuildLair()
    {
        var s = NewScene();
        Night(new Color(1f, 0.5f, 0.35f), 0.28f, new Vector3(60f, 10f, 0f), new Color(0.2f, 0.09f, 0.07f), new Color(0.06f, 0.018f, 0.012f), 0.015f);
        var world = Group("World", null, Vector3.zero);
        Prim(PrimitiveType.Plane, "Floor", world, Vector3.zero, new Vector3(7f, 1f, 7f), "DarkStone");

        var rng = new System.Random(5);
        const int segs = 28;
        for (int i = 0; i < segs; i++)
        {
            float a = i * 360f / segs;
            float rad = a * Mathf.Deg2Rad;
            InvisibleWall(world, new Vector3(Mathf.Sin(rad) * 26f, 5f, Mathf.Cos(rad) * 26f), new Vector3(6.4f, 10f, 2f));
            var p = new Vector3(Mathf.Sin(rad) * (28f + (float)rng.NextDouble() * 2f), 0f, Mathf.Cos(rad) * (28f + (float)rng.NextDouble() * 2f));
            Decor(world, rng.Next(2) == 0 ? "rock_tallA" : "rock_tallB", p, 8f + (float)rng.NextDouble() * 6f, (float)rng.NextDouble() * 360f, false);
            Decor(world, "cliff_block_rock", p * 1.15f + Vector3.up * 0f, 9f, a, false);
        }
        for (int i = 0; i < 6; i++)
        {
            float rad = (i * 60f + 30f) * Mathf.Deg2Rad;
            Decor(world, "stone_tallA", new Vector3(Mathf.Sin(rad) * 17f, 0f, Mathf.Cos(rad) * 17f), 5f, i * 47f, true);
        }
        for (int i = 0; i < 5; i++)
        {
            float rad = (i * 72f + 10f) * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Sin(rad) * 21.5f, 0.02f, Mathf.Cos(rad) * 21.5f);
            Prim(PrimitiveType.Cylinder, "LavaPool", world, pos, new Vector3(4.5f, 0.02f, 4.5f), "Lava", default, false);
            PointLight("LavaLight", world, pos + Vector3.up * 0.8f, new Color(1f, 0.4f, 0.1f), 12f, 3.5f);
        }
        Decor(world, "statue_obelisk", new Vector3(-4f, 0f, -21f), 5f, 0f, true);
        Decor(world, "statue_obelisk", new Vector3(4f, 0f, -21f), 5f, 0f, true);
        Decor(world, "campfire_stones", new Vector3(0f, 0f, -12f), 4f, 0f, false);

        // Vyrnax: animated dragon hovering over the arena
        var dragon = Group("Vyrnax", null, new Vector3(0f, 2.2f, 11f), 180f);
        var model = Model(DragonFbx, dragon, Vector3.zero, 0f, 1.9f);
        var ca = Animate(dragon.gameObject, model, dragonCtrl);
        var mouth = Group("Mouth", model.transform, new Vector3(0f, 2.6f, 2.0f));
        PointLight("DragonKey", dragon, new Vector3(0f, 9f, 10f), new Color(1f, 0.62f, 0.42f), 24f, 7f);
        var rim = PointLight("DragonRim", dragon, new Vector3(0f, 8f, -8f), new Color(0.45f, 0.6f, 1f), 20f, 5f);
        PointLight("DragonUnder", dragon, new Vector3(0f, 0.5f, 3f), new Color(1f, 0.35f, 0.1f), 12f, 4f);
        var cap = dragon.gameObject.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0f, 3f, 0f);
        cap.radius = 6.5f;
        cap.height = 14f;

        var boss = dragon.gameObject.AddComponent<DragonBoss>();
        boss.mouth = mouth;
        boss.fireMaterial = mats["Fire"];
        boss.bodyRenderers = model.GetComponentsInChildren<Renderer>();
        boss.anim = ca;
        boss.hoverHeight = 0.6f;
        boss.hitRadius = 7f;
        boss.activateDistance = 22f;

        Particles("Embers", new Vector3(0f, 0.5f, 0f), new Vector3(44f, 1f, 44f), "Ember", 45f, 0.09f, 8f, new Vector3(0f, 0.9f, 0f), 0.5f);
        Skeleton(world, new Vector3(-9f, 0f, -6f), 60f);
        Skeleton(world, new Vector3(10f, 0f, -3f), -70f);
        Skeleton(world, new Vector3(-13f, 0f, 9f), 100f);
        Bats(world, new Vector3(0f, 0f, 4f), 5, 14f, 13f, 21);

        var player = MakePlayer(new Vector3(0f, 1f, -18f));
        SetupCamera(player, new Vector3(0f, 14f, -10f));
        AddPost(postHell);

        var dir = new GameObject("GameDirector").AddComponent<SceneIntro>();
        dir.introCaption = "CINDER PEAK - THE DRAGON'S LAIR";
        dir.objective = "Defeat Vyrnax with the Ember Sword";
        dir.amuletObjective = "Calm Vyrnax with the Moon Amulet";
        dir.swordLine = "Walk forward to face Vyrnax.";
        dir.amuletLine = "Walk forward. Let the amulet speak for you.";
        dir.delay = 0.8f;

        return Save(s, "DragonLair");
    }

    static string BuildEnding()
    {
        var s = NewScene();
        SetupSun(new Color(1f, 0.75f, 0.5f), 1.2f, new Vector3(12f, -40f, 0f));
        Fog(new Color(0.95f, 0.72f, 0.52f), 0.012f);
        var world = Group("World", null, Vector3.zero);
        Prim(PrimitiveType.Plane, "Ground", world, Vector3.zero, new Vector3(7f, 1f, 7f), "Grass");
        KHouse(world, new Vector3(-9f, 0f, 6f), 20f, 2, 2, 2, 3.2f, 21);
        KHouse(world, new Vector3(9f, 0f, 7f), -25f, 2, 2, 1, 3.2f, 22);
        Model(Town("fountain-round"), world, new Vector3(0f, 0f, 2f), 0f, 3f);
        Model(Town("fountain-center"), world, new Vector3(0f, 0f, 2f), 0f, 3f);
        KLantern(world, new Vector3(-3f, 0f, -1f));
        KLantern(world, new Vector3(3f, 0f, -1f));
        var rng = new System.Random(3);
        for (int i = 0; i < 24; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 15f + (float)rng.NextDouble() * 14f;
            KTree(world, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), brightTrees[rng.Next(brightTrees.Length)], 6f + (float)rng.NextDouble() * 3f, (float)rng.NextDouble() * 360f);
        }
        Decor(world, "statue_obelisk", new Vector3(0f, 0f, 7f), 4f, 0f, false);
        PointLight("MonumentGlow", world, new Vector3(0f, 4f, 7f), new Color(1f, 0.8f, 0.4f), 8f, 2f);
        AddPost(postWarm);
        new GameObject("EndingDirector").AddComponent<EndingScreen>();
        return Save(s, "Ending");
    }
}
