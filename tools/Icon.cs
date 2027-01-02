using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
class MonitorIcon {
 static GraphicsPath Round(float x,float y,float w,float h,float r){
  var p=new GraphicsPath();float d=2*r;
  p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
  p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static byte[] Draw(int n){
  using(var b=new Bitmap(n,n,PixelFormat.Format32bppArgb))
  using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
   g.ScaleTransform(n/256f,n/256f);
   using(var stand=new LinearGradientBrush(new Point(0,169),new Point(0,232),Color.FromArgb(55,85,128),Color.FromArgb(165,194,229))){
    g.FillPolygon(stand,new Point[]{new Point(102,172),new Point(154,172),new Point(162,223),new Point(94,223)});
    g.FillPath(stand,Round(64,216,128,17,8));
   }
   g.FillPath(new SolidBrush(Color.FromArgb(22,57,114)),Round(4,25,248,172,23));
   using(var bezel=new LinearGradientBrush(new Point(0,20),new Point(0,192),Color.FromArgb(90,175,255),Color.FromArgb(25,95,219)))g.FillPath(bezel,Round(4,21,248,169,22));
   g.FillPath(new SolidBrush(Color.FromArgb(9,33,73)),Round(17,34,222,141,12));
   using(var pen=new Pen(Color.FromArgb(95,206,255),n<=24?18:13)){
    pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
    g.DrawLines(pen,new Point[]{new Point(40,125),new Point(74,125),new Point(106,68),new Point(140,143),new Point(170,96),new Point(213,96)});
   }
   if(n>=32)g.FillEllipse(Brushes.White,201,84,24,24);
   using(var m=new MemoryStream()){b.Save(m,ImageFormat.Png);return m.ToArray();}
  }
 }
 static void Main(){
  int[] sizes={16,20,24,32,40,48,64,128,256};
  using(var w=new BinaryWriter(File.Create("Doctor.ico"))){
   w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
   int offset=6+sizes.Length*16;
   byte[][] frames=new byte[sizes.Length][];
   for(int i=0;i<sizes.Length;i++){
    int s=sizes[i];var bytes=frames[i]=Draw(s);
    w.Write((byte)s);w.Write((byte)s);w.Write((short)0);w.Write((short)1);w.Write((short)32);w.Write(bytes.Length);w.Write(offset);offset+=bytes.Length;
   }
   foreach(var b in frames)w.Write(b);
   File.WriteAllBytes("Doctor.png",frames[8]);
  }
 }
}
