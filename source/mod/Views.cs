using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.UI;using UnityEngine.Rendering.Universal;
namespace SbgSeats{
 // Uma camera e uma tela original do jogo para cada pessoa
 public static class Views{
  static HudManager hud0;static Camera cam0;static Vector2 screen;
  static int cols,rows; // 2 = lado a lado; 3/4 = quadrantes; vagas vazias mostram a classificacao
  public static Rect[] Layout(int n){cols=n<=1?1:n<=4?2:n<=6?3:4;rows=n<=2?1:2;var r=new Rect[n];
   for(int i=0;i<n;i++)r[i]=Cell(i);return r;}
  static Rect Cell(int i){return new Rect((float)(i%cols)/cols,1f-(i/cols+1f)/rows,1f/cols,1f/rows);}
  public static void Build(){
   cam0=Camera.main;hud0=SingletonBehaviour<HudManager>.Instance;screen=Vector2.zero;
   if(!cam0){Ctx.Log("fase sem camera principal");return;}
   var canvas=hud0?hud0.GetComponentInParent<Canvas>(true).rootCanvas.transform:null;Ctx.SetBaseView(cam0,canvas);if(hud0)foreach(var bar in hud0.GetComponentsInChildren<HoleProgressBarUi>(true))bar.maxPlayerEntryPoolSize=256; // com pouca reserva o jogo destroi icones que ainda usa
   Ctx.Clean();Nav.Clear();for(int k=1;k<9;k++)if(Ctx.S[k]!=null&&Ctx.S[k].Brain!=null)Ctx.S[k].Brain.NewScene();
   for(int k=1;k<9;k++){var o=Ctx.S[k];if(o==null)continue;if(o.Cam)UnityEngine.Object.Destroy(o.Cam.transform.parent?o.Cam.transform.parent.gameObject:o.Cam.gameObject);if(o.Hud)UnityEngine.Object.Destroy(o.Hud.parent.gameObject);if(o.CamMgr)UnityEngine.Object.Destroy(o.CamMgr);if(o.Traj)UnityEngine.Object.Destroy(o.Traj);}
   Ctx.Log("fase carregada: "+cam0.gameObject.scene.name+" hud="+(bool)hud0);
   var traj=SingletonBehaviour<SwingTrajectoryPreview>.Instance;
   for(int k=1;k<9;k++){var s=Ctx.S[k];if(s==null)continue;try{
     Ctx.Log("P"+(k+1)+": camera");var c=Ctx.Clone(cam0,null,k);foreach(var x in c.GetComponentsInChildren<Component>(true)){string n=x?x.GetType().Name:"";if(n=="AudioListener"||n=="StudioListener"||n=="FMODListener")UnityEngine.Object.DestroyImmediate(x);}
     c.tag="Untagged";c.enabled=!s.Bot;s.Cam=c;s.CamBounds=c.GetComponent<LevelBoundsTracker>();Ctx.Wake(c,k);
     var g=new GameObject("Local8 cameras P"+(k+1));Ctx.Make<GameplayCameraManager>(g,k);s.CamMgr=g;
     if(!s.Bot&&traj){var t=Ctx.Clone(traj,null,k);Ctx.Wake(t,k);s.Traj=t.gameObject;}
     Ctx.Log("P"+(k+1)+": hud");if(hud0){var h=Ctx.Clone(hud0,hud0.transform.parent,k);var hold=(RectTransform)h.transform.parent;hold.anchorMin=Vector2.zero;hold.anchorMax=Vector2.one;hold.offsetMin=hold.offsetMax=Vector2.zero;hold.SetSiblingIndex(hud0.transform.GetSiblingIndex()+1);
      s.Hud=(RectTransform)h.transform;if(s.Bot){var cg=hold.gameObject.AddComponent<CanvasGroup>();cg.alpha=0;cg.blocksRaycasts=false;}Ctx.Wake(h,k);}
     Ctx.Log("tela P"+(k+1)+" pronta"+(s.Bot?" (bot)":""));
    }catch(Exception e){Ctx.Log("ERRO tela P"+(k+1)+": "+e);}}
   Arrange();}
  static void Fit(RectTransform r,Rect v){if(!r)return;var p=r.parent as RectTransform;if(!p)return;float sc=Mathf.Clamp(Mathf.Min(v.width,v.height),.34f,1f);
   r.anchorMin=r.anchorMax=v.center;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition3D=Vector3.zero;r.sizeDelta=new Vector2(p.rect.width*v.width/sc,p.rect.height*v.height/sc);r.localScale=new Vector3(sc,sc,1);
   if(!r.GetComponent<RectMask2D>())r.gameObject.AddComponent<RectMask2D>();}
  static float scale0=-1;
  static void Quality(int n){var a=UniversalRenderPipeline.asset;if(!a)return;if(scale0<0)scale0=a.renderScale;a.renderScale=scale0*(n<2?1:n==2?.85f:n<=4?.7f:.6f);if(n>2&&shadow0<0){shadow0=a.shadowDistance;casc0=a.shadowCascadeCount;msaa0=a.msaaSampleCount;lod0=QualitySettings.lodBias;a.shadowDistance=Mathf.Min(shadow0,n>4?35:50);a.shadowCascadeCount=1;a.msaaSampleCount=1;QualitySettings.lodBias=lod0*(n>4?.5f:.65f);}}
  static float shadow0=-1,lod0;static int casc0,msaa0;
  static void Restore(){var a=UniversalRenderPipeline.asset;if(!a)return;if(scale0>0){a.renderScale=scale0;scale0=-1;}if(shadow0>=0){a.shadowDistance=shadow0;a.shadowCascadeCount=casc0;a.msaaSampleCount=msaa0;QualitySettings.lodBias=lod0;shadow0=-1;}}
  static Rect[] tiles;public static Rect[] Tiles{get{return tiles;}}
  public static void Arrange(){
   if(!Ctx.On||!cam0)return;int n=1;for(int k=1;k<9;k++)if(Ctx.S[k]!=null&&!Ctx.S[k].Bot)n++;int all=n;if(Solo)n=1;
   tiles=Layout(n);Quality(n);cam0.rect=tiles[0];if(all>1&&hud0)Fit((RectTransform)hud0.transform,tiles[0]);int i=1;
   for(int k=1;k<9;k++){var s=Ctx.S[k];if(s==null||s.Bot||!s.Cam)continue;s.Cam.enabled=!Solo;if(Solo)continue;s.Cam.rect=tiles[i];Fit(s.Hud,tiles[i]);i++;
    if(n>1){var u=s.Cam.GetComponent<UniversalAdditionalCameraData>();if(u){u.renderShadows=n<=2;u.renderPostProcessing=n<=4;}}}
   if(n>4){var u=cam0.GetComponent<UniversalAdditionalCameraData>();if(u){u.renderShadows=false;}}
   var sz=new Vector2(Screen.width,Screen.height);if(!Race.Alive||screen!=sz)Race.Build(tiles,cols,rows);screen=sz;}
  // apresentacao do mapa: uma imagem so, em tela cheia, para todos verem
  public static bool Solo;static bool Tour(){if(CourseManager.MatchState!=MatchState.HoleOverview||SingletonBehaviour<DrivingRangeManager>.HasInstance)return false;return true;}
  public static void Tick(){bool tour=Tour();if(tour!=Solo){Solo=tour;if(cam0){Race.Clear();Arrange();}}if(cam0&&tiles!=null&&(screen.x!=Screen.width||screen.y!=Screen.height||cam0.rect!=tiles[0]))Arrange();}
  static GUIStyle st;static readonly Color[] cor={new Color(1,.42f,.4f),new Color(.45f,.7f,1),new Color(1,.85f,.3f),new Color(.45f,.9f,.55f),new Color(1,.65f,.35f),new Color(.78f,.6f,1),new Color(.4f,.92f,.95f),new Color(1,.65f,.85f)};
  static void Mark(Camera c,Vector3 w,string t,Color k,float size){var q=c.WorldToScreenPoint(w);if(q.z<.5f)return;var r=c.pixelRect;if(!r.Contains(new Vector2(q.x,q.y)))return;st.fontSize=Mathf.RoundToInt(size);var b=new Rect(q.x-130,Screen.height-q.y-size*2,260,size*2.4f);
   st.normal.textColor=new Color(0,0,0,.75f);GUI.Label(new Rect(b.x+2,b.y+2,b.width,b.height),t,st);st.normal.textColor=k;GUI.Label(b,t,st);}
  // como Mark, mas gruda na borda quando o alvo esta fora da tela
  static float Edge(Camera c,Vector3 w,string t,Color k,float size,float avoid){var r=c.pixelRect;var v=c.WorldToScreenPoint(w);float m=size*4.2f;if(v.z<.5f){v.x=r.center.x*2-v.x;v.y=r.yMin+m;v.x=v.x<r.center.x?r.xMin:r.xMax;}
   float x=Mathf.Clamp(v.x,r.xMin+m,r.xMax-m),y=Mathf.Clamp(v.y,r.yMin+r.height*.2f,r.yMax-r.height*.24f);bool of=Mathf.Abs(x-v.x)>1;if(avoid>=0&&Mathf.Abs(y-avoid)<size*1.6f)y=avoid-size*1.6f;if(of)t=v.x<x?"\u25c4 "+t:t+" \u25ba";
   st.fontSize=Mathf.RoundToInt(size);var b=new Rect(x-130,Screen.height-y-size*2,260,size*2.4f);st.normal.textColor=new Color(0,0,0,.75f);GUI.Label(new Rect(b.x+2,b.y+2,b.width,b.height),t,st);st.normal.textColor=k;GUI.Label(b,t,st);return y;}
  // nomes dos outros em cada tela e a marca do buraco para os jogadores 2 a 8
  public static void Draw(){
   if(!Ctx.On||!cam0||tiles==null||Event.current.type!=EventType.Repaint||LoadingScreen.IsVisible||PauseMenu.IsPaused||Scoreboard.IsVisible||Solo||Final.On||Ctx.Seat!=0)return;
   if(st==null)st=new GUIStyle(GUI.skin.label){alignment=TextAnchor.LowerCenter,fontStyle=FontStyle.Bold,wordWrap=false,clipping=TextClipping.Overflow};
   var hole=GolfHoleManager.MainHole;bool range=SingletonBehaviour<DrivingRangeManager>.HasInstance;
   for(int v=0;v<9;v++){var s=Ctx.S[v];if(v>0&&(s==null||s.Bot))continue;var c=v==0?cam0:s.Cam;if(!c||!c.enabled)continue;float z=Mathf.Clamp(c.pixelHeight/30f,13,24);if(!range)Following(c,v,v==0?GameManager.LocalPlayerInfo:s.Info,z);
    for(int o=0;o<9;o++){if(o==v)continue;var p=o==0?GameManager.LocalPlayerInfo:Ctx.S[o]!=null?Ctx.S[o].Info:null;if(!p||!p.Movement||!p.Movement.IsVisible)continue;float d=(p.transform.position-c.transform.position).magnitude;Mark(c,p.transform.position+Vector3.up*2.3f,(o>0&&Ctx.S[o].Bot?"Bot ":"P")+(o+1),cor[o%8],z*Mathf.Clamp(14/d+.55f,.6f,1));}
    if(v>0&&s.Info&&!range&&CourseManager.MatchState>=MatchState.Ongoing&&CourseManager.MatchState!=MatchState.Ended&&s.Info.AsGolfer&&!s.Info.AsGolfer.IsMatchResolved){float hy=-1;if(hole){float d=Vector3.Distance(hole.transform.position,s.Info.transform.position);hy=Edge(c,hole.transform.position+Vector3.up*3.5f,Ctx.T("Buraco ","Hole ")+d.ToString("0")+" m",Color.white,z,-1);}
     if(s.Info.AsGolfer&&s.Info.AsGolfer.OwnBall&&s.Info.Movement&&s.Info.Movement.IsVisible){var b=s.Info.AsGolfer.OwnBall.transform.position;float d=Vector3.Distance(b,s.Info.transform.position);if(d>3)Edge(c,b+Vector3.up*1.2f,Ctx.T("Sua bola ","Your ball ")+d.ToString("0")+" m"+(b.y-s.Info.transform.position.y>3&&d<40?Ctx.T(" (em cima)"," (above)"):"") ,cor[v%8],z,hy);}}}}
  // depois de terminar: acompanha os outros. LB/RB (ou setas) trocam, e o mod confere se a camera trocou mesmo
  static readonly int[] ask=new int[9],askF=new int[9];static readonly Transform[] askT=new Transform[9];
  public static void Watch(){for(int v=1;v<9;v++){var s=Ctx.S[v];if(s==null||s.Bot||!s.Info||!s.Info.AsSpectator||!s.Info.AsSpectator.IsSpectating||s.Devices==null){ask[v]=0;continue;}var w=s.Info.AsSpectator;int d=0;
    foreach(var x in s.Devices){var g=x as UnityEngine.InputSystem.Gamepad;if(g!=null){if(g.rightShoulder.wasPressedThisFrame)d=1;else if(g.leftShoulder.wasPressedThisFrame)d=-1;}var k=x as UnityEngine.InputSystem.Keyboard;if(k!=null){if(k.rightArrowKey.wasPressedThisFrame)d=1;else if(k.leftArrowKey.wasPressedThisFrame)d=-1;}}
    if(d!=0&&ask[v]==0){ask[v]=d;askF[v]=Time.frameCount;askT[v]=w.Target;}else if(ask[v]!=0&&Time.frameCount-askF[v]>=3){d=ask[v];ask[v]=0;if(w.Target!=askT[v]){Ctx.Once("P"+(v+1)+" trocou de camera pelo jogo");continue;}int p=Ctx.EnterSeat(v);try{if(w.CanCycleTarget()){if(d>0)w.CycleNextTarget(false);else w.CyclePreviousTarget(false);Ctx.Once("P"+(v+1)+" trocou de camera pelo mod: "+(w.Target!=askT[v]));}}catch(Exception e){Ctx.Once("acompanhar: "+e);}finally{Ctx.Exit(p);}}}}
  static void Following(Camera c,int v,PlayerInfo me,float z){if(!me||!me.AsSpectator||!me.AsSpectator.IsSpectating)return;var t=me.AsSpectator.TargetPlayer;string n="";for(int o=0;o<9;o++){var p=o==0?GameManager.LocalPlayerInfo:Ctx.S[o]!=null?Ctx.S[o].Info:null;if(p&&p==t)n=(o>0&&Ctx.S[o].Bot?"Bot ":"P")+(o+1);}if(n=="")return;
   var r=c.pixelRect;bool k=v>0&&Ctx.S[v].Devices!=null&&Ctx.S[v].Devices.Length>0&&Ctx.S[v].Devices[0] is UnityEngine.InputSystem.Keyboard;string s=Ctx.T("Assistindo: ","Watching: ")+n+(v==0?"":k?"\n\u25c4  \u25ba":"\nLB \u25c4   \u25ba RB");st.fontSize=Mathf.RoundToInt(z*1.15f);var b=new Rect(r.center.x-300,Screen.height-r.yMin-r.height*(v==0?.17f:.05f)-z*4,600,z*4);
   st.normal.textColor=new Color(0,0,0,.8f);GUI.Label(new Rect(b.x+2,b.y+2,b.width,b.height),s,st);st.normal.textColor=Color.white;GUI.Label(b,s,st);}
  public static void Clear(){if(scale0>0||shadow0>=0)Restore();Race.Clear();Solo=false;cam0=null;hud0=null;tiles=null;}
 }
}
