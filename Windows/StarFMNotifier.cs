using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Threading;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

static class Program {
 internal static readonly Icon Logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 [STAThread] static void Main(string[] args) {
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
  if (Array.IndexOf(args,"--player-layout-check")>=0){
   var root=AppDomain.CurrentDomain.BaseDirectory;var form=new RadioPlayerWindow(Path.Combine(root,"Data","LayoutCheck"));
   form.Shown+=async(o,e)=>{try{await form.Evaluate("1");form.Metadata("Warm Heart","Musiq","Silta Sirds","Musiq");await Task.Delay(400);
    var raw=await form.Evaluate("['song','artist','song-english','artist-english'].map(id=>document.getElementById(id).textContent)");var rows=new JavaScriptSerializer().Deserialize<string[]>(raw);
    if(rows.Length!=4||rows[0]!="Silta Sirds"||rows[1]!="Musiq"||rows[2]!="Warm Heart"||rows[3]!="Musiq")throw new Exception("Wrong bilingual player rows: "+raw);
    var layout=await form.Evaluate("({height:innerHeight,content:document.documentElement.scrollHeight})");await form.CapturePage(Path.Combine(root,"player-preview.png"));
    File.WriteAllText(Path.Combine(root,"player-layout-check.json"),new JavaScriptSerializer().Serialize(new {result="PASS",rows=rows,layout=layout}));
   }catch(Exception ex){File.WriteAllText(Path.Combine(root,"player-layout-check.json"),new JavaScriptSerializer().Serialize(new {result="FAIL",error=ex.ToString()}));}finally{form.Shutdown();}};Application.Run(form);return;
  }
  if (Array.IndexOf(args,"--player-check")>=0){
   var root=AppDomain.CurrentDomain.BaseDirectory;Directory.CreateDirectory(Path.Combine(root,"Data"));var form=new RadioPlayerWindow(Path.Combine(root,"Data"));
   form.Shown+=async(o,e)=>{try{
    await Task.Delay(500);await form.Evaluate("document.getElementById('audio').muted=true;radioCommand('play');");
    var first=await WaitForPlaying(form,1);await form.Evaluate("radioCommand('pause')");await Task.Delay(2000);
    var paused=await form.Evaluate("JSON.stringify(liveRadioPlayer.snapshot())");await form.Evaluate("radioCommand('play')");var resumed=await WaitForPlaying(form,2);
    await form.Evaluate("radioCommand('pause')");await Task.Delay(1000);await form.Evaluate("document.getElementById('audio').play().catch(()=>{});");var device=await WaitForPlaying(form,3);
    await form.Evaluate("radioCommand('stop')");File.WriteAllText(Path.Combine(root,"player-check.json"),new JavaScriptSerializer().Serialize(new {result="PASS: muted real live playback, pause, fresh reconnect, direct media-element resume",first=first,paused=paused,resumed=resumed,device=device,physicalHeadphonesTested=false}));
   }catch(Exception ex){File.WriteAllText(Path.Combine(root,"player-check.json"),new JavaScriptSerializer().Serialize(new {result="FAIL",error=ex.ToString(),snapshot=form.Snapshot}));}finally{form.Shutdown();}};
   Application.Run(form);return;
  }
  if (Array.IndexOf(args,"--history-check")>=0){
   var root=AppDomain.CurrentDomain.BaseDirectory;var data=Path.Combine(root,"Data");Directory.CreateDirectory(data);var history=new SongHistory(Path.Combine(data,"history.json"));history.ImportLog(Path.Combine(data,"notifier.log"));
   var known=new TranslationService(Path.Combine(data,"translations.json"));foreach(var item in history.Items){item.EnglishSong=known.KnownEnglish(item.Song);item.EnglishArtist=known.KnownEnglish(item.Artist);}
   var form=new HistoryWindow(history);form.Shown+=async(o,e)=>{var result=await new YouTubeLookup().Find(new PlayedTrack{Song="Lalala",Artist="Naughty Boy"});
    File.WriteAllText(Path.Combine(root,"history-check.txt"),(result==null?"FAIL: no video match":"PASS: verified video "+result.Url+" | "+result.Title)+"\r\nHistory entries: "+history.Items.Count+"\r\nNewest: "+(history.Items.Count>0?history.Items[0].Song:"none"));
    form.PerformLayout();form.Update();using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,form.ClientRectangle);bitmap.Save(Path.Combine(root,"history-preview.png"));}form.Close();};Application.Run(form);return;
  }
  if (Array.IndexOf(args,"--translation-test")>=0) {
   var host=new Form(){WindowState=FormWindowState.Minimized,ShowInTaskbar=false};
   host.Shown+=async(o,e)=>{host.Hide();var root=AppDomain.CurrentDomain.BaseDirectory;Directory.CreateDirectory(Path.Combine(root,"Data"));
    var service=new TranslationService(Path.Combine(root,"Data","translations.json"));
    var values=await Task.WhenAll(service.Both("Lalala"),service.Both("Naughty Boy"));
    if(values[0].Missing||values[1].Missing){File.WriteAllText(Path.Combine(root,"translation-check.txt"),"FAIL: translation not returned");host.Close();return;}
    var t=new SongToast(values[1].Latvian,values[0].Latvian,"StarFM Riga",values[0].English,values[1].English);
    var clock=new System.Diagnostics.Stopwatch();t.Shown+=(sender,ev)=>{clock.Start();using(var bmp=new Bitmap(t.Width,t.Height)){t.DrawToBitmap(bmp,t.ClientRectangle);bmp.Save(Path.Combine(root,"preview.png"));}};
    t.FormClosed+=(sender,ev)=>{clock.Stop();File.WriteAllText(Path.Combine(root,"translation-check.txt"),"PASS: live translations\r\nTooltip: "+Notifier.TooltipText(values[0].English,values[1].English)+"\r\n"+string.Join("\r\n",SongToast.Rows(values[1].Latvian,values[0].Latvian,values[0].English,values[1].English))+"\r\nDisplayed milliseconds: "+clock.ElapsedMilliseconds);host.Close();};t.Show();
   };Application.Run(host);return;
  }
  if (Array.IndexOf(args,"--render-preview")>=0) {using(var preview=new SongToast("Dzelzs Vilks","Mēs esam vilks","StarFM Riga","We are wolves","Iron Wolf")){preview.CreateControl();using(var bmp=new Bitmap(preview.Width,preview.Height)){preview.DrawToBitmap(bmp,preview.ClientRectangle);bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"));}}return;}
  if (Array.IndexOf(args,"--test-toast")>=0) { var t=new SongToast("Hozier", "Too Sweet", "StarFM Riga - preview"); t.FormClosed+=(s,e)=>Application.ExitThread(); t.Show(); Application.Run(); return; }
  if (Array.IndexOf(args,"--feed-check")>=0) {CheckFeed();return;}
  if (Array.IndexOf(args,"--self-test")>=0) { SelfTest(); return; }
  bool fresh; using(var mutex=new Mutex(true,"Local\\StarFMRigaSongNotifier",out fresh)) { if(!fresh){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data","show-latest"),"");return;} Application.Run(new Notifier()); }
 }
 static void CheckFeed(){
  var root=AppDomain.CurrentDomain.BaseDirectory;var report=Path.Combine(root,"feed-check.txt");
  var form=new Form(){Text="StarFM song feed check",Width=720,Height=480};var view=new WebView2(){Dock=DockStyle.Fill};form.Controls.Add(view);
  form.Shown+=async(o,e)=>{try{
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(root,"Data","FeedCheck"));await view.EnsureCoreWebView2Async(env);
   view.CoreWebView2.Navigate(Notifier.Feed);
   for(int i=0;i<40;i++){await Task.Delay(1000);var raw=await view.ExecuteScriptAsync("document.body ? document.body.innerText : ''");var body=new JavaScriptSerializer().Deserialize<string>(raw);string artist,song;
    if(Track(body,out artist,out song)!=null){File.WriteAllText(report,"PASS: "+song+" - "+artist);form.Close();return;}}
   throw new Exception("Timed out waiting for station metadata");
  }catch(Exception ex){File.WriteAllText(report,"FAIL: "+ex.Message);form.Close();}};Application.Run(form);
 }
 static async Task<Dictionary<string,object>> WaitForPlaying(RadioPlayerWindow form,int connections){
  var timeout=System.Diagnostics.Stopwatch.StartNew();var serializer=new JavaScriptSerializer();Dictionary<string,object> last=null;
  while(timeout.Elapsed.TotalSeconds<35){await Task.Delay(500);var raw=await form.Evaluate("liveRadioPlayer.snapshot()");last=serializer.Deserialize<Dictionary<string,object>>(raw);
   if((string)last["state"]=="playing"&&Convert.ToInt32(last["connections"])>=connections&&Convert.ToDouble(last["currentTime"])>1){if(last["liveLag"]!=null&&Convert.ToDouble(last["liveLag"])>16)throw new Exception("Playback is behind live edge");return last;}}
  throw new Exception("Timed out waiting for live audio: "+serializer.Serialize(last));
 }
 internal static string Track(string json,out string artist,out string song) {
  artist=null;song=null;
  try { // The redesigned station site returns newest-first songs; cached tracks use objects.
   var parsed=new JavaScriptSerializer().DeserializeObject(json);var list=parsed as object[];
   var data=(list==null?parsed:list.Length==0?null:list[0]) as Dictionary<string,object>;
   object a,b; if(data==null || !data.TryGetValue("artist",out a) || !data.TryGetValue("song",out b) || !(a is string) || !(b is string))return null;
   artist=((string)a).Trim();song=((string)b).Trim();
   if(artist.Length==0||song.Length==0||artist.Length>500||song.Length>500)return null;
   return artist+"\n"+song;
  } catch {return null;}
 }
 static void SelfTest() {string a,b;
 if(Track("[{\"id\":957360,\"artist\":\"Ozols\",\"song\":\"Nekad\",\"date\":\"2026-12-16 20:04:03\"},{\"artist\":\"Bluhm\",\"song\":\"Low Light\"}]",out a,out b)!="Ozols\nNekad")throw new Exception("Newest song from redesigned feed");
 foreach(var invalid in new[]{"[]","[null]","[{}, {\"artist\":\"Old\",\"song\":\"Track\"}]","null","[1]"})if(Track(invalid,out a,out b)!=null)throw new Exception("Invalid newest feed entry accepted"); if(Track("{\"artist\":\" Grēta \",\"song\":\"Saulesbrilles\"}",out a,out b)!="Grēta\nSaulesbrilles")throw new Exception("Unicode parsing");
 foreach(var s in new[]{"<html>challenge</html>","{}","{\"artist\":\"A\",\"song\":\"\"}","{\"artist\":null,\"song\":\"B\"}"})if(Track(s,out a,out b)!=null)throw new Exception("Invalid data accepted");
 if(TranslationService.Plausible("Lalala","BatchSupported property: you can tell here whether the plugin supports the batch translation or not."))throw new Exception("Contaminated translation accepted");
 if(!TranslationService.Vocalisation("La la la")||TranslationService.Vocalisation("Lai tev"))throw new Exception("Vocalisation detection");
 if(!TranslationService.Plausible("Dzelzs Vilks","Iron Wolf"))throw new Exception("Legitimate translation rejected");
 if(!TranslationService.Equivalent("Grēta","GRETA"))throw new Exception("Proper-name transliteration");
 if(SongToast.Rows("Hozier","Too Sweet","Too Sweet","Hozier").Length!=4)throw new Exception("Always four rows");
 var rows=SongToast.Rows("Dzelzs Vilks","Mēs esam vilks","We are wolves","Iron Wolf");
 if(rows.Length!=4||rows[0]!="Mēs esam vilks"||rows[1]!="Dzelzs Vilks"||rows[2]!="We are wolves"||rows[3]!="Iron Wolf")throw new Exception("Four-row order");
 rows=SongToast.Rows("Sudden Lights","Lietus iela","Rain Street","");if(rows.Length!=4||rows[3]!="Sudden Lights")throw new Exception("Mixed language");
 if(TranslationService.Parse("{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"Iron Wolf\"}}","Dzelzs Vilks")!="Iron Wolf")throw new Exception("Latvian translation");
 if(TranslationService.Parse("{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"Disturbed\"}}","Disturbed")!="")throw new Exception("English detection");
 var pair=TranslationService.Resolve("Lietus iela","Rain Street","");if(pair.Latvian!="Lietus iela"||pair.English!="Rain Street")throw new Exception("Latvian source");
 pair=TranslationService.Resolve("The Sound Of Silence","","Klusuma skaņa");if(pair.Latvian!="Klusuma skaņa"||pair.English!="The Sound Of Silence")throw new Exception("English source");
 pair=TranslationService.Resolve("Hozier","","");if(pair.Latvian!="Hozier"||pair.English!="Hozier")throw new Exception("Unchanged name");
 var temp=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data","history-test-"+Guid.NewGuid().ToString("N")+".json");
 var h=new SongHistory(temp);for(int i=0;i<55;i++)h.Record("Artist","Song "+i,DateTimeOffset.UtcNow.AddMinutes(i));
 if(h.Items.Count!=50||h.Items[0].Song!="Song 54"||h.Items[49].Song!="Song 5")throw new Exception("History cap/order");
 h.Record("Artist","Song 54",DateTimeOffset.UtcNow);if(h.Items.Count!=50)throw new Exception("History duplicate");
 h.Record("Artist","Song 5",DateTimeOffset.UtcNow);if(h.Items[0].Song!="Song 5"||h.Items[49].Song!="Song 6")throw new Exception("Repeated play");
 if(new SongHistory(temp).Items.Count!=50)throw new Exception("History persistence");File.Delete(temp);
 if(!YouTubeLookup.Match("Lalala","Naughty Boy","Naughty Boy - La la la ft. Sam Smith (Official Video)","Naughty Boy"))throw new Exception("Video matching");
 if(YouTubeLookup.Match("Lalala","Naughty Boy","Random unrelated video","Someone else"))throw new Exception("Unrelated video");
 if(YouTubeLookup.ValidUrl("https://example.com/watch?v=3O1_3zBUKM8"))throw new Exception("Unsafe video URL");
 File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.txt"),"PASS: redesigned song feed, translations, history cap/order, repeated plays, persistence, video matching and URL validation."); }
}
class BilingualText { public string Latvian; public string English; public bool Missing; }
class TranslationService {
 readonly string file; readonly string lvFile;
 readonly Dictionary<string,string> cache=new Dictionary<string,string>();
 readonly Dictionary<string,string> lvCache=new Dictionary<string,string>();
 readonly HttpClient client=new HttpClient(){Timeout=TimeSpan.FromSeconds(4)};
 public TranslationService(string path) {
  file=path;lvFile=Path.Combine(Path.GetDirectoryName(path),"translations-lv.json");ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
  try {var saved=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(file));if(saved!=null)foreach(var kv in saved)if(Plausible(kv.Key,kv.Value)&&!Vocalisation(kv.Key))cache[kv.Key]=kv.Value;}catch{}
  try {var saved=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(lvFile));if(saved!=null)foreach(var kv in saved)if(Plausible(kv.Key,kv.Value)&&!Vocalisation(kv.Key))lvCache[kv.Key]=kv.Value;}catch{}
 }
 internal static string Parse(string json,string original) {
  // The redesigned station site returns newest-first songs; cached tracks use objects.
   var parsed=new JavaScriptSerializer().DeserializeObject(json);var list=parsed as object[];
   var data=(list==null?parsed:list.Length==0?null:list[0]) as Dictionary<string,object>;
  object status,response,quota;
  if(data==null||!data.TryGetValue("responseStatus",out status)||Convert.ToInt32(status)!=200||(data.TryGetValue("quotaFinished",out quota)&&quota is bool&&(bool)quota)||!data.TryGetValue("responseData",out response))throw new FormatException("Translation unavailable");
  var body=response as Dictionary<string,object>;object translated;
  if(body==null||!body.TryGetValue("translatedText",out translated)||!(translated is string))throw new FormatException("Missing translation");
  var result=WebUtility.HtmlDecode((string)translated).Trim();if(result.Length==0)throw new FormatException("Empty translation");
  if(!Plausible(original,result))throw new FormatException("Implausible translation length");
  return Equivalent(result,original)?"":result;
 }
 internal static bool Vocalisation(string text){return System.Text.RegularExpressions.Regex.IsMatch(Simplify(text),"^(la){2,}$");}
 internal static bool Plausible(string original,string translated){
  if(translated==null)return false;if(translated.Length==0)return true;
  var words=System.Text.RegularExpressions.Regex.Matches(original,@"\S+").Count;
  var translatedWords=System.Text.RegularExpressions.Regex.Matches(translated,@"\S+").Count;
  return translated.Length<=Math.Max(40,original.Length*4)&&translatedWords<=Math.Max(8,words*4);
 }
 internal static bool Equivalent(string a,string b){return Simplify(a)==Simplify(b);}
 static string Simplify(string s){var b=new StringBuilder();foreach(var c in s.Normalize(NormalizationForm.FormD))if(char.IsLetterOrDigit(c))b.Append(char.ToLowerInvariant(c));return b.ToString();}
 public string KnownEnglish(string text){if(Vocalisation(text))return text;string saved;if(cache.TryGetValue(text,out saved)&&Plausible(text,saved))return string.IsNullOrEmpty(saved)?text:saved;return text;}
 public Task<string> English(string text){return Translate(text,true);}
 public async Task<BilingualText> Both(string text){
  var english=await English(text);
  if(!string.IsNullOrEmpty(english))return Resolve(text,english,null);
  var latvian=await Translate(text,false);
  return Resolve(text,english,latvian);
 }
 internal static BilingualText Resolve(string original,string english,string latvian){
  if(!string.IsNullOrEmpty(english))return new BilingualText{Latvian=original,English=english};
  if(latvian==null)return new BilingualText{Latvian="Latvian translation unavailable",English=original,Missing=true};
  return new BilingualText{Latvian=string.IsNullOrEmpty(latvian)?original:latvian,English=original,Missing=english==null};
 }
 async Task<string> Translate(string text,bool toEnglish) {
  var entries=toEnglish?cache:lvCache;var cacheFile=toEnglish?file:lvFile;
  if(Vocalisation(text))return "";
  string saved;if(entries.TryGetValue(text,out saved)&&Plausible(text,saved))return saved;
  if(toEnglish&&Equivalent(text,"Prāta Vētra"))return "Brainstorm";
  if(!toEnglish&&Equivalent(text,"Brainstorm"))return "Prāta Vētra";
  try {
   var url="https://api.mymemory.translated.net/get?langpair="+(toEnglish?"lv%7Cen":"en%7Clv")+"&q="+Uri.EscapeDataString(text);
   var json=await client.GetStringAsync(url);var value=Parse(json,text);entries[text]=value;
   try {File.WriteAllText(cacheFile,new JavaScriptSerializer().Serialize(entries));}catch{}
   return value;
  }catch(Exception ex){try{File.AppendAllText(Path.Combine(Path.GetDirectoryName(file),"translation-errors.log"),DateTime.Now.ToString("s")+" "+ex.ToString()+Environment.NewLine);}catch{}return null;}
 }
}
class SongToast:Form {
 readonly System.Windows.Forms.Timer expiry=new System.Windows.Forms.Timer();
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
 internal static string[] Rows(string artist,string song,string englishSong,string englishArtist) {
  return new[]{song,artist,string.IsNullOrEmpty(englishSong)?song:englishSong,string.IsNullOrEmpty(englishArtist)?artist:englishArtist};
 }
 public SongToast(string artist,string song,string heading,string englishSong=null,string englishArtist=null) {
  Icon=Program.Logo;var rows=Rows(artist,song,englishSong,englishArtist);
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;BackColor=Color.FromArgb(28,30,38);StartPosition=FormStartPosition.Manual;
  int width=460;int y=40;
  Controls.Add(new Label{Text=heading,ForeColor=Color.FromArgb(127,193,243),Font=new Font("Segoe UI",10),Location=new Point(18,12),Size=new Size(width-36,22)});
  for(int i=0;i<rows.Length;i++) {
   var font=new Font("Segoe UI",i==0?14:11,i==0?FontStyle.Bold:FontStyle.Regular);
   var measured=TextRenderer.MeasureText(rows[i],font,new Size(width-36,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
   int height=Math.Max(i==0?30:25,measured.Height+4);
   Controls.Add(new Label{Text=rows[i],UseMnemonic=false,ForeColor=i==0?Color.White:(i>=2?Color.FromArgb(167,212,245):Color.Gainsboro),Font=font,Location=new Point(18,y),Size=new Size(width-36,height)});
   y+=height+(i==1&&rows.Length==4?12:3);
  }
  ClientSize=new Size(width,y+14);var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Right-Width-16,area.Bottom-Height-16);
  Click+=(s,e)=>Close();foreach(Control c in Controls)c.Click+=(s,e)=>Close();
  expiry.Interval=5000;expiry.Tick+=(s,e)=>Close();Shown+=(s,e)=>expiry.Start();FormClosed+=(s,e)=>expiry.Dispose();
 }
}

class PlayedTrack {
 public string Song {get;set;} public string Artist {get;set;}
 public string EnglishSong {get;set;} public string EnglishArtist {get;set;}
 public string SeenUtc {get;set;} public string VideoUrl {get;set;} public string VideoTitle {get;set;}
 public string Key {get{return Artist+"\n"+Song;}}
}
class SongHistory {
 readonly string file;public List<PlayedTrack> Items=new List<PlayedTrack>();public event Action Changed;
 public SongHistory(string file){this.file=file;try{var list=new JavaScriptSerializer().Deserialize<List<PlayedTrack>>(File.ReadAllText(file));if(list!=null)foreach(var item in list){if(Items.Count>=50)break;string a,b;if(Program.Track(new JavaScriptSerializer().Serialize(new {artist=item.Artist,song=item.Song}),out a,out b)!=null)Items.Add(item);}}catch{}}
 public void Save(){try{File.WriteAllText(file+".tmp",new JavaScriptSerializer().Serialize(Items));File.Copy(file+".tmp",file,true);File.Delete(file+".tmp");}catch{}if(Changed!=null)Changed();}
 public void Record(string artist,string song,DateTimeOffset time){if(Items.Count>0&&Items[0].Key==artist+"\n"+song)return;Items.Insert(0,new PlayedTrack{Artist=artist,Song=song,SeenUtc=time.ToUniversalTime().ToString("o")});if(Items.Count>50)Items.RemoveRange(50,Items.Count-50);Save();}
 public void English(string artist,string song,string englishSong,string englishArtist){foreach(var item in Items)if(item.Key==artist+"\n"+song){item.EnglishSong=englishSong;item.EnglishArtist=englishArtist;}Save();}
 public void ImportLog(string log){if(Items.Count>0||!File.Exists(log))return;foreach(var line in File.ReadAllLines(log)){int mark=line.IndexOf(" Song: ",StringComparison.Ordinal);if(mark<0)continue;DateTimeOffset time;if(!DateTimeOffset.TryParse(line.Substring(0,mark),out time))continue;var text=line.Substring(mark+7);int split=text.IndexOf(" - ",StringComparison.Ordinal);if(split>0&&split+3<text.Length)Record(text.Substring(0,split),text.Substring(split+3),time);}}
}
class VideoMatch {public string Url {get;set;}public string Title {get;set;}}
class YouTubeLookup {
 readonly HttpClient client=new HttpClient(){Timeout=TimeSpan.FromSeconds(12)};
 public YouTubeLookup(){client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");}
 internal static string Normalize(string text){var b=new StringBuilder();foreach(char c in text.Normalize(NormalizationForm.FormD))if(char.IsLetterOrDigit(c))b.Append(char.ToLowerInvariant(c));return b.ToString();}
 internal static bool Match(string song,string artist,string title,string owner){
  var hay=Normalize(title+" "+owner);var songKey=Normalize(song);
  if(songKey.Length<2||!hay.Contains(songKey))return false;
  var first=System.Text.RegularExpressions.Regex.Split(artist,@"\[\+\]|\bfeat\.?\b|\bft\.?\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)[0];
  return Normalize(first).Length>1&&hay.Contains(Normalize(first));
 }
 static string Text(object value){var d=value as Dictionary<string,object>;if(d==null)return "";object simple;if(d.TryGetValue("simpleText",out simple)&&simple is string)return (string)simple;object runs;if(!d.TryGetValue("runs",out runs))return "";var b=new StringBuilder();var rows=runs as object[];if(rows!=null)foreach(var row in rows){var r=row as Dictionary<string,object>;object t;if(r!=null&&r.TryGetValue("text",out t))b.Append(t as string);}return b.ToString();}
 static void Candidates(object node,List<Dictionary<string,object>> results){var d=node as Dictionary<string,object>;if(d!=null){object video;if(d.TryGetValue("videoRenderer",out video)&&video is Dictionary<string,object>)results.Add((Dictionary<string,object>)video);foreach(var v in d.Values)Candidates(v,results);}var a=node as object[];if(a!=null)foreach(var v in a)Candidates(v,results);}
 internal static string InitialJson(string html){var m=System.Text.RegularExpressions.Regex.Match(html,@"(?:var\s+)?ytInitialData\s*=\s*\{");if(!m.Success)throw new FormatException("YouTube results unavailable");int start=html.IndexOf('{',m.Index),depth=0;bool quoted=false,escaped=false;for(int i=start;i<html.Length;i++){char c=html[i];if(quoted){if(escaped)escaped=false;else if(c=='\\')escaped=true;else if(c=='\"')quoted=false;}else if(c=='\"')quoted=true;else if(c=='{')depth++;else if(c=='}'&&--depth==0)return html.Substring(start,i-start+1);}throw new FormatException("Incomplete results");}
 internal static VideoMatch Parse(string html,string song,string artist){var json=InitialJson(html);var serializer=new JavaScriptSerializer(){MaxJsonLength=16000000,RecursionLimit=200};var found=new List<Dictionary<string,object>>();Candidates(serializer.DeserializeObject(json),found);foreach(var item in found){object id,t,o;item.TryGetValue("videoId",out id);item.TryGetValue("title",out t);item.TryGetValue("ownerText",out o);var videoId=id as string;string title=Text(t),owner=Text(o);if(videoId!=null&&System.Text.RegularExpressions.Regex.IsMatch(videoId,@"^[A-Za-z0-9_-]{11}$")&&Match(song,artist,title,owner))return new VideoMatch{Url="https://www.youtube.com/watch?v="+videoId,Title=title};}return null;}
 public static string SearchUrl(PlayedTrack track){return "https://www.youtube.com/results?search_query="+Uri.EscapeDataString(track.Artist+" "+track.Song);}
 public async Task<VideoMatch> Find(PlayedTrack track){try{var result=Parse(await client.GetStringAsync(SearchUrl(track)),track.Song,track.Artist);if(result==null)return null;var metadata=await client.GetStringAsync("https://www.youtube.com/oembed?format=json&url="+Uri.EscapeDataString(result.Url));var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(metadata);object title,author;data.TryGetValue("title",out title);data.TryGetValue("author_name",out author);if(!(title is string)||!Match(track.Song,track.Artist,(string)title,author as string??""))return null;result.Title=(string)title;return result;}catch{return null;}}
 public static bool ValidUrl(string value){Uri uri;return Uri.TryCreate(value,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.Host=="www.youtube.com"&&System.Text.RegularExpressions.Regex.IsMatch(uri.PathAndQuery,@"^/watch\?v=[A-Za-z0-9_-]{11}$");}
}
class HistoryWindow:Form {
 readonly SongHistory history;readonly DataGridView grid=new DataGridView();readonly Label caption=new Label();readonly ContextMenuStrip links=new ContextMenuStrip();readonly YouTubeLookup lookup=new YouTubeLookup();bool finding;
 public HistoryWindow(SongHistory history){this.history=history;Icon=Program.Logo;Text="StarFM Riga - recently played";Size=new Size(880,580);MinimumSize=new Size(640,350);StartPosition=FormStartPosition.CenterScreen;Font=new Font("Segoe UI",10);
  caption.Dock=DockStyle.Fill;caption.Height=46;caption.Padding=new Padding(10);Controls.Add(caption);
  grid.Dock=DockStyle.Fill;grid.ReadOnly=true;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;grid.RowHeadersVisible=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.MultiSelect=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  grid.Columns.Add("seen","Observed");grid.Columns[0].FillWeight=30;grid.Columns.Add("song","Song");grid.Columns.Add("artist","Artist");foreach(DataGridViewColumn col in grid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
  grid.CellMouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right&&e.RowIndex>=0){grid.ClearSelection();grid.Rows[e.RowIndex].Selected=true;grid.CurrentCell=grid.Rows[e.RowIndex].Cells[Math.Max(0,e.ColumnIndex)];}};
  grid.ContextMenuStrip=links;links.Opening+=async(s,e)=>{if(grid.SelectedRows.Count==0){e.Cancel=true;return;}var track=(PlayedTrack)grid.SelectedRows[0].Tag;links.Items.Clear();var open=new ToolStripMenuItem("Looking for a matching YouTube video..."){Enabled=false};links.Items.Add(open);links.Items.Add("Search YouTube for this song",null,(sender,ev)=>Open(YouTubeLookup.SearchUrl(track)));if(YouTubeLookup.ValidUrl(track.VideoUrl)){open.Text="Open YouTube: "+track.VideoTitle;open.Enabled=true;open.Click+=(sender,ev)=>Open(track.VideoUrl);return;}if(finding){open.Text="Lookup in progress - right-click again shortly";return;}finding=true;caption.Text="Looking up "+track.Song+" on YouTube...";try{var result=await lookup.Find(track);if(IsDisposed)return;if(result!=null){track.VideoUrl=result.Url;track.VideoTitle=result.Title;history.Save();open.Text="Open YouTube: "+result.Title;open.Enabled=true;open.Click+=(sender,ev)=>Open(result.Url);caption.Text="Matching video found. Right-click the song to open it.";}else{open.Text="No matching video found";caption.Text="No verified video match found. You can use Search YouTube.";}}finally{finding=false;}};
  var layout=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,46));layout.Controls.Add(grid,0,0);layout.Controls.Add(caption,0,1);Controls.Add(layout);layout.BringToFront();history.Changed+=RefreshTracks;FormClosed+=(s,e)=>{history.Changed-=RefreshTracks;links.Dispose();};RefreshTracks();
 }
 static void Open(string url){Uri uri;if(!Uri.TryCreate(url,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.Host!="www.youtube.com")return;try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}catch{}}
 public void RefreshTracks(){if(IsDisposed)return;var selected=grid.SelectedRows.Count>0?(PlayedTrack)grid.SelectedRows[0].Tag:null;grid.Rows.Clear();foreach(var track in history.Items){DateTimeOffset time;var date=DateTimeOffset.TryParse(track.SeenUtc,out time)?time.ToLocalTime().ToString("dd MMM HH:mm"):"";int row=grid.Rows.Add(date,track.EnglishSong??track.Song,track.EnglishArtist??track.Artist);grid.Rows[row].Tag=track;grid.Rows[row].Cells[1].ToolTipText=track.Song;grid.Rows[row].Cells[2].ToolTipText=track.Artist;if(track==selected)grid.Rows[row].Selected=true;}if(!finding)caption.Text=history.Items.Count+" / 50 tracks, newest first. Right-click a song for YouTube. Times are when this app observed the track.";}
}


class RadioPlayerWindow:Form {
 readonly WebView2 view=new WebView2();readonly string profile;readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly TaskCompletionSource<bool> available=new TaskCompletionSource<bool>();
 bool initializing,ready,quitting;string pending,song="StarFM Riga",artist="Live radio - Latvia",latvianSong="StarFM Riga",latvianArtist="Live radio - Latvia";
 public Dictionary<string,object> Snapshot=new Dictionary<string,object>();public bool WantsPlayback;public string PlaybackState="stopped";
 public event Action<string,bool> StateChanged;
 public RadioPlayerWindow(string data){profile=Path.Combine(data,"PlayerBrowser");Icon=Program.Logo;Text="StarFM Riga - live radio";Size=new Size(650,640);MinimumSize=new Size(570,590);StartPosition=FormStartPosition.CenterScreen;view.Dock=DockStyle.Fill;Controls.Add(view);Shown+=async(o,e)=>await Initialize();FormClosing+=(o,e)=>{if(!quitting){e.Cancel=true;Hide();}};}
 async Task Initialize(){if(initializing)return;initializing=true;try{
  var options=new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");var env=await CoreWebView2Environment.CreateAsync(null,profile,options);await view.EnsureCoreWebView2Async(env);
  view.CoreWebView2.Settings.AreDevToolsEnabled=false;view.CoreWebView2.Settings.IsStatusBarEnabled=false;
  view.CoreWebView2.SetVirtualHostNameToFolderMapping("starfm-player.local",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Player"),CoreWebView2HostResourceAccessKind.DenyCors);
  view.CoreWebView2.NewWindowRequested+=(o,e)=>e.Handled=true;
  view.CoreWebView2.WebMessageReceived+=async(o,e)=>{try{if(new Uri(e.Source).Host!="starfm-player.local")return;var data=json.Deserialize<Dictionary<string,object>>(e.WebMessageAsJson);object kind;if(!data.TryGetValue("type",out kind))return;
   if((string)kind=="ready"){ready=true;available.TrySetResult(true);await SendMetadata();if(pending!=null){var command=pending;pending=null;await Evaluate("radioCommand("+json.Serialize(command)+")");}}
   else if((string)kind=="state"||(string)kind=="snapshot"){Snapshot=data;object state,wanted;if(data.TryGetValue("state",out state))PlaybackState=state as string??"stopped";if(data.TryGetValue("desired",out wanted)&&wanted is bool)WantsPlayback=(bool)wanted;if((string)kind=="state"&&StateChanged!=null)StateChanged(PlaybackState,WantsPlayback);}
  }catch{}};
  view.CoreWebView2.Navigate("https://starfm-player.local/player.html");
 }catch(Exception ex){available.TrySetException(ex);PlaybackState="error";if(StateChanged!=null)StateChanged("error",false);MessageBox.Show(this,"The radio player could not start. "+ex.Message,"StarFM Riga",MessageBoxButtons.OK,MessageBoxIcon.Information);}}
 public async void Command(string command){if(quitting)return;if(!ready){pending=command;Show();await Initialize();return;}try{await Evaluate("radioCommand("+json.Serialize(command)+")");}catch{}}
 public async Task<string> Evaluate(string script){await available.Task;return await view.ExecuteScriptAsync(script);}
 public async void Metadata(string title,string performer,string translatedTitle=null,string translatedPerformer=null){song=title;artist=performer;latvianSong=translatedTitle??title;latvianArtist=translatedPerformer??performer;if(ready)try{await SendMetadata();}catch{}}
 Task<string> SendMetadata(){return view.ExecuteScriptAsync("radioMetadata("+json.Serialize(song)+","+json.Serialize(artist)+","+json.Serialize(latvianSong)+","+json.Serialize(latvianArtist)+")");}
 public async Task CapturePage(string path){await available.Task;using(var output=File.Create(path)){await view.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,output);}}
 public void Shutdown(){quitting=true;Close();view.Dispose();}
 protected override void WndProc(ref Message message){if(message.Msg==0x0319&&ready){int action=(int)((message.LParam.ToInt64()>>16)&0xfff);string command=action==14?"toggle":action==46?"play":action==47?"pause":action==13?"stop":null;if(command!=null){Command(command);message.Result=new IntPtr(1);return;}}base.WndProc(ref message);}
}

class Notifier:Form {
 internal const string Feed="https://tv3.lv/api/1/radio/starfm/songs/";
 readonly WebView2 browser=new WebView2();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 readonly JavaScriptSerializer serializer=new JavaScriptSerializer();
 readonly string data=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data");
 string[] radioRows;readonly SongHistory history;HistoryWindow historyWindow;RadioPlayerWindow playerWindow;ToolStripMenuItem radioToggle,radioState;
 readonly TranslationService translations; int showVersion; bool reading;
 ToolStripMenuItem current,status,pause;string last;bool busy,paused,ready,quitting;bool firstConnection=true;DateTime next=DateTime.MinValue;SongToast toast;
 public Notifier() {
  Icon=Program.Logo;
  Text="StarFM Riga song notifier";Size=new Size(720,520);ShowInTaskbar=false;WindowState=FormWindowState.Minimized;
  browser.Dock=DockStyle.Fill;Controls.Add(browser);Directory.CreateDirectory(data);translations=new TranslationService(Path.Combine(data,"translations.json"));history=new SongHistory(Path.Combine(data,"history.json"));history.ImportLog(Path.Combine(data,"notifier.log"));foreach(var item in history.Items){item.EnglishSong=translations.KnownEnglish(item.Song);item.EnglishArtist=translations.KnownEnglish(item.Artist);}history.Save();
  try{last=File.ReadAllText(Path.Combine(data,"last-track.txt"));}catch{}
  var menu=new ContextMenuStrip();
  current=new ToolStripMenuItem("Waiting for song data..."){Enabled=false};status=new ToolStripMenuItem("Connecting to StarFM..."){Enabled=false};
  menu.Items.Add(current);menu.Items.Add(status);menu.Items.Add(new ToolStripSeparator());
  radioState=new ToolStripMenuItem("Radio stopped"){Enabled=false};menu.Items.Add(radioState);
  radioToggle=new ToolStripMenuItem("Play live",null,(o,e)=>RadioCommand(playerWindow!=null&&playerWindow.WantsPlayback?"pause":"play"));menu.Items.Add(radioToggle);
  menu.Items.Add("Reconnect live",null,(o,e)=>RadioCommand("live"));
  menu.Items.Add("Radio player",null,(o,e)=>{EnsureRadio();playerWindow.Show();playerWindow.Activate();});menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Show latest song",null,(s,e)=>{if(last!=null){var p=last.Split(new[]{'\n'},2);if(p.Length==2)ShowSong(p[0],p[1]);}});
  menu.Items.Add("Recently played (last 50)",null,(s,e)=>{if(historyWindow==null||historyWindow.IsDisposed)historyWindow=new HistoryWindow(history);historyWindow.Show();historyWindow.WindowState=FormWindowState.Normal;historyWindow.Activate();});
  pause=new ToolStripMenuItem("Pause notifications");pause.Click+=(s,e)=>{paused=!paused;pause.Checked=paused;showVersion++;if(paused&&toast!=null&&!toast.IsDisposed)toast.Close();status.Text=paused?"Song alerts paused":"Checking every 20 seconds";};menu.Items.Add(pause);
  menu.Items.Add("Open feed window / connection check",null,(s,e)=>{ShowInTaskbar=true;WindowState=FormWindowState.Normal;Show();Activate();});
  menu.Items.Add("Quit",null,(s,e)=>{quitting=true;Close();});
  tray.Icon=Program.Logo;tray.Text="StarFM Riga - song notifier";tray.ContextMenuStrip=menu;tray.Visible=true;tray.DoubleClick+=(s,e)=>{if(last!=null){var p=last.Split(new[]{'\n'},2);if(p.Length==2)ShowSong(p[0],p[1]);}};
  FormClosing+=(s,e)=>{if(!quitting){e.Cancel=true;Hide();ShowInTaskbar=false;}};
  FormClosed+=(s,e)=>{if(playerWindow!=null&&!playerWindow.IsDisposed)playerWindow.Shutdown();if(historyWindow!=null&&!historyWindow.IsDisposed)historyWindow.Close();timer.Dispose();tray.Visible=false;tray.Dispose();browser.Dispose();if(toast!=null)toast.Close();};
  Shown+=async(s,e)=>{
   try {var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(data,"Browser"));await browser.EnsureCoreWebView2Async(env);
    browser.CoreWebView2.Settings.AreDevToolsEnabled=false;browser.CoreWebView2.Settings.IsStatusBarEnabled=false;
    browser.CoreWebView2.NavigationCompleted+=async(o,ev)=>{busy=false;await ReadSong();};ready=true;ShowInTaskbar=true;WindowState=FormWindowState.Normal;Show();Poll();
   }catch(Exception ex){status.Text="Connection failed - see Data/notifier.log";Log(ex.Message);Hide();}
  };
  timer.Interval=1000;timer.Tick+=async(s,e)=>{var signal=Path.Combine(data,"show-latest");if(File.Exists(signal)){File.Delete(signal);if(last!=null){var parts=last.Split(new[]{'\n'},2);if(parts.Length==2)ShowSong(parts[0],parts[1]);}} if(!ready)return; if(!busy)await ReadSong();if(DateTime.UtcNow>=next)Poll();};timer.Start();
 }
 bool RadioIsPlaying {get{return playerWindow!=null&&!playerWindow.IsDisposed&&playerWindow.WantsPlayback&&playerWindow.PlaybackState=="playing";}}
 void EnsureRadio(){if(playerWindow!=null&&!playerWindow.IsDisposed)return;playerWindow=new RadioPlayerWindow(data);playerWindow.StateChanged+=(state,wanted)=>{radioToggle.Text=wanted?"Pause radio":state=="paused"?"Resume live":"Play live";radioState.Text="Radio: "+state;if(state!="playing"){showVersion++;if(toast!=null&&!toast.IsDisposed)toast.Close();}Log("Playback: "+state);};if(radioRows!=null)playerWindow.Metadata(radioRows[2],radioRows[3],radioRows[0],radioRows[1]);else if(last!=null){var item=last.Split(new[]{'\n'},2);if(item.Length==2){playerWindow.Metadata(translations.KnownEnglish(item[1]),translations.KnownEnglish(item[0]));var refresh=RefreshTooltip(item[0],item[1]);}}}
 void RadioCommand(string command){EnsureRadio();playerWindow.Command(command);}
 void Log(string s){try{var p=Path.Combine(data,"notifier.log");if(File.Exists(p)&&new FileInfo(p).Length>131072)File.WriteAllText(p,"");File.AppendAllText(p,DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
 void Poll(){if(!ready||busy)return;busy=true;next=DateTime.UtcNow.AddSeconds(20);try{browser.CoreWebView2.Navigate(Feed);}catch(Exception ex){busy=false;next=DateTime.UtcNow.AddSeconds(60);Log(ex.Message);}}
 async System.Threading.Tasks.Task ReadSong(){
  if(!ready||reading)return;reading=true;
  try {var raw=await browser.ExecuteScriptAsync("document.body ? document.body.innerText : ''");var body=serializer.Deserialize<string>(raw);string artist,song;var key=Program.Track(body,out artist,out song);
   if(key==null){status.Text="Waiting for feed / browser verification";return;}
   bool initial=firstConnection; if(firstConnection){firstConnection=false;Hide();ShowInTaskbar=false;} status.Text=paused?"Song alerts paused":"Checking every 20 seconds";current.Text=artist+" - "+song;
   history.Record(artist,song,DateTimeOffset.UtcNow);
   if(last!=key){last=key;try{File.WriteAllText(Path.Combine(data,"last-track.txt"),key);}catch(Exception ex){Log(ex.Message);}tray.Text="Updating song...";ShowSong(artist,song,true);Log("Song: "+artist+" - "+song);} else if(initial){await RefreshTooltip(artist,song);}
  }catch(Exception ex){Log(ex.Message);status.Text="Feed unavailable - retrying";} finally {reading=false;}
 }
 internal static string TooltipText(string song,string artist){
  song=System.Text.RegularExpressions.Regex.Replace(song,@"\s+"," ").Trim();
  artist=System.Text.RegularExpressions.Regex.Replace(artist,@"\s+"," ").Trim();
  if(song.Length+artist.Length+3<=63)return song+" - "+artist;
  int songLimit=Math.Min(song.Length,40);int artistLimit=Math.Min(artist.Length,60-songLimit);
  songLimit=Math.Min(song.Length,60-artistLimit);
  return ShortText(song,songLimit)+" - "+ShortText(artist,artistLimit);
 }
 static string ShortText(string text,int limit){if(text.Length<=limit)return text;int count=limit-1;if(count>0&&char.IsHighSurrogate(text[count-1]))count--;return text.Substring(0,count)+"…";}
 void SetRadioMetadata(BilingualText title,BilingualText performer){radioRows=new[]{title.Latvian,performer.Latvian,title.English,performer.English};if(playerWindow!=null&&!playerWindow.IsDisposed)playerWindow.Metadata(title.English,performer.English,title.Latvian,performer.Latvian);}
 void SetEnglishTooltip(string song,string artist){tray.Text=TooltipText(song,artist);Log("Tooltip: "+tray.Text);}
 async Task RefreshTooltip(string artist,string song){
  var results=await Task.WhenAll(translations.Both(song),translations.Both(artist));
  if(!quitting&&last==artist+"\n"+song){SetEnglishTooltip(results[0].English,results[1].English);SetRadioMetadata(results[0],results[1]);history.English(artist,song,results[0].English,results[1].English);}
 }
 async void ShowSong(string artist,string song,bool automatic=false){
  bool eligible=!automatic||RadioIsPlaying;int version=++showVersion;
  var results=await Task.WhenAll(translations.Both(song),translations.Both(artist));
  if(quitting)return;
  if(last==artist+"\n"+song){SetEnglishTooltip(results[0].English,results[1].English);SetRadioMetadata(results[0],results[1]);}history.English(artist,song,results[0].English,results[1].English);
  if(version!=showVersion||paused||!eligible||(automatic&&!RadioIsPlaying))return;
  if(toast!=null&&!toast.IsDisposed)toast.Close();
  toast=new SongToast(results[1].Latvian,results[0].Latvian,"StarFM Riga",results[0].English,results[1].English);toast.Show();
  Log("Displayed: "+string.Join(" | ",SongToast.Rows(results[1].Latvian,results[0].Latvian,results[0].English,results[1].English)));
  if(results[0].Missing||results[1].Missing)Log("Translation unavailable; showing available metadata. Will retry on the next display.");
 }
}







