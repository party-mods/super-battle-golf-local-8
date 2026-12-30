#if TESTE
using System;using System.Collections;using System.Collections.Generic;using System.IO;using System.Linq;using Mirror;using UnityEngine;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;
namespace SbgSeats{
 // Joga sozinho: cada linha de BepInEx/Local8.teste e "telas bots segundos". Tira fotos e anota.
 public sealed class Test:MonoBehaviour{
  static string Root{get{return BepInEx.Paths.BepInExRootPath;}}static string Plan{get{return Path.Combine(Root,"Local8.teste");}}
  public static bool Active;public static SeatData P1;public Plugin Pl;public Lobby Lob;readonly List<Gamepad> pads=new List<Gamepad>();int run,shot;
  IEnumerator Start(){
   yield return new WaitForSecondsRealtime(6);if(!File.Exists(Plan))yield break;Active=true;Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
   var L=File.ReadAllLines(Plan).Where(x=>x.Trim().Length>0).ToList();File.Delete(Plan);Directory.CreateDirectory(Path.Combine(Root,"fotos"));
   while(pads.Count<8)pads.Add(InputSystem.AddDevice<Gamepad>("Local8Teste"+pads.Count));
   foreach(var l0 in L){var pt=l0.Split('|');var l=pt[0].Trim();Vote.Force=pt.Length>1?pt[1].Split(',').Select(x=>x.Trim()).ToArray():null;if(pt.Length>2){var lo=UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales.FirstOrDefault(x=>x.Identifier.Code.Equals(pt[2].Trim(),StringComparison.OrdinalIgnoreCase));Ctx.Log("idioma "+pt[2]+" "+(bool)lo+" de "+string.Join(" ",UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales.Locales.Select(x=>x.Identifier.Code)));if(lo)UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale=lo;yield return new WaitForSecondsRealtime(1);}if(pt.Length>3)BotBrain.Diff=int.Parse(pt[3]);var a=l.Split(' ').Select(int.Parse).ToArray();run++;Ctx.Log("TESTE "+run+": "+a[0]+" telas, "+a[1]+" bots");
    float t=Time.unscaledTime;while(!SingletonBehaviour<MainMenu>.HasInstance||LoadingScreen.IsVisible||!Lob.Ready){if(Time.unscaledTime-t>60){Ctx.Log("TESTE: menu nao voltou");Application.Quit();yield break;}yield return null;}
    yield return new WaitForSecondsRealtime(3);Lob.TestOpen();yield return new WaitForSecondsRealtime(1);
    for(int i=0;i<a[0];i++){yield return Press(i,GamepadButton.South);yield return new WaitForSecondsRealtime(.45f);}
    for(int i=0;i<a[1];i++)yield return Press(0,GamepadButton.RightShoulder);
    yield return new WaitForSecondsRealtime(4);for(int i=0;i<a[0];i++)for(int j=0;j<4;j++){for(int k=0;k<=i*3+j*2;k++)yield return Press(i,GamepadButton.DpadRight);yield return Press(i,GamepadButton.DpadDown);}for(int i=0;i<a[0];i++)for(int k=0;k<3;k++)yield return Press(i,GamepadButton.DpadUp);yield return Press(0,GamepadButton.West);yield return Shot("entrada");yield return Press(0,GamepadButton.West);yield return Press(0,GamepadButton.West);yield return Press(0,GamepadButton.Start);yield return new WaitForSecondsRealtime(1.2f);
    if(a.Length<4)yield return Press(0,GamepadButton.LeftShoulder);
    for(int e=0;e<2;e++){t=Time.unscaledTime;while(Lob.Stage!=e&&Time.unscaledTime-t<20)yield return null;yield return new WaitForSecondsRealtime(.6f);
     for(int i=0;i<a[0];i++)for(int k=0;k<UnityEngine.Random.Range(0,6);k++)yield return Press(i,GamepadButton.DpadRight);yield return Shot(e==0?"area":"dificuldade");
     for(int i=0;i<a[0];i++)yield return Press(i,GamepadButton.South);}
    t=Time.unscaledTime;while(Lob.Stage!=2&&Lob.Stage!=-2&&Time.unscaledTime-t<20)yield return null;yield return new WaitForSecondsRealtime(.5f);
    yield return Shot("sorteio");yield return new WaitForSecondsRealtime(3.5f);yield return Shot("carregando");
    t=Time.unscaledTime;ended=false;float next=t+3;while(Time.unscaledTime-t<a[2]){if(Time.unscaledTime>next){next=Time.unscaledTime+13;yield return Shot("jogo");}if(Time.unscaledTime-t>20&&!NetworkServer.active)break;if(Final.On&&!ended){ended=true;t=Time.unscaledTime-a[2]+11;}yield return null;}
    Ctx.Log("TESTE "+run+" fim, voltando ao menu");GameManager.ExitToMainMenu(false,true);yield return new WaitForSecondsRealtime(8);yield return Shot("menu");Ctx.Log("no menu, "+Sounds.Report());}
   BotBrain.Diff=1;for(int i=0;i<9;i++)Looks.Choose(i,new string[5]);PlayerPrefs.Save();Ctx.Log("TESTE COMPLETO");yield return new WaitForSecondsRealtime(2);Application.Quit();}
  bool fin,ended;IEnumerator Late(){yield return new WaitForSecondsRealtime(1);yield return Shot("final");yield return new WaitForSecondsRealtime(4.5f);yield return Shot("premios");}
  IEnumerator Press(int i,GamepadButton b){InputSystem.QueueStateEvent(pads[i],new GamepadState().WithButton(b));yield return null;yield return null;yield return null;InputSystem.QueueStateEvent(pads[i],new GamepadState());yield return null;yield return null;yield return null;}
  IEnumerator Shot(string n){yield return new WaitForEndOfFrame();try{var x=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);x.Apply();File.WriteAllBytes(Path.Combine(Root,"fotos/"+run+"-"+(shot++).ToString("00")+"-"+n+".jpg"),ImageConversion.EncodeToJPG(x,82));Destroy(x);}catch(Exception e){Ctx.Once("foto: "+e.Message);}}
  void Update(){if(Active&&Time.frameCount%60==0&&File.Exists(Path.Combine(Root,"Local8.para"))){File.Delete(Path.Combine(Root,"Local8.para"));Ctx.Log("TESTE parado");Application.Quit();}if(Final.On&&!fin){fin=true;StartCoroutine(Late());}if(!Final.On)fin=false;if(!Active||!Ctx.On||P1==null||!NetworkServer.active)return;P1.Info=GameManager.LocalPlayerInfo;P1.Remotes.Clear();for(int i=1;i<9;i++)if(Ctx.S[i]!=null&&Ctx.S[i].Info)P1.Remotes.Add(Ctx.S[i].Info);P1.Brain.Tick();}
 }
}
#endif
