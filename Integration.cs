#if QA
using System;
using System.Windows;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
partial class Doctor{
 void Integration(Application app){
  folder=System.IO.Path.GetFullPath("integration");
  app.Startup+=async (s,e)=>{
   try{
    var process=Process.GetCurrentProcess();var baseline=process.TotalProcessorTime;
    Start();Scan();var status=Task.Run(()=>Diagnosis.Status(host,port));
    await Task.Delay(18000);Mark("QA 시간 표시");
    await Task.Delay(47000);
    process.Refresh();
    File.WriteAllText("integration.log",string.Format("samples {0}  scan {1}  files {2}  cpu {3:F2}%  privateMB {4:F1}  workingMB {5:F1}  server {6}  wireless {7}",samples.Count,scanning,Directory.GetFiles(folder).Length,(process.TotalProcessorTime-baseline).TotalSeconds/65/Environment.ProcessorCount*100,process.PrivateMemorySize64/1048576.0,process.WorkingSet64/1048576.0,await status,sensors.wdetail));
    Finish();
   }catch(Exception err){File.WriteAllText("integration.log",err.ToString());}
   app.Shutdown();
  };app.Run();
 }
}
#endif
