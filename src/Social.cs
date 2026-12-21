namespace Revival;
public partial class Desktop {
    readonly Dictionary<string,List<(string time,string user,string text)>> history=[];
    readonly HashSet<string> unread=[];
    Player? target;
    string Channel=>target==null?"room":"dm:"+target.Name;
    internal TextBox input=new();
    internal StackPanel transcript=new(),roster=new(),sideBody=new();
    ScrollViewer transcriptScroll=new();
    string lastDraft="";
    void Log(string key,string text,string user=""){
        if(!history.TryGetValue(key,out var lines))history[key]=lines=[];
        lines.Add((DateTime.Now.ToString("HH:mm"),user,text));
        if(lines.Count>200)lines.RemoveAt(0);
        if(view=="Chat" && Channel==key){Append(lines[^1]);transcriptScroll.ScrollToBottom();}
    }
    void Append((string time,string user,string text) m){
        var b=Text("",false,3);
        b.Inlines.Add(new Run("["+m.time+"] "){Foreground=Res("subtle")});
        if(m.user!="")b.Inlines.Add(new Run(m.user+"  "){FontWeight=FontWeights.Bold,Foreground=m.user==nick?ColorOf("#DD5340"):ColorOf("#478CD0")});
        else b.Foreground=Res("subtle");
        b.Inlines.Add(new Run(m.text));
        transcript.Children.Add(b);
        if(transcript.Children.Count>200)transcript.Children.RemoveAt(0);
    }
    internal void Direct(Player p){
        if(p.Id==client?.Id)return;
        unread.Remove(p.Name);target=p;ShowPage("Chat");RefreshSide();
    }
    void PlayerActions(Button b,Player p){
        b.ToolTip="Right-click for actions";
        b.ContextMenu=new ContextMenu();
        void Add(string s,Action action){var item=new MenuItem{Header=s};item.Click+=(_,_)=>action();b.ContextMenu.Items.Add(item);}
        if(p.Id==client?.Id){Add("Edit profile",()=>ShowPage("Settings"));return;}
        Add("Direct chat",()=>Direct(p));
        Add(prefs.Friends.Contains(p.Name)?"Remove friend":"Add friend",()=>Friend(p.Name));
        if(p.Room!="")Add("Join "+p.Room,()=>Join(p.Room));
        Add(prefs.Blocked.Contains(p.Name)?"Unmute":"Mute messages",()=>{
            if(!prefs.Blocked.Add(p.Name))prefs.Blocked.Remove(p.Name);Save();RefreshSide();if(view=="Chat")Roster();
        });
    }
    void Friend(string name){
        if(!prefs.Friends.Add(name))prefs.Friends.Remove(name);
        Save();RefreshSide();if(view=="Community")Community();if(view=="Chat")Roster();
    }
    Button Person(Player p){
        var b=Bare("",()=>{if(p.Id==client?.Id)ShowPage("Settings");else Direct(p);});
        b.Height=24;b.HorizontalContentAlignment=HorizontalAlignment.Left;
        var line=Text((unread.Contains(p.Name)?"✉ ":"")+(prefs.Friends.Contains(p.Name)?"★ ":"● ")+p.Name,false,1);
        line.TextWrapping=TextWrapping.NoWrap;line.TextTrimming=TextTrimming.CharacterEllipsis;
        b.Content=line;PlayerActions(b,p);return b;
    }
    void Roster(){
        roster.Children.Clear();
        var group=people.Where(p=>target==null?p.Room==room:p.Session==target.Session || p.Id==client?.Id).ToArray();
        roster.Children.Add(Header("Players   ("+group.Length+")"));
        foreach(var p in group)roster.Children.Add(Person(p));
        roster.Children.Add(Text("Click a name to chat. Right-click for options."));
    }
    bool Command(string text){
        if(!text.StartsWith('/'))return false;
        if(text=="/clear"){history.Remove(Channel);transcript.Children.Clear();}
        else if(text=="/leave")client?.Send("leave");
        else if(text.StartsWith("/join ")&&Catalog.Directory.TryGetValue(text[6..].Trim(),out var found))Join(found.Name);
        else Log(Channel,"Commands   /join Game name   /leave   /clear   /help");
        return true;
    }
    void Chat(){
        transcript=new();roster=new();Roster();
        transcriptScroll=Scroll(transcript);
        if(history.TryGetValue(Channel,out var lines))foreach(var m in lines)Append(m);
        input=Field("",512);input.ToolTip="Send with Enter. Type /help for commands.";
        void Send(){
            string text=input.Text.Trim();if(text=="")return;
            if(Command(text)){input.Clear();return;}
            if(target==null)client?.Send("say",text);
            else client?.Send("dm",text,target.Id,target.Session);
            lastDraft=text;input.Clear();input.Focus();Sound(141);
        }
        input.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Send();e.Handled=true;}if(e.Key==Key.Up)input.Text=lastDraft;};
        var compose=new DockPanel{Margin=new(1,3,1,1)};
        var send=Btn("Send",Send,63,true);DockPanel.SetDock(send,Dock.Right);compose.Children.Add(send);compose.Children.Add(input);
        var header=Header(target==null?room:"Direct chat with "+target.Name);
        var body=new DockPanel();
        var users=Scroll(roster);users.Width=150;DockPanel.SetDock(users,Dock.Right);body.Children.Add(users);
        body.Children.Add(Docked(header,transcriptScroll,compose));
        var actions=new WrapPanel();
        if(room!=""){
            actions.Children.Add(Btn("Leave room",()=>client?.Send("leave")));
            if(Catalog.Games.TryGetValue(room,out var entry))actions.Children.Add(Btn("Details",()=>GameDetails(entry)));
            actions.Children.Add(Btn(prefs.Favorites.Contains(room)?"★":"☆",()=>Bookmark(room),36));
        }
        if(target!=null)actions.Children.Add(Btn("Close chat",()=>{target=null;ShowPage(room==""?"Rooms":"Chat");}));
        else actions.Children.Add(Btn("Groups",()=>ShowPage("Groups")));
        Page.Child=Docked(actions,body);
        Dispatcher.InvokeAsync(()=>{transcriptScroll.ScrollToBottom();input.Focus();},DispatcherPriority.Background);
    }
    void ShowSide(string name){
        side=name;Side.Children.Clear();
        string[] labels=["Tunngle News","Community Topics","Community Events","Friend List","Community Help"];
        int idx=Array.IndexOf(labels,side);
        foreach(int i in Enumerable.Range(0,idx+1).Concat(Enumerable.Range(idx+1,labels.Length-idx-1).Reverse())){
            string label=labels[i];
            var b=Btn((label==side?"▾   ":"▸   ")+label,()=>ShowSide(label));
            b.Margin=new(0);b.FontWeight=FontWeights.Bold;b.Height=22;b.HorizontalContentAlignment=HorizontalAlignment.Left;
            b.Background=Res(label==side?"red":"metal");b.Foreground=Brushes.White;
            DockPanel.SetDock(b,i<=idx?Dock.Top:Dock.Bottom);Side.Children.Add(b);
        }
        sideBody=new(){Margin=new(4)};Side.Children.Add(Scroll(sideBody));RefreshSide();
    }
    void RefreshSide(){
        sideBody.Children.Clear();
        void Add(UIElement el)=>sideBody.Children.Add(el);
        void Title(string text){
            var t=Text(text,true,4);t.Foreground=ColorOf(prefs.Skin=="White"?"#AE190E":"#FF6659");Add(t);
        }
        void Note(string text){var t=Text(text);t.FontSize=11.5;t.LineHeight=16;Add(t);}
        switch(side){
            case "Friend List":
                Title("Online  ("+people.Length+")");
                foreach(var p in people.OrderByDescending(x=>prefs.Friends.Contains(x.Name)))Add(Person(p));
                Note("Click a name for direct chat. Right-click to add a friend.");
                Title("Offline");
                foreach(var name in prefs.Friends.Except(people.Select(p=>p.Name)))Add(Bare("○  "+name,()=>Friend(name)));
                Add(Btn("Manage contacts",()=>ShowPage("Community")));break;
            case "Community Help":
                Title("Quick Start");Note("1. Pick a nickname in Settings.\n2. Choose Go online.\n3. Double-click a room.\n4. Type a message and press Enter.");
                Add(Btn("Connection guide",()=>ShowPage("Help")));Add(Btn("Settings",()=>ShowPage("Settings")));break;
            case "Community Events":
            case "Community Topics":
                bool events=side=="Community Events";Title(events?"Game nights":"Discussion board");
                Add(Btn(events?"Plan a game":"New topic",()=>Post(events)));
                var records=board.Where(p=>p.Kind==(events?"event":"topic")).TakeLast(15).Reverse().ToList();
                if(records.Count==0)Note("No posts on this server yet.");
                foreach(var item in records){Title(item.Extra);Note(item.Value);Add(new Separator());}
                Add(Btn("Open Tunngle Lobby",()=>Join("Tunngle Lobby")));break;
            default:
                Title("Tunngle Revival");
                Note("Public edition   •   1.6");
                Add(new Image{Source=Img("brand.bmp"),Margin=new(5,2,5,4),Stretch=Stretch.Uniform});
                Note(client!=null?CommunityName+" • Members see your nickname and selected room.":connecting?"Connecting to Central…":directoryError!=""?directoryError:"Browse offline, or go online to chat. Choose a nickname in Settings.");
                Add(Btn("Chat groups",()=>ShowPage("Groups")));
                Add(new Separator());Title("Game rooms");
                Note("Search by title, genre or platform. Join a room to chat about a game.");
                Add(Btn("Browse "+Catalog.Games.Count.ToString("N0")+" games",OpenGames));
                Add(Btn("Tunngle Lobby",()=>Join("Tunngle Lobby")));
                Title("Room activity");Note($"{people.Length} online   •   {rooms.Count(r=>r.Online>0)} active rooms");
                break;
        }
    }
    readonly List<Message> board=[];
    void Post(bool events){
        if(client==null){Alert("Go online to post.");return;}
        var text=Field("",220);
        var dlg=new Window{Owner=this,Title=events?"Community Events":"Community Topics",Width=390,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Res("panel"),Foreground=Res("ink")};
        var post=Btn("Post",()=>dlg.DialogResult=true,80,true);
        dlg.Content=Stack(Text(events?"Enter a game, time, time zone and meeting room.":"Enter your topic or question."),text,Text("Everyone in this group can read this post."),post);
        if(dlg.ShowDialog()==true && text.Text.Trim()!="")client?.Send(events?"event":"topic",text.Text.Trim());
    }
    void Community(){
        var s=Stack(Header("Community   •   "+people.Length+" online"),Text("Click a player to chat. Your friend list uses display names on this PC. Names are not verified identities."));
        foreach(var p in people){
            var line=new DockPanel();var b=Person(p);
            if(p.Id!=client?.Id){
                var add=Btn(prefs.Friends.Contains(p.Name)?"Remove":"Add friend",()=>Friend(p.Name),92);
                DockPanel.SetDock(add,Dock.Right);line.Children.Add(add);
            }
            if(p.Room!=""){
                var join=Btn("Join room",()=>Join(p.Room),99);join.ToolTip=p.Room;
                DockPanel.SetDock(join,Dock.Right);line.Children.Add(join);
            }
            line.Children.Add(b);s.Children.Add(line);
        }
        s.Children.Add(Header("Friends offline"));
        foreach(string name in prefs.Friends.Except(people.Select(p=>p.Name)))s.Children.Add(Line(Text(name),Btn("Remove",()=>Friend(name))));
        s.Children.Add(Header("Muted players"));
        foreach(string name in prefs.Blocked)s.Children.Add(Line(Text(name),Btn("Unmute",()=>{prefs.Blocked.Remove(name);Save();Community();})));
        s.Children.Add(Line(Btn("Chat Lobby",()=>Join("Tunngle Lobby")),Btn("Topics",()=>ShowSide("Community Topics")),Btn("Events",()=>ShowSide("Community Events"))));
        Page.Child=Scroll(s);
    }
}
