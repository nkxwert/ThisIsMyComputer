using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

partial class Doctor:Window {
 static readonly string[] pages={"대시보드","네트워크","게임 진단","하드웨어","프로세스","Windows","문제 해결","기록 및 보고서"};
 static readonly string[] icons={"\uE80F","\uE701","\uE7FC","\uE950","\uE9D9","\uE770","\uE90F","\uE8A5"};
 static readonly string[] hw={"프로세서","메모리","그래픽 장치","디스크"};
 static readonly string[] units={"CPU","RAM","GPU","Disk"};
 static readonly string[] hints={"CPU는 프로그램의 명령을 처리합니다. 전체 논리 코어 기준 사용률입니다.","RAM은 실행 중인 앱의 임시 작업 공간입니다. 여유 공간이 적으면 디스크 접근이 늘 수 있습니다.","GPU는 게임과 영상의 그래픽을 처리합니다. 가장 바쁜 엔진의 부하입니다.","저장 장치가 읽기나 쓰기로 바쁜 시간의 비율입니다."};
 static readonly string[] targets={"공유기","Cloudflare","Google","서버 TCP"};
 static readonly string[] netTips={"이 PC에서 공유기까지의 응답 시간","1.1.1.1  ·  외부 인터넷 응답","8.8.8.8  ·  외부 인터넷 응답","지정한 게임 서버의 TCP 연결 시간입니다. DNS 조회가 포함됩니다."};
 bool light;
 string ink,dim,bg,surface,rail,edge,accent,good,warn,danger,selected,subtle;
 string[] palette;
 const string unavailable="조회 불가";
 static Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
 static SolidColorBrush B(string s){
  SolidColorBrush b;if(!brushes.TryGetValue(s,out b)){b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));b.Freeze();brushes.Add(s,b);}return b;
 }
 void Palette(){
  ink=light?"#18202B":"#EFF2F7";dim=light?"#535F70":"#A5AFBD";bg=light?"#F5F6F8":"#15171B";
  surface=light?"#FFFFFF":"#1E2127";rail=light?"#EDF0F4":"#191C21";edge=light?"#D9DFE7":"#333841";
  accent=light?"#1E5CC4":"#76A8FF";good=light?"#09745F":"#53CDB1";warn=light?"#92540B":"#F0B660";danger=light?"#B92338":"#FF8591";
  selected=light?"#D8E6FE":"#243653";subtle=light?"#F1F4F8":"#242931";palette=new[]{accent,good,light?"#7356A9":"#B0A0E8",warn};
 }
 int page=-1;
 TextBlock title,notice,live;
 TextBox input,gameInput;
 Button toggle;
 List<Button> nav=new List<Button>();
 StackPanel body;
 ScrollViewer scroll;
 Dictionary<string,TextBlock> labels=new Dictionary<string,TextBlock>();
 Dictionary<int,StackPanel> cache=new Dictionary<int,StackPanel>();
 Dictionary<int,double> offsets=new Dictionary<int,double>();
 BitmapFrame logo;
 static ControlTemplate template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Grid><Border Background='{TemplateBinding Background}' CornerRadius='5' BorderThickness='{TemplateBinding BorderThickness}' BorderBrush='{TemplateBinding BorderBrush}' Padding='{TemplateBinding Padding}'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Border><Border Name='over' Background='#5076A8FF' CornerRadius='5' Opacity='0' IsHitTestVisible='False'/><Border Name='ring' BorderBrush='#669EFF' BorderThickness='1' CornerRadius='5' Opacity='0' IsHitTestVisible='False'/></Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='over' Property='Opacity' Value='0.47'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='over' Property='Opacity' Value='1'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='ring' Property='Opacity' Value='1'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 TextBlock T(string s,double sz=13,string color=null,bool bold=false){
  return new TextBlock{Text=s,FontSize=sz,Foreground=B(color??ink),VerticalAlignment=VerticalAlignment.Center,
   FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,LineHeight=Math.Ceiling(sz*1.49)};
 }
 TextBlock Label(Panel p,string id,double size=13,string color=null,bool strong=false){
  var t=T("—",size,color,strong);labels[id]=t;p.Children.Add(t);return t;
 }
 void Set(string id,string s){
  TextBlock t;if(labels.TryGetValue(id,out t)&&t.Text!=s)t.Text=s;
 }
 Button Btn(Panel p,string text,Action click,bool primary=false){
  var b=new Button{Content=text,Height=33,HorizontalContentAlignment=HorizontalAlignment.Center,FontSize=13,FontWeight=FontWeights.SemiBold,
   BorderThickness=new Thickness(primary?0:1),BorderBrush=B(edge),Background=B(primary?"#215FD3":surface),Foreground=B(primary?"#FFFFFF":ink),
   Padding=new Thickness(12,0,12,0),Margin=new Thickness(3,2,3,2),Template=template,Cursor=Cursors.Hand};
  b.Click+=(s,e)=>click();p.Children.Add(b);return b;
 }
 static StackPanel Row(Panel p){
  var r=new StackPanel{Orientation=Orientation.Horizontal};p.Children.Add(r);return r;
 }
 StackPanel Block(Panel p=null){
  var x=new StackPanel();(p??body).Children.Add(new Border{Child=x,Background=B(surface),BorderBrush=B(edge),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Padding=new Thickness(14,9,14,9),Margin=new Thickness(0,0,0,12)});return x;
 }
 DockPanel Heading(Panel p,string text,string caption=""){
  var d=new DockPanel{Margin=new Thickness(0,0,0,6)};p.Children.Add(d);
  var small=T(caption,12,dim);DockPanel.SetDock(small,Dock.Right);d.Children.Add(small);d.Children.Add(T(text,15,ink,true));return d;
 }
 StackPanel Section(string name,string key,string help=""){
  var p=Block();Heading(p,name);Label(p,key);if(help!="")Note(p,help);return p;
 }
 void Note(Panel p,string s){var t=T(s,12,dim);t.Margin=new Thickness(0,6,0,2);p.Children.Add(t);}
 TextBox Field(Panel p,string val){
  var t=new TextBox{Text=val,Height=33,Width=216,MaxLength=240,Background=B(bg),Foreground=B(ink),CaretBrush=B(ink),BorderBrush=B(edge),FontSize=13,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(8,0,8,0),Margin=new Thickness(0,2,6,2)};p.Children.Add(t);return t;
 }
 public Doctor(){
  using(var stream=typeof(Doctor).Assembly.GetManifestResourceStream("Doctor.ico")){
   var dec=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   logo=dec.Frames.First(f=>f.PixelWidth==64);logo.Freeze();Icon=logo;
  }
  Title="이게내컴퓨터다";Width=Math.Min(1136,SystemParameters.WorkArea.Width);Height=Math.Min(804,SystemParameters.WorkArea.Height);
  MinHeight=Math.Min(440,SystemParameters.WorkArea.Height);MinWidth=Math.Min(804,SystemParameters.WorkArea.Width);
  FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  BuildShell(0);
  SourceInitialized+=(s,e)=>Hotkey();Closed+=(s,e)=>Finish();
  StateChanged+=(s,e)=>{if(WindowState==WindowState.Minimized)return;if(page==7){LoadFiles();if(basic)LoadHistory();}if(pendingResult){pendingResult=false;ShowPage(6);}else RefreshUI();};
 }
 void BuildShell(int id){
  string message=notice==null?"PC 측정 중   ·   통신 시작 또는 종합 검사를 누르면 외부 응답 시간을 측정합니다.":notice.Text;
  ResetGuideView();Palette();labels.Clear();cache.Clear();nav.Clear();page=-1;graphs.Clear();processRows.Clear();lastProcesses=null;bars.Clear();lastHardware=null;lastOS=null;lastAdvice=null;
  Background=B(bg);
  var root=new DockPanel{Background=B(bg)};Content=root;
  var side=new DockPanel{Width=166,Background=B(rail)};DockPanel.SetDock(side,Dock.Left);root.Children.Add(side);
  var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(12,16,0,20)};DockPanel.SetDock(brand,Dock.Top);side.Children.Add(brand);
  brand.Children.Add(new Image{Source=logo,Width=30,Height=30,Margin=new Thickness(0,0,7,0)});brand.Children.Add(T(Title,15,ink,true));
  var foot=new StackPanel{Margin=new Thickness(8,4,8,10)};DockPanel.SetDock(foot,Dock.Bottom);side.Children.Add(foot);
  Btn(foot,basic?"전문가 모드":"기본 모드",()=>Mode(!basic,0),true);
  Btn(foot,light?"어두운 테마":"밝은 테마",()=>{light=!light;BuildShell(page);});
  var menu=new StackPanel{Margin=new Thickness(6,0,6,0)};
  side.Children.Add(new ScrollViewer{Content=menu,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  var titles=basic?easyPages:pages;
  for(int i=0;i<titles.Length;i++){
   int ix=i;
   if(i==3||i==6)menu.Children.Add(new Border{Height=1,Background=B(edge),Margin=new Thickness(8,8,8,8)});
   var b=Btn(menu,titles[i],()=>ShowPage(ix));nav.Add(b);b.Height=34;b.Margin=new Thickness(1,1,1,1);b.BorderThickness=new Thickness(0);b.HorizontalContentAlignment=HorizontalAlignment.Left;
   var r=new StackPanel{Orientation=Orientation.Horizontal};var icon=T(basic?easyIcons[i]:icons[i],15);icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.Width=28;r.Children.Add(icon);r.Children.Add(T(titles[i],13));b.Content=r;
   System.Windows.Automation.AutomationProperties.SetName(b,titles[i]);
  }
  var main=new DockPanel{Margin=new Thickness(18,12,14,6)};root.Children.Add(main);
  var topbar=new DockPanel{Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(topbar,Dock.Top);main.Children.Add(topbar);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(buttons,Dock.Right);topbar.Children.Add(buttons);
  Btn(buttons,"멈춤 기록",()=>Mark("수동 표시")).ToolTip="Ctrl + Alt + F8   ·   전후 30초 기록";
  toggle=Btn(buttons,online?"통신 중지":"통신 시작",()=>{Switch(!online);RefreshUI();});toggle.ToolTip="공유기, 1.1.1.1, 8.8.8.8과 지정한 게임 서버에 연결합니다.";
  Btn(buttons,"종합 검사",Scan,true).ToolTip="60초간 PC와 외부 통신을 측정하고 보고서를 저장합니다.";
  title=T("",20,ink,true);topbar.Children.Add(title);
  var status=new DockPanel{Margin=new Thickness(0,5,0,3)};DockPanel.SetDock(status,Dock.Bottom);main.Children.Add(status);
  live=T("PC 측정 중",12,good,true);live.Margin=new Thickness(0,0,14,0);status.Children.Add(live);
  notice=T(message,12,dim);status.Children.Add(notice);
  scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(0,0,4,0)};main.Children.Add(scroll);
  ShowPage(id);
 }
 void ShowPage(int id){
  if(page>=0)offsets[page]=scroll.VerticalOffset;
  bool animate=page>=0&&page!=id&&IsVisible&&WindowState!=WindowState.Minimized&&SystemParameters.ClientAreaAnimation;
  page=id;title.Text=(basic?easyPages:pages)[id];
  for(int i=0;i<nav.Count;i++){
   nav[i].Background=B(i==id?selected:rail);
   foreach(TextBlock t in ((StackPanel)nav[i].Content).Children)t.Foreground=B(i==id?accent:ink);
  }
  if(!cache.TryGetValue(id,out body)){
   body=new StackPanel();cache[id]=body;
   if(basic)EasyPage(id);else switch(id){
    case 0:Dashboard();break;
    case 1:Network();break;
    case 2:Game();break;
    case 3:hardwarePanel=Block();Section("실시간 부하","memory","CPU 온도와 SSD 잔여 수명은 수집하지 않습니다.");Btn(Row(body),"장치 관리자",()=>Open("devmgmt.msc"));break;
    case 4:ProcessesView();break;
    case 5:WindowsView();break;
    case 6:advicePanel=new StackPanel();body.Children.Add(advicePanel);Section("측정 범위","scope","부하가 높아도 고장으로 단정할 수 없습니다. 같은 작업에서 반복되는지 확인하세요.");
     var row=Row(body);Btn(row,"작업 관리자",()=>Open("taskmgr.exe"));Btn(row,"Windows 업데이트",()=>Open("ms-settings:windowsupdate"));Btn(row,"전원 설정",()=>Open("ms-settings:powersleep"));break;
    case 7:History();break;
   }
  }
  scroll.Content=body;scroll.ScrollToVerticalOffset(offsets.ContainsKey(id)?offsets[id]:0);
  if(animate)body.BeginAnimation(OpacityProperty,new DoubleAnimation(.82,1,TimeSpan.FromMilliseconds(125)){FillBehavior=FillBehavior.Stop});
  if(id==4&&basic)PowerInfo();
  if(id==7&&IsLoaded){LoadFiles();if(basic)LoadHistory();}
  RefreshUI();
 }
 void Open(string name){try{Process.Start(new ProcessStartInfo(name){UseShellExecute=true});}catch{notice.Text="열 수 없습니다. 설치 여부와 Windows 접근 권한을 확인하세요.";}}

 Grid Line(Panel p,params double[] columns){
  var r=new Grid{MinHeight=32};p.Children.Add(r);
  foreach(double v in columns)r.ColumnDefinitions.Add(new ColumnDefinition{Width=v<0?new GridLength(-v,GridUnitType.Star):new GridLength(v)});
  return r;
 }
 TextBlock Cell(Grid row,int col,string s,bool right=false,string id=null,string color=null,double sz=13,bool bold=false){
  var t=T(s,sz,color,bold);t.Margin=new Thickness(3,2,3,2);Grid.SetColumn(t,col);row.Children.Add(t);
  if(right){t.TextAlignment=TextAlignment.Right;System.Windows.Documents.Typography.SetNumeralAlignment(t,FontNumeralAlignment.Tabular);}
  if(id!=null)labels[id]=t;return t;
 }
 void Header(Panel p,string[] names,params double[] widths){
  var g=Line(p,widths);g.Background=B(subtle);g.MinHeight=28;
  for(int i=0;i<names.Length;i++)Cell(g,i,names[i],i>0,null,dim,12,true);
 }
 void Rule(Panel p){p.Children.Add(new Border{Height=1,Background=B(edge)});}
 void Pair(Panel p,string name,string text){
  Rule(p);var g=Line(p,182,-1);Cell(g,0,name,false,null,dim);Cell(g,1,text);
 }
 readonly List<Border> bars=new List<Border>();
 readonly List<Scope> graphs=new List<Scope>();
 void Dashboard(){
  var p=Block();
  var d=Heading(p,"시스템 사용률");d.LastChildFill=false;var range=Label(d,"interval",12,dim);DockPanel.SetDock(range,Dock.Right);
  double[] w={108,-1.4,-1,-1,-1,-1,105};
  Header(p,new[]{"항목","","현재","평균","최저","최고","세부 정보"},w);
  for(int i=0;i<4;i++){
   var g=Line(p,w);g.MinHeight=38;g.ToolTip=hints[i];
   Cell(g,0,hw[i]+"  "+units[i],false,null,ink,13,true);
   var bar=new Border{Background=B(palette[i]),CornerRadius=new CornerRadius(2),RenderTransform=new ScaleTransform(0,1)};
   var track=new Border{Background=B(edge),CornerRadius=new CornerRadius(2),Height=6,Child=bar,Margin=new Thickness(4,0,12,0)};
   bars.Add(bar);Grid.SetColumn(track,1);g.Children.Add(track);
   for(int j=0;j<4;j++)Cell(g,j+2,"—",true,"m"+i+j,j==0?palette[i]:ink,j==0?17:13,j==0);
   Cell(g,6,"—",true,"detail"+i,dim,12);
   if(i!=3)Rule(p);
  }
  var plots=Line(body,-1,-1);
  for(int i=0;i<2;i++){
   var slot=new StackPanel{Margin=i==0?new Thickness(0,0,6,0):new Thickness(6,0,0,0)};Grid.SetColumn(slot,i);plots.Children.Add(slot);
   var block=Block(slot);Heading(block,i==0?"사용률  (%)":"응답 시간  (ms)","최근 60초");
   var legend=Row(block);
   for(int k=0;k<2;k++){
    var color=i==0?palette[k]:palette[k+2];
    legend.Children.Add(new Border{Width=12,Height=3,Background=B(color),Margin=new Thickness(0,0,5,0)});
    legend.Children.Add(T((i==0?units[k]:targets[k])+"    ",12,dim));
   }
   var graph=new Scope(samples,i==1,B(edge),B(dim),B(palette[i*2]),B(palette[i*2+1])){Height=111};graphs.Add(graph);block.Children.Add(graph);
  }
  p=Block();Heading(p,"네트워크");Label(p,"network",13,ink,true);Label(p,"connection",12,dim);
  p=Block();var wrap=new DockPanel();p.Children.Add(wrap);
  var go=Btn(wrap,"전체 보기",()=>ShowPage(6));DockPanel.SetDock(go,Dock.Right);
  var l=new StackPanel();wrap.Children.Add(l);Label(l,"priority",14,accent,true);Label(l,"first");
 }
 void Network(){
  var p=Block();Heading(p,"구간별 응답 시간","단위  ms");Label(p,"netTime",12,dim).Margin=new Thickness(0,0,0,8);
  double[] w={-1.65,-1,-1,-1,-1,-1,-1,-1.25};
  Header(p,new[]{"대상","최근","평균","최저","최고","P95","변동","성공 / 시도"},w);
  for(int i=0;i<4;i++){
   var g=Line(p,w);g.MinHeight=39;g.ToolTip=netTips[i];Cell(g,0,targets[i],false,null,ink,13,true);
   for(int j=0;j<7;j++){var t=Cell(g,j+1,"—",true,"n"+i+j,j==0?accent:ink,13,j==0);
    if(j==5)t.ToolTip="지터는 연속된 성공 응답 시간 차이의 절댓값 평균입니다.";
    if(j==4)t.ToolTip="성공한 응답 중 95%가 이 시간 이내에 도착했습니다.";}
   Rule(p);
  }
  Label(p,"loss",12,dim);Note(p,"P95는 응답의 95%가 도착한 시간입니다. 변동이 크면 지연이 불규칙합니다. 무응답만으로 게임 패킷 손실을 단정할 수 없습니다.");
  Section("연결 및 무선 신호","wifi","IPv4 게이트웨이가 있는 첫 활성 어댑터 기준입니다. VPN 사용 시 실제 경로와 다를 수 있습니다.");
  Section("측정 대상","endpoints","외부 검사는 통신 시작 또는 종합 검사로 켭니다. TCP는 DNS 조회를 포함하며 게임 안에서의 핑과 다릅니다.");
  Btn(Row(body),"Wi-Fi 설정",()=>Open("ms-settings:network-wifi"));
 }
 void Game(){
  var p=Section("멈춤 기록","capture");Note(p,"화면이 다시 움직이면 바로 표시하고 30초 더 실행하세요. 표시 전후 30초가 저장됩니다. 실행 직후나 구간 변경, 종료 시 짧아질 수 있습니다.");
  Btn(Row(p),"기록 확인",()=>ShowPage(7));
  p=Section("게임 및 Java 프로세스","game","표시된 메모리는 프로세스 작업 집합입니다. Minecraft와 Java를 자동 감지합니다.");
  var r=Row(p);gameInput=Field(r,custom);gameInput.ToolTip="추가할 프로세스 이름을 입력하세요.";
  Btn(r,"추가 감지 대상 적용",()=>{custom=Regex.Replace(gameInput.Text.Trim().ToLowerInvariant(),@"\.exe$","");notice.Text=custom==""?"추가 대상 해제":"추가 대상  ·  "+custom;});
  p=Section("Minecraft Java 서버","server","주소 또는 주소:포트  ·  기본 25565  ·  서버 목록 핑은 해당 서버로 직접 요청합니다. SRV 자동 검색은 지원하지 않습니다.");
  r=Row(p);input=Field(r,host+":"+port);Btn(r,"적용",()=>ApplyHost());Btn(r,"서버 목록 핑",TestServer,true);
 }
 StackPanel hardwarePanel,osPanel,advicePanel,processPanel;
 string lastHardware,lastOS,lastAdvice;
 void Specs(){
  if(lastHardware==sensors.hardware)return;
  lastHardware=sensors.hardware;var p=hardwarePanel;p.Children.Clear();Heading(p,"장치 사양");
  string key="기본 정보",val="";
  foreach(string raw in lastHardware.Split('\n')){
   string s=raw.Trim();if(s=="")continue;
   var m=Regex.Match(s,@"^(.+?)\s{3,}(.+)$");
   if(m.Success||s=="네트워크 드라이버"){
    if(val!="")Pair(p,key,val);
    key=m.Success?m.Groups[1].Value:s;val=m.Success?m.Groups[2].Value:"";
   }else val+=(val==""?"":"\n")+s;
  }
  if(val!="")Pair(p,key,val);
 }
 void WindowsView(){
  osPanel=new StackPanel();body.Children.Add(osPanel);
  var r=Row(body);Btn(r,"이벤트 뷰어",()=>Open("eventvwr.msc"));Btn(r,"시작 앱",()=>Open("ms-settings:startupapps"));Btn(r,"저장소",()=>Open("ms-settings:storagesense"));
 }
 void SystemInfo(){
  string s=sensors.hardware.Split('\n')[0]+"\n\n"+sensors.system;
  if(lastOS==s)return;lastOS=s;osPanel.Children.Clear();
  foreach(var part in s.Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries)){
   var lines=part.Trim().Split('\n');var p=Block(osPanel);Heading(p,lines[0]);
   foreach(string line in lines.Skip(1)){
    var m=Regex.Match(line,@"^(\d\d\.\d\d  \d\d:\d\d)    (.*)$");
    if(m.Success)Pair(p,m.Groups[1].Value,m.Groups[2].Value);
    else if(line!="")p.Children.Add(T(line));
   }
  }
 }
 void History(){
  var r=Row(body);r.Margin=new Thickness(0,0,0,10);
  Btn(r,"보고서 + CSV 저장",()=>{Save();LoadFiles();},true);Btn(r,"폴더 열기",()=>Open(folder));Btn(r,"새 측정 구간",()=>{Reset();LoadFiles();});
  var p=Section("최근 검사 비교","compare","공유기와 Cloudflare의 평균 / 최대 응답 시간입니다. 성공한 응답만 계산합니다.");
  Btn(Row(p),"비교 불러오기",()=>LoadFiles());
  Section("이번 실행의 주요 기록","history");
  Section("이 PC에 저장한 파일","files","장치와 실행 중인 프로그램 이름이 포함될 수 있습니다. 결과를 외부로 보내지 않습니다. 공유 전 내용을 확인하세요.");
 }
 int loadId;
 async void LoadFiles(){
  int id=++loadId;Set("compare","기록을 확인하고 있습니다.");
  try{
   string[] data=await Task.Run(()=>new[]{ReadComparisons(),string.Join("\n",new DirectoryInfo(folder).GetFiles().OrderByDescending(x=>x.LastWriteTime).Take(6).Select(x=>x.Name))});
   if(id!=loadId)return;comparisons=data[0];Set("compare",comparisons);Set("files",folder+"\n"+data[1]);
  }catch{if(id==loadId){Set("files",folder);Set("compare","기록을 열 수 없습니다. 폴더가 있는지, 읽기 권한이 있는지 확인하세요.");}}
 }
 sealed class ProcRow{public Grid row; public TextBlock name,cpu,ram; public int pid;}
 readonly List<ProcRow> processRows=new List<ProcRow>();
 object lastProcesses;int chosen=-1;bool byMemory;
 void ProcessesView(){
  var p=Block();Heading(p,"실행 중인 프로세스","약 3초마다 갱신");
  var r=Row(p);Btn(r,"CPU 순",()=>{byMemory=false;DrawProcesses();});Btn(r,"메모리 순",()=>{byMemory=true;DrawProcesses();});Btn(r,"작업 관리자",()=>Open("taskmgr.exe"));
  Header(p,new[]{"프로세스 이름","PID","CPU","메모리"},-1,82,96,112);processPanel=p;
  Label(p,"emptyProcesses",13,dim);Note(body,"상위 15개와 선택한 프로세스를 표시합니다. 권한이 없는 항목은 제외될 수 있습니다.");
 }
 void DrawProcesses(){
  var items=sensors.processList;lastProcesses=items;
  var ordered=byMemory?items.OrderByDescending(x=>x.Item2):items.OrderByDescending(x=>x.Item1).ThenByDescending(x=>x.Item2);
  var a=ordered.Take(15).ToList();var pin=items.FirstOrDefault(x=>x.Item4==chosen);
  if(pin!=null&&!a.Contains(pin))a.Add(pin);
  labels["emptyProcesses"].Visibility=a.Count==0?Visibility.Visible:Visibility.Collapsed;Set("emptyProcesses","조회 가능한 프로세스가 없습니다. 접근 권한을 확인하세요.");
  while(processRows.Count<a.Count){
   var g=Line(processPanel,-1,82,96,112);
   var entry=new ProcRow{row=g,name=Cell(g,0,""),cpu=Cell(g,2,"",true,null,accent),ram=Cell(g,3,"",true)};
   Cell(g,1,"",true,null,dim);processRows.Add(entry);
   g.MouseLeftButtonDown+=(s,e)=>{chosen=entry.pid;DrawProcesses();};g.Cursor=Cursors.Hand;
  }
  for(int i=0;i<processRows.Count;i++){
   var v=processRows[i];v.row.Visibility=i<a.Count?Visibility.Visible:Visibility.Collapsed;if(i>=a.Count)continue;
   var item=a[i];v.pid=item.Item4;v.name.Text=item.Item3;v.cpu.Text=item.Item1<0?"미측정":Pct(item.Item1);v.ram.Text=item.Item2+" MB";((TextBlock)v.row.Children[3]).Text=v.pid.ToString();
   v.row.Background=B(chosen==v.pid?selected:i%2==0?surface:subtle);
  }
 }

 static string Pct(double v){return v<0?unavailable:v.ToString("F1")+"%";}
 void Metrics(Sample a){
  var counters=new List<Sample>();int prevId=0;foreach(var row in samples)if(row.counterId>0&&row.counterId!=prevId){prevId=row.counterId;counters.Add(row);}
  for(int i=0;i<4;i++){
   Func<Sample,double> get=x=>i==0?x.cpu:i==1?x.ram:i==2?x.gpu:x.disk;
   var arr=(i<2?samples:counters).Select(get).Where(v=>v>=0).ToArray();
   double now=get(a);
   labels["m"+i+"0"].FontSize=now<0?12:17;Set("m"+i+"0",Pct(now));Set("m"+i+"1",arr.Length>0?Pct(arr.Average()):"—");Set("m"+i+"2",arr.Length>0?Pct(arr.Min()):"—");Set("m"+i+"3",arr.Length>0?Pct(arr.Max()):"—");
   ((ScaleTransform)bars[i].RenderTransform).ScaleX=Math.Max(0,Math.Min(1,now/100));
  }
  Set("detail0",Environment.ProcessorCount+" 논리 코어");Set("detail1",a.ram<0?unavailable:a.free.ToString("F1")+" GB 여유");
  Set("detail2","최대 엔진");Set("detail3",a.delay<0?"활성 시간":a.delay.ToString("F2")+" ms");
 }
 void NetStats(){
  for(int i=0;i<4;i++){
   var all=samples.Select(x=>i==0?x.gw:i==1?x.web:i==2?x.alt:x.mc).Where(z=>z!=-1).ToArray();
   var a=all.Where(x=>x>=0).ToArray();int n=a.Length;string k="n"+i;int v=all.Length>0?all.Last():-1;
   Set(k+"0",v<0?v==-1?"미측정":Diagnosis.Ms(v):v.ToString("F1"));
   Set(k+"1",n==0?"—":a.Average().ToString("F1"));Set(k+"2",n==0?"—":a.Min().ToString("F1"));Set(k+"3",n==0?"—":a.Max().ToString("F1"));
   Set(k+"4",n==0?"—":a.OrderBy(x=>x).ElementAt((int)Math.Ceiling(.95*n)-1).ToString("F1"));
   Set(k+"5",n<2?"—":a.Zip(a.Skip(1),(x,y)=>Math.Abs(x-y)).Average().ToString("F1"));Set(k+"6",n+" / "+all.Length);
   labels[k+"6"].ToolTip="무응답 "+all.Count(x=>x==-2)+"회   ·   오류 "+all.Count(x=>x==-3)+"회";
  }
  Set("loss","성공 / 시도 위에 마우스를 올리면 무응답과 오류 횟수가 표시됩니다.");
 }
 string Cause(string key){
  if(key.StartsWith("RAM"))return "여러 앱이 메모리를 동시에 사용하거나 한 앱의 작업 공간이 커졌을 수 있습니다.";
  if(key.StartsWith("CPU"))return "게임 처리량이나 백그라운드 작업이 늘었을 수 있습니다.";
  if(key.StartsWith("GPU"))return "높은 그래픽 설정이나 영상 처리 부하의 영향일 수 있습니다.";
  if(key.StartsWith("디스크"))return "동기화, 업데이트 또는 메모리 부족으로 디스크 접근이 늘 수 있습니다.";
  if(key.StartsWith("공유기 응답"))return "무선 간섭이나 공유기의 응답 처리 지연일 수 있습니다.";
  if(key.Contains("외부"))return "회선 혼잡이나 서버까지의 경로가 영향을 줄 수 있습니다.";
  if(key.Contains("응답 시간")||key.Contains("통신"))return "응답 차단, 연결 중단 또는 서버 지연일 수 있습니다.";
  if(key.Contains("게이트웨이"))return "IPv4 연결이 없거나 어댑터 정보를 읽지 못했을 수 있습니다.";
  if(key.Contains("수집"))return "절전 복귀나 시스템 부하가 영향을 줄 수 있습니다.";
  if(key.Contains("게임"))return "앱 내부 작업이나 PC 자원 부족의 영향일 수 있습니다.";
  return "추가 확인이 필요합니다.";
 }
 void Advice(List<string> issues){
  var signature=string.Join("\n",issues);if(signature==lastAdvice){for(int i=0;i<issues.Count;i++){var parts=issues[i].Split('|');if(parts.Length>1)Set("proof"+i,Evidence(parts[0].Trim()));}return;}lastAdvice=signature;
  advicePanel.Children.Clear();
  foreach(var s in issues){
   var p=Block(advicePanel);var fields=s.Split('|');
   if(fields.Length<2){Heading(p,"측정 안내");p.Children.Add(T(s));continue;}
   var key=fields[0].Trim();Heading(p,key);
   Pair(p,"측정 근거",Evidence(key));labels["proof"+(advicePanel.Children.Count-1)]=(TextBlock)((Grid)p.Children[2]).Children[1];Pair(p,"가능한 원인",Cause(key));Pair(p,"권장 조치",fields[1].Trim());
  }
 }
 string Evidence(string key){
  if(key.StartsWith("RAM"))return "90% 이상인 표본 "+samples.Count(x=>x.ram>=90)+"개 / 전체 "+samples.Count+"개";
  if(key.StartsWith("CPU"))return "90% 이상인 표본 "+samples.Count(x=>x.cpu>=90)+"개";
  if(key.StartsWith("GPU")||key.StartsWith("디스크"))return "95% 이상 독립 측정 "+samples.Where(x=>x.counterId>0&&(key.StartsWith("GPU")?x.gpu:x.disk)>=95).Select(x=>x.counterId).Distinct().Count()+"회";
  if(key.StartsWith("공유기 응답"))return "공유기 최대 "+samples.Max(x=>x.gw)+" ms";
  if(key.StartsWith("수집"))return "최장 수집 간격 "+samples.Max(x=>x.gap)+"초";
  if(key.StartsWith("시스템"))return "남은 공간 "+sensors.space.ToString("F1")+"%";
  if(key.Contains("외부")){
   var a=key.StartsWith("외부")?samples.Last(x=>x.mc>=150&&x.web>=0&&x.web<60&&x.alt>=0&&x.alt<60):samples.Last(x=>x.gw>=0&&x.gw<15&&x.web>=100&&x.alt>=100);
   return a.at.ToString("HH:mm:ss")+"   공유기 "+Diagnosis.Ms(a.gw)+"   Cloudflare "+Diagnosis.Ms(a.web)+"   Google "+Diagnosis.Ms(a.alt)+"   서버 "+Diagnosis.Ms(a.mc);
  }
  if(key.Contains("게이트웨이"))return "현재 활성 IPv4 게이트웨이를 찾지 못했습니다.";
  if(key.StartsWith("게임"))return "Windows에서 대상 창의 응답 지연을 감지했습니다.";
  int code=key.Contains("초과")?-2:-3;
  return "공유기 "+samples.Count(x=>x.gw==code)+"회  ·  Cloudflare "+samples.Count(x=>x.web==code)+"회  ·  Google "+samples.Count(x=>x.alt==code)+"회  ·  서버 "+samples.Count(x=>x.mc==code)+"회";
 }
 void Plot(){if((page==0||basic&&page==1)&&WindowState!=WindowState.Minimized)foreach(var g in graphs)g.InvalidateVisual();}
 void RefreshUI(){
  if(WindowState==WindowState.Minimized||closed)return;
  live.Text=scanning?"검사 "+Math.Max(0,(int)Math.Ceiling((scanEnd-DateTime.Now).TotalSeconds))+"초 남음":online?"PC + 통신 측정 중":"PC 측정 중";
  if(basic){RefreshEasy();return;}
  if(page==7){Set("history",events.Count==0?"아직 기록이 없습니다.":string.Join("\n",events.Take(6)));return;}
  if(page==3)Specs();if(page==5)SystemInfo();
  if(samples.Count==0)return;
  var a=samples.Last();var span=samples[0].at.ToString("HH:mm:ss")+" – "+a.at.ToString("HH:mm:ss");
  if(page==0){
   Metrics(a);Set("interval",span+"   ·   최대 10분");Set("network",Summary());Set("connection",Link(a));Plot();
   var s=Diagnosis.Findings(samples,sensors.space)[0].Split('|');
   Set("priority",s.Length==1?"측정 안내":s[0].Trim());Set("first",s.Last().Trim());labels["priority"].Foreground=B(s.Length>1?warn:accent);
  }else if(page==1){
   Set("netTime",(online?"측정 중":"통신 중지됨")+"    "+span+"  ·  최근 시도 기준");NetStats();Set("wifi",Link(a)+"\n"+sensors.wdetail);
   Set("endpoints","공유기  ·  1.1.1.1  ·  8.8.8.8  ·  "+host+":"+port);
  }else if(page==2){
   Set("capture",(registered?"Ctrl + Alt + F8":"상단 멈춤 기록 사용 · 단축키 미등록")+"   /   "+(clip.Count==0?"대기 중":stopClip.ToString("HH:mm:ss")+"까지 기록 중"));
   Set("game",game==""?"대상 프로세스를 찾지 못했습니다.":game);
   Set("server",host+":"+port+"   ·   "+response+"\n"+Stats(3));
  }else if(page==3)Set("memory","RAM  "+(a.ram<0?unavailable:string.Format("{0:F1} GB 중 {1:F1} GB 여유",a.total,a.free))+"    초당 페이지 읽기  "+(a.pages<0?unavailable:a.pages.ToString())+"\nCPU  "+Pct(a.cpu)+"    GPU  "+Pct(a.gpu)+"    디스크  "+Pct(a.disk));
  else if(page==4&&lastProcesses!=sensors.processList)DrawProcesses();
  else if(page==6){Advice(Diagnosis.Findings(samples,sensors.space));Set("scope",span+"    표본 "+samples.Count+"개    외부 통신 시도 "+samples.Count(x=>x.web!=-1)+"회");}
 }
}