using System;using System.Collections;using System.Collections.Generic;using System.Linq;using BepInEx;using Cysharp.Threading.Tasks;using Mirror;using UnityEngine;using UnityEngine.EventSystems;using UnityEngine.InputSystem;using UnityEngine.InputSystem.UI;using UnityEngine.InputSystem.Utilities;using UnityEngine.SceneManagement;
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
namespace SbgSeats{
 [BepInPlugin("local8.sbg","Jogo local ate 8 - Super Battle Golf","2.0.0")]
 public sealed class Plugin:BaseUnityPlugin{
  Lobby lobby;bool started,auto,wasMenu;float allAt=-1,nextLog,begun;readonly float[] tryAt=new float[9];InputDevice[] p1;int frames;float fpsAt;
  static readonly List<Gamepad> botPads=new List<Gamepad>();
  public static bool IsBot(InputDevice d){return botPads.Contains(d as Gamepad);}
  void Awake(){DontDestroyOnLoad(gameObject);gameObject.hideFlags=HideFlags.HideAndDontSave;Ctx.Reset();lobby=new Lobby(this);
#if TESTE
   var te=gameObject.AddComponent<Test>();te.Pl=this;te.Lob=lobby;
#endif
   Ctx.Log("2.0.0 carregado. F8 ou controle em 'Jogo local' no menu.");Application.logMessageReceived+=OnLog;}
  int errs;void OnLog(string m,string st,LogType t){if(t!=LogType.Exception||!Ctx.On||errs>=40)return;errs++;Ctx.Log("ERRO "+"Erro na partida (vez P"+(Ctx.Seat+1)+"): "+m+"\n"+(st.Length>900?st.Substring(0,900):st));}
  bool played;float strayAt;HoleData[] holes;public void Begin(List<Lobby.Entry> list,bool direct,HoleData[] maps){holes=maps;played=false;strayAt=0;StartCoroutine(Go(list,direct));}
  IEnumerator Go(List<Lobby.Entry> list,bool direct){
   if(direct)Cover.Show(holes);auto=direct;allAt=-1;Stats.Reset();dressed1=null;BotBrain.Level=1;BotBrain.mix=UnityEngine.Random.Range(0,4);Looks.Reset();StartCoroutine(Looks.Load());errs=0;Ctx.Reset();
   for(int i=1;i<9;i++)Ctx.S[i]=null;
   begun=Time.unscaledTime;try{BNetworkManager.UpdateConnectionStatus(true);}catch(Exception e){Ctx.Log("ERRO offline: "+e);}
   LoadingScreen.Show(false);float t=Time.unscaledTime;yield return null;while(LoadingScreen.IsFadingScreenIn&&Time.unscaledTime-t<5)yield return null;
   bool ok=true;try{
    FullScreenMessage.Hide(); // modo offline do proprio jogo ja escolhido
    if(!BNetworkManager.IsOfflineOrLoggedOut)throw new Exception("o jogo nao aceitou o modo offline");
    int bots=0;for(int i=1;i<list.Count&&i<8;i++){var e=list[i];var s=new SeatData{Index=i,Bot=e.Bot};
     if(e.Bot){while(botPads.Count<=bots)botPads.Add(InputSystem.AddDevice<Gamepad>("Local8Bot"+botPads.Count));var pad=botPads[bots++];s.Devices=new InputDevice[]{pad};s.Brain=new BotBrain(s,pad);}
     else s.Devices=e.Keyboard?new InputDevice[]{Keyboard.current,Mouse.current}.Where(x=>x!=null).ToArray():new InputDevice[]{e.Pad};
#if TESTE
     if(Test.Active&&!e.Bot)s.Brain=new BotBrain(s,e.Pad);
#endif
     Ctx.InitInput(s);Ctx.S[i]=s;}
#if TESTE
    if(Test.Active){Test.P1=new SeatData{Index=0};Test.P1.Brain=new BotBrain(Test.P1,list[0].Pad);}
#endif
    
    bool kb=list.Skip(1).Any(x=>x.Keyboard);var mine=new List<InputDevice>();if(list[0].Pad!=null)mine.Add(list[0].Pad);if(!kb){if(Keyboard.current!=null)mine.Add(Keyboard.current);if(Mouse.current!=null)mine.Add(Mouse.current);}
    p1=mine.ToArray();InputManager.controls.devices=new ReadOnlyArray<InputDevice>(p1);InputManager.RefreshCurrentDeviceType(p1[0],true);
    CosmeticsUnlocksManager.everythingUnlocked=true;/* so na partida local: deixa vestir todas as pecas; a conta nao muda */Ctx.On=true;started=true;BNetworkManager.singleton.StartHost();
    Ctx.Log("sessao: "+list.Count+" jogadores, "+bots+" bots | "+string.Join(" / ",list.Select(x=>x.Bot?"bot":x.Keyboard?"teclado":x.Pad.displayName+" ("+x.Pad.layout+")"))+" | mapas: "+(holes==null?"escolher":string.Join(", ",holes.Select(x=>x.name))));
   }catch(Exception e){ok=false;Ctx.Log("ERRO "+"inicio: "+e);}
   if(!ok){Cover.Hide();End();LoadingScreen.Hide();}}
  void End(){CosmeticsUnlocksManager.everythingUnlocked=false;Final.Clear();started=false;auto=false;Ctx.On=false;Views.Clear();
   for(int i=1;i<9;i++){var s=Ctx.S[i];if(s!=null&&s.Controls!=null){s.Controls.Disable();s.Controls.Dispose();}Ctx.S[i]=null;}
   Ctx.Reset();if(InputManager.controls!=null)InputManager.controls.devices=null;Ui(null);}
  static InputActionAsset uiAsset;
  static void Ui(InputDevice[] d){if(d==null){if(uiAsset)uiAsset.devices=null;uiAsset=null;return;}var e=EventSystem.current;if(!e)return;var m=e.GetComponent<InputSystemUIInputModule>();if(!m||!m.actionsAsset||m.actionsAsset==uiAsset)return;uiAsset=m.actionsAsset;uiAsset.devices=new ReadOnlyArray<InputDevice>(d);}
  void Update(){
   Cover.Tick();   bool menu=SingletonBehaviour<MainMenu>.HasInstance;
   if(started&&menu&&!NetworkServer.active&&!Cover.On&&!LoadingScreen.IsVisible&&!LoadingScreen.IsFadingScreenIn&&wasMenu==false){Ctx.Log("sessao encerrada");End();}
   if(started&&menu&&!NetworkServer.active&&Time.unscaledTime-begun>40){Cover.Hide();Ctx.Log("ERRO a sala nao abriu");End();LoadingScreen.Hide();}
   if(!menu)wasMenu=false;else if(!started)wasMenu=true;if(started&&NetworkServer.active&&!menu)wasMenu=false;
   lobby.Tick(menu&&!started&&!LoadingScreen.IsVisible);
   if(!Ctx.On||!NetworkServer.active)return;
   if(!BNetworkManager.CurrentlyPlayingOffline){Ctx.Log("ERRO "+"sala online: jogo local desligado");End();return;}
   Ctx.Drain();Ui(p1);Session();Views.Tick();Race.Tick();HudFix.Tick();Final.Tick();Ctx.JumboTick();Summary();Stats.Tick();DressFirst();
   for(int i=1;i<9;i++){var s=Ctx.S[i];if(s!=null&&s.Brain!=null)s.Brain.Tick();}
   frames++;if(Time.unscaledTime>nextLog){Report();nextLog=Time.unscaledTime+15;}}
  void Session(){
   var nm=BNetworkManager.singleton;if(!nm||NetworkServer.localConnection==null||!nm.playerGuidPerConnectionId.ContainsKey(0))return;
   int total=0,ready=0;var lp=NetworkClient.localPlayer;
   for(int i=1;i<9;i++){var s=Ctx.S[i];if(s==null)continue;total++;
    if(s.Conn==null){s.Conn=new SeatConnection(i);NetworkServer.AddConnection(s.Conn);nm.OnServerConnect(s.Conn);}
    s.Conn.lastMessageTime=Time.time;s.Conn.remoteTimeStamp=NetworkTime.localTime;
    if(!s.Conn.identity){if(lp&&NetworkClient.ready&&!BNetworkManager.IsChangingSceneOrShuttingDown&&Time.unscaledTime>tryAt[i]&&!nm.IsOpeningLobby){tryAt[i]=Time.unscaledTime+25;nm.OnServerAddPlayer(s.Conn);}}
    else{tryAt[i]=0;if(s.Info&&s.Info.AsGolfer&&s.Info.AsGolfer.IsInitialized)ready++;Dress(s);}}
   bool range=SingletonBehaviour<DrivingRangeManager>.HasInstance;
   // o campo de treino so serve de ponte: acabou a partida, volta para a tela de entrada
   if(!range&&CourseManager.MatchState==MatchState.Ongoing)played=true;if(range&&played&&!Final.On&&!Cover.On&&!LoadingScreen.IsVisible){if(strayAt==0)strayAt=Time.unscaledTime;else if(Time.unscaledTime-strayAt>6){played=false;strayAt=0;Ctx.Log("campo de treino sem classificacao: voltando");Lobby.Again=true;GameManager.ExitToMainMenu(false,true);return;}}else strayAt=0;
   if(auto&&range&&ready==total&&lp&&!LoadingScreen.IsVisible){if(allAt<0)allAt=Time.unscaledTime;else if(Time.unscaledTime-allAt>(Cover.On?.8f:2.5f)){auto=false;try{Ctx.Log("iniciando partida");if(holes!=null&&holes.Length>0&&MatchSetupMenu.RandomCourseData){MatchSetupMenu.RandomCourseData.OverrideHoles(holes);CourseManager.ServerSetCourse(MatchSetupMenu.RandomCourseData);CourseManager.StartCourse();}else SingletonNetworkBehaviour<MatchSetupMenu>.Instance.StartOrCancelMatch();}catch(Exception e){Ctx.Log("ERRO "+"partida automatica: "+e);Cover.Hide();}}}}
  static PlayerInfo dressed1;void DressFirst(){var me=GameManager.LocalPlayerInfo;if(!me||me==dressed1||!Looks.Ready||!me.Cosmetics||!me.Cosmetics.LocalPlayerInitialized)return;dressed1=me;Looks.Wear(0,me);}
  static void Dress(SeatData s){if(s.Dressed||!Looks.Ready||!s.Info||!s.Info.Cosmetics||!s.Info.Cosmetics.LocalPlayerInitialized)return;var me=GameManager.LocalPlayerInfo;if(!me||!me.Cosmetics.LocalPlayerInitialized)return;s.Dressed=true;Looks.Dress(s);if(Looks.Wear(s.Index,s.Info))return;
   try{var sw=s.Info.Cosmetics.Switcher;int c=me.Cosmetics.Switcher.CurrentSkinColorIndex;if(sw.CurrentSkinColorIndex==c){var ok=new List<int>();for(int i=0;i<GameManager.PlayerCosmeticsSettings.skinColors.Length;i++)if(PlayerCosmeticsSwitcher.ValidateSkinColorForTeam(i,Team.None)==i)ok.Add(i);
     if(ok.Count>1){int z=Mathf.Max(0,ok.IndexOf(c));sw.SetSkinColor(ok[(z+s.Index)%ok.Count],Team.None);}}}catch(Exception e){Ctx.Once("cor: "+e.Message);}}
  void Report(){float dt=Time.unscaledTime-fpsAt;string t="cena="+SceneManager.GetActiveScene().name+" estado="+CourseManager.MatchState+" fps="+(frames/Mathf.Max(.1f,dt)).ToString("0")+" bots="+(BotBrain.Cost.Elapsed.TotalMilliseconds/Mathf.Max(1,frames)).ToString("0.0")+"ms ";BotBrain.Cost.Reset();frames=0;fpsAt=Time.unscaledTime;
   for(int i=0;i<9;i++){var p=i==0?GameManager.LocalPlayerInfo:(Ctx.S[i]!=null?Ctx.S[i].Info:null);if(i>0&&Ctx.S[i]==null)continue;t+="| P"+(i+1)+(i>0&&Ctx.S[i].Bot?"b":"")+" ";if(!p){t+="sem personagem ";continue;}CourseManager.PlayerState st;var b=p.AsGolfer.OwnBall;var h=GolfHoleManager.MainHole;t+=(p.AsGolfer.IsInitialized?"ok":"esperando")+" pos="+p.transform.position.ToString("0")+(b&&h?" bola-buraco="+(b.transform.position-h.transform.position).magnitude.ToString("0"):" sem bola")+(CourseManager.TryGetPlayerState(p,out st)?" tac="+st.courseStrokes+" pts="+st.courseScore:" fora do placar")+" "+p.AsGolfer.MatchResolution+(i>0&&Ctx.S[i].Brain!=null?" ["+Ctx.S[i].Brain.State+" t"+Ctx.S[i].Brain.Shots+" c"+Ctx.S[i].Brain.Boxes+" i"+Ctx.S[i].Brain.Used+" r"+Ctx.S[i].Brain.Rescues+"]":"")+" ";}
   Ctx.Log(t);Ctx.Log(Sounds.Report());}
  bool wasEnded;void Summary(){bool e=CourseManager.MatchState==MatchState.Ended;if(e&&!wasEnded){int n=0,ok=0,rs=0,sh=0;for(int i=1;i<9;i++){var s=Ctx.S[i];if(s==null||s.Brain==null||!s.Info)continue;n++;if(s.Info.AsGolfer.MatchResolution==PlayerMatchResolution.Scored)ok++;rs+=s.Brain.Rescues;sh+=s.Brain.Shots;}if(n>0)Ctx.Log("RESUMO "+SceneManager.GetActiveScene().name+": "+ok+" de "+n+" bots terminaram, "+sh+" tacadas, "+rs+" resgates (somados), par "+CourseManager.GetCurrentHolePar());BotBrain.EndHole();}wasEnded=e;}
  void OnApplicationQuit(){CosmeticsUnlocksManager.everythingUnlocked=false;}
  void OnGUI(){if(Cover.On)return;try{Views.Draw();}catch(Exception e){Ctx.Once("desenho: "+e);}}
  void LateUpdate(){if(Ctx.On){Ctx.Drain();Sounds.Tick();}}
 }
}
