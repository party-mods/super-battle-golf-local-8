using System;using System.Collections.Generic;using FMOD.Studio;using FMODUnity;using UnityEngine;
namespace SbgSeats{
 // Vigia de som: varios jogadores no mesmo PC podem deixar um som continuo sem dono, que nunca para. Aqui ele e cortado.
 public static class Sounds{
  static readonly List<EventDescription> loops=new List<EventDescription>();static float next;static int banks=-1;static readonly Dictionary<string,int> cut=new Dictionary<string,int>();static readonly Dictionary<IntPtr,int> old=new Dictionary<IntPtr,int>();
  static void Load(){Bank[] b;if(RuntimeManager.StudioSystem.getBankList(out b)!=FMOD.RESULT.OK||b.Length==banks)return;banks=b.Length;loops.Clear();foreach(var x in b){EventDescription[] e;if(x.getEventList(out e)!=FMOD.RESULT.OK)continue;foreach(var d in e){bool one,sn;d.isOneshot(out one);d.isSnapshot(out sn);if(!one||sn)loops.Add(d);}}}
  static string Name(EventDescription d){string p;if(d.getPath(out p)==FMOD.RESULT.OK&&!string.IsNullOrEmpty(p))return p.Replace("event:/","");FMOD.GUID g;d.getID(out g);return g.ToString();}
  static bool Same(EventReference a,EventDescription d){FMOD.GUID g;d.getID(out g);return !a.IsNull&&a.Guid.Equals(g);}
  // corta as copias do evento que nenhum objeto do jogo controla
  static void Orphans(EventReference r,HashSet<IntPtr> own,bool now=false){if(r.IsNull)return;foreach(var d in loops){if(!Same(r,d))continue;EventInstance[] l;if(d.getInstanceList(out l)!=FMOD.RESULT.OK)return;foreach(var i in l){if(own.Contains(i.handle)){old.Remove(i.handle);continue;}PLAYBACK_STATE s;i.getPlaybackState(out s);if(s!=PLAYBACK_STATE.PLAYING&&s!=PLAYBACK_STATE.SUSTAINING&&s!=PLAYBACK_STATE.STARTING)continue;int n;old.TryGetValue(i.handle,out n);old[i.handle]=++n;if(n<2&&!now)continue;i.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);old.Remove(i.handle);string k=Name(d);int c;cut.TryGetValue(k,out c);cut[k]=c+1;}return;}}
  static readonly HashSet<IntPtr> a=new HashSet<IntPtr>(),f=new HashSet<IntPtr>(),q=new HashSet<IntPtr>(),u=new HashSet<IntPtr>(),us=new HashSet<IntPtr>(),h=new HashSet<IntPtr>(),ice=new HashSet<IntPtr>();
  public static void Tick(){
   if(!Ctx.On||Time.unscaledTime<next)return;next=Time.unscaledTime+1;try{Load();var A=GameManager.AudioSettings;if(!A)return;a.Clear();f.Clear();q.Clear();u.Clear();us.Clear();h.Clear();ice.Clear();
    foreach(var p in UnityEngine.Object.FindObjectsByType<PlayerAudio>(FindObjectsSortMode.None)){var i=p.playerInfo;if(!i)continue;if(i.AsGolfer&&i.AsGolfer.IsChargingSwing)a.Add(p.swingChargeInstance.handle);bool seen=i.Movement&&i.Movement.IsVisible;if(p.isPlayingFoliageSound&&seen)f.Add(p.movingInFoliageLoopInstance.handle);if(i.Movement&&i.Movement.IsKnockedOutOrRecovering)h.Add(p.knockedOutInstance.handle);}
    foreach(var e in UnityEngine.Object.FindObjectsByType<Entity>(FindObjectsSortMode.None))f.Add(e.movingInFoliageLoopSoundInstance.handle);
    foreach(var r in UnityEngine.Object.FindObjectsByType<ReticleManager>(FindObjectsSortMode.None))q.Add(r.currentReticleSoundLoop.handle);
    foreach(var c in UnityEngine.Object.FindObjectsByType<CameraModuleController>(FindObjectsSortMode.None)){u.Add(c.underwaterAmbience.handle);us.Add(c.underwaterSnapshot.handle);}
    Orphans(A.SwingChargeEvent,a);Orphans(A.FoliageLoopEvent,f);Orphans(A.RailgunZoomReticleLoopEvent,q);Orphans(A.UnderwaterCameraAmbience,u);Orphans(A.UnderwaterCameraSnapshot,us);Orphans(A.KnockedOutLoopEvent,h);
    // todos ouvem a mesma caixa de som: o abafado de um jogador nao pode abafar os outros
    ice.Clear();Orphans(A.FrozenInIceSnapshot,ice,true);Orphans(A.ElectromagnetShieldMuffleSnapshot,ice,true);Orphans(A.FlashCameraMuffleSnapshot,ice,true);
   }catch(Exception e){Ctx.Once("sons: "+e);}}
  public static string Report(){try{Load();string s="";foreach(var d in loops){int n;d.getInstanceCount(out n);if(n>0)s+=" "+Name(d)+"x"+n;}string c="";foreach(var k in cut)c+=" "+k.Key+"x"+k.Value;return "sons:"+s+(c!=""?" | cortados:"+c:"");}catch(Exception e){return "sons: "+e.Message;}}
 }
}
