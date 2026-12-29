using System;using System.Collections.Generic;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;
namespace SbgSeats{
 // Bot: controla o personagem de verdade por um controle virtual. Segue o mapa, pega caixas e usa itens.
 public sealed class BotBrain{
  readonly SeatData s;readonly Gamepad pad;readonly System.Random r;readonly float skill;
  float gain=1.05f,putt=1f,ready,think,sideUntil,stuckAt,jump,planAt,useAt,useEnd,boxCheck,phaseAt,target,yawErr,powErr,want,yaw,shotYaw,deadAt;int side=1,phase,wp,stucks,itemPhase;bool shot,wasPutt,capped,planned;
  Vector3 last,shotFrom,planTo;List<Vector3> path=new List<Vector3>();ItemSpawner[] boxes;ItemSpawner box;float boxUntil;ItemType using_;Vector3 lastSafe;
  public string State="";public int Shots,Used,Boxes;
  public BotBrain(SeatData d,Gamepad p){s=d;pad=p;r=new System.Random(d.Index*977+Environment.TickCount);skill=.6f+(float)r.NextDouble()*.7f;}
  static Vector3 Flat(Vector3 v){v.y=0;return v;}
  float Rnd(float a){return (float)(r.NextDouble()*2-1)*a;}
  void Send(Vector2 m,float lt,float rt,bool a=false){var g=new GamepadState{leftStick=m,leftTrigger=lt,rightTrigger=rt};if(a)g=g.WithButton(GamepadButton.South);InputSystem.QueueStateEvent(pad,g);}
  void Idle(string t){State=t;Send(Vector2.zero,0,0);phase=0;itemPhase=0;}
  public void NewScene(){boxes=null;box=null;path.Clear();planned=false;phase=0;itemPhase=0;shot=false;}
  static float YawOf(Vector3 v){return v.sqrMagnitude>.0001f?Quaternion.LookRotation(v).eulerAngles.y:0;}
  Vector2 Stick(Vector3 dir,OrbitCameraModule o,float mag){var q=Quaternion.Euler(0,-o.Yaw,0)*dir.normalized;return new Vector2(q.x,q.z)*mag;}
  // ---- itens ----
  static bool Aim(ItemType t){return t==ItemType.DuelingPistol||t==ItemType.ElephantGun||t==ItemType.RocketLauncher||t==ItemType.FreezeBomb||t==ItemType.Railgun||t==ItemType.Fireball||t==ItemType.Switcheroo||t==ItemType.Thunderstorm;}
  static bool Self(ItemType t){return t==ItemType.Coffee||t==ItemType.Electromagnet||t==ItemType.JumboBurger||t==ItemType.OrbitalLaser||t==ItemType.Landmine||t==ItemType.SmokeBomb||t==ItemType.Airhorn||t==ItemType.FlashCamera;}
  static int Max{get{return GameManager.PlayerInventorySettings.MaxItems;}}
  static ItemType Slot(PlayerInventory v,int i){return v.GetEffectiveSlot(i).itemType;}
  static int Count(PlayerInventory v){int n=0;for(int i=0;i<Max;i++)if(Slot(v,i)!=ItemType.None)n++;return n;}
  PlayerInfo Victim(PlayerInfo me,float max){PlayerInfo b=null;float bd=max;foreach(var p in Ctx.S[s.Index].Remotes){if(!p||!p.Movement||!p.Movement.IsVisible||p.AsGolfer.IsMatchResolved)continue;var d=p.transform.position-me.transform.position;float m=d.magnitude;if(m<4||m>bd)continue;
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
   Send(run,0,0);if(now>useEnd){itemPhase=0;useAt=now+2+(float)r.NextDouble()*3;if(v.EquippedItemIndex>=0)v.TryDeselectItem(false,false);}return true;}
  bool Near(PlayerInfo me,float d){foreach(var p in Ctx.S[s.Index].Remotes)if(p&&p.Movement&&p.Movement.IsVisible&&(p.transform.position-me.transform.position).sqrMagnitude<d*d)return true;return false;}
  // ---- caixas ----
  void PickBox(PlayerInfo me,Vector3 goal,float now){
   if(box){if(!box.hasItemBox||now>boxUntil||Flat(box.transform.position-me.transform.position).magnitude<1f){if(!box.hasItemBox)Boxes++;box=null;planned=false;boxCheck=now+2.5f;}return;}
   if(now<boxCheck)return;boxCheck=now+.7f;if(boxes==null)boxes=UnityEngine.Object.FindObjectsByType<ItemSpawner>(FindObjectsSortMode.None);if(Count(me.Inventory)>=Max)return;
   var p=me.transform.position;float direct=Flat(goal-p).magnitude,best=1e9f;foreach(var b in boxes){if(!b||!b.hasItemBox)continue;float a=Flat(b.transform.position-p).magnitude,c=Flat(goal-b.transform.position).magnitude,extra=a+c-direct;if(a>45||extra>(Count(me.Inventory)==0?26:12)||!Nav.Safe(b.transform.position))continue;if(a+extra<best){best=a+extra;box=b;}}
   if(box){planned=false;boxUntil=now+11;}}
  // ---- caminhada ----
  void Walk(PlayerInfo me,OrbitCameraModule orb,Vector3 goal,float now,Vector3 ball){
   var p=me.transform.position;
   if((!planned||(planTo-goal).sqrMagnitude>16||now>planAt)&&Nav.CanPlan){path=Nav.Path(p,goal);planned=true;planTo=goal;planAt=now+4;wp=0;}
   while(wp<path.Count-1&&Flat(path[wp]-p).magnitude<2.6f)wp++;
   int look=wp;for(int i=Mathf.Min(path.Count-1,wp+6);i>wp;i--)if(Nav.Clear(p,path[i])){look=i;break;}
   var to=path.Count>0?path[look]:goal;var dir=Flat(to-p);if(dir.magnitude<.4f)dir=Flat(goal-p);float dist=Flat(goal-p).magnitude;
   if(Flat(p-last).magnitude>.9f){last=p;stuckAt=now;stucks=0;}
   if(now-stuckAt>.9f&&now>sideUntil){side=-side;sideUntil=now+.55f+.35f*Mathf.Min(stucks,4);jump=now;stuckAt=now;planned=false;if(++stucks>5){Nav.Bad(p+dir.normalized*4);stucks=0;}}
   // desvia de arvores, muros e pessoas antes de encostar
   RaycastHit hit;var f=dir.normalized;bool low=false;if(now>sideUntil&&Physics.SphereCast(p+Vector3.up*.9f,.35f,f,out hit,2.6f,~0,QueryTriggerInteraction.Ignore)&&hit.normal.y<.55f&&!hit.collider.transform.IsChildOf(me.transform)&&!hit.collider.GetComponentInParent<GolfBall>()){
     low=!Physics.Raycast(p+Vector3.up*1.7f,f,2.6f);if(low&&hit.distance<1.3f)jump=now;else if(!low){var a=Vector3.Cross(Vector3.up,hit.normal);if(Vector3.Dot(a,f)<0)a=-a;f=(a+f*.25f).normalized;}}
   if(now<sideUntil)f=(Quaternion.Euler(0,80*side,0)*f+f*.2f).normalized;
   orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,YawOf(f),260*Time.deltaTime));orb.SetPitch(12);
   var m=Stick(f,orb,1);if(itemPhase>0||dist>7){if(Items(me,orb,now,dist,m))return;}
   State=(box?"caixa ":"bola ")+dist.ToString("0")+"m";Send(m,0,0,now-jump<.12f);}
  // ---- tacada: escolhe onde a bola deve cair ----
  void Choose(Vector3 bp,Vector3 hole,float vmax,float gr){
   var d=Flat(hole-bp);float full=d.magnitude,y0=YawOf(d);wasPutt=full<7;shotYaw=y0;want=full;if(wasPutt)return;
   float max=(vmax*.95f/gain)*(vmax*.95f/gain)/gr,best=1e9f;foreach(float a in new[]{0f,8,-8,16,-16,26,-26,38,-38,55,-55})foreach(float k in new[]{1f,.86f,.72f,.58f,.42f,.28f}){float l=Mathf.Min(full,max)*k;if(l<6)continue;var q=Quaternion.Euler(0,y0+a,0)*Vector3.forward;var p=bp+q*l;float c=Flat(hole-p).magnitude+Mathf.Abs(a)*.12f;if(!Nav.Safe(p))c+=90;if(!Nav.Safe(p+q*6))c+=25;if(!Nav.Safe(p-q*5))c+=10;if(c<best){best=c;shotYaw=y0+a;want=l;}}}
  public void Tick(){
   var info=s.Info;if(!info||!info.AsGolfer||!info.AsGolfer.IsInitialized||!info.Movement){Idle("esperando");return;}
   var g=info.AsGolfer;var ball=g.OwnBall;var hole=GolfHoleManager.MainHole;var st=CourseManager.MatchState;float now=Time.time;
   if(SingletonBehaviour<DrivingRangeManager>.HasInstance||!ball||!hole||g.IsMatchResolved||info.AsSpectator.IsSpectating||(st!=MatchState.Ongoing&&st!=MatchState.CountingDownToEnd&&st!=MatchState.Overtime)){Idle("parado");return;}
   if(info.Movement.IsRespawningOrDrowning||!info.Movement.IsVisible){if(now-deadAt>4){Nav.Bad(lastSafe);deadAt=now;}planned=false;box=null;Idle("renascendo");return;}
   if(info.Movement.IsKnockedOutOrRecovering){Idle("caido");return;}
   lastSafe=info.transform.position;
   OrbitCameraModule orb;int p=Ctx.EnterSeat(s.Index);
   try{
    if(!CameraModuleController.TryGetOrbitModule(out orb)||!orb){Idle("sem camera");return;}
    Vector3 me=info.transform.position,bp=ball.transform.position;float vel=ball.Rigidbody?ball.Rigidbody.linearVelocity.magnitude:0;
    if(g.IsSwinging){State="tacando";Send(Vector2.zero,0,0);return;}
    if(shot&&vel<.25f&&now-phaseAt>1.2f){shot=false;float real=Flat(bp-shotFrom).magnitude;if(real>.3f&&want>.5f&&!capped){float f=Mathf.Clamp(Mathf.Sqrt(want/real),.8f,1.25f);if(wasPutt)putt=Mathf.Clamp(putt*f,.3f,3);else gain=Mathf.Clamp(gain*f,.7f,1.7f);}}
    var go0=Flat(bp-me);
    if(phase==0&&(go0.magnitude>2.2f||vel>.7f)){ready=0;if(info.Inventory.EquippedItemIndex>=0&&itemPhase==0&&go0.magnitude<6)info.Inventory.TryDeselectItem(false,false);
     if(go0.magnitude>9)PickBox(info,bp,now);else box=null;Walk(info,orb,box?box.transform.position:bp,now,bp);return;}
    if(itemPhase>0){Items(info,orb,now,0,Vector2.zero);if(itemPhase>0)return;}
    if(info.Inventory.EquippedItemIndex>=0)info.Inventory.TryDeselectItem(false,false);
    var ss=ball.AsEntity.AsHittable.SwingSettings;float rule=MatchSetupRules.GetValue(MatchSetupRules.Rule.SwingPower),gr=-Physics.gravity.y;
    if(phase==0){phase=1;phaseAt=now;ready=0;think=.25f+(float)r.NextDouble()*.6f*skill;Choose(bp,hole.transform.position,ss.MaxPowerSwingHitSpeed*rule,gr);yaw=shotYaw+(wasPutt?Rnd(1f):Rnd(2.6f))*skill;powErr=1+Rnd(.07f)*skill;}
    var stand=bp-Quaternion.Euler(0,yaw,0)*Flat(GameManager.GolfSettings.GetLocalPlayerEffectiveSwingHitBoxLocalCenter());var go=Flat(stand-me);float far=go.magnitude;
    if(go0.magnitude>4.5f){phase=0;planned=false;return;}
    orb.SetYaw(Mathf.MoveTowardsAngle(orb.Yaw,yaw,300*Time.deltaTime));orb.SetPitch(12);bool al=Mathf.Abs(Mathf.DeltaAngle(orb.Yaw,yaw))<1.2f;
    if(phase==1){State="mirando";
     float pitch=wasPutt?0:45;if(Mathf.Abs(g.SwingPitch-pitch)>.5f)g.SetPitch(pitch);
     float vmax=(wasPutt?ss.MaxPowerPuttHitSpeed:ss.MaxPowerSwingHitSpeed)*rule;float v=wasPutt?Mathf.Sqrt(2*2.2f*(want+.6f))*putt:Mathf.Sqrt(Mathf.Max(2,want)*gr)*gain;float raw=v/Mathf.Max(1,vmax)*powErr;capped=raw>.97f;target=Mathf.Clamp(raw,.05f,.97f);
     bool close=far<.32f;Send(close?Vector2.zero:Stick(go,orb,Mathf.Clamp(far*1.5f,.4f,1)),far<1.2f?1:0,0);
     if(al&&close){if(ready==0)ready=now;}else ready=0;
     if(ready>0&&now-ready>think){phase=2;phaseAt=now;}else if(now-phaseAt>7){if(far<1){phase=2;phaseAt=now;}else{phase=0;planned=false;jump=now;}}return;}
    if(phase==2){State="carregando";Send(Vector2.zero,1,1);if(g.IsChargingSwing&&g.SwingNormalizedPower>=target||now-phaseAt>4.5f){phase=3;phaseAt=now;shot=true;shotFrom=bp;Shots++;}return;}
    State="soltou";Send(Vector2.zero,1,0);if(now-phaseAt>.8f){phase=0;ready=0;planned=false;}
   }catch(Exception e){Ctx.Once("bot P"+(s.Index+1)+": "+e);Send(Vector2.zero,0,0);phase=0;itemPhase=0;}finally{Ctx.Exit(p);}}
 }
}
