namespace Revival;
public partial class Desktop {
    internal ListBox list=new();
    TextBlock range=new(),updated=new();
    Button prev=new(),next=new(),mark=new(),enter=new();
    readonly Dictionary<string,Button> heads=[];
    string selected="";
    void BuildTree(){
        Tree.Children.Clear();branches.Clear();
        foreach(string name in Catalog.AllGroups.Prepend("All Rooms")){
            if(!openShooters && name is "Fun Shooter" or "Tactical Shooter")continue;
            var b=Bare((name=="Shooter"?(openShooters?"⊟  ":"⊞  "):name is "Fun Shooter" or "Tactical Shooter"?"      └  ":name=="All Rooms"?"":"  ├  ")+name,
                ()=>{if(name=="Shooter" && genre=="Shooter" && view=="Rooms")openShooters=!openShooters;Browse(name);});
            b.Height=19;b.FontSize=11.5;b.HorizontalContentAlignment=HorizontalAlignment.Left;
            b.FontWeight=name=="All Rooms"?FontWeights.Bold:FontWeights.Normal;
            branches[name]=b;Tree.Children.Add(b);
        }
    }
    internal void Browse(string category,bool clear=true){
        if(clear && Search.Text!=""){Keyboard.ClearFocus();Search.Clear();}
        page=0;genre=category;selected="";BuildTree();ShowPage("Rooms");
    }
    void ShowPage(string name){
        view=name;
        string active=name switch{"Games"=>"Games","Groups"=>"Groups","Community"=>"Community","Settings" or "Help"=>"Settings",_=>"Game rooms"};
        foreach(var pair in nav){
            pair.Value.Background=Res(pair.Key==active?"hot":"normal");
            pair.Value.Foreground=pair.Key==active?Brushes.White:Res("ink");
        }
        foreach(var p in branches){
            bool on=p.Key==genre && name=="Rooms";p.Value.Background=on?Res("red"):Brushes.Transparent;p.Value.Foreground=on?Brushes.White:Res("ink");
        }
        Tabs.Children.Clear();
        void Tab(string label,string name2,Action a){
            var b=Btn(label.Length<=24?label:label[..22]+"…",a,red:name==name2);
            b.Margin=new(0,1,1,0);b.Height=23;b.ToolTip=label;b.FontSize=11.5;
            Tabs.Children.Add(b);
        }
        Tab(genre=="Bookmarks"?"Bookmarks":genre=="Search"?"Search results":"Rooms","Rooms",()=>ShowPage("Rooms"));
        if(room!="")Tab(room,"Chat",()=>{target=null;ShowPage("Chat");});
        if(name=="Chat" && target!=null)Tab("✉ "+target.Name,"Chat",()=>ShowPage("Chat"));
        if(name is not ("Rooms" or "Chat"))Tab(name+"    ×",name,()=>ShowPage("Rooms"));
        switch(view){
            case "Rooms":Browser();break;
            case "Games":GamesPage();break;
            case "Groups":OnlineOptions();break;

            case "Chat":Chat();break;
            case "Settings":Settings();break;
            case "Community":Community();break;
            case "Help":Help();break;
        }
    }
    static Grid Columns(UIElement a,UIElement b,UIElement c){
        Grid g=new();
        foreach(var w in new[]{new GridLength(2.4,GridUnitType.Star),new GridLength(72),new GridLength(1,GridUnitType.Star)})
            g.ColumnDefinitions.Add(new(){Width=w});
        Grid.SetColumn(b,1);Grid.SetColumn(c,2);g.Children.Add(a);g.Children.Add(b);g.Children.Add(c);return g;
    }
    void Browser(){
        heads.Clear();
        Button Head(string key){
            var b=Btn(key,()=>{prefs.Desc=prefs.Sort==key?!prefs.Desc:key=="Online";prefs.Sort=key;Save();page=0;Populate();});
            b.Height=22;b.Margin=new(0);b.FontSize=11.5;b.Padding=new(5,0,5,0);b.HorizontalContentAlignment=HorizontalAlignment.Left;
            return heads[key]=b;
        }
        var top=Columns(Head("Name"),Head("Online"),Head("Genre"));top.Margin=new(0,0,13,0);
        list=new ListBox{FontSize=12};
        list.SelectionChanged+=(_,_)=>{if(list.SelectedItem is ListBoxItem row){selected=(string)row.Tag;mark.Content=prefs.Favorites.Contains(selected)?"★":"☆";}};
        void Choose(){if(list.SelectedItem is ListBoxItem)Join(selected);}
        list.MouseDoubleClick+=(_,_)=>Choose();
        list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)Choose();};
        range=Text("",false,1);range.HorizontalAlignment=HorizontalAlignment.Center;range.FontSize=11;
        updated=Text("",false,3);updated.HorizontalAlignment=HorizontalAlignment.Center;updated.FontSize=11;
        prev=Btn("«",()=>{page--;Populate();},32);next=Btn("»",()=>{page++;Populate();},32);
        var refresh=Btn("Refresh",()=>{client?.Send("refresh");Populate();},73);
        mark=Btn("☆",()=>Bookmark(selected),37);mark.ToolTip="Toggle bookmark";mark.FontSize=16;
        enter=Btn("Join",Choose,60);
        var bar=new DockPanel{Margin=new(3,3,3,0)};
        bar.Children.Add(refresh);bar.Children.Add(mark);bar.Children.Add(prev);DockPanel.SetDock(enter,Dock.Right);bar.Children.Add(enter);
        DockPanel.SetDock(next,Dock.Right);bar.Children.Add(next);bar.Children.Add(range);
        Page.Child=Docked(top,list,new Border{Background=Res("metal"),Child=Stack(bar,updated)});
        updated.Foreground=range.Foreground=Brushes.White;Populate();
    }
    void Bookmark(string name){
        if(name=="")return;
        if(!prefs.Favorites.Add(name))prefs.Favorites.Remove(name);
        Save();if(view=="Rooms")Populate();else if(view=="Chat")Chat();
    }
    internal void Populate(){
        if(view!="Rooms")return;
        var matches=rooms.Where(r=>genre switch{
            "Search"=>r.Name.Contains(Search.Text.Trim(),StringComparison.OrdinalIgnoreCase),
            "All Rooms"=>true,"Bookmarks"=>prefs.Favorites.Contains(r.Name),
            "Shooter"=>r.Genre.EndsWith("Shooter"),_=>r.Genre==genre})
            .Where(r=>(!prefs.Empty || r.Online>0));
        var all=(prefs.Sort switch{
            "Online"=>prefs.Desc?matches.OrderByDescending(r=>r.Online).ThenBy(r=>r.Name):matches.OrderBy(r=>r.Online).ThenBy(r=>r.Name),
            "Genre"=>prefs.Desc?matches.OrderByDescending(r=>r.Genre).ThenBy(r=>r.Name):matches.OrderBy(r=>r.Genre).ThenBy(r=>r.Name),
            _=>prefs.Desc?matches.OrderByDescending(r=>r.Name):matches.OrderBy(r=>r.Name)
        }).ToArray();
        foreach(var h in heads)h.Value.Content=h.Key+(h.Key==prefs.Sort?(prefs.Desc?"   ▾":"   ▴"):"");
        page=Math.Clamp(page,0,Math.Max(0,(all.Length-1)/25));
        prev.IsEnabled=page>0;next.IsEnabled=(page+1)*25<all.Length;
        list.Items.Clear();
        TextBlock Item(string s)=>new(){Text=s,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,Margin=new(3,0,0,0)};
        foreach(var r in all.Skip(25*page).Take(25)){
            var row=new ListBoxItem{Tag=r.Name,Height=18,Padding=new(1,0,1,0),ToolTip=r.Name+"   •   Double-click to join"};
            row.Content=Columns(Item((prefs.Favorites.Contains(r.Name)?"★ ":"")+r.Name),Item($"{r.Online}/{r.Capacity}"),Item(r.Genre));
            row.ContextMenu=new ContextMenu();
            void Option(string label,Action a){var option=new MenuItem{Header=label};option.Click+=(_,_)=>a();row.ContextMenu.Items.Add(option);}
            Option("Join room",()=>Join(r.Name));Option(prefs.Favorites.Contains(r.Name)?"Remove bookmark":"Bookmark",()=>Bookmark(r.Name));
            if(Catalog.Games.TryGetValue(r.Name,out var entry))Option("Details",()=>GameDetails(entry));
            Option("Copy name",()=>Copy(r.Name));
            list.Items.Add(row);if(r.Name==selected)list.SelectedItem=row;
        }
        if(all.Length==0){
            selected="";list.Items.Add(new ListBoxItem{Content=Text(genre=="Bookmarks"?"Select a room and click ☆ to bookmark it.":"No matches. Check your search and Settings filters."),IsEnabled=false});
        }else if(list.SelectedIndex<0)list.SelectedIndex=0;
        enter.IsEnabled=mark.IsEnabled=all.Length!=0;
        range.Text=all.Length==0?"0 rooms":$"{page*25+1} to {Math.Min((page+1)*25,all.Length)} of {all.Length}";
        updated.Text="Last Update: "+DateTime.Now.ToLongTimeString()+"     •     "+(genre=="Search"?"Room Search":genre);
    }
    internal void Join(string name){
        if(!Catalog.Directory.ContainsKey(name))return;
        if(client==null){
            if(connecting)pendingRoom=name;
            else if(Confirm("Go online as "+prefs.Name+" in the "+CommunityName+"? Other members can see your nickname and room. The service receives your IP address."))_=ConnectCentral(name);
            return;
        }
        if(name==room){target=null;ShowPage("Chat");return;}
        client.Send("join",name);
    }
}
