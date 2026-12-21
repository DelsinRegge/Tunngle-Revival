using Forms=System.Windows.Forms;
using Icon=System.Drawing.Icon;
namespace Revival;

public partial class Desktop {
    Forms.NotifyIcon? tray;
    Forms.ContextMenuStrip? trayMenu;
    Icon? smallIcon;
    bool quitting,endingSession,notified;
    internal bool TrayActive=>tray?.Visible==true;
    internal void EnableTray(){
        try{
            using var s=Application.GetResourceStream(new Uri("pack://application:,,,/Media/logo.ico")).Stream;
            smallIcon=new Icon(s,Forms.SystemInformation.SmallIconSize);
            trayMenu=new Forms.ContextMenuStrip();
            trayMenu.Items.Add("Open Tunngle Revival",null,(_,_)=>Dispatcher.InvokeAsync(RestoreWindow));
            trayMenu.Items.Add(new Forms.ToolStripSeparator());
            trayMenu.Items.Add("Exit Tunngle Revival",null,(_,_)=>Dispatcher.InvokeAsync(Quit));
            tray=new Forms.NotifyIcon{Icon=smallIcon,Text="Tunngle Revival • Public Edition",ContextMenuStrip=trayMenu};
            tray.MouseClick+=(_,e)=>{if(e.Button==Forms.MouseButtons.Left)RestoreWindow();};
            tray.BalloonTipClicked+=(_,_)=>RestoreWindow();
            tray.Visible=true;
        }catch(Exception e) when(e is IOException or ArgumentException or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.ExternalException){
            // Keep ordinary close working if the notification area is unavailable.
            RemoveTray();
        }
        UpdateTrayTip();
    }
    void UpdateTrayTip()=>((Button)Caption.Children[^1]).ToolTip=prefs.CloseToTray&&TrayActive?
        "Hide in the system tray. Right-click the tray icon to exit.":"Exit Tunngle Revival";
    void HideInTray(){
        Hide();
        if(!notified&&tray!=null&&!App.TestingShell){
            notified=true;
            tray.ShowBalloonTip(3500,"Tunngle Revival is still running",
                "Online chat stays connected. Click the tray icon to return or right-click it and select Exit Tunngle Revival.",Forms.ToolTipIcon.Info);
        }
    }
    internal void RestoreWindow(){
        if(closing||endingSession)return;
        if(!IsVisible)Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        if(!App.TestingShell){
            Activate();
            foreach(Window dialog in OwnedWindows)if(dialog.IsVisible)dialog.Activate();
        }
    }
    internal void Quit(){
        if(closing)return;
        if(!IsEnabled){RestoreWindow();return;}
        quitting=true;Close();
    }
    internal void EndSession(){
        endingSession=quitting=true;
        RemoveTray();
        if(!closing){closing=true;timer.Stop();Reset();}
    }
    void RemoveTray(){
        if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
        trayMenu?.Dispose();trayMenu=null;
        smallIcon?.Dispose();smallIcon=null;
    }
    internal void TrayActionForTest(int index)=>trayMenu!.Items[index].PerformClick();
}
