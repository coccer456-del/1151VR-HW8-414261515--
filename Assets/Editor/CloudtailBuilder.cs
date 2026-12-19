using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Creates editable scenes and assets on first import; no manual object wiring required.
[InitializeOnLoad]
public static class CloudtailBuilder
{
    const string MainPath = "Assets/Scenes/MainScene.unity";
    const string ClearPath = "Assets/Scenes/ClearScene.unity";
    const string Art = "Assets/Art/";
    const string Anim = "Assets/Animations/";
    const string Audio = "Assets/Audio/";
    static readonly float[] X = {-3.6f, -.2f, 3.6f, 1.0f, -2.8f, -4.2f, -.7f, 3.2f,
                                  4.3f, .8f, -3.3f, -4.0f, -.3f, 3.6f, .9f, -2.6f};
    static readonly float[] Y = {0, 2.1f, 4.3f, 6.5f, 8.7f, 10.95f, 13.1f, 15.35f,
                                  17.55f, 19.8f, 22.0f, 24.25f, 26.45f, 28.7f, 30.9f, 33.1f};

    static CloudtailBuilder()
    {
        EditorApplication.delayCall += AutoBuild;
    }

    static void AutoBuild()
    {
        if (File.Exists(MainPath) && File.Exists(ClearPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            EditorApplication.delayCall += AutoBuild;
            return;
        }
        if (SessionState.GetBool("CloudtailBuilding", false)) return;
        SessionState.SetBool("CloudtailBuilding", true);
        try { Build(); }
        catch (Exception e) { Debug.LogError("Cloudtail setup failed. Use Cloudtail > Rebuild game scenes after resolving errors.\n" + e); }
        finally { SessionState.SetBool("CloudtailBuilding", false); }
    }

    [MenuItem("Cloudtail/Rebuild game scenes")]
    static void Rebuild()
    {
        if (!EditorUtility.DisplayDialog("Rebuild Cloudtail",
            "This regenerates MainScene, ClearScene and animation assets. Any edits made to those generated scenes will be replaced. Continue?",
            "Rebuild", "Cancel")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    [MenuItem("Cloudtail/Open MainScene")]
    static void OpenGame()
    {
        if (!File.Exists(MainPath)) Build();
        else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MainPath);
    }

    static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(Anim);
        AssetDatabase.Refresh();
        ImportSprites();
        RuntimeAnimatorController controller = BuildAnimation();
        PhysicsMaterial2D mat = BuildPhysicsMaterial();
        BuildGameScene(controller, mat);
        BuildClearScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MainPath, true),
            new EditorBuildSettingsScene(ClearPath, true)
        };
        // There is no dependency on the new Input System package; use legacy keyboard input.
        UnityEngine.Object[] settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (settingsAssets.Length > 0)
        {
            SerializedObject settings = new SerializedObject(settingsAssets[0]);
            SerializedProperty input = settings.FindProperty("activeInputHandler");
            if (input != null && input.intValue == 1)
            {
                input.intValue = 2; // Both only if a pre-existing project has New Input only.
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        PlayerSettings.productName = "Cloudtail - The Skyward Trail";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(MainPath);
        Debug.Log("Cloudtail ready. Open MainScene and press Play. Both scenes are registered in Build Profiles.");
    }

    static void ImportSprites()
    {
        foreach (string raw in Directory.GetFiles(Art, "*.png"))
        {
            string p = raw.Replace('\\', '/');
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 2048;
            TextureImporterSettings tis = new TextureImporterSettings();
            ti.ReadTextureSettings(tis);
            tis.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(tis);
            ti.SaveAndReimport();
        }
    }

    static Sprite Sprite(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + n + ".png");
    static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + n + ".png");
    static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + n + ".wav");

    static AnimationClip CreateClip(string name, string[] frames, bool loop)
    {
        string path = Anim + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip { name = name, frameRate = 8 };
        EditorCurveBinding bind = EditorCurveBinding.PPtrCurve("Visual", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe {time = i / 8f, value = Sprite(frames[i])};
        keys[frames.Length] = new ObjectReferenceKeyframe {time = frames.Length / 8f, value = Sprite(frames[0])};
        AnimationUtility.SetObjectReferenceCurve(clip, bind, keys);
        var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static void To(AnimatorState from, AnimatorState to, string condition, AnimatorConditionMode mode,
                   string extra = null, AnimatorConditionMode extraMode = AnimatorConditionMode.If)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0;
        transition.AddCondition(mode, 0, condition);
        if (extra != null) transition.AddCondition(extraMode, 0, extra);
    }

    static RuntimeAnimatorController BuildAnimation()
    {
        string path = Anim + "CatAnimator.controller";
        AssetDatabase.DeleteAsset(path);
        AnimationClip idle = CreateClip("Idle", new [] {"cat_walk1"}, true);
        AnimationClip walk = CreateClip("Walk", new [] {"cat_walk1","cat_walk2","cat_walk3","cat_walk2"}, true);
        AnimationClip air = CreateClip("Airborne", new [] {"cat_walk2"}, true);
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Walking", AnimatorControllerParameterType.Bool);
        c.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState i = sm.AddState("Idle", new Vector3(270,70));
        AnimatorState w = sm.AddState("Walk", new Vector3(510,70));
        AnimatorState a = sm.AddState("Airborne", new Vector3(390,240));
        i.motion = idle; w.motion = walk; a.motion = air; sm.defaultState = i;
        To(i,a,"Airborne",AnimatorConditionMode.If);
        To(w,a,"Airborne",AnimatorConditionMode.If);
        To(i,w,"Walking",AnimatorConditionMode.If,"Airborne",AnimatorConditionMode.IfNot);
        To(w,i,"Walking",AnimatorConditionMode.IfNot,"Airborne",AnimatorConditionMode.IfNot);
        To(a,w,"Airborne",AnimatorConditionMode.IfNot,"Walking",AnimatorConditionMode.If);
        To(a,i,"Airborne",AnimatorConditionMode.IfNot,"Walking",AnimatorConditionMode.IfNot);
        return c;
    }

    static PhysicsMaterial2D BuildPhysicsMaterial()
    {
        string path = Anim + "CloudSurface.physicsMaterial2D";
        PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (mat == null) { mat = new PhysicsMaterial2D("CloudSurface"); AssetDatabase.CreateAsset(mat,path); }
        mat.friction = .08f; mat.bounciness = 0;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static SpriteRenderer MakeSprite(string name, string spriteName, Vector3 p, float w, float h, int order, Transform parent = null)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = p;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); sr.sprite = Sprite(spriteName); sr.sortingOrder = order;
        Vector2 size = sr.sprite.bounds.size;
        go.transform.localScale = new Vector3(w / size.x, h / size.y, 1);
        return sr;
    }

    static UITheme Theme(GameObject go)
    {
        UITheme t = go.AddComponent<UITheme>();
        t.darkPanel = Tex("panel"); t.creamPanel = Tex("cream"); t.goldPanel = Tex("gold");
        t.catIcon = Tex("cat_walk1"); t.starIcon = Tex("star"); t.flagIcon = Tex("flag");
        t.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Body.ttf");
        t.titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Title.ttf");
        return t;
    }

    static CameraFollow CameraRig(Transform player, float centerY)
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0, centerY, -10);
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5.85f; cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(124,163,199,255);
        go.AddComponent<AudioListener>();
        CameraFollow follow = go.AddComponent<CameraFollow>(); follow.player = player;
        SpriteRenderer sky = MakeSprite("Atmospheric Sky", "sky_deluxe", new Vector3(0, centerY, 8), 22,12.375f,-100);
        follow.backdrop = sky;
        return follow;
    }

    static CloudPlatform MakeCloud(int i, Transform parent, PhysicsMaterial2D material)
    {
        bool check = i > 0 && i % 4 == 0;
        float width = i == 0 || i == X.Length-1 ? 4.65f : check ? 4.25f : 3.25f + ((i%3)*.22f);
        GameObject go = new GameObject(string.Format("Cloud {0:00}{1}",i,check ? " - Checkpoint" : ""));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(X[i],Y[i],0);
        SpriteRenderer sr = MakeSprite("Cloud Artwork","cloud",Vector3.zero,width,.98f,5,go.transform);
        if (check) sr.color = new Color32(183,255,234,255);
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(width*.83f,.27f);
        col.offset = new Vector2(0,.085f);
        col.sharedMaterial = material;
        col.usedByEffector = true;
        PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true; eff.useOneWayGrouping = true; eff.surfaceArc = 150;
        eff.useSideFriction = false; eff.useSideBounce = false;
        CloudPlatform cp = go.AddComponent<CloudPlatform>(); cp.checkpoint = check; cp.number = i;
        if (check)
        {
            SpriteRenderer marker = MakeSprite("Camp marker","flag",new Vector3(-width*.31f,.69f,0),.62f,.8f,4,go.transform);
            marker.color = new Color32(160,239,221,255);
            AddWorldLabel("Camp "+(i/4),new Vector3(0,-.49f,0),go.transform);
        }
        else if (i == 0) AddWorldLabel("BASE CAMP",new Vector3(0,-.54f,0),go.transform);
        else if (i == X.Length-1) AddWorldLabel("SUMMIT",new Vector3(0,-.54f,0),go.transform);
        return cp;
    }

    static void AddWorldLabel(string caption, Vector3 pos, Transform parent)
    {
        GameObject go = new GameObject(caption); go.transform.SetParent(parent,false); go.transform.localPosition = pos;
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = caption; text.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Title.ttf");
        text.fontSize = 50; text.characterSize = .052f; text.anchor = TextAnchor.UpperCenter;
        text.color = new Color32(39,67,96,255);
        MeshRenderer mesh=go.GetComponent<MeshRenderer>(); mesh.sharedMaterial = text.font.material; mesh.sortingOrder = 6;
    }

    static void BuildGameScene(RuntimeAnimatorController controller, PhysicsMaterial2D mat)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        GameObject platforms = new GameObject("Cloud Platforms (Physics2D)");
        GameObject pickups = new GameObject("Collectibles");
        GameObject scenery = new GameObject("Scenery - noncolliding");
        System.Random random = new System.Random(62);
        for (int i = 0; i < X.Length; i++)
        {
            MakeCloud(i, platforms.transform, mat);
            if (i > 0)
            {
                float offset = i == X.Length-1 ? -.65f : 0;
                SpriteRenderer star = MakeSprite("Star "+i,"star",new Vector3(X[i]+offset,Y[i]+1.1f,0),.64f,.64f,10,pickups.transform);
                CircleCollider2D collider=star.gameObject.AddComponent<CircleCollider2D>();
                collider.radius = 1.03f; collider.isTrigger = true;
                star.gameObject.AddComponent<StarCollectible>();
            }
            for (int j = 0; j < 2; j++)
            {
                float side = j == 0 ? -1 : 1;
                float px = side * (5.5f + (float)random.NextDouble()*3.1f);
                float py = Y[i]+(float)random.NextDouble()*1.7f;
                float size = 1.9f + (float)random.NextDouble()*2.6f;
                SpriteRenderer wisp = MakeSprite("Distant cloud","wisp",new Vector3(px,py,2),size,size*.5f,-30,scenery.transform);
                wisp.color = new Color(1,1,1,.42f);
                wisp.gameObject.AddComponent<FloatDecoration>();
            }
        }

        Vector3 start = new Vector3(X[0],Y[0]+.73f,0);
        GameObject cat = new GameObject("Player - Orange Cat");
        cat.tag = "Player"; cat.transform.position = start;
        Rigidbody2D rb = cat.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic; rb.mass = 1; rb.gravityScale = 3;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        CircleCollider2D circle = cat.AddComponent<CircleCollider2D>();
        circle.radius = .42f; circle.offset = new Vector2(0,-.08f); circle.sharedMaterial = mat;
        MakeSprite("Visual","cat_walk1",Vector3.zero,1.18f,1.18f,20,cat.transform);
        Animator animator = cat.AddComponent<Animator>(); animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        PlayerController pc = cat.AddComponent<PlayerController>();

        int last = X.Length - 1;
        GameObject goal = new GameObject("Goal Flag - Trigger");
        goal.transform.position = new Vector3(X[last]+1.13f,Y[last]+1.02f,0);
        MakeSprite("Flag Artwork","flag",Vector3.zero,1.12f,1.64f,7,goal.transform);
        BoxCollider2D goalHit = goal.AddComponent<BoxCollider2D>();
        goalHit.size = new Vector2(.9f,1.55f); goalHit.isTrigger = true;
        goal.AddComponent<GoalFlag>();

        CameraRig(cat.transform,3.6f);
        GameObject director = new GameObject("GameDirector - HUD & gameplay");
        Theme(director);
        GameDirector gd = director.AddComponent<GameDirector>();
        gd.player = pc; pc.director = gd; gd.goal = goal.transform; gd.spark = Sprite("spark");
        gd.totalStars = X.Length-1; gd.initialSpawn = start;
        gd.effects = director.AddComponent<AudioSource>(); gd.effects.playOnAwake=false; gd.effects.volume=.55f;
        gd.music = director.AddComponent<AudioSource>(); gd.music.clip=Clip("ambience"); gd.music.loop=true; gd.music.playOnAwake=true; gd.music.volume=.36f;
        gd.jumpSound=Clip("jump"); gd.collectSound=Clip("collect"); gd.checkpointSound=Clip("checkpoint");
        gd.fallSound=Clip("fall"); gd.clearSound=Clip("clear");
        EditorSceneManager.SaveScene(scene,MainPath);
    }

    static void BuildClearScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        CameraRig(null,0);
        GameObject decor = new GameObject("Celebration scenery");
        System.Random rnd = new System.Random(53);
        for (int i = 0; i < 28; i++)
        {
            float px = (float)(rnd.NextDouble()*19-9.5), py=(float)(rnd.NextDouble()*10-5);
            if (Mathf.Abs(px)<4.1f) px += px<0 ? -4.4f : 4.4f;
            float s = .22f+(float)rnd.NextDouble()*.4f;
            SpriteRenderer sr = MakeSprite("Celebration sparkle","spark",new Vector3(px,py,0),s,s,-10,decor.transform);
            sr.gameObject.AddComponent<FloatDecoration>();
        }
        GameObject clear = new GameObject("ClearScreen - click anywhere to replay");
        Theme(clear);
        ClearScreenController ctrl=clear.AddComponent<ClearScreenController>();
        ctrl.audioSource=clear.AddComponent<AudioSource>(); ctrl.audioSource.playOnAwake=false; ctrl.audioSource.volume=.65f;
        ctrl.clearSound=Clip("clear");
        EditorSceneManager.SaveScene(scene,ClearPath);
    }
}
