using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
namespace Meister {
internal static class BrandArt {
 static Color C(string h){return ColorTranslator.FromHtml("#"+h);}
 static void Poly(Graphics g,string h,params float[] xy){PointF[] p=new PointF[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=new PointF(xy[i*2],xy[i*2+1]);using(var b=new SolidBrush(C(h)))g.FillPolygon(b,p);}
 static void Stroke(Graphics g,string h,float width,params float[] xy){PointF[] p=new PointF[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=new PointF(xy[i*2],xy[i*2+1]);using(var pen=new Pen(C(h),width)){pen.LineJoin=LineJoin.Round;pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;g.DrawLines(pen,p);}}
 static GraphicsPath Round(float x,float y,float w,float h,float r){var p=new GraphicsPath();p.AddArc(x,y,r,r,180,90);p.AddArc(x+w-r,y,r,r,270,90);p.AddArc(x+w-r,y+h-r,r,r,0,90);p.AddArc(x,y+h-r,r,r,90,90);p.CloseFigure();return p;}
 public static void Draw(Graphics g,RectangleF bounds,bool icon){
  var save=g.Save();g.TranslateTransform(bounds.X,bounds.Y);g.ScaleTransform(bounds.Width/180f,bounds.Height/180f);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  if(icon){using(var p=Round(4,4,172,172,34)){using(var br=new LinearGradientBrush(new RectangleF(4,4,172,172),C("0B2B21"),C("050C12"),70))g.FillPath(br,p);using(var pen=new Pen(C("52E48D"),2.5f))g.DrawPath(pen,p);}}
  // Cosmic luminous halo, angled like the planetary orbit in African Party.
  using(var pen=new Pen(Color.FromArgb(85,77,255,158),1.2f))g.DrawEllipse(pen,27,19,126,126);
  using(var pen=new Pen(Color.FromArgb(35,90,255,170),5f))g.DrawEllipse(pen,27,19,126,126);
  var ring=g.Save();g.TranslateTransform(90,85);g.RotateTransform(-29);
  using(var pen=new Pen(Color.FromArgb(50,93,255,142),7))g.DrawEllipse(pen,-80,-23,160,46);
  using(var pen=new Pen(C("8DFB75"),1.8f))g.DrawEllipse(pen,-80,-23,160,46);g.Restore(ring);
  foreach(var p in new[]{new PointF(35,30),new PointF(138,22),new PointF(157,65),new PointF(17,92),new PointF(40,143),new PointF(147,131)}) {using(var br=new SolidBrush(C("A8FFCC")))g.FillEllipse(br,p.X,p.Y,2.1f,2.1f);}
  // Faceted mane: dark emerald silhouette, brass and amber internal shards.
  Poly(g,"113B2D",90,11,105,24,119,19,130,38,151,35,147,56,163,70,152,91,157,110,142,120,137,139,112,151,90,167,68,151,43,139,38,120,23,110,28,91,17,70,33,56,29,35,50,38,61,19,75,24);
  Poly(g,"AF672A",90,20,104,35,118,29,127,45,144,43,138,63,151,75,139,91,148,106,131,119,128,134,106,143,90,159,74,143,52,134,49,119,32,106,41,91,29,75,42,63,36,43,53,45,62,29,76,35);
  Poly(g,"EAB05B",90,20,77,43,62,29,64,59,46,49,52,77,29,75,49,91,48,110,65,123,74,143,90,159,85,109);
  Poly(g,"8C4B22",90,20,103,43,118,29,116,59,134,49,128,77,151,75,131,91,132,110,115,123,106,143,90,159,95,109);
  Poly(g,"F3D28B",90,30,73,53,63,50,53,57,54,76,65,96,72,115,90,131,108,115,115,96,126,76,127,57,117,50,107,53);
  Poly(g,"6B3E25",56,57,68,59,73,70,62,71);Poly(g,"6B3E25",124,57,112,59,107,70,118,71);
  Poly(g,"C18C4C",90,40,73,53,67,73,72,96,78,112,90,124,102,112,108,96,113,73,107,53);
  Poly(g,"F5D99A",90,49,75,59,71,76,81,81,83,98,90,105,97,98,99,81,109,76,105,59);
  Poly(g,"593D29",69,78,80,74,86,80,80,84,71,83);Poly(g,"593D29",111,78,100,74,94,80,100,84,109,83);
  Poly(g,"A9F96F",72,79,80,78,82,80,78,82,74,82);Poly(g,"A9F96F",108,79,100,78,98,80,102,82,106,82);
  Poly(g,"EDCB84",90,84,77,94,72,105,79,114,90,112,101,114,108,105,103,94);
  Poly(g,"312E25",82,98,90,95,98,98,94,105,90,108,86,105);
  Stroke(g,"4B3B30",1.9f,90,107,90,113,83,116,78,113);Stroke(g,"4B3B30",1.9f,90,113,97,116,102,113);
  Poly(g,"D0A269",79,119,90,128,101,119,98,134,90,143,82,134);
  // Edge lights and grooves in the mane, avoiding excess detail at icon scale.
  Stroke(g,"FFDB90",2.0f,75,35,62,48,58,66);Stroke(g,"FFDB90",1.5f,43,58,47,83,40,103,56,117);
  Stroke(g,"C28A49",1.7f,53,103,65,131,78,142);Stroke(g,"F2C774",1.7f,105,35,118,48,122,66);Stroke(g,"C28A49",1.7f,137,58,133,83,140,103,124,117);Stroke(g,"D49A57",1.5f,127,103,115,131,102,142);
  using(var pen=new Pen(C("9DFE83"),2.0f)){g.DrawArc(pen,18,57,144,77,9,126);}
  using(var br=new SolidBrush(C("D8FFE0")))g.FillEllipse(br,145,111,4,4);
  g.Restore(save);
 }
 public static void IconFile(string path){using(var bmp=new Bitmap(256,256,PixelFormat.Format32bppArgb)){using(var g=Graphics.FromImage(bmp)){g.Clear(Color.Transparent);Draw(g,new RectangleF(0,0,256,256),true);}using(var m=new MemoryStream()){bmp.Save(m,ImageFormat.Png);var bytes=m.ToArray();using(var f=File.Create(path))using(var w=new BinaryWriter(f)){w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)1);w.Write((byte)0);w.Write((byte)0);w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write((uint)bytes.Length);w.Write((uint)22);w.Write(bytes);}}}}
}
internal class BrandBadge:Control {
 static readonly Font BrandFont=new Font("Bahnschrift",23,FontStyle.Bold),SubFont=new Font("Segoe UI Semibold",9);
 static readonly Bitmap Art=ReadArt();
 static Bitmap ReadArt(){try{using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("art.lion.png"))using(var image=Image.FromStream(stream))return new Bitmap(image);}catch{return null;}}
 public BrandBadge(){DoubleBuffered=true;Height=310;Dock=DockStyle.Top;BackColor=Color.FromArgb(8,20,19);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.Clear(BackColor);
  if(Width<2||Height<2)return;var area=new Rectangle(0,0,Width,Height);
  using(var shape=UIArt.Round(0,0,Width-1,Height-1,24)){var old=g.Save();g.SetClip(shape);if(Art!=null){float scale=Math.Max(Width/(float)Art.Width,Height/(float)Art.Height);float iw=Art.Width*scale,ih=Art.Height*scale;g.DrawImage(Art,new RectangleF((Width-iw)/2,0,iw,ih));}else{BrandArt.Draw(g,new RectangleF(0,5,Width,Width),false);}
   using(var fade=new LinearGradientBrush(new Rectangle(0,Height-110,Width,110),Color.FromArgb(0,5,14,13),Color.FromArgb(249,5,16,14),90))g.FillRectangle(fade,0,Height-110,Width,110);
   var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
   using(var b=new SolidBrush(Color.FromArgb(255,223,153)))g.DrawString("AFRICAN",BrandFont,b,new RectangleF(0,Height-71,Width,39),fmt);
   using(var b=new SolidBrush(Color.FromArgb(194,237,210)))g.DrawString("HARDWARE MONITOR",SubFont,b,new RectangleF(0,Height-32,Width,23),fmt);
   fmt.Dispose();g.Restore(old);using(var pen=new Pen(Color.FromArgb(67,122,88),1))g.DrawPath(pen,shape);
  }
 }
}
}
