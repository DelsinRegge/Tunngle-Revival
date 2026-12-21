global using System.IO;
global using System.Net;
global using System.Text;
global using System.Text.RegularExpressions;
global using System.Security.Cryptography;
global using System.Threading.Channels;
global using System.Text.Json;
namespace Revival;

public record Room(string Name, string Genre, int Online=0, int Capacity=64);
public record Player(int Id,string Name,string Room,string Session);
public record Message(string Kind,string Value="",int Id=0,string Extra="",Room[]? Rooms=null,Player[]? Players=null);
public static class Catalog {
    public static readonly string[] Groups = ["Shooter","Fun Shooter","Tactical Shooter","Strategy","Action","RPG","Sport","Misc","Boardgames","Simulation","Mix","Chat Lobbies","Communities"];
    public static readonly Room[] Base = Build();
    public static readonly Dictionary<string,Entry> Games=ReadEntries();
    public static readonly Room[] All=Base.Concat(Games.Values.Where(x=>!Base.Any(r=>r.Name==x.Name)).Select(x=>new Room(x.Name,x.Genre))).ToArray();
    public static readonly Dictionary<string,Room> Directory=All.ToDictionary(r=>r.Name,StringComparer.OrdinalIgnoreCase);
    public static readonly string[] AllGroups=Groups.Concat(Games.Values.Select(x=>x.Genre).Distinct().Except(Groups).Order()).ToArray();
    public record Entry(string Name,string Date,string Genre,string[] Via,string[] Modes){
        public string Method=>Via.FirstOrDefault()??"Game";
        public string ModeText=>Modes.Length==0?"Chat room":string.Join("   /   ",Modes);
        public string ListDate=>Date==""?"":Date[..4];
    }
    static Dictionary<string,Entry> ReadEntries(){
        using var s=typeof(Catalog).Assembly.GetManifestResourceStream("Revival.Games.tsv")??throw new InvalidDataException("Game catalog is missing.");
        using var r=new StreamReader(s,Encoding.UTF8);
        var all=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
        while(r.ReadLine() is string line){
            if(line=="")continue;
            var parts=line.Split('\t');
            string[] Fields(int n)=>parts[n].Split(',',StringSplitOptions.RemoveEmptyEntries);
            var e=new Entry(parts[0],parts[1],parts[2],Fields(3),Fields(4));
            all.Add(e.Name,e);
        }
        return all;
    }
    public static Room[] Expand(Message m){
        if(m.Value!="catalog-2")return m.Rooms!;
        var visible=m.Rooms!.DistinctBy(x=>x.Name).ToDictionary(r=>r.Name);
        return All.Select(r=>visible.GetValueOrDefault(r.Name,r)).Concat(visible.Values.Where(x=>!Directory.ContainsKey(x.Name))).ToArray();
    }
    static Room[] Build(){
        string[] names=[
        "007 Legends|25 To Life|Alien Breed: Impact|Alien Swarm|Alien Swarm (C-Class Emu)|Aliens versus Predator Classic 2000|Aliens vs Predator|Aliens vs Predator 2|Aliens vs Predator 2010|Aliens vs Predator 2: Primal Hunt|Aliens: Colonial Marines|Battlefield 1942|Battlefield 2|Battlefield Vietnam|Borderlands|Borderlands 2|Call of Duty|Call of Duty 2|Call of Duty 4: Modern Warfare|Call of Duty: Black Ops II Coop|Call of Duty: World at War Coop|Counter-Strike 1.6|Counter-Strike: Source|Crysis|Crysis Wars|Day of Defeat|DOOM|Far Cry|Far Cry 2|Gears of War|Half-Life|Half-Life 2: Deathmatch|Halo: Combat Evolved|Killing Floor|Killing Floor 2|Left 4 Dead|Left 4 Dead 2|Medal of Honor: Allied Assault|PAYDAY 2|Project IGI 2|Return to Castle Wolfenstein|Star Wars: Battlefront II|Team Fortress 2|Wolfenstein: Enemy Territory",
        "No One Lives Forever 2|Quake|Quake II|Quake III Arena|Serious Sam|Serious Sam 2|Unreal Tournament|Unreal Tournament 2004",
        "America's Army|America's Army 2.5|America's Army 3|ArmA II|ArmA III|ArmA III Apex|Operation Flashpoint|SWAT 4|Tom Clancy's Rainbow Six Siege [Europe]|Tom Clancy's Rainbow Six: Vegas 2|Tom Clancy's Ghost Recon",
        "Age of Empires|Age of Empires II|Age of Empires III|Age of Mythology|Command & Conquer: Generals|Command & Conquer: Generals Zero Hour|Command & Conquer: Red Alert 2|Command & Conquer: Red Alert 3|Command & Conquer: Yuri's Revenge|Company of Heroes|Empire Earth|Heroes of Might and Magic III|Heroes of Might and Magic V|Rise of Nations|Sid Meier's Civilization IV|Sid Meier's Civilization V|StarCraft: Brood War|Stronghold Crusader|Supreme Commander|The Battle for Middle-earth II|Warcraft III: The Frozen Throne|Warhammer 40,000: Dawn of War|World in Conflict",
        "Dead Island|Dead Island Riptide|Dead Rising 2|Dying Light|Grand Theft Auto IV|Resident Evil 5|Saints Row: The Third|Splinter Cell: Chaos Theory|Tom Clancy's Splinter Cell: Conviction",
        "Baldur's Gate|Baldur's Gate II|Diablo|Diablo II: Lord of Destruction|Dungeon Siege|Neverwinter Nights|Sacred|Titan Quest|Torchlight II",
        "FIFA 07|FIFA 11|FlatOut 2|GRID|Need for Speed: Most Wanted|Need for Speed: Underground 2|Re-Volt|TrackMania Nations Forever",
        "7 Days to Die|Don't Starve Together|Factorio|Garry's Mod|Minecraft|Project Zomboid|Terraria|Unturned",
        "Chess|Monopoly|Risk|Tabletop Simulator|Worms Armageddon",
        "Euro Truck Simulator 2|Farming Simulator|IL-2 Sturmovik|OpenTTD|RollerCoaster Tycoon 2|SimCity 4",
        "Game Night|Miscellaneous Games|Retro Games|General Chat",
        "Tunngle Lobby|English Chat|German Chat|International Chat",
        "Co-op Games|Classic Games|Strategy Players"
        ];
        return names.SelectMany((s,i)=>s.Split('|').Select(n=>new Room(n,Groups[i]))).ToArray();
    }
    public static bool ValidName(string? name,int max=24)=>name is {Length:>0} && name.Length<=max && name==name.Trim() && Regex.IsMatch(name,@"\A[\p{L}\p{N} _.'()&+:!\[\]\-]+\z");
}
