namespace Revival;
public partial class Desktop {
    void OnlineOptions(){
        var body=Stack(Header("Chat groups"),Text("A group has its own room directory and chat. Anyone with its code can enter. Keep the code private."),
            Text((client!=null?"Online in ":connecting?"Connecting to ":"Selected group • ")+CommunityName,true));
        async void Switch(string group){
            prefs.Group=group;Save();await ConnectCentral();
        }
        if(prefs.Group!=""){
            body.Children.Add(Line(Btn("Copy group code",()=>Copy(prefs.Group)),Btn("Return to public lobby",()=>Switch(""))));
        }
        if(client==null&&!connecting)body.Children.Add(Btn("Go online",()=>Switch(prefs.Group),140,true));
        else body.Children.Add(Btn("Go offline",GoOffline,140));
        var code=Field("",32);
        body.Children.Add(Stack(Header("Private group"),
            Text("Create a group, then open Groups again to copy its code. Friends can paste it below to find you."),
            Btn("Create private group",()=>Switch(Guid.NewGuid().ToString("N")),175,true),
            Text("Group code"),code,Btn("Join private group",()=>{
                var group=code.Text.Trim().ToLowerInvariant();
                if(!Regex.IsMatch(group,@"\A[0-9a-f]{32}\z")){Alert("Enter a 32-character group code.");return;}
                Switch(group);
            },175),Text("Changing groups clears the conversation on this PC. You can return to a group if you have its code.")));
        Page.Child=Scroll(body);
    }
    void Settings(){
        var name=Field(nick,24);
        var skin=Filter("Theme","Grey",["Black","White"]);skin.SelectedItem=prefs.Skin;
        var body=Stack(Header("Profile"),Text("Choose a nickname. Other players in the same group see this and the room you join."),name,
            Btn("Save nickname",()=>{
                string value=name.Text.Trim();
                if(!Catalog.ValidName(value)){Alert("Enter a nickname of up to 24 letters, digits, spaces or simple punctuation.");return;}
                if(connecting){Alert("Wait for the connection to finish.");return;}
                if(client!=null)client.Send("nick",value);
                else{prefs.Name=value;Save();}
            },136,true),
            Header("Startup and privacy"),
            Check("Go online automatically on startup",prefs.AutoOnline,v=>{prefs.AutoOnline=v;Save();}),
            Check("Close to the system tray",prefs.CloseToTray,v=>{prefs.CloseToTray=v;Save();UpdateTrayTip();}),
            Text("Closing to the tray keeps chat online. Use Go offline to disconnect or choose Exit from the tray icon."),
            Header("Appearance and sound"),Line(Text("Theme"),skin),
            Check("Compact layout",prefs.Compact,v=>{prefs.Compact=v;StyleShell();Save();}),
            Check("Play chat sounds",prefs.Sound,v=>{prefs.Sound=v;StyleShell();Save();}),
            Check("Hide empty rooms",prefs.Empty,v=>{prefs.Empty=v;Save();}),
            Btn("Privacy and help",()=>ShowPage("Help"),145));
        skin.SelectionChanged+=(_,_)=>{prefs.Skin=(string)skin.SelectedItem;Save();StyleShell();Settings();ShowSide(side);};
        Page.Child=Scroll(body);
    }
    void Help(){
        Page.Child=Scroll(Stack(Header("Tunngle Revival   •   Public edition   1.6"),
            Text("Search Games offline, then join a room to talk to other players. Joining does not connect games. You can also click Go online and double-click a room."),
            Header("Privacy"),
            Text("The app contacts Revival Central over HTTPS. The hosting service sees your connection address. Other members get a nickname, temporary player ID, room and the messages you send."),
            Text("Chat is readable by the service. Messages expire from the live directory after one minute. They can stay visible in open clients. Nicknames can be reused. Avoid personal information."),
            Text("To disconnect, click Go offline. To exit, right-click the tray icon and select Exit Tunngle Revival."),
            Header("Chat shortcuts"),
            Text("Right-click a name to mute someone or add a friend. Click a name to chat privately. Type /help to see room commands."),
            Line(Btn("Game directory",OpenGames),Btn("Groups",()=>ShowPage("Groups")),Btn("Settings",()=>ShowPage("Settings")))));
    }
}
