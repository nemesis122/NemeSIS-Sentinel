using SkiaSharp;

namespace Vitra.Render;

// The water of Classic Tank Dark for glasses of any shape: the same photographed water (without the pipes), waves,
// bubbles, waterline and jet. The Crystal designs draw all their glasses with it.
internal sealed partial class FlowGlass
{
    static readonly Lazy<Dictionary<string,SKImage[]>> Waters=new(()=>new[]{"tank","wide","tube"}
        .ToDictionary(k=>k,k=>new[]{LoadImage("water-"+k+"-full"),LoadImage("water-"+k+"-amber"),LoadImage("water-"+k+"-ruby")}));

    // The picture keeps its proportions: as high as the glass, cut or mirrored at the sides, so bubbles stay round.
    void Photo(SKRect b,SKPaint p,float hot,int seed,byte opacity)
    {
        float a=b.Width/Math.Max(1,b.Height);
        var set=Waters.Value[a<2.4f?"tank":a<11?"wide":"tube"];
        float s=b.Height/set[0].Height,spare=set[0].Width*s-b.Width;
        float left=b.Left-(spare>0?spare*(a<.5f?Cycle(seed*.618f):.5f):0);
        void Layer(SKImage image,byte alpha)
        {
            using var shader=image.ToShader(SKShaderTileMode.Mirror,SKShaderTileMode.Clamp,new SKMatrix(s,0,left,0,s,b.Top,0,0,1));
            p.Shader=shader;p.Color=SKColors.White.WithAlpha(alpha);p.Style=SKPaintStyle.Fill;p.FilterQuality=SKFilterQuality.Medium;
            canvas.DrawRect(b,p);p.Shader=null;
        }
        Layer(hot<=.5f?set[0]:set[1],opacity);
        if(hot>0)Layer(hot<=.5f?set[1]:set[2],Alpha(2*opacity*(hot<=.5f?hot:hot-.5f)));
        p.Color=SKColors.White;
    }

    /// <summary>Water in a standing glass (the canvas is already clipped to its inside). "inside" draws what stands in the
    /// water (the reactor's fuel rods), as light over the photographed water.</summary>
    public void Pool(SKRect b,float f,float hot,int seed,float flow,bool vial,float surge=0,SKPoint? spout=null,bool arc=false,Action? inside=null)
    {
        f=Fraction(f);hot=Fraction(hot);
        if(f<=0||b.Width<=0||b.Height<=0)return;
        using var p=new SKPaint{IsAntialias=true};
        var tint=Tone(hot);
        float level=b.Bottom-b.Height*f,phase=t*(2.04f+.14f*MathF.Sin(seed))+seed*2.39996f,velocity=MathF.Sqrt(Fraction(flow));
        float amp=slosh?Math.Min(b.Height*Math.Min(f,1-f)*.59f,vial?Math.Min(.8f,b.Width*.092f):Math.Min(5.2f,b.Height*(.028f+flow*.02f+Math.Min(.05f,surge*.09f)))):0;
        float gap=spout is {} sp?level-sp.Y:0;
        bool jet=spout!=null&&gap>Math.Max(2,b.Height*.06f);
        float range=spout is {} so&&arc?Math.Min(b.Right-so.X-3,MathF.Sqrt(Math.Max(0,gap)*b.Height)*(.3f+.22f*velocity)):0;
        float impact=spout is {} si?si.X+range:b.MidX;
        float Surface(float u,float shift=0)
        {
            float x=b.Left+u*b.Width,d=Math.Abs(x-impact),wall=Math.Min(x-b.Left,b.Right-x);
            float local=jet?MathF.Exp(-d/Math.Max(10,b.Height*.36f))*MathF.Sin(d*.38f-6.6f*t+seed+shift):0;
            return level+amp*(.52f*MathF.Sin(8.8f*u+phase+shift)+.23f*MathF.Sin(19.6f*u-phase*1.23f+shift)+.12f*MathF.Sin(35*u+phase*1.67f)+.3f*local)
                -Math.Min(2,b.Height*.03f)*MathF.Exp(-wall/2.6f);
        }
        using var line=new SKPath();using var rear=new SKPath();
        int n=vial?8:Math.Clamp((int)(b.Width*.57f),42,160);
        for(int i=0;i<=n;i++)
        {
            float u=i/(float)n,x=b.Left+u*b.Width;
            if(i==0){line.MoveTo(x,Surface(u));rear.MoveTo(x,Surface(u,1.4f));}else{line.LineTo(x,Surface(u));rear.LineTo(x,Surface(u,1.4f));}
        }
        using(new SKAutoCanvasRestore(canvas))
        {
            if(f<1){
                using var pool=new SKPath(line);pool.LineTo(b.Right,b.Bottom+1);pool.LineTo(b.Left,b.Bottom+1);pool.Close();
                canvas.ClipPath(pool,SKClipOperation.Intersect,true);
            }
            Photo(b,p,hot,seed,255);
            inside?.Invoke();
            using(var shade=SKShader.CreateLinearGradient(new SKPoint(0,level-amp),new SKPoint(0,level+amp+Math.Max(vial?4:6,b.Height*.12f)),
                new[]{tint.WithAlpha(139),tint.WithAlpha(0)},null,SKShaderTileMode.Clamp))
            {
                p.Shader=shade;p.BlendMode=SKBlendMode.Plus;canvas.DrawRect(b,p);p.Shader=null;p.BlendMode=SKBlendMode.SrcOver;
            }
            if(bubbles)
            {
                int count=vial?3:Math.Clamp((int)(b.Width*b.Height/415f),10,70);
                for(int i=0;i<count;i++)
                {
                    float q=Cycle(i*.671f+seed*.33f),u=Cycle(i*.731f+i*i*.0469f+seed*.209f);
                    float k=Cycle(q+t*(.149f+.19f*Cycle(i*.52f+.17f)+.045f*velocity));
                    float x=b.Left+b.Width*(.052f+.896f*u+.018f*MathF.Sin(k*9+phase+i)),y=b.Bottom-k*b.Height;
                    if(y<level-amp-2)continue;
                    float rad=vial?.49f:.52f+Math.Min(1.68f,b.Height*.018f)*Cycle(i*.419f+.67f);
                    Bubble(p,x,y,rad,tint,Math.Min(1,Math.Min(k,1-k)*10));
                }
            }
        }
        if(f<.998f)
        {
            Stroke(p,vial?.6f:1,tint.WithAlpha(139));canvas.DrawPath(rear,p);
            Stroke(p,vial?1.7f:3.5f,tint.WithAlpha(80));canvas.DrawPath(line,p);
            Stroke(p,vial?1:1.55f,tint);canvas.DrawPath(line,p);
            Stroke(p,.63f,new SKColor(239,255,255,221));canvas.DrawPath(line,p);
        }
        if(jet&&spout is {} from)
            Jet(from,new SKPoint(impact,Surface(Math.Clamp((impact-b.Left)/b.Width,0,1))),b,tint,velocity,seed,p,down:range<=1.5f);
    }

    /// <summary>Water in a lying tube, filled from the left, with the light of the data running along it.</summary>
    public void Stream(SKRect b,float f,float hot,int seed,bool reverse)
    {
        f=Fraction(f);hot=Fraction(hot);
        if(f<=0||b.Width<=0||b.Height<=0)return;
        using var p=new SKPaint{IsAntialias=true};
        var tint=Tone(hot);
        float h=b.Height,right=b.Left+b.Width*f,bulge=Math.Min(h*.3f,(right-b.Left)*.5f),x0=right-bulge;
        using var front=new SKPath();
        front.MoveTo(x0,b.Top);front.CubicTo(x0+bulge*1.25f,b.Top+h*.1f,x0+bulge*1.4f,b.Top+h*.8f,x0+bulge*.5f,b.Bottom);
        using(new SKAutoCanvasRestore(canvas))
        {
            if(f<.995f)
            {
                using var body=new SKPath(front);body.LineTo(b.Left-2,b.Bottom);body.LineTo(b.Left-2,b.Top);body.Close();
                canvas.ClipPath(body,SKClipOperation.Intersect,true);
            }
            Photo(b,p,hot,seed,255);
            if(bubbles)
            {
                int count=Math.Clamp((int)((right-b.Left)/9),1,24);
                for(int i=0;i<count;i++)
                {
                    float k=Cycle(i*.618f+seed*.21f+t*(.05f+.22f*f)*(.6f+Cycle(i*.37f)));
                    Bubble(p,b.Left+(right-b.Left)*(reverse?1-k:k),b.Top+h*(.16f+.66f*Cycle(i*.731f+.1f)),Math.Min(1.3f,.4f+h*.035f*Cycle(i*.419f)),tint,Math.Min(1,Math.Min(k,1-k)*9));
                }
            }
            if(animated&&right-b.Left>12)
            {
                // a small light runs with the data, brighter the faster it goes
                float k=Cycle((reverse?.17f:.32f)+t*(.2f+.35f*f)),x=reverse?right-k*(right-b.Left):b.Left+k*(right-b.Left),r=Math.Max(2,h*.62f);
                using var glow=SKShader.CreateRadialGradient(SKPoint.Empty,r,new[]{SKColors.White.WithAlpha(200),tint.WithAlpha(120),tint.WithAlpha(0)},new[]{0f,.26f,1f},SKShaderTileMode.Clamp);
                using var local=new SKAutoCanvasRestore(canvas);
                canvas.Translate(x,b.MidY);canvas.Scale(2.6f,.7f);
                p.Shader=glow;p.Style=SKPaintStyle.Fill;p.Color=SKColors.White.WithAlpha(Alpha(255*MathF.Min(1,MathF.Min(k,1-k)*8)));p.BlendMode=SKBlendMode.Plus;
                canvas.DrawCircle(0,0,r,p);p.Shader=null;p.BlendMode=SKBlendMode.SrcOver;
            }
        }
        if(f<.995f)
        {
            Stroke(p,2.4f,tint.WithAlpha(80));canvas.DrawPath(front,p);
            Stroke(p,1.1f,tint);canvas.DrawPath(front,p);
            Stroke(p,.55f,new SKColor(239,255,255,210));canvas.DrawPath(front,p);
        }
    }
}
