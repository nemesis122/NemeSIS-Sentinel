using System.Text.Json;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

// All coordinates in the art metadata are relative to the original unscaled PNG.
// No timers or sensor history here. GlassView supplies both the animation time and the smooth readings.
internal sealed partial class FlowGlass
{
    sealed class Plate
    {
        public required SKImage Dry, Ice, Amber, Ruby;
        public required SKRect Box;
        public float Radius;
        public SKPoint Feed, Drain;
    }
    static Stream Open(string name)=>typeof(FlowGlass).Assembly.GetManifestResourceStream("classicflow/"+name)
        ?? throw new InvalidDataException("Classic Tank Flow resource missing: "+name);
    static SKImage LoadImage(string name)
    {
        using var data=Open(name+".webp");
        using var bitmap=SKBitmap.Decode(data)??throw new InvalidDataException(name);
        return SKImage.FromBitmap(bitmap);
    }
    static readonly Lazy<Dictionary<string,Plate>> Plates=new(ReadPlates);
    static Dictionary<string,Plate> ReadPlates()
    {
        using var file=Open("geom.json");
        using var root=JsonDocument.Parse(file);
        var result=new Dictionary<string,Plate>();
        foreach(var finish in new[]{"dark","chrome"})
        foreach(var item in root.RootElement.EnumerateObject())
        {
            var k=item.Name;var j=item.Value;var a=j.GetProperty("inner");
            SKPoint Port(string key)=>j.TryGetProperty(key,out var point)?new SKPoint(point[0].GetSingle(),point[1].GetSingle()):default;
            // each finish has its own photographed set; the glass, the pipes and their places are the same in both
            var f=finish+"-"+k;
            result.Add(f,new Plate {
                Dry=LoadImage(f),Ice=LoadImage(f+"-full"),Amber=LoadImage(f+"-amber"),Ruby=LoadImage(f+"-ruby"),
                Box=SKRect.Create(a[0].GetSingle(),a[1].GetSingle(),a[2].GetSingle(),a[3].GetSingle()),
                Radius=j.GetProperty("radiusPx").GetSingle(),Feed=Port("inlet"),Drain=Port("outlet")
            });
        }
        return result;
    }
    // Tone-map only the dry bezel. The glass opening is composited independently.
    static SKColorFilter Finish(bool chrome)
    {
        var table=new byte[256];
        for(int i=0;i<256;i++){
            float f=i/255f;
            table[i]=Alpha(255*(chrome?MathF.Pow(f,.78f):.40f*f+.59f*MathF.Pow(f,4)));
        }
        return SKColorFilter.CreateTable(table);
    }
    static readonly SKColorFilter DarkFinish=Finish(false),ChromeFinish=Finish(true);
    readonly SKCanvas canvas;
    readonly Ink ink;
    readonly bool chrome,animated,bubbles,slosh;
    readonly float t;
    readonly VitraSettings cfg;
    public FlowGlass(SKCanvas canvas,Ink ink,bool chrome,VitraSettings cfg,float seconds)
    {
        this.canvas=canvas;this.ink=ink;this.chrome=chrome;this.cfg=cfg;
        animated=cfg.Animation&&cfg.FxHeroMotion;
        bubbles=animated&&cfg.SmartBubbles;slosh=animated&&cfg.FxSlosh;
        t=animated&&float.IsFinite(seconds)?seconds:0;
    }
    // Red and blue trade places (grey stays grey, cyan turns yellow), then green goes down towards amber and ruby.
    static SKColorFilter PipeTint(float hot)
    {
        float a=Math.Min(1,hot*2),g=hot<=.5f?.25f*a:.25f+.6f*(hot*2-1);
        return SKColorFilter.CreateColorMatrix(new float[]{1-a,0,a,0,0, g,1,-g,0,0, a,0,1-a,0,0, 0,0,0,1,0});
    }
    static byte Alpha(float n)=>(byte)Math.Clamp(n,0,255);
    static float Cycle(float x)=>x-MathF.Floor(x);
    static float Fraction(double f)=>double.IsFinite(f)?(float)Math.Clamp(f,0,1):0;
    static SKColor Tone(float v)
    {
        SKColor a=new(32,221,251),b=new(255,169,35);
        if(v>.5f){a=b;b=new(255,51,27);v-=.5f;}
        return new SKColor(Alpha(a.Red+(b.Red-a.Red)*2*v),Alpha(a.Green+(b.Green-a.Green)*2*v),Alpha(a.Blue+(b.Blue-a.Blue)*2*v));
    }
    static void Stroke(SKPaint p,float width,SKColor color)
    {
        p.Style=SKPaintStyle.Stroke;p.StrokeWidth=width;p.Color=color;
    }
    public void Draw(string name,SKRect bounds,double? reading,double heat,int seed,double activity=0,double? temp=null)
    {
        if(bounds.Width<=0||bounds.Height<=0)return;
        Plate source=Plates.Value[(chrome?"chrome-":"dark-")+name];
        float s=MathF.Min(bounds.Width/source.Dry.Width,bounds.Height/source.Dry.Height);
        float w=source.Dry.Width*s,h=source.Dry.Height*s;
        var dst=SKRect.Create(bounds.MidX-w*.5f,bounds.MidY-h*.5f,w,h);
        var box=new SKRect(dst.Left+w*source.Box.Left,dst.Top+h*source.Box.Top,
            dst.Left+w*source.Box.Right,dst.Top+h*source.Box.Bottom);
        SKPoint Map(SKPoint v)=>new(dst.Left+w*v.X,dst.Top+h*v.Y);
        var feed=Map(source.Feed);var drain=Map(source.Drain);
        bool isTank=name is "cpu" or "nvme" or "ram",known=reading.HasValue&&double.IsFinite(reading.Value);
        var hot=Fraction(heat);var color=Tone(hot);float flow=Fraction(activity);
        float f=Fraction(reading??0);
        using var outer=new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(dst);
        using var p=new SKPaint{IsAntialias=true,FilterQuality=SKFilterQuality.Medium};
        // the glass pipes change colour with the water that runs through them; the metal has no colour and stays
        if(hot>0&&name!="network")p.ColorFilter=PipeTint(hot);
        canvas.DrawImage(source.Dry,dst,p);p.ColorFilter=null;
        using(var clip=new SKAutoCanvasRestore(canvas))
        {
            using var cavity=new SKPath();cavity.AddRoundRect(box,source.Radius*s,source.Radius*s);
            canvas.ClipPath(cavity,SKClipOperation.Intersect,true);
            if(name=="network")
            {
                if(known)Network(box,source,dst,p,f,seed!=0);
                return;
            }
            if(known)
            {
                Water(source,dst,box,p,f,hot,seed,flow,feed,drain,isTank);
                if(isTank)ScaleMarks(box);
                // cold: frost and condensation on the inside of the glass; very busy: sparks
                if(name=="cpu")Fx.Liquid(canvas,box,box.Bottom-box.Height*f,temp,f,t,cfg,seed,frost:true,steam:false);
                if(name=="cpu")Fx.Wisps(canvas,box,box.Bottom-box.Height*f,temp,t,cfg,seed);
            }
        }
        // the inlet elbow, its nozzle and the drain are in the pictures; the jet and the water are drawn live
    }
    void ScaleMarks(SKRect b)
    {
        // Omit micro lettering at small sizes, keep the etched calibration strokes.
        bool numbers=b.Height>=85 && b.Width>=110;
        float x=b.Left+b.Width*.049f;
        using var p=new SKPaint{IsAntialias=true,Color=new SKColor(201,227,233,206),StrokeWidth=1};
        // The top and bottom of the glass are 100% and 0%. Label the three
        // unobstructed quarter ticks at their real heights, clear of the nozzle.
        for(int i=4;i<=19;i++)
        {
            bool major=i%5==0;
            if(!major&&b.Height<62)continue;
            float y=b.Top+b.Height*i*.05f;
            canvas.DrawLine(x,y,x+(major?6:3),y,p);
            if(major&&numbers)ink.Text((100-i*5).ToString(),x+8,y+3.8f,Fonts.LabelSemi,11,new SKColor(235,249,255),halo:true);
        }
    }
    void Water(Plate src,SKRect dst,SKRect b,SKPaint p,float f,float hot,int seed,float flow,SKPoint feed,SKPoint drain,bool tank)
    {
        float level=b.Bottom-b.Height*f;
        float phase=t*(2.04f+.14f*MathF.Sin(seed))+seed*2.39996f;
        float amplitude=slosh?Math.Min(b.Height*Math.Min(f,1-f)*.59f,tank?Math.Min(5.2f,b.Height*(.032f+flow*.023f)):Math.Min(.8f,b.Width*.092f)):0;
        float velocity=MathF.Sqrt(flow);
        float gap=Math.Max(0,level-feed.Y);
        float range=tank?Math.Min(b.Right-feed.X-3,MathF.Sqrt(gap*b.Height)*(.48f+.34f*velocity)):0;
        float impact=feed.X+range;
        float Surface(float u,float shift=0)
        {
            float d=Math.Abs(b.Left+u*b.Width-impact);
            float local=tank?MathF.Exp(-d/Math.Max(10,b.Height*.36f))*MathF.Sin(d*.38f-6.6f*t+seed+shift):0;
            return level+amplitude*(.52f*MathF.Sin(8.8f*u+phase+shift)+.23f*MathF.Sin(19.6f*u-phase*1.23f+shift)
                         +.12f*MathF.Sin(35*u+phase*1.67f)+.30f*local);
        }
        var tint=Tone(hot);
        if(f>0)
        {
            using var line=new SKPath();using var rear=new SKPath();
            int n=tank?Math.Clamp((int)(b.Width*.57f),42,160):8;
            for(int i=0;i<=n;i++)
            {
                float u=i/(float)n,x=b.Left+u*b.Width;
                if(i==0){line.MoveTo(x,Surface(u));rear.MoveTo(x,Surface(u,1.4f));}
                else {line.LineTo(x,Surface(u));rear.LineTo(x,Surface(u,1.4f));}
            }
            using(var under=new SKAutoCanvasRestore(canvas))
            {
                if(f<1){
                    using var pool=new SKPath(line);
                    pool.LineTo(b.Right,b.Bottom);pool.LineTo(b.Left,b.Bottom);pool.Close();
                    canvas.ClipPath(pool,SKClipOperation.Intersect,true);
                }
                p.Color=SKColors.White;
                canvas.DrawImage(hot<=.5f?src.Ice:src.Amber,dst,p);
                if(hot>0){
                    p.Color=SKColors.White.WithAlpha(Alpha(510*(hot<=.5f?hot:hot-.5f)));
                    canvas.DrawImage(hot<=.5f?src.Amber:src.Ruby,dst,p);
                }
                using var shade=SKShader.CreateLinearGradient(new SKPoint(0,level-amplitude),new SKPoint(0,level+amplitude+Math.Max(6,b.Height*.12f)),
                    new[]{tint.WithAlpha(139),tint.WithAlpha(0)},null,SKShaderTileMode.Clamp);
                p.Color=SKColors.White;p.Shader=shade;p.BlendMode=SKBlendMode.Plus;
                canvas.DrawRect(b,p);p.Shader=null;p.BlendMode=SKBlendMode.SrcOver;
                if(bubbles)
                {
                    int count=tank?Math.Clamp((int)(b.Width*b.Height/415f),10,70):3;
                    for(int i=0;i<count;i++)
                    {
                        float q=Cycle(i*.671f+seed*.33f),u=Cycle(i*.731f+i*i*.0469f+seed*.209f);
                        float k=Cycle(q+t*(.149f+.19f*Cycle(i*.52f+.17f)+.045f*velocity));
                        float x=b.Left+b.Width*(.052f+.896f*u+.018f*MathF.Sin(k*9+phase+i)),
                              y=b.Bottom-k*b.Height;
                        if(y<level-amplitude-2)continue;
                        float rad=tank?.52f+Math.Min(1.68f,b.Height*.018f)*Cycle(i*.419f+.67f):.49f;
                        Bubble(p,x,y,rad,tint,Math.Min(1,Math.Min(k,1-k)*10));
                    }
                    if(tank&&level<drain.Y)
                    {
                        for(int i=0;i<6;i++)
                        {
                            float a=Cycle(i*.291f+t*.51f),m=1-a;
                            Bubble(p,drain.X-m*b.Height*.31f,drain.Y-m*b.Height*(.066f+.14f*Cycle(i*.547f)),.76f,tint,MathF.Sin(a*MathF.PI));
                        }
                    }
                }
            }
            if(f<.998f)
            {
                Stroke(p,tank?1:.6f,tint.WithAlpha(139));canvas.DrawPath(rear,p);
                Stroke(p,tank?3.5f:1.7f,tint.WithAlpha(80));canvas.DrawPath(line,p);
                Stroke(p,tank?1.55f:1,tint);canvas.DrawPath(line,p);
                Stroke(p,.63f,new SKColor(239,255,255,221));canvas.DrawPath(line,p);
            }
        }
        // Feed above the free surface makes a ballistic jet. Once immersed only entrained bubbles remain.
        if(tank)
        {
            float hitY=Surface(Math.Clamp((impact-b.Left)/b.Width,0,1));
            if(gap>1 && range>1.5f)Jet(feed,new SKPoint(impact,hitY),b,tint,velocity,seed,p);
            else if(bubbles)
            {
                for(int i=0;i<11;i++)
                {
                    float a=Cycle(t*.76f+i*.331f);
                    Bubble(p,feed.X+a*b.Height*.48f,feed.Y+MathF.Sin(i*8.2f+a*6)*a*b.Height*.095f,1-a*.55f,tint,1-a);
                }
            }
        }
    }
    void Bubble(SKPaint p,float x,float y,float r,SKColor col,float opacity)
    {
        Stroke(p,Math.Min(.72f,r*.53f),col.WithAlpha(Alpha(167*opacity)));
        canvas.DrawCircle(x,y,r,p);
        p.Style=SKPaintStyle.Fill;p.Color=SKColors.White.WithAlpha(Alpha(227*opacity));
        canvas.DrawCircle(x-.31f*r,y-.37f*r,.39f*r,p);
    }
    void Network(SKRect b,Plate src,SKRect dst,SKPaint p,float f,bool reverse)
    {
        bool up=reverse;
        float speed=MathF.Sqrt(f),dx=up?-1:1;
        using(var level=new SKAutoCanvasRestore(canvas))
        {
            canvas.ClipRect(SKRect.Create(b.Left,b.Top,b.Width*f,b.Height));
            p.Color=SKColors.White;canvas.DrawImage(src.Ice,dst,p);
        }
        var blue=new SKColor(28,217,255);
        float u=Cycle((up?.17f:.32f)+t*.265f);
        float x=up?b.Right-u*b.Width:b.Left+u*b.Width,y=b.MidY;
        Stroke(p,.85f,blue.WithAlpha(80));canvas.DrawLine(b.Left,y,b.Right,y,p);
        if(!animated)return;
        float tail=b.Width*(.14f+speed*.23f);
        using var beam=SKShader.CreateLinearGradient(new SKPoint(x-dx*tail,y),new SKPoint(x,y),
           new[]{blue.WithAlpha(0),blue.WithAlpha(185),SKColors.White},new[]{0f,.86f,1f},SKShaderTileMode.Clamp);
        p.Shader=beam;p.Color=SKColors.White;p.StrokeWidth=.85f+speed;
        for(int i=-1;i<=1;i++)canvas.DrawLine(x-dx*tail,y+i*b.Height*.19f,x,y,p);
        p.Shader=null;
        using var local=new SKAutoCanvasRestore(canvas);canvas.Translate(x,y);canvas.Scale(2.15f,1);
        float radius=MathF.Max(1,b.Height*(.42f+.29f*speed));
        using var glow=SKShader.CreateRadialGradient(SKPoint.Empty,radius,new[]{SKColors.White,blue.WithAlpha(188),blue.WithAlpha(0)},
            new[]{0f,.26f,1f},SKShaderTileMode.Clamp);
        p.Shader=glow;p.Style=SKPaintStyle.Fill;p.BlendMode=SKBlendMode.Plus;canvas.DrawCircle(0,0,radius,p);
    }
}
