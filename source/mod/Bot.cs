using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;
namespace SbgSeats{
 // Bot: controla o personagem de verdade por um controle virtual. Segue o mapa, pega caixas e usa itens.
 public sealed class BotBrain{
  readonly SeatData s;readonly Gamepad pad;readonly System.Random r;readonly float skill;
  float putt=1f,ready,think,sideUntil,stuckAt,jump,planAt,useAt,useEnd,boxCheck,phaseAt,target,yawErr,powErr,want,yaw,shotYaw,deadAt;int side=1,phase,wp,stucks,itemPhase;bool shot,wasPutt,capped,planned;
  Vector3 last,shotFrom,planTo;List<Vector3> path=new List<Vector3>();ItemSpawner[] boxes;ItemSpawner box;static readonly Dictionary<ItemSpawner,int> claim=new Dictionary<ItemSpawner,int>();readonly HashSet<ItemSpawner> skip=new HashSet<ItemSpawner>();Nav.Search find;bool whole;Vector3 dirNow,mark;float markAt;int lost,whiff,lookI,falls,legBox;float legAt;float highAt,lookAt;Vector3 whiffAt;readonly float taste;float boxUntil,powUse,dodgeUntil,dodge;bool inPlace,moved;ItemType using_;Vector3 lastSafe;
  public static readonly System.Diagnostics.Stopwatch Cost=new System.Diagnostics.Stopwatch();public string State="";public int Shots,Used,Boxes,Rescues;
  public BotBrain(SeatData d,Gamepad p){s=d;pad=p;r=new System.Random(d.Index*977+Environment.TickCount);skill=.6f+(float)r.NextDouble()*.7f;taste=Rnd(12);}
  static Vector3 Flat(Vector3 v){v.y=0;return v;}
  float Rnd(float a){return (float)(r.NextDouble()*2-1)*a;}
  void Send(Vector2 m,float lt,float rt,bool a=false){var g=new GamepadState{leftStick=m,leftTrigger=lt,rightTrigger=rt};if(a)g=g.WithButton(GamepadButton.South);InputSystem.QueueStateEvent(pad,g);}
  void Idle(string t){State=t;Send(Vector2.zero,0,0);phase=0;itemPhase=0;}
  public void NewScene(){claim.Clear();skip.Clear();find=null;lost=0;markAt=0;whiff=0;falls=0;legBox=0;legAt=0;inHole=0;badLand.Clear();aim=null;highAt=0;lookI=0;boxes=null;box=null;path.Clear();planned=false;phase=0;itemPhase=0;shot=false;}
  static float YawOf(Vector3 v){return v.sqrMagnitude>.0001f?Quaternion.LookRotation(v).eulerAngles.y:0;}
  Vector2 Stick(Vector3 dir,OrbitCameraModule o,float mag){var q=Quaternion.Euler(0,-o.Yaw,0)*dir.normalized;return new Vector2(q.x,q.z)*mag;}
  // ---- itens ----
  static bool Aim(ItemType t){return t==ItemType.DuelingPistol||t==ItemType.ElephantGun||t==ItemType.RocketLauncher||t==ItemType.FreezeBomb||t==ItemType.Railgun||t==ItemType.Fireball||t==ItemType.Switcheroo||t==ItemType.Thunderstorm;}
  static bool Self(ItemType t){return t==ItemType.Coffee||t==ItemType.Electromagnet||t==ItemType.JumboBurger||t==ItemType.OrbitalLaser||t==ItemType.Landmine||t==ItemType.SmokeBomb||t==ItemType.Airhorn||t==ItemType.FlashCamera;}
  static int Max{get{return GameManager.PlayerInventorySettings.MaxItems;}}
  static ItemType Slot(PlayerInventory v,int i){return v.GetEffectiveSlot(i).itemType;}
  static int Count(PlayerInventory v){int n=0;for(int i=0;i<Max;i++)if(Slot(v,i)!=ItemType.None)n++;return n;}
  PlayerInfo Victim(PlayerInfo me,float max){PlayerInfo b=null;float bd=max;foreach(var p in s.Remotes){if(!p||!p.Movement||!p.Movement.IsVisible||p.AsGolfer.IsMatchResolved)continue;var d=p.transform.position-me.transform.position;float m=d.magnitude;if(m<4||m>bd)continue;
    RaycastHit hit;if(Physics.Raycast(me.transform.position+Vector3.up*1.2f,(d+Vector3.up*0f).normalized,out hit,m-1.5f)&&!hit.collider.GetComponentInParent<PlayerInfo>())continue;b=p;bd=m;}return b;}
  bool Items(PlayerInfo me,OrbitCameraModule orb,float now,float far,Vector2 run){
   var v=me.Inventory;
   if(itemPhase==0){if(now<useAt)return false;useAt=now+.5f;
    for(int i=0;i<Max;i++){var t=Slot(v,i);if(t==ItemType.None)continue;bool ok=Self(t)||Aim(t);
     if(!ok){if(v.TrySelectItemSlot(i,false)){v.DropItem();useAt=now+2;}return false;}
     if(t==ItemType.Coffee&&far<18||t==ItemType.JumboBurger&&far<15)continue;
     if((t==ItemType.Landmine||t==ItemType.SmokeBomb||t==ItemType.Electromagnet)&&!Near(me,14))continue;
     if((t==ItemType.Airhorn||t==ItemType.FlashCamera)&&!Near(me,9))continue;
     if(Aim(t)&&!Victim(me,t==ItemType.Railgun?70:38))continue;
     if(!v.TrySelectItemSlot(i,false))continue;using_=t;itemPhase=1;useEnd=now+(Aim(t)?1.1f*skill+.35f:.35f);return true;}
    useAt=now+1f;return false;}
   State="item "+using_;
   if(itemPhase==1){ // empunha e mira
    var w=Aim(using_)?Victim(me,75):null;if(w){var d=w.transform.position+Vector3.up*.9f-(me.transform.position+Vector3.up*1.4f)+w.Rigidbody.linearVelocity*.12f;float y=YawOf(Flat(d))+Rnd(1.6f)*skill,pt=-Mathf.Atan2(d.y,Flat(d).magnitude)*Mathf.Rad2Deg;orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,y,240*Time.deltaTime));orb.SetPitch(Mathf.MoveTowards(orb.Pitch,pt,160*Time.deltaTime));}
    Send(Aim(using_)?Vector2.zero:run,Aim(using_)?1:0,0);if(now>useEnd){itemPhase=2;useEnd=now+(using_==ItemType.Railgun||using_==ItemType.Fireball?1.7f:.3f);Used++;}return true;}
   if(itemPhase==2){Send(Aim(using_)?Vector2.zero:run,Aim(using_)?1:0,1);if(now>useEnd){itemPhase=3;useEnd=now+1.2f;}return true;}
   Send(run,0,0);if(now>useEnd){itemPhase=0;useAt=now+5+(float)r.NextDouble()*9;if(v.EquippedItemIndex>=0)v.TryDeselectItem(false,false);}return true;}
  bool Near(PlayerInfo me,float d){foreach(var p in s.Remotes)if(p&&p.Movement&&p.Movement.IsVisible&&(p.transform.position-me.transform.position).sqrMagnitude<d*d)return true;return false;}
  // ---- caixas ----
  // bola num lugar alto (ponte, muro, teto de carro) ou presa: sobe ate ela
  bool Rescue(PlayerInfo me,Vector3 ball,float now){highAt=0;whiff=0;Vector3 t;if(!Nav.Beside(ball,me.transform.position,out t))return false;me.Movement.Teleport(t+Vector3.up*.25f,Quaternion.LookRotation(Flat(ball-t).sqrMagnitude>.01f?Flat(ball-t):Vector3.forward),true);Rescues++;planned=false;phase=0;path.Clear();return true;}
  void DropBox(bool failed){if(!box)return;if(failed)skip.Add(box);claim.Remove(box);box=null;planned=false;boxCheck=Time.time+(failed?4:2);}
  void PickBox(PlayerInfo me,Vector3 goal,float now){
   if(box){if(!box.hasItemBox){Boxes++;legBox++;DropBox(false);}else if(now>boxUntil)DropBox(true);return;}
   if(now<boxCheck||legBox>=(inHole<4?2:1))return;boxCheck=now+.7f;if(boxes==null)boxes=UnityEngine.Object.FindObjectsByType<ItemSpawner>(FindObjectsSortMode.None);if(Count(me.Inventory)>=Max)return;
   var p=me.transform.position;float direct=Flat(goal-p).magnitude,best=1e9f;ItemSpawner pick=null;foreach(var b in boxes){int o;if(!b||!b.hasItemBox||skip.Contains(b)||claim.TryGetValue(b,out o)&&o!=s.Index)continue;var bp=b.transform.position;if(Mathf.Abs(bp.y-p.y)>9)continue;float a=Flat(bp-p).magnitude,c=Flat(goal-bp).magnitude,extra=a+c-direct;if(a>45||extra>(Count(me.Inventory)==0?24:11))continue;if(a+extra<best){best=a+extra;pick=b;}}
   if(pick){box=pick;claim[pick]=s.Index;planned=false;boxUntil=now+4+best/4;}}
  // ---- caminhada ----
  void Walk(PlayerInfo me,OrbitCameraModule orb,Vector3 goal,float now,Vector3 ball){
   var p=me.transform.position;float dist=Flat(goal-p).magnitude;
   if(find==null&&(!planned||(planTo-goal).sqrMagnitude>9||now>planAt)){find=new Nav.Search(p,goal,s.Index);planned=true;planTo=goal;planAt=now+9;}
   if(find!=null){if(Nav.Budget())find.Step();if(find.Done){path=find.Path;whole=find.Whole;find=null;wp=0;lookI=0;if(whole)planAt=now+30;for(int i=0;i<path.Count&&i<8;i++)if(Flat(path[i]-p).magnitude<2.2f)wp=i;if(!whole&&box&&dist>6){DropBox(true);return;}}}
   if(path.Count==0&&find!=null){State="pensando";var ahead=Flat(goal-p).normalized;markAt=now+5;mark=p;stuckAt=now;if(dist>8&&Nav.Clear(p,p+ahead*3.5f)){orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,YawOf(ahead),220*Time.deltaTime));Send(Stick(ahead,orb,1),0,0);}else Send(Vector2.zero,0,0);return;}
   if(whole&&wp<path.Count&&Flat(path[wp]-p).magnitude>9)planAt=Mathf.Min(planAt,now+.5f);
   if(legAt==0)legAt=now;else if(now-legAt>26&&dist>6){legAt=now;DropBox(true);if(Rescue(me,ball,now))return;}
   // caminho a pe nao chega (rio, abismo) ou ja caiu duas vezes tentando
   if(find==null&&!whole&&path.Count>0&&dist>3&&Flat(path[path.Count-1]-p).magnitude<2.2f){if(box){DropBox(true);return;}if(Rescue(me,ball,now))return;}
   if(falls>=2){falls=0;if(Rescue(me,ball,now))return;}
   while(wp<path.Count-1&&Flat(path[wp]-p).magnitude<1.7f)wp++;
   int look=Mathf.Clamp(lookI,wp,Mathf.Max(wp,path.Count-1));if(now>=lookAt||find!=null){lookAt=now+.12f+.03f*(s.Index%4);look=wp;for(int i=Mathf.Min(path.Count-1,wp+7);i>wp;i--)if(Nav.Clear(p,path[i])){look=i;break;}lookI=look;}wp=Mathf.Max(wp,look-1);
   var to=path.Count>0?path[look]:goal;var dir=Flat(to-p);if(dir.magnitude<.4f)dir=Flat(goal-p);
   if(Flat(p-last).magnitude>.8f){last=p;stuckAt=now;stucks=0;}
   if(now-stuckAt>.8f&&now>sideUntil){side=-side;sideUntil=now+.45f+.3f*Mathf.Min(stucks,3);jump=now;stuckAt=now;if(++stucks>2){Nav.Bad(p+dir.normalized*1.5f);planAt=0;stucks=0;}}
   // sem progresso de verdade: larga a caixa, depois volta ao caminho
   if(markAt==0){mark=p;markAt=now+5;}else if(now>markAt){bool still=Flat(p-mark).magnitude<4;mark=p;markAt=now+5;if(!still)lost=0;else if(box)DropBox(true);else{planAt=0;if(++lost>=2){lost=0;var t=whole&&path.Count>0?path[Mathf.Min(path.Count-1,wp+4)]:ball+Vector3.back*1.2f;me.Movement.Teleport(t+Vector3.up*.4f,Quaternion.LookRotation(Flat(ball-t).sqrMagnitude>.01f?Flat(ball-t):Vector3.forward),true);Rescues++;planned=false;Nav.Bad(p);}}}
   var f=dir.normalized;foreach(var o in s.Remotes){if(!o||!o.Movement||!o.Movement.IsVisible)continue;var a=Flat(p-o.transform.position);float m0=a.magnitude;if(m0<2.4f&&m0>.05f)f+=a/m0*(1-m0/2.4f)*.8f;}f=f.sqrMagnitude>.01f?f.normalized:dir.normalized;
   // desvia de arvores e muros antes de encostar
   RaycastHit hit;bool low=false;if(now>sideUntil&&Physics.SphereCast(p+Vector3.up*.9f,.35f,f,out hit,1.9f,~0,QueryTriggerInteraction.Ignore)&&hit.normal.y<.55f&&!hit.collider.transform.IsChildOf(me.transform)&&!hit.collider.GetComponentInParent<GolfBall>()&&!hit.collider.GetComponentInParent<PlayerInfo>()){
     low=!Physics.Raycast(p+Vector3.up*1.7f,f,1.9f);if(low&&hit.distance<1.1f)jump=now;else if(!low){var a=Vector3.Cross(Vector3.up,hit.normal);if(Vector3.Dot(a,f)<0)a=-a;f=(a+f*.25f).normalized;}}
   if(now<sideUntil)f=(Quaternion.Euler(0,80*side,0)*f+f*.2f).normalized;
   if(now<dodgeUntil){var c=Quaternion.Euler(0,dodge,0)*f;if(Nav.Ahead(p,c,1.5f))f=c;else dodgeUntil=0;}
   if(!Nav.Ahead(p,f,1.5f)){bool got=false;foreach(int an in new[]{35,-35,70,-70,110,-110}){int a1=side*an;var c=Quaternion.Euler(0,a1,0)*f;if(Nav.Ahead(p,c,1.5f)){f=c;got=true;dodge=a1;dodgeUntil=now+.6f;break;}}if(!got&&Nav.Ahead(p,Vector3.zero,0)){State="beira";planAt=Mathf.Min(planAt,now+1);Send(Vector2.zero,0,0);return;}}
   dirNow=dirNow.sqrMagnitude<.01f?f:Vector3.RotateTowards(dirNow,f,9*Time.deltaTime,1);f=dirNow;
   orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,YawOf(f),220*Time.deltaTime));orb.SetPitch(12);
   var m=Stick(f,orb,1);if(itemPhase>0||dist>7){if(Items(me,orb,now,dist,m))return;}
   State=(box?"caixa ":"bola ")+dist.ToString("0")+"m"+(whole?"":"?");Send(m,0,0,now-jump<.12f);}
  // ---- tacada: testa varios voos possiveis e fica com o que termina mais perto do buraco em lugar seguro ----
  Aimer aim;readonly List<Vector3> badLand=new List<Vector3>();Vector3 landAt;float flew,pitchUse=45;
  // folga: comeca solto e variado; vai acertando mais a cada tacada do buraco, e na contagem final
  int inHole;float Slack{get{return skill*Mathf.Clamp(1.05f-inHole*.17f,.15f,1)*(CourseManager.MatchState==MatchState.CountingDownToEnd?.4f:1);}}
  static Vector3 Spot(Vector3 bp,float y){return bp-Quaternion.Euler(0,y,0)*Flat(GameManager.GolfSettings.GetLocalPlayerEffectiveSwingHitBoxLocalCenter());}
  static bool Room(Vector3 bp,float y){Vector3 q;return Nav.Stand(Spot(bp,y),bp.y,out q);}
  void Choose(GolfBall ball,Vector3 bp,Vector3 hole,float vmax){
   var d=Flat(hole-bp);wasPutt=Room(bp,YawOf(d))&&(d.magnitude<7&&Mathf.Abs(hole.y-bp.y)<1.2f||d.magnitude<20&&Mathf.Abs(hole.y-bp.y)<1&&Nav.Clear(bp,hole));shotYaw=YawOf(d);want=d.magnitude;aim=null;if(wasPutt)return;
   var w=ball.AsEntity.AsHittable.settings.Wind;aim=new Aimer(bp,hole,vmax,new SwingMe{Wf=w?w.WindFactor:0,Cw=w?w.CrossWindFactor:0},Mathf.Abs(taste)*.5f,badLand){seed=s.Index*31+Shots,Room=y=>Room(bp,y),Rng=r,Loose=1+Slack*13};}
  public void Tick(){
   Cost.Start();try{Run();}finally{Cost.Stop();}}
  void Run(){
   var info=s.Info;if(!info||!info.AsGolfer||!info.AsGolfer.IsInitialized||!info.Movement){Idle("esperando");return;}
   var g=info.AsGolfer;var ball=g.OwnBall;var hole=GolfHoleManager.MainHole;var st=CourseManager.MatchState;float now=Time.time;
   if(SingletonBehaviour<DrivingRangeManager>.HasInstance||!ball||!hole||g.IsMatchResolved||info.AsSpectator.IsSpectating||(st!=MatchState.Ongoing&&st!=MatchState.CountingDownToEnd&&st!=MatchState.Overtime)){Idle("parado");return;}
   if(info.Movement.IsRespawningOrDrowning||!info.Movement.IsVisible){if(now-deadAt>4){falls++;Nav.Bad(lastSafe);deadAt=now;}planned=false;DropBox(false);Idle("renascendo");return;}
   if(info.Movement.IsKnockedOutOrRecovering){Idle("caido");return;}
   lastSafe=info.transform.position;
   OrbitCameraModule orb;int p=Ctx.EnterSeat(s.Index);
   try{
    if(!CameraModuleController.TryGetOrbitModule(out orb)||!orb){Idle("sem camera");return;}
    Vector3 me=info.transform.position,bp=ball.transform.position;float vel=ball.Rigidbody?ball.Rigidbody.linearVelocity.magnitude:0;
    if(shot)flew=Mathf.Max(flew,Flat(bp-shotFrom).magnitude);
    if(g.IsSwinging){State="tacando";if(shot&&g.swingReleaseTimestamp>0&&flew<.05f)g.swingPowerTimestamp=g.swingReleaseTimestamp-Aimer.Time(target);Send(Vector2.zero,0,0);return;}
    if(shot&&vel<.25f&&now-phaseAt>1.2f){shot=false;float real=Flat(bp-shotFrom).magnitude;if(flew>4&&real<2.5f){if(badLand.Count<20)badLand.Add(landAt);whiff=0;}else if((bp-shotFrom).magnitude<.4f){if(++whiff>=2)Rescue(info,bp,now);}else whiff=0;if(real>.3f&&want>.5f){if(wasPutt)putt=Mathf.Clamp(putt*Mathf.Clamp(Mathf.Sqrt(want/real),.8f,1.25f),.3f,3);else{float er=Flat(bp-landAt).magnitude;if(er<30&&want>30)Aimer.Roll=Mathf.Clamp(Aimer.Roll+(real-want)*.008f,.15f,1.6f);if(er>30&&badLand.Count<20)badLand.Add(landAt);Ctx.Log("tacada P"+(s.Index+1)+": previsto "+want.ToString("0")+" m, real "+real.ToString("0")+" m, erro "+Flat(bp-landAt).magnitude.ToString("0")+" m, forca "+target.ToString("0.00"));}}}
    var go0=Flat(bp-me);
    // perto no mapa, mas a bola esta em cima (ou embaixo): ainda nao chegou
    float dy=bp.y-me.y;bool level=dy<1.3f&&dy>-1.6f;if(level||go0.magnitude>9||vel>.7f)highAt=0;else if(highAt==0)highAt=now;else if(now-highAt>6)Rescue(info,bp,now);
    if(!level&&phase>0&&phase<3)phase=0;
    if(phase==0&&(go0.magnitude>2.2f||vel>.7f||!level)){ready=0;if(info.Inventory.EquippedItemIndex>=0&&itemPhase==0&&go0.magnitude<6)info.Inventory.TryDeselectItem(false,false);
     if(go0.magnitude>9)PickBox(info,bp,now);else DropBox(false);Walk(info,orb,box?box.transform.position:bp,now,bp);return;}
    if(itemPhase>0){Items(info,orb,now,0,Vector2.zero);if(itemPhase>0)return;}
    if(info.Inventory.EquippedItemIndex>=0)info.Inventory.TryDeselectItem(false,false);
    var ss=ball.AsEntity.AsHittable.SwingSettings;float rule=MatchSetupRules.GetValue(MatchSetupRules.Rule.SwingPower),gr=-Physics.gravity.y;
    if(phase==0){phase=1;inPlace=false;moved=false;phaseAt=now;ready=0;think=.5f+(float)r.NextDouble()*1.6f*skill;Choose(ball,bp,hole.transform.position,ss.MaxPowerSwingHitSpeed*rule);yaw=shotYaw+Rnd(2.2f)*Slack;powErr=1+Rnd(.12f)*Slack;}
    if(aim!=null){State="calculando";aim.Step(7);if(!aim.Done){phaseAt=now;Send(Vector2.zero,0,0);return;}var b=aim.Best;aim=null;shotYaw=b.Yaw;pitchUse=b.Pitch;powUse=b.Power;landAt=b.End;want=Flat(b.End-bp).magnitude;yaw=shotYaw+Rnd(2.4f)*Slack;powErr=1+Rnd(.045f)*Slack;}
    var stand=bp-Quaternion.Euler(0,yaw,0)*Flat(GameManager.GolfSettings.GetLocalPlayerEffectiveSwingHitBoxLocalCenter());var go=Flat(stand-me);float far=go.magnitude;
    if(go0.magnitude>4.5f){phase=0;planned=false;return;}
    orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,yaw,300*Time.deltaTime));orb.SetPitch(12);bool al=Mathf.Abs(Mathf.DeltaAngle(orb.Yaw,yaw))<1.2f;
    if(phase==1){State="mirando";
     float pitch=wasPutt?0:pitchUse;if(Mathf.Abs(g.SwingPitch-pitch)>.5f)g.SetPitch(pitch);
     float vmax=(wasPutt?ss.MaxPowerPuttHitSpeed:ss.MaxPowerSwingHitSpeed)*rule;float v=wasPutt?Mathf.Sqrt(2*2.2f*(want+.6f))*putt:0;float raw=(wasPutt?v/Mathf.Max(1,vmax):powUse)*powErr;capped=raw>.97f;target=Mathf.Clamp(raw,.05f,.97f);
     if(far<.3f)inPlace=true;else if(far>.7f)inPlace=false;bool close=inPlace;Send(close?Vector2.zero:Stick(go,orb,Mathf.Clamp(far*1.1f,.3f,1)),far<1.2f?1:0,0);
     if(al&&close){if(ready==0)ready=now;}else ready=0;
     if(ready>0&&now-ready>think){phase=2;phaseAt=now;}else if(now-phaseAt>2.6f&&!close&&!moved&&far<3){moved=true;Vector3 q;if(Nav.Stand(stand,bp.y,out q))info.Movement.Teleport(q+Vector3.up*.05f,Quaternion.Euler(0,yaw,0),true);}
     else if(now-phaseAt>7){if(far<1){phase=2;phaseAt=now;}else{phase=0;planned=false;jump=now;}}return;}
    if(phase==2){State="carregando";Send(Vector2.zero,1,1);if(g.IsChargingSwing&&g.SwingNormalizedPower>=target*.8f||now-phaseAt>4.5f){phase=3;phaseAt=now;shot=true;shotFrom=bp;flew=0;Shots++;inHole++;falls=0;legBox=0;legAt=0;}return;}
    State="soltou";Send(Vector2.zero,1,0);if(now-phaseAt>.8f){phase=0;ready=0;planned=false;}
   }catch(Exception e){Ctx.Once("bot P"+(s.Index+1)+": "+e);Send(Vector2.zero,0,0);phase=0;itemPhase=0;}finally{Ctx.Exit(p);}}
 }
}
