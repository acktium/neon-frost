
using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
// NEON FROST 2D-Port: Original-Look (exportierte Pixel-Sprites), Draufsicht,
// handdesigntes Level 1, begehbare Gebaeude, exakte AABB-Hitboxen.
public class NeonFrost2D : MonoBehaviour {
  Camera cam; Canvas canvas; Text hud, missionHud, tickerText, banner, menuInfo;
  GameObject menuPanel, optPanel, traitPanel; bool started, paused, scan, traitOpen;
  Transform lemar, lian; SpriteRenderer lemarSr, lianSr;
  float lemarHp=120, lianHp=120, credits=120, ram=10, trace, hitstop, shake;
  int ebene=1, xp, stufe=1, sterne; float rufPol, rufGang=-20, rufZivil=10, vertrauen=55;
  string waffe="Pulsgewehr"; int waffenIdx; float schussCd, dashCd, meleeCd;
  readonly string[] waffen={"Pulsgewehr","SMG","Schrotflinte","Railgun","Frostgranate","Medkit","EMP"};
  readonly List<Rect> solids=new List<Rect>();
  class E{public Transform t;public SpriteRenderer sr;public string art,fraktion;public float hp,max,cd,tele,stun,dot,upload;public int hack=-1;public bool boss;}
  readonly List<E> gegner=new List<E>(); readonly List<E> npcs=new List<E>();
  class P{public Transform t;public Vector2 v;public bool feind;public float dmg,life;}
  readonly List<P> projektile=new List<P>();
  class M{public string titel,wege;public E ziel;public Transform obj;public bool done;}
  readonly List<M> missionen=new List<M>();
  readonly Queue<string> news=new Queue<string>(); float tickerX=1400;
  AudioSource musik,sfx; float musikLaut=.8f,sfxLaut=.9f;
  Vector2 lemarPos=new Vector2(4,4), lianPos=new Vector2(6,4); string facing="down"; float animT;
  E scanZiel; float funkT=15;
  static Sprite Spr(string n){var t=Resources.Load<Texture2D>("Sprites/"+n); if(!t)return null;
    t.filterMode=FilterMode.Point; return Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.15f),48f);}
  static Material Mat(Color c){var m=new Material(Shader.Find("Sprites/Default"));m.color=c;return m;}
  GameObject Quad(string n,Vector2 pos,Vector2 size,Color c,int order=0,Transform parent=null){
    var g=new GameObject(n); g.transform.position=new Vector3(pos.x,pos.y,0);
    if(parent)g.transform.SetParent(parent,false);
    var sr=g.AddComponent<SpriteRenderer>(); sr.sprite=Spr("logo")!=null?QuadSprite():null;
    sr.color=c; sr.sortingOrder=order; g.transform.localScale=new Vector3(size.x,size.y,1); return g;}
  static Sprite _qs; static Sprite QuadSprite(){ if(_qs)return _qs;
    var t=new Texture2D(4,4); var px=new Color[16]; for(int i=0;i<16;i++)px[i]=Color.white;
    t.SetPixels(px); t.Apply(); t.filterMode=FilterMode.Point;
    _qs=Sprite.Create(t,new Rect(0,0,4,4),new Vector2(.5f,.5f),4f); return _qs;}
  void Solid(Vector2 c,Vector2 s){solids.Add(new Rect(c.x-s.x/2,c.y-s.y/2,s.x,s.y));}
  void Gebaeude(float x,float y,float w,float h,Color c,string name,Color neon){
    // Waende mit Tuerluecke unten, Innenraum begehbar, Dach nur als Kante (2D-Draufsicht)
    Quad(name+"_boden",new Vector2(x,y),new Vector2(w,h),new Color(.13f,.12f,.18f),1);
    float t=.35f;
    Quad(name+"_wandN",new Vector2(x,y+h/2),new Vector2(w,t),c,5); Solid(new Vector2(x,y+h/2),new Vector2(w,t));
    Quad(name+"_wandW",new Vector2(x-w/2,y),new Vector2(t,h),c,5); Solid(new Vector2(x-w/2,y),new Vector2(t,h));
    Quad(name+"_wandO",new Vector2(x+w/2,y),new Vector2(t,h),c,5); Solid(new Vector2(x+w/2,y),new Vector2(t,h));
    float seg=(w-1.6f)/2;
    Quad(name+"_wandS1",new Vector2(x-w/2+seg/2,y-h/2),new Vector2(seg,t),c,5); Solid(new Vector2(x-w/2+seg/2,y-h/2),new Vector2(seg,t));
    Quad(name+"_wandS2",new Vector2(x+w/2-seg/2,y-h/2),new Vector2(seg,t),c,5); Solid(new Vector2(x+w/2-seg/2,y-h/2),new Vector2(seg,t));
    Quad(name+"_neon",new Vector2(x,y+h/2+.25f),new Vector2(w*.8f,.12f),neon,6);
    Label(name,new Vector2(x,y+h/2+.7f),neon);
  }
  void Label(string s,Vector2 pos,Color c){
    var g=new GameObject("label_"+s); g.transform.position=new Vector3(pos.x,pos.y,0);
    var tm=g.AddComponent<TextMesh>(); tm.text=s; tm.fontSize=48; tm.characterSize=.09f;
    tm.anchor=TextAnchor.MiddleCenter; tm.color=c; tm.GetComponent<MeshRenderer>().sortingOrder=7;}
  void Awake(){
    Cursor.visible=true;
    var camGo=new GameObject("Kamera2D"); cam=camGo.AddComponent<Camera>();
    cam.orthographic=true; cam.orthographicSize=9f; cam.backgroundColor=new Color(.02f,.03f,.08f);
    cam.transform.position=new Vector3(20,14,-10);
    musik=gameObject.AddComponent<AudioSource>(); sfx=gameObject.AddComponent<AudioSource>();
    musik.loop=true; musik.volume=musikLaut;
    var menuClip=Resources.Load<AudioClip>("Musik/menu"); if(menuClip){musik.clip=menuClip;musik.Play();}
    BaueLevel1(); BaueFiguren(); BaueUI(); News("NEON NEWS: Frostavenue wieder offen"); News("Wetter: Schnee, nasse Strassen");
  }
  void BaueLevel1(){
    // Handdesignt: Frostavenue horizontal, Neonplatz Mitte, Gebaeude begehbar
    Quad("stadtboden",new Vector2(20,14),new Vector2(44,30),new Color(.07f,.08f,.13f),0);
    Quad("frostavenue",new Vector2(20,8),new Vector2(44,4),new Color(.10f,.11f,.16f),1);
    Quad("neonstrasse",new Vector2(20,20),new Vector2(44,3.4f),new Color(.10f,.11f,.16f),1);
    Quad("querstrasse",new Vector2(20,14),new Vector2(3.6f,30),new Color(.10f,.11f,.16f),1);
    for(int i=0;i<20;i++) Quad("markierung",new Vector2(1+i*2.1f,8),new Vector2(1f,.12f),new Color(.9f,.8f,.3f,.8f),2);
    for(int i=0;i<14;i++) Quad("gehweg",new Vector2(1+i*3f,10.3f),new Vector2(2.6f,.5f),new Color(.16f,.17f,.22f),2);
    // Pfützen-Reflexionen, Laternen-Lichtpools
    var rng=new System.Random(7);
    for(int i=0;i<26;i++){var p=new Vector2((float)rng.NextDouble()*42+1,(float)rng.NextDouble()*26+2);
      Quad("pfuetze",p,new Vector2(1.6f,.5f),new Color(.15f,.5f,.8f,.35f),2);}
    for(int i=0;i<12;i++){var p=new Vector2(2+i*3.6f,10.6f);
      Quad("laterne_pool",p,new Vector2(2.2f,2.2f),new Color(1f,.75f,.35f,.16f),3);
      Quad("laterne",p,new Vector2(.14f,.14f),new Color(1f,.85f,.4f),6); Solid(p,new Vector2(.2f,.2f));}
    Gebaeude(7,15,9,7,new Color(.22f,.16f,.28f),"NEONMARKT",new Color(0,.9f,1));
    Gebaeude(33,15,9,7,new Color(.16f,.24f,.26f),"FROSTKLINIK",new Color(.2f,1,.65f));
    Gebaeude(7,25,10,6,new Color(.24f,.20f,.16f),"RAMEN 24H",new Color(1,.55f,.15f));
    Gebaeude(33,25,10,6,new Color(.20f,.14f,.24f),"POLIZEIFESTUNG",new Color(1,.25f,.75f));
    Gebaeude(20,26,8,5,new Color(.18f,.18f,.26f),"BAHNHOF FROST",new Color(.5f,.35f,1));
    // Schiefer Baum am Neonplatz
    Quad("baum_stamm",new Vector2(20,14),new Vector2(.5f,1.2f),new Color(.25f,.15f,.1f),6); Solid(new Vector2(20,14),new Vector2(.6f,.6f));
    Quad("baum_krone",new Vector2(20,15.4f),new Vector2(3.4f,2.2f),new Color(.1f,.45f,.4f,.9f),7);
    Label("SCHIEFER BAUM",new Vector2(20,12.6f),new Color(.4f,1,.85f));
    // Autos groesser als Figuren, exakte Hitbox
    foreach(var ap in new[]{new Vector2(10,7),new Vector2(28,9),new Vector2(14,20),new Vector2(31,19)}){
      Quad("auto",ap,new Vector2(2.6f,1.2f),new Color(.35f,.12f,.45f),4);
      Quad("auto_dach",ap,new Vector2(1.4f,.9f),new Color(.12f,.2f,.35f),5);
      Quad("auto_licht",ap+new Vector2(1.35f,0),new Vector2(.15f,.7f),new Color(1,.9f,.5f),6);
      Solid(ap,new Vector2(2.6f,1.2f));}
    // Explosive Faesser, Automaten, Container
    foreach(var fp in new[]{new Vector2(12,11),new Vector2(27,17),new Vector2(17,23)}){
      var f=Quad("fass",fp,new Vector2(.7f,.7f),new Color(.85f,.2f,.15f),5); Solid(fp,new Vector2(.7f,.7f));
      gegner.Add(new E{t=f.transform,art="fass",fraktion="umwelt",hp=30,max=30});}
    foreach(var ap in new[]{new Vector2(4,11),new Vector2(36,11)}){
      var a=Quad("automat",ap,new Vector2(.8f,1f),new Color(.1f,.7f,.8f),5); Solid(ap,new Vector2(.8f,1f));
      gegner.Add(new E{t=a.transform,art="automat",fraktion="umwelt",hp=60,max=60});}
    // Weltgrenze
    Solid(new Vector2(20,-1.2f),new Vector2(46,1)); Solid(new Vector2(20,29.2f),new Vector2(46,1));
    Solid(new Vector2(-2.2f,14),new Vector2(1,32)); Solid(new Vector2(42.2f,14),new Vector2(1,32));
    // Schnee
    var psGo=new GameObject("Schnee"); var ps=psGo.AddComponent<ParticleSystem>();
    var main=ps.main; main.startSpeed=1.2f; main.startSize=.07f; main.maxParticles=900;
    main.startColor=new Color(1,1,1,.85f); var em=ps.emission; em.rateOverTime=140;
    var sh=ps.shape; sh.shapeType=ParticleSystemShapeType.Box; sh.scale=new Vector3(44,30,1);
    psGo.transform.position=new Vector3(20,16,-1);
    var rend=ps.GetComponent<ParticleSystemRenderer>(); rend.sortingOrder=20;
  }
  Transform Figur(string sprite,Vector2 pos,float scale=1f){
    var g=new GameObject(sprite); g.transform.position=new Vector3(pos.x,pos.y,0);
    var sr=g.AddComponent<SpriteRenderer>(); sr.sprite=Spr(sprite); sr.sortingOrder=10;
    g.transform.localScale=new Vector3(scale,scale,1);
    var sh=Quad("schatten",new Vector2(0,-.05f),new Vector2(.7f,.25f),new Color(0,0,0,.4f),9,g.transform);
    return g.transform;}
  void BaueFiguren(){
    lemar=Figur("hero_lemar_down_0",lemarPos,1.05f); lemarSr=lemar.GetComponent<SpriteRenderer>();
    lian=Figur("hero_lian_down_0",lianPos,.9f); lianSr=lian.GetComponent<SpriteRenderer>();
    Spawn("thug",new Vector2(14,16),"gang",180); Spawn("gunner",new Vector2(26,16),"gang",160);
    Spawn("guard",new Vector2(33,22),"polizei",200); Spawn("heavy",new Vector2(20,22),"gang",340);
    Spawn("ninja",new Vector2(9,21),"gang",150); Spawn("drone",new Vector2(24,12),"polizei",120);
    var boss=Spawn("krampus",new Vector2(20,18),"boss",650); boss.boss=true;
    Npc("civilian",new Vector2(16,9),"zivil"); Npc("civilian",new Vector2(25,9),"zivil");
    Npc("merchant",new Vector2(7,14),"zivil"); Npc("civilian",new Vector2(33,14),"zivil");
    missionen.Add(new M{titel="Zielperson neutralisieren",wege="Kaempfen, Quickhack oder R bestechen (150)",ziel=gegner[3]});
    missionen.Add(new M{titel="Datenkern stehlen",wege="Automat hacken (Scan) oder R kopieren",obj=gegner[gegner.Count-1].t});
    missionen.Add(new M{titel="Gefangenen befreien",wege="Festung betreten, R Schloss knacken",obj=null});
  }
  E Spawn(string art,Vector2 pos,string fraktion,float hp){
    var t=Figur("npc_"+art+"_down",pos,art=="krampus"?1.4f:1f);
    var e=new E{t=t,sr=t.GetComponent<SpriteRenderer>(),art=art,fraktion=fraktion,hp=hp,max=hp};
    gegner.Add(e); return e;}
  void Npc(string art,Vector2 pos,string fraktion){
    var t=Figur("npc_"+art+"_down",pos,.95f);
    npcs.Add(new E{t=t,sr=t.GetComponent<SpriteRenderer>(),art=art,fraktion=fraktion,hp=100,max=100});}
  void News(string s){news.Enqueue(s); if(news.Count>8)news.Dequeue();}
  Text MkText(string s,int size,Vector2 pos,TextAnchor a=TextAnchor.UpperLeft){
    var g=new GameObject("text"); g.transform.SetParent(canvas.transform,false);
    var t=g.AddComponent<Text>(); t.text=s; t.fontSize=size; t.alignment=a; t.color=Color.white;
    t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    var rt=t.rectTransform; rt.anchorMin=rt.anchorMax=new Vector2(0,1); rt.pivot=new Vector2(0,1);
    rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(900,300); return t;}
  Button MkButton(string s,Vector2 pos,UnityEngine.Events.UnityAction fn,Transform parent){
    var g=new GameObject("btn_"+s); g.transform.SetParent(parent,false);
    var img=g.AddComponent<Image>(); img.color=new Color(.05f,.12f,.22f,.92f);
    var b=g.AddComponent<Button>(); b.onClick.AddListener(fn);
    var rt=g.GetComponent<RectTransform>(); rt.sizeDelta=new Vector2(340,54); rt.anchoredPosition=pos;
    var tg=new GameObject("t"); tg.transform.SetParent(g.transform,false);
    var t=tg.AddComponent<Text>(); t.text=s; t.fontSize=26; t.alignment=TextAnchor.MiddleCenter; t.color=Color.white;
    t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    tg.GetComponent<RectTransform>().sizeDelta=new Vector2(340,54); return b;}
  void BaueUI(){
    var cGo=new GameObject("Canvas"); canvas=cGo.AddComponent<Canvas>();
    canvas.renderMode=RenderMode.ScreenSpaceOverlay; cGo.AddComponent<CanvasScaler>();
    hud=MkText("",22,new Vector2(16,-12)); missionHud=MkText("",20,new Vector2(980,-12));
    banner=MkText("",34,new Vector2(340,-90),TextAnchor.MiddleCenter);
    tickerText=MkText("",22,new Vector2(0,-680));
    menuPanel=new GameObject("Menu"); menuPanel.transform.SetParent(canvas.transform,false);
    var bg=menuPanel.AddComponent<Image>(); bg.color=new Color(.02f,.03f,.09f,.88f);
    menuPanel.GetComponent<RectTransform>().sizeDelta=new Vector2(1600,900);
    var logoGo=new GameObject("logo"); logoGo.transform.SetParent(menuPanel.transform,false);
    var li=logoGo.AddComponent<Image>(); li.sprite=Spr("logo"); li.preserveAspect=true;
    logoGo.GetComponent<RectTransform>().sizeDelta=new Vector2(760,210);
    logoGo.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,230);
    MkButton("Spielen",new Vector2(0,40),StartSpiel,menuPanel.transform);
    MkButton("Grafik & Sound",new Vector2(0,-30),()=>{optPanel.SetActive(!optPanel.activeSelf);},menuPanel.transform);
    MkButton("Beenden",new Vector2(0,-100),()=>Application.Quit(),menuPanel.transform);
    menuInfo=MkText("WASD Lemar, Maus zielen, Linksklick Schuss, Rechtsklick Nahkampf, Tab Scan, 1-4 Quickhacks, Shift Dash, R Interagieren, Esc Pause",18,new Vector2(180,-640));
    menuInfo.transform.SetParent(menuPanel.transform,false);
    optPanel=new GameObject("Optionen"); optPanel.transform.SetParent(canvas.transform,false);
    optPanel.AddComponent<Image>().color=new Color(.04f,.07f,.15f,.95f);
    optPanel.GetComponent<RectTransform>().sizeDelta=new Vector2(520,340);
    optPanel.GetComponent<RectTransform>().anchoredPosition=new Vector2(420,0);
    MkButton("Musik +",new Vector2(0,110),()=>{musikLaut=Mathf.Min(1,musikLaut+.1f);musik.volume=musikLaut;},optPanel.transform);
    MkButton("Musik -",new Vector2(0,40),()=>{musikLaut=Mathf.Max(0,musikLaut-.1f);musik.volume=musikLaut;},optPanel.transform);
    MkButton("SFX +",new Vector2(0,-30),()=>{sfxLaut=Mathf.Min(1,sfxLaut+.1f);},optPanel.transform);
    MkButton("SFX -",new Vector2(0,-100),()=>{sfxLaut=Mathf.Max(0,sfxLaut-.1f);},optPanel.transform);
    optPanel.SetActive(false);
    traitPanel=new GameObject("Traits"); traitPanel.transform.SetParent(canvas.transform,false);
    traitPanel.AddComponent<Image>().color=new Color(.04f,.07f,.15f,.96f);
    traitPanel.GetComponent<RectTransform>().sizeDelta=new Vector2(760,300);
    var tt=MkText("Trait waehlen (1/2/3): 1 Tiefenlink +RAM, Trace schneller | 2 Frostlaeufer +Tempo, lauter | 3 Glasherz +Schaden, Brueder angeschlagen",22,new Vector2(-360,120));
    tt.transform.SetParent(traitPanel.transform,false); traitPanel.SetActive(false);
  }
  void StartSpiel(){started=true; menuPanel.SetActive(false); optPanel.SetActive(false);
    var c=Resources.Load<AudioClip>("Musik/neonbasar"); if(c){musik.clip=c;musik.Play();}
    banner.text="EBENE 1 - FROSTAVENUE"; News("NEON NEWS: Brueder in der Frostavenue gesichtet");}
  void Sfx(string n){var c=Resources.Load<AudioClip>("Sfx/"+n); if(c)sfx.PlayOneShot(c,sfxLaut);}
  bool Blockiert(Vector2 p){ foreach(var r in solids) if(r.Contains(p)) return true; return false;}
  Vector2 Bewege(Vector2 pos,Vector2 delta){
    var np=pos+new Vector2(delta.x,0); if(!Blockiert(np))pos=np;
    np=pos+new Vector2(0,delta.y); if(!Blockiert(np))pos=np; return pos;}
  Vector2 MausWelt(){var m=Input.mousePosition; var w=cam.ScreenToWorldPoint(new Vector3(m.x,m.y,10)); return new Vector2(w.x,w.y);}
  void Update(){
    if(!started||paused){ if(Input.GetKeyDown(KeyCode.Escape)&&started){paused=!paused;menuPanel.SetActive(paused);} return;}
    if(Input.GetKeyDown(KeyCode.Escape)){paused=true;menuPanel.SetActive(true);return;}
    float dt=Time.deltaTime; if(hitstop>0){hitstop-=dt;dt*=.05f;}
    animT+=dt;
    Vector2 mv=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
    if(mv.sqrMagnitude>1)mv.Normalize();
    float tempo=5.2f*(Input.GetKey(KeyCode.LeftShift)&&dashCd<=0?1.9f:1f);
    if(Input.GetKeyDown(KeyCode.LeftShift)&&dashCd<=0){dashCd=1.2f;Sfx("dash");}
    dashCd-=dt; schussCd-=dt; meleeCd-=dt;
    lemarPos=Bewege(lemarPos,mv*tempo*dt);
    Vector2 ziel=lemarPos+new Vector2(-1.2f,.4f);
    lianPos=Bewege(lianPos,Vector2.ClampMagnitude(ziel-lianPos,4.6f*dt));
    if(mv.x<-.1f)facing="left"; else if(mv.x>.1f)facing="right";
    else if(mv.y>.1f)facing="up"; else if(mv.y<-.1f)facing="down";
    int frame=mv.sqrMagnitude>.01f?(int)(animT*8)%4:0;
    lemarSr.sprite=Spr("hero_lemar_"+facing+"_"+frame);
    lianSr.sprite=Spr("hero_lian_"+facing+"_"+frame);
    lemar.position=new Vector3(lemarPos.x,lemarPos.y,0); lian.position=new Vector3(lianPos.x,lianPos.y,0);
    // Kamera folgt Brueder-Mitte, leichtes Kick/Shake
    Vector2 mitte=(lemarPos+lianPos)/2; shake=Mathf.Max(0,shake-dt*2);
    cam.transform.position=new Vector3(mitte.x+UnityEngine.Random.Range(-shake,shake),
      mitte.y+UnityEngine.Random.Range(-shake,shake),-10);
    cam.orthographicSize=Input.GetKey(KeyCode.LeftControl)?11f:9f;
    // Waffenrad
    float wheel=Input.GetAxis("Mouse ScrollWheel");
    if(wheel>0)waffenIdx=(waffenIdx+1)%waffen.Length;
    if(wheel<0)waffenIdx=(waffenIdx+waffen.Length-1)%waffen.Length;
    waffe=waffen[waffenIdx];
    Vector2 maus=MausWelt(); Vector2 richtung=(maus-lemarPos).normalized;
    if(Input.GetMouseButton(0)&&schussCd<=0&&!scan){schussCd=waffe=="SMG"?.09f:.22f; Schuss(lemarPos,richtung,false);}
    if(Input.GetMouseButtonDown(1)&&meleeCd<=0){meleeCd=.45f; Nahkampf(richtung);}
    if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.F)){scan=!scan; News(scan?"Scan aktiv: Ziel anklicken, 1-4 Quickhacks":"Scan aus");}
    if(scan) ScanUpdate(maus);
    if(Input.GetKeyDown(KeyCode.R)) Interagieren();
    if(Input.GetKeyDown(KeyCode.G)) Ablenkung(maus);
    GegnerUpdate(dt); ProjektileUpdate(dt); MissionenUpdate();
    ram=Mathf.Min(10,ram+dt*.8f); trace=Mathf.Max(0,trace-dt*2);
    funkT-=dt; if(funkT<=0){funkT=22; News(sterne>0?"Polizeifunk: Fahndung laeuft, Sterne "+sterne:"NEON NEWS: Markt geoeffnet, Klinik nimmt Patienten");}
    HudUpdate(dt);
    if(traitOpen){ if(Input.GetKeyDown(KeyCode.Alpha1)){ram=14;trace+=10;TraitZu();}
      if(Input.GetKeyDown(KeyCode.Alpha2)){TraitZu();} if(Input.GetKeyDown(KeyCode.Alpha3)){lemarHp-=15;lianHp-=15;TraitZu();}}
  }
  void TraitZu(){traitOpen=false;traitPanel.SetActive(false);ebene=2;banner.text="EBENE 2";News("NEON NEWS: Brueder erreichen Ebene 2");}
  void Schuss(Vector2 von,Vector2 dir,bool feind){
    var g=Quad("projektil",von,new Vector2(.28f,.12f),feind?new Color(1,.3f,.3f):new Color(.3f,.95f,1),12);
    g.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
    projektile.Add(new P{t=g.transform,v=dir*(feind?9:16),feind=feind,dmg=feind?9:26,life=1.2f});
    Sfx("schuss"); shake=Mathf.Min(.12f,shake+.03f);}
  void Nahkampf(Vector2 dir){
    Sfx("melee"); hitstop=.05f;
    foreach(var e in gegner){ if(e.hp<=0)continue; Vector2 p=e.t.position;
      if(Vector2.Distance(p,lemarPos)<1.7f && Vector2.Dot((p-lemarPos).normalized,dir)>.2f){
        Schaden(e,42,dir*1.2f);}}
    var fx=Quad("schlag",lemarPos+dir*.9f,new Vector2(1.4f,.5f),new Color(.6f,.95f,1,.7f),13);
    Destroy(fx,.12f);}
  void Schaden(E e,float dmg,Vector2 knock){
    e.hp-=dmg; if(e.sr)e.sr.color=new Color(1,.4f,.4f);
    if(e.art=="fass"&&e.hp<=0){Explosion(e.t.position); e.t.gameObject.SetActive(false); return;}
    if(e.hp<=0){e.t.gameObject.SetActive(false); credits+=e.boss?250:35; xp+=40;
      if(e.fraktion=="gang")rufGang-=5; if(e.fraktion=="polizei"){rufPol-=10;sterne=Mathf.Min(6,sterne+1);}
      News("NEON NEWS: "+e.art+" ausgeschaltet"); Sfx("mission");}
    else e.t.position+=(Vector3)knock*.25f;
  }
  void Explosion(Vector2 p){Sfx("explosion"); shake=.35f; hitstop=.08f;
    Quad("explosion",p,new Vector2(3.4f,3.4f),new Color(1,.55f,.15f,.8f),14);
    foreach(var e in gegner) if(e.hp>0&&Vector2.Distance(e.t.position,p)<2.6f)Schaden(e,90,(Vector2)e.t.position-p);}
  void Ablenkung(Vector2 p){News("Ablenkung geworfen"); foreach(var e in gegner)e.cd=Mathf.Max(e.cd,1.5f);}
  void ScanUpdate(Vector2 maus){
    scanZiel=null; float best=2f;
    foreach(var e in gegner){if(e.hp<=0)continue; float d=Vector2.Distance(e.t.position,maus);
      if(d<best){best=d;scanZiel=e;}}
    if(scanZiel!=null&&scanZiel.sr)scanZiel.sr.color=new Color(.5f,1,1);
    for(int i=0;i<4;i++) if(Input.GetKeyDown(KeyCode.Alpha1+i)&&scanZiel!=null){
      float[] kosten={2,3,4,6}; if(ram<kosten[i]){News("RAM zu niedrig");return;}
      ram-=kosten[i]; trace+=6+i*3; scanZiel.hack=i; scanZiel.upload=.6f+i*.35f; Sfx("hack");
      News("Quickhack laeuft: "+new[]{"Kurzschluss","Ueberhitzung","Waffenstoerung","Systemreset"}[i]);}
  }
  void Interagieren(){
    foreach(var m in missionen){ if(m.done)continue;
      if(m.ziel!=null&&m.ziel.hp>0&&Vector2.Distance(m.ziel.t.position,lemarPos)<2f&&credits>=150){
        credits-=150;m.done=true;m.ziel.fraktion="zivil";News("Bestechung angenommen");Sfx("mission");return;}}
    if(Vector2.Distance(lemarPos,new Vector2(33,14))<3f){lemarHp=Math.Min(120,lemarHp+40);lianHp=Math.Min(120,lianHp+40);News("Klinik: geheilt");}
    else if(Vector2.Distance(lemarPos,new Vector2(33,24))<3f){missionen[2].done=true;News("Gefangener befreit");rufZivil+=10;}
    else News("Nichts zu interagieren");}
  void GegnerUpdate(float dt){
    foreach(var e in gegner){ if(e.hp<=0)continue;
      if(e.sr&&e!=scanZiel)e.sr.color=Color.white;
      if(e.hack>=0){e.upload-=dt; if(e.upload<=0){int h=e.hack;e.hack=-1;
        if(h==0)Schaden(e,55,Vector2.zero); if(h==1)e.dot=6; if(h==2)e.stun=4; if(h==3)e.stun=7;
        if(trace>70){trace=30;sterne=Math.Min(6,sterne+1);News("Gegenhack! Polizei ortet euch");}}}
      if(e.dot>0){e.dot-=dt;e.hp-=8*dt; if(e.hp<=0)Schaden(e,1,Vector2.zero);}
      if(e.fraktion=="umwelt"||e.stun>0){e.stun-=dt;continue;}
      Vector2 p=e.t.position; float d=Vector2.Distance(p,lemarPos); e.cd-=dt;
      Vector2 dir=(lemarPos-p).normalized;
      if(d>5.5f) e.t.position=(Vector3)Bewege(p,dir*(e.boss?1.6f:2.1f)*dt);
      else if(d<3f&&e.hp<e.max*.3f) e.t.position=(Vector3)Bewege(p,-dir*1.8f*dt); // Deckung/Rueckzug
      if(e.cd<=0&&d<9f){e.tele+=dt; if(e.sr)e.sr.color=new Color(1,.8f,.3f);
        if(e.tele>.55f){e.tele=0;e.cd=e.boss?1.1f:1.7f;Schuss(p,dir,true);}}
    }
    foreach(var n in npcs){ if(sterne>0){Vector2 p=n.t.position;
      n.t.position=(Vector3)Bewege(p,(p-lemarPos).normalized*2.4f*dt);} }
  }
  void ProjektileUpdate(float dt){
    for(int i=projektile.Count-1;i>=0;i--){var pr=projektile[i]; pr.life-=dt;
      pr.t.position+=(Vector3)(pr.v*dt); bool weg=pr.life<=0||Blockiert(pr.t.position);
      if(!weg&&pr.feind&&Vector2.Distance(pr.t.position,lemarPos)<.55f){lemarHp-=pr.dmg;weg=true;hitstop=.04f;}
      if(!weg&&!pr.feind)foreach(var e in gegner){if(e.hp>0&&Vector2.Distance(pr.t.position,e.t.position)<.6f){
        Schaden(e,pr.dmg,pr.v.normalized);weg=true;break;}}
      if(weg){Destroy(pr.t.gameObject);projektile.RemoveAt(i);}}
  }
  void MissionenUpdate(){
    if(missionen[0].ziel!=null&&missionen[0].ziel.hp<=0)missionen[0].done=true;
    bool alle=true; foreach(var m in missionen) if(!m.done)alle=false;
    if(alle&&!traitOpen&&ebene==1){traitOpen=true;traitPanel.SetActive(true);banner.text="EBENE 1 GESCHAFFT";}
  }
  void HudUpdate(float dt){
    hud.text="Ebene "+ebene+"  Credits "+(int)credits+"  Sterne "+sterne+"\nLemar "+(int)lemarHp+" HP  Lian "+(int)lianHp+" HP  Vertrauen "+(int)vertrauen+
      "\nRuf Polizei "+(int)rufPol+"  Gang "+(int)rufGang+"  Zivil "+(int)rufZivil+
      "\nWaffe [Rad]: "+waffe+"  RAM "+ram.ToString("0.0")+"  Trace "+(int)trace+"%"+(scan?"  SCAN":"");
    string ms="AUFTRAEGE\n"; foreach(var m in missionen)ms+=(m.done?"[x] ":"[ ] ")+m.titel+"\n  "+m.wege+"\n";
    ms+="Big Quest: Frostbund - Vertrauen "+(int)vertrauen; missionHud.text=ms;
    tickerX-=dt*90; string all="   +++   "+string.Join("   +++   ",news.ToArray());
    tickerText.text=all; tickerText.rectTransform.anchoredPosition=new Vector2(tickerX,-680);
    if(tickerX<-all.Length*11)tickerX=1400;
    if(banner.text.Length>0&&!traitOpen){/* Banner bleibt kurz sichtbar */}
  }
}
