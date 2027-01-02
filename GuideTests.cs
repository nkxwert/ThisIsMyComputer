#if QA
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
partial class Doctor{
 void GuideTests(Action<bool,string> check){
  var rows=Enumerable.Range(0,15).Select(i=>new Sample{at=DateTime.Today.AddSeconds(i),cpu=24,ram=40,gw=3,web=12,alt=18,mc=170,link="test"}).ToList();
  check(Guide.Events(rows).Count==0,"steady baseline");
  rows[6].web=320;rows[7].web=450;rows[6].alt=305;rows[7].alt=460;
  var ep=Guide.Events(rows);check(ep.Count==2&&ep.All(e=>e.count==2&&Guide.Route(e)==5),"group and classify spikes");
  rows[6].gw=190;rows[7].gw=210;check(Guide.Events(rows).All(x=>Guide.Route(x)==4),"gateway priority");
  rows[5].ram=97;check(!Guide.Analyze(rows,ep,30).Any(f=>f.area==0),"single memory peak");
  rows[6].ram=95;rows[7].ram=93;check(Guide.Analyze(rows,ep,30).Any(f=>f.area==0),"repeated memory high");
  rows[7].reason="표시";check(Guide.AtMark(rows).Contains("함께"),"mark correlation");
  var path=System.IO.Path.Combine(folder,"test-"+Guid.NewGuid()+".txt");
  Guid id=Guid.NewGuid();check(Backup(path,id)&&PreviousPlan(path)==id&&!Backup(path,Guid.NewGuid()),"power backup exact no overwrite");
  File.Delete(path);
  var old=Directory.GetFiles(folder,"종합_*.csv").First();check(Guide.Read(old).Count>0,"reload 19 column csv");
  samples.Clear();samples.AddRange(rows);netVersion++;light=false;Mode(true,0);
  check(labels["headline"].Text.Contains("메모리"),"plain language priority");
  samples.Clear();samples.AddRange(Enumerable.Range(0,61).Select(i=>new Sample{at=new DateTime(2026,1,1,17,30,0).AddSeconds(i),link="Wi-Fi",wifi="5 GHz",ram=93.2,free=.54,total=8,cpu=23+i%8,gpu=38,disk=11,gw=i==45?148:3,web=i==45?268:13+i%5,alt=i==45?213:20,mc=i%5==0?180:-1,counterId=i/3+1}).ToArray());
  netVersion++;notice.Text="화면 확인용 가상 데이터입니다. 실제 측정 결과가 아닙니다.";
  beforeScan=new List<Sample>(samples);afterScan=Enumerable.Range(0,61).Select(i=>new Sample{at=samples[i].at.AddMinutes(5),ram=71+i%4,cpu=19+i%5,gw=3,web=14+i%3,alt=19,link="Wi-Fi",wifi="5 GHz"}).ToList();
  for(int mode=0;mode<2;mode++){
   light=mode==1;BuildShell(0);
   for(int i=0;i<9;i++){
    ShowPage(i);Shot("basic"+mode+"-"+i,1080,730,1);
    Layout(835,460);check(body.ActualWidth>510&&body.Children.Count>0,"basic page "+mode+" "+i);
   }
  }
  ShowPage(5);check(labels["delta11"].Text!="—","scan comparison");
  for(int i=0;i<Guide.Steps.Length;i++){StartWizard(i);stage=2;Wizard();check(stepPanel.Children.Count>=3,"guide "+i);}
  ShowPage(2);input.Text="example.test:25565";ShowPage(0);ShowPage(2);check(input.Text=="example.test:25565","basic editor state");
  Mode(false,0);check(cache.Count==1&&labels.ContainsKey("m00"),"expert switch");
 }
}
#endif
