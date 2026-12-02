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
        public bool shield, boost;
        public int tickets;
        public float groundOffset, activeSeconds;
        public Color nameColor;
        public SpriteRenderer sprite;
        public Transform token;
        public PlayableGraph graph;
        public AnimationPlayableOutput output;
        public AnimationClipPlayable clip;
    }
    Seat[] seats;
    readonly CirksShowUI view = new CirksShowUI();
    bool showingRecords;
    System.Collections.Generic.List<CirksLeaderboardStore.Entry> records;
    readonly System.Collections.Generic.List<Rect> labels=new System.Collections.Generic.List<Rect>();
    readonly System.Collections.Generic.List<Canvas> hidden=new System.Collections.Generic.List<Canvas>();
    int turn;
    float elapsed;
    bool busy, paused, finished;
    string message = "Click the die";
    Collider dieHitbox;
    readonly System.Collections.Generic.List<CirksLeaderboardStore.Entry> standings = new System.Collections.Generic.List<CirksLeaderboardStore.Entry>();
    Rigidbody body;
    AudioSource sounds;
    Camera cam;
    Vector3 tray = CirksIslandStage.TrayCenter + Vector3.up*1.1f;
    void Start()
    {
        body = GetComponent<Rigidbody>();
        if (!body) { enabled = false; return; }
        dieHitbox=GetComponent<BoxCollider>();
        CalibrateFaces();
        cam = Camera.main;
        cam.orthographic = false;
        cam.fieldOfView = Mathf.Clamp(51f / Mathf.Min(1f, cam.aspect / 1.35f), 51f, 85f);
        transform.localScale *= .72f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.maxAngularVelocity=12f;
        body.position = tray;
        sounds = gameObject.AddComponent<AudioSource>();
        var templates = new GameObject[7];
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            int id = System.Array.IndexOf(Heroes, root.name);
            if (id >= 0) { templates[id] = root; root.SetActive(false); }
        }
        int count = Mathf.Clamp(PlayerPrefs.GetInt(CirksPlayerCount.SaveKey,2),2,6);
        new GameObject("Cirks island scenery").AddComponent<CirksIslandStage>().Build(cam);
        float hue = Random.value;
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
            var sprite = s.sprite = token.GetComponentInChildren<SpriteRenderer>();
            s.nameColor = Color.HSVToRGB(Mathf.Repeat(hue+i*.618034f,1f),.52f,1f);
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
        return CirksIslandStage.IslandOffset(c) + new Vector3((col-2.5f)*1.65f+SlotX(i),
            1.10f, -4.1f+row*1.65f+SlotZ(i));
    }
    float SlotX(int i)
    {
        int columns=Mathf.Min(seats.Length,3);
        int rowStart=i/columns*columns;
        int occupants=Mathf.Min(columns,seats.Length-rowStart);
        return (i-rowStart-(occupants-1)*.5f)*(occupants==2?.98f:.72f);
    }
    float SlotZ(int i) => seats.Length<=3?0f:(i/3-.5f)*.90f;
    IEnumerator Land(Seat s)
    {
        int cell=s.cell;
        bool hazard=cell==7 || cell==10 || cell==14 || cell==17 || cell==21;
        if(hazard)
        {
            if(s.shield){s.shield=false;message="Shield blocked the trap!";yield return new WaitForSeconds(.85f);yield break;}
            s.penalties++;
        }
        int destination=cell;
        switch(cell)
        {
            case 2: case 12: s.shield=true;message="Shield: blocks the next trap";break;
            case 3: case 18: destination+=2;message="Springboard: +2";break;
            case 5: case 15: s.tickets+=120;message="Treasure: +120 points";break;
            case 6: case 19: s.boost=true;message="Rocket: +2 on your next roll";break;
            case 7: case 21: destination-=2;message="Ice slide: -2";break;
            case 9: destination=13;message="Portal to tile 14";break;
            case 10: case 17: s.tickets-=80;message="Toll: -80 points";break;
            case 11: destination+=3;message="Trampoline: +3";break;
            case 14: destination=11;message="Trapdoor to tile 12";break;
            default:yield break;
        }
        Pose(s,2);
        yield return new WaitForSeconds(.85f);
        if(destination!=cell)yield return Move(s,destination);
        else Pose(s,0);
    }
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
        if(CirksSceneFlow.Busy || CirksSceneFlow.VisitingSettings)return;
        if (!finished && Input.GetKeyDown(KeyCode.Escape))
        {
            if(showingRecords)showingRecords=false;
            else Pause(!paused);
        }
        if (!paused && !finished && seats!=null)
        {
            if(!busy && Input.GetMouseButtonDown(0) && dieHitbox &&
                dieHitbox.Raycast(cam.ScreenPointToRay(Input.mousePosition),out _,cam.farClipPlane))
                StartCoroutine(Roll());
            elapsed += Time.deltaTime;
            seats[turn].activeSeconds += Time.deltaTime;
        }
    }
    bool escapedTray;
    void FixedUpdate()
    {
        if(!body || paused) return;
        Vector3 relative=body.position-CirksIslandStage.TrayCenter;
        if(relative.y>=-.2f && Mathf.Abs(relative.x)<2.5f && Mathf.Abs(relative.z)<1.55f)return;
        escapedTray=true;
        body.position=tray;
        body.rotation=Quaternion.identity;
        body.linearVelocity=Vector3.zero;
        body.angularVelocity=Vector3.zero;
    }
    IEnumerator Roll()
    {
        escapedTray=false;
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
        if(escapedTray || body.position.y < 0 || !body.IsSleeping() || alignment<.94f)
        {
            body.position=tray; body.rotation=Quaternion.identity;
            body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero;
            message="Roll again"; busy=false; yield break;
        }
        int value = ReadTopFace();
        var s=seats[turn];
        message=s.name+" rolled "+value;
        int bonus=s.boost?2:0;
        s.boost=false;
        if(bonus>0)message+=" +2 rocket";
        yield return Move(s,Mathf.Min(Finish,s.cell+value+bonus));
        yield return Land(s);
        if(s.cell==Finish)
        {
            finished=true; message=s.name+" wins!";
            FinishMatch();
            Pose(s,2);
        }
        else turn=(turn+1)%seats.Length;
        busy=false;
    }
    void FinishMatch()
    {
        int seconds=Mathf.FloorToInt(elapsed);
        int[] order=new int[seats.Length];
        for(int i=0;i<order.Length;i++)order[i]=i;
        System.Array.Sort(order,(left,right)=>{
            var a=seats[left];var b=seats[right];
            int byCell=b.cell.CompareTo(a.cell);
            if(byCell!=0)return byCell;
            int byPenalty=a.penalties.CompareTo(b.penalties);
            return byPenalty!=0?byPenalty:left.CompareTo(right);
        });
        foreach(int i in order)
        {
            var player=seats[i];
            standings.Add(new CirksLeaderboardStore.Entry{
                playerName=player.name, heroId=player.hero, hasDetails=true,
                place=standings.Count+1, matchSeconds=seconds,playSeconds=Mathf.FloorToInt(player.activeSeconds),
                score=Mathf.Max(0,1000+player.cell*50+player.tickets-seconds-player.penalties*75)
            });
        }
        CirksLeaderboardStore.SubmitMatch(standings);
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
    void Pause(bool value)
    {
        paused=value;
        showingRecords=false;
        Time.timeScale=value?0f:1f;
        if(value)
        {
            foreach(var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(c.enabled && c.gameObject.scene==gameObject.scene){hidden.Add(c);c.enabled=false;}
        }
        else
        {
            foreach(var c in hidden)if(c)c.enabled=true;
            hidden.Clear();
        }
    }

    void Names()
    {
        labels.Clear();
        foreach(var player in seats)
        {
            var bounds=player.sprite.bounds;
            var point=cam.WorldToScreenPoint(new Vector3(bounds.center.x,bounds.max.y+.10f,bounds.center.z));
            if(point.z<=0)continue;
            float width=Mathf.Clamp(player.name.Length*10+18,64,200);
            Rect r=new Rect(Mathf.Clamp(point.x/CirksShowUI.Scale-width/2,0,CirksShowUI.W-width),
                (Screen.height-point.y)/CirksShowUI.Scale-24,width,24);
            for(int j=0;j<labels.Count;j++)
                if(r.Overlaps(labels[j])){r.y=labels[j].yMin-r.height;j=-1;}
            labels.Add(r);
            CirksShowUI.Text(r,player.name,17,player.nameColor,true);
        }
    }
    void OnGUI()
    {
        if(seats==null || CirksSceneFlow.VisitingSettings)return;
        CirksShowUI.Begin();
        float w=CirksShowUI.W,h=CirksShowUI.H;
        if(finished)
        {
            view.MatchResults(standings,Mathf.FloorToInt(elapsed));
            return;
        }
        if(!paused)
        {
            Rect timer=new Rect(14,14,174,42);
            GUI.Box(timer,GUIContent.none);
            CirksShowUI.Text(timer,"TIME   "+CirksShowUI.Clock(Mathf.FloorToInt(elapsed)),21,Color.white,true);
            Names();
            Rect status=new Rect(14,h-62,360,46);
            GUI.Box(status,GUIContent.none);
            CirksShowUI.Text(status,seats[turn].name+"  •  "+message,17,Color.white,true);
            if(view.Button(new Rect(w-177,h-66,160,50),"PAUSE"))
            {
                Pause(true);
            }
            return;
        }
        if(showingRecords)
        {
            if(view.Results(records,false))showingRecords=false;
            return;
        }
        var panel=view.Panel("PAUSED",410,470);
        float x=panel.x+57,y=panel.y+100;
        {
            if(view.Button(new Rect(x,y,296,62),"CONTINUE"))Pause(false);
            if(view.Button(new Rect(x,y+78,296,62),"LEADERBOARD"))
            { records=CirksLeaderboardStore.GetTopScores();showingRecords=true; }
            if(view.Button(new Rect(x,y+156,296,62),"SETTINGS"))CirksSceneFlow.Go("Settings");
            if(view.Button(new Rect(x,y+234,296,62),"MAIN MENU"))
            { CirksSceneFlow.Go("MainMenu"); }
        }
    }
    void OnDestroy()
    {
        if(paused)Time.timeScale=1;
        if(seats!=null) foreach(var s in seats) if(s!=null && s.graph.IsValid())s.graph.Destroy();
    }
}
