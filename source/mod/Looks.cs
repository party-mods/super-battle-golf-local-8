using System;using System.Collections;using System.Collections.Generic;using System.Linq;using Cysharp.Threading.Tasks;using UnityEngine;using UnityEngine.AddressableAssets;
using Key=PlayerCosmeticsSwitcher.CosmeticKey;using Cat=PlayerCosmeticsMetadata.Category;
namespace SbgSeats{
 // Cada jogador com um visual diferente, com todas as pecas do jogo. Vale so na partida local: nada e salvo nem liberado na conta.
 public static class Looks{
  sealed class Opt{public string G;public sbyte V;public Sprite I;public Key K{get{return new Key{metadataKey=G,variationIndex=V};}}public string Id{get{return G+":"+V;}}}
  static readonly Dictionary<Cat,List<Opt>> all=new Dictionary<Cat,List<Opt>>();static bool ready,loading;static readonly Dictionary<string,Opt> pick=new Dictionary<string,Opt>();
  static readonly Cat[] Use={Cat.Hat,Cat.Clothing,Cat.Hair,Cat.Shoes,Cat.Club,Cat.Golfball};
  public static bool Ready{get{return ready;}}static readonly Dictionary<string,string> kept=new Dictionary<string,string>();public static void Reset(){pick.Clear();kept.Clear();}
  public static IEnumerator Load(){
   if(ready||loading)yield break;loading=true;var loc=Addressables.LoadResourceLocationsAsync((object)"cosmetics-metadata",typeof(PlayerCosmeticsMetadata));yield return loc;if(loc.Result==null||loc.Result.Count==0){loading=false;Ctx.Once("lista de pecas vazia");yield break;}
   var h=Addressables.LoadAssetsAsync<PlayerCosmeticsMetadata>(loc.Result,null);yield return h;var next=new Dictionary<Cat,List<Opt>>();int bad=0;
   if(h.Result!=null)foreach(var m in h.Result.Where(x=>x&&x.allowedInFreeForAll&&Use.Contains(x.category)).OrderBy(x=>x.cost).ThenBy(x=>x.name)){string id=m.PersistentGuid;if(string.IsNullOrEmpty(id)){bad++;continue;}List<Opt> l;if(!next.TryGetValue(m.category,out l))next[m.category]=l=new List<Opt>();
    int n=m.variations==null?0:m.variations.Length;if(n==0)l.Add(new Opt{G=id,I=m.icon});else for(int i=0;i<n&&i<16;i++)if(m.variations[i].allowedInFreeForAll)l.Add(new Opt{G=id,V=(sbyte)i,I=m.icon});}
   foreach(var x in next)all[x.Key]=x.Value;ready=next.Count>0;loading=false;Ctx.Log("pecas: "+string.Join(", ",all.Select(x=>x.Key+"="+x.Value.Select(o=>o.G).Distinct().Count()+" ("+x.Value.Count+" com as cores)"))+(bad>0?", sem codigo "+bad:""));}
  // ---- escolha de cada jogador na tela de entrada: "" = automatico, "-" = nada, senao a peca ----
  public static readonly Cat[] Slots={Cat.Hat,Cat.Hair,Cat.Clothing,Cat.Shoes};public const int Skin=4;static readonly string[][] chosen=new string[9][];
  static List<string> Ids(int slot){var r=new List<string>{""};if(slot==Skin){try{var k=GameManager.PlayerCosmeticsSettings.skinColors;for(int i=0;i<k.Length;i++)if(PlayerCosmeticsSwitcher.ValidateSkinColorForTeam(i,Team.None)==i)r.Add(i.ToString());}catch(Exception e){Ctx.Once("cores: "+e.Message);}return r;}
   if(slot==0)r.Add("-");List<Opt> l;if(all.TryGetValue(Slots[slot],out l))foreach(var g in l.GroupBy(x=>x.G))r.Add(g.First().Id);return r;}
  public static string Place(int slot,string id){var l=Ids(slot);int i=l.IndexOf(id??"");return i<1?"":i+"/"+(l.Count-1);}
  public static string Next(int slot,string now,int d){var l=Ids(slot);int i=Mathf.Max(0,l.IndexOf(now??""));return l[(i+d+l.Count)%l.Count];}
  public static bool Show(int slot,string id,out Sprite s,out Color c){s=null;c=Color.white;if(string.IsNullOrEmpty(id)||id=="-")return false;if(slot==Skin){int i;if(!int.TryParse(id,out i))return false;try{c=GameManager.PlayerCosmeticsSettings.skinColors[i].iconColor;c.a=1;}catch{return false;}return true;}
   List<Opt> l;if(!all.TryGetValue(Slots[slot],out l))return false;var o=l.FirstOrDefault(x=>x.Id==id);if(o==null)return false;s=o.I;return true;}
  public static string[] Saved(int seat){var r=new string[5];for(int i=0;i<5;i++)r[i]=PlayerPrefs.GetString("Local8.visual."+seat+"."+i,"");for(int i=0;i<4&&ready;i++)if(r[i]!=""&&r[i]!="-"&&!Ids(i).Contains(r[i]))r[i]=Ids(i).FirstOrDefault(x=>x.StartsWith(r[i].Split(':')[0]+":"))??"";return r;}
  public static void Choose(int seat,string[] c){chosen[seat]=c;if(c==null)return;for(int i=0;i<5;i++)PlayerPrefs.SetString("Local8.visual."+seat+"."+i,c[i]??"");}
  static string Picked(int seat,Cat c){var q=chosen[seat];int i=Array.IndexOf(Slots,c);return q==null||i<0?"":q[i]??"";}
  // veste o que a pessoa escolheu; devolve se ela escolheu a cor da pele
  public static bool Wear(int seat,PlayerInfo p){var q=chosen[seat];if(q==null)return false;var sw=p.Cosmetics.Switcher;string log="";for(int i=0;i<4;i++)try{if(string.IsNullOrEmpty(q[i]))continue;Key k;if(q[i]=="-")k=new Key();else{List<Opt> l;if(!all.TryGetValue(Slots[i],out l))continue;var o=l.FirstOrDefault(x=>x.Id==q[i]);if(o==null)continue;k=o.K;}
     log+=" "+Slots[i];if(i==0)sw.SetHatModel(k).Forget();else if(i==1)sw.SetHairModel(k).Forget();else if(i==2)sw.SetBodyModel(k).Forget();else sw.SetShoesModel(k).Forget();}catch(Exception e){Ctx.Once("escolha "+i+": "+e);}
   int skin;bool has=int.TryParse(q[Skin],out skin);if(has)try{sw.SetSkinColor(skin,Team.None);log+=" cor";}catch(Exception e){Ctx.Once("escolha cor: "+e);has=false;}if(log!="")Ctx.Log("escolha do P"+(seat+1)+":"+log);return has;}
  static Key Now(PlayerInfo p,Cat c){var s=p.Cosmetics.Switcher;return c==Cat.Hat?s.CurrentHatRuntimeKey:c==Cat.Clothing?s.CurrentBodyRuntimeKey:c==Cat.Hair?s.CurrentHairRuntimeKey:c==Cat.Shoes?s.CurrentShoesRuntimeKey:c==Cat.Club?s.CurrentClubRuntimeKey:p.Cosmetics.golfBallCosmeticKey;}
  static string Id(Key k){return k==null||string.IsNullOrEmpty(k.metadataKey)?"":k.metadataKey+":"+k.variationIndex;}
  // so troca o que estiver igual ao de outro jogador: visual escolhido na loja continua valendo
  public static void Dress(SeatData s){
   var log="";foreach(var c in Use)try{
    if(Picked(s.Index,c)!="")continue;List<Opt> l;if(!all.TryGetValue(c,out l)||l.Count<2)continue;string k=s.Index+"/"+c;Opt o;
    if(!pick.TryGetValue(k,out o)){var used=new HashSet<string>();for(int i=0;i<9;i++){var h=Picked(i,c);if(h!="")used.Add(h);}for(int i=0;i<s.Index;i++){if(Picked(i,c)!="")continue;var p=i==0?GameManager.LocalPlayerInfo:Ctx.S[i]!=null?Ctx.S[i].Info:null;Opt q;if(i>0&&pick.TryGetValue(i+"/"+c,out q)){string kp;if(q!=null)used.Add(q.Id);else if(kept.TryGetValue(i+"/"+c,out kp))used.Add(kp);}else if(p&&p.Cosmetics)used.Add(Id(Now(p,c)));}
     if(!used.Contains(Id(Now(s.Info,c)))){o=null;kept[k]=Id(Now(s.Info,c));}else{var free=l.Where(x=>!used.Contains(x.Id)).ToList();if(free.Count==0)free=l;var g=free.GroupBy(x=>x.G).ToList();var w=g[(s.Index*3+(int)c)%g.Count].ToList();o=w[(s.Index*5+(int)c)%w.Count];}pick[k]=o;}
    if(o==null)continue;var sw=s.Info.Cosmetics.Switcher;log+=" "+c;
    if(c==Cat.Hat)sw.SetHatModel(o.K).Forget();else if(c==Cat.Clothing)sw.SetBodyModel(o.K).Forget();else if(c==Cat.Hair)sw.SetHairModel(o.K).Forget();else if(c==Cat.Shoes)sw.SetShoesModel(o.K).Forget();else if(c==Cat.Club)sw.SetClubModel(o.K).Forget();else s.Info.Cosmetics.NetworkgolfBallCosmeticKey=o.K;
   }catch(Exception e){Ctx.Once("visual "+c+": "+e);}
   if(log!="")Ctx.Log("visual do P"+(s.Index+1)+":"+log);}
 }
}
