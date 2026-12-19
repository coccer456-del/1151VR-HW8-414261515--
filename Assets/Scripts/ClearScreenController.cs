using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(UITheme))]
public sealed class ClearScreenController : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip clearSound;
    UITheme ui;
    float start;
    void Awake()
    {
        Time.timeScale = 1;
        ui = GetComponent<UITheme>();
        start = Time.unscaledTime;
        if (audioSource != null && clearSound != null && PlayerPrefs.GetInt("CloudtailMute",0) == 0)
            audioSource.PlayOneShot(clearSound);
    }
    void Update()
    {
        // Required: click anywhere on the clear scene to return to the game scene.
        if (Time.unscaledTime-start > .34f &&
            (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            Restart();
    }
    void Restart() => SceneManager.LoadScene("MainScene");
    void OnGUI()
    {
        if (ui == null) return;
        Matrix4x4 saved = ui.Begin();
        var center = TextAnchor.MiddleCenter;
        Color ink = UITheme.Ink, cream = UITheme.Cream;
        ui.Panel(new Rect(371,65,538,589),1);
        ui.Image(new Rect(593,88,94,94),ui.starIcon,Color.white);
        ui.Label(new Rect(395,180,490,28),"SUMMIT REACHED",15,ink,true,center);
        ui.Label(new Rect(395,208,490,61),"You made it!",48,ink,true,center);
        ui.Image(new Rect(535,278,210,166),ui.catIcon,Color.white);
        ui.Label(new Rect(405,452,470,28),"The sky is yours, little explorer.",18,ink,false,center);
        ui.Line(new Rect(405,492,470,1),new Color(.12f,.21f,.32f,.18f));
        string[] names = {"STARS","TIME","FALLS"};
        string[] values = {RunResult.completed ? RunResult.stars+" / "+RunResult.totalStars : "--",
                          RunResult.completed ? RunResult.Format(RunResult.seconds) : "--",
                          RunResult.completed ? RunResult.falls.ToString() : "--"};
        for (int i=0;i<3;i++)
        {
            ui.Label(new Rect(401+i*160,505,160,32),values[i],24,ink,true,center);
            ui.Label(new Rect(401+i*160,538,160,18),names[i],12,ink,true,center);
        }
        ui.Panel(new Rect(485,574,310,52),2);
        ui.Label(new Rect(485,574,310,52),"PLAY AGAIN",19,ink,true,center);
        ui.Label(new Rect(300,666,680,28),"Click anywhere to return to the trail",16,ink,true,center);
        ui.End(saved);
    }
}
