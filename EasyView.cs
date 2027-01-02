using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;

partial class Doctor{
 bool basic=true;
 readonly string[] easyPages={"홈","인터넷 검사","게임 진단","내 컴퓨터","컴퓨터 최적화","종합 검사","문제 해결","검사 기록","설정"};
 readonly string[] easyIcons={"\uE80F","\uE701","\uE7FC","\uE950","\uE9D9","\uE9F9","\uE90F","\uE8A5","\uE713"};
 readonly string[] symptoms={"화면이 순간적으로 멈춰요","화면이 계속 버벅거려요","다른 플레이어가 순간이동해요","블록을 캐도 늦게 사라져요","서버 연결이 자주 끊겨요","오래 하면 느려져요","컴퓨터 전체가 멈춰요","정확히 모르겠어요"};
 readonly int[] focus={8,2,4,6,9,0,3,8};
 bool chosenTopic;
 int symptom,topic,stage,netVersion,computed=-1,guideEpoch;
 int eventDraw=-1;
 List<Episode> episodes=new List<Episode>();
 List<Finding> clues=new List<Finding>();
 Sample lastAnalysis;
 DateTime scanStart;
 List<Sample> beforeScan,afterScan;
 StackPanel problemList,eventList,fileRows,stepPanel;
 Border scanProgress;
 Button homeAction;
 string problemKey="";
 readonly List<Border> easyBars=new List<Border>();
 void ResetGuideView(){
  guideEpoch++;easyBars.Clear();eventDraw=-1;problemKey="";lastAnalysis=null;stepPanel=null;
 }
 void Mode(bool simple,int id){basic=simple;offsets.Clear();BuildShell(id);}
 void CompleteScan(){
  if(samples.Count<2)return;
  beforeScan=afterScan;afterScan=new List<Sample>(samples);
  scanStart=DateTime.MinValue;lastAnalysis=null;
  chosenTopic=false;problemKey="";
 }
 void EasyPage(int id){
  switch(id){
   case 0:Home();break;
   case 1:Internet();break;
   case 2:Symptoms();Game();break;
   case 3:
    var p=Block();Heading(p,"컴퓨터가 일하는 방식");
    for(int i=0;i<4;i++)Pair(p,hw[i]+"  "+units[i],hints[i]);
    Label(p,"ramInfo",13,accent,true);hardwarePanel=Block();Btn(Row(body),"장치 관리자",()=>Open("devmgmt.msc"));break;
   case 4:Optimize();break;
   case 5:ScanPage();break;
   case 6:
    Section("검사로 확인한 내용","overview");
    stepPanel=Block();Wizard();
    problemList=new StackPanel();body.Children.Add(problemList);break;
   case 7:
    var f=Block();Heading(f,"저장한 검사와 멈춤 기록","최근 8건");fileRows=new StackPanel();f.Children.Add(fileRows);
    Label(f,"fileDetail",13,accent);Btn(Row(f),"기록 새로 고침",()=>{LoadHistory();LoadFiles();});
    History();break;
   case 8:
    p=Block();Heading(p,"화면과 기록");Pair(p,"표시 방식","기본 모드는 해결 방법을 먼저 알려 줍니다. 전문가 모드에서는 측정 수치를 직접 비교할 수 있습니다.");
    var r=Row(p);Btn(r,"전문가 모드",()=>Mode(false,0));Btn(r,light?"어두운 테마":"밝은 테마",()=>{light=!light;BuildShell(8);});
    p=Block();Heading(p,"개인정보와 통신");Pair(p,"시작할 때","내 PC 상태만 읽습니다. 외부 통신은 직접 시작할 때만 켜집니다.");
    Pair(p,"통신 검사","공유기, 1.1.1.1, 8.8.8.8과 게임 서버에 연결합니다. 종합 검사 뒤에도 계속됩니다. 상단 통신 중지를 누르면 멈춥니다.");
    Pair(p,"저장 위치",folder);Pair(p,"보관 기간","화면에는 최근 10분을 유지합니다. 보고서와 변경 전 전원 설정은 직접 지울 때까지 이 PC에 남습니다.");
    Pair(p,"공유 전 확인","보고서에 장치와 실행 중인 앱의 이름이 들어갑니다. 결과를 외부로 자동 전송하지 않습니다.");
    Btn(Row(p),"기록 폴더 열기",()=>Open(folder));break;
  }
 }
 void Home(){
  var p=Block();var dock=new DockPanel();p.Children.Add(dock);
  var right=new StackPanel{VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(right,Dock.Right);dock.Children.Add(right);
  homeAction=Btn(right,"확인하기",HomeNext,true);
  var copy=new StackPanel{Margin=new Thickness(0,0,14,0)};dock.Children.Add(copy);
  Label(copy,"headline",18,ink,true);Label(copy,"explain",13,dim).Margin=new Thickness(0,4,0,2);
  scanProgress=new Border{Height=3,Background=B(accent),Margin=new Thickness(0,6,0,0),RenderTransform=new ScaleTransform(0,1)};p.Children.Add(scanProgress);
  p=Block();Heading(p,"지금 내 컴퓨터","현재 사용량");
  for(int i=0;i<4;i++){
   var g=Line(p,100,-1,77,-2.6);g.MinHeight=43;g.ToolTip=hints[i];
   Cell(g,0,hw[i],false,null,ink,14,true);
   var b=new Border{Background=B(accent),RenderTransform=new ScaleTransform(0,1),CornerRadius=new CornerRadius(2)};
   var track=new Border{Height=7,Margin=new Thickness(4,0,6,0),Child=b,Background=B(edge),CornerRadius=new CornerRadius(2)};Grid.SetColumn(track,1);g.Children.Add(track);easyBars.Add(b);
   Cell(g,2,"—",true,"value"+i,ink,14,true);
   Cell(g,3,"첫 값을 기다리고 있어요",false,"meaning"+i,dim).Margin=new Thickness(14,0,0,0);
   if(i!=3)Rule(p);
  }
  p=Block();Heading(p,"인터넷 연결");Label(p,"netHeadline",14,ink,true);Label(p,"netWhy",13,dim);
  var row=Row(p);Btn(row,"언제 느려졌나요?",()=>ShowPage(1));Btn(row,"게임이 끊겨요",()=>ShowPage(2));
  p=Block();Heading(p,"다음에 할 일");Label(p,"suggestion",13);row=Row(p);
  Btn(row,"원인과 해결 방법",()=>ShowPage(6));Btn(row,"최적화 도구",()=>ShowPage(4));Btn(row,"검사 전후 비교",()=>ShowPage(5));
 }
 void HomeNext(){
  if(scanning){ShowPage(5);return;}
  if(clues.Count==0){if(afterScan==null)Scan();else ShowPage(5);return;}
  Pick(clues[0]);
 }
 void Pick(Finding f){
  if(f.action.Contains("시각")||f.action.Contains("대상별"))ShowPage(1);
  else StartWizard(f.area);
 }
 void StartWizard(int area){
  topic=area;chosenTopic=true;stage=0;ShowPage(6);Wizard();scroll.ScrollToTop();
 }
 string NoIssue(){
  if(samples.Count<5)return "PC 상태를 확인하고 있어요";
  if(samples.All(s=>s.web==-1))return "인터넷은 아직 검사하지 않았어요";
  if(samples.All(s=>s.web<0&&s.alt<0))return "인터넷 응답을 확인하지 못했어요";
  return "지금까지 반복되는 이상은 찾지 못했어요";
 }
 void RefreshHome(Sample a){
  Finding f=clues.FirstOrDefault();
  Set("headline",scanning?"60초 동안 PC와 인터넷을 확인하고 있어요":f==null?NoIssue():f.title);
  Set("explain",scanning?"평소 느려지던 작업을 그대로 해 보세요. 끝나면 결과가 열립니다.":f!=null?f.why:afterScan==null?"종합 검사를 누르면 PC 부하와 외부 통신을 60초간 함께 측정합니다.":"검사 결과는 기록에 저장됩니다. 문제가 생긴 순간을 따로 표시할 수 있어요.");
  homeAction.Content=scanning?"진행 상황":f!=null?"원인 확인":afterScan==null?"검사 시작":"결과 비교";
  scanProgress.Visibility=scanning?Visibility.Visible:Visibility.Collapsed;
  ((ScaleTransform)scanProgress.RenderTransform).ScaleX=Math.Min(1,Math.Max(0,(DateTime.Now-scanStart).TotalSeconds/60));
  double[] vals={a.cpu,a.ram,a.gpu,a.disk};
  string[] normal={"계산 작업을 처리할 여유가 있어요",a.free.ToString("F1")+" GB 더 쓸 수 있어요","그래픽 처리에 여유가 있어요","파일을 처리할 여유가 있어요"};
  string[] high={"계산 작업이 많아요. 실행 중인 앱을 확인하세요.","여유 "+a.free.ToString("F1")+" GB  ·  앱을 더 열면 느려질 수 있어요","그래픽을 많이 사용해요. 게임 중에는 흔해요","파일 작업이 많아 잠시 느려질 수 있어요"};
  for(int i=0;i<4;i++){
   double v=vals[i];bool busy=v>=(i<2?90:95);bool missing=v<0;
   Set("value"+i,missing?"—":Guide.Percent(v));Set("meaning"+i,missing?"값을 읽지 못했어요":busy?high[i]:normal[i]);
   easyBars[i].Background=B(busy?warn:accent);labels["meaning"+i].Foreground=B(busy?warn:dim);((ScaleTransform)easyBars[i].RenderTransform).ScaleX=Math.Max(0,Math.Min(1,v/100));
  }
  Set("suggestion",f!=null?f.action+(clues.Count>1?"   ·   그 밖에 "+(clues.Count-1)+"건을 확인해 보세요.":""): "화면이 멈췄다가 돌아오면 상단의 멈춤 기록을 누르세요. 앞뒤 30초를 기록합니다.");
 }
 void Internet(){
  var p=Block();Heading(p,"인터넷이 언제 느려졌나요?","최근 10분 이내");
  Label(p,"netHeadline",15,ink,true);Label(p,"netWhy",13,dim);
  var line=Row(p);line.Children.Add(T("공유기    ",13,palette[2],true));line.Children.Add(T("외부 인터넷    ",13,palette[3],true));line.Children.Add(T("최근 60초  ·  응답 시간(ms)  ·  그래프를 누르면 그 순간을 확인합니다.",12,dim));
  var chart=new Scope(samples,true,B(edge),B(dim),B(palette[2]),B(palette[3])){Height=125,Cursor=System.Windows.Input.Cursors.Hand};
  chart.MouseLeftButtonDown+=(s,e)=>{
   if(samples.Count==0)return;
   var time=samples.Last().at.AddSeconds(-60*(1-Math.Max(0,Math.Min(1,(e.GetPosition(chart).X-34)/(chart.ActualWidth-40)))));
   var nearest=samples.OrderBy(x=>Math.Abs((x.at-time).TotalSeconds)).First();
   Set("point",Math.Abs((nearest.at-time).TotalSeconds)>1.2?"이 시각에는 측정값이 없어요.":nearest.at.ToString("HH:mm:ss")+"    "+Guide.Snapshot(nearest));
  };
  graphs.Add(chart);p.Children.Add(chart);Label(p,"point",13,accent).Text="응답 시간은 신호가 되돌아오는 시간입니다. 1,000ms는 1초예요.";
  p=Block();Heading(p,"응답이 갑자기 늦어진 시각","대상별 최근 8건");
  Label(p,"detailEvent",13,accent);eventList=new StackPanel();p.Children.Add(eventList);
  Btn(Row(p),"선택한 지연 해결 순서",()=>StartWizard(route));
  Note(p,"평소 값은 직전 최대 20회 성공 응답의 중앙값입니다. 1.5배를 넘고 공유기 25ms, 외부 65ms, 서버 100ms보다 더 늘었을 때 표시합니다. 같은 시각의 여러 대상은 각각 셉니다.");
  p=Block();Heading(p,"연결 위치별 확인");Label(p,"connectionCheck");Label(p,"signalInfo",12,dim);
  var r=Row(p);Btn(r,"공유기 확인 방법",()=>StartWizard(4));Btn(r,"회선 확인 방법",()=>StartWizard(5));Btn(r,"상세 수치",()=>Mode(false,1));
 }
 void NetBrief(Sample a){
  var last=samples.LastOrDefault(s=>s.web!=-1);
  string info=a.link==""?"공유기 연결을 확인하세요.":!online?"통신 검사가 꺼져 있어요.":last==null?"첫 응답을 기다리고 있어요.":last.web<0?"외부 응답을 확인하지 못했어요.":"외부 응답 "+last.web+" ms    ·    공유기 "+Diagnosis.Ms(last.gw);
  Set("netHeadline",info);
  Set("netWhy",last==null?"통신 시작으로 공유기와 외부 인터넷, 게임 서버를 비교하세요.":episodes.Count>0?"평소보다 응답이 늦어진 때가 "+Guide.Times(episodes)+"번 있어요   ·   최근 "+episodes[0].start.ToString("HH:mm:ss")+"  "+Guide.Names[episodes[0].target]+" "+episodes[0].peak+" ms":"이번 구간에 감지한 급등 없음   ·   외부 응답 성공 "+samples.Count(s=>s.web>=0)+" / "+samples.Count(s=>s.web!=-1)+"회");
  if(page!=1)return;
  Set("connectionCheck",last==null?"통신 검사 전":Summary()+"\n공유기부터 느리면 집 안 연결을, 외부 두 곳만 느리면 회선을 먼저 확인하세요.");
  Set("signalInfo",Link(a)+"\n"+sensors.wdetail);
  Plot();if(eventDraw==computed)return;eventDraw=computed;
  string key=string.Join("|",episodes.Take(8).Select(x=>x.start.Ticks+"-"+x.target+"-"+x.count));
  if((string)eventList.Tag==key)return;eventList.Tag=key;eventList.Children.Clear();
  if(episodes.Count==0){route=9;eventList.Children.Add(T("아직 감지한 급등이 없어요. 무응답은 급등으로 세지 않습니다.",13,dim));Set("detailEvent","");return;}
  ShowEpisode(episodes[0]);
  foreach(var ev in episodes.Take(8)){
   var row=Line(eventList,75,-1,-1.4,76,82);
   Cell(row,0,ev.start.ToString("HH:mm:ss"));Cell(row,1,Guide.Names[ev.target]);Cell(row,2,ev.normal+" → "+ev.peak+" ms",true,null,warn,13,true);Cell(row,3,ev.Duration,true);
   var b=Btn(row,"상세",()=>ShowEpisode(ev));Grid.SetColumn(b,4);
  }
 }
 int route=9;
 void ShowEpisode(Episode e){
  route=Guide.Route(e);
  Set("detailEvent",e.atPeak.at.ToString("HH:mm:ss")+"   최고 지연 시점   ·   "+Guide.Snapshot(e.atPeak)+"\n"+(route==9?"응답 한 곳만으로는 원인을 구분하기 어려워요.":Guide.Topics[route]+" 구간을 먼저 확인하세요."));
 }
 void Symptoms(){
  var p=Block();Heading(p,"어떻게 끊기나요?");
  var c=new ComboBox{ItemsSource=symptoms,SelectedIndex=symptom,Height=32,FontSize=14,VerticalContentAlignment=VerticalAlignment.Center};
  p.Children.Add(c);var desc=Label(p,"symptom",13,dim);desc.Margin=new Thickness(0,7,0,5);
  Action update=()=>{symptom=c.SelectedIndex;desc.Text=Guide.Steps[focus[symptom]][0];};
  c.SelectionChanged+=(s,e)=>update();update();var r=Row(p);
  Btn(r,"증상별 해결 순서",()=>StartWizard(focus[symptom]),true);Btn(r,"60초 검사",Scan);
  Label(p,"lastMark",13,accent);
 }
 void ScanPage(){
  var p=Section("같은 작업으로 두 번 검사하세요","scanText","먼저 60초간 검사하고 한 가지 설정만 바꾼 뒤 다시 검사하세요. 검사 뒤에도 통신은 계속됩니다.");
  Btn(Row(p),"60초 종합 검사",Scan,true);
  p=Block();Heading(p,"변경 전후 비교","이 앱을 연 뒤 완료한 최근 두 검사");
  Label(p,"compareTime",12,dim);Header(p,new[]{"항목","이전","최근","변화"},-1.65,-1,-1,-1);
  string[] names={"평균 CPU","평균 메모리","외부 평균 응답","외부 무응답·오류","응답이 늦어진 횟수"};
  for(int i=0;i<5;i++){
   var g=Line(p,-1.65,-1,-1,-1);Cell(g,0,names[i]);for(int j=0;j<3;j++)Cell(g,j+1,"—",true,"delta"+i+j,j==2?accent:ink);
  }
  Label(p,"compareHint",13,dim);var r=Row(p);
  Btn(r,"기존 기록 비교",()=>ShowPage(7));Btn(r,"최적화 도구",()=>ShowPage(4));
 }
 static double Mean(IEnumerable<double> values){return values.Where(x=>x>=0).DefaultIfEmpty(-1).Average();}
 static double[] ValuesFor(List<Sample> a){
  if(a==null)return new[]{-1d,-1,-1,-1,-1};
  bool net=a.Any(x=>x.web!=-1);
  return new[]{Mean(a.Select(x=>x.cpu)),Mean(a.Select(x=>x.ram)),Mean(a.Select(x=>(double)x.web)),net?a.Count(x=>x.web<-1):-1,net?Guide.Times(Guide.Events(a)):-1};
 }
 void Deltas(){
  Set("scanText",scanning?"검사 중  ·  "+Math.Max(0,(int)(scanEnd-DateTime.Now).TotalSeconds)+"초 남음":afterScan==null?"첫 검사 전입니다.":"검사 완료  ·  최근 결과는 아래에서 확인하세요.");
  var p=labels["compareTime"];if(p.Tag==afterScan&&afterScan!=null)return;p.Tag=afterScan;
  Set("compareTime",afterScan==null?"완료된 검사가 없습니다.":(beforeScan==null?"첫 검사   ":beforeScan[0].at.ToString("HH:mm:ss")+" → ")+afterScan[0].at.ToString("HH:mm:ss")+"   ·   "+afterScan.Last().wifi);
  var u=ValuesFor(beforeScan);var v=ValuesFor(afterScan);
  for(int i=0;i<5;i++){
   string unit=i<2?"%":i==2?" ms":"회";string fmt=i<3?"F1":"F0";
   Set("delta"+i+"0",u[i]<0?"—":u[i].ToString(fmt)+unit);Set("delta"+i+"1",v[i]<0?"—":v[i].ToString(fmt)+unit);
   double d=v[i]-u[i];Set("delta"+i+"2",u[i]<0||v[i]<0?"—":(d>0?"+":"")+d.ToString(fmt)+(i<2?"%p":unit));
  }
  Set("compareHint",beforeScan==null?"검사를 두 번 완료하면 차이를 표시합니다.":  "외부 응답 시간은 짧을수록 좋습니다. Cloudflare에 시도한 횟수 "+beforeScan.Count(x=>x.web!=-1)+" → "+afterScan.Count(x=>x.web!=-1)+"회. 게임 장면과 연결 환경이 다르면 직접 비교하기 어렵습니다.");
 }

 void Wizard(){
  var p=stepPanel;p.Children.Clear();Heading(p,Guide.Topics[topic]+" 확인하기",(stage+1)+" / 3 단계");
  p.Children.Add(T(Guide.Steps[topic][stage],15,ink,true));
  var r=Row(p);
  if(stage>0)Btn(r,"이전",()=>{stage--;chosenTopic=true;Wizard();});
  if(topic<4||topic==7)Btn(r,"최적화 도구",()=>ShowPage(4));
  else if(topic==6)Btn(r,"게임 진단",()=>ShowPage(2));
  else if(topic==8)Btn(r,"검사 기록",()=>ShowPage(7));
  else Btn(r,"인터넷 검사",()=>ShowPage(1));
  if(stage<2)Btn(r,"다음 단계",()=>{stage++;chosenTopic=true;Wizard();},true);else Btn(r,"다시 검사",Scan,true);
  Btn(r,"전후 비교",()=>ShowPage(5));
 }
 void Problems(){
  Set("overview",scanning?"검사가 끝나면 결과가 갱신됩니다.":(clues.Count==0?NoIssue():clues.Count+"가지 확인할 항목이 있어요.")+"    "+samples.First().at.ToString("HH:mm:ss")+" – "+samples.Last().at.ToString("HH:mm:ss"));
  var key=string.Join("|",clues.Select(x=>x.title));if(!chosenTopic){
   int next=clues.Count==0?8:clues[0].area;
   if(next!=topic){topic=next;stage=0;Wizard();}
  }
  if(key!=problemKey||clues.Count==0&&problemList.Children.Count>0){
   problemKey=key;problemList.Children.Clear();int index=0;
   foreach(var f in clues){
    var p=Block(problemList);Heading(p,f.title);Label(p,"clue"+index++);var r=Row(p);
    Btn(r,"해결 순서",()=>StartWizard(f.area),true);
    if(f.area==4||f.area==5||f.area==9)Btn(r,"지연 기록",()=>ShowPage(1));
    if(f.area==0||f.area==1||f.area==3)Btn(r,"많이 쓰는 앱",()=>Mode(false,4));
   }
  }
  for(int i=0;i<clues.Count;i++)Set("clue"+i,clues[i].why);
 }
 int historyRequest;
 async void LoadHistory(){
  int request=++historyRequest,epoch=guideEpoch;
  try{
   var files=await Task.Run(()=>new DirectoryInfo(folder).GetFiles("*.csv").Where(f=>f.Name.StartsWith("멈춤_")||f.Name.StartsWith("종합_")).OrderByDescending(f=>f.LastWriteTime).Take(8).ToArray());
   if(request!=historyRequest||epoch!=guideEpoch)return;
   fileRows.Children.Clear();
   if(files.Length==0)fileRows.Children.Add(T("종합 검사 또는 멈춤 기록을 저장하면 여기에서 확인할 수 있습니다.",13,dim));
   foreach(var f in files){
    var g=Line(fileRows,-1,135,98);Cell(g,0,f.LastWriteTime.ToString("yyyy.MM.dd   HH:mm:ss"));Cell(g,1,f.Name.StartsWith("멈춤")?"멈춤 기록":"종합 검사");
    var b=Btn(g,"내용 보기",()=>ViewFile(f,epoch));Grid.SetColumn(b,2);
   }
  }catch{Set("fileDetail","기록 폴더에 접근할 수 없습니다. 저장 권한을 확인하세요.");}
 }
 int fileRequest;
 async void ViewFile(FileInfo file,int epoch){
  int token=++fileRequest;
  try{
   var a=await Task.Run(()=>Guide.Read(file.FullName));if(epoch!=guideEpoch||token!=fileRequest)return;
   if(a.Count==0)throw new IOException();
   var eventsInFile=Guide.Events(a);
   Set("fileDetail",file.LastWriteTime.ToString("MM.dd HH:mm:ss")+"    "+a.Count+"개 표본   ·   대상별 지연 급등 "+eventsInFile.Count+"건\n"+Guide.AtMark(a)+"\n"+string.Join("\n",eventsInFile.Take(4).Select(x=>x.start.ToString("HH:mm:ss")+"   "+Guide.Names[x.target]+"   "+x.normal+" → "+x.peak+" ms")));
  }catch{Set("fileDetail","기록을 읽을 수 없어요. 파일이 이동됐거나 기존 CSV 형식과 다를 수 있습니다.");}
 }
 void RefreshEasy(){
  if(page==8)return;
  if(page==7){Set("history",events.Count==0?"이번 실행에 저장한 기록이 없습니다.":string.Join("\n",events.Take(6)));return;}
  if(page==5){Deltas();return;}
  if(page==4){UpdateTools();return;}
  if(page==3)Specs();
  if(samples.Count==0)return;
  var a=samples.Last();
  if(page==3){Set("ramInfo",a.ram<0?"메모리 조회 불가":string.Format("메모리 {0:F1} GB 중 현재 {1:F1} GB를 더 쓸 수 있어요.",a.total,a.free));return;}
  if(page==2){
   Set("capture",(registered?"Ctrl + Alt + F8":"상단 멈춤 기록 버튼 사용")+"    "+(clip.Count>0?stopClip.ToString("HH:mm:ss")+"까지 기록 중":"표시 대기 중"));
   Set("game",game==""?"Java나 게임을 찾지 못했어요. 게임을 실행하거나 프로세스 이름을 입력하세요.":game);
   Set("server",host+":"+port+"  ·  "+response+"\n"+Stats(3));Set("lastMark",Guide.AtMark(samples));return;
  }
  if(lastAnalysis!=a||computed!=netVersion){
   if(computed!=netVersion||lastAnalysis==null||samples.Count>570)episodes=Guide.Events(samples);
   computed=netVersion;lastAnalysis=a;clues=Guide.Analyze(samples,episodes,sensors.space);
  }
  if(page==0)RefreshHome(a);
  if(page==0||page==1)NetBrief(a);
  if(page==6)Problems();
 }
}
