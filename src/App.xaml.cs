global using System.Windows;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
global using System.Windows.Controls;
global using System.Windows.Threading;
global using System.Windows.Controls.Primitives;
global using System.Windows.Documents;
using System.Media;
namespace Revival;
public partial class App : Application {
    protected override async void OnStartup(StartupEventArgs e){
        base.OnStartup(e);ShutdownMode=ShutdownMode.OnExplicitShutdown;
        try{
#if CHECKS
            if(e.Args.Length==2 && e.Args[0]=="--chat-check"){
                await CheckChat(e.Args[1]);Shutdown();return;
            }
#else
            if(e.Args.Length!=0){Shutdown();return;}
#endif
            await Launch(e.Args);
        }catch(Exception ex){
#if CHECKS
            if(e.Args.Length==2&&e.Args[0] is "--shell-check" or "--chat-check")File.WriteAllText(Path.Combine(e.Args[1],"failure.txt"),ex.ToString());
            else
#endif
            MessageBox.Show(ex.Message,"Tunngle Revival");
            Shutdown(1);
        }
    }
}

public class Profile {
    public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TunngleRevivalChat");
    static string FileName=>Path.Combine(Folder,"profile.json");
    public string Name {get;set;}="Player"+Random.Shared.Next(1000,10000);
    public bool CloseToTray {get;set;}=true;
    public bool AutoOnline {get;set;}
    public string Group {get;set;}="";
    public HashSet<string> Favorites {get;set;}=[];
    public HashSet<string> Friends {get;set;}=[];
    public HashSet<string> Blocked {get;set;}=[];
    public bool Sound {get;set;}=true;
    public bool Compact {get;set;}
    public bool Empty {get;set;}
    public string Skin {get;set;}="Grey";
    public string Sort {get;set;}="Name";
    public bool Desc {get;set;}
    public static Profile Load(){
        try{return JsonSerializer.Deserialize<Profile>(File.ReadAllText(FileName))??new();}
        catch{return new();}
    }
    public void Save(){
        Directory.CreateDirectory(Folder);string path=FileName+"."+Environment.ProcessId+".tmp";
        File.WriteAllText(path,JsonSerializer.Serialize(this));File.Move(path,FileName,true);
    }
}
public partial class Desktop:Window {
    internal Profile prefs;
    internal Client? client;
    internal Player[] people=[];
    internal Room[] rooms=Catalog.All;
    internal string room="",view="Rooms",genre="Shooter",side="Tunngle News";
    string nick=>people.FirstOrDefault(p=>p.Id==client?.Id)?.Name??prefs.Name;
    bool closing,openShooters=true;
    int page;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
    readonly Dictionary<string,Button> nav=[];
    readonly Dictionary<string,Button> branches=[];
    readonly Dictionary<int,SoundPlayer> audio=[];
    static SolidColorBrush ColorOf(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    static Brush Res(string key)=>(Brush)Application.Current.Resources[key];
    static BitmapSource Img(string file)=>new BitmapImage(new Uri("pack://application:,,,/Media/"+file));
    static CroppedBitmap Slice(string name,int x,int y,int width,int height)=>new(Img(name),new(x,y,width,height));
    static BitmapSource Transparent(BitmapSource img){
        var b=new FormatConvertedBitmap(img,PixelFormats.Bgra32,null,0);
        var bytes=new byte[b.PixelWidth*b.PixelHeight*4];b.CopyPixels(bytes,b.PixelWidth*4,0);
        for(int i=0;i<bytes.Length;i+=4)if(bytes[i]>240 && bytes[i+1]<10 && bytes[i+2]>240)bytes[i+3]=0;
        return BitmapSource.Create(b.PixelWidth,b.PixelHeight,96,96,PixelFormats.Bgra32,null,bytes,b.PixelWidth*4);
    }
    static Image IconImage(int n)=>new(){Source=Transparent(Img("i"+n+".bmp")),Width=16,Height=16};
    static TextBlock Text(string text,bool strong=false,int pad=5)=>new(){
        Text=text,TextWrapping=TextWrapping.Wrap,Margin=new(pad),VerticalAlignment=VerticalAlignment.Center,FontWeight=strong?FontWeights.Bold:FontWeights.Normal};
    static Button Btn(string label,Action action,double width=double.NaN,bool red=false){
        var b=new Button{Content=label,Width=width};
        if(red){b.Background=Res("hot");b.Foreground=Brushes.White;}
        b.Click+=(_,_)=>action();return b;
    }
    static Button Bare(string label,Action action,double width=double.NaN){
        var b=Btn(label,action,width);b.Background=Brushes.Transparent;b.Margin=new(0);b.Padding=new(4,0,4,0);b.Height=21;return b;
    }
    static StackPanel Stack(params UIElement[] elements){
        var s=new StackPanel();foreach(var el in elements)s.Children.Add(el);return s;
    }
    static StackPanel Line(params UIElement[] elements){var s=Stack(elements);s.Orientation=Orientation.Horizontal;return s;}
    static ScrollViewer Scroll(UIElement e)=>new(){Content=e,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    static DockPanel Docked(UIElement? top,UIElement middle,UIElement? bottom=null){
        var d=new DockPanel();
        if(top!=null){DockPanel.SetDock(top,Dock.Top);d.Children.Add(top);}
        if(bottom!=null){DockPanel.SetDock(bottom,Dock.Bottom);d.Children.Add(bottom);}
        d.Children.Add(middle);return d;
    }
    static Border Header(string s){
        var t=Text(s,true,5);t.Foreground=Brushes.White;t.TextWrapping=TextWrapping.NoWrap;t.TextTrimming=TextTrimming.CharacterEllipsis;
        return new(){Background=Res("metal"),Child=t,Height=26,ToolTip=s};
    }
    static TextBox Field(string value="",int max=64)=>new(){Text=value,MaxLength=max,Margin=new(5,2,5,4)};
    static CheckBox Check(string label,bool value,Action<bool> apply){
        var b=new CheckBox{Content=label,IsChecked=value};b.Click+=(_,_)=>apply(b.IsChecked==true);return b;
    }
    void Alert(string msg)=>MessageBox.Show(this,msg,"Tunngle Revival",MessageBoxButton.OK,MessageBoxImage.Information);
    bool Confirm(string msg)=>MessageBox.Show(this,msg,"Tunngle Revival",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;
    void Copy(string text){try{Clipboard.SetText(text);}catch{Alert("The clipboard is busy. Please try again.");}}
    void Save(){try{prefs.Save();}catch(Exception e){Alert("Unable to save this profile. "+e.Message);}}
    void Sound(int n){if(!prefs.Sound)return;try{
        if(!audio.ContainsKey(n))audio[n]=new SoundPlayer(Application.GetResourceStream(new Uri("pack://application:,,,/Media/i"+n+".wav")).Stream);
        audio[n].Play();
    }catch{}}
    void StyleShell(){
        var r=Application.Current.Resources;
        bool light=prefs.Skin=="White";
        r["panel"]=ColorOf(light?"#FDFDFD":prefs.Skin=="Black"?"#080808":"#212121");
        r["captionInk"]=ColorOf(light?"#202020":"#E0E0E0");
        r["ink"]=ColorOf(light?"#171717":"#D7D7D7");
        r["subtle"]=ColorOf(light?"#555555":"#AAAAAA");
        r["normal"]=light?new LinearGradientBrush(Colors.White,Colors.Silver,90):new ImageBrush(Slice("skin.bmp",399,266,69,25));
        r["hot"]=new ImageBrush(Slice("skin.bmp",327,293,69,25));
        Shell.Background=prefs.Skin=="Grey"?new ImageBrush(Img("main.bmp")):ColorOf(light?"#CBCBCB":"#101010");
        Mute.Content=IconImage(prefs.Sound?120:119);
        Banner.Visibility=Lower.Visibility=prefs.Compact ? Visibility.Collapsed:Visibility.Visible;
    }
    public Desktop():this(Profile.Load()){}
    internal Desktop(Profile profile){
        prefs=profile;
        InitializeComponent();StyleShell();BigShield.Source=SmallShield.Source=Transparent(Slice("shield.bmp",0,0,64,68));
        for(int i=-100;i<920;i+=18)Backdrop.Children.Add(new System.Windows.Shapes.Line{X1=i,Y1=88,X2=i+88,Y2=0,Stroke=ColorOf(i%90==44?"#33FFFFFF":"#19000000"),StrokeThickness=8});
        for(int y=1;y<87;y+=3)Backdrop.Children.Add(new System.Windows.Shapes.Line{X2=815,Y1=y,Y2=y,Stroke=ColorOf("#18000000")});
        void QuickBtn(int n,string label,Action a){
            var b=Bare("",a,25);b.Content=IconImage(n);b.ToolTip=label;Quick.Children.Add(b);
        }
        QuickBtn(130,"Start Page",()=>Browse("Shooter"));
        QuickBtn(132,"Groups",()=>ShowPage("Groups"));
        QuickBtn(128,"Community",()=>ShowPage("Community"));
        QuickBtn(125,"Event Planner",()=>ShowSide("Community Events"));
        QuickBtn(131,"Tunngle Lobby",()=>Join("Tunngle Lobby"));
        QuickBtn(127,"Bookmarks",()=>Browse("Bookmarks"));
        Quick.Children.Add(Bare("   "+ "Chat groups",()=>ShowPage("Groups")));
        void Top(string name,Action a,bool red=false){
            var b=Bare(name,a,28);b.FontSize=14;b.FontWeight=FontWeights.Bold;b.Foreground=Brushes.White;
            if(red)b.Background=Res("red");Caption.Children.Add(b);
        }
        Top("▴",()=>{prefs.Compact=!prefs.Compact;StyleShell();Save();});
        Top("–",()=>WindowState=WindowState.Minimized);
        Top("□",()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized);
        Top("×",Close,true);
        ((Button)Caption.Children[^1]).ToolTip="Close window";
        foreach(string area in new[]{"Game rooms","Games","Groups","Community","Settings"}){
            var b=Btn(area,()=>{if(area=="Game rooms")Browse(genre);else if(area=="Games")OpenGames();else ShowPage(area);},123);
            nav[area]=b;Navigation.Children.Add(b);
        }
        OnlineButton.Click+=async (_,_)=>{if(client!=null||connecting)GoOffline();else await ConnectCentral();};
        Connect.Click+=(_,_)=>ShowPage("Groups");
        Lobby.Click+=(_,_)=>Join("Tunngle Lobby");
        Panic.Click+=(_,_)=>ShowPage("Help"); Messenger.Click+=(_,_)=>ShowSide("Friend List");
        Find.Click+=(_,_)=>{if(view=="Games")FindGames(Search.Text);else Browse("Search",false);};
        Search.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){if(view=="Games")FindGames(Search.Text);else Browse("Search",false);}};
        Search.TextChanged+=(_,_)=>{if(Search.IsKeyboardFocused){if(view=="Games"){FindGames(Search.Text);return;}if(Search.Text.Trim()!="")Browse("Search",false);else Browse("Shooter",false);}};
        Fav.Click+=(_,_)=>Browse("Bookmarks");
        HomeButton.Click+=(_,_)=>Browse("All Rooms"); GamesButton.Click+=(_,_)=>OpenGames();
        Mute.Click+=(_,_)=>{prefs.Sound=!prefs.Sound;StyleShell();Save();};
        timer.Tick+=(_,_)=>Status();timer.Start();
        Loaded+=async (_,_)=>await InitializeSession();
        Closed+=(_,_)=>RemoveTray();
        Closing+=async (_,e)=>{
            if(closing)return;
            if(!quitting&&prefs.CloseToTray&&tray?.Visible==true){
                e.Cancel=true;HideInTray();return;
            }
            RemoveTray();
            closing=true;timer.Stop();var old=client;Reset();
            if(old!=null&&!endingSession){e.Cancel=true;Hide();await Task.Yield();await Task.WhenAny(old.Ended,Task.Delay(1600));Close();}
        };
    }
    bool initialized;
    internal async Task InitializeSession(){
        if(initialized)return;
        initialized=true;
        BuildTree();ShowPage("Rooms");ShowSide(side);
        Status();if(prefs.AutoOnline)await ConnectCentral();
    }
    int generation;
    bool connecting;
    string pendingRoom="",directoryError="";
    string CommunityName=>prefs.Group==""?"Public lobby":"Private group";
    void Status(){
        Traffic.Text=$"Text chat only     │     {Catalog.Games.Count:N0} games";
        ModeLabel.Text=client==null?"Browse offline":CommunityName;
        Logged.Text=client==null?"Offline":nick+"     |     "+(room==""?"Room directory":room);
        ServerLabel.Text=client!=null?"●   Online":connecting?"●   Connecting…":"●   Offline";
        ServerLabel.Foreground=ColorOf(client==null?"#DD5444":"#49B748");
        BannerTitle.Text=client!=null?CommunityName+"   •   "+people.Length+" online":connecting?"Connecting to Central…":"Browse games offline";
        OnlineButton.Content=client!=null?"Go offline":connecting?"Cancel":"Go online";
        Face.Foreground=client==null?Brushes.Red:Brushes.LawnGreen;
    }
    void Reset(){
        generation++;connecting=false;pendingRoom=lastDraft="";
        var c=client;client=null;c?.Dispose();
        room="";people=[];rooms=Catalog.All;history.Clear();board.Clear();unread.Clear();target=null;
        Status();
    }
    void GoOffline(){
        prefs.AutoOnline=false;Save();Reset();directoryError="";
        Browse("Shooter");ShowSide("Tunngle News");
    }
    internal async Task ConnectCentral(string join=""){
        Reset();int attempt=generation;connecting=true;directoryError="";pendingRoom=join;
        Status();ShowPage("Rooms");ShowSide("Tunngle News");
        try{
            var c=await Client.Open(prefs.Name,prefs.Group);
            if(attempt!=generation||closing){c.Dispose();return;}
            connecting=false;client=c;Status();RefreshSide();
            c.Start(m=>{if(c==client&&!closing)OnMessage(m);},err=>{
                if(client!=c||closing)return;
                Reset();directoryError=err;Browse("Shooter");ShowSide("Tunngle News");
            });
            if(pendingRoom!="")Join(pendingRoom);
        }catch(Exception ex){
            if(attempt!=generation||closing)return;
            connecting=false;directoryError=Client.Error(ex);Status();RefreshSide();
        }
    }
    void OnMessage(Message m){
        switch(m.Kind){
            case "state":
                if(m.Rooms==null || m.Players==null || m.Rooms.Length>320 || m.Players.Length>64 ||
                    m.Rooms.Any(r=>r==null || r.Name==null || r.Genre==null || r.Name.Length>96 || r.Genre.Length>32) ||
                    m.Players.Any(p=>p==null || !Catalog.ValidName(p.Name) || p.Room==null || p.Room.Length>96 || p.Id<1 || p.Id>64))return;
                var me=m.Players.FirstOrDefault(p=>p.Id==client?.Id);if(me==null)return;
                bool change=room!=me.Room;
                rooms=Catalog.Expand(m);people=m.Players;
                if(me.Name!=prefs.Name){prefs.Name=me.Name;Save();}
                if(change){
                    room=me.Room;target=null;history.Remove("room");
                    if(room!=""){Sound(136);Log("room",CommunityName+"  •  Text chat only. Keep personal details out of messages.");ShowPage("Chat");}
                    else {Sound(138);ShowPage("Rooms");}
                }else if(view=="Rooms")Populate();
                else if(view=="Chat")Roster();
                else if(view=="Community")Community();
                else if(view=="Games"){if((string)sort.SelectedItem=="Players online")ShowCards();else RefreshCounts();}
                RefreshSide();Status();break;
            case "error":Alert(m.Value);break;
            case "event":case "topic":board.Add(m);if(board.Count>40)board.RemoveAt(0);RefreshSide();break;
            case "say":
                if(prefs.Blocked.Contains(m.Extra))break;
                Log("room",m.Value,m.Extra);if(m.Id!=client?.Id)Sound(135);break;
            case "dm":case "sent":
                if(prefs.Blocked.Contains(m.Extra))break;
                Log("dm:"+m.Extra,m.Value,m.Kind=="dm"?m.Extra:nick);
                if(m.Kind=="dm"){
                    Sound(135);
                    if(view!="Chat" || target?.Name!=m.Extra){unread.Add(m.Extra);ShowSide("Friend List");}
                }break;
        }
    }
}
