using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
partial class Doctor{
 string comparisons="저장한 기록 중 최근 5건을 비교합니다.";
 void Compare(){
  try{
   var b=new StringBuilder();
   foreach(var f in new DirectoryInfo(folder).GetFiles("종합_*.csv").OrderByDescending(x=>x.LastWriteTime).Take(5)){
    if(f.Length>4000000)continue;
    var rows=File.ReadLines(f.FullName).Skip(1).Take(650).Select(x=>x.Split(',')).Where(x=>x.Length==19).ToList();
    if(rows.Count==0)continue;
    var bands=rows.Select(x=>x[17].Split('G')[0].Trim()).Where(x=>x=="2.4"||x=="5"||x=="6").Distinct();
    var g=Values(rows,7);var w=Values(rows,8);var r=Values(rows,2);
    b.AppendLine(f.LastWriteTime.ToString("MM.dd HH:mm:ss")+"    "+(bands.Any()?string.Join(" / ",bands)+" GHz":"대역 미확인")+"    "+rows.Count+"개 표본");
    b.AppendLine("공유기 "+Brief(g)+"    외부 "+Brief(w)+"    RAM 최대 "+(r.Count>0?r.Max().ToString("F1")+"%":"—"));
   }
   comparisons=b.Length>0?b.ToString().Trim():"비교할 종합 CSV가 없습니다.";
  }catch{comparisons="비교 파일 읽기 실패";}
  Set("compare",comparisons);
 }
 List<double> Values(List<string[]> rows,int i){
  var list=new List<double>();foreach(var x in rows){double v;if(double.TryParse(x[i],out v)&&v>=0)list.Add(v);}return list;
 }
 string Brief(List<double> a){return a.Count==0?"—":a.Average().ToString("F1")+" / "+a.Max()+" ms";}
}
