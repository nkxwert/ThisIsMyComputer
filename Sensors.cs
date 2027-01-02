using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

class Sample {
 public DateTime at=DateTime.Now;
 public double cpu=-1,ram=-1,disk=-1,gpu=-1,free,total,down=-1,up=-1,delay=-1,pages=-1,gap,java;
 public int counterId;
 public int gw=-1,web=-1,alt=-1,mc=-1;
 public string game="",link="",top="",wifi="",reason="";
 public static string Safe(string s){return "'"+s.Replace(","," ").Replace("\r"," ").Replace("\n"," ").Replace("\""," ");}
 public string Row(){return string.Join(",",at.ToString("yyyy-MM-dd HH:mm:ss.fff"),cpu,ram,disk,gpu,delay,pages,gw,web,alt,mc,down,up,gap,java,Safe(game),Safe(link),wifi.Replace(',','.'),Safe(reason));}
 public const string Header="localTime,cpuPct,ramPct,diskPct,gpuEngineMaxPct,diskMs,pageReadsSec,gatewayMs,cloudflareMs,googleMs,serverTcpMs,rxMbps,txMbps,intervalSec,javaMB,game,adapter,wifi,event";
}
class Sensors : IDisposable {
 [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,int id);
 [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr handle,out long creation,out long exit,out long kernel,out long user);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 static bool ProcessTime(int id,out double elapsed,out long born){
  elapsed=0;born=0;
  IntPtr proc=OpenProcess(0x1000,false,id);
  if(proc==IntPtr.Zero)return false;
  try{
   long exit,kernel,user;
   if(!GetProcessTimes(proc,out born,out exit,out kernel,out user))return false;
   elapsed=(kernel+user)/10000000d;return true;
  }finally{CloseHandle(proc);}
 }
 Dictionary<int,long> births=new Dictionary<int,long>();
 volatile bool networkDirty=true;
 NetworkInterface connection;
 string route;
 bool subscribed;
 void Changed(object sender,EventArgs e){networkDirty=true;}
 public void Dispose(){if(subscribed){NetworkChange.NetworkAddressChanged-=Changed;subscribed=false;}}
 void SelectNetwork(){
  if(!subscribed){try{NetworkChange.NetworkAddressChanged+=Changed;subscribed=true;}catch{networkDirty=true;}}
  if(!networkDirty&&connection!=null)return;
  networkDirty=!subscribed;connection=null;route="";
  foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
   if(nic.OperationalStatus!=OperationalStatus.Up)continue;
   var target=nic.GetIPProperties().GatewayAddresses.FirstOrDefault(y=>y.Address.AddressFamily==AddressFamily.InterNetwork&&!y.Address.Equals(IPAddress.Any));
   if(target==null)continue;
   connection=nic;route=target.Address.ToString();break;
  }
 }
 [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out] long[] data);
 [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr h);
 long idle,busy,rx,tx;
 string last="";
 Dictionary<int,double> prev=new Dictionary<int,double>();
 public volatile string wifi="",wdetail="Wi-Fi 확인 중",hardware="장치 확인 중",system="이벤트 확인 중";
 public double disk=-1,gpu=-1,delay=-1,pages=-1;
 public volatile string gateway="";
 public volatile bool hung;
 public double space=-1;
 public static string Query(string name,string props,string where=""){
  try{
   var rows=new List<string>();
   using(var search=new ManagementObjectSearcher("SELECT "+props+" FROM "+name+" "+where)){
    search.Options.Timeout=TimeSpan.FromSeconds(5);
    using(var result=search.Get())foreach(ManagementObject row in result)using(row){
     var fields=props.Split(',').Select(p=>Convert.ToString(row[p])).Where(v=>v!="").ToArray();
     if(fields.Length>0)rows.Add(string.Join("  ·  ",fields));
     if(props=="Name"&&name=="Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine")break;
     if(rows.Count==10&&name!="Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine")break;
    }
   }return rows.Count==0?"정보 없음":string.Join("\n",rows);
  }catch{return "조회 불가";}
 }
 string specs;
 public void Profile(){
  var b=new StringBuilder();if(specs==null){
  b.AppendLine("Windows     "+Query("Win32_OperatingSystem","Caption,Version").Split(new[]{".000000"},StringSplitOptions.None)[0]);
  b.AppendLine("기기     "+Query("Win32_ComputerSystem","Manufacturer,Model"));
  b.AppendLine("메인보드     "+Query("Win32_BaseBoard","Manufacturer,Product"));
  b.AppendLine("CPU     "+Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString","")+"  ·  논리 코어 "+Environment.ProcessorCount);
  b.AppendLine("GPU / 드라이버     "+Query("Win32_VideoController","Name,DriverVersion"));
  b.AppendLine("RAM / 모듈별 속도 (MT/s)     "+Query("Win32_PhysicalMemory","Manufacturer,ConfiguredClockSpeed"));
  b.AppendLine("저장장치 / Windows 상태     "+Query("Win32_DiskDrive","Model,Status"));
  specs=b.ToString();}else b.Append(specs);
  try{foreach(var d in DriveInfo.GetDrives().Where(x=>x.DriveType==DriveType.Fixed&&x.IsReady)){
   double pct=100.0*d.AvailableFreeSpace/d.TotalSize;
   if(d.Name==Path.GetPathRoot(Environment.SystemDirectory))space=pct;
   b.AppendLine(string.Format("{0}    여유 {1:N1} / {2:N1} GB   ({3:F1}%)",d.Name,d.AvailableFreeSpace/1e9,d.TotalSize/1e9,pct));
  }}catch{}
  var ps=System.Windows.Forms.SystemInformation.PowerStatus;
  b.AppendLine("전원     "+(ps.BatteryChargeStatus==System.Windows.Forms.BatteryChargeStatus.NoSystemBattery?"배터리 미감지":"배터리 "+(ps.BatteryLifePercent<=1?(ps.BatteryLifePercent*100).ToString("F0")+"%":"확인 불가"))+"  ·  "+ps.PowerLineStatus);
  b.AppendLine("네트워크 드라이버\n"+Query("Win32_PnPSignedDriver","DeviceName,DriverVersion","WHERE DeviceClass='NET' AND DeviceID LIKE 'PCI%'"));
  hardware=b.ToString();
  var s=new StringBuilder("시작 프로그램 (최대 10개)\n"+Query("Win32_StartupCommand","Name")+"\n\n장치 오류 코드\n"+Query("Win32_PnPEntity","Name,ConfigManagerErrorCode","WHERE ConfigManagerErrorCode <> 0")+"\n\n최근 7일 시스템 경고 및 오류  ·  최근 800개 항목에서 최대 12건\n");
  try{using(var log=new EventLog("System")){
   int n=log.Entries.Count,count=0;
   for(int i=n-1;i>=Math.Max(0,n-800)&&count<12;i--){
    var e=log.Entries[i];if(e.TimeGenerated<DateTime.Now.AddDays(-7))break;
    if((int)e.EntryType<=2){s.AppendLine(e.TimeGenerated.ToString("MM.dd  HH:mm")+"    "+e.Source+"    ID "+(e.InstanceId&65535));count++;}
   }if(count==0)s.AppendLine("해당 항목 없음");
  }}catch{s.AppendLine("이벤트 로그 조회 불가");}
  system=s.ToString();
 }
 static double Num(string s){double v;return double.TryParse(s,out v)?v:-1;}
 long baseTime,baseCount;
 public volatile int counterId;
 bool gpuKnown;
 public void Counters(){
  var pair=Query("Win32_PerfRawData_PerfDisk_PhysicalDisk","AvgDisksecPerTransfer,AvgDisksecPerTransfer_Base","WHERE Name='_Total'").Split('·');
  long raw,count;delay=-1;
  if(pair.Length==2&&long.TryParse(pair[0],out raw)&&long.TryParse(pair[1],out count)){
   if(baseCount>0&&count>baseCount&&raw>=baseTime)delay=Math.Round((raw-baseTime)*1000.0/Stopwatch.Frequency/(count-baseCount),2);
   baseTime=raw;baseCount=count;
  }
  double id=Num(Query("Win32_PerfFormattedData_PerfDisk_PhysicalDisk","PercentIdleTime","WHERE Name='_Total'"));
  disk=id<0?-1:Math.Max(0,100-id);
  pages=Num(Query("Win32_PerfFormattedData_PerfOS_Memory","PageReadsPersec"));
  var data=Query("Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine","Name,UtilizationPercentage","WHERE UtilizationPercentage > 0");
  if(data=="정보 없음"&&!gpuKnown){var available=Query("Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine","Name");gpuKnown=available!="정보 없음"&&available!="조회 불가";}
  if(data!="정보 없음"&&data!="조회 불가")gpuKnown=true;
  gpu=data=="정보 없음"?(gpuKnown?0:-1):data.Split('\n').Select(l=>l.Split('·')).Where(a=>a.Length==2).GroupBy(a=>Regex.Replace(a[0],"pid_[0-9]+_","")).Select(g=>Math.Min(100,g.Sum(a=>Num(a[1])))).DefaultIfEmpty(-1).Max();
  counterId++;
 }
 public void Wireless(){
  try{
   var p=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"netsh.exe"),"wlan show interfaces"){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true,StandardOutputEncoding=Encoding.GetEncoding(System.Globalization.CultureInfo.GetCultureInfo("ko-KR").TextInfo.OEMCodePage)};
   using(var proc=Process.Start(p)){
    var read=proc.StandardOutput.ReadToEndAsync();if(!proc.WaitForExit(4500)){proc.Kill();throw new Exception();}
    string r=read.Result;
    if(!Regex.IsMatch(r,"신호|Signal",RegexOptions.IgnoreCase)){
     var raw=p.StandardOutputEncoding.GetBytes(r);
     var utf=Encoding.UTF8.GetString(raw);
     if(utf.Contains("신호"))r=utf;
    }
    var lines=r.Split('\n').Select(l=>l.Trim()).Where(l=>Regex.IsMatch(l,@"^(신호|채널|무선 유형|대역|수신 속도|전송 속도|송신 속도|Radio type|Channel|Signal|Band|Receive rate|Transmit rate)\s*[:(]",RegexOptions.IgnoreCase)).ToArray();
    wifi=Regex.Match(r,@"[256]([.,]4)?\s*GHz").Value+" "+Regex.Match(r,@"\b\d{1,3}%").Value;
    wdetail=lines.Length>0?string.Join("\n",lines):wifi.Trim().Length>0?wifi:"무선 정보 없음  ·  Wi-Fi 연결 및 Windows 위치 권한 확인";
   }
  }catch{wifi="";wdetail="무선 정보 조회 불가";}
 }
 public Sample Read(double elapsed){
  var a=new Sample{counterId=counterId,disk=disk,gpu=gpu,delay=delay,pages=pages,gap=Math.Round(elapsed,2),wifi=wifi};
  long i,k,u;if(GetSystemTimes(out i,out k,out u)){
   if(busy>0&&k+u>busy)a.cpu=Math.Max(0,Math.Round(100*(1.0-(double)(i-idle)/(k+u-busy)),1));
   idle=i;busy=k+u;
  }
  long[] m=new long[8];m[0]=64;if(GlobalMemoryStatusEx(m)){a.total=m[1]/1073741824.0;a.free=m[2]/1073741824.0;a.ram=Math.Round(100*(1-a.free/a.total),1);}
  gateway="";
  try{
   SelectNetwork();var nic=connection;
   if(nic!=null){
    gateway=route;a.link=nic.Name+" · "+nic.Description;
    var st=nic.GetIPv4Statistics();
    if(nic.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211)a.wifi="";
    if(last==a.link+gateway&&elapsed>0){a.down=Math.Round(Math.Max(0,st.BytesReceived-rx)*8/elapsed/1e6,2);a.up=Math.Round(Math.Max(0,st.BytesSent-tx)*8/elapsed/1e6,2);}
    last=a.link+gateway;rx=st.BytesReceived;tx=st.BytesSent;
   }else{last="";a.wifi="";}
  }catch{networkDirty=true;last="";a.wifi="";}
  return a;
 }
 public volatile List<Tuple<double,long,string,int>> processList=new List<Tuple<double,long,string,int>>();
 public void Processes(Sample a,double elapsed,string custom){
  var created=new Dictionary<int,long>();var now=new Dictionary<int,double>();var lines=new List<Tuple<double,long,string,int>>();hung=false;
  foreach(var p in Process.GetProcesses())using(p)try{
   string n=p.ProcessName.ToLowerInvariant();if(p.Id==0)continue;
   long mem=p.WorkingSet64/1048576;
   if(n=="javaw"||n=="java"||n.StartsWith("minecraft")||n==custom){
    a.game+=n+" ("+mem+" MB)  ";if(n.StartsWith("java"))a.java+=mem;
    var h=p.MainWindowHandle;if(h!=IntPtr.Zero&&IsHungAppWindow(h))hung=true;
   }
   double t,old;long born,prevBorn;if(!ProcessTime(p.Id,out t,out born))continue;created[p.Id]=born;
   double pct=prev.TryGetValue(p.Id,out old)&&births.TryGetValue(p.Id,out prevBorn)&&prevBorn==born&&elapsed>0?Math.Max(0,100*(t-old)/elapsed/Environment.ProcessorCount):-1;
   now[p.Id]=t;lines.Add(Tuple.Create(pct,mem,n,p.Id));
  }catch{}
  prev=now;births=created;processList=lines;
  a.top=string.Join("\n",lines.OrderByDescending(x=>x.Item1).ThenByDescending(x=>x.Item2).Take(8).Select(x=>string.Format("{0,5:F1}%     {1,6} MB      {2}",x.Item1<0?"—":x.Item1.ToString("F1"),x.Item2,x.Item3)))+"\n\n메모리 상위\n"+string.Join("\n",lines.OrderByDescending(x=>x.Item2).Take(5).Select(x=>x.Item2+" MB      "+x.Item3));
 }
 public static async Task<int> PingMs(string host){
  if(string.IsNullOrEmpty(host))return -1;
  try{using(var p=new Ping()){var result=await p.SendPingAsync(host,1500);return result.Status==IPStatus.Success?(int)result.RoundtripTime:-2;}}catch{return -3;}
 }
 public static async Task<int> Tcp(string host,int port){
  try{using(var c=new TcpClient()){
   var sw=Stopwatch.StartNew();var t=c.ConnectAsync(host,port);
   if(await Task.WhenAny(t,Task.Delay(2500))!=t)return -2;await t;return (int)sw.ElapsedMilliseconds;
  }}catch{return -3;}
 }
}
