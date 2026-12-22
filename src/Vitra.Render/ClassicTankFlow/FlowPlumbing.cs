using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class FlowGlass
{
    // Local gravity, aimed along +x. Keep the moving contact point on the free surface.
    void Jet(SKPoint start,SKPoint hit,SKRect b,SKColor tint,float load,int seed,SKPaint p,bool down=false)
    {
        float reach=hit.X-start.X,drop=hit.Y-start.Y;
        if(drop<=.5f)return;
        float d=Math.Clamp(b.Height*.044f,2.3f,6.2f)*(.67f+.59f*load);
        SKPoint At(float u,float offset)
        {
            // straight down out of a spout: the stream narrows as it speeds up
            if(down)return new(start.X+d*offset*(1-.38f*MathF.Sqrt(u))*(animated?1+.12f*MathF.Sin(31*u-16*t+seed)*u:1)
                +(animated?.08f*d*MathF.Sin(u*9-t*7+seed)*u:0),start.Y+u*drop);
            float rip=animated?.09f*d*MathF.Sin(u*28-t*13+seed)*u:0;
            float v=drop*(.03f*u+.97f*u*u)+rip;
            float slope=drop*(.03f+1.94f*u)/reach;
            float ripple=animated?1+.10f*MathF.Sin(47*u-16*t+seed)*u:1;
            float shift=d*offset*ripple/MathF.Pow(1+slope*slope,.75f);
            return new(start.X+u*reach-slope*shift,start.Y+v+shift);
        }
        using var jet=new SKPath();
        for(int i=0;i<=34;i++){var a=At(i/34f,-.56f);if(i==0)jet.MoveTo(a);else jet.LineTo(a);}
        for(int i=34;i>=0;i--)jet.LineTo(At(i/34f,.56f));
        jet.Close();
        p.Style=SKPaintStyle.Fill;p.Color=tint.WithAlpha(135);canvas.DrawPath(jet,p);
        Stroke(p,Math.Max(.55f,d*.145f),tint);canvas.DrawPath(jet,p);
        using var glint=new SKPath();
        for(int side=-1;side<=1;side+=2)
        {
            glint.Rewind();glint.MoveTo(At(0,.41f*side));
            for(int i=1;i<=30;i++)glint.LineTo(At(i/30f,.41f*side));
            Stroke(p,.65f,SKColors.White.WithAlpha(side<0?(byte)218:(byte)148));canvas.DrawPath(glint,p);
        }
        for(int i=0;i<18;i++)
        {
            float k=Cycle(i*.313f+t*1.36f+seed*.197f);
            var a=At(k,.27f*MathF.Sin(3*i));
            var z=At(Math.Min(1,k+.053f),.26f*MathF.Sin(3*i+.53f));
            Stroke(p,Math.Max(.5f,.15f*d),i%3==0?SKColors.White.WithAlpha(241):tint.WithAlpha(225));
            canvas.DrawLine(a,z,p);
        }
        float radius=Math.Max(5,d*2.74f);
        using(var save=new SKAutoCanvasRestore(canvas))
        {
            canvas.Translate(hit);canvas.Scale(1.55f,.65f);
            using var bloom=SKShader.CreateRadialGradient(SKPoint.Empty,radius,
                new[]{SKColors.White.WithAlpha(233),tint.WithAlpha(162),tint.WithAlpha(0)},new[]{0f,.35f,1f},SKShaderTileMode.Clamp);
            p.Shader=bloom;p.Style=SKPaintStyle.Fill;p.Color=SKColors.White;p.BlendMode=SKBlendMode.Plus;
            canvas.DrawCircle(0,0,radius,p);p.Shader=null;p.BlendMode=SKBlendMode.SrcOver;
        }
        if(!animated)return;
        float splash=Math.Min(drop*.58f,Math.Min(b.Height*.14f,radius*1.32f));
        if(slosh)
        {
            for(int i=0;i<22;i++)
            {
                float k=Cycle(i*.618f+t*(1.16f+.56f*Cycle(i*.423f))+.13f*seed);
                float h=splash*(.25f+.73f*Cycle(i*.215f));
                float dx=(i%2==0?-1:1)*radius*(.4f+1.26f*Cycle(i*.717f));
                SKPoint AtDrop(float u)=>new(hit.X+dx*u,hit.Y-h*(4*u*(1-u)));
                Stroke(p,i%3==0?1.22f:.78f,(i%2==0?tint:SKColors.White).WithAlpha(Alpha(225*(1-k*.73f))));
                canvas.DrawLine(AtDrop(k),AtDrop(Math.Min(1,k+(k<.29f?.128f:.038f))),p);
            }
            for(int i=0;i<3;i++)
            {
                float k=Cycle(t*.87f+i/3f);
                Stroke(p,.7f,tint.WithAlpha(Alpha(164*(1-k))));
                canvas.DrawOval(hit.X,hit.Y,(.43f+k*1.89f)*radius,1.4f+k*1.9f,p);
            }
        }
        if(bubbles)
        {
            for(int i=0;i<21;i++)
            {
                float k=Cycle(i*.28f+t*(.5f+.55f*Cycle(i*.68f)));
                float x=hit.X+radius*k*(.63f+MathF.Sin(i*2.443f+k*2)*1.38f);
                float y=hit.Y+Math.Min((b.Bottom-hit.Y)*.86f,2.5f*radius)*MathF.Sin(k*MathF.PI)*(.29f+Cycle(i*.21f)*.68f);
                Bubble(p,x,y,.5f+Cycle(i*.17f)*.85f,tint,1-k*.69f);
            }
        }
    }

    static readonly SKColor[] Steel={new(22,24,27),new(247,250,255),new(115,121,131),new(226,229,234),new(42,45,52),new(8,8,10),new(141,146,147),new(42,46,48)};
    static readonly float[] Stops={0,.13f,.23f,.32f,.49f,.68f,.88f,1};
    static readonly SKColor[] Graphite={new(9,11,13),new(173,180,189),new(51,54,59),new(101,104,109),new(22,24,27),new(5,6,8),new(82,87,89),new(18,19,22)};

    void Plumbing(SKRect dst,SKRect b,SKPoint feed,SKPoint drain,SKColor color,bool known,int seed)
    {
        float diameter=Math.Min(Math.Min(14,b.Width*.088f),Math.Max(b.Height*.086f,b.Width*.034f));
        diameter=Math.Clamp(diameter,Math.Min(4,b.Width*.07f),Math.Max(4,b.Height*.195f));
        float startX=b.Left-diameter*.55f,top=dst.Top+diameter*.81f;
        float bottom=dst.Bottom-diameter*.89f,endX=Math.Min(dst.Right-diameter*.6f,b.Right+diameter*.65f);
        float r=Math.Min(diameter*.85f,(feed.Y-top)*.48f);
        float stem=feed.X-Math.Min(diameter*2.64f,(feed.X-startX)*.58f);
        using var inlet=new SKPath();
        inlet.MoveTo(startX-diameter*.45f,top);inlet.QuadTo(startX+diameter*.47f,top,startX+diameter*.47f,top+diameter*.9f);
        float pitch=startX+diameter*.47f;
        inlet.LineTo(pitch,feed.Y-r);
        inlet.CubicTo(pitch,feed.Y-.4f*r,pitch+.4f*r,feed.Y,pitch+r,feed.Y);
        inlet.LineTo(stem+diameter*.25f,feed.Y);
        using var outlet=new SKPath();
        float outX=drain.X+diameter*.47f;
        float ro=Math.Min((bottom-drain.Y)*.61f,diameter*.88f);
        outlet.MoveTo(outX,drain.Y);outlet.LineTo(outX,bottom-ro);
        outlet.CubicTo(outX,bottom-.42f*ro,outX+.42f*ro,bottom,outX+ro,bottom);
        outlet.LineTo(endX,bottom);
        using var p=new SKPaint{IsAntialias=true,StrokeCap=SKStrokeCap.Butt};
        void Pipe(SKPath path,bool wet)
        {
            void Shell(float k,SKColor col){Stroke(p,k*diameter,col);canvas.DrawPath(path,p);}
            Shell(1.27f,new SKColor(0,0,0,215));
            Shell(1.08f,new SKColor(188,200,211));
            Shell(.98f,new SKColor(19,29,35));
            Shell(.82f,wet?color.WithAlpha(225):new SKColor(98,104,109));
            Shell(.66f,new SKColor(3,10,15,182));
            Shell(.39f,wet?color.WithAlpha(168):new SKColor(14,17,19));
            using(var reflection=new SKAutoCanvasRestore(canvas))
            {
                canvas.Translate(-.34f*diameter,.33f*diameter);
                Shell(.086f,new SKColor(244,254,255,151));
            }
            using(var move=new SKAutoCanvasRestore(canvas))
            {
                canvas.Translate(.17f*diameter,-.26f*diameter);
                Shell(.105f,new SKColor(239,252,255,189));
            }
            if(wet&&animated)
            {
                using var measure=new SKPathMeasure(path,false);
                for(int i=0;i<5;i++)
                {
                    float f=Cycle(t*.62f+i*.2f+seed*.15f);
                    var pt=measure.GetPosition(f*measure.Length);
                    p.Style=SKPaintStyle.Fill;p.Color=SKColors.White.WithAlpha(Alpha(228*MathF.Sin(f*MathF.PI)));
                    canvas.DrawCircle(pt,Math.Max(.45f,diameter*.088f),p);
                }
            }
        }
        Pipe(inlet,known);
        var steel=chrome?Steel:Graphite;
        void Band(float x,float y,float width,float d,bool knurl)
        {
            using var gradient=SKShader.CreateLinearGradient(new SKPoint(x,y-d*.5f),new SKPoint(x,y+d*.5f),steel,Stops,SKShaderTileMode.Clamp);
            var rect=SKRect.Create(x,y-d*.5f,width,d);
            p.Shader=gradient;p.Color=SKColors.White;p.Style=SKPaintStyle.Fill;
            canvas.DrawRoundRect(rect,.66f,.66f,p);p.Shader=null;
            Stroke(p,.62f,new SKColor(5,6,10,222));canvas.DrawRoundRect(rect,.66f,.66f,p);
            if(knurl)for(float off=1;off<width-.5f;off+=1.45f)
            {
                Stroke(p,.49f,new SKColor(0,0,0,124));
                canvas.DrawLine(x+off,y-.37f*d,x+off-.37f,y+.28f*d,p);
            }
            Stroke(p,.54f,new SKColor(240,249,255,166));
            canvas.DrawLine(x+.45f,y-d*.43f,x+.45f,y+d*.39f,p);
        }
        float length=feed.X-stem;
        Band(stem,feed.Y,length,.94f*diameter,false);
        Band(stem,feed.Y,length*.34f,1.33f*diameter,true);
        Band(stem+length*.53f,feed.Y,length*.29f,1.38f*diameter,true);
        Band(stem+length*.84f,feed.Y,length*.16f,.9f*diameter,false);
        using(var ring=SKShader.CreateRadialGradient(new SKPoint(drain.X-diameter*.25f,drain.Y-diameter*.33f),diameter*1.39f,
                   steel,Stops,SKShaderTileMode.Clamp))
        {
            p.Style=SKPaintStyle.Fill;p.Color=SKColors.Black;canvas.DrawCircle(drain,diameter*1.07f,p);
            p.Shader=ring;p.Color=SKColors.White;canvas.DrawCircle(drain,diameter,p);p.Shader=null;
            p.Color=new SKColor(5,14,22);canvas.DrawCircle(drain,diameter*.62f,p);
        }
        Band(drain.X-.08f*diameter,drain.Y,diameter*.94f,diameter*1.14f,true);
        Pipe(outlet,known);
        Band(endX-diameter*.18f,bottom,diameter*.29f,diameter*1.19f,false);
    }
}
