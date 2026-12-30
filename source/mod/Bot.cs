using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;
namespace SbgSeats{
 // Bot: controla o personagem de verdade por um controle virtual. Segue o mapa, pega caixas e usa itens.
 public sealed class BotBrain{
  readonly SeatData s;readonly Gamepad pad;readonly System.Random r;readonly float skill;
  float putt=1f,ready,think,sideUntil,stuckAt,jump,planAt,useAt,useEnd,boxCheck,phaseAt,target,yawErr,powErr,want,yaw,shotYaw,deadAt;int side=1,phase,wp,stucks,itemPhase;bool shot,wasPutt,capped,planned;
  Vector3 last,shotFrom,planTo;List<Vector3> path=new List<Vector3>();ItemSpawner[] boxes;ItemSpawner box;static readonly Dictionary<ItemSpawner,int> claim=new Dictionary<ItemSpawner,int>();readonly HashSet<ItemSpawner> skip=new HashSet<ItemSpawner>();Nav.Search find;bool whole;Vector3 dirNow,mark;float markAt;int lost,whiff,lookI,falls,legBox;float legAt,legMax=30;float highAt,lookAt;Vector3 whiffAt;readonly float taste;float boxUntil,powUse,dodgeUntil,dodge;bool inPlace,moved;ItemType using_;Vector3 lastSafe;
  public static readonly System.Diagnostics.Stopwatch Cost=new System.Diagnostics.Stopwatch();public string State="";public int Shots,Used,Boxes,Rescues;
  public BotBrain(SeatData d,Gamepad p){s=d;pad=p;r=new System.Random(d.Index*977+Environment.TickCount);style=(d.Index+mix)%4;skill=(.7f+(float)r.NextDouble()*.6f)*(style==2?1.25f:style==3?.85f:1);taste=Rnd(12);}
  // jeitos de jogar: 0 comum, 1 briguento (caixas e itens), 2 afobado (forte e torto), 3 calmo (devagar e certo)
  public static int mix;public readonly int style;
  // nivel geral: sobe o erro quando os bots passam na frente das pessoas, e baixa quando ficam para tras
  public static float Level=1;static int diff=-1;static readonly float[] mult={1.3f,1,.55f};public static int Diff{get{if(diff<0)diff=Mathf.Clamp(PlayerPrefs.GetInt("Local8.bots",1),0,2);return diff;}set{diff=(value+3)%3;PlayerPrefs.SetInt("Local8.bots",diff);}}static float Now{get{return Level*mult[Diff];}}static bool Human(int i){return i==0||Ctx.S[i]!=null&&!Ctx.S[i].Bot;}static PlayerInfo Who(int i){return i==0?GameManager.LocalPlayerInfo:Ctx.S[i]!=null?Ctx.S[i].Info:null;}
  float Mult{get{var h=GolfHoleManager.MainHole;var mb=s.Info?s.Info.AsGolfer.OwnBall:null;if(!h||!mb)return Now;float best=1e9f;for(int i=0;i<9;i++){if(i==s.Index||!Human(i))continue;var p=Who(i);if(!p||!p.AsGolfer)continue;if(p.AsGolfer.MatchResolution==PlayerMatchResolution.Scored)return Now*.8f;if(p.AsGolfer.OwnBall)best=Mathf.Min(best,(p.AsGolfer.OwnBall.transform.position-h.transform.position).magnitude);}
    return Now*(best<1e8f&&(mb.transform.position-h.transform.position).magnitude+20<best?(Diff==2?1.1f:1.35f):1);}}
  public static void EndHole(){int a=int.MaxValue,n=0,ahead=0,o;for(int i=0;i<9;i++)if(Human(i)&&Race.Order.TryGetValue(i,out o))a=Mathf.Min(a,o);for(int i=1;i<9;i++)if(Ctx.S[i]!=null&&Ctx.S[i].Bot){n++;if(Race.Order.TryGetValue(i,out o)&&o<a)ahead++;}if(n==0)return;float f=(float)ahead/n;if(Diff!=2||f>.8f)Level=Mathf.Clamp(Level*(f>.5f?1.22f:f<.25f?.87f:1),.65f,1.5f);Ctx.Log("nivel dos bots: "+ahead+" de "+n+" chegaram antes das pessoas, erro agora x"+Now.ToString("0.00")+", dificuldade "+Diff);}
  float emoUntil,oopsAt;bool emo,oops;PlayerInfo prey;void Emo(PlayerInfo me,Emote e,float now,float sec){if(emo||now<oopsAt)return;emo=true;emoUntil=now+sec;oopsAt=now+12;me.SetEmoteToPlay(e);}
  static Vector3 Flat(Vector3 v){v.y=0;return v;}
  float Rnd(float a){return (float)(r.NextDouble()*2-1)*a;}
  void Send(Vector2 m,float lt,float rt,bool a=false){var g=new GamepadState{leftStick=m,leftTrigger=lt,rightTrigger=rt};if(a)g=g.WithButton(GamepadButton.South);InputSystem.QueueStateEvent(pad,g);}
  void Idle(string t){State=t;Send(Vector2.zero,0,0);phase=0;itemPhase=0;}
  public void NewScene(){claim.Clear();skip.Clear();find=null;lost=0;markAt=0;whiff=0;falls=0;legBox=0;legAt=0;inHole=0;fear=0;trap=0;driver=false;itemPhase=0;prey=null;shotFrom=Vector3.zero;gone=false;badLand.Clear();aim=null;highAt=0;lookI=0;boxes=null;box=null;path.Clear();planned=false;phase=0;itemPhase=0;shot=false;}
  static float YawOf(Vector3 v){return v.sqrMagnitude>.0001f?Quaternion.LookRotation(v).eulerAngles.y:0;}
  Vector2 Stick(Vector3 dir,OrbitCameraModule o,float mag){var q=Quaternion.Euler(0,-o.Yaw,0)*dir.normalized;return new Vector2(q.x,q.z)*mag;}
  // ---- itens ----
  static readonly HashSet<ItemType> Atk=new HashSet<ItemType>{ItemType.DuelingPistol,ItemType.ElephantGun,ItemType.RocketLauncher,ItemType.FreezeBomb,ItemType.Railgun,ItemType.Fireball,ItemType.Switcheroo,ItemType.Thunderstorm,ItemType.FlashCamera,ItemType.Wall};
  static bool Aim(ItemType t){return Atk.Contains(t);}
  // sem mirar, alguns itens so fazem um floreio e nao gastam: para esses, segura a mira
  static bool Hold(ItemType t){if(Aim(t))return true;if(t==ItemType.SpringBoots||t==ItemType.Landmine)return false;ItemData d;return GameManager.AllItems.TryGetItemData(t,out d)&&d.NonAimUse!=ItemNonAimingUse.Use;}
  static int Max{get{return GameManager.PlayerInventorySettings.MaxItems;}}
  static ItemType Slot(PlayerInventory v,int i){return v.GetEffectiveSlot(i).itemType;}
  static int Count(PlayerInventory v){int n=0;for(int i=0;i<Max;i++)if(Slot(v,i)!=ItemType.None)n++;return n;}
  static int Uses(PlayerInventory v,ItemType t){int n=0;for(int i=0;i<Max;i++)if(Slot(v,i)==t)n+=v.GetEffectiveSlot(i).remainingUses;return n;}
  static int Find(PlayerInventory v,ItemType t){for(int i=0;i<Max;i++)if(Slot(v,i)==t)return i;return -1;}
  static float Reach(ItemType t){var g=GameManager.ItemSettings;switch(t){case ItemType.DuelingPistol:return Mathf.Min(45,g.DuelingPistolMaxShotDistance*.8f);case ItemType.ElephantGun:return Mathf.Min(24,g.ElephantGunMaxShotDistance*.6f);case ItemType.RocketLauncher:return Mathf.Min(80,g.RocketLauncherLockOnMaxDistance*.9f);case ItemType.Switcheroo:return Mathf.Min(70,g.SwitcherooLockOnMaxDistance*.9f);case ItemType.Railgun:return Mathf.Min(90,g.RailgunMaxShotDistance*.6f);case ItemType.Fireball:return Mathf.Min(40,g.FireballMaxAimingDistance);case ItemType.Thunderstorm:return Mathf.Min(60,g.ThunderstormMaxDistance*.85f);case ItemType.FlashCamera:return g.FlashCameraMaxRange*.7f;case ItemType.Wall:return Mathf.Min(30,g.WallMaxDistance*.9f);default:return 32;}}
  static float ToHole(PlayerInfo p){var h=GolfHoleManager.MainHole;var b=p&&p.AsGolfer?p.AsGolfer.OwnBall:null;return h&&b?(b.transform.position-h.transform.position).magnitude:9999;}
  static bool Busy(PlayerInfo p){var g=p.AsGolfer;return g.IsAimingSwing||g.IsAimingSwingNetworked()||g.IsChargingSwing||g.IsSwinging;}
  // quem vale a pena acertar: perto, a vista, na frente da corrida ou prestes a tacar. Evita repetir a mesma pessoa
  PlayerInfo last_;float lastAt;
  PlayerInfo Victim(PlayerInfo me,float max,bool closerToMyBall=false){PlayerInfo b=null;float bs=1e9f,mine=ToHole(me);foreach(var p in s.Remotes){if(!p||!p.Movement||!p.Movement.IsVisible||p.AsGolfer.IsMatchResolved||p.AsSpectator.IsSpectating||p.Movement.IsKnockedOutOrRecovering||p.Movement.IsRespawningOrDrowning||p.IsElectromagnetShieldActive||p.Movement.KnockoutImmunityStatus.hasImmunity)continue;var d=p.transform.position-me.transform.position;float m=d.magnitude;if(m<3.5f||m>max)continue;
    if(closerToMyBall){var ob=me.AsGolfer.OwnBall;if(!ob||(p.transform.position-ob.transform.position).magnitude+20>(me.transform.position-ob.transform.position).magnitude)continue;}
    RaycastHit hit;var eye=me.transform.position+Vector3.up*1.5f;var to=p.transform.position+Vector3.up*1f-eye;if(Physics.Raycast(eye,to.normalized,out hit,to.magnitude-1,~0,QueryTriggerInteraction.Ignore)&&!hit.collider.GetComponentInParent<PlayerInfo>())continue;
    float sc=m-(ToHole(p)<mine?18:0)-(Busy(p)?22:0)+(p==last_&&Time.time-lastAt<25?35:0)+(float)r.NextDouble()*12;if(sc<bs){b=p;bs=sc;}}return b;}
  bool Leader(PlayerInfo me){float mine=ToHole(me);foreach(var p in s.Remotes)if(p&&p.AsGolfer&&!p.AsGolfer.IsMatchResolved&&ToHole(p)<mine)return false;return true;}
  bool Safe(Vector3 p,Vector3 dir,float l){dir=Flat(dir).normalized;return dir.sqrMagnitude>.5f&&Nav.Clear(p,p+dir*l);}
  // hora certa de cada item. "far" = distancia ate a bola (0 = ja estou nela)
  bool Good(ItemType t,PlayerInfo me,float far){var p=me.transform.position;float hole=ToHole(me);switch(t){
    case ItemType.Coffee:return far>35;
    case ItemType.SpringBoots:return far>32&&whole&&Safe(p,dirNow,24);
    case ItemType.JumboBurger:return far>6&&far<45&&Near(me,16)||far<12&&hole>120;
    case ItemType.OrbitalLaser:return !Leader(me);
    case ItemType.Landmine:return Near(me,12)&&far>10||far>2&&far<9&&Near(me,25);
    case ItemType.SmokeBomb:return Near(me,14);
    case ItemType.Electromagnet:foreach(var q in s.Remotes)if(q&&q.Movement&&q.Movement.IsVisible&&(q.transform.position-p).sqrMagnitude<35*35&&q.Inventory&&q.Inventory.IsAimingItemNetworked())return true;return far<4&&Near(me,18);
    case ItemType.Airhorn:{float a=GameManager.ItemSettings.AirhornRange*.8f;foreach(var q in s.Remotes)if(q&&q.AsGolfer&&!q.AsGolfer.IsMatchResolved&&(q.transform.position-p).sqrMagnitude<a*a&&Busy(q))return true;return false;}
    case ItemType.Switcheroo:return Victim(me,Reach(t),true)||r.NextDouble()<.04&&Victim(me,Reach(t));
    case ItemType.Wall:{var w=Victim(me,Reach(t));return w&&Busy(w);}
    default:return Aim(t)&&Victim(me,Reach(t));}}
  int before,fails;float rawErr,shotErr,shotDist,aimErr,noiseY,noiseP,fireAt;ItemType failed;
  bool Items(PlayerInfo me,OrbitCameraModule orb,float now,float far,Vector2 run){
   var v=me.Inventory;var g=GameManager.ItemSettings;
   if(itemPhase==0){if(now<useAt)return false;useAt=now+.35f;
    for(int i=0;i<Max;i++){var t=Slot(v,i);if(t==ItemType.None||t==ItemType.RocketDriver)continue;
     if(t==ItemType.GolfCart||t==failed&&fails>=3){if(v.TrySelectItemSlot(i,false)){v.DropItem();useAt=now+2;fails=0;}return false;}
     if(!Good(t,me,far))continue;if(!v.TrySelectItemSlot(i,false))continue;
     using_=t;itemPhase=1;before=Uses(v,t);prey=Aim(t)?Victim(me,Reach(t),t==ItemType.Switcheroo)??Victim(me,Reach(t)):null;if(prey){last_=prey;lastAt=now;}float er=1.6f*skill*Mult;noiseY=Rnd(er);noiseP=Rnd(er*.6f);if(Aim(t)&&r.NextDouble()<(Diff==0?.5:Diff==1?.3:.12)){noiseY=(r.NextDouble()<.5?-1:1)*(9+11*(float)r.NextDouble());} // atirou afobado: erra como gente
     fireAt=now+(Aim(t)?.55f+.5f*skill:.4f);useEnd=now+(Aim(t)?2.6f:1f);aimErr=99;return true;}
    return false;}
   State="item "+using_;bool hold=Hold(using_);var stay=hold&&Aim(using_)?Vector2.zero:run;
   if(Aim(using_)&&itemPhase<3&&prey){ // mira pela camera, como o jogo faz
    var cam=s.Index>0&&s.Cam?s.Cam:GameManager.Camera;float body=using_==ItemType.Thunderstorm||using_==ItemType.Wall?.1f:using_==ItemType.FreezeBomb?.3f:1f;var goal=prey.transform.position+Vector3.up*body;float far2=(goal-me.transform.position).magnitude;
    if(prey.Rigidbody)goal+=prey.Rigidbody.linearVelocity*(using_==ItemType.Fireball?far2/Mathf.Max(10,g.FireballLaunchSpeed)+.0f:using_==ItemType.FreezeBomb?far2/Mathf.Max(10,g.FreezeBombShotSpeed):using_==ItemType.Railgun?.1f:.05f);if(using_==ItemType.FreezeBomb)goal+=Vector3.up*far2*.05f;
    if(cam){var d=goal-cam.transform.position;var f=cam.transform.forward;float dy=Mathf.DeltaAngle(YawOf(Flat(f)),YawOf(Flat(d))),pc=-Mathf.Asin(Mathf.Clamp(f.y,-1,1))*Mathf.Rad2Deg,pd=-Mathf.Atan2(d.y,Mathf.Max(.1f,Flat(d).magnitude))*Mathf.Rad2Deg,dp=pd-pc;rawErr=Mathf.Max(Mathf.Abs(dy),Mathf.Abs(dp));dy+=noiseY;dp+=noiseP;aimErr=Mathf.Max(Mathf.Abs(dy),Mathf.Abs(dp));
     float k=1-Mathf.Exp(-9*Time.deltaTime),lim=260*Time.deltaTime;dy=Mathf.Clamp(dy*k,-lim,lim);dp=Mathf.Clamp(dp*k,-lim,lim);FirstPersonCameraModule fp;
     // a luneta do Railgun usa outra camera, em primeira pessoa
     if(CameraModuleController.CurrentModuleType==CameraModuleType.FirstPerson&&CameraModuleController.TryGetFirstPersonModule(out fp)){fp.SetYaw(fp.Yaw+dy);fp.SetPitch(Mathf.Clamp(fp.Pitch+dp,-60,75));}else{orb.SetYaw(orb.Yaw+dy);orb.SetPitch(Mathf.Clamp(orb.Pitch+dp,-60,75));}}}
   if(itemPhase==1){Send(stay,hold?1:0,0);float ok=using_==ItemType.RocketLauncher||using_==ItemType.Switcheroo||using_==ItemType.FlashCamera?9:using_==ItemType.Thunderstorm||using_==ItemType.Wall?6:4.5f;
    bool gone=Aim(using_)&&(!prey||prey.Movement.IsKnockedOutOrRecovering||prey.AsGolfer.IsMatchResolved);
    if(gone||now>useEnd&&Aim(using_)&&aimErr>ok*2){itemPhase=0;useAt=now+6;v.TryDeselectItem(false,false);Ctx.Log("item P"+(s.Index+1)+" "+using_+": desistiu, erro "+aimErr.ToString("0"));return true;}
    if(now>fireAt&&(!Aim(using_)||aimErr<ok)||now>useEnd){itemPhase=2;shotErr=rawErr;shotDist=prey?(prey.transform.position-me.transform.position).magnitude:0;useEnd=now+(using_==ItemType.Railgun?g.RailgunChargeDuration+.35f:using_==ItemType.Fireball?g.FireballChargeDuration+.5f:.3f);Used++;}return true;}
   if(itemPhase==2){Send(stay,hold?1:0,1);if(now>useEnd){itemPhase=3;useEnd=now+(using_==ItemType.ElephantGun||using_==ItemType.JumboBurger?1.6f:1.1f);}return true;}
   Send(hold&&Aim(using_)?Vector2.zero:run,0,0);if(now>useEnd){itemPhase=0;int after=Uses(v,using_);bool did=after<before;if(did){if(failed==using_)fails=0;}else{if(failed!=using_)fails=0;failed=using_;fails++;}
     bool hit=prey&&prey.Movement&&prey.Movement.IsKnockedOutOrRecovering;Ctx.Log("item P"+(s.Index+1)+" "+using_+": "+(did?"usou":"NAO saiu")+(Aim(using_)?", erro "+shotErr.ToString("0.0")+" a "+shotDist.ToString("0")+" m"+(hit?", ACERTOU":""):""));
     float wait=BotBrain.Diff==0?9:style==1?3:5;useAt=now+(did?after>0&&hit==false&&Aim(using_)?1.2f:wait+(float)r.NextDouble()*wait*1.5f:1.5f);if(hit&&r.NextDouble()<.6)Emo(me,Emote.PointAndLaugh,now,1.6f);prey=null;if(v.EquippedItemIndex>=0)v.TryDeselectItem(false,false);}return true;}
  bool Near(PlayerInfo me,float d){foreach(var p in s.Remotes)if(p&&p.Movement&&p.Movement.IsVisible&&(p.transform.position-me.transform.position).sqrMagnitude<d*d)return true;return false;}
  // ---- caixas ----
  // bola num lugar alto (ponte, muro, teto de carro) ou presa: sobe ate ela
  bool Rescue(PlayerInfo me,Vector3 ball,float now,string why){highAt=0;whiff=0;Vector3 t;float far0=Flat(ball-me.transform.position).magnitude,dy0=ball.y-me.transform.position.y;if(!Nav.Beside(ball,me.transform.position,out t))return false;me.Movement.Teleport(t+Vector3.up*.25f,Quaternion.LookRotation(Flat(ball-t).sqrMagnitude>.01f?Flat(ball-t):Vector3.forward),true);Rescues++;planned=false;phase=0;path.Clear();Ctx.Log("resgate P"+(s.Index+1)+": "+why+", a "+far0.ToString("0")+" m, desnivel "+dy0.ToString("0"));return true;}
  void DropBox(bool failed){if(!box)return;if(failed)skip.Add(box);claim.Remove(box);box=null;planned=false;boxCheck=Time.time+(failed?4:2);}
  void PickBox(PlayerInfo me,Vector3 goal,float now){
   if(box){if(!box.hasItemBox){Boxes++;legBox++;DropBox(false);}else if(now>boxUntil)DropBox(true);return;}
   if(now<boxCheck||legBox>=(inHole<4?2:1)+(style==1?2:0))return;boxCheck=now+.7f;if(boxes==null)boxes=UnityEngine.Object.FindObjectsByType<ItemSpawner>(FindObjectsSortMode.None);if(Count(me.Inventory)>=Max)return;
   var p=me.transform.position;float direct=Flat(goal-p).magnitude,best=1e9f;ItemSpawner pick=null;foreach(var b in boxes){int o;if(!b||!b.hasItemBox||skip.Contains(b)||claim.TryGetValue(b,out o)&&o!=s.Index)continue;var bp=b.transform.position;if(Mathf.Abs(bp.y-p.y)>9)continue;float a=Flat(bp-p).magnitude,c=Flat(goal-bp).magnitude,extra=a+c-direct;if(a>45||extra>(Count(me.Inventory)==0?24:11))continue;if(a+extra<best){best=a+extra;pick=b;}}
   if(pick){box=pick;claim[pick]=s.Index;planned=false;boxUntil=now+4+best/4;}}
  // ---- caminhada ----
  void Walk(PlayerInfo me,OrbitCameraModule orb,Vector3 goal,float now,Vector3 ball){
   var p=me.transform.position;float dist=Flat(goal-p).magnitude;
   if(find==null&&(!planned||(planTo-goal).sqrMagnitude>9||now>planAt)){find=new Nav.Search(p,goal,s.Index);planned=true;planTo=goal;planAt=now+9;}
   if(find!=null){if(Nav.Budget())find.Step();if(find.Done){path=find.Path;whole=find.Whole;find=null;wp=0;lookI=0;if(whole)planAt=now+30;for(int i=0;i<path.Count&&i<8;i++)if(Flat(path[i]-p).magnitude<2.2f)wp=i;if(!whole&&box&&dist>6){DropBox(true);return;}}}
   if(path.Count==0&&find!=null){State="pensando";var ahead=Flat(goal-p).normalized;markAt=now+5;mark=p;stuckAt=now;if(dist>8&&Nav.Clear(p,p+ahead*3.5f)){orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,YawOf(ahead),220*Time.deltaTime));Send(Stick(ahead,orb,1),0,0);}else Send(Vector2.zero,0,0);return;}
   if(whole&&wp<path.Count&&Flat(path[wp]-p).magnitude>9)planAt=Mathf.Min(planAt,now+.5f);
   if(legAt==0){legAt=now;legMax=15+Flat(ball-p).magnitude/4+(box?8:0);}else if(now-legAt>legMax&&dist>6){legAt=now;DropBox(true);if(Rescue(me,ball,now,"demora"))return;}
   // caminho a pe nao chega (rio, abismo) ou ja caiu duas vezes tentando
   if(find==null&&!whole&&path.Count>0&&dist>3&&Flat(path[path.Count-1]-p).magnitude<2.2f){if(box){DropBox(true);return;}if(Rescue(me,ball,now,"sem caminho"))return;}
   if(falls>=2){falls=0;if(Rescue(me,ball,now,"caiu 2x"))return;}
   while(wp<path.Count-1&&Flat(path[wp]-p).magnitude<1.7f)wp++;
   int look=Mathf.Clamp(lookI,wp,Mathf.Max(wp,path.Count-1));if(now>=lookAt||find!=null){lookAt=now+.12f+.03f*(s.Index%4);look=wp;for(int i=Mathf.Min(path.Count-1,wp+7);i>wp;i--)if(Nav.Clear(p,path[i])){look=i;break;}lookI=look;}wp=Mathf.Max(wp,look-1);
   var to=path.Count>0?path[look]:goal;var dir=Flat(to-p);if(dir.magnitude<.4f)dir=Flat(goal-p);
   if(Flat(p-last).magnitude>.8f){last=p;stuckAt=now;stucks=0;}
   if(now-stuckAt>.8f&&now>sideUntil){side=-side;sideUntil=now+.45f+.3f*Mathf.Min(stucks,3);jump=now;stuckAt=now;if(++stucks>2){Nav.Bad(p+dir.normalized*1.5f);planAt=0;stucks=0;}}
   // sem progresso de verdade: larga a caixa, depois volta ao caminho
   if(markAt==0){mark=p;markAt=now+5;}else if(now>markAt){bool still=Flat(p-mark).magnitude<4;mark=p;markAt=now+5;if(!still)lost=0;else if(box)DropBox(true);else{planAt=0;if(++lost>=2){lost=0;var t=whole&&path.Count>0?path[Mathf.Min(path.Count-1,wp+4)]:ball+Vector3.back*1.2f;me.Movement.Teleport(t+Vector3.up*.4f,Quaternion.LookRotation(Flat(ball-t).sqrMagnitude>.01f?Flat(ball-t):Vector3.forward),true);Rescues++;planned=false;Nav.Bad(p);Ctx.Log("resgate P"+(s.Index+1)+": preso, a "+dist.ToString("0")+" m, caminho "+(whole?"ok":"parcial"));}}}
   var f=dir.normalized;foreach(var o in s.Remotes){if(!o||!o.Movement||!o.Movement.IsVisible)continue;var a=Flat(p-o.transform.position);float m0=a.magnitude;if(m0<2.4f&&m0>.05f)f+=a/m0*(1-m0/2.4f)*.8f;}f=f.sqrMagnitude>.01f?f.normalized:dir.normalized;
   // desvia de arvores e muros antes de encostar
   RaycastHit hit;bool low=false;if(now>sideUntil&&Physics.SphereCast(p+Vector3.up*.9f,.35f,f,out hit,1.9f,~0,QueryTriggerInteraction.Ignore)&&hit.normal.y<.55f&&!hit.collider.transform.IsChildOf(me.transform)&&!hit.collider.GetComponentInParent<GolfBall>()&&!hit.collider.GetComponentInParent<PlayerInfo>()){
     low=!Physics.Raycast(p+Vector3.up*1.7f,f,1.9f);if(low&&hit.distance<1.1f)jump=now;else if(!low){var a=Vector3.Cross(Vector3.up,hit.normal);if(Vector3.Dot(a,f)<0)a=-a;f=(a+f*.25f).normalized;}}
   if(now<sideUntil)f=(Quaternion.Euler(0,80*side,0)*f+f*.2f).normalized;
   if(now<dodgeUntil){var c=Quaternion.Euler(0,dodge,0)*f;if(Nav.Ahead(p,c,1.5f))f=c;else dodgeUntil=0;}
   if(!Nav.Ahead(p,f,1.5f)){bool got=false;foreach(int an in new[]{35,-35,70,-70,110,-110}){int a1=side*an;var c=Quaternion.Euler(0,a1,0)*f;if(Nav.Ahead(p,c,1.5f)){f=c;got=true;dodge=a1;dodgeUntil=now+.6f;break;}}if(!got&&Nav.Ahead(p,Vector3.zero,0)){State="beira";planAt=Mathf.Min(planAt,now+1);Send(Vector2.zero,0,0);return;}}
   dirNow=dirNow.sqrMagnitude<.01f?f:Vector3.RotateTowards(dirNow,f,9*Time.deltaTime,1);f=dirNow;
   if(itemPhase==0||!Aim(using_)||itemPhase==3){orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,YawOf(f),220*Time.deltaTime));orb.SetPitch(12);} // mirando: a camera e do item
   var m=Stick(f,orb,1);if(itemPhase>0||dist>2){if(Items(me,orb,now,dist,m))return;}
   State=(box?"caixa ":"bola ")+dist.ToString("0")+"m"+(whole?"":"?");Send(m,0,0,now-jump<.12f);}
  // ---- tacada: testa varios voos possiveis e fica com o que termina mais perto do buraco em lugar seguro ----
  Aimer aim;readonly List<Vector3> badLand=new List<Vector3>();bool driver;float driverAt;SwingType kind=SwingType.Regular;Vector3 landAt,wasAt,outAt;bool gone;int fear;float flew,pitchUse=45;
  // folga: comeca solto e variado; vai acertando mais a cada tacada do buraco, e na contagem final
  int inHole;float Slack{get{return skill*Mult/(1+.35f*Mathf.Min(fear,3))*Mathf.Clamp(1.05f-inHole*.1f,.4f,1)*(CourseManager.MatchState==MatchState.CountingDownToEnd?.6f:1);}}
  static Vector3 Spot(Vector3 bp,float y){return bp-Quaternion.Euler(0,y,0)*Flat(GameManager.GolfSettings.GetLocalPlayerEffectiveSwingHitBoxLocalCenter());}
  static bool Room(Vector3 bp,float y){Vector3 q;return Nav.Stand(Spot(bp,y),bp.y,out q);}
  void Choose(GolfBall ball,Vector3 bp,Vector3 hole,float vmax){
   var d=Flat(hole-bp);wasPutt=Room(bp,YawOf(d))&&(d.magnitude<7&&Mathf.Abs(hole.y-bp.y)<1.2f||d.magnitude<20&&Mathf.Abs(hole.y-bp.y)<1&&Nav.Clear(bp,hole));shotYaw=YawOf(d);want=d.magnitude;aim=null;if(wasPutt)return;
   var w=ball.AsEntity.AsHittable.settings.Wind;aim=new Aimer(bp,hole,vmax,new SwingMe{Wf=w?w.WindFactor:0,Cw=w?w.CrossWindFactor:0},Mathf.Abs(taste)*.5f,badLand){seed=s.Index*31+Shots,Room=y=>Room(bp,y),Rng=r,Kind=kind,Fear=Mathf.Min(fear,3),Loose=(1+Slack*(style==2?18:style==3?6:12))/(1+fear)};}
  // cai sempre no mesmo lugar, junto da bola (lava, serra...): bola e bot voltam para onde a ultima tacada saiu
  int trap;float trapAt;void Trap(PlayerInfo me,GolfBall ball,float now){if(now<trapAt||shotFrom==Vector3.zero||(ball.transform.position-me.transform.position).magnitude>9)return;trapAt=now+3.5f;if(++trap<3)return;trap=0;
   Vector3 t;if((ball.transform.position-shotFrom).magnitude<3||!Nav.Beside(shotFrom,shotFrom,out t)){Ctx.Log("P"+(s.Index+1)+" cai junto da bola e nao ha para onde voltar");return;}
   var b=shotFrom+Vector3.up*.15f;ball.AsEntity.InformWillTeleport();ball.transform.position=b;if(ball.Rigidbody){ball.Rigidbody.position=b;ball.Rigidbody.linearVelocity=Vector3.zero;ball.Rigidbody.angularVelocity=Vector3.zero;}ball.AsEntity.InformTeleported();
   if(badLand.Count<20)badLand.Add(landAt);fear++;shot=false;phase=0;planned=false;path.Clear();me.Movement.Teleport(t+Vector3.up*.25f,Quaternion.LookRotation(Flat(shotFrom-t).sqrMagnitude>.01f?Flat(shotFrom-t):Vector3.forward),true);Rescues++;Ctx.Log("P"+(s.Index+1)+" preso junto da bola: voltou para a tacada anterior");}
  public void Tick(){
   Cost.Start();try{Run();}finally{Cost.Stop();}}
  void Run(){
   var info=s.Info;if(!info||!info.AsGolfer||!info.AsGolfer.IsInitialized||!info.Movement){Idle("esperando");return;}
   var g=info.AsGolfer;var ball=g.OwnBall;var hole=GolfHoleManager.MainHole;var st=CourseManager.MatchState;float now=Time.time;
   if(SingletonBehaviour<DrivingRangeManager>.HasInstance||!ball||!hole||g.IsMatchResolved||info.AsSpectator.IsSpectating||(st!=MatchState.Ongoing&&st!=MatchState.CountingDownToEnd&&st!=MatchState.Overtime)){Idle("parado");
#if TESTE
    if(!s.Bot&&info.AsSpectator.IsSpectating&&now%4<.15f)InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.RightShoulder));
#endif
    return;}
   if(info.Movement.IsRespawningOrDrowning||!info.Movement.IsVisible){if(now-deadAt>4){Trap(info,ball,now);falls++;Nav.Bad(lastSafe);deadAt=now;}planned=false;DropBox(false);Idle("renascendo");return;}
   if(info.Movement.IsKnockedOutOrRecovering){Trap(info,ball,now);Idle("caido");return;}
   lastSafe=info.transform.position;
   OrbitCameraModule orb;int p=Ctx.EnterSeat(s.Index);
   try{
    if(!CameraModuleController.TryGetOrbitModule(out orb)||!orb){Idle("sem camera");return;}
    Vector3 me=info.transform.position,bp=ball.transform.position;float vel=ball.Rigidbody?ball.Rigidbody.linearVelocity.magnitude:0;
    if(shot){flew=Mathf.Max(flew,Flat(bp-shotFrom).magnitude);if(!gone&&(bp-wasAt).magnitude>Mathf.Max(12,150*Time.deltaTime)){gone=true;outAt=wasAt;}}wasAt=bp;
    if(g.IsSwinging){State="tacando";if(shot&&g.swingReleaseTimestamp>0&&flew<.05f)g.swingPowerTimestamp=g.swingReleaseTimestamp-Aimer.Time(target,kind);Send(Vector2.zero,0,0);return;}
    if(shot&&vel<.25f&&now-phaseAt>1.2f){shot=false;if(gone&&Flat(bp-landAt).magnitude<25)gone=false;if((gone||oops)&&r.NextDouble()<.7)Emo(info,Emote.Facepalm,now,1.6f);else if(want>40&&Flat(hole.transform.position-bp).magnitude<6&&r.NextDouble()<.7)Emo(info,Emote.FistPump,now,1.4f);oops=false;if(gone){fear++;if(badLand.Count<20)badLand.Add(outAt);}float real=Flat(bp-shotFrom).magnitude;if(flew>4&&real<2.5f){if(badLand.Count<20)badLand.Add(landAt);whiff=0;}else if((bp-shotFrom).magnitude<.4f){if(++whiff>=2)Rescue(info,bp,now,"errou 2x");}else whiff=0;if(real>.3f&&want>.5f){if(wasPutt)putt=Mathf.Clamp(putt*Mathf.Clamp(Mathf.Sqrt(want/real),.8f,1.25f),.3f,3);else{float er=Flat(bp-landAt).magnitude;if(er>30&&badLand.Count<20)badLand.Add(landAt);Ctx.Log("tacada P"+(s.Index+1)+": buraco "+Flat(hole.transform.position-shotFrom).magnitude.ToString("0")+">"+Flat(hole.transform.position-bp).magnitude.ToString("0")+" m, previsto "+want.ToString("0")+" m, real "+real.ToString("0")+" m, erro "+Flat(bp-landAt).magnitude.ToString("0")+" m, forca "+target.ToString("0.00")+", altura "+(landAt.y-shotFrom.y).ToString("0")+(gone?(oops?" (tacada feia)":"")+" PERDEU a "+Flat(outAt-landAt).magnitude.ToString("0")+" m do alvo, medo "+fear:""));}}}
    if(emo){if(now<emoUntil){State="gesto";Send(Vector2.zero,0,0);return;}emo=false;info.CancelEmote(false);}
    var go0=Flat(bp-me);
    // perto no mapa, mas a bola esta em cima (ou embaixo): ainda nao chegou
    float dy=bp.y-me.y;bool level=dy<1.3f&&dy>-1.6f;if(level||go0.magnitude>9||vel>.7f)highAt=0;else if(highAt==0)highAt=now;else if(now-highAt>6)Rescue(info,bp,now,"altura");
    if(!level&&phase>0&&phase<3)phase=0;
    if(phase==0&&(go0.magnitude>2.2f||vel>.7f||!level)){ready=0;if(info.Inventory.EquippedItemIndex>=0&&itemPhase==0&&go0.magnitude<6)info.Inventory.TryDeselectItem(false,false);
     if(go0.magnitude>9)PickBox(info,bp,now);else DropBox(false);Walk(info,orb,box?box.transform.position:bp,now,bp);return;}
    if(itemPhase>0){Items(info,orb,now,0,Vector2.zero);if(itemPhase>0)return;}
    if(phase==0&&!driver&&Items(info,orb,now,0,Vector2.zero))return;
    if(phase==0&&!driver){int sl=Find(info.Inventory,ItemType.RocketDriver);if(sl>=0&&(hole.transform.position-bp).magnitude>170&&info.Inventory.TrySelectItemSlot(sl,false)){driver=true;driverAt=now;}}
    if(driver){var eq=info.Inventory.GetEffectivelyEquippedItem();if(now-driverAt<.6f){Send(Vector2.zero,0,0);return;}if(eq!=ItemType.RocketDriver)driver=false;}
    if(!driver&&info.Inventory.EquippedItemIndex>=0)info.Inventory.TryDeselectItem(false,false);
    var ss=ball.AsEntity.AsHittable.SwingSettings;float rule=MatchSetupRules.GetValue(MatchSetupRules.Rule.SwingPower),gr=-Physics.gravity.y;
    // so planeja a proxima depois que a bola parou de vez e a anterior foi avaliada
    if(phase==0&&shot){if(now-phaseAt<14){State="bola parando";Send(Vector2.zero,0,0);return;}shot=false;}
    if(phase==0){kind=g.GetSwingType();phase=1;inPlace=false;moved=false;phaseAt=now;ready=0;think=.5f+(float)r.NextDouble()*1.6f*skill;Choose(ball,bp,hole.transform.position,ss.MaxPowerSwingHitSpeed*rule);oops=false;yaw=shotYaw+Rnd(3)*Slack;powErr=1+Rnd(.18f)*Slack;if(style==2)think*=.5f;else if(style==3)think*=1.5f;}
    if(aim!=null){State="calculando";aim.Step(9);if(!aim.Done){phaseAt=now;Send(Vector2.zero,0,0);return;}var b=aim.Best;aim=null;shotYaw=b.Yaw;pitchUse=b.Pitch;powUse=b.Power;landAt=b.End;want=Flat(b.End-bp).magnitude;yaw=shotYaw+Rnd(5)*Slack;powErr=1+Rnd(.1f)*Slack;if(want>40&&inHole<7&&r.NextDouble()<.08*Mult*skill){oops=true;if(r.Next(2)==0)powErr*=.5f+.25f*(float)r.NextDouble();else yaw+=(r.Next(2)==0?-1:1)*(12+10*(float)r.NextDouble());}}
    var stand=bp-Quaternion.Euler(0,yaw,0)*Flat(GameManager.GolfSettings.GetLocalPlayerEffectiveSwingHitBoxLocalCenter());var go=Flat(stand-me);float far=go.magnitude;
    if(go0.magnitude>4.5f){phase=0;planned=false;return;}
    orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,yaw,300*Time.deltaTime));orb.SetPitch(12);bool al=Mathf.Abs(Mathf.DeltaAngle(orb.Yaw,yaw))<1.2f;
    if(phase==1){State="mirando";
     float pitch=wasPutt?0:pitchUse;if(Mathf.Abs(g.SwingPitch-pitch)>.5f)g.SetPitch(pitch);
     float vmax=(wasPutt?ss.MaxPowerPuttHitSpeed:ss.MaxPowerSwingHitSpeed)*rule;float v=wasPutt?Mathf.Sqrt(2*2.2f*(want+.6f))*putt:0;float raw=(wasPutt?v/Mathf.Max(1,vmax):powUse)*powErr;capped=raw>.97f;target=wasPutt||kind==SwingType.Regular?Mathf.Clamp(raw,.05f,.97f):Mathf.Clamp(raw,Aimer.Low(kind),Aimer.High(kind));
     if(far<.3f)inPlace=true;else if(far>.7f)inPlace=false;bool close=inPlace;Send(close?Vector2.zero:Stick(go,orb,Mathf.Clamp(far*1.1f,.3f,1)),far<1.2f?1:0,0);
     if(al&&close){if(ready==0)ready=now;}else ready=0;
     if(ready>0&&now-ready>think){phase=2;phaseAt=now;}else if(now-phaseAt>2.6f&&!close&&!moved&&far<3){moved=true;Vector3 q;if(Nav.Stand(stand,bp.y,out q))info.Movement.Teleport(q+Vector3.up*.05f,Quaternion.Euler(0,yaw,0),true);}
     else if(now-phaseAt>7){if(far<1){phase=2;phaseAt=now;}else{phase=0;planned=false;jump=now;}}return;}
    if(phase==2){State="carregando";Send(Vector2.zero,1,1);if(g.IsChargingSwing&&g.SwingNormalizedPower>=target*.8f||now-phaseAt>4.5f){phase=3;phaseAt=now;shot=true;shotFrom=bp;trap=0;gone=false;flew=0;Shots++;inHole++;if(kind!=SwingType.Regular)Ctx.Log("tacada especial P"+(s.Index+1)+": "+kind);falls=0;legBox=0;legAt=0;}return;}
    State="soltou";Send(Vector2.zero,1,0);if(now-phaseAt>.8f){phase=0;ready=0;planned=false;driver=false;}
   }catch(Exception e){Ctx.Once("bot P"+(s.Index+1)+": "+e);Send(Vector2.zero,0,0);phase=0;itemPhase=0;}finally{Ctx.Exit(p);}}
 }
}
