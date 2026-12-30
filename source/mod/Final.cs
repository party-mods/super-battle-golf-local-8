using System.Collections.Generic;using System.Linq;using TMPro;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.UI;
namespace SbgSeats{
 // Classificacao final, com podio, quando a partida acaba
 public static class Final{
  public sealed class Row{public int Seat,Score,Strokes,Ko,Down,Items,Fin;public float Chip;public bool Bot;}
  static List<Row> last;static GameObject root;static float at;static bool saw;public static bool On{get{return root;}}
  public static bool Second{get{return second&&root;}}
  public static void Clear(){second=false;if(root)Object.Destroy(root);root=null;last=null;saw=false;}
  public static void Take(){var l=new List<Row>();for(int i=0;i<9;i++){var p=i==0?GameManager.LocalPlayerInfo:Ctx.S[i]!=null?Ctx.S[i].Info:null;CourseManager.PlayerState st;if(!p||!CourseManager.TryGetPlayerState(p,out st))continue;l.Add(new Row{Seat=i,Score=st.courseScore,Strokes=st.courseStrokes,Ko=st.courseKnockouts,Down=st.courseKnockedOut,Items=st.itemPickups,Fin=st.finishes,Chip=st.longestChipIn,Bot=i>0&&Ctx.S[i].Bot});}
   if(l.Count>1){last=l;saw=true;}}
  static string Nm(Row r){return (r.Bot?"Bot ":Ctx.T("Jogador ","Player "))+(r.Seat+1);}
  static string St(Row r){if(!Ctx.Pt&&!Ctx.Cod.StartsWith("en"))return Ctx.T("Tacadas: ","Strokes: ")+r.Strokes;return r.Strokes+Ctx.T(r.Strokes==1?" tacada":" tacadas",r.Strokes==1?" stroke":" strokes");}
  static List<Stats.Award> prizes;static bool second;
  static RectTransform Base(){
   root=new GameObject("Local8 final",typeof(Canvas),typeof(CanvasScaler));var cv=root.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=32000;var sc=root.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=1;
   var b=(RectTransform)new GameObject("fundo",typeof(RectTransform)).transform;b.SetParent(root.transform,false);b.anchorMin=Vector2.zero;b.anchorMax=Vector2.one;b.offsetMin=b.offsetMax=Vector2.zero;Lobby.Fill(b,new Color(.05f,.14f,.24f,1));
   var c=(RectTransform)new GameObject("meio",typeof(RectTransform)).transform;c.SetParent(root.transform,false);c.anchorMin=c.anchorMax=c.pivot=new Vector2(.5f,.5f);c.sizeDelta=new Vector2(1920,1080);return c;}
  static void Prizes(){Object.Destroy(root);second=true;var c=Base();at=Time.unscaledTime;Lobby.Txt(c,Ctx.T("Prêmios","Awards"),110,50,1700,110,80,Color.white,TextAlignmentOptions.Center);
   int n=prizes.Count,cols=n<=3?n:n==4?2:3,rows=(n+cols-1)/cols;float w=540,h=340,g=30,x0=960-(cols*w+(cols-1)*g)/2,y0=rows==1?370:200;
   for(int i=0;i<n;i++){var a=prizes[i];int inRow=i/cols==rows-1?n-(rows-1)*cols:cols;float x=x0+(cols-inRow)*(w+g)/2+(i%cols)*(w+g),y=y0+(i/cols)*(h+g);var box=Lobby.Box("premio",c,x,y,w,h);Lobby.Skin(Lobby.Fill(box,new Color(.12f,.27f,.42f)));
    var t=Lobby.Txt(box,a.T,24,20,w-48,60,38,new Color(1,.86f,.35f),TextAlignmentOptions.Center);t.enableAutoSizing=true;t.fontSizeMin=20;t.fontSizeMax=38;Lobby.Txt(box,a.V,24,84,w-48,140,100,Color.white,TextAlignmentOptions.Center);
    var chip=Lobby.Box("dono",box,70,240,w-140,72);Lobby.Skin(Lobby.Fill(chip,Lobby.Cor(a.Seat)));var r=last.First(q=>q.Seat==a.Seat);Lobby.Txt(chip,Nm(r),0,8,w-140,56,40,Color.white,TextAlignmentOptions.Center);}
   Lobby.Txt(c,Ctx.T("A ou Enter: jogar de novo     B ou Esc: voltar ao menu","A or Enter: play again     B or Esc: back to the menu"),110,985,1700,60,34,new Color(1,.86f,.35f),TextAlignmentOptions.Center);}
  static void Build(){
   second=false;try{prizes=Stats.Make(last);}catch(System.Exception e){prizes=new List<Stats.Award>();Ctx.Once("premios: "+e);}Stats.Reset();var c=Base();
   Lobby.Txt(c,Ctx.T("Classificação final","Final standings"),110,50,1700,110,80,Color.white,TextAlignmentOptions.Center);
   var l=last.OrderByDescending(x=>x.Score).ThenBy(x=>x.Strokes).ToList();int[] place={1,0,2};float[] hh={330,430,250};bool rest=l.Count>3;float x0=rest?120:460;
   for(int k=0;k<3;k++){int i=place[k];if(i>=l.Count)continue;var r=l[i];float w=320,x=x0+k*(w+20),h=hh[k],y=930-h;var box=Lobby.Box("degrau",c,x,y,w,h);Lobby.Skin(Lobby.Fill(box,Lobby.Cor(r.Seat)));
    Lobby.Txt(box,(i+1)+"\u00ba",0,16,w,130,110,Color.white,TextAlignmentOptions.Center);Lobby.Txt(box,r.Score+" pts",0,h-100,w,60,44,Color.white,TextAlignmentOptions.Center);Lobby.Txt(c,Nm(r)+"\n<size=65%>"+St(r)+"</size>",x,y-120,w,110,46,Color.white,TextAlignmentOptions.Center);}
   for(int i=3;i<l.Count;i++){var r=l[i];float y=250+(i-3)*112;var box=Lobby.Box("linha",c,1200,y,620,96);Lobby.Skin(Lobby.Fill(box,new Color(.12f,.27f,.42f)));var chip=Lobby.Box("cor",box,16,16,84,64);Lobby.Skin(Lobby.Fill(chip,Lobby.Cor(r.Seat)));Lobby.Txt(chip,(i+1)+"\u00ba",0,8,84,50,36,Color.white,TextAlignmentOptions.Center);
    Lobby.Txt(box,Nm(r),120,22,260,54,38,Color.white,TextAlignmentOptions.Left);Lobby.Txt(box,r.Score+" pts\n<size=60%>"+St(r)+"</size>",380,8,220,84,36,Color.white,TextAlignmentOptions.Right);}
   Lobby.Txt(c,prizes.Count>0?Ctx.T("A ou Enter: ver os prêmios     B ou Esc: voltar ao menu","A or Enter: see the awards     B or Esc: back to the menu"):Ctx.T("A ou Enter: jogar de novo     B ou Esc: voltar ao menu","A or Enter: play again     B or Esc: back to the menu"),110,985,1700,60,34,new Color(1,.86f,.35f),TextAlignmentOptions.Center);at=Time.unscaledTime;Ctx.Log("classificacao final: "+string.Join(", ",l.Select(r=>Nm(r)+" "+r.Score)));}
  public static void Tick(){
   if(!root){if(saw&&last!=null&&SingletonBehaviour<DrivingRangeManager>.HasInstance&&!LoadingScreen.IsVisible&&!Cover.On){saw=false;Build();}else if(saw&&CourseManager.MatchState==MatchState.HoleOverview){saw=false;}return;}
   if(!SingletonBehaviour<DrivingRangeManager>.HasInstance){Clear();return;}float t=Time.unscaledTime-at;if(t<1.5f)return;bool ok=t>45,back=false;
#if TESTE
   ok|=t>4;
#endif
   foreach(var p in Gamepad.all){ok|=p.buttonSouth.wasPressedThisFrame||p.startButton.wasPressedThisFrame;back|=p.buttonEast.wasPressedThisFrame;}var k=Keyboard.current;if(k!=null){ok|=k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame;back|=k.escapeKey.wasPressedThisFrame;}
   if(back){Clear();GameManager.ExitToMainMenu(false,true);}else if(ok){if(!second&&prizes!=null&&prizes.Count>0)Prizes();else{Clear();Lobby.Again=true;GameManager.ExitToMainMenu(false,true);}}}
 }
}
