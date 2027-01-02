using System;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Doctor {
 [DllImport("powrprof.dll")]static extern uint PowerGetActiveScheme(IntPtr key,out IntPtr ptr);
 [DllImport("powrprof.dll")]static extern uint PowerSetActiveScheme(IntPtr key,ref Guid guid);
 [DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr ptr);
 static readonly Guid balanced=new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
 static Guid ActivePlan(){
  IntPtr mem;if(PowerGetActiveScheme(IntPtr.Zero,out mem)!=0)return Guid.Empty;
  try{return (Guid)Marshal.PtrToStructure(mem,typeof(Guid));}finally{LocalFree(mem);}
 }
 static string PlanName(Guid id){
  if(id==balanced)return "균형 조정";
  if(id==Guid.Empty)return "조회 불가";
  if(id==new Guid("a1841308-3541-4fab-bc81-f71556f20b4a"))return "절전";
  if(id==new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"))return "고성능";
  return "사용자 또는 제조사 전원 구성표";
 }
 string BackupPath{get{return System.IO.Path.Combine(folder,"전원-변경전.txt");}}
 static bool Backup(string path,Guid value){
  if(value==Guid.Empty||value==balanced||File.Exists(path))return false;
  using(var file=new StreamWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write)))file.Write(value.ToString("D"));
  return true;
 }
 static Guid PreviousPlan(string path){
  Guid id;
  return File.Exists(path)&&Guid.TryParseExact(File.ReadAllText(path).Trim(),"D",out id)?id:Guid.Empty;
 }
 bool Confirm(string message){
  return MessageBox.Show(this,message,Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
 }
 void Power(bool restore){
  try{
   var current=ActivePlan();var target=restore?PreviousPlan(BackupPath):balanced;
   if(current==Guid.Empty||target==Guid.Empty){Feedback("현재 전원 구성표나 복원할 설정이 없습니다. Windows 전원 설정을 확인하세요.");return;}
   if(current==target){Feedback("이미 "+PlanName(current)+" 상태입니다.");return;}
   if(restore&&current!=balanced){Feedback("전원 설정이 다른 곳에서 바뀌었습니다. 현재 설정을 보호하기 위해 자동 복원을 중단했어요.");return;}
   if(!Confirm(PlanName(current)+" → "+PlanName(target)+"\n전력 소비와 성능이 달라질 수 있습니다. 전원 구성표를 변경할까요?"))return;
   if(ActivePlan()!=current){Feedback("전원 상태가 바뀌었습니다. 다시 시도하세요.");return;}
   if(!restore&&!Backup(BackupPath,current)){Feedback("기존 백업이 있어 덮어쓰지 않았습니다. 먼저 이전 설정을 확인하세요.");return;}
   uint code=PowerSetActiveScheme(IntPtr.Zero,ref target);
   if(code!=0||ActivePlan()!=target){
    if(!restore&&ActivePlan()==current&&PreviousPlan(BackupPath)==current)File.Delete(BackupPath);
    Feedback("변경할 수 없습니다. 기기 지원 및 Windows 전원 설정을 확인하세요. 코드 "+code);return;
   }
   if(restore)File.Delete(BackupPath);
   Feedback(restore?"이전 전원 구성표로 복원했습니다.":"균형 조정으로 변경했습니다. 원래 값은 이 PC에 저장했습니다.");
   PowerInfo();
  }catch{Feedback("전원 설정 또는 백업 파일에 접근할 수 없습니다. Windows 전원 설정을 확인하세요.");}
 }
 void Feedback(string text){notice.Text=text;Set("toolFeedback",text);}
 void PowerInfo(){
  try{Set("powerInfo","현재 구성표   "+PlanName(ActivePlan())+"    ·    "+(File.Exists(BackupPath)?"이전 설정 백업 있음":"백업 없음"));}
  catch{Set("powerInfo","이 장치에서 전원 구성표를 읽을 수 없습니다.");}
 }
 StackPanel appsPanel;
 sealed class Candidate{
  public string name;public int pid;public long time,mem;
 }
 static readonly string[] protectedNames={"explorer","taskmgr","systemsettings","applicationframehost","shellexperiencehost","startmenuexperiencehost","searchhost","securityhealthsystray","dwm","winlogon","csrss","system","sihost","textinputhost","lockapp","runtimebroker","windowssecurity","smartscreen","powershell","cmd","conhost","windowsterminal","pwsh","mmc","doctor","java","javaw","minecraft","minecraft.windows"};
 static bool UserApp(Process p,int self,int session){
  return p.Id!=self&&p.SessionId==session&&p.MainWindowHandle!=IntPtr.Zero&&p.MainWindowTitle.Length>0&&!protectedNames.Contains(p.ProcessName.ToLowerInvariant())&&!p.MainModule.FileName.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase);
 }
 static List<Candidate> Apps(){
  var list=new List<Candidate>();using(var me=Process.GetCurrentProcess()){
   foreach(var p in Process.GetProcesses())using(p)try{
    if(UserApp(p,me.Id,me.SessionId))list.Add(new Candidate{name=p.ProcessName,pid=p.Id,time=p.StartTime.Ticks,mem=p.WorkingSet64/1048576});
   }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}catch(NotSupportedException){}
  }return list.OrderByDescending(x=>x.mem).Take(8).ToList();
 }
 int appRequest;
 async void CheckApps(){
  int id=++appRequest,epoch=guideEpoch;
  Feedback("창이 있는 앱을 확인하고 있어요.");
  try{
   var list=await Task.Run(()=>Apps());if(epoch!=guideEpoch||id!=appRequest)return;
   appsPanel.Children.Clear();
   foreach(var item in list){
    var r=Line(appsPanel,-1,90,95,108);Cell(r,0,item.name);Cell(r,1,"PID "+item.pid,true,null,dim);Cell(r,2,item.mem+" MB",true);var b=Btn(r,"종료 요청",()=>CloseOne(item));Grid.SetColumn(b,3);
   }
   Feedback(list.Count==0?"종료 요청이 가능한 앱이 없습니다.":"작업을 저장한 뒤 사용하지 않는 앱만 선택하세요. 메모리는 작업 집합 기준입니다.");
  }catch{Feedback("앱 정보를 읽을 수 없습니다. 작업 관리자에서 확인하세요.");}
 }
 void CloseOne(Candidate item){
  if(!Confirm(item.name+" (PID "+item.pid+") 창에 종료를 요청할까요?\n저장하지 않은 작업이 사라질 수 있습니다. 먼저 저장하세요.\n앱을 강제 종료하지 않습니다."))return;
  try{
   using(var me=Process.GetCurrentProcess())using(var p=Process.GetProcessById(item.pid)){
    if(p.StartTime.Ticks!=item.time||p.ProcessName!=item.name||!UserApp(p,me.Id,me.SessionId)){Feedback("앱이 바뀌었습니다. 목록을 다시 확인하세요.");return;}
    Feedback(p.CloseMainWindow()?"창 닫기를 요청했습니다. 저장 여부를 확인하고 다시 검사하세요.":"종료 요청이 전달되지 않았습니다. 직접 창을 확인하세요.");
   }
  }catch{Feedback("앱이 이미 종료됐거나 접근할 수 없습니다. 목록을 다시 확인하세요.");}
 }
 void Optimize(){
  var p=Block();Heading(p,"한 번에 한 가지만 바꿔 보세요");Label(p,"toolTip",14,accent,true);
  Note(p,"같은 작업에서 변경 전후로 종합 검사를 한 번씩 실행하세요. 설정을 모두 바꿀 필요는 없습니다.");
  var row=Row(p);Btn(row,"권장 조치 보기",()=>ShowPage(6),true);Btn(row,"검사 전후 비교",()=>ShowPage(5));
  p=Block();Heading(p,"메모리를 쓰는 앱");Label(p,"toolFeedback",13,dim).Text="목록을 열어 지금 쓰지 않는 앱을 확인하세요. 직접 선택하기 전에는 닫지 않습니다.";
  row=Row(p);Btn(row,"앱 목록 확인",CheckApps);Btn(row,"자세한 사용량",()=>Mode(false,4));Btn(row,"작업 관리자",()=>Open("taskmgr.exe"));
  appsPanel=new StackPanel();p.Children.Add(appsPanel);
  p=Block();Heading(p,"전원 관리");Label(p,"powerInfo",13,ink,true);
  Note(p,"절전 때문에 성능이 제한될 때 균형 조정을 시도하세요. 배터리 소모가 늘 수 있습니다. 이 앱에서 바꾼 전원 구성표만 복원할 수 있습니다.");
  row=Row(p);Btn(row,"균형 조정으로 변경",()=>Power(false));Btn(row,"이전 설정 복원",()=>Power(true));Btn(row,"전원 설정",()=>Open("ms-settings:powersleep"));
  PowerInfo();
  p=Block();Heading(p,"Windows에서 직접 확인할 항목");
  ToolLink(p,"부팅이 느릴 때","쓰지 않는 앱의 자동 시작만 끄세요. 다시 켜면 원래대로 돌아옵니다.","시작 앱","ms-settings:startupapps");
  ToolLink(p,"저장 공간","임시 파일별 크기를 확인하세요. 다운로드와 개인 파일은 삭제하지 마세요.","저장소","ms-settings:storagesense");
  ToolLink(p,"무선 연결","제조사 무선랜 드라이버와 장치의 전원 관리 탭을 확인하세요.","장치 관리자","devmgmt.msc");
  ToolLink(p,"업데이트","Windows와 선택적 드라이버 업데이트를 확인하세요.","업데이트","ms-settings:windowsupdate");
  ToolLink(p,"오류가 반복될 때","문제가 생긴 시각의 시스템 오류를 기록하고 복구 옵션을 확인하세요.","복구 옵션","ms-settings:recovery");
  Btn(Row(p),"Windows 오류 기록",()=>Mode(false,5));
 }
 void ToolLink(Panel p,string title,string desc,string label,string uri){
  Rule(p);var g=Line(p,120,-1,125);Cell(g,0,title);Cell(g,1,desc,false,null,dim);Grid.SetColumn(Btn(g,label,()=>Open(uri)),2);
 }
 void UpdateTools(){
  if(samples.Count==0)return;
  var a=samples.Last();
  Set("toolTip",a.ram>=90?"메모리 여유가 적습니다. 사용하지 않는 앱부터 확인하세요.":sensors.space>=0&&sensors.space<10?"저장 공간을 먼저 확인하세요.":"현재 메모리 "+Guide.Percent(a.ram)+"   ·   검사 결과에 맞는 항목만 선택하세요.");
 }
}
