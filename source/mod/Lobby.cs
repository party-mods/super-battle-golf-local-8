using System;using System.Collections.Generic;using System.Linq;using TMPro;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.UI;
namespace SbgSeats{
 // Tela "Jogo local": cada um aperta A para entrar, START comeca.
 public sealed class Lobby{
  public sealed class Entry{public bool Bot,Keyboard;public Gamepad Pad;public string[] Look;public int Row;public float Rep;}
  readonly Plugin pl;readonly List<Entry> list=new List<Entry>();GameObject root,page;Button entry;MainMenu menu;float retry;int bots;bool open;const bool direct=true;public static bool Again;static readonly List<Entry> before=new List<Entry>();static int botsBefore;float openedAt;
  readonly Image[] bg=new Image[8];readonly TMP_Text[] num=new TMP_Text[8],who=new TMP_Text[8];TMP_Text mode;readonly Image[,] slot=new Image[8,5],pic=new Image[8,5];readonly Image[] big=new Image[8],bigP=new Image[8];readonly TMP_Text[] bigN=new TMP_Text[8];readonly TMP_Text[,] none=new TMP_Text[8,5];bool looksOk;
  static readonly Color[] cor={new Color(.93f,.27f,.25f),new Color(.22f,.52f,.95f),new Color(.98f,.76f,.12f),new Color(.25f,.75f,.38f),new Color(.95f,.5f,.15f),new Color(.6f,.36f,.9f),new Color(.1f,.76f,.8f),new Color(.95f,.45f,.7f)};
  public Lobby(Plugin p){pl=p;}
  static Sprite skin;static Image.Type skinType;public static Color Cor(int i){return cor[i%8];}
  public static void Font(TMP_Text t){if(font){t.font=font;t.fontSharedMaterial=mat;}}
  public static void Skin(Image i){if(skin){i.sprite=skin;i.type=skinType;}}
  int Humans{get{return list.Count;}}
  public void Draw(){}
  static TMP_FontAsset font;static Material mat;
  public static RectTransform Box(string n,Transform p,float x,float y,float w,float h){var g=new GameObject(n,typeof(RectTransform));var r=(RectTransform)g.transform;r.SetParent(p,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
  public static Image Fill(RectTransform r,Color c){var i=r.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=false;return i;}
  public static TMP_Text Txt(Transform p,string s,float x,float y,float w,float h,float size,Color c,TextAlignmentOptions a){var r=Box("t",p,x,y,w,h);var t=r.gameObject.AddComponent<TextMeshProUGUI>();if(font){t.font=font;t.fontSharedMaterial=mat;}t.text=s;t.fontSize=size;t.color=c;t.alignment=a;t.raycastTarget=false;return t;}
  void Build(){
   root=new GameObject("Local8 sala",typeof(Canvas),typeof(CanvasScaler));UnityEngine.Object.DontDestroyOnLoad(root);var cv=root.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=32000;var sc=root.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=1;
   var back=new GameObject("fundo",typeof(RectTransform));var br=(RectTransform)back.transform;br.SetParent(root.transform,false);br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;Fill(br,new Color(.03f,.09f,.16f,.95f));
   var mid=new GameObject("meio",typeof(RectTransform));page=mid;var c=(RectTransform)mid.transform;c.SetParent(root.transform,false);c.anchorMin=c.anchorMax=new Vector2(.5f,.5f);c.pivot=new Vector2(.5f,.5f);c.sizeDelta=new Vector2(1920,1080);
   Txt(c,Ctx.T("Jogo local","Local game"),110,60,1000,110,86,Color.white,TextAlignmentOptions.Left);
   for(int i=0;i<8;i++){var r=Box("vaga",c,110+(i%4)*432,220+(i/4)*330,404,300);bg[i]=Fill(r,Color.gray);Skin(bg[i]);num[i]=Txt(r,"P"+(i+1),24,14,300,120,92,Color.white,TextAlignmentOptions.TopLeft);who[i]=Txt(r,"",24,208,360,80,32,Color.white,TextAlignmentOptions.BottomLeft);
    for(int j=0;j<5;j++){var b=Box("peca",r,20+j*74,126,68,68);slot[i,j]=Fill(b,Color.white);var q=Box("figura",b,5,5,58,58);pic[i,j]=Fill(q,Color.white);pic[i,j].preserveAspect=true;none[i,j]=Txt(b,"",0,0,68,68,17,Color.white,TextAlignmentOptions.Center);}
    var bb=Box("atual",r,258,12,128,106);big[i]=Fill(bb,new Color(0,0,0,.3f));bigP[i]=Fill(Box("figura",bb,20,2,88,82),Color.white);bigP[i].preserveAspect=true;bigN[i]=Txt(bb,"",0,84,128,22,17,Color.white,TextAlignmentOptions.Center);}
   mode=Txt(c,"",110,885,1700,60,38,new Color(1,.86f,.35f),TextAlignmentOptions.Left);
   Txt(c,Ctx.T("A ou Enter: entrar     B ou Esc: sair     LB/RB ou -/+: bots     Start ou F5: jogar","A or Enter: join     B or Esc: leave     LB/RB or -/+: bots     Start or F5: play"),110,950,1700,50,32,Color.white,TextAlignmentOptions.Left);Txt(c,Ctx.T("X: nível dos bots     Direcional ou setas: mudar seu visual","X: bot level     D-pad or arrows: change your look"),110,1000,1700,50,32,Color.white,TextAlignmentOptions.Left);root.SetActive(false);}
  void Refresh(){for(int i=0;i<8;i++){bool h=i<Humans,b=!h&&i<Humans+bots;bg[i].color=h?cor[i]:b?new Color(.36f,.42f,.5f):new Color(.1f,.19f,.29f);num[i].alpha=h||b?1:.35f;Cards(i,h);
     who[i].text=h?(list[i].Keyboard?Ctx.T("Teclado e mouse","Keyboard & mouse"):Name(list[i].Pad)):b?Ctx.T("Bot (em teste)","Bot (beta)")+"\n"+Lv[BotBrain.Diff]:Ctx.T("Aperte A","Press A");who[i].alpha=h||b?1:.55f;}
   mode.text=note!=""?note:Humans==0?Ctx.T("Quem apertar primeiro é o jogador 1","First to press is player 1"):Humans+bots<2?Ctx.T("Falta mais um jogador ou bot","Add one more player or bot"):Ctx.T("Start: votar nos mapas","Start: vote for maps");}
  static string[] Lv{get{return new[]{Ctx.T("Fácil","Easy"),Ctx.T("Médio","Medium"),Ctx.T("Difícil","Hard")};}}
  // as pecas de cada um: chapeu, cabelo, roupa, sapato e cor da pele
  static readonly int[] Ord={4,0,1,2,3}; // cor do personagem primeiro
  void Cards(int i,bool on){on&=Looks.Ready;big[i].gameObject.SetActive(false);for(int j=0;j<5;j++){slot[i,j].gameObject.SetActive(on);if(!on)continue;var e=list[i];int f=Ord[j];Sprite s;Color c;bool ok=Looks.Show(f,e.Look[f],out s,out c);bool me=e.Row==j;slot[i,j].color=me?Color.white:new Color(0,0,0,.28f);
    pic[i,j].gameObject.SetActive(ok);pic[i,j].sprite=s;pic[i,j].color=s?Color.white:c;none[i,j].text=ok?"":e.Look[f]=="-"?"\u2014":Ctx.T("Auto","Auto");none[i,j].color=me?new Color(.1f,.15f,.25f):Color.white;
    if(me&&ok){big[i].gameObject.SetActive(true);bigP[i].sprite=s;bigP[i].color=s?Color.white:c;bigN[i].text=Looks.Place(f,e.Look[f]);}}}
  bool Turn(Entry e,int dx,int dy){if(!Looks.Ready||dx==0&&dy==0)return false;if(dx!=0)e.Row=(e.Row+dx+5)%5;else{int f=Ord[e.Row];e.Look[f]=Looks.Next(f,e.Look[f],dy);}return true;}
  // lado = qual peca; cima/baixo = troca a peca (segurar passa rapido)
  bool Move(Entry e,Vector2 v){if(v.magnitude<.4f){e.Rep=0;return false;}if(v.magnitude<.6f||Time.unscaledTime<e.Rep)return false;e.Rep=Time.unscaledTime+(e.Rep==0?.38f:.12f);return Mathf.Abs(v.x)>Mathf.Abs(v.y)?Turn(e,v.x>0?1:-1,0):Turn(e,0,v.y>0?-1:1);}
  static string Name(Gamepad p){string n=p.displayName??Ctx.T("Controle","Controller");return n.Length>20?n.Substring(0,20):n;}
#if TESTE
  public bool Ready{get{return entry;}}public void TestOpen(){Again=false;Close();Open();}public int Stage{get{return vote==null?-2:vote.Stage;}}
#endif
  string lang="",langB="";TMP_Text entryT;void Open(){if(open)return;if(root&&lang!=Ctx.Cod){UnityEngine.Object.Destroy(root);root=null;}lang=Ctx.Cod;if(!root)Build();looksOk=Looks.Ready;pl.StartCoroutine(Looks.Load());open=true;vote=null;page.SetActive(true);note="";openedAt=Time.unscaledTime;list.Clear();bots=0;root.SetActive(true);InputManager.EnableMode(InputMode.ForceDisabled);Refresh();}
  void Close(){if(!open)return;open=false;if(vote!=null){vote.Dispose();vote=null;}root.SetActive(false);InputManager.DisableMode(InputMode.ForceDisabled);}
  void Hook(){
   if(menu&&entry){if(langB!=Ctx.Cod&&entryT){langB=Ctx.Cod;entryT.text=Ctx.T("Jogo local","Local game");}return;}if(Time.unscaledTime<retry)return;retry=Time.unscaledTime+1;menu=SingletonBehaviour<MainMenu>.Instance;if(!menu)return;var st=menu.startGameButton;if(!st||!st.gameObject.activeInHierarchy)return;
   var tm=st.GetComponentInChildren<TMP_Text>(true);if(tm){font=tm.font;mat=tm.fontSharedMaterial;}
   var si=st.targetGraphic as Image;if(si&&si.sprite){skin=si.sprite;skinType=si.type;}
   entry=UnityEngine.Object.Instantiate(st,st.transform.parent,false);entry.name="Local8 botao";entry.onClick=new Button.ButtonClickedEvent();entry.onClick.AddListener(Open);
   foreach(var b in entry.GetComponentsInChildren<MonoBehaviour>(true))if(b&&b.GetType().Name.StartsWith("Localize"))b.enabled=false;
   var tx=entry.GetComponentInChildren<TMP_Text>(true);entryT=tx;langB=Ctx.Cod;if(tx)tx.text=Ctx.T("Jogo local","Local game");entry.transform.SetSiblingIndex(st.transform.GetSiblingIndex()+1);Ctx.Log("botao no menu");}
  void Join(Entry e){if(Humans<8){e.Look=Looks.Saved(list.Count);list.Add(e);if(Humans+bots>8)bots=8-Humans;}}
  // ---- controle que aparece duas vezes (o fisico e a copia da Steam) ----
  readonly Dictionary<Gamepad,float> press=new Dictionary<Gamepad,float>();string note="";float noteAt;
  bool Twin(Gamepad p){float t=Time.unscaledTime;foreach(var e in list){float q;if(e.Pad!=null&&e.Pad!=p&&press.TryGetValue(e.Pad,out q)&&t-q<.3f){Ctx.Log("controle repetido ignorado: "+p.displayName+" ("+p.layout+") = "+e.Pad.displayName+" ("+e.Pad.layout+")");note=Ctx.T("Controle repetido ignorado. Se for outra pessoa, aperte A de novo","Duplicate controller ignored. If it is another person, press A again");noteAt=t;return true;}}return false;}
  // ---- votacao de mapas ----
  Vote vote;void Start(){if(Humans<1||Humans+bots<2)return;
   var pool=Vote.Pool();if(pool.Count<4){Go(null);return;}page.SetActive(false);vote=new Vote(root.transform,list,bots,pool);}
  void Go(HoleData[] maps){before.Clear();before.AddRange(list);botsBefore=bots;var l=new List<Entry>(list);for(int i=0;i<9;i++)Looks.Choose(i,i<list.Count?list[i].Look:null);for(int i=0;i<bots;i++)l.Add(new Entry{Bot=true});Close();pl.Begin(l,direct,maps);}
  public void Tick(bool menuReady){
   if(!menuReady){if(open)Close();return;}
   Hook();var k=Keyboard.current;if(!open){if(Again&&entry&&entry.gameObject.activeInHierarchy){Again=false;Open();foreach(var e in before)if(e.Keyboard||e.Pad!=null&&e.Pad.added){e.Rep=0;list.Add(e);}bots=Mathf.Clamp(botsBefore,0,8-Humans);Refresh();Ctx.Log("de volta a tela de entrada: "+Humans+" jogadores, "+bots+" bots");}else if(k!=null&&k.f8Key.wasPressedThisFrame)Open();return;}
   if(Time.unscaledTime-openedAt<.25f)return;
   if(vote!=null){int q=vote.Tick();if(q==1){var m=vote.Result;Go(m);}else if(q==-1){vote.Dispose();vote=null;page.SetActive(true);openedAt=Time.unscaledTime;Refresh();}return;}
   foreach(var p in Gamepad.all)if(p.buttonSouth.wasPressedThisFrame||p.startButton.wasPressedThisFrame){press[p]=Time.unscaledTime;Ctx.Log("botao no controle "+p.deviceId+" "+p.displayName+" "+p.layout+" "+p.description.interfaceName+" t="+Time.unscaledTime.ToString("0.000"));}
   if(looksOk!=Looks.Ready){looksOk=Looks.Ready;for(int i=0;i<list.Count;i++)if(list[i].Look==null||list[i].Look.All(string.IsNullOrEmpty))list[i].Look=Looks.Saved(i);Refresh();}
   if(note!=""&&Time.unscaledTime-noteAt>4){note="";Refresh();}
   bool ch=false,go=false,quit=false;int db=0;
   foreach(var p in Gamepad.all){if(Plugin.IsBot(p))continue;var e=list.FirstOrDefault(x=>x.Pad==p);
    if(p.buttonSouth.wasPressedThisFrame&&e==null&&!Twin(p)){Join(new Entry{Pad=p});ch=true;}
    if(p.buttonEast.wasPressedThisFrame){if(e!=null)list.Remove(e);else if(Humans==0)quit=true;ch=true;}
    if(p.startButton.wasPressedThisFrame){if(e==null){if(!Twin(p))Join(new Entry{Pad=p});}else go=true;ch=true;}
    if(e!=null){var v=p.dpad.ReadValue();ch|=Move(e,v.magnitude>.5f?v:p.leftStick.ReadValue());}
    if(e==null&&Humans>0)continue;
    if(p.buttonWest.wasPressedThisFrame){BotBrain.Diff++;ch=true;}
    if(p.rightShoulder.wasPressedThisFrame)db++;if(p.leftShoulder.wasPressedThisFrame)db--;}
   if(k!=null){var e=list.FirstOrDefault(x=>x.Keyboard);
    if((k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame)&&e==null&&!list.Any(x=>x.Pad!=null&&press.ContainsKey(x.Pad)&&Time.unscaledTime-press[x.Pad]<.15f)){Join(new Entry{Keyboard=true});ch=true;}
    if(k.escapeKey.wasPressedThisFrame){if(e!=null)list.Remove(e);else quit=true;ch=true;}
    if(e!=null)ch|=Move(e,new Vector2((k.rightArrowKey.isPressed?1:0)-(k.leftArrowKey.isPressed?1:0),(k.upArrowKey.isPressed?1:0)-(k.downArrowKey.isPressed?1:0)));if(k.xKey.wasPressedThisFrame){BotBrain.Diff++;ch=true;}
    if(k.equalsKey.wasPressedThisFrame||k.numpadPlusKey.wasPressedThisFrame)db++;if(k.minusKey.wasPressedThisFrame||k.numpadMinusKey.wasPressedThisFrame)db--;if(k.f5Key.wasPressedThisFrame)go=true;}
   if(db!=0){bots=Mathf.Clamp(bots+db,0,Mathf.Min(7,8-Humans));ch=true;}
   if(list.RemoveAll(x=>x.Pad!=null&&!x.Pad.added)>0)ch=true;
   if(quit){Close();return;}if(ch||note!="")Refresh();if(go)Start();}
 }
}
