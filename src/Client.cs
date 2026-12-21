using System.Net.Http;
using System.Net.Http.Json;

namespace Revival;

// Only this class performs network I/O. All routes are relative to one HTTPS service.
internal sealed class Client : IDisposable {
    private static readonly HttpClient Http=new(new SocketsHttpHandler{
        AllowAutoRedirect=false,UseCookies=false,PooledConnectionLifetime=TimeSpan.FromMinutes(5)
    }){
        BaseAddress=new Uri("https://revival-central-lan.merereed32.chatgpt.site/v2/"),
        Timeout=TimeSpan.FromSeconds(14),MaxResponseContentBufferSize=512*1024
    };
    private record Login(int slot,string sid,string token,long cursor);
    private record Member(int slot,string sid,string label,int room);
    private record Post(long seq,int slot,string label,string kind,string body,int room);
    private record Snapshot(Member[] players,Post[] events,long cursor);
    private record Command(string Op,object? Value=null,string? Recipient=null,string Label="");
    private sealed class Rejected(string message):Exception(message);
    private static readonly Room[] Index=Catalog.All.OrderBy(r=>r.Name,StringComparer.Ordinal).ToArray();
    private readonly Channel<Command> commands=Channel.CreateBounded<Command>(30);
    private readonly CancellationTokenSource stop=new();
    private readonly Login login;
    private Member[] members=[];
    private Action<Message> publish=_=>{};
    public int Id=>login.slot;
    public Task Ended{get;private set;}=Task.CompletedTask;
    private Client(Login session)=>login=session;
    private static string RoomName(int n)=>n>0&&n<=Index.Length?Index[n-1].Name:"";
    public static string Error(Exception ex)=>ex is Rejected?ex.Message:"Central is unavailable. Choose Go online to try again.";

    private static async Task<T> Request<T>(string route,object payload,string? token=null,CancellationToken cancel=default){
        using var req=new HttpRequestMessage(HttpMethod.Post,route);
        if(token!=null)req.Headers.Add("X-Revival-Session",token);
        req.Content=new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(payload));
        req.Content.Headers.ContentType=new("application/json");
        using var res=await Http.SendAsync(req,cancel);
        if(!res.IsSuccessStatusCode){
            if(res.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest or HttpStatusCode.TooManyRequests){
                var json=await res.Content.ReadFromJsonAsync<JsonElement>(cancel);
                throw new Rejected(json.GetProperty("error").GetString()??"Request declined");
            }
            throw new HttpRequestException();
        }
        return (await res.Content.ReadFromJsonAsync<T>(cancel))!;
    }
    public static async Task<Client> Open(string name,string group){
        if(!Catalog.ValidName(name)||group!=""&&!Regex.IsMatch(group,@"\A[a-f0-9]{32}\z"))
            throw new Rejected("Check the nickname and group in Settings.");
        var session=await Request<Login>("open",new {version=2,name,group});
        return new Client(session);
    }
    public void Send(string kind,string value="",int id=0,string session=""){
        var to=members.FirstOrDefault(p=>p.slot==id&&p.sid==session);
        Command? cmd=kind switch {
            "refresh"=>new("poll"),
            "join" when Catalog.Directory.ContainsKey(value)=>new("join",Array.FindIndex(Index,r=>r.Name==Catalog.Directory[value].Name)+1),
            "leave"=>new("leave"),
            "say" or "nick" or "topic" or "event"=>new(kind,value),
            "dm" when to!=null=>new("dm",value,to.sid,to.label),
            _=>null
        };
        if(cmd==null||!commands.Writer.TryWrite(cmd))publish(new("error",cmd==null?"Player unavailable.":"Too many requests. Please wait."));
    }
    public void Start(Action<Message> update,Action<string> lost){
        publish=update;
        _=Run(lost);
    }
    private async Task Run(Action<string> lost){
        var cursor=login.cursor;
        try{
            while(!stop.IsCancellationRequested){
                var cmd=commands.Reader.TryRead(out var ready)?ready:new Command("poll");
                Snapshot result;
                try{
                    result=await Request<Snapshot>("sync",new{op=cmd.Op,value=cmd.Value,to=cmd.Recipient,cursor},login.token,stop.Token);
                }catch(Rejected rejected) when(cmd.Op!="poll"){
                    if(!stop.IsCancellationRequested)publish(new("error",rejected.Message));
                    continue;
                }
                if(stop.IsCancellationRequested)return;
                cursor=result.cursor;
                if(!members.SequenceEqual(result.players)||cmd.Op=="nick"){
                    members=result.players;
                    var players=members.Select(m=>new Player(m.slot,m.label,RoomName(m.room),m.sid)).ToArray();
                    var rooms=members.Where(m=>m.room>0&&m.room<=Index.Length).GroupBy(m=>m.room)
                        .Select(g=>Index[g.Key-1] with {Online=g.Count()}).ToArray();
                    publish(new("state","catalog-2",Rooms:rooms,Players:players));
                }
                if(cmd.Op=="dm")publish(new("sent",(string)cmd.Value!,Id,cmd.Label));
                foreach(var e in result.events){
                    if(e.kind is "say" or "dm" or "topic" or "event")publish(new(e.kind,e.body,e.slot,e.label));
                }
                if(result.events.Length==48)continue;
                using var idle=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                idle.CancelAfter(TimeSpan.FromSeconds(2));
                try{await commands.Reader.WaitToReadAsync(idle.Token);}
                catch(OperationCanceledException) when(idle.IsCancellationRequested){}
            }
        }catch(Exception ex){if(!stop.IsCancellationRequested)lost(Error(ex));}
    }
    private async Task SignOut(){
        try{await Request<JsonElement>("close",new{},login.token);}catch(Exception){/* The directory expires an unreachable session automatically. */}
    }
    public void Dispose(){
        if(stop.IsCancellationRequested)return;
        stop.Cancel();commands.Writer.TryComplete();
        Ended=SignOut();
    }
}
