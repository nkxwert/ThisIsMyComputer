using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
partial class Doctor{
 string comparisons="저장한 기록 중 최근 5건을 비교합니다.";
 void Compare(){comparisons=ReadComparisons();Set("compare",comparisons);}
 string ReadComparisons(){
  try{
   var b=new StringBuilder();
   foreach(var f in new DirectoryInfo(folder).GetFiles("종합_*.csv").OrderByDescending(x=>x.LastWriteTime).Take(5)){
    if(f.Length>4000000)continue;
    var rows=File.ReadLines(f.FullName).Skip(1).Take(650).Select(x=>x.Split(',')).Where(x=>x.Length==19).ToList();
    if(rows.Count==0)continue;
    var bands=rows.Select(x=>x[17].Split('G')[0].Trim()).Where(x=>x=="2.4"||x=="5"||x=="6").Distinct();
    var g=Values(rows,7);var w=Values(rows,8);var r=Values(rows,2);
    b.AppendLine(rows[0][0].Split('.')[0]+" – "+rows.Last()[0].Split('.')[0].Split(' ').Last()+"    "+(bands.Any()?string.Join(" / ",bands)+" GHz":"대역 미확인")+"    "+rows.Count+"개 표본");
    b.AppendLine("공유기 "+Brief(g)+"    외부 "+Brief(w)+"    RAM 최대 "+(r.Count>0?r.Max().ToString("F1")+"%":"—"));
   }
   return b.Length>0?b.ToString().Trim():"비교할 종합 CSV가 없습니다.";
  }catch{return "비교 파일을 읽을 수 없습니다. CSV 형식과 폴더 권한을 확인하세요.";}
 }
 List<double> Values(List<string[]> rows,int i){
  var list=new List<double>();foreach(var x in rows){double v;if(double.TryParse(x[i],out v)&&v>=0)list.Add(v);}return list;
 }
 string Brief(List<double> a){return a.Count==0?"—":a.Average().ToString("F1")+" / "+a.Max()+" ms";}
}
