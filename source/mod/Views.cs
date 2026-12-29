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
   var canvas=hud0?hud0.GetComponentInParent<Canvas>(true).rootCanvas.transform:null;Ctx.SetBaseView(cam0,canvas);Ctx.Clean();Nav.Clear();for(int k=1;k<9;k++)if(Ctx.S[k]!=null&&Ctx.S[k].Brain!=null)Ctx.S[k].Brain.NewScene();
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
  static void Quality(int n){var a=UniversalRenderPipeline.asset;if(!a)return;if(scale0<0)scale0=a.renderScale;a.renderScale=scale0*(n<2?1:n==2?.85f:n<=4?.7f:.6f);}
  static Rect[] tiles;public static Rect[] Tiles{get{return tiles;}}
  public static void Arrange(){
   if(!Ctx.On||!cam0)return;int n=1;for(int k=1;k<9;k++)if(Ctx.S[k]!=null&&!Ctx.S[k].Bot)n++;
   tiles=Layout(n);Quality(n);cam0.rect=tiles[0];if(n>1&&hud0)Fit((RectTransform)hud0.transform,tiles[0]);int i=1;
   for(int k=1;k<9;k++){var s=Ctx.S[k];if(s==null||s.Bot||!s.Cam)continue;s.Cam.rect=tiles[i];Fit(s.Hud,tiles[i]);i++;
    if(n>1){var u=s.Cam.GetComponent<UniversalAdditionalCameraData>();if(u){u.renderShadows=n<=2;u.renderPostProcessing=n<=4;}}}
   if(n>4){var u=cam0.GetComponent<UniversalAdditionalCameraData>();if(u){u.renderShadows=false;}}
   var sz=new Vector2(Screen.width,Screen.height);if(!Race.Alive||screen!=sz)Race.Build(tiles,cols,rows);screen=sz;}
  public static void Tick(){if(cam0&&tiles!=null&&(screen.x!=Screen.width||screen.y!=Screen.height||cam0.rect!=tiles[0]))Arrange();}
  static GUIStyle st;static readonly Color[] cor={new Color(1,.42f,.4f),new Color(.45f,.7f,1),new Color(1,.85f,.3f),new Color(.45f,.9f,.55f),new Color(1,.65f,.35f),new Color(.78f,.6f,1),new Color(.4f,.92f,.95f),new Color(1,.65f,.85f)};
  static void Mark(Camera c,Vector3 w,string t,Color k,float size){var q=c.WorldToScreenPoint(w);if(q.z<.5f)return;var r=c.pixelRect;if(!r.Contains(new Vector2(q.x,q.y)))return;st.fontSize=Mathf.RoundToInt(size);var b=new Rect(q.x-130,Screen.height-q.y-size*2,260,size*2.4f);
   st.normal.textColor=new Color(0,0,0,.75f);GUI.Label(new Rect(b.x+2,b.y+2,b.width,b.height),t,st);st.normal.textColor=k;GUI.Label(b,t,st);}
  // nomes dos outros em cada tela e a marca do buraco para os jogadores 2 a 8
  public static void Draw(){
   if(!Ctx.On||!cam0||tiles==null||Event.current.type!=EventType.Repaint||LoadingScreen.IsVisible||PauseMenu.IsPaused||Ctx.Seat!=0)return;
   if(st==null)st=new GUIStyle(GUI.skin.label){alignment=TextAnchor.LowerCenter,fontStyle=FontStyle.Bold,wordWrap=false,clipping=TextClipping.Overflow};
   var hole=GolfHoleManager.MainHole;bool range=SingletonBehaviour<DrivingRangeManager>.HasInstance;
   for(int v=0;v<9;v++){var s=Ctx.S[v];if(v>0&&(s==null||s.Bot))continue;var c=v==0?cam0:s.Cam;if(!c||!c.enabled)continue;float z=Mathf.Clamp(c.pixelHeight/30f,13,24);
    for(int o=0;o<9;o++){if(o==v)continue;var p=o==0?GameManager.LocalPlayerInfo:Ctx.S[o]!=null?Ctx.S[o].Info:null;if(!p||!p.Movement||!p.Movement.IsVisible)continue;float d=(p.transform.position-c.transform.position).magnitude;Mark(c,p.transform.position+Vector3.up*2.3f,(o>0&&Ctx.S[o].Bot?"Bot ":"P")+(o+1),cor[o%8],z*Mathf.Clamp(14/d+.55f,.6f,1));}
    if(v>0&&hole&&!range&&s.Info){float d=Vector3.Distance(hole.transform.position,s.Info.transform.position);Mark(c,hole.transform.position+Vector3.up*3.5f,Ctx.T("Buraco ","Hole ")+d.ToString("0")+" m",Color.white,z);}}}
  public static void Clear(){if(scale0>0&&UniversalRenderPipeline.asset){UniversalRenderPipeline.asset.renderScale=scale0;scale0=-1;}Race.Clear();cam0=null;hud0=null;tiles=null;}
 }
}
