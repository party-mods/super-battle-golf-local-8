using System.Linq;using TMPro;using UnityEngine;using UnityEngine.UI;
namespace SbgSeats{
 // Tapa o campo de treino enquanto o jogo prepara a sala, para ir da votacao direto ao mapa
 public static class Cover{
  static GameObject root;static float at;static TMP_Text dots;public static bool On{get{return root;}}
  public static void Show(HoleData[] holes){Hide();at=Time.unscaledTime;
   root=new GameObject("Local8 carregando",typeof(Canvas),typeof(CanvasScaler));Object.DontDestroyOnLoad(root);var cv=root.GetComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=32001;var sc=root.GetComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=1;
   var b=(RectTransform)new GameObject("fundo",typeof(RectTransform)).transform;b.SetParent(root.transform,false);b.anchorMin=Vector2.zero;b.anchorMax=Vector2.one;b.offsetMin=b.offsetMax=Vector2.zero;Lobby.Fill(b,new Color(.05f,.14f,.24f,1));
   var c=(RectTransform)new GameObject("meio",typeof(RectTransform)).transform;c.SetParent(root.transform,false);c.anchorMin=c.anchorMax=c.pivot=new Vector2(.5f,.5f);c.sizeDelta=new Vector2(1920,1080);
   var h=holes!=null&&holes.Length>0?holes[0]:null;Sprite s=h?Vote.Shot(h):null;if(s){var f=Lobby.Box("moldura",c,510,170,900,640);Lobby.Skin(Lobby.Fill(f,Color.white));Lobby.Fill(Lobby.Box("foto",f,18,18,864,604),Color.white).sprite=s;}
   Lobby.Txt(c,h?Vote.Name(h):Ctx.T("JOGO LOCAL","LOCAL GAME"),110,830,1700,100,68,Color.white,TextAlignmentOptions.Center);dots=Lobby.Txt(c,Ctx.T("Carregando","Loading"),110,930,1700,60,36,new Color(1,.86f,.35f),TextAlignmentOptions.Center);}
  public static void Hide(){if(root)Object.Destroy(root);root=null;}
  public static void Tick(){if(!root)return;float t=Time.unscaledTime-at;dots.text=Ctx.T("Carregando","Loading")+new string('.',(int)(t*2)%4);
   bool map=Mirror.NetworkServer.active&&!SingletonBehaviour<MainMenu>.HasInstance&&!SingletonBehaviour<DrivingRangeManager>.HasInstance&&CourseManager.MatchState>=MatchState.HoleOverview;
   if(t>60||(t>3&&map&&!LoadingScreen.IsVisible))Hide();}
 }
}
