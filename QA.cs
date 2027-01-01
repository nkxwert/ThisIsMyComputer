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
  folder=System.IO.Path.GetFullPath("qa-data");Directory.CreateDirectory(folder);
  Action<bool,string> check=(ok,id)=>{if(!ok)throw new Exception(id);File.AppendAllText("qa.log",id+" OK\n");};
  check(Diagnosis.Spike(new[]{3,4,5,100},25)&&!Diagnosis.Spike(new[]{3,4,5,-2},25),"spike");
  check(Diagnosis.Stats(new[]{-1,-2,-3,1,3}).Contains("2/4"),"stats");
  var a=sensors.Read(0);sensors.Processes(a,0,"");System.Threading.Thread.Sleep(500);
  a=sensors.Read(.5);check(a.cpu>=0&&a.cpu<=100&&a.ram>0&&a.ram<=100,"CPU RAM");
  sensors.Processes(a,.5,"");top=a.top;check(top.Length>12,"process");
  sensors.Counters();sensors.Profile();sensors.Wireless();
  File.AppendAllText("qa.log","disk "+sensors.disk+" gpu "+sensors.gpu+" profile "+sensors.hardware.Length+" wireless "+sensors.wdetail.Length+"\n");
  samples.Add(a);Mark("수동 표시");Flush();check(Directory.GetFiles(folder,"멈춤*.csv").Length>0,"clip");
  check(Save(),"report");Compare();check(comparisons.Contains("표본"),"comparison");
  var test=Enumerable.Range(0,3).Select(i=>new Sample{disk=100,counterId=1}).ToList();
  check(!Diagnosis.Findings(test,20).Any(x=>x.Contains("반복")),"counter de-duplication");
  test[1].counterId=2;test[2].counterId=3;
  check(Diagnosis.Findings(test,20).Any(x=>x.Contains("반복")),"independent counters");
  for(int i=0;i<59;i++)samples.Add(new Sample{cpu=40+30*Math.Sin(i*.4),ram=60,web=10+i%6,gw=2,alt=13,mc=190,disk=28,gpu=33,free=4});
  check(Diagnosis.Findings(samples,88).Any(x=>x.Contains("경로")),"diagnosis");
  for(int i=0;i<pages.Length;i++){
   ShowPage(i);var grid=(FrameworkElement)Content;var size=new Size(1040,720);
   grid.Measure(size);grid.Arrange(new Rect(size));grid.UpdateLayout();Plot();grid.UpdateLayout();
   var img=new RenderTargetBitmap(1040,720,96,96,PixelFormats.Pbgra32);img.Render(grid);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));using(var f=File.Create("qa"+i+".png"))encoder.Save(f);
   check(labels.Count>0,"page"+i);
  }
  ShowPage(2);input.Text="test:99999";check(!ApplyHost(),"bad port");
  check(Sensors.PingMs("").Result==-1,"no gateway");
  check(Sensors.Tcp("127.0.0.1",1).Result<0,"closed port");
  File.AppendAllText("qa.log","DONE\n");
 }
}

#endif
