using System;using System.Collections.Generic;using System.Diagnostics;using UnityEngine;
namespace SbgSeats{
 // Caminho pelo que o personagem pisa de verdade: terreno, pontes, pisos e paredes. A busca e dividida em varios quadros.
 public static class Nav{
  public const float C=2.4f;static readonly Dictionary<long,float> ground=new Dictionary<long,float>();static readonly Dictionary<long,bool> free=new Dictionary<long,bool>();static readonly Dictionary<long,byte>[] edge={new Dictionary<long,byte>(),new Dictionary<long,byte>(),new Dictionary<long,byte>(),new Dictionary<long,byte>(),new Dictionary<long,byte>(),new Dictionary<long,byte>(),new Dictionary<long,byte>(),new Dictionary<long,byte>()};static readonly List<Vector3> bad=new List<Vector3>();
  static readonly Stopwatch sw=new Stopwatch();static int frame=-1;static int Mask{get{return GameManager.LayerSettings.PlayerGroundableMask;}}
  public static void Clear(){wet=null;ground.Clear();free.Clear();bad.Clear();foreach(var e in edge)e.Clear();}
  public static void Bad(Vector3 p){foreach(var b in bad)if((b-p).sqrMagnitude<6)return;if(bad.Count<120)bad.Add(p);}
  static float BadCost(Vector3 p){float s=0;foreach(var b in bad){float d=(b-p).sqrMagnitude;if(d<20)s+=6;}return s;}
  public static bool Budget(){if(frame!=Time.frameCount){frame=Time.frameCount;sw.Reset();}return sw.Elapsed.TotalMilliseconds<5;}
  // lagoas, lava e pocos dentro do mapa, e as areas em que a bola volta sozinha
  static SecondaryOutOfBoundsHazard[] wet;static List<Collider> lose;static Bounds[] lb;
  static void Load(){wet=UnityEngine.Object.FindObjectsByType<SecondaryOutOfBoundsHazard>(FindObjectsSortMode.None);lose=new List<Collider>();foreach(var t in UnityEngine.Object.FindObjectsByType<BallOutOfBoundsTrigger>(FindObjectsSortMode.None))lose.AddRange(t.GetComponentsInChildren<Collider>());lb=new Bounds[lose.Count];for(int i=0;i<lb.Length;i++)lb[i]=lose[i].bounds;Ctx.Log("perigos: "+wet.Length+" lagoas, "+lose.Count+" areas de volta");}
  public static bool Wet(Vector3 p){if(wet==null)Load();foreach(var w in wet){if(!w||!w.isActiveAndEnabled)continue;var t=w.transform;if(p.y>t.position.y+.05f)continue;var l=t.InverseTransformPoint(p);var z=w.GetLocalHorizontalSize()/2;if(Mathf.Abs(l.x)<z.x&&Mathf.Abs(l.z)<z.y)return true;}return false;}
  // a bola parada aqui volta para tras?
  public static bool Lost(Vector3 p){if(Wet(p))return true;for(int i=0;i<lb.Length;i++){var d=p-lb[i].center;var e=lb[i].extents;if(d.x>e.x||d.x<-e.x||d.z>e.z||d.z<-e.z||d.y>e.y||d.y<-e.y)continue;var c=lose[i];if(!c||!c.enabled)continue;var mc=c as MeshCollider;if(mc&&!mc.convex||(c.ClosestPoint(p)-p).sqrMagnitude<.01f)return true;}return !BoundsManager.IsPointInLevelBoundsImmediate(p+Vector3.up*.2f);}
  static long K(int x,int z,int l){return ((long)(x&0x1FFFFF)<<42)|((long)(z&0x1FFFFF)<<21)|(uint)(l&0x1FFFFF);}
  static bool Ok(Vector3 p){return p.y>MainOutOfBoundsHazard.Height+.3f&&!Wet(p+Vector3.down*.25f)&&BoundsManager.IsPointInLevelBoundsImmediate(p+Vector3.up*.5f);}
  static float Down(float x,float z,float top,float len){RaycastHit h;if(!Physics.Raycast(new Vector3(x,top,z),Vector3.down,out h,len,Mask,QueryTriggerInteraction.Ignore)||h.normal.y<.62f||h.collider.GetComponentInParent<PlayerInfo>())return float.NaN;return Ok(h.point)?h.point.y:float.NaN;}
  // piso da celula, chegando de um piso na altura "from"
  static float Floor(int x,int z,float from){long k=K(x,z,Mathf.RoundToInt(from/1.5f));float v;if(ground.TryGetValue(k,out v))return v;v=Down(x*C,z*C,from+2.7f,13);ground[k]=v;return v;}
  static bool Free(int x,int z,float y){long k=K(x,z,Mathf.RoundToInt(y*2));bool v;if(free.TryGetValue(k,out v))return v;var p=new Vector3(x*C,y,z*C);v=!Physics.CheckCapsule(p+Vector3.up*.95f,p+Vector3.up*1.45f,.32f,Mask,QueryTriggerInteraction.Ignore);free[k]=v;return v;}
  public static bool Height(Vector3 p,out float y){y=Down(p.x,p.z,p.y+6,90);return !float.IsNaN(y);}
  public static bool Safe(Vector3 p){float y=Down(p.x,p.z,p.y+60,160);return !float.IsNaN(y)&&y<p.y+16;}
  // lugar para ficar em pe ao lado de um ponto, na mesma altura dele
  public static bool Beside(Vector3 b,Vector3 from,out Vector3 r){r=b;float best=1e9f;for(int i=0;i<12;i++){var p=b+Quaternion.Euler(0,i*30,0)*Vector3.forward*1.3f;float y=Down(p.x,p.z,b.y+1.2f,2.4f);if(float.IsNaN(y))continue;var q=new Vector3(p.x,y,p.z);if(Physics.CheckCapsule(q+Vector3.up*.6f,q+Vector3.up*1.45f,.3f,Mask,QueryTriggerInteraction.Ignore))continue;float d=(q-from).sqrMagnitude;if(d<best){best=d;r=q;}}return best<1e8f;}
  // tem chao firme logo a frente? (agua, lava e abismo nao contam)
  public static bool Ahead(Vector3 p,Vector3 d,float l){var q=p+d*l;return !float.IsNaN(Down(q.x,q.z,p.y+2.2f,12));}
  // cabe uma pessoa em pe aqui, na altura da bola?
  public static bool Stand(Vector3 p,float y,out Vector3 r){r=p;float g=Down(p.x,p.z,y+1.4f,2.8f);if(float.IsNaN(g))return false;r.y=g;return !Physics.CheckCapsule(r+Vector3.up*.6f,r+Vector3.up*1.4f,.3f,Mask,QueryTriggerInteraction.Ignore);}
  static readonly int[] DX={1,-1,0,0,1,1,-1,-1},DZ={0,0,1,-1,1,-1,1,-1};
  struct N{public float F;public long K;}
  sealed class Node{public int X,Z;public float Y,G;public long From;public bool Done;}
  public sealed class Search{
   readonly Vector3 goal;readonly int gx,gz,seed;readonly float limit;readonly long start;readonly Dictionary<long,Node> all=new Dictionary<long,Node>();readonly List<N> q=new List<N>();long best;float bh=1e9f;int n;
   public bool Done,Whole;public List<Vector3> Path=new List<Vector3>();
   public Search(Vector3 a,Vector3 b,int bot){goal=b;seed=bot*7919;var dd=b-a;dd.y=0;limit=dd.magnitude/C*3+45;gx=Mathf.RoundToInt(b.x/C);gz=Mathf.RoundToInt(b.z/C);int x=Mathf.RoundToInt(a.x/C),z=Mathf.RoundToInt(a.z/C);start=K(x,z,Mathf.RoundToInt(a.y/2));best=start;all[start]=new Node{X=x,Z=z,Y=a.y,From=-1};Push(new N{K=start});}
   void Push(N v){q.Add(v);int i=q.Count-1;while(i>0){int p=(i-1)/2;if(q[p].F<=q[i].F)break;var t=q[p];q[p]=q[i];q[i]=t;i=p;}}
   N Pop(){var r=q[0];int l=q.Count-1;q[0]=q[l];q.RemoveAt(l);int i=0;while(true){int a=i*2+1;if(a>=l)break;if(a+1<l&&q[a+1].F<q[a].F)a++;if(q[i].F<=q[a].F)break;var t=q[i];q[i]=q[a];q[a]=t;i=a;}return r;}
   // cada bot acha um caminho um pouco diferente: prefere faixas proprias do mapa
   float Taste(int x,int z){int h=((x>>2)*73856093)^((z>>2)*19349663)^seed;h^=h>>13;return ((h*1274126177)&0xFF)/255f*.9f;}
   public void Step(){
    sw.Start();try{int c=0;while(!Done){if((++c&15)==0&&sw.Elapsed.TotalMilliseconds>5)return;
     if(q.Count==0||++n>14000){Finish();return;}var k=Pop().K;var a=all[k];if(a.Done)continue;a.Done=true;float dx=a.X-gx,dz=a.Z-gz,dy=(a.Y-goal.y)/C,h=Mathf.Sqrt(dx*dx+dz*dz+dy*dy*.5f);if(h<bh){bh=h;best=k;}if(a.G>limit)continue;if(Mathf.Abs(dx)<1.1f&&Mathf.Abs(dz)<1.1f&&Mathf.Abs(a.Y-goal.y)<2.5f){Whole=true;Finish();return;}
     var pa=new Vector3(a.X*C,a.Y,a.Z*C);
     for(int i=0;i<8;i++){int x=a.X+DX[i],z=a.Z+DZ[i];float y=Floor(x,z,a.Y);if(float.IsNaN(y))continue;float len=i<4?1:1.414f,up=y-a.Y;if(up>2.3f*len||up<-9)continue;long m=K(x,z,Mathf.RoundToInt(y/2));Node o;all.TryGetValue(m,out o);if(o!=null&&o.Done)continue;if(!Free(x,z,y))continue;
      var pb=new Vector3(x*C,y,z*C);float cost=a.G+len*(1+Mathf.Max(0,up)*.2f+(up<-3?.6f:0)+Taste(x,z))+BadCost(pb);if(o!=null&&o.G<=cost)continue;
      byte w;if(!edge[i].TryGetValue(k,out w)){w=1;if(Physics.Linecast(pa+Vector3.up*1.25f,pb+Vector3.up*1.25f,Mask,QueryTriggerInteraction.Ignore))w=0;else if(up>.4f&&Physics.Linecast(pa+Vector3.up*.5f,pb+Vector3.up*.5f,Mask,QueryTriggerInteraction.Ignore))w=(byte)(up>1.3f?0:2);edge[i][k]=w;}if(w==0)continue;if(w==2)cost+=2;
      if(o==null)all[m]=o=new Node{X=x,Z=z};o.Y=y;o.G=cost;o.From=k;float ex=x-gx,ez=z-gz;Push(new N{K=m,F=cost+Mathf.Sqrt(ex*ex+ez*ez)*1.35f});}}
    }finally{sw.Stop();}}
   void Finish(){Done=true;if(Whole)Path.Add(goal);long k=best;while(k!=start&&k!=-1){var a=all[k];Path.Add(new Vector3(a.X*C,a.Y,a.Z*C));k=a.From;}Path.Reverse();}
  }
  // da para ir em linha reta?
  public static bool Clear(Vector3 a,Vector3 b){var d=b-a;float dy=d.y;d.y=0;float l=d.magnitude;if(l<.1f)return true;RaycastHit h;var f=(b-a);if(Physics.SphereCast(a+Vector3.up*1.2f,.4f,f.normalized,out h,f.magnitude,Mask,QueryTriggerInteraction.Ignore)&&!h.collider.GetComponentInParent<PlayerInfo>())return false;
   int n=Mathf.CeilToInt(l/1.6f);float y=a.y;for(int i=1;i<=n;i++){var p=a+d*((float)i/n);float v=Down(p.x,p.z,y+2.2f,6);if(float.IsNaN(v)||v-y>1.3f||y-v>3.5f)return false;y=v;}return Mathf.Abs(y-b.y)<3;}
 }
}
