using System.Collections.Generic;using UnityEngine;
namespace SbgSeats{
 // Voo da bola com a mesma conta do jogo: gravidade, resistencia do ar, vento, relevo e paredes.
 public struct Shot3{public float Yaw,Pitch,Power,Cost;public Vector3 End;public bool Ok;}
 public sealed class Aimer{
  static int Mask{get{return GameManager.LayerSettings.PlayerGroundableMask;}}
  static float drag,wf,cw;static Vector3 wind;public static float Roll=.45f; // metros que rola por m/s na chegada, aprendido nas tacadas
  public static Vector3 Fly(Vector3 p,Vector3 v,out bool wall,out bool water,out Vector3 land){land=p;
   wall=water=false;const float dt=.06f;var g=Physics.gravity;int mask=Mask;p+=Vector3.up*.1f;
   for(int i=0;i<170;i++){var n=p+v*dt+g*(dt*dt*.5f);v+=g*dt;var along=v.sqrMagnitude>.01f?Vector3.Project(wind,v):Vector3.zero;var rel=v-(along*wf+(wind-along)*cw);v-=rel*Mathf.Max(0,drag*rel.sqrMagnitude*dt);
    var d=n-p;RaycastHit h;if(Physics.Raycast(p,d.normalized,out h,d.magnitude,mask,QueryTriggerInteraction.Ignore)&&!h.collider.GetComponentInParent<PlayerInfo>()){
     if(h.normal.y<.55f){wall=true;v=Vector3.Reflect(v,h.normal)*.35f;p=h.point+h.normal*.12f;continue;}
     if(h.point.y<=MainOutOfBoundsHazard.Height+.05f)water=true;land=h.point;var f=v;f.y=0;return h.point+f*Roll;}
    p=n;if(p.y<MainOutOfBoundsHazard.Height){water=true;return p;}}
   water=true;return p;}
  readonly Vector3 from,hole;readonly float vmax,y0,taste;public System.Func<float,bool> Room;public float Loose=14;readonly List<Shot3> good=new List<Shot3>();public System.Random Rng;readonly Dictionary<int,bool> room=new Dictionary<int,bool>();bool HasRoom(float y){if(Room==null)return true;int k=Mathf.RoundToInt(Mathf.Repeat(y,360)/2);bool v;if(!room.TryGetValue(k,out v))room[k]=v=Room(y);return v;}public int seed;readonly List<Vector3> bad;readonly Queue<Shot3> todo=new Queue<Shot3>();bool fine;public bool Done;public Shot3 Best;public int Tried;
  public Aimer(Vector3 ball,Vector3 target,float max,SwingMe w,float tst,List<Vector3> no){from=ball;hole=target;vmax=max;taste=tst;bad=no;wf=w.Wf;cw=w.Cw;Setup();var d=target-ball;d.y=0;y0=d.sqrMagnitude>.01f?Quaternion.LookRotation(d).eulerAngles.y:0;Best.Cost=1e9f;float full=d.magnitude;
   foreach(float a in new[]{0f,7,-7,15,-15,26,-26,40,-40,60,-60})foreach(float k in new[]{.97f,.86f,.76f,.66f,.56f,.46f,.36f,.26f,.18f}){if(a!=0&&k<.3f&&full>40)continue;todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=45,Power=k});}
   foreach(float a in new[]{90f,-90,130,-130,180})foreach(float k in new[]{.15f,.3f,.5f})todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=45,Power=k});
   foreach(float a in new[]{0f,12,-12})foreach(float k in new[]{.97f,.8f,.6f,.4f})todo.Enqueue(new Shot3{Yaw=y0+a,Pitch=62,Power=k});}
  static void Setup(){drag=GameManager.GolfBallSettings.LinearAirDragFactor;wind=WindManager.Wind;}
  public void Step(int n){while(n-->0&&!Done){if(todo.Count==0){if(fine||Best.Cost>1e8f){Done=true;return;}fine=true;var ok=good.FindAll(x=>x.Cost<Best.Cost+Loose);if(ok.Count>1&&Rng!=null)Best=ok[Rng.Next(ok.Count)];var fh=Best.End-hole;fh.y=0;if(fh.magnitude>35){Done=true;return;}var b=Best;foreach(float a in new[]{0f,2.5f,-2.5f,5,-5})foreach(float k in new[]{-.06f,-.03f,0,.03f,.06f}){float w=b.Power+k;if(w>=.05f&&w<=.98f)todo.Enqueue(new Shot3{Yaw=b.Yaw+a,Pitch=b.Pitch,Power=w});}continue;}
    var s=todo.Dequeue();Tried++;bool wall,water;Vector3 land;var q=Quaternion.Euler(-s.Pitch,s.Yaw,0)*Vector3.forward;s.End=Fly(from,q*(vmax*s.Power),out wall,out water,out land);var fl=s.End-hole;float dy=Mathf.Abs(fl.y);fl.y=0;float turn=Mathf.Abs(Mathf.DeltaAngle(s.Yaw,y0));
    s.Cost=fl.magnitude+dy*.8f+Mathf.Abs(turn-taste)*.06f+(s.Pitch>50?1.5f:0);if(water)s.Cost+=140;else{if(!Nav.Safe(s.End+Vector3.up*.5f))s.Cost+=110;float hy=land.y;for(int i=0;i<8;i++){var o=Quaternion.Euler(0,s.Yaw+i*45,0)*Vector3.forward;s.Cost+=Edge(s.End+o*5,hy,i==0?22:12)+Edge(s.End+o*10,hy,i==0?10:4)+((i&1)==0?Edge(land+o*3,hy,8):0);}s.Cost+=Edge((land+s.End)/2,hy,20);}
    if(wall)s.Cost+=32;foreach(var x in bad)if((x-s.End).sqrMagnitude<100)s.Cost+=70;if(!HasRoom(s.Yaw))s.Cost+=200;s.Ok=!water;if(!fine)good.Add(s);if(s.Cost<Best.Cost)Best=s;}}
  // lugar perigoso para a bola rolar: agua/abismo pesa tudo, degrau alto pesa um terco
  static float Edge(Vector3 p,float y,float w){float g;if(!Nav.Height(p,out g))return w;return y-g>4?w*.35f:0;}
  // tempo de carga que da exatamente esta forca
  public static float Time(float power){float a=0,b=GameManager.GolfSettings.ChargeTimeForRegularFullCharge;for(int i=0;i<18;i++){float m=(a+b)/2;if(PlayerGolfer.CaluclateSwingNormalizedCharge(0,m,SwingType.Regular,false,false)<power)a=m;else b=m;}return b;}
 }
 public struct SwingMe{public float Wf,Cw;}
}
