using System.Collections.Generic;using UnityEngine;
namespace SbgSeats{
 // Voo da bola com a mesma conta do jogo: gravidade, resistencia do ar, vento, relevo e paredes.
 public struct Shot3{public float Yaw,Pitch,Power,Cost;public Vector3 End;public bool Ok;}
 public sealed class Aimer{
  static int Mask{get{return GameManager.LayerSettings.PlayerGroundableMask|GameManager.LayerSettings.BallGroundableMask;}}
  static readonly System.Diagnostics.Stopwatch sw=new System.Diagnostics.Stopwatch();static int frame=-1; // no maximo 5 ms por quadro, somando todos os bots
  static float drag,wf,cw;static Vector3 wind;
  // Voo, quiques e rolagem ate parar, com o piso e o atrito que o jogo usa. "water" = a bola se perde.
  public static Vector3 Fly(Vector3 p,Vector3 v,out bool wall,out bool water,out Vector3 land){land=p;
   wall=water=false;bool first=true;const float dt=.06f;var g=Physics.gravity;int mask=Mask;p+=Vector3.up*.1f;var spin=Vector3.zero;float left=22;int walls=0;
   while(left>0){
    // ar
    RaycastHit h=default(RaycastHit);bool hit=false;
    while(left>0){left-=dt;var n=p+v*dt+g*(dt*dt*.5f);v+=g*dt;var along=v.sqrMagnitude>.01f?Vector3.Project(wind,v):Vector3.zero;var rel=v-(along*wf+(wind-along)*cw);v-=rel*Mathf.Max(0,drag*rel.sqrMagnitude*dt);
     var d=n-p;if(Physics.Raycast(p,d.normalized,out h,d.magnitude,mask,QueryTriggerInteraction.Ignore)&&!h.collider.GetComponentInParent<PlayerInfo>()){
      if(h.normal.y<.45f){wall=true;v=Vector3.Reflect(v,h.normal)*.35f;p=h.point+h.normal*.12f;if(++walls>6){left=0;}continue;}
      hit=true;break;}
     p=n;if(p.y<MainOutOfBoundsHazard.Height||Nav.Wet(p)){water=true;if(first)land=p;return p;}}
    if(!hit){water=true;return p;}
    p=h.point;if(first){land=p;first=false;}if(Nav.Lost(p)){water=true;return p;}
    // quique
    float bo,mu,ld,stop,full;AnimationCurve cv;Ground(h,out bo,out mu,out ld,out stop,out full,out cv);var no=h.normal;float vn=Vector3.Dot(v,no);var vt=v-no*vn;if(vn<0){var slip=vt-spin;float sl=slip.magnitude;if(sl>.01f){var dv=slip/sl*Mathf.Min(mu*(1+bo)*-vn,sl*2/7);vt-=dv;spin+=dv*2.5f;}}
    float up=vn<-Physics.bounceThreshold?-vn*bo:0;if(up>.6f){v=vt+no*up;p+=no*.12f;continue;}
    // rolando
    v=vt;float down=0;int k=0;bool air=false,hold=false;const float rt=.1f;var gs=GameManager.GolfBallSettings;
    while(left>0){left-=rt;float slope=Vector3.Angle(no,Vector3.up);v=Vector3.ProjectOnPlane(v,no);if(!hold)v+=Vector3.ProjectOnPlane(g,no)*(rt*5/7);hold=false;float sp=v.magnitude,damp;down=v.y<-.005f?down+rt:0;
     if(v.y<.5f&&slope>=full)damp=0;else{float f5=Mathf.Lerp(1,gs.FullStopRollingDownhillEndDampingSpeedFactor,Mathf.InverseLerp(gs.FullStopRollingDownhillStartTime,gs.FullStopRollingDownhillEndTime,down)),mx=f5*gs.FullStopMaxDampingSpeed,mn=f5*gs.FullStopMinDampingSpeed;
      if(slope<stop&&sp<mx){damp=gs.FullStopLinearDamping;hold=true;}else{damp=(1-slope*slope/8100)*ld;if(sp<mn&&mn!=mx&&cv!=null)damp=Mathf.Lerp(damp,gs.FullStopLinearDamping,Mathf.InverseLerp(mn,mx,sp)*cv.Evaluate(Mathf.InverseLerp(stop,full,slope)));}}
     v*=Mathf.Exp(-damp*rt);sp=v.magnitude;if(sp<.2f)return p;
     var q=p+v*rt;RaycastHit w;var a=p+Vector3.up*.25f;var m=q+Vector3.up*.25f-a;if(Physics.Raycast(a,m.normalized,out w,m.magnitude+.1f,mask,QueryTriggerInteraction.Ignore)&&w.normal.y<.45f&&!w.collider.GetComponentInParent<PlayerInfo>()){wall=true;v=Vector3.Reflect(v,w.normal)*.35f;if(++walls>6)return p;continue;}
     if(!Physics.Raycast(q+Vector3.up*.9f,Vector3.down,out w,1.2f+sp*rt*.4f,mask,QueryTriggerInteraction.Ignore)){p=q+Vector3.up*.1f;air=true;break;}
     p=w.point;no=w.normal;if((k++&3)==0){Ground(w,out bo,out mu,out ld,out stop,out full,out cv);if(p.y<=MainOutOfBoundsHazard.Height+.05f||Nav.Lost(p)){water=true;return p;}}}
    if(!air)return p;}
   return p;}
  static void Ground(RaycastHit h,out float bo,out float mu,out float ld,out float stop,out float full,out AnimationCurve cv){TerrainLayerSettings t=null;try{if(h.collider.GetComponent<Terrain>())t=TerrainManager.GetDominantLayerSettingsAtPoint(h.point);else{var ad=h.collider.GetComponentInParent<TerrainAddition>();if(ad)TerrainManager.Settings.LayerSettings.TryGetValue(ad.GetEffectiveTerrainLayer(h.normal),out t);}}catch(System.Exception e){Ctx.Once("piso: "+e.Message);}
   if(t){bo=t.Bounciness;mu=t.DynamicFriction;ld=t.LinearDamping;stop=t.FullStopMaxPitch;full=t.FullRollMinPitch;cv=t.BallFullStopToFullRollCurve;}
   else{var b=GameManager.GolfBallSettings;var m=PhysicsManager.Settings?PhysicsManager.Settings.BallMaterial:null;bo=m?m.bounciness:.4f;mu=m?m.dynamicFriction:.5f;ld=b.GroundFrictionLinearDamping;stop=b.GroundFullStopMaxPitch;full=b.GroundFullRollMinPitch;cv=b.GroundFullStopToFullRollCurve;}}
  readonly Vector3 from,hole;readonly float vmax,y0,taste;public System.Func<float,bool> Room;public float Loose=14;public int Fear;SwingType kind;public SwingType Kind{get{return kind;}set{kind=value;if(kind==SwingType.Regular)return;drag=kind==SwingType.RocketDriver?GameManager.GolfBallSettings.RocketDriverSwingLinearAirDragFactor:GameManager.GolfBallSettings.JumboBurgerGiantSwingLinearAirDragFactor;var l=new List<Shot3>(todo);todo.Clear();foreach(var x in l){var y=x;y.Power=Mathf.Lerp(Low(kind),High(kind),x.Power);todo.Enqueue(y);}}}
  public static float Low(SwingType k){var g=GameManager.ItemSettings;return k==SwingType.RocketDriver?g.RocketDriverBaseNormalizedSwingPower:k==SwingType.JumboBurgerGiant?g.JumboBurgerGiantFormBaseNormalizedSwingPower:0;}
  public static float High(SwingType k){var g=GameManager.ItemSettings;return k==SwingType.RocketDriver?g.RocketDriverFullNormalizedSwingPower:k==SwingType.JumboBurgerGiant?g.JumboBurgerGiantFormFullNormalizedSwingPower:1;}
  bool near;float p0;readonly List<Shot3> good=new List<Shot3>();public System.Random Rng;readonly Dictionary<int,bool> room=new Dictionary<int,bool>();bool HasRoom(float y){if(Room==null)return true;int k=Mathf.RoundToInt(Mathf.Repeat(y,360)/2);bool v;if(!room.TryGetValue(k,out v))room[k]=v=Room(y);return v;}public int seed;readonly List<Vector3> bad;readonly Queue<Shot3> todo=new Queue<Shot3>();bool fine;public bool Done;public Shot3 Best;public int Tried;
  public Aimer(Vector3 ball,Vector3 target,float max,SwingMe w,float tst,List<Vector3> no){from=ball;hole=target;vmax=max;taste=tst;bad=no;wf=w.Wf;cw=w.Cw;Setup();var d=target-ball;d.y=0;y0=d.sqrMagnitude>.01f?Quaternion.LookRotation(d).eulerAngles.y:0;Best.Cost=1e9f;float full=d.magnitude;near=full<45;
   // perto do buraco: forcas em volta da que chega la, e so desvia para o lado se a frente for ruim
   if(near){p0=Mathf.Clamp(Mathf.Sqrt(Mathf.Max(1,full+Mathf.Max(0,target.y-ball.y)*1.5f)*-Physics.gravity.y)/Mathf.Max(1,max),.05f,.6f);
    foreach(float pt in new[]{45f,25,60})foreach(float a in new[]{0f,5,-5,14,-14,30,-30})foreach(float k in new[]{.55f,.7f,.82f,.92f,1.02f,1.15f,1.35f}){if(pt!=45&&Mathf.Abs(a)>14)continue;todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=pt,Power=Mathf.Clamp(p0*k,.05f,.97f)});}
    foreach(float a in new[]{60f,-60,90,-90,130,-130,180})foreach(float k in new[]{.6f,1})todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=45,Power=Mathf.Clamp(p0*k,.05f,.97f)});return;}
   foreach(float a in new[]{0f,7,-7,15,-15,26,-26,40,-40,60,-60})foreach(float k in new[]{.97f,.86f,.76f,.66f,.56f,.46f,.36f,.26f,.18f}){if(a!=0&&k<.3f&&full>40)continue;todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=45,Power=k});}
   foreach(float a in new[]{90f,-90,130,-130,180})foreach(float k in new[]{.15f,.3f,.5f})todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=45,Power=k});
   foreach(float a in new[]{0f,12,-12})foreach(float k in new[]{.97f,.8f,.6f,.4f})todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=62,Power=k});}
  static void Setup(){drag=GameManager.GolfBallSettings.LinearAirDragFactor;wind=WindManager.Wind;}
  // cada bot calcula em varios quadros: antes de cada voo repoe a resistencia do seu tipo de tacada
  void Own(){var b=GameManager.GolfBallSettings;drag=kind==SwingType.RocketDriver?b.RocketDriverSwingLinearAirDragFactor:kind==SwingType.JumboBurgerGiant?b.JumboBurgerGiantSwingLinearAirDragFactor:b.LinearAirDragFactor;}
  public void Step(int n){if(frame!=UnityEngine.Time.frameCount){frame=UnityEngine.Time.frameCount;sw.Reset();}sw.Start();try{while(n-->0&&!Done&&sw.Elapsed.TotalMilliseconds<5)One();}finally{sw.Stop();}}
  static float Flat2(Vector3 v){v.y=0;return v.magnitude;}
  void One(){{if(todo.Count==0){if(fine||Best.Cost>1e8f){Done=true;return;}fine=true;var ok=good.FindAll(x=>x.Cost<Best.Cost+(near?Mathf.Min(Loose,.4f+Flat2(hole-from)*.06f):Loose));if(ok.Count>1&&Rng!=null)Best=ok[Rng.Next(ok.Count)];var fh=Best.End-hole;fh.y=0;if(fh.magnitude>35){Done=true;return;}var b=Best;foreach(float a in new[]{0f,2.5f,-2.5f,5,-5})foreach(float k in new[]{-.06f,-.03f,0,.03f,.06f}){float w=near?b.Power*(1+k*2):b.Power+k;if(kind!=SwingType.Regular?w>=Low(kind)&&w<=High(kind):w>=.05f&&w<=.98f)todo.Enqueue(new Shot3{Yaw=b.Yaw+a,Pitch=b.Pitch,Power=w});}return;}
    var s=todo.Dequeue();Tried++;Own();bool wall,water;Vector3 land;var q=Quaternion.Euler(-s.Pitch,s.Yaw,0)*Vector3.forward;s.End=Fly(from,q*(vmax*s.Power),out wall,out water,out land);var fl=s.End-hole;float dy=Mathf.Abs(fl.y);fl.y=0;float turn=Mathf.Abs(Mathf.DeltaAngle(s.Yaw,y0));
    s.Cost=fl.magnitude+dy*.8f+Mathf.Abs(turn-(near?0:taste))*.06f+(s.Pitch>50?1.5f:0);if(water)s.Cost+=140;else{if(!Nav.Safe(s.End+Vector3.up*.5f))s.Cost+=110;float hy=land.y,keep=s.Cost;for(int i=0;i<8;i++){var o=Quaternion.Euler(0,s.Yaw+i*45,0)*Vector3.forward;s.Cost+=Edge(s.End+o*5,hy,i==0?22:12)+Edge(s.End+o*10,hy,i==0?10:4)+((i&1)==0?Edge(land+o*3,hy,8):0);}s.Cost+=Edge((land+s.End)/2,hy,20);if(Fear>0){s.Cost=keep+(s.Cost-keep)*(1+Fear*.7f);s.Cost+=Fear*Mathf.Max(0,s.Power-.45f)*45;}}
    if(wall)s.Cost+=32;foreach(var x in bad)if((x-s.End).sqrMagnitude<(near?4:100))s.Cost+=near?25:70;if(!HasRoom(s.Yaw))s.Cost+=200;s.Ok=!water;if(!fine)good.Add(s);if(s.Cost<Best.Cost)Best=s;}}
  // lugar perigoso para a bola rolar: agua/abismo pesa tudo, degrau alto pesa um terco
  static float Edge(Vector3 p,float y,float w){float g;if(!Nav.Height(p,out g))return w;return y-g>4?w*.35f:0;}
  // tempo de carga que da exatamente esta forca
  public static float Time(float power,SwingType k=SwingType.Regular){if(k!=SwingType.Regular)power=Mathf.InverseLerp(Low(k),High(k),power);float a=0,b=GameManager.GolfSettings.ChargeTimeForRegularFullCharge;for(int i=0;i<18;i++){float m=(a+b)/2;if(PlayerGolfer.CaluclateSwingNormalizedCharge(0,m,SwingType.Regular,false,false)<power)a=m;else b=m;}return b;}
 }
 public struct SwingMe{public float Wf,Cw;}
}
