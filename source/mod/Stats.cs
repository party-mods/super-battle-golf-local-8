using System.Collections.Generic;using System.Linq;using UnityEngine;
namespace SbgSeats{
 // Numeros da partida para os premios do fim
 public static class Stats{
  public static readonly float[] Far=new float[9];public static readonly int[] Lost=new int[9];static readonly Vector3[] from=new Vector3[9],was=new Vector3[9];static readonly bool[] move=new bool[9],back=new bool[9];
  public static void Reset(){for(int i=0;i<9;i++){Far[i]=0;Lost[i]=0;move[i]=back[i]=false;was[i]=Vector3.zero;}}
  static PlayerInfo Info(int i){return i==0?GameManager.LocalPlayerInfo:Ctx.S[i]!=null?Ctx.S[i].Info:null;}
  public static void Tick(){var st=CourseManager.MatchState;if(SingletonBehaviour<DrivingRangeManager>.HasInstance||st!=MatchState.Ongoing&&st!=MatchState.CountingDownToEnd&&st!=MatchState.Overtime){for(int i=0;i<9;i++)move[i]=back[i]=false;return;}
   for(int i=0;i<9;i++){var p=Info(i);var b=p&&p.AsGolfer?p.AsGolfer.OwnBall:null;if(!b||!b.Rigidbody){move[i]=false;continue;}var x=b.transform.position;float v=b.Rigidbody.linearVelocity.magnitude;
    bool r=b.OutOfBoundsReturnState!=BallOutOfBoundsReturnState.None;if(r&&!back[i]){Lost[i]++;move[i]=false;}back[i]=r;if(r){was[i]=x;continue;}
    if(!move[i]&&v>1.5f){move[i]=true;from[i]=was[i];}else if(move[i]&&(v<.3f||p.AsGolfer.IsMatchResolved)){move[i]=false;var d=x-from[i];d.y=0;if(d.magnitude<700)Far[i]=Mathf.Max(Far[i],d.magnitude);}
    if(!move[i])was[i]=x;}}
  public sealed class Award{public string T,V;public int Seat;}
  // cada premio vai para quem mais se destacou; no empate, ganha quem ainda nao tem premio, e gente antes de bot
  public static List<Award> Make(List<Final.Row> l){var r=new List<Award>();var n=new Dictionary<int,int>();
   System.Action<string,System.Func<Final.Row,float>,System.Func<float,string>,float> add=(t,f,s,min)=>{var w=l.OrderByDescending(f).ThenBy(x=>n.ContainsKey(x.Seat)?n[x.Seat]:0).ThenBy(x=>x.Bot?1:0).First();float v=f(w);if(v<min)return;int q;n.TryGetValue(w.Seat,out q);n[w.Seat]=q+1;r.Add(new Award{T=t,V=s(v),Seat=w.Seat});};
   System.Func<float,string> m=v=>v.ToString("0")+" m",c=v=>"\u00d7"+v.ToString("0");
   add(Ctx.T("Tacada mais longa","Longest shot"),x=>Mathf.Round(Far[x.Seat]),m,20);add(Ctx.T("Quem mais derrubou","Most knockouts"),x=>x.Ko,c,1);add(Ctx.T("Quem mais perdeu bola","Lost the most balls"),x=>Lost[x.Seat],c,1);add(Ctx.T("Saco de pancada","Punching bag"),x=>x.Down,c,1);
   add(Ctx.T("Colecionador de itens","Item collector"),x=>x.Items,c,2);add(Ctx.T("Encaçapou de mais longe","Longest chip-in"),x=>Mathf.Round(x.Chip),m,3);int fm=l.Max(x=>x.Fin);if(fm>0){int lo=l.Where(x=>x.Fin==fm).Min(x=>x.Strokes);add(Ctx.T("Menos tacadas","Fewest strokes"),x=>x.Fin==fm?10000-x.Strokes:0,v=>lo.ToString(),1);}
   while(r.Count>6){int worst=r.FindLastIndex(a=>n[a.Seat]==n.Values.Max());n[r[worst].Seat]--;r.RemoveAt(worst);}
   Ctx.Log("premios: "+string.Join(", ",r.Select(a=>a.T+" = P"+(a.Seat+1)+" "+a.V)));return r;}
 }
}
