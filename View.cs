using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Markup;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text;
partial class Doctor:Window {
 const string ink="#F1F5FC",dim="#A2B2CB",blue="#63ACFF",mint="#4BDEBC",gold="#FFBF70",panel="#131E30",bg="#090F1B";
 static SolidColorBrush B(string s){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));b.Freeze();return b;}
 Dictionary<string,TextBlock> labels=new Dictionary<string,TextBlock>();
 List<Button> nav=new List<Button>();
 StackPanel body=new StackPanel(),side=new StackPanel();
 ScrollViewer scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 Canvas chart;
 TextBlock title,notice,live;
 Button toggle;
 int page;
 string[] pages={"대시보드","네트워크","게임 진단","하드웨어","프로세스","Windows","문제 해결","기록 · 보고서"};
 string[] icons={"\uE80F","\uE701","\uE7FC","\uE950","\uE9D9","\uE770","\uE90F","\uE8A5"};
 static TextBlock T(string s,double sz=14,string color=ink,bool bold=false){
  return new TextBlock{Text=s,Foreground=B(color),FontSize=sz,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,LineHeight=sz*1.56,VerticalAlignment=VerticalAlignment.Center};
 }
 TextBlock Label(Panel parent,string id,double size=14,string color=ink,bool bold=false){
  var t=T("—",size,color,bold);labels[id]=t;parent.Children.Add(t);return t;
 }
 void Set(string key,string s){TextBlock t;if(labels.TryGetValue(key,out t)&&t.Text!=s)t.Text=s;}
 static Border Box(UIElement x,int pad=18,string color=panel){
  return new Border{Child=x,Background=B(color),CornerRadius=new CornerRadius(14),Padding=new Thickness(pad),Margin=new Thickness(5,5,5,9)};
 }
 static StackPanel Row(Panel parent){
  var r=new StackPanel{Orientation=Orientation.Horizontal};parent.Children.Add(r);return r;
 }
 static ControlTemplate style=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='b' CornerRadius='8' Padding='{TemplateBinding Padding}' Background='{TemplateBinding Background}'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#285CAB'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.65'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 static Button Btn(Panel p,string text,Action click,bool primary=false){
  var b=new Button{Template=style,Content=text,FontSize=13,FontWeight=FontWeights.SemiBold,Foreground=B(ink),Padding=new Thickness(14,10,14,10),Margin=new Thickness(4),Background=B(primary?"#1D67DB":"#20314B"),Cursor=System.Windows.Input.Cursors.Hand};
  b.Click+=(s,e)=>click();p.Children.Add(b);return b;
 }
 StackPanel Card(string name,string key,string info=""){
  var p=new StackPanel();body.Children.Add(Box(p));
  p.Children.Add(T(name,15,blue,true));Label(p,key,14).Margin=new Thickness(0,9,0,0);
  if(info!=""){var x=T(info,12,dim);x.Margin=new Thickness(0,9,0,0);p.Children.Add(x);}
  return p;
 }
 public Doctor(){
  Title="이게내컴퓨터다";Width=1100;Height=780;MinWidth=840;MinHeight=545;
  Width=Math.Min(Width,SystemParameters.WorkArea.Width);Height=Math.Min(Height,SystemParameters.WorkArea.Height);
  WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=B(bg);FontFamily=new FontFamily("Malgun Gothic");UseLayoutRounding=true;
  var root=new DockPanel{Background=B(bg)};Content=root;
  var sidebar=new Border{Width=184,Child=side,Background=B("#0E1727"),Padding=new Thickness(10,21,10,8)};
  DockPanel.SetDock(sidebar,Dock.Left);root.Children.Add(sidebar);
  var brand=Row(side);brand.Margin=new Thickness(8,0,0,23);brand.Children.Add(T("◈ ",23,blue,true));brand.Children.Add(T(Title,16,ink,true));
  for(int j=0;j<pages.Length;j++){
   int index=j;var b=Btn(side,"",()=>ShowPage(index));var row=new StackPanel{Width=126,Orientation=Orientation.Horizontal};
   var glyph=T(icons[j],16);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");glyph.Width=30;row.Children.Add(glyph);row.Children.Add(T(pages[j],14));b.Content=row;nav.Add(b);
  }
  live=T("●  PC 수집 중",12,mint,true);live.Margin=new Thickness(16,15,0,0);side.Children.Add(live);
  var main=new DockPanel{Margin=new Thickness(20,18,18,10)};root.Children.Add(main);
  var bar=new DockPanel{Margin=new Thickness(5,0,0,8)};DockPanel.SetDock(bar,Dock.Top);main.Children.Add(bar);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(buttons,Dock.Right);bar.Children.Add(buttons);
  Btn(buttons,"멈춤 기록",()=>Mark("수동 표시"));toggle=Btn(buttons,"통신 시작",()=>Switch(!online));Btn(buttons,"종합 검사",()=>Scan(),true);
  title=T("",23,ink,true);bar.Children.Add(title);
  notice=T("PC 자동 측정 중   ·   통신 시작 또는 종합 검사를 누르면 외부 연결을 측정합니다.",12,dim);
  DockPanel.SetDock(notice,Dock.Top);notice.Margin=new Thickness(6,0,6,12);main.Children.Add(notice);
  main.Children.Add(scroll);scroll.Content=body;ShowPage(0);
  SourceInitialized+=(s,e)=>Hotkey();Closed+=(s,e)=>Finish();
 }
 TextBox input,gameInput;
 TextBox Field(Panel panel,string value){
  var t=new TextBox{Text=value,Width=220,FontSize=14,Background=B(bg),Foreground=B(ink),CaretBrush=B(ink),BorderBrush=B("#354865"),Padding=new Thickness(9),Margin=new Thickness(4),MaxLength=240};panel.Children.Add(t);return t;
 }
 void ShowPage(int id){
  page=id;title.Text=pages[id];labels.Clear();body.Children.Clear();scroll.ScrollToTop();chart=null;
  for(int i=0;i<nav.Count;i++)nav[i].Background=B(i==id?"#1D559E":"#0E1727");
  if(id==0){
   var tiles=new UniformGrid{Columns=4};body.Children.Add(tiles);
   foreach(string name in new[]{"CPU","RAM","GPU","디스크"}){
    var p=new StackPanel();tiles.Children.Add(Box(p,15));p.Children.Add(T(name,13,dim,true));Label(p,name,26,ink,true);Label(p,name+"sub",12,blue);
   }
   var middle=new StackPanel();body.Children.Add(Box(middle));var h=Row(middle);h.Children.Add(T("실시간 추이    ",16,ink,true));h.Children.Add(T("최근 60회     ",12,dim));h.Children.Add(T("● CPU     ",12,blue));h.Children.Add(T("● RAM     ",12,mint));h.Children.Add(T("● 외부 핑",12,gold));
   chart=new Canvas{Height=143,ClipToBounds=true,Margin=new Thickness(0,13,0,0)};chart.SizeChanged+=(s,e)=>Plot();middle.Children.Add(chart);
   Label(middle,"axis",12,dim);
   Card("연결 상태","network");
   Card("우선 확인","first");
  }else if(id==1){
   Card("연결 어댑터 · Wi-Fi","wifi","IPv4 게이트웨이가 있는 첫 활성 어댑터 기준입니다. VPN·다중 연결에서는 실제 경로와 다를 수 있어요.");
   foreach(string name in new[]{"공유기","Cloudflare  ·  1.1.1.1","Google  ·  8.8.8.8","게임 서버  ·  TCP"})Card(name,name);
   body.Children.Add(T("  최근 10분 이내 표본 · 지터는 연속 성공값 간 절대 차이의 평균입니다. 무응답은 실제 게임 패킷 손실과 다를 수 있어요.",12,dim));
   Btn(Row(body),"Windows Wi-Fi 설정",()=>Open("ms-settings:network-wifi"));
  }else if(id==2){
   var p=Card("Minecraft Java 서버","server","호스트 또는 호스트:포트 입력  ·  기본 25565  ·  SRV 자동 검색 미지원");
   var row=Row(p);input=Field(row,host+":"+port);Btn(row,"적용",()=>ApplyHost());Btn(row,"서버 목록 핑",()=>TestServer(),true);
   Card("게임 · Java 프로세스","game","Java 메모리는 프로세스 작업 집합입니다. 창 응답 없음과 수집 지연을 추적하며 실제 FPS나 JVM GC는 측정하지 않습니다.");
   var box=Row(body);gameInput=Field(box,custom);Btn(box,"추가 감지할 프로세스 적용",()=>{custom=System.Text.RegularExpressions.Regex.Replace(gameInput.Text.Trim().ToLowerInvariant(),@"\.exe$","");notice.Text="추가 대상  ·  "+custom;});
   Card("멈춤 기록  ·  전후 30초","capture","게임 화면이 멈추면 복구 직후 단축키를 누르세요. 실행 초기, 측정 구간 변경, 종료 시에는 기록이 짧아질 수 있어요.");
  }else if(id==3){
   Card("기기 및 부품","hw","장치 상태는 Windows 보고값입니다. 온도·SSD 잔여 수명은 측정하지 않습니다.");
   Card("메모리 및 부하","memory");Btn(Row(body),"장치 관리자",()=>Open("devmgmt.msc"));
  }else if(id==4){
   var t=Card("CPU 비율    /    메모리    /    프로세스","top","약 3초마다 갱신 · 권한이 없는 프로세스는 제외될 수 있습니다.");
   labels["top"].FontFamily=new FontFamily("Consolas");Btn(Row(t),"작업 관리자",()=>Open("taskmgr.exe"));
  }else if(id==5){
   Card("Windows 점검","os");var row=Row(body);Btn(row,"이벤트 뷰어",()=>Open("eventvwr.msc"));Btn(row,"시작 앱",()=>Open("ms-settings:startupapps"));Btn(row,"저장소",()=>Open("ms-settings:storagesense"));
  }else if(id==6){
   Card("측정 근거와 권장 조치","solutions","최근 최대 10분의 관찰 결과입니다. 상관관계만으로 원인을 확정하지 않습니다.");
   Card("검사 범위","scope");var row=Row(body);Btn(row,"작업 관리자",()=>Open("taskmgr.exe"));Btn(row,"Windows 업데이트",()=>Open("ms-settings:windowsupdate"));Btn(row,"전원 설정",()=>Open("ms-settings:powersleep"));
  }else{
   Card("이번 실행의 주요 기록","history");
   var cmp=Card("최근 검사 비교  ·  평균 / 최대","compare","공유기와 Cloudflare 응답 성공값 기준입니다. 대역을 바꾼 후 새 구간으로 측정하세요.");
   Set("compare",comparisons);Btn(Row(cmp),"비교 불러오기",Compare);
   Card("내 PC에 저장된 파일","files","보고서는 현재 표본과 장치 정보, 프로세스 이름을 포함합니다. 공유 전 내용을 확인하세요. 파일은 직접 삭제할 때까지 유지됩니다.");
   var row=Row(body);Btn(row,"보고서 + CSV 저장",()=>Save(),true);Btn(row,"폴더 열기",()=>Open(folder));Btn(row,"새 측정 구간",()=>Reset());
  }
  RefreshUI();
 }
 void Open(string name){try{Process.Start(new ProcessStartInfo(name){UseShellExecute=true});}catch{notice.Text="열 수 없습니다. Windows에서 직접 확인하세요.";}}
 void Plot(){
  if(chart==null||chart.ActualWidth<5)return;chart.Children.Clear();
  double w=chart.ActualWidth,h=chart.Height-4;
  for(int i=0;i<5;i++)chart.Children.Add(new Line{X2=w,Y1=2+i*h/4,Y2=2+i*h/4,Stroke=B("#28374F")});
  var arr=samples.Skip(Math.Max(0,samples.Count-60)).ToArray();
  double max=Math.Max(100,arr.Select(x=>x.web).DefaultIfEmpty(0).Max());
  Set("axis","CPU · RAM   0–100%                     Cloudflare   0–"+max+" ms");
  for(int j=0;j<3;j++){
   var brush=B(new[]{blue,mint,gold}[j]);Polyline line=null;
   for(int i=0;i<arr.Length;i++){
    double v=j==0?arr[i].cpu:j==1?arr[i].ram:arr[i].web;
    if(v<0){if(j!=2||v!=-1)line=null;continue;}
    if(line==null){line=new Polyline{Stroke=brush,StrokeThickness=2.2};chart.Children.Add(line);}
    line.Points.Add(new Point(w*(60-arr.Length+i)/59,2+h*(1-v/(j==2?max:100))));
   }
  }
 }
}
