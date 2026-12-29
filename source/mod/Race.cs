using System;using System.Collections.Generic;using System.Linq;using TMPro;using UnityEngine;using UnityEngine.UI;
namespace SbgSeats{
 // Posicao na corrida e classificacao, com a fonte do proprio jogo
 public static class Race{
  sealed class Tile{public int Seat;public TMP_Text Place;public int Shown=-1;public float Pop;}
  static GameObject root;static readonly List<Tile> tiles=new List<Tile>();static TMP_Text board;static float next;
  static readonly Color[] medal={new Color(1,.82f,.2f),new Color(.82f,.88f,.95f),new Color(.9f,.58f,.3f)};
  public static bool Alive{get{return root;}}
  static string ord;static string Ord{get{if(ord==null){var f=tiles.Count>0?tiles[0].Place.font:null;ord=f&&f.HasCharacter((char)0xBA,true)?"\u00ba":f&&f.HasCharacter((char)0xB0,true)?"\u00b0":"";}return ord;}}
  static Color Of(int i){return Lobby.Cor(i);}
  public static void Clear(){if(root)UnityEngine.Object.Destroy(root);root=null;tiles.Clear();board=null;}
  static RectTransform R(string n,Transform p,Rect v){var g=new GameObject(n,typeof(RectTransform));var r=(RectTransform)g.transform;r.SetParent(p,false);r.anchorMin=v.min;r.anchorMax=v.max;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
  static TMP_Text T(Transform p,Vector2 anc,Vector2 pos,Vector2 size,float fs,TextAlignmentOptions al){var g=new GameObject("texto",typeof(RectTransform));var r=(RectTransform)g.transform;r.SetParent(p,false);r.anchorMin=r.anchorMax=r.pivot=anc;r.anchoredPosition=pos;r.sizeDelta=size;var t=g.AddComponent<TextMeshProUGUI>();Lobby.Font(t);t.fontSize=fs;t.alignment=al;t.raycastTarget=false;t.fontStyle=FontStyles.Bold;t.enableWordWrapping=false;return t;}
  static void Bar(Transform p,Rect v,bool vert){var r=R("divisa",p,v);if(vert){r.offsetMin=new Vector2(-3,0);r.offsetMax=new Vector2(3,0);}else{r.offsetMin=new Vector2(0,-3);r.offsetMax=new Vector2(0,3);}var i=r.gameObject.AddComponent<Image>();i.color=Color.black;i.raycastTarget=false;}
  public static void Build(Rect[] v,int cols,int rows){
   Clear();if(v.Length<1)return;root=new GameObject("Local8 corrida",typeof(Canvas),typeof(CanvasScaler));var c=root.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=-5;var s=root.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);s.matchWidthOrHeight=1;
   var h=SingletonBehaviour<HudManager>.Instance;if(h){var hc=h.GetComponentInParent<Canvas>(true);if(hc)c.sortingOrder=hc.rootCanvas.sortingOrder-1;}
   for(int i=1;i<cols;i++)Bar(root.transform,new Rect((float)i/cols,0,0,1),true);for(int i=1;i<rows;i++)Bar(root.transform,new Rect(0,(float)i/rows,1,0),false);
   int n=0;for(int k=0;k<9&&n<v.Length;k++){if(k>0&&(Ctx.S[k]==null||Ctx.S[k].Bot))continue;var r=R("P"+(k+1),root.transform,v[n]);float z=Mathf.Clamp(Mathf.Min(v[n].width,v[n].height)*1.7f,.55f,1);
    if(v.Length>1){var chip=new GameObject("cor",typeof(RectTransform),typeof(Image));var cr=(RectTransform)chip.transform;cr.SetParent(r,false);cr.anchorMin=cr.anchorMax=cr.pivot=new Vector2(0,1);cr.anchoredPosition=new Vector2(12,-12);cr.sizeDelta=new Vector2(84*z,52*z);var im=chip.GetComponent<Image>();im.color=Of(k);im.raycastTarget=false;Lobby.Skin(im);
     var t=T(cr,new Vector2(.5f,.5f),Vector2.zero,cr.sizeDelta,36*z,TextAlignmentOptions.Center);t.text="P"+(k+1);t.color=Color.white;}
    var pl=T(r,new Vector2(0,1),new Vector2(v.Length>1?18+92*z:18,-2),new Vector2(260*z,96*z),78*z,TextAlignmentOptions.TopLeft);pl.text="";tiles.Add(new Tile{Seat=k,Place=pl});n++;}
   if(v.Length<cols*rows){int i=v.Length;var q=R("classificacao",root.transform,new Rect((float)(i%cols)/cols,1f-(i/cols+1f)/rows,(float)(cols*rows-i)/cols,1f/rows));var bg=q.gameObject.AddComponent<Image>();bg.color=new Color(.05f,.12f,.2f,1);bg.raycastTarget=false;
    board=T(q,new Vector2(.5f,.5f),Vector2.zero,new Vector2(560,500),cols>2?30:38,TextAlignmentOptions.Center);board.color=Color.white;}}
  static PlayerInfo Info(int i){return i==0?GameManager.LocalPlayerInfo:Ctx.S[i]!=null?Ctx.S[i].Info:null;}
  sealed class Row{public int Seat;public bool Done;public float Dist;public int Strokes,Score;}
  static readonly Dictionary<int,int> doneOrder=new Dictionary<int,int>();
  public static void Tick(){
   if(!root)return;bool range=SingletonBehaviour<DrivingRangeManager>.HasInstance;bool show=!LoadingScreen.IsVisible;if(root.activeSelf!=show)root.SetActive(show);if(!show){doneOrder.Clear();return;}
   foreach(var t in tiles)if(t.Pop>0){t.Pop=Mathf.Max(0,t.Pop-Time.unscaledDeltaTime*3);t.Place.transform.localScale=Vector3.one*(1+.35f*t.Pop);}
   if(Time.unscaledTime<next)return;next=Time.unscaledTime+.25f;var hole=GolfHoleManager.MainHole;
   if(range||!hole){foreach(var t in tiles){t.Place.text="";t.Shown=-1;}if(board)board.text=Ctx.T("Campo de treino","Driving range");doneOrder.Clear();return;}
   var l=new List<Row>();for(int i=0;i<9;i++){var p=Info(i);if(!p||!p.AsGolfer)continue;var b=p.AsGolfer.OwnBall;var w=new Row{Seat=i,Done=p.AsGolfer.MatchResolution==PlayerMatchResolution.Scored,Dist=b?Vector3.Distance(b.transform.position,hole.transform.position):9999};
    CourseManager.PlayerState st;if(CourseManager.TryGetPlayerState(p,out st)){w.Strokes=st.courseStrokes;w.Score=st.courseScore;}if(w.Done&&!doneOrder.ContainsKey(i))doneOrder[i]=doneOrder.Count;l.Add(w);}
   l=l.OrderBy(x=>x.Done?0:1).ThenBy(x=>x.Done&&doneOrder.ContainsKey(x.Seat)?doneOrder[x.Seat]:0).ThenBy(x=>x.Dist).ToList();
   foreach(var t in tiles){int k=l.FindIndex(x=>x.Seat==t.Seat);if(k<0||l.Count<2){t.Place.text="";continue;}if(k!=t.Shown){if(t.Shown>=0)t.Pop=1;t.Shown=k;t.Place.text=(k+1)+Ord;t.Place.color=k<3?medal[k]:Color.white;}}
   if(board){string s=Ctx.T("CLASSIFICA\u00c7\u00c3O\n","STANDINGS\n");for(int i=0;i<l.Count;i++){var x=l[i];s+="\n<color=#"+ColorUtility.ToHtmlStringRGB(Of(x.Seat))+">"+(i+1)+Ord+"  "+(x.Seat>0&&Ctx.S[x.Seat].Bot?"Bot ":"P")+(x.Seat+1)+"</color>   "+(x.Done?Ctx.T("no buraco","in the hole"):x.Dist.ToString("0")+" m")+"   "+x.Score+" pts";}board.text=s;}}
 }
}
