using System;using System.Collections.Generic;using UnityEngine;
namespace SbgSeats{
 // Mapa andavel da fase: relevo, agua/lava, limites e lugares onde algum bot ja caiu
 public static class Nav{
  const float C=4;static readonly Dictionary<long,float> h=new Dictionary<long,float>();static readonly List<Vector3> bad=new List<Vector3>();static int frame=-1;
  public static void Clear(){h.Clear();bad.Clear();}
  public static void Bad(Vector3 p){foreach(var b in bad)if((b-p).sqrMagnitude<16)return;if(bad.Count<80)bad.Add(p);}
  static long K(int x,int z){return ((long)x<<32)|(uint)z;}
  // altura do chao, ou NaN quando nao da para pisar
  static float H(int x,int z){float v;long k=K(x,z);if(h.TryGetValue(k,out v))return v;var p=new Vector3(x*C,0,z*C);
   try{v=TerrainManager.GetWorldHeightAtPoint(p,false,true);p.y=v;if(v<MainOutOfBoundsHazard.Height+.35f||!BoundsManager.IsPointInLevelBoundsImmediate(p+Vector3.up))v=float.NaN;}catch{v=float.NaN;}
   h[k]=v;return v;}
  public static bool Safe(Vector3 p){int x=Mathf.RoundToInt(p.x/C),z=Mathf.RoundToInt(p.z/C);if(float.IsNaN(H(x,z)))return false;foreach(var b in bad)if((b-p).sqrMagnitude<25&&Mathf.Abs(b.x-p.x)<5)return false;return true;}
  static float Pen(int x,int z){float s=0;for(int i=-1;i<2;i++)for(int j=-1;j<2;j++)if((i|j)!=0&&float.IsNaN(H(x+i,z+j)))s+=.35f;foreach(var b in bad){float dx=b.x-x*C,dz=b.z-z*C;if(dx*dx+dz*dz<36)s+=8;}return s;}
  struct N{public float F;public int X,Z;}
  static void Push(List<N> q,N n){q.Add(n);int i=q.Count-1;while(i>0){int p=(i-1)/2;if(q[p].F<=q[i].F)break;var t=q[p];q[p]=q[i];q[i]=t;i=p;}}
  static N Pop(List<N> q){var r=q[0];int l=q.Count-1;q[0]=q[l];q.RemoveAt(l);int i=0;while(true){int a=i*2+1;if(a>=l)break;if(a+1<l&&q[a+1].F<q[a].F)a++;if(q[i].F<=q[a].F)break;var t=q[i];q[i]=q[a];q[a]=t;i=a;}return r;}
  static readonly int[] DX={1,-1,0,0,1,1,-1,-1},DZ={0,0,1,-1,1,-1,1,-1};
  public static bool CanPlan{get{return frame!=Time.frameCount;}}
  public static List<Vector3> Path(Vector3 a,Vector3 b){
   frame=Time.frameCount;int sx=Mathf.RoundToInt(a.x/C),sz=Mathf.RoundToInt(a.z/C),gx=Mathf.RoundToInt(b.x/C),gz=Mathf.RoundToInt(b.z/C);
   var g=new Dictionary<long,float>();var from=new Dictionary<long,long>();var done=new HashSet<long>();var q=new List<N>();long s=K(sx,sz),best=s;float bh=1e9f;g[s]=0;Push(q,new N{X=sx,Z=sz});int n=0;
   while(q.Count>0&&n++<9000){var c=Pop(q);long k=K(c.X,c.Z);if(!done.Add(k))continue;float dx=c.X-gx,dz=c.Z-gz,hd=Mathf.Sqrt(dx*dx+dz*dz);if(hd<bh){bh=hd;best=k;}if(hd<1.1f)break;float h0=H(c.X,c.Z);if(float.IsNaN(h0))h0=a.y;
    for(int i=0;i<8;i++){int x=c.X+DX[i],z=c.Z+DZ[i];long m=K(x,z);if(done.Contains(m))continue;float h1=H(x,z);if(float.IsNaN(h1))continue;float up=h1-h0;float len=i<4?1:1.414f;if(up>3.4f*len||up<-9)continue;
     float cost=g[k]+len*(1+Mathf.Max(0,up)*.25f+(up<-4?.8f:0))+Pen(x,z)*.5f;float o;if(g.TryGetValue(m,out o)&&o<=cost)continue;g[m]=cost;from[m]=k;float ex=x-gx,ez=z-gz;Push(q,new N{X=x,Z=z,F=cost+Mathf.Sqrt(ex*ex+ez*ez)*1.02f});}}
   var r=new List<Vector3>();if(bh<1.6f)r.Add(b);while(best!=s){int x=(int)(best>>32),z=(int)(uint)(best&0xffffffffL);r.Add(new Vector3(x*C,H(x,z),z*C));if(!from.TryGetValue(best,out best))break;}r.Reverse();return r;}
  public static bool Clear(Vector3 a,Vector3 b){var d=b-a;d.y=0;float l=d.magnitude;int n=Mathf.CeilToInt(l/2.5f);float y=a.y;for(int i=1;i<=n;i++){var p=a+d*((float)i/n);int x=Mathf.RoundToInt(p.x/C),z=Mathf.RoundToInt(p.z/C);float v=H(x,z);if(float.IsNaN(v)||v-y>3||Pen(x,z)>1.2f)return false;y=v;}return true;}
 }
}
