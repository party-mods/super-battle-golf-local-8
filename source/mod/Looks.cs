using System;using System.Collections;using System.Collections.Generic;using System.Linq;using Cysharp.Threading.Tasks;using UnityEngine;using UnityEngine.AddressableAssets;
using Key=PlayerCosmeticsSwitcher.CosmeticKey;using Cat=PlayerCosmeticsMetadata.Category;
namespace SbgSeats{
 // Cada jogador com um visual diferente, usando so o que a conta ja tem liberado. Nada e salvo.
 public static class Looks{
  sealed class Opt{public string G;public sbyte V;public Key K{get{return new Key{metadataKey=G,variationIndex=V};}}public string Id{get{return G+":"+V;}}}
  static readonly Dictionary<Cat,List<Opt>> all=new Dictionary<Cat,List<Opt>>();static bool ready,loading;static readonly Dictionary<string,Opt> pick=new Dictionary<string,Opt>();
  static readonly Cat[] Use={Cat.Hat,Cat.Clothing,Cat.Hair,Cat.Shoes,Cat.Club,Cat.Golfball};
  public static bool Ready{get{return ready;}}public static void Reset(){pick.Clear();}
  public static IEnumerator Load(){
   if(ready||loading)yield break;loading=true;float t=Time.unscaledTime;while(!CosmeticsUnlocksManager.IsLoaded){if(Time.unscaledTime-t>60){loading=false;yield break;}yield return null;}
   var ids=new List<string>();try{ids=SingletonBehaviour<CosmeticsUnlocksManager>.Instance.purchases.Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToList();}catch(Exception e){Ctx.Once("visuais: "+e.Message);}
   foreach(var id in ids){var loc=Addressables.LoadResourceLocationsAsync((object)id,typeof(PlayerCosmeticsMetadata));yield return loc;bool ok=loc.Result!=null&&loc.Result.Count>0;Addressables.Release(loc);if(!ok)continue;
    var h=Addressables.LoadAssetAsync<PlayerCosmeticsMetadata>((object)id);yield return h;var m=h.Result;if(!m||!m.allowedInFreeForAll)continue;List<Opt> l;if(!all.TryGetValue(m.category,out l))all[m.category]=l=new List<Opt>();
    int n=m.variations==null?0:m.variations.Length;if(n==0)l.Add(new Opt{G=id});else for(int i=0;i<n&&i<16;i++)if(m.variations[i].allowedInFreeForAll)l.Add(new Opt{G=id,V=(sbyte)i});}
   ready=true;loading=false;Ctx.Log("visuais liberados: "+string.Join(", ",all.Select(x=>x.Key+"="+x.Value.Count)));}
  static Key Now(PlayerInfo p,Cat c){var s=p.Cosmetics.Switcher;return c==Cat.Hat?s.CurrentHatRuntimeKey:c==Cat.Clothing?s.CurrentBodyRuntimeKey:c==Cat.Hair?s.CurrentHairRuntimeKey:c==Cat.Shoes?s.CurrentShoesRuntimeKey:c==Cat.Club?s.CurrentClubRuntimeKey:p.Cosmetics.golfBallCosmeticKey;}
  static string Id(Key k){return k==null||string.IsNullOrEmpty(k.metadataKey)?"":k.metadataKey+":"+k.variationIndex;}
  // so troca o que estiver igual ao de outro jogador: visual escolhido na loja continua valendo
  public static void Dress(SeatData s){
   var log="";foreach(var c in Use)try{
    List<Opt> l;if(!all.TryGetValue(c,out l)||l.Count<2)continue;string k=s.Index+"/"+c;Opt o;
    if(!pick.TryGetValue(k,out o)){var used=new HashSet<string>();for(int i=0;i<s.Index;i++){var p=i==0?GameManager.LocalPlayerInfo:Ctx.S[i]!=null?Ctx.S[i].Info:null;Opt q;if(i>0&&pick.TryGetValue(i+"/"+c,out q)){if(q!=null)used.Add(q.Id);}else if(p&&p.Cosmetics)used.Add(Id(Now(p,c)));}
     if(!used.Contains(Id(Now(s.Info,c))))o=null;else{var free=l.Where(x=>!used.Contains(x.Id)).ToList();if(free.Count==0)free=l;var g=free.GroupBy(x=>x.G).ToList();var w=g[(s.Index*3+(int)c)%g.Count].ToList();o=w[(s.Index*5+(int)c)%w.Count];}pick[k]=o;}
    if(o==null)continue;var sw=s.Info.Cosmetics.Switcher;log+=" "+c;
    if(c==Cat.Hat)sw.SetHatModel(o.K).Forget();else if(c==Cat.Clothing)sw.SetBodyModel(o.K).Forget();else if(c==Cat.Hair)sw.SetHairModel(o.K).Forget();else if(c==Cat.Shoes)sw.SetShoesModel(o.K).Forget();else if(c==Cat.Club)sw.SetClubModel(o.K).Forget();else s.Info.Cosmetics.NetworkgolfBallCosmeticKey=o.K;
   }catch(Exception e){Ctx.Once("visual "+c+": "+e);}
   if(log!="")Ctx.Log("visual do P"+(s.Index+1)+":"+log);}
 }
}
