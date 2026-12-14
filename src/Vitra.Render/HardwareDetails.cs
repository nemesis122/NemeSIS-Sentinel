using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Move or illuminate specific parts of the reference render while its chassis stays in place.</summary>
internal sealed class HardwareDetails
{
    private static readonly SKColor Blue = new(71,202,246), Amber = new(255,167,75), Green = new(99,239,159);
    private readonly SKCanvas canvas;
    private readonly SKImage image;
    private readonly SKRect box;
    private readonly SKPaint imagePaint;

    private HardwareDetails(SKCanvas canvas, SKImage image, SKRect box, SKPaint imagePaint)
    { this.canvas=canvas;this.image=image;this.box=box;this.imagePaint=imagePaint; }

    public static void Draw(SKCanvas canvas, SKImage image, SKRect box, string id, float time, float left, float right,
        float leftHeat, float rightHeat, VitraSettings settings, SKPaint imagePaint)
    {
        var art=new HardwareDetails(canvas,image,box,imagePaint);
        float load=Math.Max(left,right);
        float heat=Math.Max(leftHeat,rightHeat);
        float phase=Phase.Of(id,time,.48f+load*1.04f);
        float cycle=phase-MathF.Floor(phase);
        canvas.Save();
        canvas.ClipRect(box,antialias:true);
        switch (id)
        {
            case "server-psu": art.PowerSupply(cycle,load); break;
            case "hot-swap-ssd": art.Ssd(cycle,left,right); break;
            case "hard-drive": art.HardDrive(time,cycle,load); break;
            case "radial-blower": art.Blower(cycle,load); break;
            case "vapor-chamber": art.Chamber(cycle,load,heat); break;
            case "fiber-patch": art.Patch(time,left,right); break;
            case "gpu-vrm": art.Voltage(cycle,load,heat); break;
            case "ram-bank": art.Memory(cycle,left); break;
            case "server-coolant": art.Coolant(cycle,load,leftHeat,rightHeat); break;
            case "wafer-prober": art.Wafer(cycle,left,settings.SmartEffects && settings.FxGlow); break;
            case "liquid-metal-ring": art.LiquidRing(cycle); break;
            case "fiber-splice": art.Splice(time,left,right); break;
            case "dual-tower-cooler": art.Tower(cycle,leftHeat); break;
            case "sfp-transceiver": art.Transceiver(time,left,right); break;
            case "server-busbar": art.Busbar(cycle,left,right); break;
            default: GlassInstrumentDetails.Draw(canvas,image,box,imagePaint,id,time,left,right,leftHeat,rightHeat,settings); break;
        }
        canvas.Restore();
    }

    private SKPoint P(float x,float y) => new(box.Left+x*box.Width,box.Top+y*box.Height);
    private SKRect R(float l,float t,float r,float b) { var a=P(l,t);var z=P(r,b);return new(a.X,a.Y,z.X,z.Y); }
    private static float Beat(float x) => .5f-.5f*MathF.Cos(2*MathF.PI*x);

    private void Led(float x,float y,float rx,float ry,SKColor color,float amount)
    {
        if (amount < .02f) return;
        using var paint=new SKPaint { IsAntialias=true,Color=color.WithAlpha((byte)(225*Math.Clamp(amount,0,1))) };
        canvas.DrawOval(R(x-rx,y-ry,x+rx,y+ry),paint);
    }

    private void Stroke(SKPath path,SKColor color,float width,float alpha)
    {
        using var paint=new SKPaint { IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeCap=SKStrokeCap.Round,
            Color=color.WithAlpha((byte)(235*Math.Clamp(alpha,0,1))),StrokeWidth=Math.Max(.65f,width*box.Width) };
        canvas.DrawPath(path,paint);
    }

    private void PowerSupply(float cycle,float load)
    {
        // This narrow aperture is a Blender rotor layer. The bezel, socket, grille and case are from the preview.
        int phase=(int)(cycle*24)%24;
        var frame=HardwareHero.Frame("server-psu",load>.48f ? 1 : 0,phase);
        var fan=R(.664f,.665f,.837f,.930f);
        using var circle=new SKPath();circle.AddOval(fan);
        canvas.Save();canvas.ClipPath(circle,antialias:true);
        using var rotorPaint=new SKPaint { IsAntialias=true,FilterQuality=SKFilterQuality.High,Color=SKColors.White.WithAlpha(181) };
        canvas.DrawImage(frame,new SKRect(383,202,433,256),fan,rotorPaint);
        canvas.Restore();
    }

    private void Ssd(float cycle,float read,float write)
    {
        Led(.853f,.369f,.023f,.027f,Green,.14f+.72f*read*Beat(cycle*2));
        Led(.894f,.803f,.025f,.031f,Amber,.14f+.74f*write*Beat(cycle*2+.36f));
        Led(.853f,.369f,.010f,.011f,SKColors.White,.11f+.72f*read*Beat(cycle*2));
        Led(.894f,.803f,.011f,.013f,SKColors.White,.11f+.72f*write*Beat(cycle*2+.36f));
    }

    private void HardDrive(float time,float cycle,float activity)
    {
        // The platter rotates at a fixed rate. The pickup arm seeks more widely as activity rises.
        var platter=R(.305f,.047f,.932f,.745f);
        using (var rotation=new SKPath())
        {
            rotation.AddArc(platter,140+time*185,27);
            Stroke(rotation,SKColors.White,.0045f,.42f);
        }
        if (activity < .025f) return;
        SKPoint pivot=P(.247f,.466f);
        using var arm=new SKPath();
        arm.MoveTo(P(.243f,.384f));arm.LineTo(P(.293f,.409f));arm.LineTo(P(.375f,.450f));
        arm.LineTo(P(.574f,.494f));arm.LineTo(P(.632f,.524f));arm.LineTo(P(.567f,.551f));
        arm.LineTo(P(.337f,.568f));arm.LineTo(P(.245f,.550f));arm.LineTo(P(.194f,.517f));arm.LineTo(P(.191f,.431f));arm.Close();

        if (activity > .07f)
        {
            // Reflect a clean part of the same platter into the narrow strip normally covered by the head.
            canvas.Save();canvas.ClipPath(arm,antialias:true);
            canvas.ClipRect(R(.323f,.43f,.640f,.571f),antialias:true);
            float mirror=P(.5f,.394f).Y;
            canvas.Translate(0,2*mirror);canvas.Scale(1,-1);
            canvas.DrawImage(image,box,imagePaint);
            canvas.Restore();
        }
        float angle=(3+11*activity)*MathF.Sin(2*MathF.PI*(cycle+.11f));
        canvas.Save();canvas.RotateDegrees(angle,pivot.X,pivot.Y);canvas.ClipPath(arm,antialias:true);
        canvas.DrawImage(image,box,imagePaint);canvas.Restore();
    }

    private void Blower(float cycle,float load)
    {
        var inner=R(.175f,.193f,.715f,.787f);
        using var blades=new SKPath();blades.AddOval(inner);
        canvas.Save();canvas.ClipPath(blades,antialias:true);
        canvas.RotateDegrees(cycle*360,inner.MidX,inner.MidY);
        canvas.DrawImage(image,box,imagePaint);
        canvas.Restore();
        for (int index=0;index<3;index++)
        {
            float travel=(cycle+index/3f)%1;
            using var air=new SKPath();
            air.MoveTo(P(.867f+travel*.034f,.240f-travel*.071f));
            air.QuadTo(P(.912f+travel*.022f,.234f-travel*.071f),P(.956f,.205f-travel*.071f));
            Stroke(air,Blue,.004f,(.14f+load*.47f)*MathF.Sin(MathF.PI*travel));
        }
    }

    private void Chamber(float cycle,float activity,float heat)
    {
        SKColor colour=Palette.Mix(Blue,Amber,heat);
        for(int i=0;i<9;i++)
        {
            float move=(cycle+i/9f)%1;
            float side=(i%2==0 ? -1 : 1),x=.51f+side*move*.33f;
            float y=.558f-(i%3)*.020f;
            using var line=new SKPath();line.MoveTo(P(x,y));line.LineTo(P(x+side*.055f,y-.006f));
            Stroke(line,colour,.007f,(.24f+.65f*Math.Max(heat,activity))*MathF.Sin(MathF.PI*move));
        }
    }

    private void Patch(float time,float download,float upload)
    {
        Flow(0,download,Blue);
        Flow(1,upload,Amber);
        void Flow(int lane,float load,SKColor colour)
        {
            float phase=Phase.Of("patch:"+lane,time,.44f+.41f*load);
            int count=2+(int)MathF.Round(3*load);
            for (int j=0;j<count;j++)
            {
                float p=(phase+(float)j/count)%1;
                if(lane==1)p=1-p;
                SKPoint From(float scale)
                {
                    float bend=MathF.Sin(MathF.PI*scale*.75f);
                    return P(.361f+lane*.065f+.171f*scale*scale,.551f+.297f*bend);
                }
                using var line=new SKPath();line.MoveTo(From(Math.Clamp(p-.064f,0,1)));line.LineTo(From(p));
                float glow=(.36f+.60f*load)*MathF.Sin(MathF.PI*p);
                Stroke(line,colour,.011f,glow*.48f);
                Stroke(line,Palette.Mix(colour,SKColors.White,.53),.006f,glow);
            }
        }
    }

    private void Voltage(float cycle,float load,float heat)
    {
        for(int i=0;i<6;i++)
        {
            float x=.144f+i*.148f, amount=Math.Max(0,Math.Min(1,load*6-i));
            using var edge=new SKPath();edge.MoveTo(P(x-.036f,.540f));edge.LineTo(P(x+.039f,.540f));
            Stroke(edge,Palette.Mix(Blue,Amber,heat),.006f,amount*(.27f+.65f*Beat(cycle*2+i*.126f)));
        }
        Led(.961f,.300f,.012f,.018f,Amber,.2f+.7f*load*Beat(cycle*3));
    }

    private void Memory(float cycle,float fill)
    {
        using var dark=new SKPaint { Color=new SKColor(13,18,22,230),IsAntialias=true };
        canvas.DrawRoundRect(R(.701f,.846f,.946f,.926f),2,2,dark);
        for(int i=0;i<9;i++)
        {
            float x=.718f+.0248f*i;
            float amount=Math.Clamp(9*fill-i,0,1);
            float active=amount*(.62f+.38f*Beat(cycle+i*.12f));
            using var cell=new SKPaint { IsAntialias=true,Color=Palette.Mix(new SKColor(43,54,58),i>6?Amber:Blue,active) };
            canvas.DrawRoundRect(R(x,.861f,x+.013f,.912f),.9f,.9f,cell);
            if(active>.72f)Led(x+.0065f,.874f,.0048f,.007f,SKColors.White,(active-.72f)*2.5f);
        }
    }

    private void Coolant(float cycle,float rate,float leftHeat,float rightHeat)
    {
        for(int row=0;row<2;row++)
        {
            float heat=row==0?leftHeat:rightHeat;
            var colour=Palette.Mix(Blue,new SKColor(246,99,60),heat);
            if (heat>.05f)
            {
                using var hose=new SKPath();
                if (row==0)
                {
                    hose.MoveTo(P(0,.486f));hose.CubicTo(P(.076f,.253f),P(.148f,.235f),P(.222f,.232f));
                    hose.LineTo(P(.222f,.363f));hose.CubicTo(P(.126f,.376f),P(.062f,.433f),P(0,.680f));
                }
                else
                {
                    hose.MoveTo(P(.118f,.574f));hose.CubicTo(P(.161f,.545f),P(.199f,.549f),P(.222f,.548f));
                    hose.LineTo(P(.222f,.678f));hose.CubicTo(P(.187f,.679f),P(.154f,.681f),P(.128f,.707f));
                }
                hose.Close();
                using var tint=new SKPaint { IsAntialias=true,BlendMode=SKBlendMode.Color,Color=colour.WithAlpha((byte)(212*heat)) };
                canvas.DrawPath(hose,tint);
            }
            for(int i=0;i<4;i++)
            {
                float t=(cycle+i*.25f)%1;
                if(row>0)t=1-t;
                float x=.216f*t,y=(row==0?.303f:.614f)+(row==0?.291f:.242f)*(1-t)*(1-t);
                using var glow=new SKPath();glow.MoveTo(P(x-.013f,y+.012f));glow.LineTo(P(x+.010f,y));
                Stroke(glow,colour,.004f,(.16f+rate*.47f)*MathF.Sin(MathF.PI*t));
            }
        }
    }

    private void Wafer(float cycle,float load,bool luminous)
    {
        float scan = (cycle-.5f)*(.16f+.18f*load);
        for(int i=0;i<3;i++)
        {
            float x=.501f+i*.014f;
            using var needle=new SKPath();
            needle.MoveTo(P(x,.454f));needle.LineTo(P(x-.002f,.581f+.027f*Beat(cycle*3+i*.25f)));
            Stroke(needle,Amber,.002f,.25f+.58f*load*Beat(cycle*3+i*.25f));
            if(luminous)
            {
                float xScan=.504f+scan+(i-1)*.025f;
                using var die=new SKPaint { IsAntialias=true,BlendMode=SKBlendMode.Screen,
                    Color=Amber.WithAlpha((byte)(40+(90+70*load)*Beat(cycle*3+i*.18f))) };
                canvas.DrawRect(R(xScan-.010f,.568f+i*.028f,xScan+.01f,.591f+i*.028f),die);
            }
        }
    }

    private void LiquidRing(float cycle)
    {
        var outer=R(.118f,.104f,.879f,.846f);
        using var sector=new SKPath();
        sector.MoveTo(P(.115f,.489f));
        sector.CubicTo(P(.155f,.505f),P(.176f,.480f),P(.216f,.507f));
        sector.CubicTo(P(.292f,.583f),P(.373f,.694f),P(.526f,.706f));
        sector.CubicTo(P(.667f,.725f),P(.755f,.654f),P(.835f,.590f));
        sector.CubicTo(P(.813f,.733f),P(.661f,.824f),P(.506f,.825f));
        sector.CubicTo(P(.295f,.832f),P(.135f,.710f),P(.115f,.489f));
        sector.Close();
        canvas.Save();canvas.ClipPath(sector,antialias:true);
        // Replace the bottom reflection with the matching clean upper part of the glass.
        canvas.RotateDegrees(180,outer.MidX,outer.MidY);
        canvas.DrawImage(image,box,imagePaint);
        canvas.Restore();

        canvas.Save();
        // Rotate in the plane of the ring so the original silver crest keeps its photographed highlights.
        canvas.Translate(outer.MidX,outer.MidY);
        canvas.Scale(outer.Width,outer.Height);
        canvas.RotateDegrees(cycle*360);
        canvas.Scale(1/outer.Width,1/outer.Height);
        canvas.Translate(-outer.MidX,-outer.MidY);
        canvas.ClipPath(sector,antialias:true);
        canvas.DrawImage(image,box,imagePaint);
        canvas.Restore();
    }

    private void Splice(float time,float loadIn,float loadOut)
    {
        using var incoming=new SKPath();
        incoming.MoveTo(P(.19f,.822f)); incoming.CubicTo(P(.20f,.64f),P(.056f,.66f),P(.09f,.405f));
        incoming.CubicTo(P(.072f,.165f),P(.23f,.143f),P(.495f,.145f));
        incoming.CubicTo(P(.736f,.140f),P(.926f,.185f),P(.899f,.475f));
        incoming.CubicTo(P(.888f,.635f),P(.729f,.523f),P(.594f,.490f));
        using var outgoing=new SKPath();
        outgoing.MoveTo(P(.407f,.588f)); outgoing.CubicTo(P(.285f,.593f),P(.118f,.626f),P(.143f,.722f));
        outgoing.CubicTo(P(.172f,.791f),P(.259f,.755f),P(.301f,.833f));
        Packets(incoming,time,"splice-in",loadIn,Blue);
        Packets(outgoing,time,"splice-out",loadOut,Amber);
    }

    private void Transceiver(float time,float loadIn,float loadOut)
    {
        using var incoming=new SKPath();incoming.MoveTo(P(.09f,.365f));incoming.CubicTo(P(.24f,.365f),P(.38f,.377f),P(.52f,.409f));
        incoming.QuadTo(P(.674f,.465f),P(.895f,.380f));
        using var outgoing=new SKPath();outgoing.MoveTo(P(.887f,.658f));outgoing.QuadTo(P(.665f,.685f),P(.554f,.615f));
        outgoing.CubicTo(P(.372f,.584f),P(.202f,.637f),P(.099f,.675f));
        Packets(incoming,time,"sfp-in",loadIn,Blue);
        Packets(outgoing,time,"sfp-out",loadOut,Amber);
    }

    private void Packets(SKPath track,float time,string key,float load,SKColor colour)
    {
        using var measured=new SKPathMeasure(track,false);
        int count=2+(int)MathF.Round(4*load);
        float phase=Phase.Of(key,time,.42f+load*.97f);
        for(int i=0;i<count;i++)
        {
            float travel=(phase+i/(float)count)%1;
            using var pulse=new SKPath();
            if(!measured.GetSegment(Math.Max(0,travel-.049f)*measured.Length,travel*measured.Length,pulse,true))continue;
            Stroke(pulse,colour,.013f,.33f+.46f*load);
            Stroke(pulse,Palette.Mix(colour,SKColors.White,.65),.006f,.46f+.52f*load);
        }
    }

    private void Tower(float cycle,float heat)
    {
        using var vent=new SKPath();
        vent.MoveTo(P(.404f,.365f));vent.QuadTo(P(.468f,.211f),P(.555f,.222f));
        vent.QuadTo(P(.593f,.407f),P(.565f,.728f));vent.QuadTo(P(.481f,.773f),P(.421f,.625f));
        vent.QuadTo(P(.379f,.486f),P(.404f,.365f));vent.Close();
        canvas.Save();canvas.ClipPath(vent,antialias:true);
        var frame=HardwareHero.Frame("server-psu",0,(int)(cycle*24)%24);
        using var blades=new SKPaint { IsAntialias=true,FilterQuality=SKFilterQuality.High,Color=SKColors.White.WithAlpha(145) };
        canvas.DrawImage(frame,new SKRect(380,205,402,253),R(.38f,.216f,.590f,.765f),blades);
        canvas.Restore();
        using var pipe=new SKPath();
        float y=.888f-.083f*cycle;
        pipe.MoveTo(P(.350f,y));pipe.QuadTo(P(.236f,y-.024f),P(.196f,y-.072f));
        Stroke(pipe,Palette.Mix(Blue,Amber,heat),.010f,.26f+.55f*heat);
    }

    private void Busbar(float cycle,float cpu,float gpu)
    {
        for(int i=0;i<3;i++)
        {
            float load=i==0?cpu:i==2?gpu:Math.Max(cpu,gpu);
            float x=.243f+.264f*i,y=.59f+.218f*((cycle+i*.21f)%1);
            var band=R(x-.058f,y-.025f,x+.058f,y+.026f);
            var light=new SKColor(255,220,156,(byte)(50+135*load));
            using var glow=SKShader.CreateLinearGradient(new SKPoint(0,band.Top),new SKPoint(0,band.Bottom),
                [light.WithAlpha(0),light,light.WithAlpha(0)],[0,.5f,1],SKShaderTileMode.Clamp);
            using var paint=new SKPaint { IsAntialias=true,Shader=glow,BlendMode=SKBlendMode.Screen };
            canvas.DrawRoundRect(band,2,2,paint);
        }
    }
}
