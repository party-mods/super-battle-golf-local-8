using System;using System.Collections.Generic;using System.Reflection;using Mirror;using UnityEngine;using UnityEngine.EventSystems;using UnityEngine.InputSystem;
namespace SbgSeats{
 // Conexao local de um jogador da mesma maquina. Nada sai para a rede.
 public sealed class SeatConnection:NetworkConnectionToClient{
  public readonly int Seat;
  public SeatConnection(int seat):base(seat,"local"){Seat=seat;isAuthenticated=true;}
  protected override void SendToTransport(ArraySegment<byte> s,int c=0){}
  protected override void UpdatePing(){}
  public override void Disconnect(){isReady=false;}
 }
 struct InputState{public GameControls C;public InputManager.DeviceType T;public InputMode M,K;public InputOverride O;public Gamepad G;public int Id;public InputIconsSet Icons;public HashSet<InputAction> Over;public bool Force;
  public static InputState Read(){return new InputState{C=InputManager.controls,T=InputManager.CurrentDeviceType,M=InputManager.CurrentMode,K=InputManager.CurrentModeMask,O=InputManager.CurrentModeOverrideMask,G=InputManager.CurrentGamepad,Id=InputManager.currentDeviceId,Icons=InputManager.currentDeviceIconSet,Over=InputManager.inputActionsOverride,Force=InputManager.cursorForceLocked};}
  public void Write(){InputManager.controls=C;InputManager.CurrentDeviceType=T;InputManager.CurrentMode=M;InputManager.CurrentModeMask=K;InputManager.CurrentModeOverrideMask=O;InputManager.CurrentGamepad=G;InputManager.currentDeviceId=Id;InputManager.currentDeviceIconSet=Icons;InputManager.inputActionsOverride=Over;InputManager.cursorForceLocked=Force;}}
 public sealed class SeatData{
  public int Index;public bool Bot;public InputDevice[] Devices;public SeatConnection Conn;public PlayerInfo Info;public Camera Cam;public LevelBoundsTracker CamBounds;public RectTransform Hud;public GameObject CamMgr,Traj;
  internal InputState In;internal GameControls Controls;public readonly List<PlayerInfo> Remotes=new List<PlayerInfo>();public BotBrain Brain;public bool Dressed;
 }
 static class Slot<T> where T:class{public static readonly T[] A=new T[9];}
 public static class Ctx{
  public static int Seat;            // 0 = jogador 1 (original); 1..7 = jogadores 2..8
  public static bool On;
  public static readonly SeatData[] S=new SeatData[9];
  static InputState baseIn;static bool cloning;
  struct Own{public int Seat;public int Until;}
  sealed class Ref:IEqualityComparer<object>{bool IEqualityComparer<object>.Equals(object a,object b){return ReferenceEquals(a,b);}int IEqualityComparer<object>.GetHashCode(object o){return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);}}
  static readonly Dictionary<object,Own> own=new Dictionary<object,Own>(new Ref());
  static readonly Dictionary<Transform,int> roots=new Dictionary<Transform,int>();
  static int thread;static readonly HashSet<string> seen=new HashSet<string>();
  static System.IO.StreamWriter file;static int lines;
  public static bool Pt{get{try{var l=UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;return l&&l.Identifier.Code.StartsWith("pt");}catch{return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="pt";}}}
  static string cod="en";static int codAt=-999;public static string Cod{get{if(Time.frameCount-codAt>30||codAt>Time.frameCount){codAt=Time.frameCount;try{var l=UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale;if(l)cod=l.Identifier.Code;}catch{}}return cod;}}
  public static string T(string pt,string en){return Pt?pt:Cod.StartsWith("en")?en:Idiomas.Em(Cod,en);}
  public static void Log(string s){try{if(file==null)file=new System.IO.StreamWriter(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath,"Local8.log"),false){AutoFlush=true};if(lines++<6000)file.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s);}catch{}Debug.Log("[Local8] "+s);}
  public static void Once(string s){if(seen.Count<200&&seen.Add(s))Log("AVISO "+s);}
  public static void Reset(){On=false;Seat=0;expl=false;giants=0;real=null;queue.Clear();alive.Clear();filt.Clear();own.Clear();roots.Clear();thread=System.Threading.Thread.CurrentThread.ManagedThreadId;}
  public static void Clean(){own.Clear();var dead=new List<Transform>();foreach(var k in roots.Keys)if(!k)dead.Add(k);foreach(var k in dead)roots.Remove(k);filt.Clear();alive.RemoveWhere(x=>!x);}
  public static void AddRoot(Transform t,int seat){roots[t]=seat;own.Clear();filt.Clear();}
  static bool expl; // ha um jogador agindo agora (vale tambem para o jogador 1)
  static void Set(int to){int p=Seat;if(p==to)return;
   if(p==0)baseIn=InputState.Read();else if(S[p]!=null)S[p].In=InputState.Read();
   if(to!=0&&S[to]==null)to=0;Seat=to;
   if(to==0)baseIn.Write();else S[to].In.Write();}
  static int Go(int w,bool e){if(w==Seat&&e==expl)return -1;int p=Seat|(expl?16:0);Set(w);expl=e;return p;}
  public static int Enter(object o){
   if(!On)return -1;if(System.Threading.Thread.CurrentThread.ManagedThreadId!=thread)return -1;
   if(expl&&(o is GolfBall||o is GolfCartInfo||o is GolfCartMovement))return -1; // quem age manda
   int w=Owner(o);if(w<0||(w>0&&S[w]==null))return -1;return Go(w,true);}
  public static int EnterBase(){if(!On||System.Threading.Thread.CurrentThread.ManagedThreadId!=thread)return -1;return Go(0,false);}
  public static int EnterSeat(int k){if(!On)return -1;return Go(k,true);}
  public static void Exit(int p){if(p<0||!On)return;Set(p&15);expl=(p&16)!=0;}
  // -1 = sem dono conhecido: continua com quem chamou
  public static int Owner(object o){
   if(ReferenceEquals(o,null))return -1;
   if(busy)return -1; // nunca entrar em circulo
   busy=true;try{return Find(o);}finally{busy=false;}}
  static bool busy;
  static int Driver(GolfCartInfo c){if(!c)return -1;var l=c.passengers;if(l==null||l.Count<1)return -1;var d=l[0];return d?Find(d):-1;}
  static int Find(object o){
   var gb=o as GolfBall;if(!ReferenceEquals(gb,null)){if(!gb)return -1;var g=gb.Networkowner;return g?Find(g):-1;}
   var gi=o as GolfCartInfo;if(!ReferenceEquals(gi,null))return Driver(gi);
   var gm=o as GolfCartMovement;if(!ReferenceEquals(gm,null))return gm?Driver(gm.GetComponent<GolfCartInfo>()):-1;
   Own w;int f=Time.frameCount;if(own.TryGetValue(o,out w)&&(w.Until==0||f<w.Until))return w.Seat;
   var c=o as Component;if(ReferenceEquals(c,null)||!c)return -1;
   var nb=c as NetworkBehaviour;if(!ReferenceEquals(nb,null)&&nb.netIdentity&&nb.netIdentity.connectionToClient!=null){var sc=nb.netIdentity.connectionToClient as SeatConnection;int k=sc!=null?sc.Seat:0;own[o]=new Own{Seat=k};return k;}
   int s=-1;for(var t=c.transform;t;t=t.parent){int k;if(roots.TryGetValue(t,out k)){s=k;break;}}
   if(s<0&&Seat>0&&!nb)return -1; // recem criado por alguem: herda
   if(s>=0)own[o]=new Own{Seat=s};
   else{s=nb?-1:(c.GetComponentInParent<PlayerInfo>()?0:(BaseView(c)?0:-1));own[o]=new Own{Seat=s,Until=f+90};}
   return s;}
  static bool BaseView(Component c){var r=c.transform.root;var cam=baseCam;return (cam&&c.transform.IsChildOf(cam.transform))||(baseCanvas&&r==baseCanvas);}
  static Camera baseCam;static Transform baseCanvas;
  // ---- chamadas feitas de dentro do jogo ----
  static class Base<T> where T:MonoBehaviour{}
  public static T Inst<T>() where T:MonoBehaviour{return Seat==0?SingletonBehaviour<T>.Instance:Slot<T>.A[Seat];}
  public static bool Has<T>() where T:MonoBehaviour{return Seat==0?SingletonBehaviour<T>.HasInstance:(bool)Slot<T>.A[Seat];}
  public static bool Claim<T>(object o) where T:MonoBehaviour{if(!On||Seat==0||!cloning)return false;Slot<T>.A[Seat]=o as T;return true;}
  public static bool Unclaim<T>(object o) where T:MonoBehaviour{for(int i=1;i<9;i++)if(ReferenceEquals(Slot<T>.A[i],o)&&!ReferenceEquals(o,null)){Slot<T>.A[i]=null;return true;}return false;}
  public static bool InSeat(){return Seat!=0;}
  public static EventSystem Events(){return Seat==0?EventSystem.current:null;}
  public static NetworkIdentity LocalIdentity(){if(Seat==0)return NetworkClient.localPlayer;var p=S[Seat].Info;return p?p.netIdentity:null;}
  public static bool SeatAction(object o){if(!On)return false;var a=o as InputAction;if(a==null)return false;var m=a.actionMap;if(m==null)return false;for(int i=1;i<9;i++)if(S[i]!=null&&S[i].Controls!=null&&ReferenceEquals(m.asset,S[i].Controls.asset))return true;return false;}
  public static PlayerInfo GetLocalPlayerInfo(){return S[Seat].Info;}
  public static PlayerId GetLocalPlayerId(){var p=S[Seat].Info;return p?p.PlayerId:null;}
  public static PlayerMovement GetLocalPlayerMovement(){var p=S[Seat].Info;return p?p.Movement:null;}
  public static PlayerGolfer GetLocalPlayerAsGolfer(){var p=S[Seat].Info;return p?p.AsGolfer:null;}
  public static PlayerInventory GetLocalPlayerInventory(){var p=S[Seat].Info;return p?p.Inventory:null;}
  public static PlayerInteractableTargeter GetLocalPlayerInteractableTargeter(){var p=S[Seat].Info;return p?p.AsTargeter:null;}
  public static PlayerSpectator GetLocalPlayerAsSpectator(){var p=S[Seat].Info;return p?p.AsSpectator:null;}
  public static List<PlayerInfo> GetRemotePlayers(){return S[Seat].Remotes;}
  public static Camera GetCamera(){var c=S[Seat].Cam;return c?c:SingletonBehaviour<GameManager>.Instance.camera;}
  public static Transform GetCameraTransform(){var c=GetCamera();return c?c.transform:null;}
  public static LevelBoundsTracker GetCameraLevelBoundsTracker(){var c=S[Seat].CamBounds;return c?c:SingletonBehaviour<GameManager>.Instance.cameraLevelBoundsTracker;}
  static Dictionary<int,NetworkConnectionToClient> real;static int realN=-1;
  public static Dictionary<int,NetworkConnectionToClient> Real(Dictionary<int,NetworkConnectionToClient> d){if(!On)return d;
   if(real==null||realN!=d.Count||real.Count==0||!d.ContainsValue(First())){var n=new Dictionary<int,NetworkConnectionToClient>();foreach(var k in d)if(!(k.Value is SeatConnection))n[k.Key]=k.Value;real=n;realN=d.Count;}return real;}
  static NetworkConnectionToClient First(){foreach(var k in real)return k.Value;return null;}
  public static NetworkConnectionToClient LocalConn(){return Seat>0?(NetworkConnectionToClient)S[Seat].Conn:NetworkServer.localConnection;}
  public static bool SkipRpc(object o,bool includeOwner){return On&&!includeOwner&&((NetworkBehaviour)o).connectionToClient is SeatConnection;}
  public static bool OwnerMsg(object i,object c){if(!On||!(c is SeatConnection))return false;var id=(NetworkIdentity)i;id.isOwned=ReferenceEquals(id.connectionToClient,c);id.NotifyAuthority();return true;}
  // ---- colisoes: todos seguem as regras do jogador local ----
  [ThreadStatic] static PlayerInfo contact;static volatile Dictionary<int,PlayerInfo> bodyMap=new Dictionary<int,PlayerInfo>();
  static void Bodies(){var d=new Dictionary<int,PlayerInfo>();var g=SingletonBehaviour<GameManager>.Instance;if(g&&g.localPlayerInfo&&g.localPlayerInfo.Rigidbody)d[g.localPlayerInfo.Rigidbody.GetInstanceID()]=g.localPlayerInfo;for(int i=1;i<9;i++)if(S[i]!=null&&S[i].Info&&S[i].Info.Rigidbody)d[S[i].Info.Rigidbody.GetInstanceID()]=S[i].Info;bodyMap=d;}
  public static int Kind(int type,int body){if(!On||(type!=1&&type!=2))return type;PlayerInfo p;if(bodyMap.TryGetValue(body,out p)){contact=p;return 1;}return type;}
  public static PlayerMovement ContactPlayer(){if(!On)return GameManager.LocalPlayerMovement;return ReferenceEquals(contact,null)?null:contact.Movement;}
  public static void Contacts(Unity.Collections.NativeArray<ModifiableContactPair> a){if(!On)return;contact=null;var m=bodyMap;PlayerInfo x,y;for(int i=0;i<a.Length;i++){var c=a[i];if(m.TryGetValue(c.bodyInstanceID,out x)&&m.TryGetValue(c.otherBodyInstanceID,out y)&&x.IsInJumboBurgerGiantForm!=y.IsInJumboBurgerGiantForm)for(int k=0;k<c.contactCount;k++)c.IgnoreContact(k);}}
  static void Jumbo(GolfCartMovement c,PlayerInfo p){if(!c||!p||!p.Movement||!c.localJumboBurgerGiantOnlyCollider)return;bool off=!p.IsInJumboBurgerGiantForm;Physics.IgnoreCollision(c.localJumboBurgerGiantOnlyCollider,p.Movement.UprightCollider,off);Physics.IgnoreCollision(c.localJumboBurgerGiantOnlyCollider,p.Movement.DivingCollider,off);}
  public static bool SeatCollide(object self,object player){if(SeatOf(player)==0)return false;Jumbo(self as GolfCartMovement,(PlayerInfo)player);return true;}
  public static void CartJumbo(object cart){if(!On)return;for(int i=1;i<9;i++)if(S[i]!=null&&S[i].Info)Jumbo((GolfCartMovement)cart,S[i].Info);}
  static int giants;public static void JumboTick(){int g=0;for(int i=1;i<9;i++)if(S[i]!=null&&S[i].Info&&S[i].Info.IsInJumboBurgerGiantForm)g|=1<<i;if(g==giants)return;giants=g;foreach(var c in UnityEngine.Object.FindObjectsByType<GolfCartMovement>(FindObjectsSortMode.None))CartJumbo(c);}
  static int SeatOf(object o){var c=o as Component;if(!On||!c)return 0;var id=c as NetworkIdentity;if(!id)id=c.GetComponent<NetworkIdentity>();var s=id?id.connectionToClient as SeatConnection:null;return s==null?0:s.Seat;}
  public static bool BaseLocal(object o){var nb=(NetworkBehaviour)o;return nb.isLocalPlayer&&SeatOf(o)==0;}
  public static bool AddPlayer(NetworkConnectionToClient conn,GameObject go){
   var s=conn as SeatConnection;if(s==null||!On)return NetworkServer.AddPlayerForConnection(conn,go);
   var id=go.GetComponent<NetworkIdentity>();AddRoot(go.transform,s.Seat);
   var vc=go.GetComponent<PlayerVoiceChat>();if(vc)vc.enabled=false;
   S[s.Seat].Info=go.GetComponent<PlayerInfo>();S[s.Seat].Dressed=false;
   var old=NetworkClient.localPlayer;int p=EnterSeat(s.Seat);
   try{NetworkClient.localPlayer=id;id.isOwned=true;bool ok=NetworkServer.AddPlayerForConnection(conn,go);id.isOwned=true;Log("jogador "+(s.Seat+1)+" criado: "+ok);return ok;}
   finally{NetworkClient.localPlayer=old;Exit(p);}}
  public static void Flags(object o){var id=(NetworkIdentity)o;if(!On||!id)return;var s=id.connectionToClient as SeatConnection;if(s==null)return;alive.Add(id);id.isOwned=true;if(S[s.Seat]!=null&&S[s.Seat].Conn==s&&s.identity==id){id.isLocalPlayer=true;id.connectionToServer=NetworkClient.connection;}}
  public static bool TargetRpc(object self,object conn,int hash,object w){
   if(!On)return false;var nb=(NetworkBehaviour)self;var c=(conn as NetworkConnection)??nb.connectionToClient;var s=c as SeatConnection;if(s==null)return false;
   var seg=((NetworkWriter)w).ToArraySegment();var copy=new byte[seg.Count];Buffer.BlockCopy(seg.Array,seg.Offset,copy,0,seg.Count);
   queue.Enqueue(new Msg{B=nb,Hash=(ushort)hash,Data=copy,Seat=s.Seat,At=Time.unscaledTime});
   return true;}
  struct Msg{public NetworkBehaviour B;public ushort Hash;public byte[] Data;public int Seat;public float At;}
  static readonly Queue<Msg> queue=new Queue<Msg>();static readonly HashSet<NetworkIdentity> alive=new HashSet<NetworkIdentity>();
  // entrega na ordem, so depois que o personagem existe na tela (como na rede)
  public static void Drain(){int n=queue.Count;while(n-->0&&queue.Count>0){var m=queue.Peek();
    if(m.B&&m.B.netIdentity&&m.B.netIdentity.connectionToClient is SeatConnection&&!alive.Contains(m.B.netIdentity)&&Time.unscaledTime-m.At<8)return;
    queue.Dequeue();if(!m.B||!m.B.netIdentity||S[m.Seat]==null)continue;int p=EnterSeat(m.Seat);
    try{using(var r=NetworkReaderPool.Get(new ArraySegment<byte>(m.Data)))m.B.netIdentity.HandleRemoteCall(m.B.ComponentIndex,m.Hash,Mirror.RemoteCalls.RemoteCallType.ClientRpc,r,null);}catch(Exception e){Once("aviso direto: "+e);}finally{Exit(p);}}}
  public static bool CursorInSeat(){return Seat!=0;}
  public static string Name(string n){if(!On||n==null)return n;int k,i=n.LastIndexOf(' ');if(i<0||!int.TryParse(n.Substring(i+1),out k)||k<1||k>8)return n;return (k>1&&S[k-1]!=null&&S[k-1].Bot?"Bot ":T("Jogador ","Player "))+k;}
  // eventos "do jogador local" so chegam as telas dele
  static readonly Dictionary<Delegate,Delegate[]> filt=new Dictionary<Delegate,Delegate[]>(new Ref2());
  sealed class Ref2:IEqualityComparer<Delegate>{public bool Equals(Delegate a,Delegate b){return ReferenceEquals(a,b);}public int GetHashCode(Delegate o){return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);}}
  static readonly Dictionary<Type,FieldInfo> selfs=new Dictionary<Type,FieldInfo>();
  static readonly Delegate none=new Action(()=>{});
  static int Target(Delegate d){var t=d.Target;if(t==null)return 0;if(!(t is Component)){FieldInfo f;var ty=t.GetType();if(!selfs.TryGetValue(ty,out f))selfs[ty]=f=ty.GetField("<>4__this",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);t=f!=null?f.GetValue(t):null;}
   if(t==null)return 0;int s=Owner(t);return s<0?0:s;}
  public static object Filter(object o){
   var d=o as Delegate;if(!On||d==null)return o;Delegate[] a;
   if(filt.Count>400)filt.Clear();
   if(!filt.TryGetValue(d,out a))filt[d]=a=new Delegate[9];
   var r=a[Seat];if(r==null){Delegate acc=null;foreach(var x in d.GetInvocationList())if(Target(x)==Seat)acc=Delegate.Combine(acc,x);a[Seat]=r=acc??none;}
   return ReferenceEquals(r,none)?null:r;}
  // ---- fase carregada: copia camera e tela para cada jogador ----
  public static void SceneReady(){if(!On)return;try{Views.Build();}catch(Exception e){Log("ERRO telas: "+e);}}
  internal static void SetBaseView(Camera c,Transform canvas){baseCam=c;baseCanvas=canvas;}
  internal static T Clone<T>(T src,Transform parent,int seat) where T:UnityEngine.Object{
   // nasce desligado dentro de uma raiz registrada para que Awake ja saiba o dono
   var hold=((src as Component).transform is RectTransform)?new GameObject("Local8 "+src.name+" P"+(seat+1),typeof(RectTransform)):new GameObject("Local8 "+src.name+" P"+(seat+1));hold.SetActive(false);AddRoot(hold.transform,seat);
   if(parent)hold.transform.SetParent(parent,false);else UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(hold,(src as Component).gameObject.scene);
   var c=UnityEngine.Object.Instantiate(src,hold.transform,false);return c;}
  internal static void Wake(Component c,int seat){int p=EnterSeat(seat);cloning=true;try{var h=c.transform.parent;AddRoot(c.transform,seat);h.gameObject.SetActive(true);}finally{cloning=false;Exit(p);}}
  internal static T Make<T>(GameObject g,int seat) where T:Component{int p=EnterSeat(seat);cloning=true;try{AddRoot(g.transform,seat);return g.AddComponent<T>();}finally{cloning=false;Exit(p);}}
  static FieldInfo reg;
  public static void AfterRegister(object o){
   if(!On)return;var info=(PlayerInfo)o;int k=SeatOf(info);Remotes();
   if(k==0)return;
   if(reg==null)reg=typeof(GameManager).GetField("LocalPlayerRegistered",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
   int p=EnterSeat(k);try{S[k].Info=info;var d=(Action)Filter(reg.GetValue(null));if(d!=null)foreach(Action a in d.GetInvocationList())try{a();}catch(Exception e){Once("registro P"+(k+1)+": "+e);}
    }finally{Exit(p);}}
  public static void Remotes(){
   var all=new List<PlayerInfo>();var g=SingletonBehaviour<GameManager>.Instance;if(!g)return;if(g.localPlayerInfo)all.Add(g.localPlayerInfo);foreach(var r in g.remotePlayers)if(r)all.Add(r);
   for(int i=1;i<9;i++)if(S[i]!=null){S[i].Remotes.Clear();foreach(var r in all)if(r!=S[i].Info)S[i].Remotes.Add(r);}Bodies();}
  internal static void InitInput(SeatData d){
   var c=new GameControls();try{var j=InputActionRebindingExtensions.SaveBindingOverridesAsJson(InputManager.controls.asset);if(!string.IsNullOrEmpty(j))InputActionRebindingExtensions.LoadBindingOverridesFromJson(c.asset,j);}catch(Exception e){Once("teclas: "+e.Message);}
   var pad=d.Devices[0] as Gamepad;c.devices=new UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice>(d.Devices);
   d.Controls=c;var t=pad==null?InputManager.DeviceType.KeyboardAndMouse:pad is UnityEngine.InputSystem.DualShock.DualShockGamepad?InputManager.DeviceType.PS5:pad is UnityEngine.InputSystem.Switch.SwitchProControllerHID?InputManager.DeviceType.SwitchPro:InputManager.DeviceType.Xbox;
   d.In=new InputState{C=c,T=t,G=pad,Id=d.Devices[0].deviceId,Icons=InputManager.iconSets.GetIconSet(t),Over=new HashSet<InputAction>()};}
  internal static InputState BaseInput{get{return Seat==0?InputState.Read():baseIn;}}
 }
}
