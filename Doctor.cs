using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Text;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Globalization;
partial class Doctor {
 [STAThread] static void Main(string[] args){
  CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
  var app=new Application();
#if QA
  if(args.Length==1&&args[0]=="--integration"){var test=new Doctor();test.Integration(app);return;}
  if(args.Length==1&&args[0]=="--qa"){try{new Doctor().QA();}catch(Exception e){File.WriteAllText("qa-error.txt",e.ToString());Environment.ExitCode=1;}return;}
#endif
  var w=new Doctor();w.Loaded+=(s,e)=>w.Start();app.Run(w);
 }
 Sensors sensors=new Sensors();
 List<Sample> samples=new List<Sample>(),clip=new List<Sample>();
 List<string> events=new List<string>();
 string host="mc.hypixel.net",custom="",response="서버 목록 핑을 눌러 응답을 확인하세요.",folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"이게내컴퓨터다","기록");
 int port=25565,step,gen;
 bool online,working,pinging,registered,scanning,testing,closed;
 string top="첫 표본 준비 중",game="",previousLink="";
 DateTime stopClip,lastAuto=DateTime.MinValue,scanEnd;
 double previous,procTime;
 Stopwatch clock=Stopwatch.StartNew();
 DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 IntPtr hwnd;
 void Hotkey(){
  hwnd=new WindowInteropHelper(this).Handle;
  registered=RegisterHotKey(hwnd,101,0x4003,0x77);
  HwndSource.FromHwnd(hwnd).AddHook((IntPtr h,int msg,IntPtr w,IntPtr l,ref bool done)=>{if(msg==786&&w.ToInt32()==101){Mark("단축키 표시");done=true;}return IntPtr.Zero;});
 }
 void Start(){
  try{Directory.CreateDirectory(folder);}catch{notice.Text="기록 폴더를 만들 수 없습니다. 저장 권한을 확인하세요.";}
  Profile();timer.Tick+=(s,e)=>Tick();timer.Start();Tick();
 }
 bool profiling,pendingResult;
 async void Profile(){
  if(profiling)return;profiling=true;
  try{await Task.Run(()=>sensors.Profile());}catch{sensors.system="시스템 정보 조회 중 일부 오류";}finally{profiling=false;}
 }
 void Finish(){closed=true;timer.Stop();sensors.Dispose();if(registered)UnregisterHotKey(hwnd,101);if(clip.Count>0)Flush();WaitForWrites();}
 void Log(string s){events.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"    "+s);if(events.Count>60)events.RemoveAt(60);}
 void Mark(string s){
  if(samples.Count==0){notice.Text="첫 표본을 기다려 주세요.";return;}
  var a=samples.Last();a.reason+=s+" ";Log(s);
  if(clip.Count==0){clip.AddRange(samples.Where(x=>x.at>=DateTime.Now.AddSeconds(-30)));stopClip=DateTime.Now.AddSeconds(30);}
  else if(s.Contains("표시"))stopClip=DateTime.Now.AddSeconds(30);
  if(clip.Count>601){Flush();clip.AddRange(samples.Where(x=>x.at>=DateTime.Now.AddSeconds(-30)));}
  notice.Text=s+"  ·  "+stopClip.ToString("HH:mm:ss")+"까지 기록 중";
 }
 string FileName(string kind){return System.IO.Path.Combine(folder,kind+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff"));}
 readonly List<Task> pendingWrites=new List<Task>();
 void WaitForWrites(){Task.WaitAll(pendingWrites.ToArray());}
 void StorePair(string path,string report,List<Sample> source,string kind){
  var rows=source.Select(a=>a.Row()).ToArray();
  pendingWrites.RemoveAll(t=>t.IsCompleted);
  var task=Task.Run(()=>{
   try{
    File.WriteAllText(path+".txt",report,Encoding.UTF8);
    File.WriteAllLines(path+".csv",new[]{Sample.Header}.Concat(rows),Encoding.UTF8);
    return "";
   }catch(Exception e){return e.GetType().Name;}
  });
  pendingWrites.Add(task);NotifyStored(task,kind);
 }
 async void NotifyStored(Task<string> task,string kind){
  string error=await task.ConfigureAwait(false);
  if(!Dispatcher.HasShutdownStarted)PostWrite(error,kind);
 }
 void PostWrite(string error,string kind){Dispatcher.BeginInvoke(new Action(()=>Written(error,kind)));}
 void Written(string error,string kind){
  if(closed)return;
  if(error!=""){notice.Text=kind+" 저장 실패  ·  폴더 권한과 저장 공간을 확인하세요. "+error;Log(notice.Text);}
  else{Log(kind+" 저장");if(!scanning&&clip.Count==0)notice.Text=kind+" 저장 완료  ·  기록 및 보고서에서 확인하세요.";}
  if(page==7&&WindowState!=WindowState.Minimized){LoadFiles();if(basic)LoadHistory();}
 }
 void Flush(){
  try{var path=FileName("멈춤");
   StorePair(path,string.Join(Environment.NewLine,new[]{"이게내컴퓨터다  ·  멈춤 전후 기록",clip.First().at+" ~ "+clip.Last().at,string.Join("\n",clip.Where(x=>x.reason!="").Select(x=>x.at.ToString("HH:mm:ss")+"  "+x.reason)), "공유기",Diagnosis.Stats(clip.Select(x=>x.gw)),"Cloudflare",Diagnosis.Stats(clip.Select(x=>x.web)),"Google",Diagnosis.Stats(clip.Select(x=>x.alt)),host+" TCP",Diagnosis.Stats(clip.Select(x=>x.mc)),string.Join("\n",Diagnosis.Findings(clip,sensors.space))}),clip,"멈춤 기록");clip.Clear();}
  catch{notice.Text="기록 저장 실패  ·  폴더 권한과 디스크 공간을 확인하세요.";clip.Clear();}
 }
 void Reset(){
  if(scanning){notice.Text="검사가 끝난 후 다시 시도하세요.";return;}
  if(clip.Count>0)Flush();
  if(samples.Count>0&&!Save())return;samples.Clear();netVersion++;if(page==0){foreach(var g in graphs)g.InvalidateVisual();}lastAuto=DateTime.MinValue;gen++;previousLink="";notice.Text="새 측정 시작  ·  이전 구간은 파일로 저장했습니다.";
 }
 string Summary(){
  var a=samples.LastOrDefault(x=>x.web!=-1);
  if(!online)return "통신 측정 꺼짐  ·  상단 통신 시작으로 구간별 핑 비교";
  if(a==null)return "통신 측정 준비 중…";
  return "공유기  "+Diagnosis.Ms(a.gw)+"      Cloudflare  "+Diagnosis.Ms(a.web)+"      Google  "+Diagnosis.Ms(a.alt)+"      서버 TCP  "+Diagnosis.Ms(samples.Select(x=>x.mc).LastOrDefaultWithMissing());
 }
 string Stats(int i){
  return Diagnosis.Stats(samples.Select(x=>i==0?x.gw:i==1?x.web:i==2?x.alt:x.mc));
 }
 bool Save(){
  if(samples.Count==0){notice.Text="표본 준비 중";return false;}
  try{
   var a=samples.Last();string path=FileName("종합");
   var report=new[]{"이게내컴퓨터다   "+samples.First().at+" ~ "+a.at,a.link,sensors.wdetail,host+":"+port,response,"공유기\n"+Stats(0),"Cloudflare\n"+Stats(1),"Google\n"+Stats(2),"TCP\n"+Stats(3),string.Format("RAM 사용 가능 총량 {0:F1} GB, 측정 종료 시 여유 {1:F1} GB",a.total,a.free),"관찰 및 조치\n"+string.Join("\n",Diagnosis.Findings(samples,sensors.space)),sensors.hardware,sensors.system,"프로세스\n"+top,"CSV  -1 미측정 / 통신 -2 무응답 / -3 실패. CPU 등은 %, 지연은 ms. FPS는 미측정."};
   StorePair(path,string.Join("\n\n",report).Replace("\n","\r\n"),samples,"종합 보고서");return true;
  }catch{notice.Text="보고서 저장 실패  ·  폴더 권한과 저장 공간을 확인하세요.";return false;}
 }
 void Switch(bool state){
  online=state;gen++;netVersion++;toggle.Content=state?"통신 중지":"통신 시작";
  if(!state){scanning=false;scanStart=DateTime.MinValue;notice.Text="새 통신 검사를 중지했습니다. 기존 결과는 기록에 남습니다.";}
  else notice.Text="공유기 · 1.1.1.1 · 8.8.8.8 · "+host+" 측정 중";
 }
 void Scan(){
  if(scanning){notice.Text="종합 검사 진행 중  ·  "+scanEnd.ToString("HH:mm:ss")+" 종료 예정";return;}
  Reset();if(samples.Count!=0)return;
  if(!online)Switch(true);Profile();scanning=true;scanStart=DateTime.Now;scanEnd=scanStart.AddSeconds(60);notice.Text="60초 종합 검사 시작  ·  검사 후에도 통신 측정을 계속합니다.";ShowPage(0);
 }
 bool ApplyHost(){
  var parts=input.Text.Trim().Split(':');int n=25565;
  if(parts.Length>2||Uri.CheckHostName(parts[0])==UriHostNameType.Unknown||parts.Length==2&&(!int.TryParse(parts[1],out n)||n<1||n>65535)){
   notice.Text="서버 주소 또는 포트를 확인하세요.";return false;
  }
  if(parts[0]!=host||port!=n){
   Reset();if(samples.Count!=0)return false;
   host=parts[0];port=n;response="새 서버 적용됨";notice.Text="측정 대상  ·  "+host+":"+port;
  }return true;
 }
 async void TestServer(){
  if(testing||!ApplyHost())return;testing=true;string name=host;int p=port;
  response="Java 상태 요청 중…";RefreshUI();
  string r=await Task.Run(()=>Diagnosis.Status(name,p));if(name==host&&port==p)response=r;testing=false;RefreshUI();
 }
 bool counting,wireless;
 async void Radio(){wireless=true;try{await Task.Run(()=>sensors.Wireless());}finally{wireless=false;}}
 async void Extras(){
  if(!wireless&&step%10==0)Radio();
  if(counting||step%3!=0)return;counting=true;
  try{await Task.Run(()=>sensors.Counters());}catch{sensors.gpu=sensors.disk=sensors.pages=sensors.delay=-1;}finally{counting=false;}
 }
 async void Tick(){
  if(working)return;working=true;
  try{
   double time=clock.Elapsed.TotalSeconds;bool processes=step%3==0;string target=custom;
   Extras();
   var a=await Task.Run(()=>{var s=sensors.Read(previous==0?0:time-previous);if(processes)sensors.Processes(s,time-procTime,target);return s;});
   if(closed)return;
   previous=time;if(processes){top=a.top;game=a.game;procTime=time;}else{a.game=game;if(samples.Count>0)a.java=samples.Last().java;}
   if(previousLink!=""&&previousLink!=a.link&&samples.Count>0&&!scanning&&clip.Count==0){Reset();Log("어댑터 변경");}
   previousLink=a.link;
   samples.Add(a);while(samples.Count>601||a.at-samples[0].at>TimeSpan.FromMinutes(10))samples.RemoveAt(0);if(clip.Count>0&&DateTime.Now<=stopClip)clip.Add(a);
   if(online&&!pinging)Measure(a,step%5==0||samples.Count==1);
   step++;
   string cause=sensors.hung?"게임 창 응답 없음":a.gap>=3?"수집 지연":a.ram>=95&&!samples.Take(samples.Count-1).Skip(Math.Max(0,samples.Count-31)).Any(x=>x.ram>=95)?"RAM 95% 이상":a.disk>=98&&a.pages>=100?"디스크 및 페이징 부하":"";
   if(cause!=""&&samples.Count>=4)Auto(cause);
   if(clip.Count>0&&DateTime.Now>=stopClip)Flush();
   if(scanning&&DateTime.Now>=scanEnd){scanning=false;CompleteScan();Save();if(WindowState==WindowState.Minimized)pendingResult=true;else ShowPage(6);return;}
   RefreshUI();
  }catch(Exception ex){notice.Text="측정 일부 실패  ·  장치 권한을 확인하고 다시 검사하세요.  ·  "+ex.GetType().Name;}finally{working=false;}
 }
 void Auto(string s){if((DateTime.Now-lastAuto).TotalSeconds>=65){lastAuto=DateTime.Now;Mark(s);}}
 async void Measure(Sample a,bool tcp){
  pinging=true;int version=gen;string address=sensors.gateway;
  try{
   var v=await Task.WhenAll(Sensors.PingMs(address),Sensors.PingMs("1.1.1.1"),Sensors.PingMs("8.8.8.8"),tcp?Sensors.Tcp(host,port):Task.FromResult(-1));
   if(version!=gen||closed)return;
   a.gw=v[0];a.web=v[1];a.alt=v[2];a.mc=v[3];netVersion++;
   var recent=samples.TakeWhile(x=>x!=a).Concat(new[]{a}).Skip(Math.Max(0,samples.Count-40)).ToList();
   if(Diagnosis.Spike(recent.Select(x=>x.gw),25)||Diagnosis.Spike(recent.Select(x=>x.web),65)||Diagnosis.Spike(recent.Select(x=>x.alt),65)||tcp&&Diagnosis.Spike(recent.Select(x=>x.mc),100))Auto("응답 시간 급등");
   if(WindowState!=WindowState.Minimized&&samples.Count>0){if(basic){if(page==1)Plot();}else if(page==0){Set("network",Summary());Plot();}else if(page==1)NetStats();}
  }finally{pinging=false;}
 }
 string Link(Sample a){return (a.link==""?"어댑터 미감지":a.link)+"  "+a.wifi+(a.down<0?"":string.Format("    ↓ {0:F2}   ↑ {1:F2} Mbps",a.down,a.up));}
}
static class LastSample{
 public static int LastOrDefaultWithMissing(this IEnumerable<int> a){return a.Where(x=>x!=-1).DefaultIfEmpty(-1).Last();}
}