using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Layered motion for the selected glass instruments and pendulums. Coordinates refer to the approved stills.</summary>
internal sealed class GlassInstrumentDetails(SKCanvas canvas, SKImage picture, SKRect bounds, SKPaint sample, VitraSettings settings)
{
    private static readonly SKColor Cold = new(45,175,228), Warm = new(245,105,57), Gold = new(250,178,78);
    private static readonly SKColor Steel = new(194,201,208), Dark = new(14,14,14);

    public static void Draw(SKCanvas canvas, SKImage picture, SKRect bounds, SKPaint sample, string id,
        float time, float left, float right, float leftHeat, float rightHeat, VitraSettings settings)
    {
        var detail = new GlassInstrumentDetails(canvas,picture,bounds,sample,settings);
        float load = Math.Max(left,right);
        float phase = Phase.Of(id+":instrument",time,.42f+.82f*load);
        switch (id)
        {
            case "glass-twin": detail.Twin(phase,left,right,leftHeat,rightHeat); break;
            case "glass-coil": detail.Coil(phase,load,leftHeat); break;
            case "glass-u-ball": detail.UBall(phase,load,leftHeat); break;
            case "glass-manifold": detail.Manifold(phase,left,right,leftHeat,rightHeat); break;
            case "glass-siphon": detail.Siphon(phase,left,right,leftHeat,rightHeat); break;
            case "glass-piston": detail.Piston(phase,load,leftHeat); break;
            case "glass-coax": detail.Coax(phase,left,right,leftHeat,rightHeat); break;
            case "glass-optical-ring": detail.OpticalRing(time,left,right); break;
            case "glass-drop-ball": detail.DropBall(phase,load,leftHeat); break;
            case "glass-float": detail.FloatMeter(phase,left,leftHeat); break;
            case "bell-pendulum": detail.Bell(time,load); break;
            case "double-pendulum": detail.Double(time,left,right); break;
            case "magnetic-pendulum": detail.Magnetic(time,load); break;
            case "newton-cradle": detail.Cradle(time,load); break;
            case "pendulum-escape": detail.Escape(time,load); break;
        }
    }

    private SKPoint P(float x,float y) => new(bounds.Left+x*bounds.Width,bounds.Top+y*bounds.Height);
    private SKRect R(float x0,float y0,float x1,float y1)
    {
        var a=P(x0,y0);var b=P(x1,y1);
        return new(a.X,a.Y,b.X,b.Y);
    }
    private SKRect Src(float x0,float y0,float x1,float y1) => new(x0*picture.Width,y0*picture.Height,x1*picture.Width,y1*picture.Height);
    private static float Cycle(float t) => t-MathF.Floor(t);
    private static float Wave(float t) => MathF.Sin(t*MathF.Tau);
    private static SKColor Fluid(float heat) => Palette.Mix(Cold,Warm,heat);

    private void Stroke(SKPath path, SKColor colour, float width, float opacity, SKBlendMode blend=SKBlendMode.SrcOver)
    {
        using var paint=new SKPaint { IsAntialias=true,Style=SKPaintStyle.Stroke,StrokeCap=SKStrokeCap.Round,BlendMode=blend,
            StrokeWidth=Math.Max(.6f,bounds.Width*width),Color=colour.WithAlpha((byte)(255*Math.Clamp(opacity,0,1))) };
        canvas.DrawPath(path,paint);
    }

    private void Fill(SKRect region,SKColor colour)
    {
        using var paint=new SKPaint { IsAntialias=true,Color=colour };
        canvas.DrawRect(region,paint);
    }

    private void Tint(SKRect region,float heat)
    {
        if(heat<.015f) return;
        using var paint=new SKPaint { IsAntialias=true,BlendMode=SKBlendMode.Color,Color=Fluid(heat).WithAlpha((byte)(209*heat)) };
        canvas.DrawRect(region,paint);
    }

    private void Packets(SKPath route,float phase,float load,SKColor colour,int count=3,float width=.008f)
    {
        using var measure=new SKPathMeasure(route,false);
        for(int i=0;i<count;i++)
        {
            float travel=Cycle(phase+(float)i/count);
            using var segment=new SKPath();
            if(!measure.GetSegment(Math.Max(0,travel-.075f)*measure.Length,travel*measure.Length,segment,true)) continue;
            float opacity=(.29f+.52f*load)*MathF.Sin(MathF.PI*travel);
            Stroke(segment,colour,width*1.8f,opacity*.41f);
            Stroke(segment,Palette.Mix(colour,SKColors.White,.55),width,opacity);
        }
    }

    private void LiquidTrack(SKPath route,float phase,float load,float heat,float tubeWidth)
    {
        if(heat>.03f)Stroke(route,Fluid(heat),tubeWidth,heat*.76f,SKBlendMode.Color);
        Packets(route,phase,load,Fluid(heat));
        FlowComet(route, phase + .18f, load, Fluid(heat), tubeWidth * .24f);
    }

    private void FlowComet(SKPath route, float phase, float load, SKColor colour, float width)
    {
        if (!settings.FxOrbits) return;
        using var measure = new SKPathMeasure(route, false);
        float travel = Cycle(phase);
        CometOnPath(measure, travel, .07f + .07f * load, width, colour,
            (.56f + .39f * load) * MathF.Sin(MathF.PI * travel));
    }

    private void CometOnPath(SKPathMeasure path, float position, float tail, float width, SKColor colour,
        float strength, bool drawHead = true)
    {
        if (strength < .015f || !path.GetPositionAndTangent(position * path.Length, out var head, out _)) return;
        using var segment = new SKPath();
        for (int i = 0; i < 3; i++)
        {
            float from = position - tail + tail * i / 3;
            float to = from + tail / 3;
            float start = Math.Clamp(Math.Min(from,to),0,1) * path.Length;
            float end = Math.Clamp(Math.Max(from,to),0,1) * path.Length;
            segment.Reset();
            if (path.GetSegment(start,end,segment,true))
                Stroke(segment,Palette.Mix(colour,SKColors.White,i * .21f),width,strength * (.24f + .24f * i));
        }
        if (drawHead) Glint(head,colour,Math.Max(.9f,bounds.Width * width * .78f),strength);
    }

    private void Glint(SKPoint point, SKColor colour, float radius, float strength)
    {
        strength = Math.Clamp(strength,0,1);
        if (strength < .015f) return;
        if (settings.FxGlow)
        {
            using var light = SKShader.CreateRadialGradient(point,radius * 4,
                [colour.WithAlpha((byte)(138 * strength)),SKColors.Transparent],[0f,1f],SKShaderTileMode.Clamp);
            using var halo = new SKPaint { IsAntialias = true, Shader = light, BlendMode = SKBlendMode.Screen };
            canvas.DrawCircle(point,radius * 4,halo);
        }
        using var core = new SKPaint
        {
            IsAntialias = true,
            Color = Palette.Mix(colour,SKColors.White,.68).WithAlpha((byte)(238 * strength))
        };
        canvas.DrawCircle(point,radius,core);
    }

    private void Bubbles(SKPath route, float phase, float load, SKColor colour)
    {
        if (!settings.SmartEffects || !settings.SmartBubbles) return;
        using var measure = new SKPathMeasure(route,false);
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f };
        for (int i = 0; i < 4; i++)
        {
            float travel = Cycle(phase * (.66f + .06f * i) + .27f * i);
            if (!measure.GetPositionAndTangent(travel * measure.Length,out var centre,out var tangent)) continue;
            float wobble = (i - 1.5f) * 1.35f + .75f * Wave(travel + i);
            var point = centre + new SKPoint(tangent.Y * wobble,-tangent.X * wobble);
            edge.Color = Palette.Mix(colour,SKColors.White,.58).WithAlpha((byte)(
                (94 + load * 115) * MathF.Sin(MathF.PI * travel)));
            float radius = 1.1f + .8f * travel + .27f * i;
            canvas.DrawCircle(point,radius,edge);
        }
    }

    private void MotionComet(Func<float, SKPoint> position, float time, float load, SKColor colour)
    {
        if (!settings.FxOrbits) return;
        var head = position(time);
        float duration = .10f + .08f * load;
        var start = position(time - duration);
        var movement = head - start;
        float speed = Math.Clamp(movement.Length / 24,0,1);
        using var trace = new SKPath();
        for (int i = 0; i < 7; i++)
        {
            var point = position(time - duration * (1 - i / 6f));
            if (i == 0) trace.MoveTo(point);
            else trace.LineTo(point);
        }
        using var route = new SKPathMeasure(trace,false);
        CometOnPath(route,1,1,.011f,colour,speed * (.57f + .35f * load));
    }

    private void FillLevel(float x0,float x1,float clearTop,float still,float bottom,float level,float heat)
    {
        level=Math.Clamp(level,clearTop+.03f,bottom-.045f);
        canvas.Save();
        canvas.ClipRoundRect(new SKRoundRect(R(x0,clearTop,x1,bottom),2,2),antialias:true);
        // The clear and liquid textures keep the photographed vertical glass reflections as their heights change.
        canvas.DrawImage(picture,Src(x0,clearTop,x1,still-.006f),R(x0,clearTop,x1,level),sample);
        canvas.DrawImage(picture,Src(x0,still,x1,bottom),R(x0,level,x1,bottom),sample);
        Tint(R(x0,level,x1,bottom),heat);
        canvas.Restore();
    }

    private void Twin(float phase,float left,float right,float leftHeat,float rightHeat)
    {
        FillLevel(.106f,.387f,.376f,.508f,.846f,.508f+(.34f-left)*.235f+.006f*Wave(phase),leftHeat);
        FillLevel(.629f,.898f,.416f,.663f,.846f,.663f+(.27f-right)*.240f-.006f*Wave(phase),rightHeat);
        if (!settings.FxOrbits) return;
        using var tube = new SKPath();
        tube.MoveTo(P(.247f,.121f));
        tube.CubicTo(P(.247f,-.024f),P(.450f,.008f),P(.457f,.157f));
        tube.LineTo(P(.457f,.267f));
        FlowComet(tube,phase,left,Fluid(leftHeat),.012f);
        tube.Reset();
        tube.MoveTo(P(.563f,.273f));
        tube.LineTo(P(.563f,.157f));
        tube.CubicTo(P(.568f,.008f),P(.770f,-.024f),P(.770f,.121f));
        FlowComet(tube,phase + .45f,right,Palette.Mix(Gold,Warm,rightHeat),.012f);
    }

    private void Coil(float phase,float load,float heat)
    {
        using var path=new SKPath();
        path.MoveTo(P(.032f,.343f));path.LineTo(P(.690f,.343f));
        path.CubicTo(P(.826f,.342f),P(.826f,.205f),P(.739f,.211f));
        path.CubicTo(P(.874f,.165f),P(.868f,.453f),P(.747f,.455f));
        path.LineTo(P(.278f,.455f));path.CubicTo(P(.218f,.467f),P(.212f,.605f),P(.281f,.623f));
        path.LineTo(P(.969f,.623f));
        LiquidTrack(path,phase,load,heat,.036f);
        Bubbles(path,phase,load,Fluid(heat));
    }

    private void UBall(float phase,float load,float heat)
    {
        using var path=new SKPath();
        path.MoveTo(P(.235f,.580f));
        path.CubicTo(P(.248f,.772f),P(.336f,.845f),P(.505f,.840f));
        path.CubicTo(P(.660f,.836f),P(.761f,.751f),P(.767f,.580f));
        var sphere=R(.226f,.691f,.338f,.792f);
        canvas.Save();
        using(var oval=new SKPath())
        {
            oval.AddOval(R(.205f,.675f,.355f,.808f));canvas.ClipPath(oval,antialias:true);
            canvas.Translate(P(.505f,0).X*2,0);canvas.Scale(-1,1);
            canvas.DrawImage(picture,bounds,sample);
        }
        canvas.Restore();
        Stroke(path,Fluid(heat),.112f,heat*.68f,SKBlendMode.Color);
        using var measure=new SKPathMeasure(path,false);
        float cycle = phase * .64f - .14f;
        float travel = .5f + (.255f + .205f * load) * Wave(cycle);
        if (settings.FxOrbits)
        {
            float speed = Wave(cycle + .25f);
            CometOnPath(measure,travel,speed * (.13f + .08f * load),.014f,
                Fluid(heat),Math.Abs(speed) * (.64f + .31f * load),drawHead:false);
        }
        if(measure.GetPositionAndTangent(travel*measure.Length,out var centre,out _))
            Sphere(Src(.226f,.691f,.338f,.792f),centre,sphere.Width,sphere.Height);
    }

    private void Manifold(float phase,float left,float right,float leftHeat,float rightHeat)
    {
        using(var header=new SKPath())
        {
            header.MoveTo(P(.090f,.235f));header.LineTo(P(.939f,.235f));
            LiquidTrack(header,phase,Math.Max(left,right),Math.Max(leftHeat,rightHeat),.059f);
        }
        for(int i=0;i<3;i++)
        {
            float x=.316f+i*.241f;
            using var path=new SKPath();path.MoveTo(P(x,.32f));
            path.CubicTo(P(x-.003f,.531f),P(x+.099f,.479f),P(x+.109f,.682f));
            float branchPhase = phase + i * .38f;
            float branchLoad = i == 0 ? left : i == 2 ? right : (left + right) * .5f;
            float branchHeat = i == 2 ? rightHeat : leftHeat;
            LiquidTrack(path,branchPhase,branchLoad,branchHeat,.035f);
            if (i == 1) Bubbles(path,branchPhase,branchLoad,Fluid(branchHeat));
        }
    }

    private void Siphon(float phase,float left,float right,float leftHeat,float rightHeat)
    {
        FillLevel(.061f,.273f,.119f,.248f,.444f,.248f+(.34f-left)*.133f+.005f*Wave(phase),leftHeat);
        FillLevel(.751f,.948f,.619f,.749f,.878f,.749f+(.27f-right)*.141f-.006f*Wave(phase),rightHeat);
        using var path=new SKPath();path.MoveTo(P(.348f,.383f));
        path.CubicTo(P(.575f,.384f),P(.543f,.372f),P(.590f,.490f));
        path.CubicTo(P(.620f,.713f),P(.666f,.692f),P(.721f,.702f));
        LiquidTrack(path,phase,Math.Max(left,right),Math.Max(leftHeat,rightHeat),.026f);
    }

    private void Piston(float phase,float load,float heat)
    {
        var chamber=R(.171f,.239f,.835f,.809f);
        canvas.Save();canvas.ClipRoundRect(new SKRoundRect(chamber,4,4),antialias:true);
        float centre=.447f+(.042f+.127f*load)*Wave(phase*.71f);
        canvas.DrawImage(picture,Src(.193f,.239f,.357f,.809f),R(.361f,.239f,.581f,.809f),sample);
        canvas.DrawImage(picture,Src(.608f,.564f,.830f,.798f),R(.560f,.430f,.832f,.575f),sample);
        Tint(chamber,heat);
        var shaft=R(centre+.046f,.461f,.840f,.551f);
        using var reflect=SKShader.CreateLinearGradient(new SKPoint(0,shaft.Top),new SKPoint(0,shaft.Bottom),
            [Dark,Steel,new SKColor(109,118,125),Dark],[0,.29f,.52f,1],SKShaderTileMode.Clamp);
        using(var paint=new SKPaint { IsAntialias=true,Shader=reflect })canvas.DrawRect(shaft,paint);
        canvas.DrawImage(picture,Src(.403f,.239f,.550f,.805f),R(centre-.056f,.239f,centre+.091f,.805f),sample);
        if (settings.FxOrbits)
        {
            using var pressure = new SKPath();
            pressure.MoveTo(P(centre + .095f,.344f));
            pressure.LineTo(P(.813f,.344f));
            FlowComet(pressure,phase * 1.42f,load,Fluid(heat),.007f);
        }
        canvas.Restore();
    }

    private void Coax(float phase,float left,float right,float leftHeat,float rightHeat)
    {
        using var outer=new SKPath();outer.MoveTo(P(.223f,.508f));outer.LineTo(P(.799f,.508f));
        LiquidTrack(outer,phase,left,leftHeat,.041f);
        using var inner=new SKPath();inner.MoveTo(P(.783f,.690f));inner.LineTo(P(.223f,.690f));
        if(rightHeat>.04f)Stroke(inner,Fluid(rightHeat),.050f,rightHeat*.68f,SKBlendMode.Color);
        Packets(inner,phase+.15f,right,Palette.Mix(Gold,Warm,rightHeat));
        FlowComet(inner,phase + .41f,right,Palette.Mix(Gold,Warm,rightHeat),.012f);
    }

    private void OpticalRing(float time,float left,float right)
    {
        var circle=R(.136f,.044f,.872f,.861f);
        canvas.Save();
        canvas.ClipRect(R(.390f,.758f,.614f,.884f),SKClipOperation.Difference,antialias:true);
        if (left > .0001f) Lane(Phase.Of("optical-ring-in",time,.43f + .95f * left),left,Cold,1);
        if (right > .0001f) Lane(Phase.Of("optical-ring-out",time,.39f + .84f * right),right,Gold,-1);
        canvas.Restore();

        void Lane(float phase, float level, SKColor colour, int direction)
        {
            float angle = direction * Cycle(phase) * 360;
            Pulse(angle,.65f + .35f * level);
            if (settings.FxOrbits) Pulse(angle + direction * 156,Math.Clamp((level - .24f) * .92f,0,1));

            void Pulse(float head, float strength)
            {
                if (strength < .015f) return;
                using var arc = new SKPath();
                float length = direction * (20 + 40 * level);
                if (settings.FxOrbits)
                {
                    arc.AddArc(circle,head - length,length);
                    Stroke(arc,colour,.024f,.48f * strength);
                    arc.Reset();
                    arc.AddArc(circle,head - length * .46f,length * .46f);
                    Stroke(arc,Palette.Mix(colour,SKColors.White,.44),.013f,.90f * strength);
                }
                float rad = head * MathF.PI / 180;
                var point = new SKPoint(circle.MidX + MathF.Cos(rad) * circle.Width / 2,
                    circle.MidY + MathF.Sin(rad) * circle.Height / 2);
                Glint(point,colour,Math.Max(1.2f,bounds.Width * .009f),strength);
            }
        }
    }

    private void DropBall(float phase,float activity,float heat)
    {
        var original=R(.388f,.428f,.604f,.526f);
        ClearSprite(R(.365f,.409f,.639f,.547f),Src(.365f,.555f,.639f,.693f));
        Tint(R(.255f,.166f,.740f,.880f),heat);
        float t=Cycle(phase*.85f);
        float eased=t*(.56f+.44f*t);
        var centre=P(.502f,.259f+(.447f+.071f*activity)*eased);
        if (settings.FxOrbits)
        {
            using var wake = new SKPath();
            float height = (.447f + .071f * activity) * eased;
            wake.MoveTo(P(.502f,.259f + Math.Max(0,height - .08f - .08f * activity)));
            wake.LineTo(centre);
            using var route = new SKPathMeasure(wake,false);
            CometOnPath(route,1,1,.027f,Fluid(heat),.82f * MathF.Sin(MathF.PI * t),drawHead:false);
        }
        Sphere(Src(.388f,.428f,.604f,.526f),centre,original.Width,original.Height,
            Math.Clamp(Math.Min(t,1-t)*18,0,1));
    }

    private void FloatMeter(float phase,float load,float heat)
    {
        var original=R(.373f,.507f,.647f,.587f);
        ClearSprite(R(.347f,.491f,.680f,.609f),Src(.347f,.365f,.680f,.483f));
        using var body=new SKPath();body.MoveTo(P(.202f,.255f));body.LineTo(P(.804f,.255f));
        body.LineTo(P(.630f,.752f));body.LineTo(P(.378f,.752f));body.Close();
        canvas.Save();canvas.ClipPath(body,antialias:true);Tint(R(.19f,.254f,.81f,.756f),heat);canvas.Restore();
        float y=.554f+(.34f-load)*.256f+.015f*Wave(phase*1.52f);
        float w=original.Width*(1+(.554f-y)*.35f);
        var centre=P(.511f,y);
        using var floatSilhouette=new SKPath();
        var top=centre.Y-original.Height/2;
        var bottom=centre.Y+original.Height/2;
        floatSilhouette.MoveTo(centre.X-w*.50f,top+original.Height*.20f);
        floatSilhouette.QuadTo(centre.X,top-original.Height*.22f,centre.X+w*.50f,top+original.Height*.20f);
        floatSilhouette.LineTo(centre.X+w*.36f,bottom-original.Height*.10f);
        floatSilhouette.QuadTo(centre.X,bottom+original.Height*.08f,centre.X-w*.36f,bottom-original.Height*.10f);
        floatSilhouette.Close();
        canvas.Save();canvas.ClipPath(floatSilhouette,antialias:true);
        canvas.DrawImage(picture,Src(.372f,.508f,.648f,.587f),SKRect.Create(centre.X-w/2,top,w,original.Height),sample);
        canvas.Restore();
        using var track=new SKPath();track.MoveTo(P(.473f,.737f));track.LineTo(P(.464f,y+.05f));
        Packets(track,-phase,load,Fluid(heat),2,.012f);
        Bubbles(track,-phase,load,Fluid(heat));
        if (settings.FxOrbits)
            Glint(P(.500f,y - .026f),Fluid(heat),1.4f,(.54f + .38f * load) * (.63f + .37f * Wave(phase)));
    }

    private void ClearSprite(SKRect area,SKRect from)
    {
        canvas.SaveLayer(area,null);
        canvas.DrawImage(picture,from,area,sample);
        canvas.Translate(area.MidX,area.MidY);
        canvas.Scale(area.Width/2,area.Height/2);
        using var feather=SKShader.CreateRadialGradient(SKPoint.Empty,1,
            [SKColors.White,SKColors.White,SKColors.Transparent],[0,.83f,1],SKShaderTileMode.Clamp);
        using var mask=new SKPaint { Shader=feather,BlendMode=SKBlendMode.DstIn };
        canvas.DrawRect(-1,-1,2,2,mask);
        canvas.Restore();
    }

    private void Sphere(SKRect from,SKPoint centre,float w,float h,float opacity=1)
    {
        var to=SKRect.Create(centre.X-w/2,centre.Y-h/2,w,h);
        using var circle=new SKPath();circle.AddOval(to);
        canvas.Save();canvas.ClipPath(circle,antialias:true);
        using var paint=new SKPaint { IsAntialias=true,FilterQuality=sample.FilterQuality,Color=SKColors.White.WithAlpha((byte)(255*opacity)) };
        canvas.DrawImage(picture,from,to,paint);canvas.Restore();
    }

    private void Bell(float time,float load)
    {
        var pivot = P(.497f,.143f);
        var bob = P(.498f,.640f);
        SKPoint Position(float at) => Rotate(pivot,bob,(.09f + .235f * load) * Wave(at * .68f));
        Pendulum(pivot,bob,R(.325f,.526f,.672f,.751f),
            Src(.647f,.526f,.744f,.751f),Src(.364f,.560f,.635f,.714f),Position(time));
        var offset = new SKPoint(0,bounds.Height * .067f);
        MotionComet(at => Position(at) + offset,time,load,Cold);
    }

    private void Magnetic(float time,float load)
    {
        var pivot = P(.531f,.092f);
        var bob = P(.529f,.544f);
        SKPoint Position(float at) => Rotate(pivot,bob,(.09f + .23f * load) * Wave(at * .75f) + .04f * Wave(at * .33f));
        var centre = Position(time);
        Pendulum(pivot,bob,R(.393f,.448f,.663f,.641f),
            Src(.690f,.467f,.870f,.658f),Src(.429f,.477f,.632f,.618f),centre);
        var offset = new SKPoint(0,bounds.Height * .059f);
        MotionComet(at => Position(at) + offset,time,load,Cold);
        if (settings.SmartEffects && settings.SmartPulse)
        {
            Magnet(.342f,.638f);
            Magnet(.530f,.724f);
            Magnet(.723f,.636f);
        }

        void Magnet(float x,float y)
        {
            var top = P(x,y);
            float proximity = Math.Max(0,1 - Math.Abs(top.X - centre.X) / (bounds.Width * .095f));
            Glint(top,Gold,1.15f,proximity * proximity * (.50f + .44f * load));
        }
    }

    private void Pendulum(SKPoint pivot,SKPoint rest,SKRect eraseArea,SKRect clean,SKRect texture,SKPoint centre)
    {
        EraseLine(pivot,rest,2.2f);
        ClearSprite(eraseArea,clean);
        String(pivot,centre,Steel,1.05f);
        Sphere(texture,centre,texture.Width / picture.Width * bounds.Width,texture.Height / picture.Height * bounds.Height);
    }

    private void Double(float time,float firstLoad,float secondLoad)
    {
        var pivot=P(.409f,.060f);var elbow=P(.642f,.419f);var bob=P(.800f,.657f);
        using var upper=LinkMask(pivot,elbow,bounds.Width*.040f,.06f,1.03f);
        using var lower=LinkMask(elbow,bob,bounds.Width*.036f,-.10f,.95f);
        lower.AddOval(R(.718f,.606f,.893f,.707f),SKPathDirection.CounterClockwise);
        using var oldUpper=LinkMask(pivot,elbow,bounds.Width*.066f,.10f,1.13f);
        using var oldLower=LinkMask(elbow,bob,bounds.Width*.061f,-.12f,1.12f);
        using var erase=new SKPaint { Color=Dark,IsAntialias=true };
        canvas.DrawPath(oldLower,erase);canvas.DrawPath(oldUpper,erase);
        canvas.DrawOval(R(.714f,.590f,.920f,.732f),erase);
        // The links move toward the stand, with only a short swing past the resting angle toward the frame edge.
        (float Upper,float Lower) Angles(float at) => (.10f + (.13f + .07f * firstLoad) * Wave(at * .60f),
            .07f + (.11f + .05f * secondLoad) * Wave(at * .79f + .24f));
        var (a,b) = Angles(time);
        var moving=Rotate(pivot,elbow,a);
        canvas.Save();canvas.Translate(moving.X-elbow.X,moving.Y-elbow.Y);
        canvas.RotateDegrees((a+b)*180/MathF.PI,elbow.X,elbow.Y);
        canvas.ClipPath(lower,antialias:true);canvas.DrawImage(picture,bounds,sample);canvas.Restore();
        canvas.Save();canvas.RotateDegrees(a*180/MathF.PI,pivot.X,pivot.Y);
        canvas.ClipPath(upper,antialias:true);canvas.DrawImage(picture,bounds,sample);canvas.Restore();
        MotionComet(at =>
        {
            var angles = Angles(at);
            var joint = Rotate(pivot,elbow,angles.Upper);
            var mass = Rotate(elbow,bob,angles.Upper + angles.Lower) + joint - elbow;
            return mass + new SKPoint(0,bounds.Height * .045f);
        },time,Math.Max(firstLoad,secondLoad),Gold);
    }

    private void Cradle(float time,float load)
    {
        float t=Cycle(time*.74f);
        float arc=.14f+.10f*load;
        Outer(P(.320f,.119f),P(.173f,.574f),R(.103f,.489f,.250f,.659f),
            Src(.117f,.657f,.245f,.746f),Src(.115f,.511f,.235f,.640f),
            -arc*Math.Max(0,Wave(t)),.509f);
        if(Wave(t)<0)
            Outer(P(.802f,.119f),P(.798f,.638f),R(.727f,.551f,.868f,.730f),
                Src(.812f,.416f,.884f,.557f),Src(.739f,.576f,.855f,.708f),
                -arc*Wave(t),.519f);

        // The light crosses the resting balls just as the incoming ball transfers its impulse.
        if (settings.SmartEffects && settings.SmartPulse)
        {
            float impact = Cycle(t * 2) * 6;
            if (impact < 1)
            {
                float x = t < .5f ? .779f - .334f * impact : .445f + .334f * impact;
                float intensity = (.59f + .38f * load) * MathF.Sin(MathF.PI * impact);
                Glint(P(x,.611f),Cold,1.65f,intensity);
            }
        }

        void Outer(SKPoint pivot,SKPoint original,SKRect mask,SKRect clean,SKRect texture,float swing,float length)
        {
            EraseLine(pivot,original,3f);
            ClearSprite(mask,clean);
            var centre=new SKPoint(pivot.X+MathF.Sin(swing)*bounds.Height*length,pivot.Y+MathF.Cos(swing)*bounds.Height*length);
            String(pivot,centre,Steel,1.05f);
            Sphere(texture,centre,texture.Width / picture.Width * bounds.Width,texture.Height / picture.Height * bounds.Height);
        }
    }

    private void Escape(float time,float activity)
    {
        var wheel=R(.139f,.183f,.864f,.475f);
        float cycle = time * 2.15f;
        using var circle=new SKPath();circle.AddOval(wheel);
        canvas.Save();canvas.ClipPath(circle,antialias:true);
        canvas.RotateDegrees(MathF.Floor(cycle)*6,wheel.MidX,wheel.MidY);
        canvas.DrawImage(picture,bounds,sample);canvas.Restore();
        var pivot=P(.502f,.101f);var bob=P(.501f,.843f);
        EraseLine(P(.501f,.641f),bob,2.1f);
        ClearSprite(R(.241f,.703f,.757f,.996f),Src(.038f,.703f,.236f,.996f));
        var centre=Rotate(pivot,bob,(.072f+.113f*activity)*Wave(time*.80f));
        String(pivot,centre,Steel,1.35f);
        Sphere(Src(.291f,.749f,.710f,.936f),centre,bounds.Width*.41f,bounds.Height*.187f);
        if (settings.SmartEffects && settings.SmartPulse)
        {
            float tooth = Math.Max(0,1 - Cycle(cycle) * 3.8f);
            float tip = MathF.Floor(cycle) % 2 == 0 ? .698f : .257f;
            Glint(P(tip,.200f),Gold,1.25f,tooth * tooth * (.60f + .36f * activity));
        }
    }

    private void EraseLine(SKPoint a,SKPoint b,float width) => String(a,b,Dark,width);

    private void String(SKPoint a, SKPoint b, SKColor colour,float width)
    {
        using var paint=new SKPaint { IsAntialias=true,Color=colour,StrokeWidth=width,StrokeCap=SKStrokeCap.Round };
        canvas.DrawLine(a,b,paint);
    }

    private static SKPoint Rotate(SKPoint pivot,SKPoint point,float angle)
    {
        float x=point.X-pivot.X,y=point.Y-pivot.Y;
        float c=MathF.Cos(angle),s=MathF.Sin(angle);
        return new(pivot.X+x*c-y*s,pivot.Y+x*s+y*c);
    }

    private static SKPath LinkMask(SKPoint a,SKPoint b,float halfWidth,float start,float end)
    {
        var vector=b-a;
        var length=MathF.Sqrt(vector.X*vector.X+vector.Y*vector.Y);
        var normal=new SKPoint(-vector.Y/length*halfWidth,vector.X/length*halfWidth);
        var top=new SKPoint(a.X+vector.X*start,a.Y+vector.Y*start);
        var bottom=new SKPoint(a.X+vector.X*end,a.Y+vector.Y*end);
        var shape=new SKPath();
        shape.MoveTo(top+normal);shape.LineTo(bottom+normal);shape.LineTo(bottom-normal);shape.LineTo(top-normal);shape.Close();
        return shape;
    }
}
