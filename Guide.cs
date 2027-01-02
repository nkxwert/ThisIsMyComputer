using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Globalization;

sealed class Finding {
 public string title,why,action;
 public int area;
 public Finding(int a,string t,string w,string s){area=a;title=t;why=w;action=s;}
}
sealed class Episode {
 public DateTime start,end;
 public int target,normal,peak,count;
 public Sample atPeak;
 public string Duration {get{return count<2?"한 번":string.Format("약 {0:F0}초",(end-start).TotalSeconds);}}
}
static class Guide {
 public static readonly string[] Names={"공유기","Cloudflare","Google","게임 서버"};
 public static readonly string[] Topics={"메모리","프로세서","그래픽","디스크","공유기 연결","인터넷 회선","게임 서버","저장 공간","게임 멈춤","측정 확인"};
 public static readonly string[][] Steps={
  new[]{"현재 작업을 저장하세요. 메모리를 많이 쓰는 앱부터 확인합니다.","사용하지 않는 앱을 하나만 닫아 보세요. 게임과 Windows 필수 앱은 남겨 두세요.","같은 장면에서 다시 검사하세요. 메모리 여유가 늘고 멈춤이 줄었는지 확인하세요."},
  new[]{"작업 관리자에서 CPU 열을 눌러 사용량이 큰 앱을 확인하세요.","다운로드나 영상 변환이 끝난 뒤 같은 게임을 실행하세요.","계속 끊기면 게임에서 시야 거리를 한 단계 낮추고 다시 검사하세요."},
  new[]{"높은 그래픽 부하는 게임 중 자연스러울 수 있습니다. 화면이 끊길 때만 조정하세요.","게임 설정을 기록한 뒤 셰이더를 끄거나 화면 해상도를 한 단계 낮추세요.","같은 장면에서 비교하세요. 차이가 없다면 원래 설정으로 돌리세요."},
  new[]{"작업 관리자의 디스크 열을 확인하세요. 동기화와 업데이트 중인지 살펴보세요.","파일 복사나 업데이트가 끝날 때까지 기다리세요. 진행 중인 시스템 작업을 강제 종료하지 마세요.","메모리도 부족하면 쓰지 않는 앱을 닫고 같은 작업에서 재검사하세요."},
  new[]{"공유기 가까이에서 60초간 검사하세요. 무선 신호가 약하면 거리에 따라 지연이 커질 수 있습니다.","같은 위치에서 2.4GHz와 5GHz를 바꿔 각각 검사하세요. 다른 작업은 그대로 유지하세요.","유선에서도 비교하세요. 여러 공유기에서 무선만 불안정하면 제조사 무선랜 드라이버와 절전 설정을 확인하세요."},
  new[]{"다른 기기가 대용량 파일을 보내거나 받는지 확인하세요.","다운로드를 잠시 멈추고 유선으로 같은 시간 동안 검사하세요.","여러 외부 대상에서 동시에 반복되면 검사 시각과 결과를 통신사에 알려 주세요."},
  new[]{"게임 진단에서 서버 주소를 확인하고 서버 목록 핑을 눌러 응답을 확인하세요.","가까운 다른 서버와 비교하세요. 해외 서버는 거리가 멀어 평소에도 응답이 늦을 수 있습니다.","특정 서버에서만 반복되면 해당 서버의 상태를 확인하세요. TCP 연결 시간은 플레이 중 지연과 다릅니다."},
  new[]{"저장소 설정에서 임시 파일의 분류와 크기를 확인하세요.","다운로드 폴더와 개인 파일은 제외하고 필요 없는 항목만 직접 선택하세요. 삭제하면 복구가 어려울 수 있습니다.","정리가 끝난 뒤 종합 검사로 시스템 드라이브의 여유 공간을 다시 확인하세요."},
  new[]{"게임을 실행하고 평소 끊기던 장면을 재현하세요.","다시 움직이는 순간 Ctrl + Alt + F8 또는 멈춤 기록을 누르세요. 30초 더 실행하세요.","기록에서 멈춤 시각의 메모리, 디스크와 인터넷 지연을 확인하세요. 겹치는 현상이 반복되는지 살펴보세요."},
  new[]{"인터넷 연결과 Wi-Fi 상태를 확인하세요. 측정값이 없으면 정상 여부도 판단할 수 없습니다.","여러 대상에 동시에 응답이 없는지 확인하세요. 일부 서버는 핑 요청에 응답하지 않습니다.","같은 환경에서 다시 검사하고 실제 끊김과 발생 시각이 맞는지 비교하세요."}
 };
 public static int Ping(Sample s,int i){return i==0?s.gw:i==1?s.web:i==2?s.alt:s.mc;}
 public static List<Episode> Events(List<Sample> rows){
  var list=new List<Episode>();
  for(int i=0;i<4;i++){
   var window=new Queue<int>();Episode current=null;var buffer=new int[20];
   int margin=i==0?25:i==3?100:65;
   foreach(var s in rows){
    int v=Ping(s,i);if(v==-1)continue;
    if(v<0){current=null;continue;}
    if(current!=null&&(s.at-current.end).TotalSeconds>(i==3?7:2.5))current=null;
    int normal=-1;
    if(window.Count>=3){
     if(current!=null)normal=current.normal;
     else{window.CopyTo(buffer,0);Array.Sort(buffer,0,window.Count);normal=buffer[window.Count/2];}
    }
    if(normal>=0&&v>normal+margin&&v>normal*1.5){
     if(current==null){current=new Episode{start=s.at,target=i,normal=normal};list.Add(current);}
     current.count++;current.end=s.at;
     if(v>current.peak){current.peak=v;current.atPeak=s;}
    }else current=null;
    if(window.Count==20)window.Dequeue();window.Enqueue(v);
   }
  }
  return list.OrderByDescending(e=>e.start).ToList();
 }
 public static int Times(List<Episode> events){return events.Select(e=>e.start).Distinct().Count();}
 public static int Route(Episode e){
  var s=e.atPeak;
  if(e.target==0||s.gw>=30)return 4;
  if(s.gw>=0&&s.gw<15&&s.web>=100&&s.alt>=100)return 5;
  if(e.target==3&&s.web>=0&&s.web<60&&s.alt>=0&&s.alt<60)return 6;
  return 9;
 }
 public static List<Finding> Analyze(List<Sample> a,List<Episode> spikes,double space){
  var r=new List<Finding>();if(a.Count==0)return r;
  var c=a.Where(x=>x.counterId>0).GroupBy(x=>x.counterId).Select(g=>g.First()).ToList();
  int mem=a.Count(x=>x.ram>=90),cpu=a.Count(x=>x.cpu>=90);
  if(mem>=3)r.Add(new Finding(0,"메모리 여유가 적었어요","최근 "+a.Count(x=>x.ram>=0)+"번 측정 중 "+mem+"번은 메모리를 90% 이상 썼어요. 앱을 더 열면 잠시 멈출 수 있어요.","메모리를 많이 쓰는 앱 확인"));
  if(a.Any(x=>x.reason.Contains("응답 없음")||x.gap>=3))r.Add(new Finding(8,"게임 응답 또는 기록에 공백이 있었어요","절전에서 깨어나거나 컴퓨터가 바쁠 때도 생깁니다. 게임 멈춤과 같은 시각인지 확인하세요.","멈춤 기록 확인"));
  if(spikes.Count>0){var e=spikes[0];r.Add(new Finding(Route(e),"응답 시간이 갑자기 길어졌어요",e.start.ToString("HH:mm:ss")+"   "+Names[e.target]+"   "+e.normal+" → "+e.peak+" ms. 다른 연결도 동시에 느려졌는지 확인하세요.","지연 발생 시각 확인"));}
  if(c.Count(x=>x.disk>=95)>=3)r.Add(new Finding(3,"저장 장치가 여러 번 바빴어요","서로 다른 세 번 이상의 측정에서 활성 시간이 95%를 넘거나 같았어요. 파일 작업이 밀릴 수 있어요.","디스크 작업 확인"));
  if(cpu>=3)r.Add(new Finding(1,"계산 작업이 많았어요","최근 "+a.Count(x=>x.cpu>=0)+"번 측정 중 "+cpu+"번은 CPU를 90% 이상 썼어요. 게임 중에는 자연스러운 부하일 수도 있어요.","CPU를 쓰는 앱 확인"));
  if(c.Count(x=>x.gpu>=95)>=3)r.Add(new Finding(2,"그래픽 처리량이 높았어요","그래픽 엔진이 세 번 이상 95% 이상 사용됐습니다. 끊김이 없다면 변경할 필요는 없어요.","게임 설정 점검"));
  if(space>=0&&space<10)r.Add(new Finding(7,"저장 공간이 부족해요","시스템 드라이브 여유가 "+space.ToString("F1")+"%입니다. 업데이트에 필요한 공간이 부족할 수 있어요.","저장 공간 확인"));
  if(a.Last().link=="")r.Add(new Finding(9,"연결 정보를 찾지 못했어요","사용할 IPv4 공유기 주소를 읽지 못했습니다. Wi-Fi와 케이블 연결을 확인하세요.","연결 확인"));
  else if(a.Count(x=>x.web==-2||x.alt==-2||x.gw==-2||x.web==-3||x.alt==-3||x.mc<-1)>=2)r.Add(new Finding(9,"응답하지 않은 대상이 있어요","두 차례 이상 통신 응답이 없거나 오류가 발생했어요. 핑 요청이 차단된 경우도 있습니다.","대상별 결과 확인"));
  if(a.Count(x=>x.gw>=30)>=3&&!r.Any(x=>x.area==4))r.Add(new Finding(4,"공유기까지 응답이 느렸어요","공유기 응답이 세 번 이상 30ms 이상입니다. 가까이에서 다시 측정해 보세요.","연결 환경 비교"));
  if(a.Count(x=>x.gw>=0&&x.gw<15&&x.web>=100&&x.alt>=100)>=2&&!r.Any(x=>x.area==5))r.Add(new Finding(5,"외부 인터넷 응답이 늦었어요","공유기까지 15ms 미만이지만 외부 두 곳은 동시에 100ms 이상인 경우가 반복됐습니다.","회선 상태 비교"));
  if(a.Count(x=>x.mc>=150&&x.web>=0&&x.web<60&&x.alt>=0&&x.alt<60)>=2&&!r.Any(x=>x.area==6))r.Add(new Finding(6,"게임 서버 연결이 상대적으로 느려요","외부 두 곳이 60ms 미만일 때 서버 연결이 두 번 이상 150ms 이상이었어요. 해외 서버 거리의 영향일 수 있어요.","다른 서버와 비교"));
  return r;
 }
 public static string Percent(double v){return v<0?"미측정":v.ToString("F0")+"%";}
 public static string Snapshot(Sample s){
  return "CPU "+Percent(s.cpu)+"    메모리 "+Percent(s.ram)+"    디스크 "+Percent(s.disk)+"\n공유기 "+Diagnosis.Ms(s.gw)+"    외부 "+Diagnosis.Ms(s.web)+"    서버 "+Diagnosis.Ms(s.mc);
 }
 public static string AtMark(List<Sample> rows){
  var s=rows.LastOrDefault(x=>x.reason.Trim(' ','\'').Length>0);
  if(s==null)return "수동 표시가 없는 기록입니다.";
  var near=rows.Where(x=>Math.Abs((x.at-s.at).TotalSeconds)<=5).ToList();
  bool busy=near.Any(x=>x.ram>=90||x.cpu>=90||x.disk>=95);
  bool lag=near.Any(x=>x.gw>=30||(x.web>=100&&x.alt>=100));
  string msg=busy&&lag?"PC 부하와 통신 지연이 함께 관찰됐어요.":busy?"PC 부하가 높았어요. 메모리와 작업 중인 앱부터 확인하세요.":lag?"공유기 또는 외부 응답이 늦었어요. 연결 상태를 확인하세요.":"이 표본만으로 원인을 좁히기 어렵습니다.";
  return s.at.ToString("HH:mm:ss")+"   "+s.reason.Trim(' ','\'')+"\n"+Snapshot(s)+"\n표시 전후 5초   ·   "+msg;
 }
 static double Num(string val){double v;return double.TryParse(val,NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&!double.IsNaN(v)&&!double.IsInfinity(v)?v:-1;}
 public static List<Sample> Read(string path){
  var a=new List<Sample>();if(new FileInfo(path).Length>4000000)throw new IOException();
  foreach(var line in File.ReadLines(path).Skip(1).Take(650)){
   var p=line.Split(',');DateTime t;
   if(p.Length!=19||!DateTime.TryParseExact(p[0],"yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture,DateTimeStyles.None,out t))continue;
   a.Add(new Sample{at=t,cpu=Num(p[1]),ram=Num(p[2]),disk=Num(p[3]),gpu=Num(p[4]),gw=(int)Num(p[7]),web=(int)Num(p[8]),alt=(int)Num(p[9]),mc=(int)Num(p[10]),link=p[16].Trim('\''),wifi=p[17],reason=p[18]});
  }return a;
 }
}
