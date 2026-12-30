using Brimstone.IO;using System;using System.Collections;using System.Collections.Generic;using System.Linq;using Cysharp.Threading.Tasks;using UnityEngine;using UnityEngine.AddressableAssets;
using Key=PlayerCosmeticsSwitcher.CosmeticKey;using Cat=PlayerCosmeticsMetadata.Category;
namespace SbgSeats{
 // Cada jogador com um visual diferente, usando so o que a conta ja tem liberado. Nada e salvo.
 public static class Looks{
  sealed class Opt{public string G;public sbyte V;public Sprite I;public Color C=Color.white;public Key K{get{return new Key{metadataKey=G,variationIndex=V};}}public string Id{get{return G+":"+V;}}}
  static readonly Dictionary<Cat,List<Opt>> all=new Dictionary<Cat,List<Opt>>();static bool ready,loading;static readonly Dictionary<string,Opt> pick=new Dictionary<string,Opt>();
  static readonly Cat[] Use={Cat.Hat,Cat.Clothing,Cat.Hair,Cat.Shoes,Cat.Club,Cat.Golfball};
  public static bool Ready{get{return ready;}}static readonly Dictionary<string,string> kept=new Dictionary<string,string>();public static bool Full;public static void Reset(){pick.Clear();kept.Clear();Full=false;}
  // pecas que todo mundo ja tem ao instalar o jogo
  static readonly string[] Free={/*LIVRES*/};static int had=-1;
  public static IEnumerator Load(){
   if(loading)yield break;loading=true;var ids=new List<string>();
   if(CosmeticsUnlocksManager.IsLoaded){Full=true;float t=Time.unscaledTime;while(!CosmeticsUnlocksManager.IsLoaded){if(Time.unscaledTime-t>60){loading=false;yield break;}yield return null;}
    try{ids.AddRange(SingletonBehaviour<CosmeticsUnlocksManager>.Instance.purchases);}catch(Exception e){Ctx.Once("visuais: "+e.Message);}
#if TESTE
    Ctx.Log("LIVRES "+string.Join(",",SingletonBehaviour<CosmeticsUnlocksManager>.Instance.defaultUnlockedGuids));
#endif
   }else{ // no menu o jogo ainda nao abriu a lista: le o salvamento, sem gravar nada
    BSaveData d=null;try{d=BSaveDataManager.GetSaveData("PlayerCosmetics.dat",true);}catch(Exception e){Ctx.Once("salvamento: "+e.Message);}
    if(d!=null){float t=Time.unscaledTime;while(d.IsReadingOrFlushing&&Time.unscaledTime-t<10)yield return null;byte[] raw=null;bool done=false;Read(d,x=>{raw=x;done=true;}).Forget();while(!done&&Time.unscaledTime-t<15)yield return null;
     if(raw!=null)try{var m=(CosmeticsUnlocksManager)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(CosmeticsUnlocksManager));CosmeticsUnlocksManager.SaveData sd;m.DeserializeData(raw,1u,ids,out sd);}catch(Exception e){Ctx.Once("lista de pecas: "+e.Message);}}
    ids.AddRange(Free);}
   ids=ids.Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToList();if(ids.Count==had){loading=false;yield break;}var next=new Dictionary<Cat,List<Opt>>();
   foreach(var id in ids){var loc=Addressables.LoadResourceLocationsAsync((object)id,typeof(PlayerCosmeticsMetadata));yield return loc;bool ok=loc.Result!=null&&loc.Result.Count>0;Addressables.Release(loc);if(!ok)continue;
    var h=Addressables.LoadAssetAsync<PlayerCosmeticsMetadata>((object)id);yield return h;var m=h.Result;if(!m||!m.allowedInFreeForAll)continue;List<Opt> l;if(!next.TryGetValue(m.category,out l))next[m.category]=l=new List<Opt>();
    int n=m.variations==null?0:m.variations.Length;if(n==0)l.Add(new Opt{G=id,I=m.icon});else for(int i=0;i<n&&i<16;i++)if(m.variations[i].allowedInFreeForAll)l.Add(new Opt{G=id,V=(sbyte)i,I=m.icon,C=n>1?m.variations[i].menuColor:Color.white});}
   all.Clear();foreach(var x in next)all[x.Key]=x.Value;had=ids.Count;ready=true;loading=false;Ctx.Log("visuais liberados: "+string.Join(", ",all.Select(x=>x.Key+"="+x.Value.Count)));}
  static async UniTaskVoid Read(BSaveData d,Action<byte[]> end){byte[] r=null;try{if(d.Exists())r=await d.ReadAllBytesAsync();}catch(Exception e){Ctx.Once("leitura das pecas: "+e.Message);}end(r);}
  // ---- escolha de cada jogador na tela de entrada: "" = automatico, "-" = nada, senao a peca ----
  public static readonly Cat[] Slots={Cat.Hat,Cat.Hair,Cat.Clothing,Cat.Shoes};public const int Skin=4;static readonly string[][] chosen=new string[9][];
  static List<string> Ids(int slot){var r=new List<string>{""};if(slot==Skin){try{var k=GameManager.PlayerCosmeticsSettings.skinColors;for(int i=0;i<k.Length;i++)if(PlayerCosmeticsSwitcher.ValidateSkinColorForTeam(i,Team.None)==i)r.Add(i.ToString());}catch(Exception e){Ctx.Once("cores: "+e.Message);}return r;}
   if(slot==0)r.Add("-");List<Opt> l;if(all.TryGetValue(Slots[slot],out l))foreach(var o in l)r.Add(o.Id);return r;}
  public static string Next(int slot,string now,int d){var l=Ids(slot);int i=Mathf.Max(0,l.IndexOf(now??""));return l[(i+d+l.Count)%l.Count];}
  public static bool Show(int slot,string id,out Sprite s,out Color c){s=null;c=Color.white;if(string.IsNullOrEmpty(id)||id=="-")return false;if(slot==Skin){int i;if(!int.TryParse(id,out i))return false;try{c=GameManager.PlayerCosmeticsSettings.skinColors[i].iconColor;c.a=1;}catch{return false;}return true;}
   List<Opt> l;if(!all.TryGetValue(Slots[slot],out l))return false;var o=l.FirstOrDefault(x=>x.Id==id);if(o==null)return false;s=o.I;c=o.C;c.a=1;return true;}
  public static string[] Saved(int seat){var r=new string[5];for(int i=0;i<5;i++)r[i]=PlayerPrefs.GetString("Local8.visual."+seat+"."+i,"");return r;}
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
