using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using LibreHardwareMonitor.Hardware;
[assembly: AssemblyTitle("African Hardware Monitor")]
[assembly: AssemblyDescription("Portable PC telemetry and diagnostics")]
[assembly: AssemblyCompany("African Party")] [assembly: AssemblyProduct("African Hardware Monitor")]
[assembly: AssemblyVersion("1.1.2.0")]
[assembly: AssemblyFileVersion("1.1.2.0")]
namespace Meister {
static class Program {
 [STAThread] static void Main(string[] args) {
  AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
   string n = new AssemblyName(e.Name).Name + ".dll";
   using(Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("lib."+n)) {
    if(s==null) return null; byte[] b=new byte[s.Length]; int pos=0; while(pos<b.Length){int k=s.Read(b,pos,b.Length-pos);if(k==0)break;pos+=k;} return Assembly.Load(b);
   }
  };
  Run(args);
 }
 [MethodImpl(MethodImplOptions.NoInlining)] static void Run(string[] args) {
  if(args.Length>=2 && args[0]=="--probe") { using(var m=new MonitorEngine()){m.Sample();System.Threading.Thread.Sleep(1100);var s=m.Sample();File.WriteAllText(args[1],s.Status+"\r\n"+string.Join("\r\n",s.Sensors.Select(x=>x.Device+" | "+x.Name+" | "+x.Value.ToString("0.00",CultureInfo.InvariantCulture)+" "+x.Unit)),Encoding.UTF8);}return;}
  Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Dashboard());
 }
}
class Reading {
 public string Id, Device, Name, Unit, Type, Source; public double Value;
 public Reading(string id,string device,string name,string unit,string type,double v,string source){Id=id;Device=device;Name=name;Unit=unit;Type=type;Value=v;Source=source;}
}
class Snapshot {
 public List<Reading> Sensors=new List<Reading>(); public string Status="", CPU="", Board="", GPU="", OS=""; public bool Admin; public InventoryFacts Facts;
 public void Add(string id,string dev,string name,string unit,string type,double v,string source){if(!double.IsNaN(v)&&!double.IsInfinity(v))Sensors.Add(new Reading(id,dev,name,unit,type,v,source));}
 public Reading Find(params string[] ids){foreach(string i in ids){var r=Sensors.FirstOrDefault(x=>x.Id==i);if(r!=null)return r;}return null;}
}
class MonitorEngine:IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Mem {public uint Len,Load;public ulong Total,Avail,Page,PageAvail,Virtual,VirtualAvail,Ext;}
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
 [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 Computer pc; InventoryFacts cachedFacts; bool initialized,lhmReady; string libStatus=""; long lastIdle,lastTotal; bool first=true; Dictionary<string,long[]> net=new Dictionary<string,long[]>(); DateTime netTime;
 static string Reg(string path,string key){try{using(var k=Registry.LocalMachine.OpenSubKey(path))return Convert.ToString(k.GetValue(key),CultureInfo.InvariantCulture);}catch{return "";}}
  static string WindowsName(){
   const string key=@"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
   string build=Reg(key,"CurrentBuildNumber"),release=Reg(key,"DisplayVersion"),edition=Reg(key,"EditionID"),ubr=Reg(key,"UBR");
   int number;if(!int.TryParse(build,out number))return Environment.OSVersion.VersionString;
   string family=number>=22000?"Windows 11":number>=10240?"Windows 10":"Windows";
   if(edition=="Professional")edition="Pro";if(edition=="Core")edition="Home";
   return family+(string.IsNullOrEmpty(edition)?"":" "+edition)+(string.IsNullOrEmpty(release)?"":" · "+release)+" · сборка "+build+(string.IsNullOrEmpty(ubr)?"":"."+ubr);
 }
 public MonitorEngine(){}
 void Init(){if(initialized)return;initialized=true;try{pc=new Computer {IsCpuEnabled=true,IsGpuEnabled=true,IsMemoryEnabled=true,IsMotherboardEnabled=true,IsStorageEnabled=true,IsNetworkEnabled=false,IsControllerEnabled=true,IsBatteryEnabled=true,IsPsuEnabled=true}; pc.Open();lhmReady=true;libStatus="LibreHardwareMonitor 0.9.6";}catch(Exception e){libStatus="LibreHardwareMonitor: "+e.GetType().Name+" "+e.Message;}}
 static string Unit(SensorType t){switch(t.ToString()){case "Temperature":return "°C";case "Load":case "Control":case "Level":return "%";case "Fan":return "RPM";case "Clock":return "MHz";case "Voltage":return "V";case "Power":return "W";case "Current":return "A";case "Data":return "GiB";case "SmallData":return "MiB";case "Throughput":return "B/s";case "Frequency":return "Hz";case "Energy":return "mWh";case "TimeSpan":return "s";case "Flow":return "L/h";default:return "";}}
 void Hardware(IHardware h,Snapshot s){try{h.Update();foreach(var v in h.Sensors){if(v.Value.HasValue){s.Add(v.Identifier.ToString(),h.Name,v.Name,Unit(v.SensorType),v.SensorType.ToString(),v.Value.Value,"LHM");}}foreach(var sub in h.SubHardware)Hardware(sub,s);}catch{}}
 static double Num(string s){double d;return double.TryParse(s.Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out d)?d:double.NaN;}
 void Nvidia(Snapshot s){try{
  var p=new ProcessStartInfo {FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"nvidia-smi.exe"),Arguments="--query-gpu=name,temperature.gpu,fan.speed,utilization.gpu,power.draw,memory.used,memory.total,clocks.current.graphics,clocks.current.memory --format=csv,noheader,nounits",UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
  using(var pr=Process.Start(p)){if(!pr.WaitForExit(2500)){pr.Kill();return;}if(pr.ExitCode!=0)return;var lines=pr.StandardOutput.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);int i=0;foreach(string line in lines){var a=line.Split(',');if(a.Length!=9)continue;string name=a[0].Trim();if(i==0)s.GPU=name;string prefix="nv"+i+"/";string[] nm={"Температура ядра","Скорость вентилятора","Загрузка GPU","Потребление GPU","Занято VRAM","Объём VRAM","Частота ядра","Частота памяти"};string[] units={"°C","%","%","W","MiB","MiB","MHz","MHz"};string[] types={"Temperature","Control","Load","Power","SmallData","SmallData","Clock","Clock"};string[] keys={"temp","fan","load","power","used","total","clock","memclock"};for(int j=0;j<nm.Length;j++)s.Add(prefix+keys[j],name,nm[j],units[j],types[j],Num(a[j+1]),"NVIDIA");i++;}}
 }catch{}}
 public Snapshot Sample(){Init();if(cachedFacts==null)cachedFacts=InventoryFacts.Read();var s=new Snapshot();s.Facts=cachedFacts;s.CPU=Reg(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString").Trim();s.Board=(Reg(@"HARDWARE\DESCRIPTION\System\BIOS","BaseBoardManufacturer")+" "+Reg(@"HARDWARE\DESCRIPTION\System\BIOS","BaseBoardProduct")).Trim();s.OS=WindowsName();try{s.Admin=new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}catch{}
  long idle,k,u;if(GetSystemTimes(out idle,out k,out u)){long total=k+u;if(!first&&total>lastTotal)s.Add("sys/cpu",s.CPU,"Загрузка процессора","%","Load",Math.Max(0,Math.Min(100,100.0*(1-(idle-lastIdle)/(double)(total-lastTotal)))),"Windows");lastIdle=idle;lastTotal=total;first=false;}
  Mem m=new Mem();m.Len=(uint)Marshal.SizeOf(typeof(Mem));if(GlobalMemoryStatusEx(ref m)){s.Add("sys/ram","Оперативная память","Загрузка RAM","%","Load",m.Load,"Windows");s.Add("sys/ramused","Оперативная память","Занято","GiB","Data",(m.Total-m.Avail)/1073741824.0,"Windows");s.Add("sys/ramtotal","Оперативная память","Всего","GiB","Data",m.Total/1073741824.0,"Windows");}
  if(lhmReady){foreach(var h in pc.Hardware)Hardware(h,s);}
  // AMD's unavailable MSR/SMU registers can return plausible-looking zero/default values.
  bool cpuTelemetry=s.Sensors.Any(x=>x.Type=="Temperature"&&(x.Id.StartsWith("/amdcpu")||x.Id.StartsWith("/intelcpu"))&&x.Value>0&&x.Value<125);
  if(!cpuTelemetry)s.Sensors.RemoveAll(x=>(x.Id.StartsWith("/amdcpu")||x.Id.StartsWith("/intelcpu"))&&(x.Type=="Temperature"||x.Type=="Voltage"||x.Type=="Power"||x.Type=="Current"||x.Type=="Clock"));
  s.Sensors.RemoveAll(x=>x.Type=="Temperature"&&(x.Value<=0||x.Value>150));
  Nvidia(s);
  foreach(var d in DriveInfo.GetDrives()){try{if(!d.IsReady||d.DriveType!=DriveType.Fixed)continue;string name=d.Name+" "+d.VolumeLabel;s.Add("disk/"+d.Name+"/used",name,"Занято","%","Load",100.0*(d.TotalSize-d.AvailableFreeSpace)/d.TotalSize,"Windows");s.Add("disk/"+d.Name+"/free",name,"Свободно","GiB","Data",d.AvailableFreeSpace/1073741824.0,"Windows");s.Add("disk/"+d.Name+"/total",name,"Объём","GiB","Data",d.TotalSize/1073741824.0,"Windows");}catch{}}
  DateTime now=DateTime.UtcNow; double sec=(now-netTime).TotalSeconds;foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){try{if(n.OperationalStatus!=OperationalStatus.Up||n.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;var st=n.GetIPv4Statistics();long[] old;if(net.TryGetValue(n.Id,out old)&&sec>0&&sec<60){s.Add("net/"+n.Id+"/rx",n.Name,"Приём","MiB/s","Throughput",Math.Max(0,(st.BytesReceived-old[0])/sec/1048576),"Windows");s.Add("net/"+n.Id+"/tx",n.Name,"Передача","MiB/s","Throughput",Math.Max(0,(st.BytesSent-old[1])/sec/1048576),"Windows");}net[n.Id]=new[]{st.BytesReceived,st.BytesSent};}catch{}}netTime=now;
  if(string.IsNullOrEmpty(s.GPU)){var g=s.Sensors.FirstOrDefault(x=>x.Id.StartsWith("/gpu"));if(g!=null)s.GPU=g.Device;}
  s.Status=libStatus+" · "+(s.Admin?"Администратор":"Обычный доступ");return s;
 }
 public void Dispose(){try{if(pc!=null)pc.Close();}catch{}}
}
class Stat {public double Min=double.PositiveInfinity,Max=double.NegativeInfinity;public Queue<double> History=new Queue<double>();public void Put(double d){Min=Math.Min(Min,d);Max=Math.Max(Max,d);History.Enqueue(d);while(History.Count>90)History.Dequeue();}}
class Tile:Control{
 public string Caption,Unit="",Description=""; public double? Value;public Color Accent;public double[] History=new double[0];public double? FixedMax;
 static readonly Font CapFont=new Font("Segoe UI Semibold",10),ValueFont=new Font("Segoe UI",25,FontStyle.Bold),DescFont=new Font("Segoe UI",9); public Tile(string cap,Color c){Caption=cap;Accent=c;DoubleBuffered=true;BackColor=Dashboard.PanelColor;ForeColor=Dashboard.Ink;}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Dashboard.Bg);int w=Width,h=Height;if(w<40||h<40)return;UIArt.Card(g,ClientRectangle,Accent);
  using(var brush=new SolidBrush(Accent))g.FillEllipse(brush,w-34,18,9,9);
  TextRenderer.DrawText(g,Caption,CapFont,new Rectangle(17,12,w-57,26),Dashboard.Muted,TextFormatFlags.EndEllipsis);
  string v=Value.HasValue?Value.Value.ToString(Value.Value>=100?"0":"0.#",CultureInfo.CurrentCulture)+" "+Unit:"—";
  TextRenderer.DrawText(g,v,ValueFont,new Rectangle(14,41,w-27,51),Dashboard.Ink,TextFormatFlags.EndEllipsis);
  TextRenderer.DrawText(g,Description,DescFont,new Rectangle(17,93,w-33,23),Dashboard.Muted,TextFormatFlags.EndEllipsis);
  if(History.Length>1&&h>142){float l=17,t=128,r=w-18,b=h-20;double max=FixedMax??Math.Max(1,History.Max()*1.12);
   using(var pen=new Pen(Color.FromArgb(36,73,61))){pen.DashStyle=DashStyle.Dot;for(int i=0;i<4;i++)g.DrawLine(pen,l,t+(b-t)*i/3,r,t+(b-t)*i/3);}
   var pts=History.Select((x,i)=>new PointF(l+(r-l)*i/(History.Length-1),b-(float)Math.Min(1,Math.Max(0,x/max))*(b-t))).ToArray();
   using(var brush=new LinearGradientBrush(new PointF(0,t),new PointF(0,b),Color.FromArgb(80,Accent),Color.FromArgb(9,Accent))){var poly=pts.Concat(new[]{new PointF(r,b),new PointF(l,b)}).ToArray();g.FillPolygon(brush,poly);}
   using(var halo=new Pen(Color.FromArgb(35,Accent),5))g.DrawLines(halo,pts);using(var pen=new Pen(Accent,2))g.DrawLines(pen,pts);
   using(var br=new SolidBrush(Accent))g.FillEllipse(br,pts[pts.Length-1].X-3,pts[pts.Length-1].Y-3,6,6);
  }
 }
}
class Dashboard:Form {
 public static Color Bg=Color.FromArgb(7,16,19),PanelColor=Color.FromArgb(13,29,29),Border=Color.FromArgb(38,77,67),Ink=Color.FromArgb(239,247,237),Muted=Color.FromArgb(143,180,167),Cyan=Color.FromArgb(107,244,145),Violet=Color.FromArgb(80,223,227),Gold=Color.FromArgb(247,195,106),Green=Color.FromArgb(164,245,114),Red=Color.FromArgb(255,120,116);
 MonitorEngine engine=new MonitorEngine();Dictionary<string,Stat> stats=new Dictionary<string,Stat>();Snapshot latest;Tile[] tiles;DataGridView grid;Tile detail;string selectedSensor;Label status,summary,alert,info;TextBox search;ComboBox filter;Panel body,home,sensors,inventory;HardwarePage cpuPage,boardPage;Button logBtn;System.Windows.Forms.Timer timer;bool busy,closing;string logPath;int errors;List<Button> nav=new List<Button>();
 public Dashboard(){Text="African Hardware Monitor";Size=new Size(1280,840);MinimumSize=new Size(1080,700);StartPosition=FormStartPosition.CenterScreen;BackColor=Bg;ForeColor=Ink;Font=new Font("Segoe UI",10);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 var rail=new Panel{Dock=DockStyle.Left,Width=248,BackColor=Color.FromArgb(8,20,19),Padding=new Padding(15)};Controls.Add(rail);
 var title=new BrandBadge();rail.Controls.Add(title);
 var sub=new Label{Text="",ForeColor=Muted,Dock=DockStyle.Top,Height=13,Font=new Font("Segoe UI",8)};rail.Controls.Add(sub);sub.BringToFront();title.BringToFront();
 body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(24,20,20,17),BackColor=Bg};Controls.Add(body);body.BringToFront();
 home=new Panel{Dock=DockStyle.Fill};sensors=new Panel{Dock=DockStyle.Fill,Visible=false};inventory=new Panel{Dock=DockStyle.Fill,Visible=false};body.Controls.Add(home);body.Controls.Add(sensors);body.Controls.Add(inventory);cpuPage=new HardwarePage(true);boardPage=new HardwarePage(false);body.Controls.Add(cpuPage);body.Controls.Add(boardPage);
 var navBox=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,Dock=DockStyle.Top,Height=244};rail.Controls.Add(navBox);navBox.BringToFront();title.BringToFront();sub.BringToFront();
 AddNav(navBox,"Обзор",home);AddNav(navBox,"Процессор",cpuPage);AddNav(navBox,"Материнская плата",boardPage);AddNav(navBox,"Датчики",sensors);AddNav(navBox,"Система",inventory);
 var bottom=new Label{Dock=DockStyle.Bottom,Height=0,Visible=false,ForeColor=Muted,Text="",Font=new Font("Segoe UI",9)};rail.Controls.Add(bottom);rail.Controls.SetChildIndex(bottom,0);rail.Controls.SetChildIndex(navBox,1);rail.Controls.SetChildIndex(sub,2);rail.Controls.SetChildIndex(title,3);
 status=new Label{Dock=DockStyle.Bottom,Height=34,ForeColor=Muted,Text="Подключение…",TextAlign=ContentAlignment.MiddleLeft};body.Controls.Add(status);status.SendToBack();
 BuildHome();BuildSensors();BuildInventory();ShowPage(home,nav[0]);timer=new System.Windows.Forms.Timer{Interval=2000};timer.Tick+=(a,b)=>RefreshData();Shown+=(a,b)=>{RefreshData();timer.Start();};FormClosing+=(a,b)=>{closing=true;timer.Stop();if(!busy)engine.Dispose();};
 }
 Label Heading(string txt){return new Label{Dock=DockStyle.Top,Height=47,Text=txt,Font=new Font("Segoe UI Semibold",23),ForeColor=Ink};}
 Button B(string txt,int w=154){var b=new Button{Text=txt,Width=w,Height=36,FlatStyle=FlatStyle.Flat,BackColor=PanelColor,ForeColor=Ink,Margin=new Padding(0,0,8,0),Cursor=Cursors.Hand};b.FlatAppearance.BorderColor=Border;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(30,62,48);return b;}
 void AddNav(FlowLayoutPanel f,string txt,Panel p){var b=B(txt,218);b.Height=43;b.Margin=new Padding(0,0,0,6);b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(12,0,0,0);b.Click+=(a,e)=>ShowPage(p,b);f.Controls.Add(b);nav.Add(b);}
 void ShowPage(Panel p,Button button){foreach(var pg in new Panel[]{home,sensors,inventory,cpuPage,boardPage})pg.Visible=pg==p;p.BringToFront();status.SendToBack();foreach(var n in nav){n.BackColor=n==button?Color.FromArgb(22,64,42):PanelColor;n.ForeColor=n==button?Cyan:Ink;}}
 void BuildHome(){var header=Heading("Обзор системы");summary=new Label{Dock=DockStyle.Top,Height=40,Text="Обнаружение оборудования…",ForeColor=Muted};alert=new Label{Dock=DockStyle.Bottom,Height=35,ForeColor=Gold,BackColor=PanelColor,Padding=new Padding(10,8,10,5),Text="Получение данных…",AutoEllipsis=true};
 var t=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=2,Padding=new Padding(0,8,0,5)};for(int i=0;i<3;i++)t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));for(int i=0;i<2;i++)t.RowStyles.Add(new RowStyle(SizeType.Percent,50));
 tiles=new[]{new Tile("Загрузка CPU",Cyan){FixedMax=100},new Tile("Температура CPU",Gold){FixedMax=100},new Tile("Загрузка GPU",Violet){FixedMax=100},new Tile("Температура GPU",Gold){FixedMax=100},new Tile("Оперативная память",Green){FixedMax=100},new Tile("Вентиляторы GPU",Green){FixedMax=100}};for(int i=0;i<tiles.Length;i++){tiles[i].Dock=DockStyle.Fill;tiles[i].Margin=new Padding(0,0,12,12);int[] columns={0,0,1,1,2,2};int[] rows={0,1,0,1,0,1};t.Controls.Add(tiles[i],columns[i],rows[i]);}
 home.Controls.Add(t);home.Controls.Add(alert);home.Controls.Add(summary);home.Controls.Add(header);home.Controls.SetChildIndex(t,0);home.Controls.SetChildIndex(alert,1);home.Controls.SetChildIndex(summary,2);home.Controls.SetChildIndex(header,3);}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,string l); void BuildSensors(){var header=Heading("Датчики");var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=48,WrapContents=false,Padding=new Padding(0,6,0,0)};search=new TextBox{Width=200,BackColor=PanelColor,ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle,Font=new Font("Segoe UI",11)};search.TextChanged+=(a,b)=>FillGrid();search.HandleCreated+=(a,b)=>SendMessage(search.Handle,0x1501,IntPtr.Zero,"Поиск датчика");filter=new ComboBox{Width=154,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=PanelColor,ForeColor=Ink,FlatStyle=FlatStyle.Flat};filter.Items.AddRange(new object[]{"Все датчики","Температуры","Вентиляторы","Нагрузка","Частоты","Питание","Накопители / RAM","Сеть"});filter.DrawMode=DrawMode.OwnerDrawFixed;filter.ItemHeight=20;filter.DrawItem+=(a,e)=>{if(e.Index<0)return;using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(22,64,42):PanelColor))e.Graphics.FillRectangle(b,e.Bounds);TextRenderer.DrawText(e.Graphics,Convert.ToString(filter.Items[e.Index]),filter.Font,e.Bounds,Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);};filter.SelectedIndex=0;filter.SelectedIndexChanged+=(a,b)=>FillGrid();var reset=B("Сброс мин./макс.",145);reset.Click+=(a,b)=>{stats.Clear();FillGrid();};var csv=B("Экспорт CSV",120);csv.Click+=(a,b)=>Export(false);logBtn=B("● Запись CSV",135);logBtn.Click+=(a,b)=>ToggleLog();bar.Controls.AddRange(new Control[]{search,filter,reset,csv,logBtn});
 grid=new DataGridView{Dock=DockStyle.Fill,BackgroundColor=PanelColor,BorderStyle=BorderStyle.None,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,EnableHeadersVisualStyles=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,GridColor=Border};grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(19,52,44);grid.ColumnHeadersDefaultCellStyle.ForeColor=Ink;grid.ColumnHeadersHeight=35;grid.DefaultCellStyle.BackColor=PanelColor;grid.DefaultCellStyle.ForeColor=Ink;grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(30,75,55);grid.DefaultCellStyle.SelectionForeColor=Ink;grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(15,37,35);grid.RowTemplate.Height=29;grid.Columns.Add("dev","Устройство");grid.Columns.Add("name","Датчик");grid.Columns.Add("now","Сейчас");grid.Columns.Add("min","Мин.");grid.Columns.Add("max","Макс.");grid.Columns.Add("source","Источник");grid.Columns[0].FillWeight=130;grid.Columns[1].FillWeight=145;for(int i=2;i<6;i++)grid.Columns[i].FillWeight=65;
 detail=new Tile("График выбранного датчика",Cyan){Dock=DockStyle.Bottom,Height=160,Visible=true,Description="Выбери строку в таблице"};
 grid.CellClick+=(a,e)=>{if(e.RowIndex>=0){selectedSensor=Convert.ToString(grid.Rows[e.RowIndex].Tag);UpdateDetail();}};
 sensors.Controls.Add(grid);sensors.Controls.Add(detail);sensors.Controls.Add(bar);sensors.Controls.Add(header);sensors.Controls.SetChildIndex(grid,0);sensors.Controls.SetChildIndex(detail,1);sensors.Controls.SetChildIndex(bar,2);sensors.Controls.SetChildIndex(header,3);}
 void BuildInventory(){var header=Heading("Паспорт компьютера");info=new Label{Dock=DockStyle.Fill,Font=new Font("Segoe UI",12),ForeColor=Ink,BackColor=PanelColor,Padding=new Padding(20),AutoEllipsis=true,Text="Сбор данных…"};var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=55,Padding=new Padding(0,8,0,0)};var report=B("Сохранить отчёт",175);report.Click+=(a,b)=>Export(true);var copy=B("Копировать",140);copy.Click+=(a,b)=>{if(latest!=null)Clipboard.SetText(Report());};bar.Controls.AddRange(new Control[]{report,copy});inventory.Controls.Add(info);inventory.Controls.Add(bar);inventory.Controls.Add(header);inventory.Controls.SetChildIndex(info,0);inventory.Controls.SetChildIndex(bar,1);inventory.Controls.SetChildIndex(header,2);}
 static string F(double v,string u){return v.ToString(Math.Abs(v)>=1000?"0":"0.##",CultureInfo.CurrentCulture)+" "+u;}
 async void RefreshData(){if(busy||closing)return;busy=true;try{var s=await Task.Run(()=>engine.Sample());if(closing)return;latest=s;foreach(var r in s.Sensors){Stat st;if(!stats.TryGetValue(r.Id,out st)){st=new Stat();stats[r.Id]=st;}st.Put(r.Value);}errors=0;UpdateUI();if(logPath!=null)try{SaveCsv(logPath,true);}catch(Exception e){logPath=null;logBtn.Text="● Запись CSV";status.Text="Запись остановлена: "+e.Message;}}catch(Exception e){errors++;status.Text="Ошибка опроса ("+errors+"): "+e.Message;}finally{busy=false;if(closing)engine.Dispose();}}
 Reading SelectCpuTemp(){if(latest==null)return null;var rs=latest.Sensors.Where(x=>x.Type=="Temperature"&&(x.Id.StartsWith("/amdcpu")||x.Id.StartsWith("/intelcpu")||x.Device==latest.CPU)).ToList();return rs.FirstOrDefault(x=>x.Name.IndexOf("Package",StringComparison.OrdinalIgnoreCase)>=0||x.Name.IndexOf("Tctl",StringComparison.OrdinalIgnoreCase)>=0)??rs.OrderByDescending(x=>x.Value).FirstOrDefault();}
 void TileSet(Tile t,Reading r,string desc){t.Value=r==null?(double?)null:r.Value;t.Unit=r==null?"":r.Unit;t.Description=r==null?"Датчик недоступен":desc;t.History=r!=null&&stats.ContainsKey(r.Id)?stats[r.Id].History.ToArray():new double[0];t.Invalidate();}
 void UpdateUI(){var s=latest;summary.Text=s.CPU+"  •  "+s.GPU;var ct=SelectCpuTemp();var gpuTemp=s.Find("nv0/temp")??s.Sensors.FirstOrDefault(x=>x.Type=="Temperature"&&x.Id.StartsWith("/gpu"));var gpuLoad=s.Find("nv0/load")??s.Sensors.FirstOrDefault(x=>x.Type=="Load"&&x.Id.StartsWith("/gpu")&&x.Name.Contains("Core"));var fan=s.Find("nv0/fan")??s.Sensors.FirstOrDefault(x=>x.Type=="Control"&&x.Id.StartsWith("/gpu"));var gpuRpm=s.Sensors.FirstOrDefault(x=>x.Type=="Fan"&&x.Device==s.GPU&&x.Value>=0);
 var power=s.Find("nv0/power");var used=s.Find("sys/ramused");var total=s.Find("sys/ramtotal");TileSet(tiles[0],s.Find("sys/cpu"),Environment.ProcessorCount+" логических потоков");TileSet(tiles[1],ct,ct==null?"":ct.Name);TileSet(tiles[2],gpuLoad,power==null?"Графический процессор":"Потребление "+F(power.Value,power.Unit));TileSet(tiles[3],gpuTemp,"Температура ядра GPU");TileSet(tiles[4],s.Find("sys/ram"),used!=null&&total!=null?F(used.Value,"GiB")+" из "+F(total.Value,"GiB"):"Физическая память");TileSet(tiles[5],fan,gpuRpm==null?"Уровень скорости, не RPM":F(gpuRpm.Value,"RPM"));
 var hot=new List<string>();if(ct!=null&&ct.Value>=85)hot.Add("CPU ≥ 85°C");if(gpuTemp!=null&&gpuTemp.Value>=83)hot.Add("GPU ≥ 83°C");if(hot.Count>0){alert.Visible=true;alert.ForeColor=Red;alert.Text="Высокая температура: "+string.Join(" · ",hot);}else if(ct==null){alert.Visible=true;alert.ForeColor=Gold;alert.Text="Температура CPU недоступна · Подробнее в разделе «Процессор».";}else{alert.Visible=false;alert.Text="";}
 status.Text="●  "+s.Sensors.Count+" показаний  ·  "+DateTime.Now.ToString("HH:mm:ss")+(logPath!=null?"  ·  Запись CSV":"");FillGrid();
 cpuPage.UpdateFacts(s,ct);boardPage.UpdateFacts(s,ct);info.Text="ПРОЦЕССОР\r\n"+s.CPU+"\r\n"+Environment.ProcessorCount+" логических потоков\r\n\r\nМАТЕРИНСКАЯ ПЛАТА\r\n"+s.Board+"\r\n\r\nВИДЕОКАРТА\r\n"+s.GPU+"\r\n\r\nОПЕРАТИВНАЯ ПАМЯТЬ\r\n"+(total==null?"Недоступно":F(total.Value,"GiB"))+"\r\n\r\nWINDOWS\r\n"+s.OS+"  /  "+(Environment.Is64BitOperatingSystem?"x64":"x86")+"\r\n\r\nДАТЧИКИ\r\n"+s.Status+"\r\n"+s.Sensors.Count+" активных показаний. "+(ct==null?"Температура CPU недоступна; для части датчиков нужен PawnIO и доступ администратора.":"")+"\r\n\r\nAFRICAN HARDWARE MONITOR 1.1.2";
 }
 bool Included(Reading r){string f=filter.SelectedItem==null?"":filter.SelectedItem.ToString();if(f=="Температуры"&&r.Type!="Temperature")return false;if(f=="Вентиляторы"&&r.Type!="Fan"&&r.Type!="Control")return false;if(f=="Нагрузка"&&r.Type!="Load")return false;if(f=="Частоты"&&r.Type!="Clock"&&r.Type!="Frequency")return false;if(f=="Питание"&&r.Type!="Power"&&r.Type!="Voltage"&&r.Type!="Current")return false;if(f=="Накопители / RAM"&&r.Type!="Data"&&r.Type!="SmallData"&&!r.Id.StartsWith("disk/")&&!r.Id.Contains("storage")&&!r.Id.Contains("ram"))return false;if(f=="Сеть"&&!r.Id.StartsWith("net/"))return false;return (r.Device+" "+r.Name+" "+r.Type+" "+r.Source+" "+r.Id).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0;}
 void FillGrid(){if(latest==null||grid==null||search==null||filter==null)return;int scroll=grid.FirstDisplayedScrollingRowIndex;grid.SuspendLayout();grid.Rows.Clear();foreach(var r in latest.Sensors.Where(Included).OrderBy(x=>x.Device).ThenBy(x=>x.Type=="Temperature"?0:x.Type=="Fan"?1:x.Type=="Control"?2:x.Type=="Load"?3:x.Type=="Clock"?4:5).ThenBy(x=>x.Name)){Stat st;stats.TryGetValue(r.Id,out st);int idx=grid.Rows.Add(r.Device,r.Name,F(r.Value,r.Unit),st==null?"—":F(st.Min,r.Unit),st==null?"—":F(st.Max,r.Unit),r.Source);grid.Rows[idx].Tag=r.Id;if(r.Id==selectedSensor)grid.Rows[idx].Selected=true;grid.Rows[idx].Cells[2].Style.ForeColor=r.Type=="Temperature"?(r.Value>=85?Red:Gold):r.Type=="Fan"||r.Type=="Control"?Cyan:Green;}if(scroll>=0&&scroll<grid.Rows.Count)try{grid.FirstDisplayedScrollingRowIndex=scroll;}catch{}grid.ResumeLayout();UpdateDetail();}
 void UpdateDetail(){if(detail==null||latest==null)return;var r=latest.Sensors.FirstOrDefault(x=>x.Id==selectedSensor);if(r==null)return;detail.Caption=r.Device+"  /  "+r.Name;detail.Accent=r.Type=="Temperature"?Gold:Cyan;detail.FixedMax=r.Unit=="%"||r.Unit=="°C"?100.0:(double?)null;Stat st;stats.TryGetValue(r.Id,out st);TileSet(detail,r,st==null?r.Source:"Мин.: "+F(st.Min,r.Unit)+"    Макс.: "+F(st.Max,r.Unit)+"    /    История до 3 минут");}
 static string Q(string x){return "\""+(x??"").Replace("\"","\"\"")+"\"";}
 void SaveCsv(string filename,bool append){if(latest==null)return;bool header=!append||!File.Exists(filename);using(var w=new StreamWriter(filename,append,new UTF8Encoding(true))){if(header)w.WriteLine("timestamp;device;sensor;value;unit;min;max;source;id");foreach(var r in latest.Sensors){Stat st;stats.TryGetValue(r.Id,out st);w.WriteLine(string.Join(";",new[]{Q(DateTime.Now.ToString("o")),Q(r.Device),Q(r.Name),r.Value.ToString("0.####",CultureInfo.InvariantCulture),Q(r.Unit),st==null?"":st.Min.ToString("0.####",CultureInfo.InvariantCulture),st==null?"":st.Max.ToString("0.####",CultureInfo.InvariantCulture),Q(r.Source),Q(r.Id)}));}}}
 string Report(){return "African Hardware Monitor 1.1.2\r\n"+DateTime.Now.ToString("f")+"\r\n\r\n"+info.Text+"\r\n\r\n"+(latest.Facts==null?"":latest.Facts.TextReport())+"\r\n\r\nТЕЛЕМЕТРИЯ\r\n"+string.Join("\r\n",latest.Sensors.Select(x=>x.Device+" / "+x.Name+": "+F(x.Value,x.Unit)+" ["+x.Source+"]"));}
 void Export(bool report){if(latest==null)return;using(var d=new SaveFileDialog{Filter=report?"Текстовый отчёт (*.txt)|*.txt":"CSV (*.csv)|*.csv",FileName="AHM_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+(report?".txt":".csv")})if(d.ShowDialog()==DialogResult.OK){try{if(report)File.WriteAllText(d.FileName,Report(),new UTF8Encoding(true));else SaveCsv(d.FileName,false);MessageBox.Show("Файл сохранён.","AHM",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception e){MessageBox.Show(e.Message);}}}
 void ToggleLog(){if(logPath!=null){logPath=null;logBtn.Text="● Запись CSV";return;}using(var d=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="AHM_log_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".csv"})if(d.ShowDialog()==DialogResult.OK){try{SaveCsv(d.FileName,false);logPath=d.FileName;logBtn.Text="■ Стоп записи";}catch(Exception e){MessageBox.Show(e.Message);}}}
}
}