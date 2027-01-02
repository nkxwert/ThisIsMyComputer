#if QA
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
partial class Doctor{
 void QA(){
  Mode(false,0);
  File.WriteAllText("qa.log","");
  folder=System.IO.Path.GetFullPath("qa-data");Directory.CreateDirectory(folder);
  Action<bool,string> check=(ok,id)=>{if(!ok)throw new Exception(id);File.AppendAllText("qa.log",id+" OK\n");};
  check(Diagnosis.Spike(new[]{3,4,5,100},25)&&!Diagnosis.Spike(new[]{3,4,5,-2},25),"spike");
  check(Diagnosis.Stats(new[]{-1,-2,-3,1,3}).Contains("2/4"),"stats");
  var a=sensors.Read(0);sensors.Processes(a,0,"");System.Threading.Thread.Sleep(500);
  a=sensors.Read(.5);check(a.cpu>=0&&a.cpu<=100&&a.ram>0&&a.ram<=100,"CPU RAM");
  sensors.Processes(a,.5,"");top=a.top;check(top.Length>12,"process");
  sensors.Counters();sensors.Profile();sensors.Wireless();
  File.AppendAllText("qa.log","disk "+sensors.disk+" gpu "+sensors.gpu+" profile "+sensors.hardware.Length+" wireless "+sensors.wdetail.Length+"\n");
  samples.Add(a);Mark("수동 표시");Flush();WaitForWrites();check(Directory.GetFiles(folder,"멈춤*.csv").Length>0,"clip");
  check(Save(),"report");WaitForWrites();Compare();check(comparisons.Contains("표본"),"comparison");
  var test=Enumerable.Range(0,3).Select(i=>new Sample{disk=100,counterId=1}).ToList();
  check(!Diagnosis.Findings(test,20).Any(x=>x.Contains("반복")),"counter de-duplication");
  test[1].counterId=2;test[2].counterId=3;
  check(Diagnosis.Findings(test,20).Any(x=>x.Contains("반복")),"independent counters");
  check(sensors.processList.Count>0,"process list");
  samples.Clear();events.Clear();online=true;toggle.Content="통신 중지";
  var stamp=new DateTime(2026,6,1,18,10,0);var rng=new Random(283);
  sensors.hardware="Windows     Windows 11\n기기     예시 노트북\n메인보드     Board A\nCPU     예시 프로세서\nGPU / 드라이버     조회 불가\nRAM / 모듈별 속도 (MT/s)     3200\n저장장치 / Windows 상태     SSD · OK\n네트워크 드라이버\nWireless LAN";
  sensors.system="시작 프로그램 (최대 10개)\nExample\n\n장치 오류 코드\n조회 불가\n\n최근 7일 시스템 경고 및 오류\n해당 항목 없음";
  sensors.wdetail="대역 5 GHz   ·   신호 87%";sensors.space=35;
  sensors.processList=new System.Collections.Generic.List<Tuple<double,long,string,int>>{Tuple.Create(14.7,1240L,"ExampleGame",122),Tuple.Create(1.3,468L,new string('W',120),123)};
  game="ExampleGame (1240 MB)";notice.Text="화면 검증용 가상 데이터   ·   실제 PC 측정 결과가 아닙니다.";
  for(int i=0;i<=60;i++){
   int k=i/3;
   samples.Add(new Sample{at=stamp.AddSeconds(i),cpu=Math.Round(23+rng.NextDouble()*13+(i>30&&i<39?31:0),1),ram=Math.Round(53+i*.18+rng.NextDouble()*2,1),web=i==40?-2:14+rng.Next(9)+(i==35?40:0),gw=i==40?-1:rng.Next(2,8),alt=20,mc=i%5==0?175+i%7:-1,disk=k%7*3+4,gpu=k%10*4+12,free=5.6,total=16,delay=.83,counterId=k+1,link="Wi-Fi",wifi="5 GHz 87%",down=1.35,up=.28});
  }
  check(Diagnosis.Findings(samples,88).Any(x=>x.Contains("경로")),"diagnosis");
  var end=samples.Last();end.gpu=-1;end.link="";ShowPage(0);
  check(labels["m20"].Text=="조회 불가"&&Diagnosis.Findings(samples,88).Any(x=>x.Contains("게이트웨이")),"disconnected GPU missing");
  end.gpu=12;end.link="Wi-Fi";check(!Diagnosis.Findings(samples,88).Any(x=>x.Contains("게이트웨이")),"reconnect");
  ShowPage(4);chosen=123;DrawProcesses();check(processRows.Any(x=>x.pid==123&&x.name.Text.Length==120),"long process");
  ShowPage(3);check(lastHardware.Contains("조회 불가"),"hardware unavailable");
  for(int i=0;i<8;i++){
   ShowPage(i);
   if(i==7){Set("files","로컬 기록 폴더");Set("compare","2026-06-01 18:10:00 – 18:11:00   5 GHz    61개 표본\n공유기 4 / 7 ms    외부 18 / 54 ms    RAM 최대 65%");}
   Shot("qa"+i,1040,720,1);
   check(cache.Count>0&&body.Children.Count>0,"page"+i);
  }
  var times=new System.Collections.Generic.List<double>();
  for(int i=0;i<100;i++){
   var clock=System.Diagnostics.Stopwatch.StartNew();ShowPage(i%8);Layout(1040,720);
   times.Add(clock.Elapsed.TotalMilliseconds);
  }
  check(cache.Count==8&&graphs.Count==2,"100 transitions");
  File.AppendAllText("qa.log","switch p95 "+times.OrderBy(x=>x).ElementAt(94)+" max "+times.Max()+" ms\n");
  ShowPage(0);
  foreach(var size in new[]{new Size(1280,720),new Size(1366,768),new Size(1920,1080),new Size(2560,1440)})
   foreach(double scale in new[]{1,1.25,1.5}){
    string id="qa-"+size.Width+"-"+scale*100;
    Shot(id,(int)size.Width,(int)size.Height,scale);
    check(body.ActualWidth>510&&graphs[0].ActualWidth>150&&title.ActualWidth>80,id);
   }
  light=true;BuildShell(0);Shot("qa-light",1040,720,1);check(Icon!=null&&logo.PixelWidth==64,"window icon");
  check(Diagnosis.Status("127.0.0.1",1).Contains("실패"),"status failure");
  ShowPage(2);input.Text="test:99999";check(!ApplyHost(),"bad port");
  check(Sensors.PingMs("").Result==-1,"no gateway");
  check(Sensors.Tcp("127.0.0.1",1).Result<0,"closed port");
  GuideTests(check);
  File.AppendAllText("qa.log","DONE\n");
 }
 void Layout(double w,double h){
  var grid=(FrameworkElement)Content;var size=new Size(w,h);
  grid.Measure(size);grid.Arrange(new Rect(size));grid.UpdateLayout();
 }
 void Shot(string name,int w,int h,double scale){
  Layout(w/scale,h/scale);Plot();var grid=(FrameworkElement)Content;grid.UpdateLayout();
  var img=new RenderTargetBitmap(w,h,96*scale,96*scale,PixelFormats.Pbgra32);
  img.Render(grid);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));
  using(var file=File.Create(name+".png"))enc.Save(file);
 }
}

#endif