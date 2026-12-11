using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

namespace Vitra.App;

/// <summary>Phone view: a very small web server that shows the sidebar as a page in the browser of a phone in the
/// own network. Off until switched on. It only hands out the page and a picture of the sidebar: nothing can be
/// changed through it, and it answers private network addresses only.</summary>
public sealed class PhoneServer : IDisposable
{
    private readonly Func<Readout?> readout; private readonly Func<VitraSettings> settings;
    private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    private TcpListener? listener; private CancellationTokenSource? stop; private int streams;
    private readonly object frameGate = new(); private byte[]? frame; private double frameAt = -10; private int frameW;
    public int Port { get; private set; }
    public bool Running => listener != null;
    /// <summary>Why the server could not start (the port is taken, for example), or null.</summary>
    public string? Error { get; private set; }

    public PhoneServer(Func<Readout?> readout, Func<VitraSettings> settings) { this.readout = readout; this.settings = settings; }

    /// <summary>Starts, stops or moves the server so that it matches the settings.</summary>
    public void Apply(bool on, int port)
    {
        if (on && Running && port == Port) return;
        Stop();
        if (!on) { Error = null; return; }
        try
        {
            var l = new TcpListener(IPAddress.Any, port); l.Start(16);
            listener = l; Port = port; Error = null; stop = new CancellationTokenSource();
            var token = stop.Token;
            Task.Run(() => AcceptLoop(l, token));
        }
        catch (Exception e) { listener = null; Error = e is SocketException ? $"Port {port} is in use" : e.Message; Platform.Log(e, "phone view"); }
    }

    private void Stop()
    {
        try { stop?.Cancel(); listener?.Stop(); } catch { }
        listener = null; stop = null;
    }
    public void Dispose() => Stop();

    /// <summary>The address of this computer in the home network (the adapter that has a gateway), or null.</summary>
    public static string? LocalAddress()
    {
        try
        {
            // first the adapter that leads to the router, then any adapter with a home-network address
            foreach (bool needGateway in new[] { true, false })
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                    var ip = ni.GetIPProperties();
                    if (needGateway && !ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any))) continue;
                    var a = ip.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork && IsPrivate(u.Address) && !IPAddress.IsLoopback(u.Address));
                    if (a != null) return a.Address.ToString();
                }
        }
        catch { }
        return null;
    }

    /// <summary>Home and office networks, and this computer itself. Addresses from the internet get no answer.</summary>
    public static bool IsPrivate(IPAddress a)
    {
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
        if (IPAddress.IsLoopback(a)) return true;
        if (a.AddressFamily == AddressFamily.InterNetworkV6) return a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || (a.GetAddressBytes()[0] & 0xFE) == 0xFC;
        byte[] b = a.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
    }

    private async Task AcceptLoop(TcpListener l, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await l.AcceptTcpClientAsync(token); } catch { break; }
            _ = Task.Run(() => Serve(client, token));
        }
    }

    private void Serve(TcpClient client, CancellationToken token)
    {
        try
        {
            using (client)
            {
                client.ReceiveTimeout = 3000; client.SendTimeout = 5000;
                using var net = client.GetStream();
                // the request line is all that matters: read up to the end of the header, at most 4 KB
                var buf = new byte[4096]; int n = 0;
                while (n < buf.Length)
                {
                    int got = net.Read(buf, n, buf.Length - n); if (got <= 0) break; n += got;
                    if (n >= 4 && Encoding.ASCII.GetString(buf, 0, n).Contains("\r\n\r\n")) break;
                }
                string head = Encoding.ASCII.GetString(buf, 0, n); string[] first = head.Split('\n')[0].Trim().Split(' ');
                bool local = client.Client.RemoteEndPoint is IPEndPoint ep && IsPrivate(ep.Address);
                if (!local) { Send(net, "403 Forbidden", "text/plain", Encoding.UTF8.GetBytes("Sentinel answers in your own network only.")); return; }
                if (first.Length < 2 || first[0] != "GET") { Send(net, "405 Method Not Allowed", "text/plain", Encoding.UTF8.GetBytes("Only GET.")); return; }
                string path = first[1], query = ""; int q = path.IndexOf('?'); if (q >= 0) { query = path[(q + 1)..]; path = path[..q]; }
                if (path == "/") Send(net, "200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Page));
                else if (path == "/frame.jpg")
                {
                    int w = 720; foreach (string kv in query.Split('&')) if (kv.StartsWith("w=") && int.TryParse(kv[2..], out int v)) w = v;
                    byte[]? jpg = Frame(Math.Clamp(w / 120 * 120, 360, 1080), .9);
                    if (jpg == null) Send(net, "503 Service Unavailable", "text/plain", Encoding.UTF8.GetBytes("No values yet.")); else Send(net, "200 OK", "image/jpeg", jpg);
                }
                else if (path == "/stream.mjpg")
                {
                    int w = 720; foreach (string kv in query.Split('&')) if (kv.StartsWith("w=") && int.TryParse(kv[2..], out int v)) w = v;
                    Stream(net, Math.Clamp(w / 120 * 120, 360, settings().PhoneSmooth >= 2 ? 600 : 720), token);
                }
                else if (path == "/state.json")
                {
                    var r = readout();
                    string json = System.Text.Json.JsonSerializer.Serialize(new { alarm = r?.Alarm, smooth = settings().PhoneSmooth });
                    Send(net, "200 OK", "application/json", Encoding.UTF8.GetBytes(json));
                }
                else Send(net, "404 Not Found", "text/plain", Encoding.UTF8.GetBytes("Not found."));
            }
        }
        catch { /* a phone that went away in the middle of an answer */ }
    }

    /// <summary>Pictures per second for the phone: saving 1, normal 12, smooth 30.</summary>
    public static int Fps(int smooth) => smooth <= 0 ? 1 : smooth == 1 ? 12 : 30;

    /// <summary>A live picture stream (MJPEG): every phone browser shows it in a plain image, frame after frame,
    /// until the page is closed. At most four phones at once.</summary>
    private void Stream(NetworkStream net, int width, CancellationToken token)
    {
        if (Interlocked.Increment(ref streams) > 4) { Interlocked.Decrement(ref streams); Send(net, "503 Service Unavailable", "text/plain", Encoding.UTF8.GetBytes("Too many phones.")); return; }
        try
        {
            byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: multipart/x-mixed-replace; boundary=frame\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n");
            net.Write(head, 0, head.Length);
            var tick = System.Diagnostics.Stopwatch.StartNew(); double next = 0;
            while (!token.IsCancellationRequested)
            {
                int fps = Fps(settings().PhoneSmooth); double step = 1.0 / fps;
                byte[]? jpg = Frame(width, step * .8);
                if (jpg != null)
                {
                    byte[] part = Encoding.ASCII.GetBytes($"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpg.Length}\r\n\r\n");
                    net.Write(part, 0, part.Length); net.Write(jpg, 0, jpg.Length); net.Write("\r\n"u8); net.Flush();
                }
                next += step; double wait = next - tick.Elapsed.TotalSeconds;
                if (wait < -1) next = tick.Elapsed.TotalSeconds; // a slow phone: no catching up
                if (wait > 0) Thread.Sleep(TimeSpan.FromSeconds(wait));
            }
        }
        finally { Interlocked.Decrement(ref streams); }
    }

    private static void Send(NetworkStream net, string status, string type, byte[] body)
    {
        byte[] head = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n");
        net.Write(head, 0, head.Length); net.Write(body, 0, body.Length); net.Flush();
    }

    /// <summary>The sidebar as a picture for a phone: always upright, 480 wide, in the chosen design with the chosen
    /// sensors. One picture serves every phone that asks within the same second.</summary>
    private byte[]? Frame(int width, double maxAge)
    {
        lock (frameGate)
        {
            double now = clock.Elapsed.TotalSeconds;
            if (frame != null && frameW == width && now - frameAt < maxAge) return frame;
            Readout? r = readout(); if (r == null) return null;
            VitraSettings s = settings().Copy();
            s.Edge = Edge.Right; s.Columns = 1; s.Fullscreen = false; s.SidebarWidth = 480; s.Opacity = 100;
            float scale = width / 480f;
            using var surface = SKSurface.Create(new SKImageInfo(width, (int)MathF.Round(1080 * scale), SKColorType.Rgba8888, SKAlphaType.Premul));
            if (surface == null) return null;
            var c = surface.Canvas; c.Clear(SKColors.Black); c.Scale(scale);
            // one design at a time is drawn in the whole program: the sidebar on the PC waits this short moment
            lock (Scene.Gate) new Scene(c, r, s, (float)(now * s.TempoFactor), GlassView.Logo).Draw(480, 1080, DateTime.Now.ToString("HH:mm"));
            using var img = surface.Snapshot(); using var data = img.Encode(SKEncodedImageFormat.Jpeg, maxAge < .05 ? 72 : maxAge < .5 ? 76 : 86);
            frame = data.ToArray(); frameAt = now; frameW = width;
            return frame;
        }
    }

    private const string Page = """
<!doctype html>
<html lang="en"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<meta name="theme-color" content="#000000"><meta name="apple-mobile-web-app-capable" content="yes">
<title>NemeSIS Sentinel</title>
<style>
html,body{margin:0;height:100%;background:#000;color:#9aa6b2;font:14px system-ui,sans-serif}
body{display:flex;align-items:flex-start;justify-content:center}
img{display:block;width:100%;max-width:calc(100vh * 480 / 1080);height:auto}
#m{position:fixed;left:0;right:0;bottom:12px;text-align:center;display:none}
#red{position:fixed;inset:0;pointer-events:none;display:none;box-shadow:inset 0 0 0 6px #ff3b3b,inset 0 0 60px 10px rgba(255,40,40,.55);animation:p 1s ease-in-out infinite}
@keyframes p{50%{opacity:.35}}
#note{position:fixed;left:12px;right:12px;top:max(12px,env(safe-area-inset-top));display:none;padding:12px 14px;border-radius:14px;background:rgba(40,8,10,.94);border:2px solid #ff3b3b;color:#fff;font-weight:600;text-align:center}
#note b{color:#ff6b6b;display:block;font-size:13px;letter-spacing:.06em}
#snd{transition:opacity .6s;position:fixed;right:12px;bottom:max(12px,env(safe-area-inset-bottom));padding:9px 14px;border-radius:20px;border:1px solid #5a4a20;background:rgba(20,16,8,.9);color:#e8b44a;font:600 13px system-ui,sans-serif}
</style></head><body>
<img id="f" alt="NemeSIS Sentinel"><div id="m">Sentinel does not answer. Is the PC on?</div>
<div id="red"></div><div id="note"><b>&#9888; NemeSIS SENTINEL</b><span id="nt"></span></div>
<button id="snd">&#128276; Enable alarm sound</button>
<script>
var f=document.getElementById('f'),m=document.getElementById('m'),red=document.getElementById('red'),note=document.getElementById('note'),nt=document.getElementById('nt'),snd=document.getElementById('snd');
var w=Math.min(1080,Math.max(360,Math.round(Math.min(window.innerWidth,window.innerHeight*480/1080)*(window.devicePixelRatio||1))));
var smooth=-1,busy=false,miss=0,poll=null,ac=null,alarm=null,beepAt=0;
// saving: one picture a second; normal and smooth: a live stream
function stopAll(){if(poll){clearInterval(poll);poll=null}f.onerror=null;f.removeAttribute('src')}
function pic(){if(busy||document.hidden)return;busy=true;var i=new Image();
i.onload=function(){f.src=i.src;busy=false;miss=0;m.style.display='none'};
i.onerror=function(){busy=false;if(++miss>3)m.style.display='block'};
i.src='/frame.jpg?w='+w+'&t='+Date.now()}
function start(){stopAll();if(document.hidden)return;
if(smooth<=0){pic();poll=setInterval(pic,1000)}
else{f.onload=function(){m.style.display='none'};f.onerror=function(){m.style.display='block';setTimeout(function(){if(!document.hidden)start()},2000)};f.src='/stream.mjpg?w='+w+'&t='+Date.now()}}
function beep(){if(!ac)return;var t=ac.currentTime;[0,.32].forEach(function(d){var o=ac.createOscillator(),g=ac.createGain();o.type='square';o.frequency.value=880;g.gain.setValueAtTime(.0001,t+d);g.gain.exponentialRampToValueAtTime(.25,t+d+.02);g.gain.exponentialRampToValueAtTime(.0001,t+d+.24);o.connect(g);g.connect(ac.destination);o.start(t+d);o.stop(t+d+.26)})}
function state(){var x=new XMLHttpRequest();x.open('GET','/state.json?t='+Date.now());x.timeout=3000;
x.onload=function(){try{var s=JSON.parse(x.responseText);
if(s.smooth!==smooth){smooth=s.smooth;start()}
var a=s.alarm||null;red.style.display=note.style.display=a?'block':'none';if(a)nt.textContent=a+' \u2013 too hot';
if(a&&!ac){snd.style.display='block';snd.style.opacity='1';snd.style.pointerEvents='auto'}
if(a){var now=Date.now();if(!alarm||now-beepAt>2500){beepAt=now;beep();if(navigator.vibrate)navigator.vibrate([300,150,300])}}
alarm=a}catch(e){}};x.send()}
function arm(){try{ac=ac||new (window.AudioContext||window.webkitAudioContext)();ac.resume()}catch(e){}snd.style.display='none'}
snd.onclick=function(){arm();beep()};document.addEventListener('click',arm);setTimeout(function(){if(!alarm)snd.style.opacity='0',snd.style.pointerEvents='none'},8000);
state();setInterval(state,1000);
document.addEventListener('visibilitychange',function(){if(document.hidden)stopAll();else start()});
if(navigator.wakeLock){var lock=function(){navigator.wakeLock.request('screen').catch(function(){})};lock();document.addEventListener('visibilitychange',function(){if(!document.hidden)lock()})}
</script></body></html>
""";
}
