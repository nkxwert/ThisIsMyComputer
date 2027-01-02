using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

sealed class Scope:FrameworkElement{
 readonly List<Sample> data;
 readonly bool network;
 readonly Pen grid;
 readonly Pen[] strokes;
 readonly Brush text;
 readonly Dictionary<string,FormattedText> strings=new Dictionary<string,FormattedText>();
 public Scope(List<Sample> samples,bool net,Brush line,Brush label,Brush one,Brush two){
  data=samples;network=net;text=label;grid=new Pen(line,1);grid.Freeze();
  strokes=new[]{new Pen(one,1.7),new Pen(two,1.7)};
  foreach(var pen in strokes)pen.Freeze();
 }
 FormattedText Caption(string value){
  FormattedText t;
  if(!strings.TryGetValue(value,out t)){
   if(strings.Count>48)strings.Clear();
   strings[value]=t=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),11,text,VisualTreeHelper.GetDpi(this).PixelsPerDip);
  }return t;
 }
 double Value(Sample a,int k){return network?(k==0?a.gw:a.web):(k==0?a.cpu:a.ram);}
 protected override void OnRender(DrawingContext dc){
  dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
  double left=34,top=10,w=ActualWidth-left-6,h=ActualHeight-32;
  if(w<30||h<20||data.Count==0)return;
  var end=data[data.Count-1].at;
  int first=data.Count-1;while(first>0&&(end-data[first-1].at).TotalSeconds<=60)first--;
  double max=network?10:100;
  if(network)for(int i=first;i<data.Count;i++)max=Math.Max(max,Math.Max(data[i].gw,data[i].web));
  max=Math.Ceiling(max/10)*10;
  for(int k=0;k<=2;k++){
   double y=top+k*h/2;
   var f=Caption((max*(2-k)/2).ToString("0"));dc.DrawText(f,new Point(left-6-f.Width,y-8));dc.DrawLine(grid,new Point(left,y),new Point(left+w,y));
  }
  dc.DrawText(Caption("−60 s"),new Point(left,top+h+4));dc.DrawText(Caption("−30 s"),new Point(left+w/2-12,top+h+4));dc.DrawText(Caption("0 s"),new Point(left+w-14,top+h+4));
  bool any=false;
  for(int k=0;k<2;k++){
   Point? prev=null;int run=0;var pen=strokes[k];
   for(int i=first;i<=data.Count;i++){
    double v=i<data.Count?Value(data[i],k):-1;
    if(v<0||(i>first&&i<data.Count&&(data[i].at-data[i-1].at).TotalSeconds>1.65)){
     if(run==1)dc.DrawEllipse(pen.Brush,null,prev.Value,2,2);
     run=0;prev=null;if(v<0)continue;
    }
    var p=new Point(left+w*(1-(end-data[i].at).TotalSeconds/60),top+h*(1-v/max));
    if(prev.HasValue)dc.DrawLine(pen,prev.Value,p);
    prev=p;run++;any=true;
   }
  }
  if(!any)dc.DrawText(Caption("측정값 없음"),new Point(left+w/2-28,top+h/2-19));
 }
}
