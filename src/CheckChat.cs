#if CHECKS
namespace Revival;
public partial class App {
    static async Task CheckChat(string path){
        TestingShell=true;Directory.CreateDirectory(path);
        Profile.Folder=Path.Combine(path,"test-profile");
        var group=Guid.NewGuid().ToString("N");
        var log=Path.Combine(path,"chat.txt");File.WriteAllText(log,"");
        async Task Check(Func<bool> condition,string step){
            for(int i=0;i<300;i++){
                if(condition()){File.AppendAllText(log,"PASS  "+step+Environment.NewLine);return;}
                await Task.Delay(100);
            }
            throw new Exception(step);
        }
        if(Catalog.All.Length!=1983)throw new Exception("Room count mismatch "+Catalog.All.Length);
        var w=new Desktop(new Profile{Name="Robin",Sound=false,Group=group});
        Offscreen(w);w.EnableTray();w.Show();
        await w.ConnectCentral("Terraria");
        await Check(()=>w.room=="Terraria","Windows client joined an isolated Terraria room");
        using var friend=await Client.Open("Alex",group);
        var mail=new List<Message>();
        friend.Start(mail.Add,reason=>File.AppendAllText(log,reason));
        friend.Send("join","Terraria");
        await Check(()=>w.people.Any(p=>p.Name=="Alex"&&p.Room=="Terraria"),"Second player appears in room");
        friend.Send("say","Anyone up for a new world on Friday?");
        await Check(()=>w.transcript.Children.Count>=2,"Received room chat");
        var link=w.client!;
        link.Send("say","Count me in! I can start around 8.");
        await Check(()=>mail.Any(m=>m.Kind=="say"&&m.Extra=="Robin"),"Second player received reply");
        friend.Send("say","Great, let’s meet here at 8.");
        await Check(()=>w.transcript.Children.Count>=4,"Both names and all three messages visible");
        await Dispatcher.Yield(DispatcherPriority.Background);
        Capture(w,Path.Combine(path,"Chat.png"));
        w.Close();
        await Check(()=>w.TrayActive&&!w.IsVisible&&w.client==link,"Close to tray keeps chat connected");
        await Check(()=>mail.Last(m=>m.Kind=="state").Players!.Length==2,"Both sessions present");
        var robin=mail.Last(m=>m.Kind=="state").Players!.Single(p=>p.Name=="Robin");
        friend.Send("dm","See you Friday!",link.Id,robin.Session);
        await Check(()=>w.side=="Friend List","Received direct message while minimized");
        w.TrayActionForTest(0);
        await Check(()=>w.IsVisible&&w.room=="Terraria"&&w.client==link,"Restored the same room from the tray");
        link.Send("dm","See you there!",friend.Id,w.people.Single(p=>p.Name=="Alex").Session);
        await Check(()=>mail.Any(m=>m.Kind=="dm"&&m.Value=="See you there!"),"Direct message delivered");
        link.Send("leave");
        await Check(()=>w.room=="","Left room");
        friend.Dispose();w.Quit();
        await Task.WhenAll(friend.Ended,link.Ended);
        await Check(()=>!w.TrayActive&&w.client==null,"Both sessions signed out");
    }
}
#endif
