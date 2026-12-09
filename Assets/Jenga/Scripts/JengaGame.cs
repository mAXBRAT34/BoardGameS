using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TimberTower
{
    public sealed class JengaGame : MonoBehaviour
    {
        enum ScreenMode { Menu, Setup, Playing, Paused, Results, History, Rules, Settings }
        enum Phase { Choose, Dragging, Moving, Carry, Settling, Collapse }
        [Serializable] public class Match { public string date, winner, loser, players, mode; public int moves; public float seconds; public string[] playerNames; public int[] playerScores, playerHeroes; public float[] playerTimes; }
        [Serializable] public class MatchList { public List<Match> matches = new List<Match>(); }
        sealed class Stats { public string name; public int wins,losses,matches,points; }
        sealed class Player { public string name; public int color, hero, moves, score; public float seconds; }
        const float L=.90f,W=.294f,H=.18f,Gap=.008f, Pitch=W+Gap;
        const int Layers=18; const string SaveKey="TimberTower.History.Classic.v1";
        const string LegacySaveKey="TimberTower.History.v1";
        readonly Color[] palette={new Color(.98f,.64f,.28f),new Color(.35f,.78f,.94f),new Color(.55f,.87f,.52f),new Color(.88f,.49f,.73f),new Color(.73f,.62f,.98f),new Color(.95f,.84f,.44f)};
        readonly string[] colorNames={"Amber","Ocean","Lime","Rose","Violet","Gold"};
        readonly string[] names={"Player 1","Player 2","Player 3","Player 4","Player 5","Player 6"};
        readonly int[] colors={0,1,2,3,4,5};
        readonly int[] heroes=new int[6];
        readonly List<Player> players=new List<Player>(); readonly List<JengaBlock> blocks=new List<JengaBlock>();
        ScreenMode screen=ScreenMode.Menu, previous=ScreenMode.Menu; Phase phase=Phase.Choose;
        Transform tower; Camera cam; AudioSource audioSource; Mesh blockMesh; Material[][] wood; PhysicsMaterial friction;
        PhysicsMaterial[] timberFriction;
        // A virtual hand applies a bounded spring force at the actual surface hit point.
        // No transform changes or kinematic bodies during extraction.
        Vector3 grabLocal, grabStart, grabAxis, grabSide, handTarget, desiredHand;
        Quaternion grabRotation;
        Vector2 screenAxis, screenSide;
        float axisPixels, sidePixels, gripTension;
        float handAlong, handSide, pullForce, sideForce, handSpeed, wobble, turnElapsed, resultDelay, settleProgress;
        Vector2 dragMouse;
        bool precision, manualTop=true;
        int frameCap=60;
        float focusHeight, lastImpact=-10f;
        int occupiedSlots, chosenSlot;
        JengaBlock committed;
        LineRenderer[] slotGuides;
        Material guideIdle, guideSelected;
        AudioSource scrapeAudio, impactAudio;
        AudioClip[] knocks;
        const float HandSpeed=.42f, PullSpring=44f, PullDamping=9f, MaxPull=10.5f;
        const float SideTravel=.07f, SideSpring=16f, SideDamping=4f, MaxSide=.90f;
        AudioClip click,slide,place,crash; JengaBlock selected,hovered,held;
        int count=2,current,lastSuccessful=-1,moves,topRow,topSlot; bool active,resetConfirm,finished,leaderboard;
        float elapsed,fallTimer,noticeTimer,angle=42,elevation=19,distance=5.8f,volume=.75f, mouseSensitivity=1f;
        string notice="", winner="", loser=""; MatchList history=new MatchList(); Vector2 historyScroll;
        GUIStyle heading,sub,body,small,button,field,tag; Texture2D white; Texture2D[] cursors; bool cursorUiHover; int cursorState=-1; Vector3 lastMouse; float uiScale=1,ox,oy; bool stylesReady;
        static readonly Color Ink=new Color(.30f,.19f,.15f), Muted=new Color(.38f,.26f,.20f), Gold=new Color(.57f,.30f,.12f), Panel=new Color(1f,.92f,.78f,.98f);
        float oldFixed,oldMaximum,oldContact; int oldSolver,oldVelocitySolver;
        int oldCap,oldVsync,oldAA,oldCascades; float oldShadowDistance; ShadowQuality oldShadows; ShadowResolution oldShadowResolution;
        float helperPop,celebrateUntil; int celebrateHero=-1;
        readonly Rect leftRect=new Rect(22,112,274,495), rightRect=new Rect(984,112,274,495);

        void Awake()
        {
            oldFixed=Time.fixedDeltaTime;oldMaximum=Time.maximumDeltaTime;oldContact=Physics.defaultContactOffset;
            oldSolver=Physics.defaultSolverIterations;oldVelocitySolver=Physics.defaultSolverVelocityIterations;
            oldCap=Application.targetFrameRate;oldVsync=QualitySettings.vSyncCount;oldAA=QualitySettings.antiAliasing;
            oldCascades=QualitySettings.shadowCascades;oldShadowDistance=QualitySettings.shadowDistance;oldShadows=QualitySettings.shadows;oldShadowResolution=QualitySettings.shadowResolution;
            var preview=GameObject.Find("Jenga Editor Preview");if(preview!=null)preview.SetActive(false);
            frameCap=PlayerPrefs.GetInt("TimberTower.FrameCap",60)==120?120:60;Application.targetFrameRate=frameCap; QualitySettings.vSyncCount=0; QualitySettings.shadowDistance=28; QualitySettings.shadows=ShadowQuality.All; QualitySettings.shadowResolution=ShadowResolution.High; QualitySettings.shadowCascades=4; QualitySettings.antiAliasing=4;
            Physics.defaultSolverIterations=32; Physics.defaultSolverVelocityIterations=14; Physics.defaultContactOffset=.001f;
            Time.fixedDeltaTime=.005f; Time.maximumDeltaTime=.075f; Time.timeScale=1;
            volume=PlayerPrefs.GetFloat("TimberTower.Volume",PlayerPrefs.GetFloat("Cirks_SfxVolume",.75f)); mouseSensitivity=PlayerPrefs.GetFloat("TimberTower.Sensitivity",1f); manualTop=PlayerPrefs.GetInt("TimberTower.ManualTop",1)!=0;
            history=LoadClassicHistory();
            SetupWorld(); BuildTower(false); UpdateCamera(true); CreateCursors(); lastMouse=Input.mousePosition;
        }
        void Start()
        {
            if(!BoardGamesSession.Ready){CirksSceneFlow.Go("CharacterSelect");return;}
            count=Mathf.Clamp(PlayerPrefs.GetInt(CirksPlayerCount.SaveKey,2),2,6);
            for(int i=0;i<count;i++){
                names[i]=PlayerPrefs.GetString("Cirks_SeatName"+i);
                heroes[i]=Mathf.Clamp(PlayerPrefs.GetInt("Cirks_SeatHero"+i),0,6);
            }
            if(Validation()!=""){CirksSceneFlow.Go("CharacterSelect");return;}
            StartMatch();
        }
        Material Mat(string n, Color c, Texture2D tex=null, float smooth=.25f)
        {
            Material template=Resources.Load<Material>("Jenga/StandardTemplate");
            bool urp=GraphicsSettings.currentRenderPipeline!=null;
            Shader shader=urp?Shader.Find("Universal Render Pipeline/Lit"):(template!=null?template.shader:Shader.Find("Standard"));
            if(shader==null)shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Diffuse");
            var m=!urp&&template!=null?new Material(template):new Material(shader);m.name=n;m.color=c; if(tex!=null)m.mainTexture=tex;
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);} return m;
        }
        GameObject Surface(string n,Vector3 pos,Vector3 scale,Material material,bool collider=true)
        {
            GameObject g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetPositionAndRotation(pos,Quaternion.identity);g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=material;if(!collider)g.GetComponent<Collider>().enabled=false;return g;
        }
        void SetupWorld()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.86f,.86f,.98f);RenderSettings.ambientEquatorColor=new Color(.55f,.49f,.65f);RenderSettings.ambientGroundColor=new Color(.34f,.23f,.22f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.64f,.75f,.91f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.038f;
            cam=Camera.main;if(cam==null){var g=new GameObject("Orbit Camera");g.tag="MainCamera";cam=g.AddComponent<Camera>();g.AddComponent<AudioListener>();}
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;cam.fieldOfView=42;cam.nearClipPlane=.08f;cam.farClipPlane=60;cam.allowHDR=true;cam.allowMSAA=true;
            Light MakeLight(string n,Color c,float intensity,Vector3 rotation)
            {var g=new GameObject(n);g.transform.rotation=Quaternion.Euler(rotation);var l=g.AddComponent<Light>();l.type=LightType.Directional;l.color=c;l.intensity=intensity;return l;}
            var key=MakeLight("Warm studio key",new Color(1,.90f,.77f),1.35f,new Vector3(52,-38,0));key.shadows=LightShadows.Soft;key.shadowStrength=.88f;key.shadowBias=.025f;key.shadowNormalBias=.13f;
            MakeLight("Cool fill",new Color(.68f,.83f,1),.48f,new Vector3(32,140,0));MakeLight("Rim",new Color(1,.75f,.49f),.56f,new Vector3(22,65,0));
            friction=new PhysicsMaterial("Table contact") {dynamicFriction=.40f,staticFriction=.55f,bounciness=0,frictionCombine=PhysicsMaterialCombine.Average,bounceCombine=PhysicsMaterialCombine.Minimum};
            // Some timbers are naturally looser than others. Shared materials keep allocation low.
            timberFriction=new PhysicsMaterial[3];
            for(int i=0;i<3;i++) timberFriction[i]=new PhysicsMaterial("Timber friction "+i)
            {dynamicFriction=.14f+i*.047f,staticFriction=.19f+i*.058f,bounciness=0,
             frictionCombine=PhysicsMaterialCombine.Average,bounceCombine=PhysicsMaterialCombine.Minimum};
            var dark=Mat("Walnut",new Color(.50f,.32f,.21f),Resources.Load<Texture2D>("Jenga/wood_2"),.28f);
            var metal=Mat("Graphite",new Color(.46f,.28f,.52f),null,.35f); var floor=Mat("Studio floor",new Color(.50f,.65f,.73f),null,.20f);
            Surface("Studio ground",new Vector3(0,-1.30f,0),new Vector3(40,.2f,40),floor);
            var table=Surface("Walnut playing surface",new Vector3(0,-.10f,0),new Vector3(4.6f,.2f,4.6f),dark);table.GetComponent<Collider>().sharedMaterial=friction;
            Surface("Table frame",new Vector3(0,-.27f,0),new Vector3(4.49f,.15f,4.49f),metal);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Surface("Table leg",new Vector3(x*1.94f,-.72f,z*1.94f),new Vector3(.20f,.90f,.20f),metal);
            // A flush felt centre, brass edges and distant acoustic panels give a studio-like setting.
            var felt=Mat("Deep green baize",new Color(.46f,.75f,.38f),Resources.Load<Texture2D>("Jenga/felt"),.08f);
            var brass=Mat("Brushed brass",new Color(.49f,.31f,.13f),null,.40f);
            var wall=Mat("Charcoal acoustic panels",new Color(.66f,.58f,.78f),null,.12f);
            Surface("Inset felt",new Vector3(0,-.002f,0),new Vector3(3.64f,.009f,3.64f),felt,false);
            foreach(int sign in new[]{-1,1})
            {
                Surface("Brass table trim",new Vector3(sign*1.83f,.002f,0),new Vector3(.016f,.007f,3.68f),brass,false);
                Surface("Brass table trim",new Vector3(0,.002f,sign*1.83f),new Vector3(3.68f,.007f,.016f),brass,false);
                Surface("Walnut apron trim",new Vector3(sign*2.302f,-.062f,0),new Vector3(.009f,.022f,4.6f),brass,false);
                Surface("Walnut apron trim",new Vector3(0,-.062f,sign*2.302f),new Vector3(4.6f,.022f,.009f),brass,false);
                for(int j=-4;j<=4;j++)
                {
                    Surface("Studio panel",new Vector3(j*2.45f,1.9f,sign*12f),new Vector3(2.30f,6.1f,.12f),wall,false);
                    Surface("Studio panel",new Vector3(sign*12f,1.9f,j*2.45f),new Vector3(.12f,6.1f,2.30f),wall,false);
                }
            }
            BuildJellyDecor();
            // Texture normals and mesh tangents add fine grain without dense geometry.
            blockMesh=TimberMesh.Create(new Vector3(L,H,W),.010f);
            wood=new Material[8][];
            for(int i=0;i<wood.Length;i++)
            {
                float tint=.88f+(i%4)*.038f; Color c=new Color(tint,tint,tint);
                wood[i]=new[]{Mat("Maple long grain "+i,c,Resources.Load<Texture2D>("Jenga/wood_"+(i%4)),.28f),Mat("Maple end grain "+i,c,Resources.Load<Texture2D>("Jenga/endgrain"),.20f)};
                AttachNormal(wood[i][0],"wood_"+(i%4)+"_normal",.36f);
                AttachNormal(wood[i][1],"endgrain_normal",.28f);
            }
            CreateSlotGuides();
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.spatialBlend=0;audioSource.volume=volume;
            click=Resources.Load<AudioClip>("Jenga/click");slide=Resources.Load<AudioClip>("Jenga/slide");place=Resources.Load<AudioClip>("Jenga/place");crash=Resources.Load<AudioClip>("Jenga/crash");
            knocks=new AudioClip[3]; for(int i=0;i<knocks.Length;i++)knocks[i]=Resources.Load<AudioClip>("Jenga/knock_"+i);
            var sg=new GameObject("Virtual hand / continuous wood scrape");sg.transform.SetParent(transform);
            scrapeAudio=sg.AddComponent<AudioSource>();scrapeAudio.playOnAwake=false;scrapeAudio.loop=true;scrapeAudio.spatialBlend=.30f;
            scrapeAudio.minDistance=2f;scrapeAudio.maxDistance=15f;scrapeAudio.volume=0;
            scrapeAudio.clip=Resources.Load<AudioClip>("Jenga/scrape_loop");if(scrapeAudio.clip!=null)scrapeAudio.Play();
            var ig=new GameObject("Contact audio");ig.transform.SetParent(transform);
            impactAudio=ig.AddComponent<AudioSource>();impactAudio.playOnAwake=false;impactAudio.spatialBlend=.55f;impactAudio.minDistance=2f;impactAudio.maxDistance=18f;
        }
        void BuildJellyDecor()
        {
            var cloud=Mat("Marshmallow cloud",new Color(1f,.96f,.91f),null,.18f);
            var sweets=new[]{Mat("Candy peach",new Color(.98f,.54f,.56f)),Mat("Candy lime",new Color(.66f,.88f,.37f)),Mat("Candy blue",new Color(.43f,.74f,.99f)),Mat("Candy lilac",new Color(.80f,.58f,.91f))};
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;Vector3 center=new Vector3(Mathf.Cos(a)*8,3.8f+(i%3)*.65f,Mathf.Sin(a)*8);
                for(int k=0;k<4;k++){
                    var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Soft cloud decoration";g.transform.position=center+new Vector3((k-1.5f)*.43f,Mathf.Sin(k*1.1f)*.18f,0);g.transform.localScale=new Vector3(.9f,.46f,.65f);
                    g.GetComponent<Collider>().enabled=false;g.GetComponent<Renderer>().sharedMaterial=cloud;
                }
                var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);ball.name="Candy stage light";ball.transform.position=new Vector3(Mathf.Cos(a)*2.12f,.09f,Mathf.Sin(a)*2.12f);ball.transform.localScale=Vector3.one*.13f;
                ball.GetComponent<Collider>().enabled=false;ball.GetComponent<Renderer>().sharedMaterial=sweets[i%sweets.Length];
            }
        }
        void AttachNormal(Material m,string resource,float strength)
        {
            var tex=Resources.Load<Texture2D>("Jenga/"+resource);
            if(tex!=null&&m.HasProperty("_BumpMap")){m.SetTexture("_BumpMap",tex);m.SetFloat("_BumpScale",strength);m.EnableKeyword("_NORMALMAP");}
        }
        void CreateSlotGuides()
        {
            Shader sh=Shader.Find(GraphicsSettings.currentRenderPipeline!=null?"Universal Render Pipeline/Unlit":"Unlit/Color");
            guideIdle=sh!=null?new Material(sh):Mat("Slot idle",Gold);
            guideSelected=sh!=null?new Material(sh):Mat("Slot selected",Gold);
            guideIdle.color=new Color(.32f,.74f,.60f); guideSelected.color=Gold;
            slotGuides=new LineRenderer[3];
            for(int i=0;i<3;i++)
            {
                var g=new GameObject("Top slot "+(i+1));g.transform.SetParent(transform);
                var line=g.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.positionCount=4;
                line.startWidth=line.endWidth=.014f;line.sharedMaterial=guideIdle;
                line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;slotGuides[i]=line;
            }
        }
        void HideSlotGuides(){if(slotGuides!=null)foreach(var line in slotGuides)line.enabled=false;}
        bool SlotFree(int slot){return slot>=0&&slot<3&&(occupiedSlots&(1<<slot))==0;}
        int FirstFreeSlot(){for(int i=0;i<3;i++)if(SlotFree(i))return i;return -1;}
        Vector3 SupportPosition(int slot)
        {
            Vector3 p=SlotPosition(topRow,slot);float hx=topRow%2==0?L*.5f:W*.5f,hz=topRow%2==0?W*.5f:L*.5f;
            float support=topRow*H-.015f;
            foreach(var b in blocks)
            {
                if(b==held||b.Row!=topRow-1)continue;Bounds q=b.GetComponent<Collider>().bounds;
                if(q.max.x>p.x-hx&&q.min.x<p.x+hx&&q.max.z>p.z-hz&&q.min.z<p.z+hz)support=Mathf.Max(support,q.max.y);
            }
            p.y=Mathf.Max(p.y-.01f,support+H*.5f+.007f);return p;
        }
        void UpdateSlotGuides()
        {
            if(phase!=Phase.Carry){HideSlotGuides();return;}
            Quaternion rot=RowRotation(topRow);
            for(int i=0;i<3;i++)
            {
                var line=slotGuides[i];line.enabled=SlotFree(i);if(!line.enabled)continue;
                Vector3 p=SupportPosition(i)-Vector3.up*(H*.5f-.014f);
                line.sharedMaterial=i==chosenSlot?guideSelected:guideIdle;line.startWidth=line.endWidth=i==chosenSlot?.025f:.012f;
                line.SetPosition(0,p+rot*new Vector3(-L*.5f,0,-W*.5f));line.SetPosition(1,p+rot*new Vector3(L*.5f,0,-W*.5f));
                line.SetPosition(2,p+rot*new Vector3(L*.5f,0,W*.5f));line.SetPosition(3,p+rot*new Vector3(-L*.5f,0,W*.5f));
            }
        }
        void ContactAudio(JengaBlock block,Collision c)
        {
            if(screen!=ScreenMode.Playing||!active||impactAudio==null||Time.unscaledTime-lastImpact<.075f||c.contactCount==0)return;
            float speed=c.relativeVelocity.magnitude;
            if(speed<.26f)return;lastImpact=Time.unscaledTime;
            impactAudio.transform.position=c.GetContact(0).point;impactAudio.pitch=UnityEngine.Random.Range(.87f,1.15f);
            AudioClip k=knocks[UnityEngine.Random.Range(0,knocks.Length)];
            if(k!=null)impactAudio.PlayOneShot(k,volume*Mathf.Clamp(speed*.22f,.04f,.6f));
        }
        void UpdateScrape()
        {
            if(scrapeAudio==null)return;float gain=0;
            if(screen==ScreenMode.Playing&&phase==Phase.Dragging&&held!=null&&!finished)
            {
                float speed=Mathf.Abs(Vector3.Dot(held.Body.linearVelocity,grabAxis));
                gain=Mathf.Clamp01(speed/.30f)*Mathf.Lerp(.04f,.30f,gripTension)*volume;
                scrapeAudio.transform.position=held.Body.position;scrapeAudio.pitch=Mathf.Lerp(.75f,1.15f,Mathf.Clamp01(speed/.32f));
            }
            scrapeAudio.volume=Mathf.MoveTowards(scrapeAudio.volume,gain,Time.unscaledDeltaTime*1.8f);
        }
        void Sound(AudioClip clip,float gain=1){if(audioSource!=null&&clip!=null)audioSource.PlayOneShot(clip,gain);}
        Vector3 SlotPosition(int row,int slot)
        {
            float off=(slot-1)*Pitch;return new Vector3(row%2==0?0:off,H*(row+.5f)+.001f,row%2==0?off:0);
        }
        Quaternion RowRotation(int row){return Quaternion.Euler(0,row%2==0?0:90,0);}
        void BuildTower(bool dynamic)
        {
            if(tower!=null){tower.gameObject.SetActive(false);Destroy(tower.gameObject);}blocks.Clear();selected=hovered=held=committed=null;gripTension=0;wobble=0;occupiedSlots=0;chosenSlot=0;HideSlotGuides();
            tower=new GameObject("54-block hardwood tower").transform;
            var rng=new System.Random(dynamic?Environment.TickCount:119);
            for(int row=0;row<Layers;row++)for(int slot=0;slot<3;slot++)
            {
                var g=new GameObject(string.Format("Block {0:00}-{1}",row+1,slot+1));g.transform.SetParent(tower);g.transform.SetPositionAndRotation(SlotPosition(row,slot),RowRotation(row));
                g.AddComponent<MeshFilter>().sharedMesh=blockMesh;g.AddComponent<MeshRenderer>().sharedMaterials=wood[rng.Next(wood.Length)];
                var box=g.AddComponent<BoxCollider>();box.size=new Vector3(L-.001f,H,W-.001f);box.sharedMaterial=timberFriction[rng.Next(timberFriction.Length)];box.contactOffset=.001f;
                var rb=g.AddComponent<Rigidbody>();rb.mass=.118f+(float)rng.NextDouble()*.008f;rb.linearDamping=.13f;rb.angularDamping=.35f;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.Discrete;rb.solverIterations=32;rb.solverVelocityIterations=14;rb.maxDepenetrationVelocity=.65f;rb.maxAngularVelocity=5f;rb.isKinematic=!dynamic;rb.sleepThreshold=.004f;if(dynamic)rb.collisionDetectionMode=CollisionDetectionMode.Continuous;
                var block=g.AddComponent<JengaBlock>();block.Initialize(row,slot);block.Impact=ContactAudio;blocks.Add(block);
            }
            topRow=Layers;topSlot=0; Physics.SyncTransforms(); if(dynamic)foreach(var b in blocks)b.Body.Sleep();
        }
        bool Eligible(JengaBlock b){return b!=null&&b!=held&&b.Row<topRow-1&&(committed==null||b==committed);}
        void StartMatch()
        {
            StopAllCoroutines();Time.timeScale=1;players.Clear();
            for(int i=0;i<count;i++)players.Add(new Player{name=names[i].Trim(),color=colors[i],hero=heroes[i]});
            current=0;lastSuccessful=-1;moves=0;elapsed=turnElapsed=0;fallTimer=0;resultDelay=0;finished=false;active=true;phase=Phase.Choose;winner=loser="";
            angle=42;elevation=19;distance=5.8f;focusHeight=0;BuildTower(true);screen=ScreenMode.Playing;UpdateCamera(true);PlayerPrefs.SetInt("TimberTower.ManualTop",manualTop?1:0);PlayerPrefs.Save();Notice(players[current].name+": hold a block and pull slowly.",4);
        }
        void SetSelection(JengaBlock b)
        {
            if(selected!=null)selected.Highlight(0);selected=b;if(selected!=null){selected.Highlight(2);Sound(click,.75f);}
        }
        void Notice(string text,float seconds=3){notice=text;noticeTimer=seconds;}
        void Update()
        {
            helperPop=Mathf.MoveTowards(helperPop,phase==Phase.Dragging?1:0,Time.unscaledDeltaTime*8);UpdateUiTransform();Vector3 mouseDelta=Input.mousePosition-lastMouse;lastMouse=Input.mousePosition;UpdateScrape();
            if(finished&&screen==ScreenMode.Playing)
            {
                resultDelay-=Time.unscaledDeltaTime;
                angle+=Time.unscaledDeltaTime*6f;focusHeight=Mathf.MoveTowards(focusHeight,-.35f,Time.unscaledDeltaTime*.40f);UpdateCamera();
                if(resultDelay<=0)screen=ScreenMode.Results;return;
            }
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(screen==ScreenMode.Playing){Pause();return;} if(screen==ScreenMode.Paused){Resume();return;}
                if(screen==ScreenMode.Settings||screen==ScreenMode.Rules){screen=previous;return;}
                if(screen==ScreenMode.Setup||screen==ScreenMode.History){screen=finished?ScreenMode.Results:ScreenMode.Menu;return;}
            }
            if(screen==ScreenMode.Menu||screen==ScreenMode.Setup||screen==ScreenMode.Rules||screen==ScreenMode.History||screen==ScreenMode.Results)
            {if(!active&&!finished)angle+=Time.unscaledDeltaTime*3;UpdateCamera();}
            if(screen!=ScreenMode.Playing || CirksSceneFlow.Busy)return;
            elapsed+=Time.deltaTime;turnElapsed+=Time.deltaTime;players[current].seconds+=Time.deltaTime;noticeTimer-=Time.deltaTime;
            // Freeze camera while the actual hit point is grabbed; no mouse-space jump.
            if(phase!=Phase.Dragging)
            {
                if(Input.GetMouseButton(1)){angle+=mouseDelta.x*.25f*mouseSensitivity;elevation=Mathf.Clamp(elevation-mouseDelta.y*.20f*mouseSensitivity,5,65);}
                if(Input.GetMouseButton(2))focusHeight=Mathf.Clamp(focusHeight-mouseDelta.y*.005f,-2f,2f);
                if(Input.GetKey(KeyCode.A))angle-=65*Time.deltaTime;if(Input.GetKey(KeyCode.D))angle+=65*Time.deltaTime;
                if(!MouseOnUi())
                {
                    if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))focusHeight=Mathf.Clamp(focusHeight+Input.mouseScrollDelta.y*.15f,-2f,2f);
                    else distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.35f,2.65f,9f);
                }
                if(Input.GetKeyDown(KeyCode.F)&&hovered!=null)focusHeight=Mathf.Clamp(hovered.Body.position.y-Mathf.Max(Layers*H,topRow*H)*.50f,-2f,2f);
                UpdateCamera();
            }
            MeasureWobble();CheckCollapse();if(finished)return;
            if(committed!=null&&phase==Phase.Choose&&PullDistance(committed)<.075f)committed=null;
            if(phase==Phase.Dragging)
            {
                if(!Input.GetMouseButton(0))EndGrab();else UpdateHandTarget();return;
            }
            if(phase==Phase.Carry)
            {
                UpdateSlotGuides();
                if(Input.GetKeyDown(KeyCode.Alpha1)&&SlotFree(0))chosenSlot=0;
                if(Input.GetKeyDown(KeyCode.Alpha2)&&SlotFree(1))chosenSlot=1;
                if(Input.GetKeyDown(KeyCode.Alpha3)&&SlotFree(2))chosenSlot=2;
                if(!MouseOnUi()&&!Input.GetMouseButton(1))
                {
                    float best=Screen.height*.09f;int nearest=-1;
                    for(int i=0;i<3;i++)if(SlotFree(i))
                    {
                        Vector3 sp=cam.WorldToScreenPoint(SupportPosition(i));float d=Vector2.Distance((Vector2)sp,(Vector2)Input.mousePosition);
                        if(sp.z>0&&d<best){best=d;nearest=i;}
                    }
                    if(nearest>=0&&Input.GetMouseButtonDown(0)){chosenSlot=nearest;TryPlace(chosenSlot);}
                }
                if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return))TryPlace(chosenSlot);
                return;
            }
            if(phase!=Phase.Choose)return;
            JengaBlock hit=null;RaycastHit rh=default;
            if(!MouseOnUi()&&!Input.GetMouseButton(1)&&!Input.GetMouseButton(2)&&Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition),out rh,30))hit=rh.collider.GetComponentInParent<JengaBlock>();
            if(hovered!=hit){if(hovered!=null&&hovered!=selected)hovered.Highlight(0);hovered=hit;if(Eligible(hovered)&&hovered!=selected)hovered.Highlight(1);}
            if(Input.GetMouseButtonDown(0)&&!MouseOnUi()&&!Input.GetMouseButton(1)&&!Input.GetMouseButton(2))
            {
                if(Eligible(hit))BeginGrab(hit,rh.point);
                else if(hit!=null)Notice(committed!=null?"Finish pulling this block, or push it back first.":"The highest complete layer is protected.");
                else SetSelection(null);
            }
        }
        void UpdateCamera(bool immediate=false)
        {
            if(cam==null)return;float h=Mathf.Max(Layers*H,topRow*H);Vector3 target=new Vector3(0,h*.50f+focusHeight,0);
            float r=angle*Mathf.Deg2Rad,e=elevation*Mathf.Deg2Rad;
            float d=distance+Mathf.Max(0,h-Layers*H)*.75f;
            Vector3 pos=target+new Vector3(Mathf.Sin(r)*Mathf.Cos(e),Mathf.Sin(e),Mathf.Cos(r)*Mathf.Cos(e))*d;
            Quaternion rot=Quaternion.LookRotation(target-pos,Vector3.up);
            float k=immediate?1f:1f-Mathf.Exp(-15f*Time.unscaledDeltaTime);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(cam.transform.position,pos,k),Quaternion.Slerp(cam.transform.rotation,rot,k));
        }
        float PullDistance(JengaBlock b){return Mathf.Abs(Vector3.Dot(b.Body.position-b.Home,RowRotation(b.Row)*Vector3.right));}
        void MeasureWobble()
        {
            float risk=0;
            foreach(var b in blocks)
            {
                if(b==held||b==committed)continue;Rigidbody rb=b.Body;
                float tilt=Vector3.Angle(rb.rotation*Vector3.up,Vector3.up);
                float shift=Vector3.ProjectOnPlane(rb.position-b.Home,Vector3.up).magnitude;
                float movement=rb.linearVelocity.magnitude;
                risk=Mathf.Max(risk,Mathf.Clamp01(tilt/26f+shift/.36f+movement*.42f));
            }
            wobble=Mathf.Lerp(wobble,risk,1f-Mathf.Exp(-5f*Time.deltaTime));
        }
        bool MouseOnUi()
        {
            Vector2 p=new Vector2((Input.mousePosition.x-ox)/uiScale,(Screen.height-Input.mousePosition.y-oy)/uiScale);
            return p.y<100||p.y>620||leftRect.Contains(p)||rightRect.Contains(p);
        }
        void BeginGrab(JengaBlock block,Vector3 surfacePoint)
        {
            if(phase!=Phase.Choose||!Eligible(block))return;
            Rigidbody rb=block.Body;
            // Preserve the actual point on the moving body (even if it turns).
            grabRotation=rb.rotation;
            grabLocal=Quaternion.Inverse(rb.rotation)*(surfacePoint-rb.position);
            grabStart=rb.position+rb.rotation*grabLocal;
            grabAxis=Vector3.ProjectOnPlane(rb.rotation*Vector3.right,Vector3.up).normalized;
            if(grabAxis.sqrMagnitude<.5f)return;
            grabSide=Vector3.Cross(Vector3.up,grabAxis).normalized;
            Vector2 a=(Vector2)(cam.WorldToScreenPoint(grabStart+grabAxis*.5f)-cam.WorldToScreenPoint(grabStart-grabAxis*.5f));
            Vector2 b=(Vector2)(cam.WorldToScreenPoint(grabStart+grabSide*.5f)-cam.WorldToScreenPoint(grabStart-grabSide*.5f));
            // An end-on timber has almost no screen-space direction: orbit first.
            if(a.magnitude<Screen.height*.035f){Notice("Orbit the camera for a better pulling angle.");return;}
            axisPixels=Mathf.Max(a.magnitude,Screen.height*.065f);screenAxis=a.normalized;
            screenSide=new Vector2(-screenAxis.y,screenAxis.x);
            if(Vector2.Dot(b,screenSide)<0)screenSide=-screenSide;
            sidePixels=Mathf.Max(Mathf.Abs(Vector2.Dot(b,screenSide)),Screen.height*.09f);
            dragMouse=Input.mousePosition;desiredHand=handTarget=grabStart;gripTension=0;handAlong=handSide=pullForce=sideForce=handSpeed=0;precision=false;
            held=block;phase=Phase.Dragging;helperPop=0f;
            if(hovered!=null&&hovered!=block)hovered.Highlight(0);hovered=null;
            SetSelection(block);rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.WakeUp();
            Notice("Drag along the grain. Hold Shift for precision.",3);
        }
        void UpdateHandTarget()
        {
            Vector2 mouse=Input.mousePosition,delta=mouse-dragMouse;dragMouse=mouse;
            precision=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            // Integrate pointer deltas; pressing or releasing Shift cannot teleport the target.
            float scale=precision?.32f:1f;
            handAlong=Mathf.Clamp(handAlong+Vector2.Dot(delta,screenAxis)/axisPixels*scale,-1.45f,1.45f);
            handSide=Mathf.Clamp(handSide+Vector2.Dot(delta,screenSide)/sidePixels*.20f*scale,-SideTravel,SideTravel);
            desiredHand=grabStart+grabAxis*handAlong+grabSide*handSide;
        }
        void FixedUpdate()
        {
            if(screen!=ScreenMode.Playing||finished||phase!=Phase.Dragging||held==null||CirksSceneFlow.Busy)return;
            if(!Input.GetMouseButton(0)){EndGrab();return;}
            Rigidbody rb=held.Body;
            if(IsClear(held)){BeginPlacement();return;}
            float dt=Time.fixedDeltaTime;
            handSpeed=Mathf.MoveTowards(handSpeed,precision?.13f:HandSpeed,1.8f*dt);
            handTarget=Vector3.MoveTowards(handTarget,desiredHand,handSpeed*dt);
            Vector3 point=rb.position+rb.rotation*grabLocal;
            Vector3 error=handTarget-point;
            Vector3 velocity=rb.GetPointVelocity(point);
            float limit=MaxPull*(precision?.68f:1f);
            float pull=GripForce(rb,point,grabAxis,error,velocity,PullSpring,PullDamping,limit);
            float side=GripForce(rb,point,grabSide,error,velocity,SideSpring,SideDamping,MaxSide);
            // Bounded force AND bounded rate of force change, with no position snapping.
            pullForce=Mathf.MoveTowards(pullForce,pull,42f*dt);
            sideForce=Mathf.MoveTowards(sideForce,side,9f*dt);
            rb.AddForceAtPosition(grabAxis*pullForce+grabSide*sideForce,point,ForceMode.Force);
            float overhang=PullDistance(held);
            if(overhang>.16f)committed=held;
            else if(committed==held&&overhang<.075f)committed=null;
            // The hand supports ONLY the extracted timber, never the weight of the tower.
            float support=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.25f,.48f,overhang));
            float weight=rb.mass*Mathf.Abs(Physics.gravity.y);
            float lift=Mathf.Clamp(weight+12f*(held.Home.y-rb.position.y)-2.4f*rb.linearVelocity.y,0f,weight*1.18f);
            rb.AddForce(Vector3.up*(lift*support),ForceMode.Force);
            float steady=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.46f,.76f,overhang));
            Quaternion correction=grabRotation*Quaternion.Inverse(rb.rotation);
            correction.ToAngleAxis(out float degrees,out Vector3 turnAxis);if(degrees>180f)degrees-=360f;
            if(Mathf.Abs(degrees)>.01f&&turnAxis.sqrMagnitude>.5f)
                rb.AddTorque(Vector3.ClampMagnitude(turnAxis*(degrees*Mathf.Deg2Rad*.32f)-rb.angularVelocity*.08f,.18f)*steady,ForceMode.Force);
            gripTension=Mathf.Lerp(gripTension,Mathf.Clamp01(Mathf.Abs(pullForce)/MaxPull),1f-Mathf.Exp(-12f*dt));
        }
        float GripForce(Rigidbody rb,Vector3 point,Vector3 direction,Vector3 error,Vector3 velocity,float spring,float damping,float limit)
        {
            // Backward-Euler spring/damper using the effective mass at the grip point.
            // An edge grip has less effective mass than a centre grip, so an explicit
            // damper could oscillate even at high solver rates.
            Vector3 lever=Vector3.Cross(point-rb.worldCenterOfMass,direction);
            Vector3 principal=Quaternion.Inverse(rb.rotation*rb.inertiaTensorRotation)*lever;
            Vector3 inertia=rb.inertiaTensor;
            float inverseMass=1f/rb.mass+principal.x*principal.x/Mathf.Max(inertia.x,.000001f)
                +principal.y*principal.y/Mathf.Max(inertia.y,.000001f)+principal.z*principal.z/Mathf.Max(inertia.z,.000001f);
            float dt=Time.fixedDeltaTime;
            float force=(spring*Vector3.Dot(error,direction)-(damping+spring*dt)*Vector3.Dot(velocity,direction))
                /(1f+(damping*dt+spring*dt*dt)*inverseMass);
            return Mathf.Clamp(force,-limit,limit);
        }
        bool IsClear(JengaBlock block)
        {
            Rigidbody rb=block.Body;
            if(Mathf.Abs(rb.position.y-block.Home.y)>.22f)return false;
            Vector3 rowAxis=RowRotation(block.Row)*Vector3.right;
            if(Mathf.Abs(Vector3.Dot(rb.position-block.Home,rowAxis))<L+.018f)return false;
            Bounds bounds=block.GetComponent<Collider>().bounds;bounds.Expand(.016f);
            foreach(var other in blocks)
                if(other!=block&&bounds.Intersects(other.GetComponent<Collider>().bounds))return false;
            return true;
        }
        void EndGrab()
        {
            if(phase!=Phase.Dragging)return;
            if(held!=null&&IsClear(held)){BeginPlacement();return;}
            if(held!=null)held.Body.collisionDetectionMode=CollisionDetectionMode.Continuous;
            held=null;gripTension=0;precision=false;phase=Phase.Choose;SetSelection(null);
            Notice(committed!=null?"Regrip the partly removed block, or push it back.":"Released. Grab a block to continue.",2);
        }
        void OnApplicationFocus(bool focus)
        {
            if(!focus&&screen==ScreenMode.Playing&&!finished)Pause();
        }
        void BeginPlacement()
        {
            if(phase!=Phase.Dragging||held==null)return;
            phase=Phase.Moving;gripTension=0;SetSelection(null);
            StartCoroutine(CarryExtracted(held));
        }
        IEnumerator Travel(Rigidbody rb,Vector3 end,Quaternion rotation,float duration)
        {
            Vector3 start=rb.position;Quaternion q=rb.rotation;float t=0;
            while(t<duration){yield return new WaitForFixedUpdate();if(finished)yield break;t+=Time.fixedDeltaTime;float k=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/duration));rb.MovePosition(Vector3.Lerp(start,end,k));rb.MoveRotation(Quaternion.Slerp(q,rotation,k));}
            rb.MovePosition(end);rb.MoveRotation(rotation);yield return new WaitForFixedUpdate();
        }
        IEnumerator CarryExtracted(JengaBlock block)
        {
            // Collision is disabled ONLY after a physical clearance check has succeeded.
            // A carried block cannot accidentally sweep through the tower during animation.
            Rigidbody rb=block.Body;Vector3 outside=rb.position;Quaternion initial=rb.rotation;
            rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;rb.isKinematic=true;
            block.GetComponent<Collider>().enabled=false;
            float highest=topRow*H;
            foreach(var other in blocks)if(other!=block)highest=Mathf.Max(highest,other.GetComponent<Collider>().bounds.max.y);
            float safeY=highest+H+.48f;
            focusHeight=Mathf.Clamp(topRow*H-Mathf.Max(Layers*H,topRow*H)*.50f-.65f,0,1.7f);
            Sound(slide,.55f);Notice("Timber extracted! Carrying it above the tower.",2);
            yield return Travel(rb,new Vector3(outside.x,safeY,outside.z),initial,.58f);if(finished)yield break;
            chosenSlot=FirstFreeSlot();
            if(manualTop){phase=Phase.Carry;Notice("Choose an open top slot. Press Space to place.",5);UpdateSlotGuides();}
            else TryPlace(chosenSlot);
        }
        void TryPlace(int slot)
        {
            if(held==null||(phase!=Phase.Carry&&phase!=Phase.Moving)||!SlotFree(slot)||finished)return;
            phase=Phase.Settling;HideSlotGuides();StartCoroutine(DropAtSlot(held,slot));
        }
        IEnumerator DropAtSlot(JengaBlock block,int slot)
        {
            Rigidbody rb=block.Body;Quaternion rot=RowRotation(topRow);Vector3 nominal=SlotPosition(topRow,slot);
            // Keep the carried block above every real collider while moving sideways.
            phase=Phase.Moving;float safeY=rb.position.y;
            foreach(var other in blocks)if(other!=block)safeY=Mathf.Max(safeY,other.GetComponent<Collider>().bounds.max.y+H+.32f);
            if(safeY>rb.position.y+.01f){yield return Travel(rb,new Vector3(rb.position.x,safeY,rb.position.z),rb.rotation,.30f);if(finished)yield break;}
            yield return Travel(rb,new Vector3(nominal.x,safeY,nominal.z),rot,.55f);if(finished)yield break;
            Vector3 release=SupportPosition(slot);
            // Do not spawn a dynamic block inside another collider, even on a tilted tower.
            for(int attempt=0;attempt<24;attempt++)
            {
                bool overlap=false;
                foreach(var c in Physics.OverlapBox(release,new Vector3(L*.5f-.002f,H*.5f-.002f,W*.5f-.002f),rot,~0,QueryTriggerInteraction.Ignore))
                    if(c.GetComponentInParent<JengaBlock>()!=null){overlap=true;break;}
                if(!overlap)break;release.y+=.012f;
                if(attempt==23){release.y=safeY;}
            }
            yield return Travel(rb,release,rot,.58f);if(finished)yield break;
            // Recheck because the support may have shifted during descent.
            Vector3 finalRelease=release;
            for(int attempt=0;attempt<24;attempt++)
            {
                bool overlap=false;
                foreach(var c in Physics.OverlapBox(finalRelease,new Vector3(L*.5f-.001f,H*.5f-.001f,W*.5f-.001f),rot,~0,QueryTriggerInteraction.Ignore))
                    if(c.GetComponentInParent<JengaBlock>()!=null){overlap=true;break;}
                if(!overlap)break;finalRelease.y+=.012f;
                if(attempt==23)finalRelease.y=safeY;
            }
            rb.position=finalRelease;rb.rotation=rot;Physics.SyncTransforms();
            block.Row=topRow;block.Slot=slot;block.Home=nominal;occupiedSlots|=1<<slot;topSlot++;
            if(topSlot==3){topSlot=0;topRow++;occupiedSlots=0;}
            block.GetComponent<Collider>().enabled=true;rb.isKinematic=false;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.WakeUp();held=committed=null;
            Sound(place,.62f);phase=Phase.Settling;settleProgress=0;Notice("Checking the tower before handing over the turn...",4);
            float t=0,calm=0;
            while(t<6f)
            {
                yield return new WaitForFixedUpdate();if(finished)yield break;t+=Time.fixedDeltaTime;float speed=0;
                foreach(var b in blocks)if(!b.Body.IsSleeping())speed=Mathf.Max(speed,b.Body.linearVelocity.magnitude+b.Body.angularVelocity.magnitude*.06f);
                calm=speed<.075f?calm+Time.fixedDeltaTime:0;
                settleProgress=Mathf.Clamp01(calm/.40f);
                if(t>.85f&&calm>.40f)break;
            }
            Player p=players[current];celebrateHero=p.hero;celebrateUntil=Time.unscaledTime+1.1f;p.moves++;p.score+=10;moves++;lastSuccessful=current;
            current=(current+1)%players.Count;
            phase=Phase.Choose;focusHeight=0;turnElapsed=0;Notice("+10 points / "+players[current].name+": your turn!",4);
        }
        void CheckCollapse()
        {
            int bad=0;bool fallen=false;
            foreach(var b in blocks){if(b==held&&(phase==Phase.Moving||phase==Phase.Carry))continue;Vector3 p=b.Body.position;float y=b.Home.y;float tilt=Vector3.Angle(b.transform.up,Vector3.up);
                if(b==held&&phase==Phase.Dragging){if(p.y<y-.25f||p.y<-.12f)fallen=true;continue;}
                if(p.y<y-.25f||Mathf.Abs(p.x)>1.12f||Mathf.Abs(p.z)>1.12f||tilt>45)bad++;
                if(p.y<y-.32f||p.y<-.12f||Mathf.Abs(p.x)>1.45f||Mathf.Abs(p.z)>1.45f)fallen=true;
            }
            if(fallen||bad>=3)fallTimer+=Time.deltaTime;else fallTimer=Mathf.Max(0,fallTimer-Time.deltaTime*2);
            if(fallTimer>.22f)Finish();
        }
        void Finish()
        {
            if(finished)return;finished=true;active=false;StopAllCoroutines();
            if(held!=null){held.GetComponent<Collider>().enabled=true;held.Body.isKinematic=false;held.Body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;held.Body.WakeUp();held=null;}HideSlotGuides();committed=null;
            SetSelection(null);loser=players[current].name;int win=lastSuccessful;
            if(win==current||win<0)win=Enumerable.Range(0,players.Count).Where(i=>i!=current).OrderByDescending(i=>players[i].score).First();
            winner=players[win].name;Sound(crash);phase=Phase.Collapse;resultDelay=2.3f;
            history.matches.Insert(0,new Match{date=DateTime.Now.ToString("yyyy-MM-dd HH:mm"),winner=winner,loser=loser,players=string.Join(", ",players.Select(p=>p.name).ToArray()),mode="Classic",moves=moves,seconds=elapsed,playerNames=players.Select(p=>p.name).ToArray(),playerScores=players.Select(p=>p.score).ToArray(),playerHeroes=players.Select(p=>p.hero).ToArray(),playerTimes=players.Select(p=>p.seconds).ToArray()});
            if(history.matches.Count>200)history.matches.RemoveRange(200,history.matches.Count-200);SaveHistory();
        }
        public static MatchList LoadClassicHistory()
        {
            bool migrate = !PlayerPrefs.HasKey(SaveKey);
            MatchList data;
            try { data=JsonUtility.FromJson<MatchList>(PlayerPrefs.GetString(migrate?LegacySaveKey:SaveKey,"{}"))??new MatchList(); }
            catch { data=new MatchList(); }
            if(data.matches==null)data.matches=new List<Match>();
            data.matches.RemoveAll(m=>m==null || !string.Equals(m.mode,"Classic",StringComparison.OrdinalIgnoreCase));
            if(migrate){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(data));PlayerPrefs.Save();}
            return data;
        }
        public static void ResetClassicHistory()
        {
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(new MatchList()));
            PlayerPrefs.Save();
        }
        void SaveHistory(){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(history));PlayerPrefs.Save();}
        void Pause(){if(screen!=ScreenMode.Playing||finished)return;if(phase==Phase.Dragging)EndGrab();screen=ScreenMode.Paused;Time.timeScale=0;}
        void Resume(){screen=ScreenMode.Playing;Time.timeScale=1;}
        void Menu(){StopAllCoroutines();Time.timeScale=1;active=false;CirksSceneFlow.Go("MainMenu");}
        void Open(ScreenMode next){previous=screen;screen=next;}
        string TimeText(float t){int s=Mathf.Max(0,Mathf.FloorToInt(t));return string.Format("{0:00}:{1:00}",s/60,s%60);}
        string Validation()
        {
            var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var usedColors=new HashSet<int>();
            for(int i=0;i<count;i++){string n=names[i].Trim();if(n.Length<3)return "Names must have at least 3 characters.";if(!used.Add(n))return "Player names must be unique.";if(!usedColors.Add(colors[i]))return "Choose a different color for each player.";}return "";
        }
        void UpdateUiTransform(){uiScale=Mathf.Max(.01f,Mathf.Min(Screen.width/1280f,Screen.height/720f));ox=(Screen.width-1280*uiScale)*.5f;oy=(Screen.height-720*uiScale)*.5f;}
        void InitStyles()
        {
            if(stylesReady)return;stylesReady=true;white=new Texture2D(1,1);white.SetPixel(0,0,Color.white);white.Apply();
            GUIStyle LabelStyle(int size,Color c,FontStyle f=FontStyle.Normal){return new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=f,normal={textColor=c},alignment=TextAnchor.MiddleLeft,wordWrap=false};}
            heading=LabelStyle(44,Ink,FontStyle.Bold);sub=LabelStyle(22,Ink,FontStyle.Bold);body=LabelStyle(17,Ink);small=LabelStyle(14,Muted);tag=LabelStyle(13,Gold,FontStyle.Bold);
            button=new GUIStyle(GUI.skin.button){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={background=null,textColor=Ink},hover={background=null,textColor=Color.white},active={background=null,textColor=Color.white},focused={background=null,textColor=Ink},border=new RectOffset(0,0,0,0)};
            field=new GUIStyle(GUI.skin.textField){fontSize=18,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(12,12,4,4),normal={textColor=Ink},focused={textColor=Color.white}};
        }
        void Fill(Rect r,Color color){Color before=GUI.color;GUI.color=color;GUI.DrawTexture(r,white);GUI.color=before;}
        void Label(float x,float y,float w,float h,string s,GUIStyle st=null){GUI.Label(new Rect(x,y,w,h),s,st??body);}
        void Box(Rect r){
            Fill(new Rect(r.x+4,r.y+6,r.width,r.height),new Color(.20f,.13f,.26f,.20f));
            var paper=BoardGamesSession.Texture("Paper");if(paper)GUI.DrawTexture(r,paper,ScaleMode.StretchToFill,true);else Fill(r,Panel);
        }
        void Meter(Rect r,float value,Color low,Color high)
        {
            Fill(r,new Color(.12f,.17f,.18f));Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value),r.height),Color.Lerp(low,high,value));
            for(int i=1;i<10;i++)Fill(new Rect(r.x+r.width*i/10f,r.y,1,r.height),new Color(.03f,.06f,.07f,.5f));
        }
        void DrawLine(Vector2 a,Vector2 b,Color color,float width)
        {
            Vector2 d=b-a;if(d.sqrMagnitude<.5f)return;Matrix4x4 old=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y-width*.5f,d.magnitude,width),color);GUI.matrix=old;
        }
        bool Btn(Rect r,string s,bool primary=false,bool enabled=true)
        {
            enabled=enabled&&!CirksSceneFlow.Busy;bool hover=r.Contains(Event.current.mousePosition)&&enabled;Color c=primary?new Color(.60f,.36f,.15f):new Color(.13f,.19f,.23f);
            if(hover)cursorUiHover=true;if(hover)c=primary?new Color(.78f,.48f,.19f):new Color(.22f,.33f,.38f);if(!enabled)c=new Color(.095f,.125f,.14f);
            var leaf=BoardGamesSession.Texture("LeafButton");
            if(leaf){Color before=GUI.color;GUI.color=!enabled?new Color(.6f,.6f,.6f,.7f):hover?new Color(1f,1f,.80f):Color.white;GUI.DrawTexture(r,leaf,ScaleMode.StretchToFill,true);GUI.color=before;}
            else Fill(r,c);
            button.normal.textColor=button.hover.textColor=button.active.textColor=button.focused.textColor=Color.white;
            bool was=GUI.enabled;GUI.enabled=was&&enabled;bool pressed=GUI.Button(r,s,button);GUI.enabled=was;
            if(pressed)Sound(click,.5f);return pressed;
        }
        void Backdrop(float opacity=.55f){Fill(new Rect(-ox/uiScale,-oy/uiScale,Screen.width/uiScale,Screen.height/uiScale),new Color(.025f,.045f,.06f,opacity));}
        void Brand(float x,float y){Label(x,y,390,25,"B O A R D G A M E S   /   J E L L Y   T O W E R",tag);}
        void Modal(Rect r,string title,string subtitle){Backdrop();Box(r);Brand(r.x+30,r.y+18);Label(r.x+30,r.y+43,r.width-60,55,title,heading);Label(r.x+30,r.y+101,r.width-60,25,subtitle,small);Fill(new Rect(r.x+30,r.y+137,r.width-60,1),new Color(.29f,.36f,.37f));}
        void OnGUI()
        {
            InitStyles();UpdateUiTransform();cursorUiHover=false;Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(ox,oy,0),Quaternion.identity,new Vector3(uiScale,uiScale,1));
            switch(screen){case ScreenMode.Menu:DrawMenu();break;case ScreenMode.Setup:DrawSetup();break;case ScreenMode.Playing:DrawPlay();break;case ScreenMode.Paused:GUI.enabled=false;DrawPlay();GUI.enabled=true;DrawPause();break;case ScreenMode.Results:DrawResults();break;case ScreenMode.History:DrawHistory();break;case ScreenMode.Rules:DrawRules();break;case ScreenMode.Settings:DrawSettings();break;}
            GUI.matrix=old;
        }
        void DrawMenu()
        {
            Box(new Rect(44,72,448,574));Brand(78,98);Label(78,131,410,62,"JENGA",heading);Label(78,201,380,30,"THE HARDWOOD CHALLENGE",sub);
            Label(78,241,390,25,"Precision grip. Real weight. One last block.",small);Label(78,267,380,25,"Local multiplayer  /  2–6 players",small);
            if(Btn(new Rect(78,322,380,58),"CHOOSE YOUR HERO",true))CirksSceneFlow.Go("CharacterSelect");
            if(Btn(new Rect(78,391,380,49),"RESULTS / LEADERBOARD")){resetConfirm=false;leaderboard=false;screen=ScreenMode.History;}
            if(Btn(new Rect(78,451,184,47),"HOW TO PLAY"))Open(ScreenMode.Rules);
            if(Btn(new Rect(274,451,184,47),"SETTINGS"))Open(ScreenMode.Settings);
            if(Btn(new Rect(78,510,380,43),"QUIT")){
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
            Label(78,588,385,30,"54 hardwood blocks  /  Precision physics",small);
            Box(new Rect(895,574,335,71));Label(915,583,300,30,"Classic Jenga",sub);Label(915,613,300,20,"Manual placement. Real consequences.",small);
        }
        void DrawSetup()
        {
            Modal(new Rect(277,42,726,636),"Choose players","Take turns on one computer. Choose a unique name and color.");
            Label(310,190,115,35,"PLAYERS",tag);
            for(int i=2;i<=4;i++)if(Btn(new Rect(425+(i-2)*76,190,66,34),i.ToString(),count==i))count=i;
            Label(310,237,450,27,"PLAYER NAME",tag);Label(680,237,270,27,"PLAYER COLOR",tag);
            for(int i=0;i<count;i++)
            {
                float y=274+i*57;Fill(new Rect(310,y+4,10,39),palette[colors[i]]);Label(331,y,32,47,(i+1).ToString("00"),small);
                names[i]=GUI.TextField(new Rect(368,y+5,292,38),names[i],20,field);
                if(Btn(new Rect(678,y+5,37,38),"<"))colors[i]=(colors[i]+palette.Length-1)%palette.Length;
                Fill(new Rect(723,y+9,27,30),palette[colors[i]]);Label(762,y,112,47,colorNames[colors[i]],body);
                if(Btn(new Rect(883,y+5,43,38),">"))colors[i]=(colors[i]+1)%palette.Length;
            }
            Label(310,512,440,35,"CLASSIC JENGA",tag);
            if(Btn(new Rect(764,512,203,36),manualTop?"MANUAL TOP":"AUTO TOP",manualTop))manualTop=!manualTop;
            Label(310,553,650,24,"Traditional rules, one block per turn.",small);
            string validation=Validation();if(validation!="")Label(310,579,650,24,validation,small);
            if(Btn(new Rect(310,615,150,42),"BACK"))screen=ScreenMode.Menu;if(Btn(new Rect(727,615,240,42),"START MATCH",true,validation==""))StartMatch();
        }
        void DrawPlay()
        {
            if(phase==Phase.Collapse)
            {
                Box(new Rect(373,30,534,102));Label(395,39,490,30,"TOWER COLLAPSED",tag);
                Label(395,70,490,49,loser+" lost the tower",sub);return;
            }
            Box(new Rect(22,18,1236,77));Brand(42,27);Label(42,50,300,35,"JENGA",sub);
            if(players.Count==0)return;Player p=players[current];BoardGamesSession.DrawHero(new Rect(361,25,66,62),p.hero,true);Label(437,34,325,35,p.name+"  /  YOUR TURN",sub);
            Label(437,66,300,20,"TURN  "+TimeText(turnElapsed),small);
            Label(805,35,155,44,TimeText(elapsed)+"   TIME",sub);if(Btn(new Rect(1093,35,145,43),"PAUSE  II"))Pause();
            Box(leftRect);Label(42,128,235,35,"PLAYERS",sub);Label(42,164,235,24,"SCORE  /  SUCCESSFUL MOVES",tag);
            for(int i=0;i<players.Count;i++)
            {
                var q=players[i];float h=players.Count>4?52:72;float y=195+i*h;
                Fill(new Rect(40,y,238,h-5),i==current?new Color(.74f,.91f,.51f,.83f):new Color(1f,.83f,.62f,.65f));
                BoardGamesSession.DrawHero(new Rect(44,y+2,46,h-9),q.hero,i==current);
                Label(94,y,182,23,q.name,body);Label(94,y+23,181,24,q.score+" P / "+q.moves+" / "+TimeText(q.seconds),small);
            }
            Label(42,530,235,30,"Completed moves: "+moves,body);Label(42,562,235,25,"Tower: "+(topRow+(topSlot>0?1:0))+" layers",small);
            Box(rightRect);Label(1004,128,235,35,phase==Phase.Carry?"PLACE TIMBER":"YOUR MOVE",sub);
            if(phase==Phase.Choose)
            {
                Label(1004,174,230,25,committed!=null?"Finish the selected block.":"Hold LMB on a block.",body);
                Label(1004,203,230,24,"Pull along its length.",small);
            }
            else if(phase==Phase.Dragging&&held!=null)
            {
                Label(1004,174,230,25,"GRIPPING / "+(held.Row+1)+" : "+(held.Slot+1),body);
                Label(1004,203,230,24,"WOODEN BLOCK",tag);
            }
            else if(phase==Phase.Carry)
            {
                Label(1004,174,230,25,"Choose an open slot.",body);
                for(int i=0;i<3;i++)if(Btn(new Rect(1004+i*80,206,74,38),(i+1).ToString(),i==chosenSlot,SlotFree(i)))chosenSlot=i;
                if(Btn(new Rect(1004,254,234,41),"PLACE / SPACE",true,SlotFree(chosenSlot)))TryPlace(chosenSlot);
            }
            else Label(1004,174,230,50,phase==Phase.Moving?"Carrying the timber...":"Checking stability...",body);
            if(phase!=Phase.Carry)
            {
                Label(1004,245,230,25,phase==Phase.Settling?"SETTLING":"GRIP FORCE  "+(precision?" / FINE":""),tag);
                Meter(new Rect(1004,276,234,12),phase==Phase.Settling?settleProgress:gripTension,new Color(.35f,.77f,.54f),phase==Phase.Settling?new Color(.35f,.77f,.54f):new Color(.93f,.35f,.24f));
                Label(1004,298,230,25,phase==Phase.Dragging?(gripTension>.8f?"High force - be careful.":"Hold Shift for fine control."):"Release LMB to let go.",small);
            }
            Label(1004,331,234,22,"TOWER MOVEMENT",tag);
            Meter(new Rect(1004,357,234,10),wobble,new Color(.35f,.77f,.54f),new Color(.93f,.35f,.24f));
            Label(1004,371,234,23,wobble>.65f?"Large movement / tilt":wobble>.25f?"Tower shifting":"Low measured movement",small);
            Label(1004,407,230,25,"CAMERA",tag);
            Label(1004,433,230,23,"RMB / A,D: orbit   Wheel: zoom",small);Label(1004,457,230,23,"MMB / Ctrl+wheel: pan",small);Label(1004,481,230,23,"F: focus hovered timber",small);
            if(Btn(new Rect(1004,516,234,38),"RESET VIEW",false,phase!=Phase.Dragging)){angle=42;elevation=19;distance=5.8f;focusHeight=0;UpdateCamera(true);}
            Label(1004,565,230,25,manualTop?"Manual top placement":"Automatic top placement",small);
            if(phase==Phase.Dragging&&held!=null)
            {
                Vector3 world=held.Body.position+held.Body.rotation*grabLocal;
                Vector3 projected=cam.WorldToScreenPoint(world), target=cam.WorldToScreenPoint(handTarget);
                if(projected.z>0&&target.z>0)
                {
                    Vector2 a=new Vector2((projected.x-ox)/uiScale,(Screen.height-projected.y-oy)/uiScale),b=new Vector2((target.x-ox)/uiScale,(Screen.height-target.y-oy)/uiScale);
                    DrawPullingHero(a,b);DrawLine(a,b,new Color(.96f,.71f,.38f,.76f),1.7f);Fill(new Rect(b.x-2,b.y-7,4,14),Gold);Fill(new Rect(b.x-7,b.y-2,14,4),Gold);
                    Fill(new Rect(a.x-5,a.y-5,10,10),new Color(.07f,.09f,.10f,.95f));Fill(new Rect(a.x-3,a.y-3,6,6),Gold);
                }
            }
            if(phase==Phase.Choose && celebrateHero>=0 && Time.unscaledTime<celebrateUntil)
            {
                float t=1-(celebrateUntil-Time.unscaledTime)/1.1f;
                BoardGamesSession.DrawHero(new Rect(864,490-Mathf.Sin(t*Mathf.PI)*48,90,90),celebrateHero,true);
                Label(845,470-Mathf.Sin(t*Mathf.PI)*48,120,23,"NICE!",sub);
            }
            Box(new Rect(313,625,654,72));Label(333,632,615,27,noticeTimer>0?notice:phase==Phase.Choose?"Hold LMB and drag a timber gently.":phase==Phase.Carry?"Select a slot, then confirm placement.":phase==Phase.Dragging?"Move slowly. Release to stop pulling.":"Keep an eye on the tower.",body);
            Label(333,665,615,22,"CLASSIC RULES   /   ESC: pause",small);
        }
        void DrawPullingHero(Vector2 grip,Vector2 target)
        {
            if(players.Count==0)return;
            float dir=target.x-grip.x;
            if(Mathf.Abs(dir)<3)dir=screenAxis.x;
            float sign=dir>=0?1:-1;
            float stretch=Mathf.Clamp(Vector2.Distance(grip,target)*.36f,0,35);
            float pop=Mathf.SmoothStep(0,1,helperPop);
            float size=86*pop;
            Vector2 center=new Vector2(Mathf.Clamp(grip.x+sign*(48+stretch),320,960),Mathf.Clamp(grip.y-34,105,600));
            Vector2 shoulder=center+new Vector2(-sign*size*.29f,size*.13f);
            // Visual hands attach to the same contact point used by AddForceAtPosition.
            // No colliders, impulses, or extra gameplay force are introduced.
            DrawLine(shoulder,grip,new Color(.30f,.19f,.15f,.90f),10*pop);
            DrawLine(shoulder,grip,new Color(1f,.87f,.62f),6*pop);
            Matrix4x4 old=GUI.matrix;
            GUIUtility.RotateAroundPivot(sign*(8+18*gripTension),center);
            BoardGamesSession.DrawHero(new Rect(center.x-size*.5f,center.y-size*.5f,size,size*(1-.12f*gripTension)),players[current].hero,true);
            GUI.matrix=old;
            Fill(new Rect(grip.x-4,grip.y-4,8,8),new Color(1f,.89f,.68f));
            if(gripTension>.70f) Label(center.x-45,center.y-size*.6f-21,100,21,"HEAVE!",small);
        }
        void DrawPause()
        {
            Modal(new Rect(414,149,452,422),"Paused","The match timer and physics are frozen.");
            if(Btn(new Rect(444,309,392,49),"RESUME",true))Resume();
            if(Btn(new Rect(444,369,190,46),"SETTINGS"))Open(ScreenMode.Settings);
            if(Btn(new Rect(646,369,190,46),"RESTART"))StartMatch();
            if(Btn(new Rect(444,427,392,46),"MAIN MENU / END MATCH"))Menu();
            Label(444,497,390,30,"Unfinished matches are not saved.",small);
        }
        void DrawResults()
        {
            Modal(new Rect(317,79,646,562),"Tower down!","The tower collapsed. Final match results are saved.");
            Label(347,233,570,30,"WINNER",tag);Label(347,262,470,52,winner,heading);BoardGamesSession.DrawHero(new Rect(820,233,100,100),players.Find(q=>q.name==winner)?.hero??0,true);Label(347,325,570,35,"Collapsed the tower: "+loser,sub);
            Label(347,369,570,30,"Successful moves: "+moves+"     /     Match time: "+TimeText(elapsed),body);
            for(int i=0;i<players.Count;i++){float y=400+i*24;BoardGamesSession.DrawHero(new Rect(347,y,24,24),players[i].hero);Label(380,y,530,24,players[i].name+"  /  "+players[i].score+" points  /  "+TimeText(players[i].seconds),small);}
            if(Btn(new Rect(347,555,175,46),"MENU"))Menu();if(Btn(new Rect(535,555,175,46),"LEADERBOARD")){BoardGamesSession.OpenJengaResults=true;CirksSceneFlow.Go("Leaderboard");}if(Btn(new Rect(723,555,210,46),"PLAY AGAIN",true))StartMatch();
        }
        List<Stats> GetStats()
        {
            var stats=new Dictionary<string,Stats>(StringComparer.OrdinalIgnoreCase);
            foreach(var m in history.matches)
            {
                string[] n=m.playerNames??new[]{m.winner,m.loser};
                for(int i=0;i<n.Length;i++)
                {
                    string name=n[i];if(string.IsNullOrEmpty(name))continue;
                    if(!stats.TryGetValue(name,out Stats q)){q=new Stats{name=name};stats.Add(name,q);}
                    q.matches++;if(string.Equals(name,m.winner,StringComparison.OrdinalIgnoreCase))q.wins++;if(string.Equals(name,m.loser,StringComparison.OrdinalIgnoreCase))q.losses++;
                    if(m.playerScores!=null&&i<m.playerScores.Length)q.points+=m.playerScores[i];
                }
            }
            return stats.Values.OrderByDescending(q=>q.wins).ThenByDescending(q=>q.points).ThenBy(q=>q.losses).ThenBy(q=>q.name).ToList();
        }
        void DrawHistory()
        {
            Modal(new Rect(170,38,940,644),leaderboard?"Leaderboard":"Match history","Local records are stored automatically after every completed match.");
            if(Btn(new Rect(200,190,195,34),"MATCH HISTORY",!leaderboard)){leaderboard=false;historyScroll=Vector2.zero;}
            if(Btn(new Rect(405,190,195,34),"LEADERBOARD",leaderboard)){leaderboard=true;historyScroll=Vector2.zero;}
            int y=233;var stats=leaderboard?GetStats():null;
            if(leaderboard){Label(200,y,70,25,"RANK",tag);Label(280,y,250,25,"PLAYER",tag);Label(550,y,110,25,"WINS",tag);Label(675,y,110,25,"LOSSES",tag);Label(800,y,110,25,"GAMES",tag);Label(930,y,140,25,"POINTS",tag);}
            else {Label(200,y,230,25,"DATE",tag);Label(432,y,216,25,"WINNER",tag);Label(655,y,215,25,"LOSER",tag);Label(882,y,195,25,"MOVES / TIME",tag);}
            if(history.matches.Count==0)Label(200,294,835,35,"No completed matches yet. Start a game to create your first record.",body);
            int rows=leaderboard?stats.Count:history.matches.Count;
            historyScroll=GUI.BeginScrollView(new Rect(200,270,880,306),historyScroll,new Rect(0,0,858,Mathf.Max(300,rows*55)));
            for(int i=0;i<rows;i++)
            {
                float r=i*55;Fill(new Rect(0,r,850,51),i%2==0?new Color(.10f,.15f,.18f):new Color(.08f,.12f,.15f));
                if(leaderboard){var q=stats[i];Label(10,r,65,51,(i+1).ToString("00"),sub);Label(80,r,260,51,q.name,body);Label(350,r,115,51,q.wins.ToString(),body);Label(475,r,115,51,q.losses.ToString(),body);Label(600,r,115,51,q.matches.ToString(),body);Label(730,r,115,51,q.points.ToString(),body);}
                else {var m=history.matches[i];Label(10,r,223,27,m.date,body);Label(232,r+3,215,42,m.winner,body);Label(455,r+3,215,42,m.loser,body);Label(682,r+3,160,42,m.moves+" / "+TimeText(m.seconds),body);}
            }
            GUI.EndScrollView();
            if(Btn(new Rect(200,605,155,43),"BACK")){if(finished)screen=ScreenMode.Results;else screen=ScreenMode.Menu;resetConfirm=false;}
            if(resetConfirm){Label(390,605,290,43,"Delete all saved matches?",body);if(Btn(new Rect(688,605,180,43),"CANCEL"))resetConfirm=false;if(Btn(new Rect(878,605,200,43),"DELETE ALL",true)){history.matches.Clear();SaveHistory();resetConfirm=false;}}
            else if(Btn(new Rect(846,605,232,43),"RESET RESULTS",false,history.matches.Count>0))resetConfirm=true;
        }
        void DrawRules()
        {
            Modal(new Rect(315,65,650,590),"How to play","A local multiplayer game for two to six players.");
            string[] rules={"01   Grab a timber below the highest complete layer.","02   Drag along its length. Shift slows the virtual hand.","03   Release to regrip; finish a partly removed timber first.","04   Manual top: select slot 1/2/3, then Space to place.","05   A settled move earns 10 points. The next player takes over.","06   If the tower falls, the current player loses.","07   RMB: orbit / Wheel: zoom / MMB: pan / F: focus."};
            for(int i=0;i<rules.Length;i++)Label(345,220+i*39,590,34,rules[i],body);
            if(Btn(new Rect(345,578,590,44),"BACK",true))screen=previous;
        }
        void DrawSettings()
        {
            Modal(new Rect(377,130,526,455),"Settings","Preferences are saved locally.");
            Label(407,290,390,28,"SOUND VOLUME  /  "+Mathf.RoundToInt(volume*100)+"%",body);
            volume=GUI.HorizontalSlider(new Rect(407,331,466,22),volume,0,1);audioSource.volume=volume;
            Label(407,365,390,28,"ORBIT SENSITIVITY  /  "+mouseSensitivity.ToString("0.0"),body);
            mouseSensitivity=GUI.HorizontalSlider(new Rect(407,398,466,22),mouseSensitivity,.5f,2f);
            Label(407,435,210,35,"FRAME RATE LIMIT",tag);if(Btn(new Rect(630,435,112,35),"60 FPS",frameCap==60)){frameCap=60;Application.targetFrameRate=60;}if(Btn(new Rect(756,435,117,35),"120 FPS",frameCap==120)){frameCap=120;Application.targetFrameRate=120;}
            if(Btn(new Rect(407,490,466,46),"SAVE & BACK",true)){PlayerPrefs.SetInt("TimberTower.FrameCap",frameCap);PlayerPrefs.SetFloat("TimberTower.Volume",volume);PlayerPrefs.SetFloat("TimberTower.Sensitivity",mouseSensitivity);PlayerPrefs.Save();screen=previous;}
        }
        void CreateCursors()
        {
            var shared=BoardGamesSession.Cursors;
            if(shared!=null && shared.Length==3 && shared[0] && shared[1] && shared[2]){cursors=shared;return;}
            cursors=new Texture2D[3];
            for(int i=0;i<3;i++)
            {
                var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);var px=new Color32[1024];
                // Crisp arrow silhouette with an outline and distinct hover/press colors.
                Color32 fill=i==0?new Color32(239,240,233,255):i==1?new Color32(255,199,102,255):new Color32(220,137,57,255);
                for(int y=0;y<27;y++)for(int x=0;x<23;x++)
                {
                    bool inside=(y<19&&x<=y*.72f+1&&x>=1)||(y>=13&&y<24&&x>=6+(y-13)*.38f&&x<=10+(y-13)*.38f);
                    if(inside)px[(31-y)*32+x]=(x<=2||y<2||Mathf.Abs(x-y*.72f)<1.4f||y>=22)?new Color32(24,30,31,255):fill;
                }
                tex.SetPixels32(px);tex.Apply();cursors[i]=tex;
            }
        }
        void LateUpdate()
        {
            if(cursors==null)return;bool hover=cursorUiHover||(screen==ScreenMode.Playing&&phase==Phase.Choose&&Eligible(hovered)&&!MouseOnUi());
            int state=screen==ScreenMode.Playing&&phase==Phase.Dragging?2:hover?(Input.GetMouseButton(0)?2:1):0;if(state==cursorState)return;cursorState=state;Cursor.SetCursor(cursors[state],Vector2.zero,CursorMode.ForceSoftware);
        }
        void OnDestroy(){
            Time.timeScale=1;Time.fixedDeltaTime=oldFixed;Time.maximumDeltaTime=oldMaximum;
            Physics.defaultContactOffset=oldContact;Physics.defaultSolverIterations=oldSolver;Physics.defaultSolverVelocityIterations=oldVelocitySolver;
            Application.targetFrameRate=oldCap;QualitySettings.vSyncCount=oldVsync;QualitySettings.antiAliasing=oldAA;
            QualitySettings.shadowCascades=oldCascades;QualitySettings.shadowDistance=oldShadowDistance;QualitySettings.shadows=oldShadows;QualitySettings.shadowResolution=oldShadowResolution;
            Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
        }
    }
}
