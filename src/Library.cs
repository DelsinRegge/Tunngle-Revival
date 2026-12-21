using Entry=Revival.Catalog.Entry;
namespace Revival;
public partial class Desktop {
    UIElement Art(Entry e){
        string[] tones=["#922B28","#304E6F","#276058","#5A426E","#885730","#3A5264"];
        int idx=e.Name.Sum(c=>(int)c)%tones.Length;
        var grid=new Grid{Background=new LinearGradientBrush(ColorOf(tones[idx]).Color,ColorOf("#141517").Color,26),ClipToBounds=true};
        grid.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M -6 92 L 95 -9 M 16 92 L 117 -9 M 38 92 L 139 -9"),Stroke=ColorOf("#15FFFFFF"),StrokeThickness=8});
        var title=Text(e.Name,true,7);title.TextAlignment=TextAlignment.Center;title.FontFamily=new("Segoe UI");title.FontSize=14;title.MaxHeight=60;title.TextTrimming=TextTrimming.CharacterEllipsis;title.Foreground=Brushes.White;
        grid.Children.Add(title);return grid;
    }
    void GameDetails(Entry e){
        var dialog=new Window{Owner=this,Title=e.Name,Width=420,SizeToContent=SizeToContent.Height,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=Res("panel"),Foreground=Res("ink")};
        var content=Stack(new Border{Child=Art(e),Height=94},Text(e.Name,true),Text(e.Genre+"   •   "+e.ModeText),
            Text(string.Join("   /   ",e.Via.Append(e.Date).Where(x=>x.Length>0))),
            Text(people.Count(x=>x.Room==e.Name)+" in chat. Joining a room opens text chat only."),
            Line(Btn("Join room",()=>dialog.DialogResult=true,102,true),Btn("Back",()=>dialog.Close(),80)));
        content.Margin=new(14);dialog.Content=content;
        if(dialog.ShowDialog()==true)Join(e.Name);
    }
}
