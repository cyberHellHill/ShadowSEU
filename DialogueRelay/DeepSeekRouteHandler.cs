using System.Net;
using System.Net.Sockets;

// Keep traffic within the configured DeepSeek HTTPS endpoint. Try the OS proxy
// only after a failure establishing the direct connection, before an HTTP reply.
internal sealed class DeepSeekRouteHandler : HttpMessageHandler
{
    private readonly DeepSeekDns dns=new();
    private readonly HttpMessageInvoker direct;
    internal DeepSeekRouteHandler()
    {
        direct=new(new SocketsHttpHandler {
            UseProxy=false,AllowAutoRedirect=false,ConnectTimeout=TimeSpan.FromSeconds(6),
            PooledConnectionLifetime=TimeSpan.FromMinutes(2),ConnectCallback=ConnectDirectAsync
        });
    }

    private async ValueTask<Stream> ConnectDirectAsync(SocketsHttpConnectionContext context,CancellationToken token)
    {
        if(context.DnsEndPoint.Host!="api.deepseek.com"||context.DnsEndPoint.Port!=443)
            throw new HttpRequestException("Unexpected model endpoint");
        var addresses=await dns.ResolveAsync(token);SocketException? last=null;
        foreach(var address in addresses.OrderBy(p=>p.AddressFamily==AddressFamily.InterNetwork?0:1))
        {
            var socket=new Socket(address.AddressFamily,SocketType.Stream,ProtocolType.Tcp){NoDelay=true};
            try {await socket.ConnectAsync(address,443,token);return new NetworkStream(socket,ownsSocket:true);}
            catch(SocketException error){last=error;socket.Dispose();}
            catch{socket.Dispose();throw;}
        }
        dns.Invalidate();throw last??new SocketException((int)SocketError.HostUnreachable);
    }
    private readonly HttpMessageInvoker proxy = new(new SocketsHttpHandler
    {
        UseProxy = true, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(6),
        PooledConnectionLifetime = TimeSpan.FromMinutes(2)
    });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        byte[]? bytes = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(token);
        try { return await direct.SendAsync(request, token); }
        catch (HttpRequestException error) when (error.HttpRequestError is
            HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.SecureConnectionError)
        {
            if (HttpClient.DefaultProxy.IsBypassed(request.RequestUri!)) throw;
            Console.Error.WriteLine($"Direct connection failed ({error.HttpRequestError}); trying configured system proxy.");
        }
        catch (OperationCanceledException error) when (!token.IsCancellationRequested && error.InnerException is TimeoutException)
        {
            if (HttpClient.DefaultProxy.IsBypassed(request.RequestUri!)) throw;
            Console.Error.WriteLine("Direct connection establishment timed out; trying configured system proxy.");
        }
        using var retry = new HttpRequestMessage(request.Method, request.RequestUri)
        { Version = request.Version, VersionPolicy = request.VersionPolicy };
        foreach (var header in request.Headers) retry.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (bytes is not null)
        {
            retry.Content = new ByteArrayContent(bytes);
            foreach (var header in request.Content!.Headers)
                retry.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        return await proxy.SendAsync(retry, token);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { direct.Dispose(); proxy.Dispose(); dns.Dispose(); }
        base.Dispose(disposing);
    }
}
