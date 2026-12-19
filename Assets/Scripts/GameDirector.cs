using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(UITheme))]
public sealed class GameDirector : MonoBehaviour
{
    public PlayerController player;
    public Transform goal;
    public Sprite spark;
    public AudioSource effects, music;
    public AudioClip jumpSound, collectSound, checkpointSound, fallSound, clearSound;
    public int totalStars = 15;
    public Vector3 initialSpawn;
    UITheme ui;
    Vector3 checkpoint;
    int checkpointNumber, stars, falls;
    float elapsed, bestY, toastUntil;
    string toast = "";
    bool paused, finished, muted;
    public bool CanPlay => !paused && !finished;

    void Awake()
    {
        Time.timeScale = 1;
        RunResult.Reset();
        ui = GetComponent<UITheme>();
        checkpoint = initialSpawn;
        bestY = initialSpawn.y;
        muted = PlayerPrefs.GetInt("CloudtailMute", 0) != 0;
        ApplyAudio();
        Notify("Follow the stars to the summit!", 4f);
    }
    void Update()
    {
        if (finished) return;
        if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
        if (Input.GetKeyDown(KeyCode.M)) ToggleAudio();
        if (Input.GetKeyDown(KeyCode.Escape)) SetPause(!paused);
        if (!CanPlay) return;
        elapsed += Time.deltaTime;
        bestY = Mathf.Max(bestY, player.transform.position.y);
        if (player.transform.position.y < Mathf.Max(checkpoint.y - 6.5f, player.HighestLanding - 8.0f))
        {
            falls++;
            Burst(player.transform.position, 10, UITheme.Mist);
            Play(fallSound);
            player.Respawn(checkpoint);
            Notify("Try again  /  Back at your checkpoint", 2.5f);
        }
    }

    void Play(AudioClip clip)
    {
        if (!muted && effects != null && clip != null) effects.PlayOneShot(clip);
    }
    public void PlayJump(Vector3 p) { Play(jumpSound); Burst(p, 8, Color.white); }
    public void Landed(Vector3 p) => Burst(p, 4, UITheme.Mist);
    public void ReachCheckpoint(CloudPlatform cloud)
    {
        if (cloud.number <= checkpointNumber) return;
        checkpointNumber = cloud.number;
        checkpoint = cloud.SpawnPoint;
        Play(checkpointSound);
        Burst(checkpoint, 18, UITheme.Honey);
        Notify("Checkpoint saved!", 2.4f);
    }
    public void Collect(StarCollectible star)
    {
        if (!star.gameObject.activeSelf) return;
        stars++;
        Vector3 pos = star.transform.position;
        star.gameObject.SetActive(false);
        Destroy(star.gameObject);
        Play(collectSound);
        Burst(pos, 12, UITheme.Honey);
    }
    public void Finish()
    {
        if (finished) return;
        finished = true;
        RunResult.stars = stars; RunResult.totalStars = totalStars;
        RunResult.falls = falls; RunResult.seconds = elapsed; RunResult.completed = true;
        Time.timeScale = 1;
        SceneManager.LoadScene("ClearScene");
    }
    public void Restart()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainScene");
    }
    void SetPause(bool value)
    {
        paused = value;
        Time.timeScale = paused ? 0 : 1;
        if (music != null) { if (paused) music.Pause(); else music.UnPause(); }
    }
    void ApplyAudio()
    {
        if (music != null) music.mute = muted;
        if (effects != null) effects.mute = muted;
    }
    void ToggleAudio()
    {
        muted = !muted;
        PlayerPrefs.SetInt("CloudtailMute", muted ? 1 : 0);
        ApplyAudio();
    }
    void Notify(string message, float time) { toast = message; toastUntil = Time.unscaledTime + time; }

    void Burst(Vector3 pos, int count, Color tint)
    {
        if (spark == null) return;
        for (int i = 0; i < count; i++)
        {
            GameObject obj = new GameObject("Transient sparkle");
            obj.transform.position = pos;
            obj.transform.localScale = Vector3.one * Random.Range(.055f,.125f);
            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = spark; renderer.color = tint; renderer.sortingOrder = 25;
            SparkMover mover = obj.AddComponent<SparkMover>();
            mover.velocity = new Vector2(Random.Range(-2.3f,2.3f),Random.Range(.2f,2f));
            mover.life = Random.Range(.35f,.7f);
        }
    }

    void OnGUI()
    {
        if (ui == null) return;
        Matrix4x4 saved = ui.Begin();
        var left = TextAnchor.MiddleLeft;
        var center = TextAnchor.MiddleCenter;
        Color cream = UITheme.Cream, honey = UITheme.Honey, mist = UITheme.Mist;
        ui.Panel(new Rect(22,20,248,94));
        ui.Label(new Rect(42,30,208,24),"CLOUDTAIL",23,cream,true);
        ui.Label(new Rect(42,58,208,20),"THE SKYWARD TRAIL",12,mist,true);
        ui.Label(new Rect(42,80,208,20),checkpointNumber == 0 ? "Base camp" : "Camp " + checkpointNumber/4 + " saved",14,honey);
        ui.Panel(new Rect(441,20,398,76));
        ui.Image(new Rect(456,30,49,49),ui.starIcon,Color.white);
        ui.Label(new Rect(510,25,100,36),stars.ToString("00")+" / "+totalStars,23,cream,true);
        ui.Label(new Rect(510,59,100,20),"STARS",12,mist,true);
        ui.Line(new Rect(615,32,1,51),new Color(1,1,1,.16f));
        ui.Label(new Rect(631,27,98,34),RunResult.Format(elapsed),22,cream,true);
        ui.Label(new Rect(631,59,94,20),"TIME",12,mist,true);
        ui.Label(new Rect(732,27,97,34),falls.ToString("00"),22,cream,true);
        ui.Label(new Rect(732,59,97,20),"FALLS",12,mist,true);
        ui.Panel(new Rect(1012,20,246,96));
        ui.Label(new Rect(1030,29,210,22),"SUMMIT",12,mist,true);
        float progress = Mathf.Clamp01((bestY-initialSpawn.y)/(goal.position.y-initialSpawn.y));
        ui.Label(new Rect(1030,48,210,27),Mathf.RoundToInt(progress*100)+"%",24,cream,true);
        ui.Line(new Rect(1030,84,208,8),new Color(.5f,.65f,.75f,.3f));
        ui.Line(new Rect(1030,84,208*progress,8),honey);
        if (Time.unscaledTime < toastUntil && !paused)
        {
            ui.Panel(new Rect(410,108,460,43),1);
            ui.Label(new Rect(422,111,436,36),toast,16,UITheme.Ink,true,center);
        }
        ui.Panel(new Rect(22,651,1236,48));
        ui.Label(new Rect(43,654,760,42),"ARROWS / A D    Move       SPACE    Jump       R    Restart       ESC    Pause",15,cream);
        if (ui.Button(new Rect(1067,656,175,37),muted ? "M  Sound off" : "M  Sound on",false)) ToggleAudio();
        if (paused)
        {
            ui.Line(new Rect(0,0,1280,720),new Color(.06f,.12f,.23f,.7f));
            ui.Panel(new Rect(420,200,440,310),1);
            ui.Label(new Rect(430,226,420,70),"Take a breather.",34,UITheme.Ink,true,center);
            ui.Label(new Rect(430,298,420,35),"Your progress is safe.",17,UITheme.Ink,false,center);
            if (ui.Button(new Rect(485,352,310,54),"Resume trail")) SetPause(false);
            if (ui.Button(new Rect(485,420,310,54),"Restart from base",false)) Restart();
        }
        ui.End(saved);
    }
}
