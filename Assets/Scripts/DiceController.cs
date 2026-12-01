using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;
using UnityEngine.Animations;

public class DiceController : MonoBehaviour
{
    public float jumpForce = 5, rotationForce = 10;
    public AnimationClip[] poses;
    public AudioClip rollSound, stepSound;
    static readonly string[] Heroes = {"EvilManPlayer","AngelPlayer","Angel2Player","GolemPlayer","OrcPlayer","Warrior1Player","Warrior2Player"};
    const int Finish = 23;
    class Seat
    {
        public string name;
        public int hero, cell, penalties;
        public float groundOffset;
        public Transform token;
        public PlayableGraph graph;
        public AnimationPlayableOutput output;
        public AnimationClipPlayable clip;
    }
    Seat[] seats;
    int turn;
    float elapsed;
    bool busy, paused, settings, finished;
    string message = "Click the die";
    Rigidbody body;
    AudioSource sounds;
    Camera cam;
    Vector3 tray = new Vector3(0, 1.64f, -6.1f);
    void Start()
    {
        body = GetComponent<Rigidbody>();
        if (!body) { enabled = false; return; }
        CalibrateFaces();
        cam = Camera.main;
        cam.orthographic = false;
        cam.fieldOfView = Mathf.Clamp(46f / Mathf.Min(1f, cam.aspect / 1.35f), 46f, 85f);
        body.position = tray;
        sounds = gameObject.AddComponent<AudioSource>();
        var templates = new GameObject[7];
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            int id = System.Array.IndexOf(Heroes, root.name);
            if (id >= 0) { templates[id] = root; root.SetActive(false); }
        }
        int count = Mathf.Clamp(PlayerPrefs.GetInt(CirksPlayerCount.SaveKey,2),2,6);
        seats = new Seat[count];
        for (int i=0;i<count;i++)
        {
            var s = seats[i] = new Seat();
            s.name = PlayerPrefs.GetString("Cirks_SeatName"+i,"Player "+(i+1));
            s.hero = Mathf.Clamp(PlayerPrefs.GetInt("Cirks_SeatHero"+i,i),0,6);
            var token = Instantiate(templates[s.hero]);
            token.SetActive(true);
            s.token = token.transform;
            s.token.rotation = Quaternion.identity;
            var sprite = token.GetComponentInChildren<SpriteRenderer>();
            s.token.position = Point(0,i);
            var animator = token.GetComponentInChildren<Animator>();
            s.graph = PlayableGraph.Create(s.name);
            s.output = AnimationPlayableOutput.Create(s.graph,"Token",animator);
            Pose(s,0);
            s.graph.Play();
            s.graph.Evaluate(0f);
            if (sprite && sprite.bounds.size.y > 0.01f)
                s.token.localScale *= 1.18f / sprite.bounds.size.y;
            if (sprite)
                s.groundOffset = 0.67f - sprite.bounds.min.y;
            s.token.position += Vector3.up * s.groundOffset;
        }
    }
    Vector3 Point(int c,int i)
    {
        int row=c/6, col=row%2==0?c%6:5-c%6;
        return new Vector3((col-2.5f)*1.65f+(i<0?0:(i%3-1)*.33f),
            1.10f, -4.1f+row*1.65f+(i<0?0:.35f+i/3*.26f));
    }
    static int Effect(int c) => c==3||c==11||c==18?2:c==7||c==14||c==21?-2:0;
    void Pose(Seat s,int pose)
    {
        if(s.clip.IsValid()) s.graph.DestroyPlayable(s.clip);
        s.clip = AnimationClipPlayable.Create(s.graph,poses[s.hero*3+pose]);
        s.output.SetSourcePlayable(s.clip);
    }
    // Centers of the six numbered islands in the original Dice_d6 UV atlas.
    static readonly Vector2[] PipCenters = {
        new Vector2(.7951f,.1590f), new Vector2(.1590f,.1590f), new Vector2(.4771f,.1590f),
        new Vector2(.4771f,.4771f), new Vector2(.1590f,.4771f), new Vector2(.1590f,.7951f)
    };
    readonly Vector3[] faceNormals = new Vector3[6];
    Transform dieModel;
    void CalibrateFaces()
    {
        MeshFilter filter = transform.GetChild(0).GetComponentInChildren<MeshFilter>();
        dieModel = filter.transform;
        var mesh = filter.sharedMesh;
        var uv = mesh.uv;
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var triangles = mesh.triangles;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i+1], c = triangles[i+2];
            Vector2 center = (uv[a]+uv[b]+uv[c])/3f;
            int face = 0;
            for (int j=1; j<PipCenters.Length; j++)
                if ((center-PipCenters[j]).sqrMagnitude < (center-PipCenters[face]).sqrMagnitude) face=j;
            float area = Vector3.Cross(vertices[b]-vertices[a], vertices[c]-vertices[a]).magnitude;
            faceNormals[face] += (normals[a]+normals[b]+normals[c]).normalized * area;
        }
        for (int j=0; j<faceNormals.Length; j++) faceNormals[j].Normalize();
    }
    int ReadTopFace()
    {
        Vector3 up = dieModel.InverseTransformDirection(Vector3.up);
        int face = 0;
        for (int j=1; j<faceNormals.Length; j++)
            if (Vector3.Dot(up,faceNormals[j]) > Vector3.Dot(up,faceNormals[face])) face=j;
        return face+1;
    }
    void Sound(AudioClip clip)
    {
        if (clip) sounds.PlayOneShot(clip,PlayerPrefs.GetFloat("Cirks_SfxVolume",.7f));
    }
    void Update()
    {
        if (!finished && Input.GetKeyDown(KeyCode.Escape))
        {
            paused = !paused;
            settings = false;
            Time.timeScale = paused ? 0f : 1f;
        }
        if (!paused && !finished) elapsed += Time.deltaTime;
    }
    void OnMouseDown()
    {
        if (enabled && body && !paused && !busy && !finished) StartCoroutine(Roll());
    }
    IEnumerator Roll()
    {
        busy=true;
        message="Rolling...";
        body.position=tray;
        body.linearVelocity=Vector3.zero;
        body.angularVelocity=Vector3.zero;
        body.rotation=Random.rotationUniform;
        body.AddForce(Vector3.up*jumpForce,ForceMode.Impulse);
        body.AddTorque(Random.onUnitSphere*rotationForce,ForceMode.Impulse);
        Sound(rollSound);
        yield return new WaitForSeconds(.65f);
        float waited=0;
        while(!body.IsSleeping() && waited<7)
        {
            yield return new WaitForFixedUpdate();
            waited+=Time.fixedDeltaTime;
        }
        Vector3 up=transform.InverseTransformDirection(Vector3.up);
        float alignment=Mathf.Max(Mathf.Abs(up.x),Mathf.Abs(up.y),Mathf.Abs(up.z));
        if(body.position.y < 0 || !body.IsSleeping() || alignment<.94f)
        {
            body.position=tray; body.rotation=Quaternion.identity;
            body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero;
            message="Roll again"; busy=false; yield break;
        }
        int value = ReadTopFace();
        var s=seats[turn];
        message=s.name+" rolled "+value;
        yield return Move(s,Mathf.Min(Finish,s.cell+value));
        int effect=Effect(s.cell);
        if(effect!=0)
        {
            if(effect<0) s.penalties++;
            message=effect>0?"Bonus! +2":"Oops! -2";
            Pose(s,2); yield return new WaitForSeconds(.55f);
            yield return Move(s,s.cell+effect);
        }
        if(s.cell==Finish)
        {
            finished=true; message=s.name+" wins!";
            foreach(var player in seats)
                CirksLeaderboardStore.SubmitScore(player.name,Mathf.Max(0,1000+player.cell*50-Mathf.FloorToInt(elapsed)-player.penalties*75));
            Pose(s,2);
        }
        else turn=(turn+1)%seats.Length;
        busy=false;
    }
    IEnumerator Move(Seat s,int target)
    {
        Pose(s,1);
        while(s.cell!=target)
        {
            Vector3 from=s.token.position;
            s.cell+=target>s.cell?1:-1;
            Vector3 to=Point(s.cell,turn) + Vector3.up * s.groundOffset;
            Sound(stepSound);
            for(float t=0;t<1;t+=Time.deltaTime*4)
            {
                s.token.position=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.16f;
                yield return null;
            }
            s.token.position=to;
        }
        Pose(s,0);
    }
    void OnGUI()
    {
        if(seats==null)return;
        float scale=Mathf.Clamp(Screen.height/720f,.65f,2f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        GUI.backgroundColor = new Color(.40f,.22f,.48f,.98f);
        GUI.contentColor = new Color(1f,.96f,.82f);
        GUILayout.BeginArea(new Rect(12,h-95,340,90),GUI.skin.box);
        GUILayout.Label(seats[turn].name+"   |   "+Mathf.FloorToInt(elapsed)+" s   |   "+message);
        if(finished) { if(GUILayout.Button("Results")) SceneManager.LoadScene("Leaderboard"); }
        else if(!paused && GUILayout.Button("Pause")) {paused=true;Time.timeScale=0;}
        GUILayout.EndArea();
        if(!paused)return;
        GUILayout.BeginArea(new Rect(w/2-145,h/2-125,290,250),GUI.skin.window);
        GUILayout.Label(settings?"Settings":"Paused");
        if(settings)
        {
            var audio=GameAudioManager.Instance;
            if(audio)
            {
                GUILayout.Label("Music");
                float m=GUILayout.HorizontalSlider(audio.MusicVolume,0,1);
                if(m!=audio.MusicVolume) audio.SetMusicVolume(m);
                GUILayout.Label("Effects");
                float v=GUILayout.HorizontalSlider(audio.SfxVolume,0,1);
                if(v!=audio.SfxVolume)audio.SetSfxVolume(v);
                if(GUILayout.Button("Next song"))audio.NextTrack();
            }
            if(GUILayout.Button("Back"))settings=false;
        }
        else
        {
            if(GUILayout.Button("Continue")){paused=false;Time.timeScale=1;}
            if(GUILayout.Button("Settings"))settings=true;
            if(GUILayout.Button("Main menu")){Time.timeScale=1;SceneManager.LoadScene("MainMenu");}
        }
        GUILayout.EndArea();
    }
    void OnDestroy()
    {
        if(paused)Time.timeScale=1;
        if(seats!=null) foreach(var s in seats) if(s!=null && s.graph.IsValid())s.graph.Destroy();
    }
}
