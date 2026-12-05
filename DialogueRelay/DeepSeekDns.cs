using System.Net;
using System.Net.Sockets;
using System.Text.Json;

// Resolve only the configured model host. TLS still authenticates api.deepseek.com.
internal sealed class DeepSeekDns : IDisposable
{
    private readonly HttpClient resolver;
    private readonly Func<CancellationToken,Task<IPAddress[]>> systemLookup;
    private readonly Func<DateTime> now;
    private readonly SemaphoreSlim gate=new(1,1);
    private IPAddress[] cached=[];
    private DateTime expires;

    internal DeepSeekDns():this(new HttpClient(new SocketsHttpHandler {
        UseProxy=true,AllowAutoRedirect=false,ConnectTimeout=TimeSpan.FromSeconds(3)
    }) {Timeout=TimeSpan.FromSeconds(4)},
        token=>Dns.GetHostAddressesAsync("api.deepseek.com",token),()=>DateTime.UtcNow) { }

    internal DeepSeekDns(HttpClient resolver,Func<CancellationToken,Task<IPAddress[]>> lookup,Func<DateTime> clock)
    {this.resolver=resolver;systemLookup=lookup;now=clock;}

    internal async Task<IPAddress[]> ResolveAsync(CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if(cached.Length>0&&now()<expires)return cached;
            using var budget=CancellationTokenSource.CreateLinkedTokenSource(token);
            budget.CancelAfter(TimeSpan.FromSeconds(2));
            try
            {
                var addresses=await systemLookup(budget.Token);
                if(addresses.Length>0){cached=addresses;expires=now().AddSeconds(30);return addresses;}
            }
            catch(SocketException) { }
            catch(OperationCanceledException) when(!token.IsCancellationRequested) { }
            token.ThrowIfCancellationRequested();
            Console.Error.WriteLine("System DNS unavailable; using HTTPS DNS for DeepSeek.");
            using var query=new HttpRequestMessage(HttpMethod.Get,
                "https://cloudflare-dns.com/dns-query?name=api.deepseek.com&type=A");
            query.Headers.Accept.ParseAdd("application/dns-json");
            using var response=await resolver.SendAsync(query,token);response.EnsureSuccessStatusCode();
            byte[] bytes=await response.Content.ReadAsByteArrayAsync(token);
            if(bytes.Length>16384)throw new SocketException((int)SocketError.HostNotFound);
            using var document=JsonDocument.Parse(bytes,new JsonDocumentOptions{MaxDepth=8});
            var root=document.RootElement;
            if(!root.TryGetProperty("Status",out var status)||status.GetInt32()!=0||
                !root.TryGetProperty("Question",out var questions)||questions.GetArrayLength()!=1||
                !string.Equals(questions[0].GetProperty("name").GetString()?.TrimEnd('.'),"api.deepseek.com",StringComparison.OrdinalIgnoreCase)||
                !root.TryGetProperty("Answer",out var answers))throw new SocketException((int)SocketError.HostNotFound);
            var found=new List<IPAddress>();int ttl=300;
            foreach(var answer in answers.EnumerateArray())
                if(answer.GetProperty("type").GetInt32()==1&&IPAddress.TryParse(answer.GetProperty("data").GetString(),out var address)&&IsPublicV4(address))
                {
                    found.Add(address);ttl=Math.Min(ttl,Math.Clamp(answer.GetProperty("TTL").GetInt32(),0,300));
                }
            if(found.Count==0)throw new SocketException((int)SocketError.HostNotFound);
            cached=found.Distinct().ToArray();expires=now().AddSeconds(ttl);return cached;
        }
        catch(JsonException){throw new SocketException((int)SocketError.HostNotFound);}
        catch(InvalidOperationException){throw new SocketException((int)SocketError.HostNotFound);}
        catch(KeyNotFoundException){throw new SocketException((int)SocketError.HostNotFound);}
        catch(FormatException){throw new SocketException((int)SocketError.HostNotFound);}
        finally{gate.Release();}
    }
    internal void Invalidate(){expires=DateTime.MinValue;}
    private static bool IsPublicV4(IPAddress address)
    {
        if(address.AddressFamily!=AddressFamily.InterNetwork)return false;
        var b=address.GetAddressBytes();
        return b[0]!=0&&b[0]!=10&&b[0]!=127&&b[0]<224&&!(b[0]==169&&b[1]==254)&&
            !(b[0]==172&&b[1]>=16&&b[1]<=31)&&!(b[0]==192&&b[1]==168);
    }
    public void Dispose(){resolver.Dispose();gate.Dispose();}
}
