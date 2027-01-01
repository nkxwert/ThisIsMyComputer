using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading.Tasks;
class Diagnosis {
 public static string Ms(int n){return n>=0?n+" ms":n==-2?"무응답":n==-3?"실패":"—";}
 public static string Stats(IEnumerable<int> values){
  var attempts=values.Where(v=>v!=-1).ToArray();var a=attempts.Where(x=>x>=0).ToArray();
  int n=a.Length;
  string count=string.Format("응답 {0}/{1}   ·   무응답 {2}   ·   오류 {3}",n,attempts.Length,attempts.Count(x=>x==-2),attempts.Count(x=>x==-3));
  if(n==0)return count+"    |    판단 보류";
  var jitter=a.Zip(a.Skip(1),(x,y)=>Math.Abs(x-y));
  return count+string.Format("\n평균 {0:F1}    최소 {1}    최대 {2}    P95 {3}    지터 {4} ms",a.Average(),a.Min(),a.Max(),a.OrderBy(x=>x).ElementAt((int)Math.Ceiling(.95*n)-1),n>1?jitter.Average().ToString("F1"):"—");
 }
 public static bool Spike(IEnumerable<int> entries,int limit){
  var a=entries.Where(x=>x>=0).ToList();if(a.Count<4)return false;
  int last=a.Last();a.RemoveAt(a.Count-1);a.Sort();int median=a[a.Count/2];
  return last>median+limit && last>median*1.5;
 }
 public static List<string> Findings(List<Sample> a,double space){
  var r=new List<string>();if(a.Count==0)return r;
  var t=a.Last();
  if(a.Any(x=>x.gap>=3))r.Add("수집 간격 3초 이상  |  절전 복귀 또는 시스템·수집기 지연 가능성. 같은 시각의 Windows 이벤트를 확인하세요.");
  if(a.Any(x=>x.reason.Contains("응답 없음")))r.Add("게임 창 응답 없음  |  게임 로그와 같은 시각의 메모리·디스크 사용량을 비교하세요.");
  if(a.Any(x=>x.ram>=90))r.Add("RAM 최고 "+a.Max(x=>x.ram).ToString("F1")+"%  |  메모리 상위 앱을 확인하고 사용하지 않는 앱을 닫은 뒤 재검사하세요. Java 할당량을 무작정 늘리지 마세요.");
  if(a.Count(x=>x.cpu>=90)>=3)r.Add("CPU 90% 이상 3회 이상  |  프로세스 상위 앱을 확인하고 게임 시야 거리와 FPS 상한을 낮춰 비교하세요.");
  var unique=a.Where(x=>x.counterId>0).GroupBy(x=>x.counterId).Select(g=>g.First()).ToArray();
  if(unique.Any(x=>x.disk>=95)&&unique.Count(x=>x.disk>=95)<3)r.Add("디스크 활성 시간 95% 이상 관찰  |  단발성일 수 있어요. 멈춤 시각의 디스크 응답 시간과 메모리를 함께 확인하세요.");
  if(unique.Count(x=>x.disk>=95)>=3)r.Add("디스크 사용률 95% 이상 반복  |  업데이트·동기화 작업이 끝난 뒤 비교하세요. RAM도 부족하면 페이징을 확인하세요.");
  if(unique.Count(x=>x.gpu>=95)>=3)r.Add("GPU 엔진 95% 이상 반복  |  셰이더를 끄고 해상도와 프레임 제한을 조절해 비교하세요.");
  if(space>=0&&space<10)r.Add("시스템 드라이브 여유 10% 미만  |  Windows 저장소 설정에서 큰 파일을 확인하세요.");
  if(a.Any(x=>x.gw>=30))r.Add("공유기 응답 30ms 이상  |  공유기 근처에서 5GHz와 2.4GHz를 각각 기록하고 유선과 비교하세요. 여러 집에서 반복되면 제조사 무선랜 드라이버와 절전 설정도 확인하세요.");
  if(a.Any(x=>x.gw>=0&&x.gw<15&&x.web>=100&&x.alt>=100))r.Add("공유기 15ms 미만 · 외부 두 곳 100ms 이상  |  업로드를 멈추고 다시 측정하세요. 유선에서도 반복되면 시간대별 결과를 통신사에 문의하세요.");
  if(a.Any(x=>x.mc>=150&&x.web>=0&&x.web<60&&x.alt>=0&&x.alt<60))r.Add("외부 두 곳 60ms 미만 · 서버 연결 150ms 이상  |  해외 거리와 서버 경로의 영향일 수 있어요. 가까운 서버와 비교하세요. TCP에는 DNS 시간이 포함됩니다.");
  if(a.Any(x=>x.gw==-2||x.web==-2||x.alt==-2||x.mc==-2))r.Add("응답 시간 초과  |  ICMP 차단이나 낮은 응답 우선순위도 원인이 됩니다. 실제 끊김과 시각을 비교하세요.");
  if(a.Any(x=>x.mc==-3||x.web==-3||x.alt==-3||x.gw==-3))r.Add("통신 검사 실패  |  연결과 서버 주소·포트를 확인하세요. 차단 또는 조회 오류일 수 있습니다.");
  if(t.link=="")r.Add("IPv4 게이트웨이 미감지  |  네트워크 연결과 어댑터 상태를 확인하세요.");
  if(r.Count==0&&a.All(x=>x.web==-1))r.Add("통신 표본이 없습니다. 통신 시작을 누르면 공유기와 외부 지연을 비교합니다.");
  if(r.Count==0)r.Add("현재 표본에서 경고 기준을 넘은 항목이 없습니다. 게임 중 멈춤 직후 Ctrl + Alt + F8을 눌러 기록하세요.");
  return r;
 }
 static void Var(Stream s,int v){while(v>=128){s.WriteByte((byte)(v|128));v>>=7;}s.WriteByte((byte)v);}
 static int ReadVar(Stream s){int v=0;for(int i=0;i<5;i++){int b=s.ReadByte();if(b<0)throw new EndOfStreamException();v|=(b&127)<<(7*i);if(b<128)return v;}throw new IOException();}
 public static string Status(string host,int port){
  try{using(var c=new TcpClient()){
   if(!c.ConnectAsync(host,port).Wait(3000))return "연결 시간 초과";
   using(var s=c.GetStream())using(var b=new MemoryStream()){
    s.ReadTimeout=3000;s.WriteTimeout=3000;
    Var(b,0);Var(b,767);var bytes=Encoding.UTF8.GetBytes(host);Var(b,bytes.Length);b.Write(bytes,0,bytes.Length);
    b.WriteByte((byte)(port>>8));b.WriteByte((byte)port);Var(b,1);Var(s,(int)b.Length);b.WriteTo(s);s.Write(new byte[]{1,0},0,2);
    int len=ReadVar(s);if(len<2||len>1048576||ReadVar(s)!=0)throw new IOException();
    int size=ReadVar(s);if(size<2||size>=len)throw new IOException();
    byte[] data=new byte[size];int n=0;var timer=Stopwatch.StartNew();
    while(n<size){int k=s.Read(data,n,size-n);if(k<=0||timer.ElapsedMilliseconds>5000)throw new IOException();n+=k;}
    if(data[0]!=123)throw new IOException();
    byte[] packet={9,1,0,0,0,0,0,0,0,1};timer.Restart();s.Write(packet,0,10);
    foreach(byte v in packet)if(s.ReadByte()!=v)throw new IOException();
    return "Java 상태 응답 확인  ·  Ping/Pong "+timer.ElapsedMilliseconds+" ms";
   }
  }}catch{return "Java 상태 응답 실패  ·  포트, 서버 목록 허용 여부 또는 호환성을 확인하세요.";}
 }
}
