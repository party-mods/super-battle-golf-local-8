using System;using System.Collections.Generic;using TMPro;using UnityEngine;using UnityEngine.UI;
namespace SbgSeats{
 // Ajustes finos do painel de cada jogador: icones dos botoes, figuras da barra e fim de partida.
 public static class HudFix{
  static float next;
  static CanvasGroup Group(Component c){var g=c.GetComponent<CanvasGroup>();return g?g:c.gameObject.AddComponent<CanvasGroup>();}
  static void Show(Component c,bool on){if(!c)return;var f=c.GetComponent<Fade>();if(!f){if(on)return;f=c.gameObject.AddComponent<Fade>();f.G=Group(c);f.A=f.G.alpha;}if(on){if(f.Off){f.G.alpha=f.A;f.Off=false;}}else{if(!f.Off){f.A=f.G.alpha;f.Off=true;}f.G.alpha=0;}}
  sealed class Fade:MonoBehaviour{public CanvasGroup G;public float A;public bool Off;}
  // o texto traduzido chega depois e apaga o desenho do botao: coloca de volta
  static void Prompts(Component root,int seat){if(!root)return;foreach(var b in root.GetComponentsInChildren<ButtonPrompt>(false)){if(!b.labelObj||b.inputAction==null||b.labelObj.text.Contains("<voffset"))continue;int p=seat>0?Ctx.EnterSeat(seat):-1;try{
    string ic=InputManager.GetCompositeInputIconRichTextTags(b.inputAction,"",true);Ctx.Once("botao P"+(seat+1)+" "+b.labelObj.text+" = "+ic);if(string.IsNullOrEmpty(ic))continue;ic="<size="+b.iconSize.ToString(System.Globalization.CultureInfo.InvariantCulture)+"px><voffset="+b.verticalOffset.ToString(System.Globalization.CultureInfo.InvariantCulture)+"px>"+ic+"</voffset></size>";
    b.labelObj.text=b.alignment==ButtonPrompt.IconAlignment.Left?ic+b.labelObj.text:b.alignment==ButtonPrompt.IconAlignment.Top?ic+"\n"+b.labelObj.text:b.labelObj.text+ic;}finally{if(seat>0)Ctx.Exit(p);}}}
#if TESTE
  static bool dumped;static string Tree(Transform t,int d){string s="\n"+new string(' ',d)+t.name+(t.gameObject.activeSelf?"":" (off)")+" [";foreach(var c in t.GetComponents<Component>()){if(!c||c is Transform||c is CanvasRenderer)continue;s+=c.GetType().Name;var g=c as Image;if(g)s+="="+(g.sprite?g.sprite.name:"-")+"/"+(g.material?g.material.name:"-")+"/"+g.color+(g.enabled?"":" off");s+=" ";}s+="]";if(d<8)foreach(Transform x in t)s+=Tree(x,d+1);return s;}
  public static void Dump(Component a,Component b){if(dumped||!a||!b)return;dumped=true;Ctx.Log("ARVORE P1"+Tree(a.transform.parent,0));Ctx.Log("ARVORE P2"+Tree(b.transform.parent,0));}
#endif
  static string Path(Transform t,Transform root){string s="";while(t&&t!=root){s=t.name+"/"+s;t=t.parent;}return s;}
  static void Copy(HoleProgressBarUi from,HoleProgressBarUi to){if(!from||!to)return;var d=new Dictionary<string,Image>();foreach(var i in from.GetComponentsInChildren<Image>(true)){if(i.transform.IsChildOf(from.playerEntryParent))continue;string k=Path(i.transform,from.transform);if(!d.ContainsKey(k))d[k]=i;}
   foreach(var i in to.GetComponentsInChildren<Image>(true)){Image o;if(i.transform.IsChildOf(to.playerEntryParent)||!d.TryGetValue(Path(i.transform,to.transform),out o))continue;if(i.sprite!=o.sprite||i.color!=o.color||i.enabled!=o.enabled||i.gameObject.activeSelf!=o.gameObject.activeSelf||i.transform.localScale!=o.transform.localScale){Ctx.Once("barra: "+Path(i.transform,to.transform)+" "+(i.sprite?i.sprite.name:"-")+" > "+(o.sprite?o.sprite.name:"-")+" ativo "+i.gameObject.activeSelf+">"+o.gameObject.activeSelf+" cor "+i.color+">"+o.color);i.sprite=o.sprite;i.color=o.color;i.enabled=o.enabled;i.gameObject.SetActive(o.gameObject.activeSelf);i.transform.localScale=o.transform.localScale;}}}
  // rostos do placar, iguais para todos por serem da mesma conta: ganham a cor de cada jogador
  static void Board(){foreach(var e in UnityEngine.Object.FindObjectsByType<ScoreboardEntry>(FindObjectsSortMode.None)){if(!e.playerIcon||!e.name)continue;int k=SeatByName(((TMP_Text)e.name).text);if(k<0)e.playerIcon.color=Color.white;else{e.playerIcon.sprite=null;e.playerIcon.color=Lobby.Cor(k);}}}
  static int SeatByName(string t){if(string.IsNullOrEmpty(t))return -1;int i=t.LastIndexOf(' '),k;return i>0&&int.TryParse(t.Substring(i+1),out k)&&k>0&&k<10?k-1:-1;}
  public static void Tick(){
   bool full=Scoreboard.IsVisible;var h0=SingletonBehaviour<HudManager>.HasInstance?SingletonBehaviour<HudManager>.Instance:null;Show(h0,!full);for(int k=1;k<9;k++){var s=Ctx.S[k];if(s!=null&&!s.Bot&&s.Hud)Show(s.Hud,!full&&!Views.Solo);}
   if(Time.unscaledTime<next)return;next=Time.unscaledTime+.1f;if(full)Board();
   try{if(h0)Prompts(h0,0);var b0=h0?h0.GetComponentInChildren<HoleProgressBarUi>(true):null;for(int k=1;k<9;k++){var s=Ctx.S[k];if(s==null||s.Bot||!s.Hud)continue;Prompts(s.Hud,k);
#if TESTE
    if(CourseManager.MatchState==MatchState.Ongoing)Dump(b0,s.Hud.GetComponentInChildren<HoleProgressBarUi>(true));
#endif
    Copy(b0,s.Hud.GetComponentInChildren<HoleProgressBarUi>(true));}}catch(Exception e){Ctx.Once("painel: "+e);}}
 }
}
