using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Management;
using System.Windows.Forms;
using Microsoft.Win32;
namespace Meister {
internal sealed class InventoryFacts {
 public string CpuVendor="",Socket="",Cores="",Threads="",Nominal="",L2="",L3="",Virtualization="",BoardVendor="",BoardModel="",BoardRevision="",BiosVendor="",BiosVersion="",BiosDate="",Smbios="",MemoryType="",MemoryModules="",MemoryCapacity="",MemorySpeed="",MemoryRated="",Source="Windows / SMBIOS";
 static string Reg(string name){try{using(var k=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))return Clean(Convert.ToString(k.GetValue(name),CultureInfo.InvariantCulture));}catch{return "";}}
 static string Clean(string v){v=(v??"").Trim();return v=="Default string"||v=="To be filled by O.E.M."||v=="Unknown"?"":v;}
 static string Get(ManagementBaseObject o,string n){try{return Clean(Convert.ToString(o[n],CultureInfo.InvariantCulture));}catch{return "";}}
 static double N(string s){double n;return double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n:0;}
 static string Num(string s,string suffix){return N(s)>0?s+suffix:"";}
 static string Cache(string s){return N(s)>0?(N(s)/1024).ToString("0.##",CultureInfo.CurrentCulture)+" МБ":"";}
 static List<Dictionary<string,string>> Query(string name,params string[] fields){
  var result=new List<Dictionary<string,string>>();
  try{using(var searcher=new ManagementObjectSearcher("root\\CIMV2","SELECT "+string.Join(",",fields)+" FROM "+name,new EnumerationOptions{ReturnImmediately=true,Timeout=TimeSpan.FromSeconds(5)}))
  using(var items=searcher.Get())foreach(ManagementBaseObject mo in items){using(mo){var row=new Dictionary<string,string>();foreach(string key in fields)row[key]=Get(mo,key);result.Add(row);}}}catch{}
  return result;
 }
 static string V(Dictionary<string,string> dict,string key){return dict!=null&&dict.ContainsKey(key)?dict[key]:"";}
 public static InventoryFacts Read(){
  var f=new InventoryFacts();
  var cpu=Query("Win32_Processor","Manufacturer","SocketDesignation","NumberOfCores","NumberOfLogicalProcessors","MaxClockSpeed","L2CacheSize","L3CacheSize","VirtualizationFirmwareEnabled").FirstOrDefault();
  f.CpuVendor=V(cpu,"Manufacturer").Replace("AuthenticAMD","AMD").Replace("GenuineIntel","Intel");f.Socket=V(cpu,"SocketDesignation");f.Cores=V(cpu,"NumberOfCores");f.Threads=V(cpu,"NumberOfLogicalProcessors");if(f.Threads=="")f.Threads=Environment.ProcessorCount.ToString();f.Nominal=Num(V(cpu,"MaxClockSpeed")," МГц");f.L2=Cache(V(cpu,"L2CacheSize"));f.L3=Cache(V(cpu,"L3CacheSize"));string virt=V(cpu,"VirtualizationFirmwareEnabled");f.Virtualization=virt=="True"?"Включена":virt=="False"?"Выключена":"";
  var board=Query("Win32_BaseBoard","Manufacturer","Product","Version").FirstOrDefault();f.BoardVendor=V(board,"Manufacturer");if(f.BoardVendor=="")f.BoardVendor=Reg("BaseBoardManufacturer");f.BoardModel=V(board,"Product");if(f.BoardModel=="")f.BoardModel=Reg("BaseBoardProduct");f.BoardRevision=V(board,"Version");
  var bios=Query("Win32_BIOS","Manufacturer","SMBIOSBIOSVersion","ReleaseDate","SMBIOSMajorVersion","SMBIOSMinorVersion").FirstOrDefault();f.BiosVendor=V(bios,"Manufacturer");if(f.BiosVendor=="")f.BiosVendor=Reg("BIOSVendor");f.BiosVendor=f.BiosVendor.Replace("American Megatrends International, LLC.","AMI");f.BiosVersion=V(bios,"SMBIOSBIOSVersion");if(f.BiosVersion=="")f.BiosVersion=Reg("BIOSVersion");string date=V(bios,"ReleaseDate");try{f.BiosDate=ManagementDateTimeConverter.ToDateTime(date).ToString("dd.MM.yyyy");}catch{f.BiosDate=Reg("BIOSReleaseDate");}if(V(bios,"SMBIOSMajorVersion")!="")f.Smbios=V(bios,"SMBIOSMajorVersion")+"."+V(bios,"SMBIOSMinorVersion");
  var mem=Query("Win32_PhysicalMemory","Capacity","Speed","ConfiguredClockSpeed","SMBIOSMemoryType");if(mem.Count>0){f.MemoryModules=mem.Count.ToString();double cap=mem.Sum(x=>N(V(x,"Capacity")))/1073741824.0;f.MemoryCapacity=cap.ToString("0.##")+" ГБ";var configured=mem.Select(x=>V(x,"ConfiguredClockSpeed")).Where(x=>N(x)>0).Distinct().ToArray();if(configured.Length>0)f.MemorySpeed=string.Join(" / ",configured)+" МТ/с";var rated=mem.Select(x=>V(x,"Speed")).Where(x=>N(x)>0).Distinct().ToArray();if(rated.Length>0)f.MemoryRated=string.Join(" / ",rated)+" МТ/с";var type=mem.Select(x=>V(x,"SMBIOSMemoryType")).Distinct().ToArray();f.MemoryType=string.Join(" / ",type.Select(x=>x=="34"?"DDR5":x=="26"?"DDR4":x=="24"?"DDR3":x=="35"?"LPDDR5":x=="30"?"LPDDR4":"Не определён"));}
  if(cpu==null&&board==null&&bios==null&&mem.Count==0)f.Source="Реестр Windows";return f;
 }
 public static string Show(string s){return string.IsNullOrWhiteSpace(s)?"—":s;}
 public string TextReport(){return "ПРОЦЕССОР\r\nПроизводитель: "+Show(CpuVendor)+"\r\nСокет: "+Show(Socket)+"\r\nЯдра: "+Show(Cores)+" / потоки: "+Show(Threads)+"\r\nЧастота SMBIOS: "+Show(Nominal)+"\r\nКэш L2: "+Show(L2)+" / L3: "+Show(L3)+"\r\nВиртуализация: "+Show(Virtualization)+"\r\n\r\nМАТЕРИНСКАЯ ПЛАТА\r\nМодель: "+Show(BoardVendor)+" "+Show(BoardModel)+"\r\nРевизия: "+Show(BoardRevision)+"\r\nBIOS: "+Show(BiosVendor)+" "+Show(BiosVersion)+" от "+Show(BiosDate)+"\r\nSMBIOS: "+Show(Smbios)+"\r\n\r\nПАМЯТЬ\r\nМодулей: "+Show(MemoryModules)+"\r\nТип: "+Show(MemoryType)+"\r\nУстановлено: "+Show(MemoryCapacity)+"\r\nНастроенная скорость: "+Show(MemorySpeed)+"\r\nНоминальная скорость: "+Show(MemoryRated);}
}
internal static class UIArt {
 public static GraphicsPath Round(float x,float y,float w,float h,float r){var p=new GraphicsPath();r=Math.Min(r,Math.Min(w,h));p.AddArc(x,y,r,r,180,90);p.AddArc(x+w-r,y,r,r,270,90);p.AddArc(x+w-r,y+h-r,r,r,0,90);p.AddArc(x,y+h-r,r,r,90,90);p.CloseFigure();return p;}
 public static void Card(Graphics g,Rectangle r,Color accent){if(r.Width<4||r.Height<4)return;using(var p=Round(r.X,r.Y,r.Width-1,r.Height-1,18)){using(var br=new LinearGradientBrush(r,Color.FromArgb(18,43,38),Color.FromArgb(10,24,25),55f))g.FillPath(br,p);using(var pen=new Pen(Color.FromArgb(48,91,74)))g.DrawPath(pen,p);}using(var p=new Pen(Color.FromArgb(165,accent),2)){g.DrawLine(p,r.X+15,r.Y+1,r.X+Math.Min(84,r.Width-16),r.Y+1);}}
}
internal sealed class SpecCard:Control {
 public string Title; public Color Accent; private string[][] rows=new string[0][];
 static readonly Font titleFont=new Font("Segoe UI Semibold",13),labelFont=new Font("Segoe UI",10),valueFont=new Font("Segoe UI Semibold",10);
 public SpecCard(string title,Color accent){Title=title;Accent=accent;Dock=DockStyle.Fill;Margin=new Padding(0,0,14,14);DoubleBuffered=true;BackColor=Dashboard.Bg;}
 public void Set(params string[][] r){rows=r;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);if(Width<20||Height<30)return;UIArt.Card(g,ClientRectangle,Accent);TextRenderer.DrawText(g,Title,titleFont,new Rectangle(17,13,Width-34,27),Accent,TextFormatFlags.EndEllipsis);int start=53,line=Math.Max(20,Math.Min(34,(Height-start-10)/Math.Max(1,rows.Length)));for(int i=0;i<rows.Length;i++){int y=start+line*i;string label=rows[i][0],value=InventoryFacts.Show(rows[i][1]);int half=(int)(Width*.44);TextRenderer.DrawText(g,label,labelFont,new Rectangle(18,y,half-12,line),Dashboard.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);TextRenderer.DrawText(g,value,valueFont,new Rectangle(half,y,Width-half-17,line),Dashboard.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Right|TextFormatFlags.EndEllipsis);if(i<rows.Length-1){using(var p=new Pen(Color.FromArgb(35,66,57)))g.DrawLine(p,18,y+line-1,Width-19,y+line-1);}}}
}
internal sealed class ThreadGraph:Control{
 double[] data=new double[0];static readonly Font TitleFont=new Font("Segoe UI Semibold",13),SmallFont=new Font("Segoe UI",9),PercentFont=new Font("Segoe UI Semibold",11);
 public ThreadGraph(){Dock=DockStyle.Fill;Margin=new Padding(0,0,14,0);DoubleBuffered=true;BackColor=Dashboard.Bg;}
 public void Set(double[] d){data=d;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);UIArt.Card(g,ClientRectangle,Dashboard.Cyan);TextRenderer.DrawText(g,"Загрузка логических потоков",TitleFont,new Rectangle(17,12,Width-34,32),Dashboard.Cyan,TextFormatFlags.EndEllipsis);if(data.Length==0){TextRenderer.DrawText(g,"Нет доступных показаний",SmallFont,new Rectangle(17,55,Width-34,30),Dashboard.Muted);return;}int count=Math.Min(32,data.Length);int cols=Math.Min(8,count),rows=(int)Math.Ceiling(count/(double)cols);int cw=(Width-34)/cols, rh=(Height-56)/rows;for(int i=0;i<count;i++){int x=17+(i%cols)*cw,y=48+(i/cols)*rh;int barW=Math.Max(24,cw-15);double v=Math.Min(100,Math.Max(0,data[i]));TextRenderer.DrawText(g,"T"+(i+1).ToString("00"),SmallFont,new Rectangle(x,y,barW,19),Dashboard.Muted);TextRenderer.DrawText(g,v.ToString("0")+"%",PercentFont,new Rectangle(x,y+20,barW,24),Dashboard.Ink);int by=y+48;using(var b=new SolidBrush(Color.FromArgb(35,66,56)))g.FillRectangle(b,x,by,barW,5);using(var b=new SolidBrush(Dashboard.Cyan))g.FillRectangle(b,x,by,(float)(barW*v/100),5);}}
}
internal sealed class HardwarePage:Panel{
 readonly bool cpu;readonly Label title,sub;readonly SpecCard first,second,third;readonly ThreadGraph graph;
 public HardwarePage(bool isCpu){cpu=isCpu;Dock=DockStyle.Fill;Visible=false;BackColor=Dashboard.Bg;title=new Label{Dock=DockStyle.Top,Height=43,Text=cpu?"Процессор":"Материнская плата",Font=new Font("Segoe UI Semibold",23),ForeColor=Dashboard.Ink};sub=new Label{Dock=DockStyle.Top,Height=38,ForeColor=Dashboard.Muted,Font=new Font("Segoe UI",11),Text="Получение сведений…",AutoEllipsis=true};
 var t=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Padding=new Padding(0,8,0,0)};t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));t.RowStyles.Add(new RowStyle(SizeType.Percent,cpu?52:53));t.RowStyles.Add(new RowStyle(SizeType.Percent,cpu?48:47));
 first=new SpecCard(cpu?"Конфигурация":"Плата",Dashboard.Cyan);second=new SpecCard(cpu?"Кэш и возможности":"BIOS / UEFI",Dashboard.Gold);third=new SpecCard("Оперативная память",Dashboard.Green);graph=new ThreadGraph();t.Controls.Add(first,0,0);t.Controls.Add(second,1,0);
 Control bottom=cpu?(Control)graph:third;t.Controls.Add(bottom,0,1);t.SetColumnSpan(bottom,2);
 Controls.Add(t);Controls.Add(sub);Controls.Add(title);Controls.SetChildIndex(t,0);Controls.SetChildIndex(sub,1);Controls.SetChildIndex(title,2);
 }
 static string[] R(string n,string v){return new[]{n,v};}
 public void UpdateFacts(Snapshot s,Reading cpuTemp){if(s==null||s.Facts==null)return;var f=s.Facts;
 if(cpu){sub.Text=s.CPU;first.Set(R("Производитель",f.CpuVendor),R("Сокет",f.Socket),R("Физические ядра",f.Cores),R("Логические потоки",f.Threads),R("Частота SMBIOS",f.Nominal));second.Set(R("Кэш L2",f.L2),R("Кэш L3",f.L3),R("Виртуализация",f.Virtualization),R("Температура",cpuTemp==null?"Нет доступа":cpuTemp.Value.ToString("0.#")+" °C"),R("Источник",f.Source));var d=s.Sensors.Where(x=>x.Device.IndexOf("Ryzen",StringComparison.OrdinalIgnoreCase)>=0||x.Id.StartsWith("/intelcpu")||x.Id.StartsWith("/amdcpu")).Where(x=>x.Type=="Load"&&x.Name.StartsWith("CPU Core #",StringComparison.OrdinalIgnoreCase)).OrderBy(x=>{int n;return int.TryParse(x.Name.Substring(x.Name.LastIndexOf('#')+1),out n)?n:999;}).Select(x=>x.Value).ToArray();graph.Set(d);}
 else{sub.Text=s.Board;first.Set(R("Производитель",f.BoardVendor),R("Модель",f.BoardModel),R("Ревизия",f.BoardRevision),R("Сокет",f.Socket),R("Источник",f.Source));second.Set(R("Производитель",f.BiosVendor),R("Версия BIOS",f.BiosVersion),R("Дата выпуска",f.BiosDate),R("Версия SMBIOS",f.Smbios),R("Датчики платы",s.Sensors.Any(x=>x.Id.StartsWith("/lpc")||x.Id.StartsWith("/motherboard"))?"Доступны":"Нет доступа"));third.Set(R("Модулей установлено",f.MemoryModules),R("Тип памяти",f.MemoryType),R("Физический объём",f.MemoryCapacity),R("Настроенная скорость",f.MemorySpeed),R("Скорость по SMBIOS",f.MemoryRated));}
 }
}
}
