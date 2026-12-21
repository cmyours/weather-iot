using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Net.Http;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Globalization;
using System.Diagnostics;

public class Settings {
    public int City = 1, Minute = 480;
    public bool Enabled;
    public string Last = "";
    public string Key(DateTime day) {
        return day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+"-"+City+"-"+Minute;
    }
    public DateTime Next(DateTime now) {
        var time = now.Date.AddMinutes(Minute);
        return time < now || Last == Key(time) ? time.AddDays(1) : time;
    }
    public bool Due(DateTime now) {
        return Enabled && now.Hour*60+now.Minute==Minute && Last!=Key(now);
    }
}
public class Report {
    public class Current {
        public string time;
        public double? temperature_2m, apparent_temperature;
    }
    public string city, sky;
    public Current current;
    public string[] tips;
    public string Format(string expected,DateTime now) {
        if(city!=expected || current==null || !current.temperature_2m.HasValue || tips==null || string.IsNullOrEmpty(sky)) throw new InvalidDataException();
        var at=DateTime.ParseExact(current.time,"yyyy-MM-dd'T'HH:mm",CultureInfo.InvariantCulture);
        if((now-at).TotalMinutes>90 || (at-now).TotalMinutes>10) throw new InvalidDataException();
        string feels=current.apparent_temperature.HasValue ? "  |  체감 "+current.apparent_temperature+"°C" : "";
        return city+"  |  "+sky+"  |  "+current.temperature_2m+"°C"+feels+"\r\n\r\n"+at.ToString("MM-dd HH:mm",CultureInfo.InvariantCulture)+" 기준  ·  Open-Meteo\r\n\r\n"+string.Join("\r\n",tips);
    }
}
class Alarm : Form {
    static readonly string[] ids="chungju seoul paju busan incheon daejeon cheongju daegu gwangju jeju suwon gangneung".Split(' ');
    static readonly string[] names="충주 서울 파주 부산 인천 대전 청주 대구 광주 제주 수원 강릉".Split(' ');
    const string Home="https://weather-iot-tawny.vercel.app/";
    static readonly HttpClient http=new HttpClient{Timeout=TimeSpan.FromSeconds(13)};
    static readonly JavaScriptSerializer json=new JavaScriptSerializer();
    static readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WeatherIoT","alarm.json");
    static DateTime Now { get {return DateTime.UtcNow.AddHours(9);} }
    Settings saved=new Settings();
    ComboBox city=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
    DateTimePicker time=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="HH:mm",ShowUpDown=true};
    Label status=new Label(), clock=new Label(), info=new Label();
    Button test=new Button(), stop=new Button();
    Timer timer=new Timer{Interval=1000};
    NotifyIcon tray=new NotifyIcon();
    bool quitting;
    int generation;
    static Color blue=Color.FromArgb(28,91,185), ink=Color.FromArgb(22,46,81);
    static void Place(Control parent, Control c,string label,int x,int y,int w,int h){
        if(label!=null)c.Text=label;
        c.SetBounds(x,y,w,h);
        parent.Controls.Add(c);
    }
    static void ActionButton(Form f,Button b,string label,int x,int y,int w,bool main,EventHandler click){
        b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0;
        b.ForeColor=main?Color.White:blue; b.BackColor=main?blue:Color.FromArgb(225,237,255);
        b.Cursor=Cursors.Hand; b.Click+=click;
        Place(f,b,label,x,y,w,43);
    }
    static void Style(Form f,int h,string caption){
        f.Font=new Font("Malgun Gothic",10);
        f.AutoScaleMode=AutoScaleMode.Dpi;
        f.AutoScaleDimensions=new SizeF(96,96);
        f.Text=caption; f.BackColor=Color.White; f.ForeColor=ink;
        f.FormBorderStyle=FormBorderStyle.FixedSingle; f.MaximizeBox=false;
        f.StartPosition=FormStartPosition.CenterScreen; f.ClientSize=new Size(474,h);
        f.Icon=SystemIcons.Information;
    }
    public Alarm(bool preview=false){
        SuspendLayout();
        Style(this,435,"날씨 한눈에  |  매일 날씨 알림");
        if(!preview && File.Exists(file))try{
            var r=json.Deserialize<Settings>(File.ReadAllText(file));
            if(r.City<0 || r.City>=names.Length || r.Minute<0 || r.Minute>=1440)throw new InvalidDataException();
            saved=r;
        }catch{info.Text="저장된 설정을 읽지 못했어요. 다시 저장해 주세요.";}
        Place(this,new Label{Font=new Font(Font.FontFamily,17,FontStyle.Bold)},"매일 날씨 알림",24,20,265,45);
        clock.TextAlign=ContentAlignment.MiddleRight;
        Place(this,clock,"",280,21,168,36);
        status.BackColor=Color.FromArgb(236,244,255); status.ForeColor=blue;
        status.TextAlign=ContentAlignment.MiddleCenter;
        Place(this,status,"",26,74,422,52);
        Place(this,new Label(),"지역",26,148,200,26);
        Place(this,new Label(),"알림 시각 (한국 시간)",244,148,208,26);
        city.Items.AddRange(names);city.SelectedIndex=saved.City;
        time.Value=Now.Date.AddMinutes(saved.Minute);
        Place(this,city,null,26,177,198,34);
        Place(this,time,null,244,177,204,34);
        ActionButton(this,new Button(),"매일 알림 저장",26,231,179,true,(s,e)=>Save(true));
        ActionButton(this,test,"지금 테스트",215,231,123,false,async(s,e)=>{
            test.Enabled=false;
            await Send(city.SelectedIndex,true,generation);
            if(!IsDisposed)test.Enabled=true;
        });
        ActionButton(this,stop,"알림 끄기",348,231,100,false,(s,e)=>Save(false));
        Place(this,info,null,26,290,422,53);
        Place(this,new Label{ForeColor=Color.SlateGray},"알림을 켜고 창을 닫으면 트레이에서 계속 실행돼요.\r\nPC가 꺼져 있거나 절전 중이면 알림이 울리지 않아요.",26,349,430,62);
        ResumeLayout(true);
        if(preview)return;
        tray.Text="날씨 한눈에";tray.Icon=Icon;
        var menu=new ContextMenuStrip();
        menu.Items.Add("알림 설정",null,(s,e)=>Restore());
        menu.Items.Add("완전히 종료",null,(s,e)=>{quitting=true;Close();});
        tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Restore();tray.Visible=true;
        FormClosing+=(s,e)=>{
            if(!quitting && saved.Enabled && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
        };
        FormClosed+=(s,e)=>{quitting=true;timer.Stop();tray.Visible=false;tray.Dispose();};
        timer.Tick+=(s,e)=>TickClock(); timer.Start();
        Shown+=(s,e)=>TickClock();
    }
    void Restore(){Show();WindowState=FormWindowState.Normal;Activate();}
    static void Store(Settings data){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file+".tmp",json.Serialize(data));
        if(File.Exists(file))File.Replace(file+".tmp",file,null);
        else File.Move(file+".tmp",file);
    }
    void Save(bool enable){
        var next=new Settings{Enabled=enable,City=city.SelectedIndex,Minute=time.Value.Hour*60+time.Value.Minute,Last=saved.Last};
        try{Store(next);}catch{MessageBox.Show("설정을 저장하지 못했습니다. 기존 예약을 유지합니다.");return;}
        generation++;saved=next;info.Text=enable?"예약을 저장했어요. 변경한 뒤에는 다시 저장해 주세요.":"매일 알림을 껐어요.";
        TickClock();
    }
    async void TickClock(){
        var now=Now;
        clock.Text="현재  "+now.ToString("HH:mm:ss");
        stop.Enabled=saved.Enabled;
        bool due=saved.Due(now);
        if(due){
            saved.Last=saved.Key(now);
            try{Store(saved);}catch{info.Text="실행 기록을 저장하지 못했어요.";}
        }
        status.Text=saved.Enabled?names[saved.City]+"   ·   다음 알림  "+saved.Next(now).ToString("MM월 dd일  HH:mm"):"예약된 알림이 없습니다";
        if(due)await Send(saved.City,false,generation);
    }
    async Task Send(int index,bool demo,int version){
        info.Text=names[index]+" 날씨를 조회하고 있어요…";
        string text=null;
        for(int n=0;n<2;n++){
            try{
                var raw=await http.GetStringAsync(Home+"api/weather?city="+ids[index]);
                text=json.Deserialize<Report>(raw).Format(names[index],Now);
                break;
            }catch{ }
            if(n==0)await Task.Delay(1500);
        }
        if(quitting || (!demo && version!=generation))return;
        info.Text=Now.ToString("HH:mm")+"  "+names[index]+(text==null?" 날씨 조회 실패":" 알림을 표시했어요.");
        Popup(text??(names[index]+"의 최신 날씨를 가져오지 못했어요.\r\n인터넷 연결과 PC 시간을 확인해 주세요."),demo);
    }
    void Popup(string body,bool demo){
        var f=BuildPopup(body,demo);
        f.Show();
        System.Media.SystemSounds.Asterisk.Play();
    }
    Form BuildPopup(string body,bool demo){
        var f=new Form{TopMost=true};
        f.SuspendLayout(); Style(f,340,demo?"날씨 알림 테스트":"오늘의 날씨");
        Place(f,new Label{Font=new Font(Font.FontFamily,15,FontStyle.Bold),ForeColor=blue},demo?"테스트 알림":"오늘의 외출 준비",24,20,430,42);
        var parts=body.Split(new[]{"\r\n\r\n"},3,StringSplitOptions.None);
        bool valid=parts.Length==3;
        Place(f,new Label{Font=new Font(Font.FontFamily,11,FontStyle.Bold)},parts[0].Split('\r')[0],26,69,422,28);
        if(valid)Place(f,new Label{ForeColor=Color.FromArgb(79,99,125)},parts[1],26,111,422,24);
        string tips=valid?parts[2].Replace("체감온도가 영하권이거나 0°C예요. 두꺼운 외투를 추천해요.","두꺼운 외투를 챙기세요.").Replace("지금 강수가 있어요. 우산을 챙기세요.","우산을 챙기세요.").Replace("바람이 강해요. 바람막이를 챙기세요.","강풍에 대비해 바람막이를 챙기세요.").Replace("쌀쌀한 날씨예요. 겉옷을 챙기세요.","겉옷을 챙기세요.").Replace("더운 날씨예요. 가벼운 옷을 추천해요.","가벼운 옷을 추천해요."):"인터넷 연결과 PC 시간을 확인해 주세요.";
        var box=new Label{Name="Advice",AutoSize=false,BackColor=Color.FromArgb(236,244,255),ForeColor=ink,Padding=new Padding(16,8,16,8),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,Font=new Font(Font.FontFamily,11)};
        Place(f,box,tips,26,149,422,104);
        var ok=new Button();
        ActionButton(f,ok,"확인",260,273,188,true,(s,e)=>f.Close());
        ActionButton(f,new Button(),"날씨 한눈에 열기",26,273,220,false,(s,e)=>{try{Process.Start(Home);}catch{MessageBox.Show(Home);}});
        f.AcceptButton=ok; f.ResumeLayout(true); f.ActiveControl=ok; return f;
    }
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
        if(args.Length==1 && args[0]=="--check")return Check();
        bool first;
        using(var mutex=new System.Threading.Mutex(true,@"Local\WeatherIoT-Daily-Alarm",out first)){
            if(!first){MessageBox.Show("이미 실행 중입니다. 작업 표시줄의 숨겨진 아이콘에서 날씨 한눈에를 열어 주세요.");return 0;}
            Application.Run(new Alarm());
            GC.KeepAlive(mutex);
        }
        return 0;
    }
    static int Check(){
        var now=new DateTime(2026,12,31,23,59,35);
        var s=new Settings{Minute=1439};
        if(s.Due(now))return 1;
        s.Enabled=true;
        if(!s.Due(now)||s.Due(now.AddMinutes(-1)))return 2;
        s.Last=s.Key(now);
        s=json.Deserialize<Settings>(json.Serialize(s));
        if(s.Due(now)||!s.Due(now.AddDays(1))||s.Next(now).Day!=1)return 3;
        var report=new Report{city="서울",sky="맑음",current=new Report.Current{time="2026-12-31T23:45",temperature_2m=1},tips=new[]{"외투"}};
        if(!json.Deserialize<Report>(json.Serialize(report)).Format("서울",now).Contains("외투"))return 4;
        report.current.apparent_temperature=-0.9;
        if(!report.Format("서울",now).Contains("°C\r\n\r\n12-31 23:45"))return 7;
        try{report.Format("서울",now.AddHours(2));return 5;}catch(InvalidDataException){}
        using(var f=new Alarm(true)){
            if(f.city.Items.Count!=12 || f.city.SelectedIndex!=1 || ids[f.city.SelectedIndex]!="seoul" || json.Deserialize<Settings>("{\"City\":0}").City!=0)return 6;
            f.TickClock();
            report.current.temperature_2m=2.4;
            report.sky="구름 조금";
            report.tips=new[]{"체감온도가 영하권이거나 0°C예요. 두꺼운 외투를 추천해요."};
            for(int i=1;i<=2;i++){
                if(i==2)report.tips=new[]{"15시 강수 확률이 100%예요. 우산을 챙기세요.",report.tips[0],"바람이 강해요. 바람막이를 챙기세요."};
                using(var popup=f.BuildPopup(report.Format("서울",now),false))
                using(var image=new Bitmap(popup.ClientSize.Width,popup.ClientSize.Height)){
                    var advice=popup.Controls["Advice"];
                    if(advice.GetPreferredSize(new Size(advice.Width,0)).Height>advice.Height)return 8;
                    using(var g=Graphics.FromImage(image))g.Clear(Color.White);
                    foreach(Control child in popup.Controls)child.DrawToBitmap(image,child.Bounds);
                    image.Save("preview"+i+".png");
                }
            }
            using(var b=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
                using(var g=Graphics.FromImage(b))g.Clear(Color.White);
                foreach(Control control in f.Controls)control.DrawToBitmap(b,control.Bounds);
                b.Save("check.png");
            }
        }
        return 0;
    }
}
