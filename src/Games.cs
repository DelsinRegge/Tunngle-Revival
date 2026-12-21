using Entry=Revival.Catalog.Entry;
namespace Revival;
public partial class Desktop {
    internal TextBox gameSearch=new();
    internal ComboBox grouping=new(),method=new(),mode=new(),sort=new();
    internal StackPanel cards=new();
    ScrollViewer gameScroll=new();
    TextBlock gameCount=new();
    Button older=new(),newer=new();
    int gamePage;
    const int pageSize=12;
    internal Entry[] results=[];
    readonly Dictionary<string,TextBlock> counts=new();
    static readonly string[] Picks=["Terraria","Left 4 Dead 2","Castle Crashers","Counter-Strike: Source","Counter-Strike 1.6","Half-Life","Team Fortress 2","Killing Floor","Company of Heroes 2","Minecraft","Stardew Valley","It Takes Two","Valheim","Lethal Company","Portal 2","Forza Horizon 5","Raft","Overcooked! 2","Among Us","Factorio","Project Zomboid"];
    static int Rank(Entry game){
        int n=Array.IndexOf(Picks,game.Name);return n<0?10000:n;
    }
    internal void OpenGames(){gamePage=0;ShowPage("Games");}
    void FindGames(string text){
        if(view!="Games")return;
        if(gameSearch.Text!=text)gameSearch.Text=text;else{gamePage=0;ShowCards();}
    }
    static ComboBox Filter(string hint,string first,IEnumerable<string> options){
        var box=new ComboBox{Margin=new(2),Height=25,FontSize=11,ToolTip=hint,Foreground=Brushes.Black,VerticalContentAlignment=VerticalAlignment.Center};
        box.Items.Add(first);foreach(string o in options)box.Items.Add(o);box.SelectedIndex=0;
        return box;
    }
    internal void GamesPage(){
        counts.Clear();
        var label=Text("GAME DIRECTORY",true,6);label.FontSize=13;
        gameCount=Text("",false,5);gameCount.Foreground=Res("subtle");
        var reset=Btn("Reset",OpenGames,65);DockPanel.SetDock(reset,Dock.Right);
        var heading=new DockPanel();heading.Children.Add(reset);heading.Children.Add(label);heading.Children.Add(gameCount);
        gameSearch=Field("",94);gameSearch.ToolTip="Search by game title";
        var find=new DockPanel();find.Children.Add(Text("Search",true));find.Children.Add(gameSearch);
        grouping=Filter("Genre","All genres",Catalog.Games.Values.Select(x=>x.Genre).Distinct().Order());
        method=Filter("Platform","All platforms",Catalog.Games.Values.SelectMany(x=>x.Via).Distinct().Order());
        mode=Filter("Game mode","All modes",["Co-op","Multiplayer"]);
        sort=Filter("Filter or sort","Featured",["Newest","A – Z","Bookmarks","Players online"]);
        var row=new UniformGrid{Columns=4,Margin=new(3,0,3,3)};
        foreach(var b in new[]{grouping,method,mode,sort}){
            row.Children.Add(b);b.SelectionChanged+=(_,_)=>{gamePage=0;ShowCards();};
        }
        gameSearch.TextChanged+=(_,_)=>{gamePage=0;ShowCards();};
        cards=new();gameScroll=Scroll(cards);
        older=Btn("«  Previous",()=>{gamePage--;ShowCards();},99);newer=Btn("Next  »",()=>{gamePage++;ShowCards();},99);
        var footer=Line(older,newer);footer.HorizontalAlignment=HorizontalAlignment.Center;
        Page.Child=Docked(Stack(heading,find,row),gameScroll,footer);ShowCards();
    }
    static string TitleKey(string value)=>string.Concat(value.Where(char.IsLetterOrDigit)).ToUpperInvariant();
    internal void ShowCards(){
        string term=TitleKey(gameSearch.Text);
        var active=people.Where(p=>p.Room!="").Select(p=>p.Room).ToHashSet();
        var entries=Catalog.Games.Values.Where(e=>
            (term=="" || TitleKey(e.Name).Contains(term)) &&
            (grouping.SelectedIndex==0 || e.Genre==(string)grouping.SelectedItem) &&
            (mode.SelectedIndex==0 || e.Modes.Contains((string)mode.SelectedItem)) &&
            (method.SelectedIndex==0 || e.Via.Contains((string)method.SelectedItem)));
        results=((string)sort.SelectedItem switch{
            "Newest"=>entries.OrderByDescending(e=>e.Date).ThenBy(e=>e.Name),
            "A – Z"=>entries.OrderBy(e=>e.Name),
            "Bookmarks"=>entries.Where(e=>prefs.Favorites.Contains(e.Name)).OrderBy(e=>e.Name),
            "Players online"=>entries.Where(e=>active.Contains(e.Name)).OrderBy(e=>e.Name),
            _=>entries.OrderBy(e=>Rank(e)).ThenByDescending(e=>active.Contains(e.Name)).ThenBy(e=>e.Name)
        }).ToArray();
        gamePage=Math.Clamp(gamePage,0,Math.Max(0,(results.Length-1)/pageSize));
        int offset=gamePage*pageSize;
        gameCount.Text=results.Length==0?"No games found":$"{offset+1}–{Math.Min(offset+pageSize,results.Length)} of {results.Length:N0}";
        older.IsEnabled=gamePage>0;newer.IsEnabled=offset+pageSize<results.Length;
        counts.Clear();cards.Children.Clear();
        foreach(var e in results.Skip(offset).Take(pageSize))cards.Children.Add(Card(e));
        if(results.Length==0)cards.Children.Add(Text("No matching titles. Try a shorter title or reset the filters."));
        gameScroll.ScrollToHome();RefreshCounts();
    }
    void RefreshCounts(){
        foreach(var pair in counts)pair.Value.Text=people.Count(x=>x.Room==pair.Key)+" online";
    }
    Border Card(Entry e){
        var art=new Border{Child=Art(e),Width=145,Height=68,VerticalAlignment=VerticalAlignment.Center,ClipToBounds=true,Margin=new(3,3,9,3),Cursor=Cursors.Hand};
        art.MouseLeftButtonUp+=(_,_)=>GameDetails(e);
        var title=Text(e.Name,true,1);title.FontSize=13;title.TextWrapping=TextWrapping.NoWrap;title.TextTrimming=TextTrimming.CharacterEllipsis;title.ToolTip=e.Name;title.Cursor=Cursors.Hand;
        title.MouseLeftButtonUp+=(_,_)=>GameDetails(e);
        var count=Text("",false,1);count.FontSize=11;count.Foreground=Res("subtle");counts[e.Name]=count;
        DockPanel.SetDock(count,Dock.Right);
        var line=new DockPanel();line.Children.Add(count);line.Children.Add(title);
        var how=Text(e.Method+"   ·   "+e.Genre+(e.ListDate==""?"":"   ·   "+e.ListDate),false,1);how.Foreground=ColorOf(prefs.Skin=="White"?"#A42622":"#FF8074");
        var modes=Text(e.ModeText,false,1);modes.FontSize=11;
        var buttons=new WrapPanel();
        var star=Btn(prefs.Favorites.Contains(e.Name)?"★":"☆",()=>{Bookmark(e.Name);ShowCards();},31);star.ToolTip="Toggle bookmark";
        buttons.Children.Add(Btn("Join",()=>Join(e.Name),60,true));buttons.Children.Add(Btn("Details",()=>GameDetails(e),92));
        buttons.Children.Add(star);
        var body=new DockPanel{Margin=new(4,4,8,4)};
        body.Children.Add(art);body.Children.Add(Stack(line,how,modes,buttons));
        return new Border{Child=body,BorderBrush=ColorOf("#48000000"),BorderThickness=new(0,0,0,1),Background=ColorOf("#06FFFFFF")};
    }
}
