using System;using System.Collections.Generic;using System.Linq;using TMPro;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.UI;
namespace SbgSeats{
 // Votacao em duas etapas: area e dificuldade. Os mapas saem sorteados dentro do que ganhou.
 public sealed class Vote{
  sealed class Opt{public string T,D="";public Sprite S;public Color C=new Color(.16f,.3f,.45f);public List<HoleData> H;}
  sealed class Card{public RectTransform R,P;public Image F,I;public TMP_Text N;}
#if TESTE
  public static string[] Force;
#endif
  readonly GameObject root;readonly List<Lobby.Entry> who;readonly int bots;readonly List<HoleData> pool;readonly List<Opt> opt=new List<Opt>();readonly List<Card> cards=new List<Card>();readonly RectTransform cv;
  readonly TMP_Text title,foot;readonly Image[] mark;readonly TMP_Text[] markT;readonly int[] sel;readonly bool[] ok;readonly float[] rep,repY;
  static int count=3;static readonly int[] Sizes={1,3,5,9};float firstAt=-1,spinAt=-1,endAt=-1,nextHop,hop,openAt;int spin,win=-1,stage,cols;List<int> cast;Opt area;HoleData[] res;float cw,ch;
  public int Stage{get{return spinAt>=0||win>=0?-1:stage;}}public HoleData[] Result{get{return res;}}
  public static List<HoleData> Pool(){var l=new List<HoleData>();try{foreach(var h in GameManager.AllCourses.allHoles)if(h&&h.Difficulty!=HoleData.DifficultyLevel.None)l.Add(h);}catch(Exception e){Ctx.Once("mapas: "+e.Message);}return l;}
  static string Loc(UnityEngine.Localization.LocalizedString l,string f){try{var s=l.GetLocalizedString();if(!string.IsNullOrEmpty(s))return s;}catch{}return f;}
  public static string Name(HoleData h){return Loc(h.GetLocalizedName(),h.name);}
  static string[] Lv{get{return new[]{Ctx.T("Fácil","Easy"),Ctx.T("Médio","Medium"),Ctx.T("Difícil","Hard")};}}static readonly Color[] LC={new Color(.2f,.62f,.3f),new Color(.85f,.58f,.12f),new Color(.78f,.22f,.22f)};
  static int L(HoleData h){return Mathf.Clamp((int)h.Difficulty,0,2);}
  public static Sprite Shot(HoleData h){Sprite s=h.ScreenshotsThumbnail!=null?h.ScreenshotsThumbnail.FirstOrDefault(x=>x):null;return s?s:h.ParentCourse?h.ParentCourse.MenuBackground:null;}
  static Sprite AnyShot(List<HoleData> l){return Shot(l[UnityEngine.Random.Range(0,l.Count)]);}
  static string Qt(int n){if(!Ctx.Pt&&!Ctx.Cod.StartsWith("en"))return Ctx.T("Mapas: ","Maps: ")+n;return n==1?Ctx.T("1 mapa","1 map"):n+Ctx.T(" mapas"," maps");}
  public Vote(Transform p,List<Lobby.Entry> l,int b,List<HoleData> all){
   who=l;bots=b;pool=all;sel=new int[l.Count];ok=new bool[l.Count];rep=new float[l.Count];repY=new float[l.Count];
   root=new GameObject("votacao",typeof(RectTransform));cv=(RectTransform)root.transform;cv.SetParent(p,false);cv.anchorMin=cv.anchorMax=cv.pivot=new Vector2(.5f,.5f);cv.sizeDelta=new Vector2(1920,1080);
   title=Lobby.Txt(cv,"",110,50,1700,110,76,Color.white,TextAlignmentOptions.Left);foot=Lobby.Txt(cv,"",110,930,1700,110,34,Color.white,TextAlignmentOptions.Left);
   mark=new Image[l.Count+b];markT=new TMP_Text[l.Count+b];for(int i=0;i<mark.Length;i++){var r=Lobby.Box("voto",cv,0,0,58,40);mark[i]=Lobby.Fill(r,Lobby.Cor(i));Lobby.Skin(mark[i]);markT[i]=Lobby.Txt(r,i<l.Count?"P"+(i+1):"Bot",0,0,58,40,i<l.Count?26:20,Color.white,TextAlignmentOptions.Center);}
   Areas();}
  public void Dispose(){if(root)UnityEngine.Object.Destroy(root);}
  void Areas(){stage=0;area=null;opt.Clear();foreach(var g in pool.Where(x=>x.ParentCourse).GroupBy(x=>x.ParentCourse).OrderBy(x=>x.Key.MenuOrder)){var h=g.ToList();opt.Add(new Opt{T=Loc(g.Key.LocalizedName,g.Key.name),D=Qt(h.Count),H=h,S=AnyShot(h)});}
   if(opt.Count>11)opt.RemoveRange(11,opt.Count-11);opt.Add(new Opt{T=Ctx.T("Todas as áreas","All areas"),D=Qt(pool.Count),H=pool,S=AnyShot(pool)});Ctx.Log("areas: "+string.Join(", ",opt.Select(x=>x.T+"="+x.H.Count)));Show();}
  void Levels(){stage=1;opt.Clear();for(int i=0;i<3;i++){var h=area.H.Where(x=>L(x)==i).ToList();if(h.Count>0)opt.Add(new Opt{T=Lv[i],D=Qt(h.Count),H=h,S=AnyShot(h),C=LC[i]});}opt.Add(new Opt{T=Ctx.T("Misturado","Mixed"),D=Ctx.T("Fácil, médio e difícil","Easy, medium and hard"),H=area.H,S=AnyShot(area.H)});Show();}
  void Draw3(List<HoleData> from){stage=2;var l=new List<HoleData>();foreach(var g in new[]{from,area.H,pool}){var c=g.Where(x=>!l.Contains(x)).ToList();while(l.Count<count&&c.Count>0){int k=UnityEngine.Random.Range(0,c.Count);l.Add(c[k]);c.RemoveAt(k);}}
#if TESTE
   if(Force!=null){var fl=pool.Where(x=>Force.Contains(x.name)).ToList();if(fl.Count>0)l=fl;}
#endif
   res=l.OrderBy(x=>L(x)).ToArray();opt.Clear();foreach(var h in res)opt.Add(new Opt{T=Name(h),D=Lv[L(h)],S=Shot(h),C=LC[L(h)]});Show();endAt=Time.unscaledTime+3.2f;}
  void Show(){
   foreach(var c in cards)UnityEngine.Object.Destroy(c.R.gameObject);cards.Clear();int n=opt.Count;cols=n<=4?n:n<=6?3:n<=8?4:n<=10?5:6;int rows=(n+cols-1)/cols;float gap=24;cw=Mathf.Min(404,(1700-gap*(cols-1))/cols);ch=rows==1?500:340;float x0=110+(1700-(cw*cols+gap*(cols-1)))/2;
   for(int i=0;i<n;i++){var c=new Card();c.R=Lobby.Box("cartao",cv,0,0,cw,ch);c.R.pivot=new Vector2(.5f,.5f);c.R.anchoredPosition=new Vector2(x0+(i%cols)*(cw+gap)+cw/2,-((rows==1?230:180)+(i/cols)*(ch+gap)+ch/2));c.F=Lobby.Fill(c.R,Color.white);Lobby.Skin(c.F);
    float ph=ch-(rows==1?200:158);c.P=Lobby.Box("foto",c.R,14,14,cw-28,ph);c.I=Lobby.Fill(c.P,opt[i].S?Color.white:opt[i].C);c.I.sprite=opt[i].S;c.N=Lobby.Txt(c.R,opt[i].T+"\n<size=68%>"+opt[i].D+"</size>",12,ph+18,cw-24,88,32,Color.white,TextAlignmentOptions.Center);c.N.enableAutoSizing=true;c.N.fontSizeMin=16;c.N.fontSizeMax=34;cards.Add(c);}
   foreach(var m in mark)m.transform.SetAsLastSibling();for(int i=0;i<ok.Length;i++){ok[i]=false;sel[i]=0;}firstAt=spinAt=endAt=-1;win=-1;cast=null;openAt=Time.unscaledTime;Draw();}
  void Draw(){
   title.text=stage==0?Ctx.T("Vote na área","Vote for the area"):stage==1?area.T+Ctx.T(": vote na dificuldade",": vote for the difficulty"):Ctx.T("Mapas sorteados","Maps drawn");var n=new int[cards.Count];
   for(int i=0;i<cards.Count;i++){bool hot=spinAt>=0&&spin==i;cards[i].F.color=win==i?new Color(1,.8f,.15f):hot?Color.white:stage>0?opt[i].C:new Color(.2f,.42f,.62f);cards[i].N.color=hot&&win!=i||win==i?new Color(.1f,.15f,.25f):Color.white;cards[i].R.localScale=Vector3.one*(win==i?1.05f:hot?1.03f:1);}
   int per=Mathf.Max(1,(int)((cw-24)/62));
   for(int i=0;i<mark.Length;i++){int k=stage==2?-1:i<who.Count?sel[i]:cast!=null?cast[i]:-1;mark[i].gameObject.SetActive(k>=0);if(k<0)continue;int q=n[k]++;var r=(RectTransform)mark[i].transform;var c=cards[k].R.anchoredPosition;r.anchoredPosition=new Vector2(c.x-cw/2+14+(q%per)*62,c.y-ch/2+48+(q/per)*42);bool v=i>=who.Count||ok[i];var col=i<who.Count?Lobby.Cor(i):new Color(.36f,.42f,.5f);col.a=v?1:.5f;mark[i].color=col;markT[i].alpha=v?1:.7f;}
   float left=firstAt<0?0:Mathf.Max(0,20-(Time.unscaledTime-firstAt));
   foot.text=stage==2?Ctx.T("Preparando a partida...","Setting up the match..."):win>=0?Ctx.T("Escolhido: ","Picked: ")+opt[win].T:spinAt>=0?Ctx.T("Sorteando entre os votos...","Drawing from the votes..."):(Ctx.Pt||Ctx.Cod.StartsWith("en")?Ctx.T("Partida com ","Match with "):Ctx.T("Partida: ","Match: "))+Qt(count)+Ctx.T("  (LB/RB ou -/+ muda)     Direcional: escolher     A ou Enter: votar     B ou Esc: voltar","  (LB/RB or -/+ to change)     D-pad: choose     A or Enter: vote     B or Esc: back")+(firstAt>=0?Ctx.T("\nFecha em ","\nCloses in ")+Mathf.CeilToInt(left)+" s":"");}
  // 0 = segue, 1 = pronto, -1 = voltar
  public int Tick(){
   float t=Time.unscaledTime;
   if(stage==2)return t>endAt?1:0;
   if(win>=0){if(t>endAt){var o=opt[win];if(stage==0){area=o;Levels();}else Draw3(o.H);}return 0;}
   if(spinAt>=0){if(t>=nextHop){hop*=1.13f;nextHop=t+hop;spin=cast[UnityEngine.Random.Range(0,cast.Count)];Draw();if(t-spinAt>1.7f||cast.All(x=>x==cast[0])){win=spin;endAt=t+1.1f;Draw();}}return 0;}
   if(t-openAt<.3f)return 0;int back=0,size=0,n=opt.Count;
   for(int i=0;i<who.Count;i++){var e=who[i];int mv=0,my=0;bool a=false,b=false;
    if(e.Pad!=null){var p=e.Pad;if(!p.added){ok[i]=true;continue;}var s=p.leftStick.ReadValue();if(p.dpad.left.wasPressedThisFrame)mv=-1;else if(p.dpad.right.wasPressedThisFrame)mv=1;else if(Mathf.Abs(s.x)>.55f){if(t>rep[i]){mv=s.x>0?1:-1;rep[i]=t+.28f;}}else rep[i]=0;
     if(p.dpad.up.wasPressedThisFrame)my=-1;else if(p.dpad.down.wasPressedThisFrame)my=1;else if(Mathf.Abs(s.y)>.6f&&Mathf.Abs(s.x)<.5f){if(t>repY[i]){my=s.y>0?-1:1;repY[i]=t+.3f;}}else repY[i]=0;
     a=p.buttonSouth.wasPressedThisFrame;b=p.buttonEast.wasPressedThisFrame;if(p.rightShoulder.wasPressedThisFrame)size++;if(p.leftShoulder.wasPressedThisFrame)size--;}
    else{var k=Keyboard.current;if(k==null)continue;if(k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame)mv=-1;if(k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame)mv=1;if(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame)my=-1;if(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame)my=1;a=k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame;b=k.escapeKey.wasPressedThisFrame;if(k.equalsKey.wasPressedThisFrame||k.numpadPlusKey.wasPressedThisFrame)size++;if(k.minusKey.wasPressedThisFrame||k.numpadMinusKey.wasPressedThisFrame)size--;}
    if(!ok[i]){if(mv!=0)sel[i]=(sel[i]+mv+n)%n;if(my!=0&&n>cols){int q=sel[i]+my*cols;if(q>=0&&q<n)sel[i]=q;else if(my>0&&sel[i]/cols<(n-1)/cols)sel[i]=n-1;}}
    if(a&&!ok[i]){ok[i]=true;if(firstAt<0)firstAt=t;}if(b){if(ok[i])ok[i]=false;else back++;}}
   if(size!=0){int q=Array.IndexOf(Sizes,count);count=Sizes[Mathf.Clamp(q+(size>0?1:-1),0,Sizes.Length-1)];}
   if(ok.All(x=>!x))firstAt=-1;if(back>0&&ok.All(x=>!x)){if(stage==0)return -1;Areas();return 0;}
   if(ok.All(x=>x)||(firstAt>=0&&t-firstAt>20)){cast=new List<int>();for(int i=0;i<who.Count;i++){cast.Add(sel[i]);ok[i]=true;}for(int i=0;i<bots;i++)cast.Add(UnityEngine.Random.Range(0,n));spinAt=t;hop=.06f;nextHop=t;}
   Draw();return 0;}
 }
}
