namespace Revival;
public partial class App {
    EventWaitHandle? wake;
    RegisteredWaitHandle? registration;
    internal static bool TestingShell=false;
    Desktop? desktop;
    async Task Launch(string[] args){
#if CHECKS
        TestingShell=args.Length==2&&args[0]=="--shell-check";
#endif
        var scope=TestingShell?"Test-"+Environment.ProcessId:System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value;
        var name=@"Local\TunngleRevivalChat-Open-"+scope;
        wake=new EventWaitHandle(false,EventResetMode.AutoReset,name,out bool first);
        if(!first){wake.Set();Shutdown();return;}
        var load=new LaunchWindow();
        string? path=TestingShell?args[1]:null;
        if(path!=null){
            Directory.CreateDirectory(path);
            Profile.Folder=Path.Combine(path,"test-profile");
            new Profile{Name="Player01",Sound=false,AutoOnline=false}.Save();
            Offscreen(load);
        }
        MainWindow=load;
        registration=ThreadPool.RegisterWaitForSingleObject(wake,(_,_)=>Dispatcher.InvokeAsync(()=>{
            if(MainWindow==load)load.Activate();else desktop?.RestoreWindow();
        }),null,Timeout.Infinite,false);
        bool cancelled=false;
        load.Closed+=(_,_)=>{
            if(MainWindow==load){
                cancelled=true;desktop?.EndSession();Shutdown();
            }
        };
        load.Show();
        await Dispatcher.Yield(DispatcherPriority.Background);
        if(cancelled)return;
        var minimum=Task.Delay(1450);
        load.Phase.Text="Loading the game directory…";
        var prefs=await Task.Run(()=>{
            _=Catalog.All.Length;
            return Profile.Load();
        });
        if(cancelled)return;
        if(path!=null){await Task.Delay(640);Capture(load,Path.Combine(path,"Startup.png"));}
        load.Phase.Text="Preparing the lobby…";
        await Dispatcher.Yield(DispatcherPriority.Background);
        if(cancelled)return;
        var w=desktop=new Desktop(prefs);
        if(path!=null)Offscreen(w);
        load.Phase.Text=prefs.AutoOnline?"Connecting to Revival Central…":"Preparing offline browsing…";
        var ready=w.InitializeSession();
        // A slow or unreachable directory finishes connecting in the main window.
        if(await Task.WhenAny(ready,Task.Delay(3500))==ready)await ready;
        if(cancelled)return;
        if(w.client!=null)load.Phase.Text="Opening the lobby…";
        await minimum;
        if(cancelled)return;
        w.EnableTray();
        MainWindow=w;
        w.Show();load.Close();
        if(path==null){
            ShutdownMode=ShutdownMode.OnMainWindowClose;
            w.Activate();
        }else{
            await CheckShell(w,path,name);
            Shutdown();
        }
    }
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e){
        base.OnSessionEnding(e);
        if(!e.Cancel)desktop?.EndSession();
    }
    protected override void OnExit(ExitEventArgs e){
        registration?.Unregister(null);
        wake?.Dispose();desktop?.EndSession();base.OnExit(e);
    }
    static void Offscreen(Window w){
        w.WindowStartupLocation=WindowStartupLocation.Manual;
        w.ShowInTaskbar=w.ShowActivated=false;
        w.Left=w.Top=-12000;
    }
    static void Capture(Window w,string file){
        w.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)w.ActualWidth,(int)w.ActualHeight,96,96,PixelFormats.Pbgra32);
        bmp.Render(w);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using var output=File.Create(file);png.Save(output);
    }
    static async Task CheckShell(Desktop w,string path,string name){
        string log=Path.Combine(path,"shell.txt");
        File.WriteAllText(log,"");
        void Pass(string text)=>File.AppendAllText(log,"PASS  "+text+Environment.NewLine);
        async Task Until(Func<bool> ok,string text){
            for(int i=0;i<160;i++){if(ok()){Pass(text);return;}await Task.Delay(50);}
            throw new Exception(text);
        }
        await Until(()=>File.Exists(Path.Combine(path,"Startup.png"))&&w.IsVisible&&w.TrayActive&&w.client==null,
            "Startup screen, main window, tray icon and offline start");
        Capture(w,Path.Combine(path,"Rooms.png"));
        w.OpenGames();
        await Until(()=>w.results.Length>1900,"Directory available without a connection");
        await Dispatcher.Yield(DispatcherPriority.Background);
        Capture(w,Path.Combine(path,"Games.png"));
        w.gameSearch.Text="terraria";
        await Until(()=>w.results.Any(e=>e.Name=="Terraria")&&w.results.Length<10,"Offline search for Terraria");
        var link=w.client;
        ((Button)w.Caption.Children[^1]).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        await Until(()=>!w.IsVisible&&w.TrayActive&&w.client==link,"Title-bar close hides and keeps the game directory");
        w.TrayActionForTest(0);
        await Until(()=>w.IsVisible&&w.view=="Games"&&w.client==link,"Tray menu restores game discovery");
        w.Close();
        await Until(()=>!w.IsVisible&&w.TrayActive,"Ordinary window close also goes to the tray");
        using(var second=new EventWaitHandle(false,EventResetMode.AutoReset,name,out var fresh)){
            if(fresh)throw new Exception("Missing activation handle");
            second.Set();
        }
        await Until(()=>w.IsVisible&&w.view=="Games"&&w.client==link,"Second launch signal brings the original window back");
        w.Close();w.TrayActionForTest(2);
        await Until(()=>!w.IsVisible&&!w.TrayActive&&w.client==null,"Exit from tray disconnects and disposes the icon");
        var test=new Desktop(new Profile{AutoOnline=false,Sound=false,CloseToTray=false});
        Offscreen(test);test.EnableTray();test.Show();
        await Until(()=>test.client==null,"Opt-out test starts offline");
        test.Close();
        await Until(()=>!test.TrayActive&&test.client==null,"Turning the preference off restores close-to-exit");
    }
}
