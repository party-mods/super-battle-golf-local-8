using System;using System.Collections.Generic;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
// Ajusta o jogo na memoria (nenhum arquivo do jogo e alterado).
public static class SbgSeatsPatcher{
 public static IEnumerable<string> TargetDLLs{get{yield return "Mirror.dll";yield return "SharedAssembly.dll";yield return "GameAssembly.dll";}}
 public static int Wrapped,Rewired,Filtered,Loops,Fixed;public static List<string> Missing=new List<string>();
 // telas e cameras que pertencem a quem esta vendo
 public static readonly HashSet<string> View=new HashSet<string>{"CameraModuleController","GameplayCameraManager","PauseMenu","WorldspaceIconManager","RadialMenu","Hotkeys","TutorialManager","TextChatUi","VoteKickUi","SwingPowerBarUi","Scoreboard","PlayerCustomizationMenu","ColorOverlay","QuickChat","SwingTrajectoryPreview","ReticleManager","OutOfBoundsMessage","NameTagManager","FlashFrameController","AmbientSoundManager","PlayerReportingMenu","TutorialPromptUi","TimerBarUiManager","TextPopupManager","StealthOverlayController","LockOnTargetUiManager","HudManager","FlashScreenVfx","TutorialObjectiveUi","HoleProgressBarUi","ButtonPromptManager","BallStatusMessage","AheadOfBallMessage","VoiceChatIndicatorsHud","TeamAutoBalanceMessageUi","SwingPitchUi","PostProcessingManager","PlayerActionDropdown","HoleInfoUi","TeamProgressUi","TargetReticleUi","SpectatorButtonPrompts","RestartPrompt","GameObjectiveMessageUi"};
 static ModuleDefinition M;static TypeReference Ctx;
 static IEnumerable<TypeDefinition> All(TypeDefinition t){yield return t;foreach(var n in t.NestedTypes)foreach(var x in All(n))yield return x;}
 static MethodReference H(string name,TypeReference ret,params TypeReference[] p){var m=new MethodReference(name,ret,Ctx);foreach(var x in p)m.Parameters.Add(new ParameterDefinition(x));return m;}
 static MethodReference G(string name,Func<GenericParameter,TypeReference> ret,TypeReference arg,params TypeReference[] p){
  var m=new MethodReference(name,M.TypeSystem.Void,Ctx);var g=new GenericParameter("T",m);m.GenericParameters.Add(g);m.ReturnType=ret(g);foreach(var x in p)m.Parameters.Add(new ParameterDefinition(x));
  var i=new GenericInstanceMethod(m);i.GenericArguments.Add(arg);return i;}
 static TypeReference O{get{return M.TypeSystem.Object;}} static TypeReference I{get{return M.TypeSystem.Int32;}} static TypeReference B{get{return M.TypeSystem.Boolean;}} static TypeReference V{get{return M.TypeSystem.Void;}}
 static void Prefix(MethodDefinition m,params Instruction[] ins){m.Body.SimplifyMacrosSafe();var il=m.Body.GetILProcessor();var f=m.Body.Instructions[0];foreach(var x in ins)il.InsertBefore(f,x);}
 static void SimplifyMacrosSafe(this MethodBody b){
  foreach(var i in b.Instructions){ // ramos curtos podem estourar depois das insercoes
   switch(i.OpCode.Code){
    case Code.Br_S:i.OpCode=OpCodes.Br;break;case Code.Brtrue_S:i.OpCode=OpCodes.Brtrue;break;case Code.Brfalse_S:i.OpCode=OpCodes.Brfalse;break;
    case Code.Beq_S:i.OpCode=OpCodes.Beq;break;case Code.Bne_Un_S:i.OpCode=OpCodes.Bne_Un;break;case Code.Bge_S:i.OpCode=OpCodes.Bge;break;case Code.Bge_Un_S:i.OpCode=OpCodes.Bge_Un;break;
    case Code.Bgt_S:i.OpCode=OpCodes.Bgt;break;case Code.Bgt_Un_S:i.OpCode=OpCodes.Bgt_Un;break;case Code.Ble_S:i.OpCode=OpCodes.Ble;break;case Code.Ble_Un_S:i.OpCode=OpCodes.Ble_Un;break;
    case Code.Blt_S:i.OpCode=OpCodes.Blt;break;case Code.Blt_Un_S:i.OpCode=OpCodes.Blt_Un;break;case Code.Leave_S:i.OpCode=OpCodes.Leave;break;}}}
 static MethodDefinition Find(string type,string name,int pars=-1){var t=M.GetType(type);var m=t==null?null:t.Methods.FirstOrDefault(x=>x.Name==name&&x.HasBody&&(pars<0||x.Parameters.Count==pars));if(m==null)Missing.Add(type+"."+name);return m;}
 // if(Ctx.F(args)) return default;
 static void Guard(MethodDefinition m,MethodReference test,params int[] args){
  if(m==null)return;m.Body.SimplifyMacrosSafe();var il=m.Body.GetILProcessor();var f=m.Body.Instructions[0];
  Action<Instruction> a=x=>il.InsertBefore(f,x);
  foreach(int n in args){if(n<0)a(il.Create(OpCodes.Ldarg_0));else a(il.Create(OpCodes.Ldarg,m.Parameters[n]));}
  a(il.Create(OpCodes.Call,test));a(il.Create(OpCodes.Brfalse,f));
  if(m.ReturnType.FullName!="System.Void"){var v=new VariableDefinition(m.ReturnType);m.Body.Variables.Add(v);m.Body.InitLocals=true;a(il.Create(OpCodes.Ldloc,v));}
  a(il.Create(OpCodes.Ret));}
 // Troca o "jogador da vez" enquanto o metodo roda
 static void Wrap(MethodDefinition m,FieldReference self,bool asBase){
  if(m.HasGenericParameters||m.DeclaringType.HasGenericParameters||m.IsAbstract||!m.HasBody||m.IsConstructor||m.IsPInvokeImpl)return;
  var inner=new MethodDefinition(m.Name+"__s",MethodAttributes.Private|MethodAttributes.HideBySig|(m.IsStatic?MethodAttributes.Static:0),m.ReturnType);
  inner.HasThis=m.HasThis;inner.ExplicitThis=m.ExplicitThis;
  var old=m.Body;var map=new Dictionary<ParameterDefinition,ParameterDefinition>();
  foreach(var p in m.Parameters){var q=new ParameterDefinition(p.Name,p.Attributes&~(ParameterAttributes.HasDefault|ParameterAttributes.Optional|ParameterAttributes.HasFieldMarshal),p.ParameterType);inner.Parameters.Add(q);map[p]=q;}
  var nb=new MethodBody(inner){InitLocals=old.InitLocals,MaxStackSize=old.MaxStackSize};
  foreach(var v in old.Variables.ToArray())nb.Variables.Add(new VariableDefinition(v.VariableType));
  var ov=old.Variables.ToArray();
  foreach(var i in old.Instructions.ToArray()){
   if(i.Operand is ParameterDefinition pd){ParameterDefinition z;if(map.TryGetValue(pd,out z))i.Operand=z;else i.Operand=nb.ThisParameter;}
   if(i.Operand is VariableDefinition vd)i.Operand=nb.Variables[Array.IndexOf(ov,vd)];
   nb.Instructions.Add(i);}
  foreach(var e in old.ExceptionHandlers.ToArray())nb.ExceptionHandlers.Add(e);
  inner.Body=nb;m.DeclaringType.Methods.Add(inner);
  var b=new MethodBody(m){InitLocals=true};m.Body=b;var il=b.GetILProcessor();
  var prev=new VariableDefinition(I);b.Variables.Add(prev);VariableDefinition ret=null;
  if(m.ReturnType.MetadataType!=MetadataType.Void){ret=new VariableDefinition(m.ReturnType);b.Variables.Add(ret);}
  if(asBase)il.Append(il.Create(OpCodes.Call,H("EnterBase",I)));
  else{il.Append(il.Create(OpCodes.Ldarg_0));if(self!=null)il.Append(il.Create(OpCodes.Ldfld,self));il.Append(il.Create(OpCodes.Call,H("Enter",I,O)));}
  il.Append(il.Create(OpCodes.Stloc,prev));
  Instruction first=null;Action<Instruction> add=x=>{if(first==null)first=x;il.Append(x);};
  if(m.HasThis)add(il.Create(OpCodes.Ldarg_0));
  foreach(var p in m.Parameters)add(il.Create(OpCodes.Ldarg,p));
  add(il.Create(OpCodes.Call,inner));if(ret!=null)add(il.Create(OpCodes.Stloc,ret));
  var end=ret!=null?il.Create(OpCodes.Ldloc,ret):il.Create(OpCodes.Ret);
  il.Append(il.Create(OpCodes.Leave,end));
  var h=il.Create(OpCodes.Ldloc,prev);il.Append(h);il.Append(il.Create(OpCodes.Call,H("Exit",V,I)));il.Append(il.Create(OpCodes.Endfinally));
  il.Append(end);if(ret!=null)il.Append(il.Create(OpCodes.Ret));
  b.ExceptionHandlers.Add(new ExceptionHandler(ExceptionHandlerType.Finally){TryStart=first,TryEnd=h,HandlerStart=h,HandlerEnd=end});
  Wrapped++;}
 static void Open(){ // private -> internal, visivel so para SbgSeats
  foreach(var t in M.Types.SelectMany(All)){
   if(t.IsNested&&(t.IsNestedPrivate||t.IsNestedFamily))t.IsNestedFamilyOrAssembly=true;
   foreach(var f in t.Fields)if(f.IsPrivate)f.IsAssembly=true;else if(f.IsFamily)f.IsFamilyOrAssembly=true;
   foreach(var m in t.Methods)if(!m.IsVirtual&&!m.IsRuntimeSpecialName){if(m.IsPrivate||m.IsCompilerControlled)m.IsAssembly=true;else if(m.IsFamily)m.IsFamilyOrAssembly=true;}}
  var c=new CustomAttribute(M.ImportReference(typeof(System.Runtime.CompilerServices.InternalsVisibleToAttribute).GetConstructor(new[]{typeof(string)})));
  foreach(var r in new[]{c})Fix(r);
  c.ConstructorArguments.Add(new CustomAttributeArgument(M.TypeSystem.String,"SbgSeats"));M.Assembly.CustomAttributes.Add(c);}
 static void Fix(CustomAttribute c){var t=c.Constructor.DeclaringType;t.Scope=M.TypeSystem.CoreLibrary;}
 public static void Patch(AssemblyDefinition a){
  M=a.MainModule;var ar=new AssemblyNameReference("SbgSeats",new Version(1,0,0,0));M.AssemblyReferences.Add(ar);Ctx=new TypeReference("SbgSeats","Ctx",M,ar);
  if(a.Name.Name=="Mirror")Mirror();else if(a.Name.Name=="SharedAssembly")Shared();else Game();Open();}
 static void Mirror(){
  var m=Find("Mirror.NetworkBehaviour","SendTargetRPCInternal");
  Guard(m,H("TargetRpc",B,O,O,I,O),-1,0,2,3);
  m=Find("Mirror.NetworkBehaviour","SendRPCInternal");Guard(m,H("SkipRpc",B,O,B),-1,4);if(m.Parameters[4].Name!="includeOwner")Missing.Add("includeOwner");
  Guard(Find("Mirror.NetworkServer","SendChangeOwnerMessage"),H("OwnerMsg",B,O,O),0,1);
  m=Find("Mirror.NetworkClient","InitializeIdentityFlags");if(m!=null){var il=m.Body.GetILProcessor();
   foreach(var r in m.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ret).ToArray()){r.OpCode=OpCodes.Ldarg_0;var c=il.Create(OpCodes.Call,H("Flags",V,O));il.InsertAfter(r,c);il.InsertAfter(c,il.Create(OpCodes.Ret));}}}
 static bool IsMono(TypeDefinition t){var b=t.BaseType;while(b!=null){string n=b.Name;if(n=="MonoBehaviour"||n=="NetworkBehaviour"||n.StartsWith("SingletonBehaviour")||n.StartsWith("SingletonNetworkBehaviour"))return true;TypeDefinition d=null;try{d=b.Resolve();}catch{}b=d==null?null:d.BaseType;}return false;}
 static string SingArg(TypeReference t,string kind){var g=t as GenericInstanceType;return g!=null&&g.ElementType.Name==kind?g.GenericArguments[0].Name:null;}
 static void Shared(){
  // 5. singletons: a copia de cada jogador nao disputa com a original
  foreach(var tn in new[]{"SingletonBehaviour`1"}){var t=M.GetType(tn);var gp=t.GenericParameters[0];
   foreach(var mn in new[]{"EnsureSingleton","CleanUpSingleton"}){var m=t.Methods.First(x=>x.Name==mn);Guard(m,(MethodReference)G(mn=="EnsureSingleton"?"Claim":"Unclaim",g=>B,gp,O),-1);}}
 }
 static readonly string[] Unity={"Awake","Start","Update","LateUpdate","FixedUpdate","OnEnable","OnDisable","OnDestroy","OnGUI"};
 static bool Local(string n){return n.StartsWith("LocalPlayer")||n=="SwitchedInputDeviceType"||n=="SwitchedToGamepad"||n=="SwitchedToKeyboard"||n=="ModuleTypeChanged"||n=="OrbitCameraAwoken"||n=="ModeChanged";}
 static void Game(){
  var types=M.Types.SelectMany(All).ToList();var orig=types.SelectMany(t=>t.Methods).Where(m=>m.HasBody).ToList();
  // alvos de delegates
  var ft=new HashSet<MethodDefinition>();foreach(var m in orig)foreach(var i in m.Body.Instructions)if(i.OpCode==OpCodes.Ldftn||i.OpCode==OpCodes.Ldvirtftn){var d=i.Operand as MethodDefinition;if(d!=null)ft.Add(d);}
  // 1. quem precisa saber o jogador da vez
  var top=new HashSet<TypeDefinition>();
  Func<TypeDefinition,TypeDefinition> root=t=>{while(t.DeclaringType!=null)t=t.DeclaringType;return t;};
  foreach(var t in M.Types)if(IsMono(t)){
   bool y=t.Name.StartsWith("Player")||t.Name.EndsWith("CameraModule")||View.Contains(t.Name)||t.Name=="GolfBall"||t.Name=="LocalSpectatorCameraFollower"||t.Name=="LevelBoundsTracker"||t.Name=="EquipmentSwitcher"||t.Name=="GolfCartInfo"||t.Name=="GolfCartMovement";
   if(!y&&!t.Name.StartsWith("SingletonB")&&!t.Name.StartsWith("SingletonN"))foreach(var m in All(t).SelectMany(z=>z.Methods).Where(z=>z.HasBody))foreach(var i in m.Body.Instructions){var r=i.Operand as MethodReference;if(r==null)continue;
     if((r.DeclaringType.Name=="GameManager"&&(r.Name.StartsWith("get_LocalPlayer")||r.Name=="GetViewedOrLocalPlayer"||r.Name=="get_Camera"))||View.Contains(r.DeclaringType.Name)){y=true;break;}}
   if(y)top.Add(t);}
  foreach(var n in new[]{"GameManager","CourseManager","BNetworkManager","PhysicsManager","MatchSetupMenu","MatchSetupRules","PlayerIconManager","PlayerOcclusionManager","PlayerShaderDataManager","CheckpointManager","SingletonBehaviour`1","SingletonNetworkBehaviour`1","VfxManager"})top.RemoveWhere(t=>t.Name==n);
  // 2. religa instancias, eventos e jogador local
  foreach(var m in orig){
   string dt=root(m.DeclaringType).Name;if(dt.StartsWith("SingletonBehaviour")||dt.StartsWith("SingletonNetworkBehaviour"))continue;
   if(m.IsStatic&&m.IsGetter&&View.Contains(dt)&&(m.ReturnType.Name.EndsWith("Settings")||m.ReturnType.Name=="Sprite"||m.ReturnType.Name=="Color"||m.ReturnType.Name=="Button"||m.Name=="get_Size"||(dt!="CameraModuleController"&&m.Name.Contains("Duration")))){Fixed++;continue;} // dados fixos valem para todos
   bool acc=m.Name.StartsWith("add_")||m.Name.StartsWith("remove_");bool ch=false;
   foreach(var i in m.Body.Instructions.ToArray()){
    var r=i.Operand as MethodReference;
    if(r!=null){
     string s=SingArg(r.DeclaringType,"SingletonBehaviour`1");
     if(s!=null&&View.Contains(s)&&!r.HasThis){var arg=((GenericInstanceType)r.DeclaringType).GenericArguments[0];
      if(r.Name=="get_Instance"){i.Operand=G("Inst",g=>g,arg);Rewired++;}else if(r.Name=="get_HasInstance"){i.Operand=G("Has",g=>B,arg);Rewired++;}}
     else if(r.Name=="get_localPlayer"&&r.DeclaringType.Name=="NetworkClient"){i.Operand=H("LocalIdentity",r.ReturnType);Rewired++;}
     else if(r.Name=="get_current"&&r.DeclaringType.Name=="EventSystem"&&dt=="InputManager"){i.Operand=H("Events",r.ReturnType);Rewired++;}
     else if(r.Name=="AddPlayerForConnection"&&r.Parameters.Count==2){var n=H("AddPlayer",B,r.Parameters[0].ParameterType,r.Parameters[1].ParameterType);i.Operand=n;Rewired++;}
     else if(r.Name=="get_isLocalPlayer"&&dt=="GameManager"&&(m.Name.Contains("RegisterPlayerInternal")||m.Name.Contains("DeregisterPlayerInternal"))){i.OpCode=OpCodes.Call;i.Operand=H("BaseLocal",B,O);Rewired++;}}
    var f=i.Operand as FieldReference;
    if(f!=null&&!acc&&i.OpCode==OpCodes.Ldsfld&&Local(f.Name)&&f.DeclaringType.Scope==M&&(f.FieldType.FullName.StartsWith("System.Action"))){
     if(!ch){m.Body.SimplifyMacrosSafe();ch=true;}
     var il=m.Body.GetILProcessor();var c=il.Create(OpCodes.Call,H("Filter",O,O));il.InsertAfter(i,c);il.InsertAfter(c,il.Create(OpCodes.Castclass,f.FieldType));Filtered++;}}}
  // 3. "para cada computador" = um so; e regras de colisao iguais para todos
  foreach(var m in orig){var ins=m.Body.Instructions;for(int n=0;n+1<ins.Count;n++){var f=ins[n].Operand as FieldReference;var r=ins[n+1].Operand as MethodReference;
    if(f!=null&&f.Name=="connections"&&f.DeclaringType.Name=="NetworkServer"&&r!=null&&r.Name=="get_Values"){m.Body.SimplifyMacrosSafe();m.Body.GetILProcessor().InsertAfter(ins[n],Instruction.Create(OpCodes.Call,H("Real",f.FieldType,f.FieldType)));Loops++;}}}
  var sg=Find("BNetworkManager","ServerTryGetPlayerGuidFromConnection");foreach(var x in sg.Body.Instructions){var r=x.Operand as MethodReference;var f=x.Operand as FieldReference;if((r!=null&&r.Name=="get_localConnection"&&r.DeclaringType.Name=="NetworkServer")){x.Operand=H("LocalConn",sg.Parameters[0].ParameterType);Loops+=1000;}}
  foreach(var tn in new[]{"GolfCartMovement","TrafficVehicle"})Guard(Find(tn,"IgnoreCollisionsWithRemotePlayer"),H("SeatCollide",B,O,O),-1,0);
  {var m=Find("GolfCartMovement","UpdateLocalJumboBurgerGiantOnlyCollider");var il=m.Body.GetILProcessor();Prefix(m,il.Create(OpCodes.Ldarg_0),il.Create(OpCodes.Call,H("CartJumbo",V,O)));}
  var ph=All(M.GetType("PhysicsManager")).SelectMany(x=>x.Methods).Where(x=>x.HasBody).ToList();
  {var m=ph.First(x=>x.Name.Contains("g__GetColliderType|"));m.Body.SimplifyMacrosSafe();var il=m.Body.GetILProcessor();foreach(var r in m.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ret).ToArray()){r.OpCode=OpCodes.Ldarg;r.Operand=m.Parameters[1];var c=il.Create(OpCodes.Call,H("Kind",I,I,I));il.InsertAfter(r,c);il.InsertAfter(c,il.Create(OpCodes.Ret));}}
  {var m=ph.First(x=>x.Name=="ModifyContactsInternal");var il=m.Body.GetILProcessor();Prefix(m,il.Create(OpCodes.Ldarg,m.Parameters[0]),il.Create(OpCodes.Call,H("Contacts",V,m.Parameters[0].ParameterType)));}
  {var m=ph.First(x=>x.Name.Contains("g__ApplyCollisionSettings|"));int z=0;foreach(var x in m.Body.Instructions){var r=x.Operand as MethodReference;if(r!=null&&r.Name=="get_LocalPlayerMovement"){x.Operand=H("ContactPlayer",r.ReturnType);z++;}}if(z<2)Missing.Add("atrito");}
  // 4. getters de jogador/camera
  foreach(var n in new[]{"LocalPlayerInfo","LocalPlayerId","LocalPlayerMovement","LocalPlayerAsGolfer","LocalPlayerInventory","LocalPlayerInteractableTargeter","LocalPlayerAsSpectator","RemotePlayers","Camera","CameraTransform","CameraLevelBoundsTracker"}){
   var m=Find("GameManager","get_"+n);if(m==null)continue;m.Body.SimplifyMacrosSafe();var il=m.Body.GetILProcessor();var f=m.Body.Instructions[0];
   il.InsertBefore(f,il.Create(OpCodes.Ldsfld,new FieldReference("Seat",I,Ctx)));il.InsertBefore(f,il.Create(OpCodes.Brfalse,f));il.InsertBefore(f,il.Create(OpCodes.Call,H("Get"+n,m.ReturnType)));il.InsertBefore(f,il.Create(OpCodes.Ret));}
  // 6. travas pontuais
  Guard(Find("CursorManager","SetCursorLock"),H("InSeat",B));
  Guard(Find("InputManager","OnActionChange"),H("SeatAction",B,O),0);
  Guard(Find("CosmeticsUnlocksManager","RewardCredits"),H("InSeat",B));
  foreach(var tn in new[]{"SteamAchievementManager","DummyAchievementManager"})foreach(var mn in new[]{"Unlock","SetProgress","IncrementProgress"})Guard(Find(tn,mn),H("InSeat",B));
  var cl=Find("CursorManager","get_CursorLocked");if(cl!=null){cl.Body.SimplifyMacrosSafe();var il=cl.Body.GetILProcessor();var f=cl.Body.Instructions[0];il.InsertBefore(f,il.Create(OpCodes.Call,H("CursorInSeat",B)));il.InsertBefore(f,il.Create(OpCodes.Brfalse,f));il.InsertBefore(f,il.Create(OpCodes.Ldc_I4_1));il.InsertBefore(f,il.Create(OpCodes.Ret));}
  int nm=0;foreach(var m in All(M.GetType("PlayerNameManager")).SelectMany(x=>x.Methods).Where(x=>x.HasBody&&x.Name.Contains("GetFallbackName")))foreach(var i in m.Body.Instructions.ToArray()){var r=i.Operand as MethodReference;if(r!=null&&r.Name=="Concat"){m.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Call,H("Name",M.TypeSystem.String,M.TypeSystem.String)));nm++;}}
  if(nm==0)Missing.Add("nome");
  var bo=Find("GameManager","BootstrapIngameSceneInternal");if(bo!=null){var il=bo.Body.GetILProcessor();var last=bo.Body.Instructions.Last();last.OpCode=OpCodes.Call;last.Operand=H("SceneReady",V);il.Append(il.Create(OpCodes.Ret));}
  var re=Find("GameManager","RegisterPlayerInternal");if(re!=null){var il=re.Body.GetILProcessor();var last=re.Body.Instructions.Last();last.OpCode=OpCodes.Ldarg_1;last.Operand=null;il.Append(il.Create(OpCodes.Call,H("AfterRegister",V,O)));il.Append(il.Create(OpCodes.Ret));foreach(var x in re.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ret&&x!=re.Body.Instructions.Last()).ToArray()){x.OpCode=OpCodes.Br;x.Operand=last;}re.Body.SimplifyMacrosSafe();}
  var le=M.Types.SelectMany(All).First(t=>t.FullName=="PlayerCosmetics/SaveData").Methods.First(x=>x.Name=="GetEquippedLoadout");
  {le.Body.SimplifyMacrosSafe();var il=le.Body.GetILProcessor();var f=le.Body.Instructions[0];il.InsertBefore(f,il.Create(OpCodes.Ldsfld,new FieldReference("Seat",I,Ctx)));il.InsertBefore(f,il.Create(OpCodes.Brfalse,f));il.InsertBefore(f,il.Create(OpCodes.Ldsfld,new FieldReference("Seat",I,Ctx)));il.InsertBefore(f,il.Create(OpCodes.Ret));}
  // 7. envolve as entradas
  foreach(var t in top){
   bool net=t.Name=="GolfCartInfo";
   foreach(var x in All(t)){
    FieldReference self=null;if(x!=t){self=x.Fields.FirstOrDefault(f=>f.Name=="<>4__this"&&!f.IsStatic&&!f.FieldType.IsValueType);if(self==null)continue;}
    foreach(var m in x.Methods.ToArray()){
     if(m.IsStatic||!m.HasBody||m.IsConstructor||m.Name.EndsWith("__s"))continue;
     if(x==t&&(m.IsGetter||m.IsSetter)&&m.Body.Instructions.Count<14)continue;
     if(x==t&&m.Name=="Weaved")continue;
     bool y=x!=t?(m.Name=="MoveNext"||ft.Contains(m)):(!m.IsPrivate||m.IsVirtual||ft.Contains(m)||Unity.Contains(m.Name)||m.Name.StartsWith("OnTrigger")||m.Name.StartsWith("OnCollision")||m.Name.StartsWith("UserCode_"));
     if(y)Wrap(m,self,false);}}}
  foreach(var n in new[]{"RegisterPlayerInternal","DeregisterPlayerInternal"}){var m=Find("GameManager",n);if(m!=null)Wrap(m,null,true);}
  foreach(var tn in new[]{"CourseManager","BNetworkManager"}){var t=M.GetType(tn);foreach(var m in t.Methods.ToArray()){if(!m.HasBody||m.IsConstructor||m.IsGetter||m.IsSetter||m.Name.EndsWith("__s")||m.Name=="ServerTryGetPlayerGuidFromConnection"||m.IsAddOn||m.IsRemoveOn||m.Body.Instructions.Count<8)continue;
     if(m.Parameters.Any(p=>p.ParameterType.Name=="NetworkConnectionToClient")&&(m.Name.StartsWith("UserCode_Rpc")||m.Name.StartsWith("InvokeUserCode_Rpc")||m.Name.StartsWith("Cmd")||m.Name.StartsWith("UserCode_Cmd")))continue;
     if(!(m.IsPublic||m.IsVirtual||ft.Contains(m)||Unity.Contains(m.Name)))continue;Wrap(m,null,true);}}
 }
}
#if TEST
static class T{static void Main(string[] a){foreach(var n in new[]{"Mirror","SharedAssembly","GameAssembly"}){var r=new DefaultAssemblyResolver();r.AddSearchDirectory(a[0]);var d=AssemblyDefinition.ReadAssembly(a[0]+"/"+n+".dll",new ReaderParameters{AssemblyResolver=r});SbgSeatsPatcher.Patch(d);d.Write(a[1]+"/"+n+".dll");}
 Console.WriteLine("wrap="+SbgSeatsPatcher.Wrapped+" religados="+SbgSeatsPatcher.Rewired+" fixos="+SbgSeatsPatcher.Fixed+" lacos="+SbgSeatsPatcher.Loops+" eventos="+SbgSeatsPatcher.Filtered+" faltando="+string.Join(",",SbgSeatsPatcher.Missing));}}
#endif
