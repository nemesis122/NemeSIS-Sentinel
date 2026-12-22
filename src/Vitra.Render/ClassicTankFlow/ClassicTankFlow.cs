using System.Globalization;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Two additive Classic Tank finishes. Scene owns the native header and alarm.</summary>
public sealed class ClassicTankFlow
{
    public const string Dark="crystal-22",Chrome="crystal-23";
    public static bool Handles(string id,VitraSettings settings,float width,float height)
    {
        if(id is not (Dark or Chrome)||settings.Essentials)return false;
        if(settings.Fullscreen)return width>=900&&height>=500;
        if(settings.Horizontal){
            int rows=Math.Clamp(settings.BarRows,1,3);
            return width/(6/rows)>=265&&(height-56)/rows>=101;
        }
        return settings.Columns==2 ? width>=600&&height>=580 : width>=300&&height>=700;
    }
    static readonly SKColor White=new(245,249,254),Soft=new(193,206,218);
    static SKTypeface B=>Fonts.NumberBold;
    static SKTypeface M=>Fonts.NumberMedium;
    static SKTypeface I=>Fonts.LabelBold;
    static SKTypeface K=>Fonts.LabelSemi;
    readonly SKCanvas c;
    readonly Ink ink;
    readonly VitraSettings cfg;
    readonly Readout live,levels;
    readonly FlowGlass glass;
    readonly bool chrome;
    readonly float w,h;
    SKRect rect;
    float scale,unitHeight;
    public ClassicTankFlow(SKCanvas canvas,Ink ink,VitraSettings settings,Readout readout,Readout? swept,
        float time,float width,float height)
    {
        c=canvas;this.ink=ink;cfg=settings;live=readout;levels=swept??readout;
        w=width;h=height;chrome=settings.Design==Chrome;
        glass=new FlowGlass(canvas,ink,chrome,settings,time);
    }
    float X(float n)=>rect.Left+n*rect.Width/448;
    float Y(float n)=>rect.Top+n*rect.Height/unitHeight;
    float W(float n)=>n*rect.Width/448;
    float Font(float size)=>Math.Max(11,MathF.Floor(size*scale*2)*.5f);
    void Text(string text,float x,float y,float size,SKTypeface type,float limit,Align align=Align.Left,SKColor? tint=null,bool name=false,string? sample=null)
    {
        float fs=Font(size),width=W(limit);
        if(!name)
        {
            float measured=Ink.Measure(sample??text,type,fs);
            if(measured>width)fs=Math.Max(11,MathF.Floor(fs*width/measured*2)*.5f);
            while(fs>11&&Ink.Measure(text,type,fs)>width)fs-=.5f;
        }
        // section titles and captions follow the label colour, everything else the value colour (once changed)
        var col=tint==Soft?LabelOf(Soft):tint==White||tint==null?(type==I?LabelOf(White):ValueOf(White)):tint.Value;
        ink.Text(text,X(x),Y(y)+fs*.35f,type,fs,col,align,maxWidth:width);
    }
    Palette Pal=>pal??=new Palette(cfg);
    Palette? pal;
    SKColor ValueOf(SKColor own)=>Pal.Value==Palette.DefaultValue?own:Pal.Value.WithAlpha(own.Alpha);
    SKColor LabelOf(SKColor own)=>Pal.Label==Palette.DefaultLabel?own:Pal.Label.WithAlpha(own.Alpha);
    /// <summary>Value colour gliding to red from the warning limits (temperature in °C, load in %).</summary>
    SKColor Warm(double? temp,double? load)=>Palette.Warned(ValueOf(White),Math.Max(temp is double t?Pal.TempK(t):0,load is double l?Pal.LoadK(l):0));
    void Rule(float left,float top,float right,float bottom)
    {
        using var p=new SKPaint{Color=new SKColor(94,103,112),StrokeWidth=1,IsAntialias=true};
        c.DrawLine(X(left),Y(top),X(right),Y(bottom),p);
    }
    void Metal(float y,float left,float right)
    {
        using var grad=SKShader.CreateLinearGradient(new SKPoint(left,y),new SKPoint(right,y),
            chrome?new SKColor[]{new(57,61,70),new(226,230,235),new(93,101,110),new(240,245,249),new(68,72,80)}
                  :new SKColor[]{new(35,40,45),new(85,91,98),new(51,53,60),new(90,94,97),new(38,41,44)},null,SKShaderTileMode.Clamp);
        using var p=new SKPaint{Shader=grad,IsAntialias=true,StrokeWidth=chrome?1.8f:1.35f};
        c.DrawLine(left,y,right,y,p);
    }
    void Bezel()
    {
        using var grad=SKShader.CreateLinearGradient(new SKPoint(0,0),new SKPoint(w,h*.21f),
            chrome?new SKColor[]{new(41,45,54),new(248,252,255),new(71,78,84),new(178,180,181),new(55,56,61),new(249,251,254),new(66,72,77)}
                  :new SKColor[]{new(27,29,30),new(93,97,100),new(21,22,23),new(66,70,74),new(32,35,37),new(89,93,94),new(27,30,32)},
            null,SKShaderTileMode.Mirror);
        using var p=new SKPaint{Style=SKPaintStyle.Stroke,IsAntialias=true,StrokeWidth=3,Shader=grad};
        c.DrawRoundRect(SKRect.Create(3,3,w-6,h-6),15,15,p);
        p.Shader=null;p.StrokeWidth=1;p.Color=chrome?new SKColor(92,96,99):new SKColor(38,39,40);
        c.DrawRoundRect(SKRect.Create(5.6f,5.6f,w-11.2f,h-11.2f),13,13,p);
        Metal(56,12,w-12);
    }
    static string Num(double? n)=>n is double v&&double.IsFinite(v)?v.ToString("0",CultureInfo.InvariantCulture):"—";
    static string Pct(double? n)=>n is double v&&double.IsFinite(v)?Num(Math.Clamp(v,0,1)*100)+" %":"—";
    // The same colour rules as every NemeSIS Crystal design: ice blue, amber from about 65 °C, ruby from about 85 °C
    // (processors and cores 55-95 °C, drives 35-65 °C, RAM 60-95 % use, network 30-90 % of the link).
    // 0 is ice blue, .5 amber, 1 ruby.
    double Heat(double? value,double cold=55,double hot=95)
    {
        if(!cfg.TempGradient)return 0;
        static double Smooth(double a,double b,double x){var t=Math.Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
        var h=value is double v&&double.IsFinite(v)?Math.Clamp((v-cold)/(hot-cold),0,1):0;
        var k=.5*Smooth(.2,.5,h)+.5*Smooth(.6,.9,h);
        return Math.Max(k,levels.DesignSweepAmount);
    }
    void Tank(string name,float x,float y,float width,float height,double? fill,double heat,int seed,double activity=0,double? temp=null)
    {
        var area=new SKRect(X(x-width*.5f),Y(y-height*.5f),X(x+width*.5f),Y(y+height*.5f));
        glass.Draw(name,area,fill,heat,seed,activity,temp);
    }
    void Processor(bool gpu)
    {
        string key=gpu?"gpu":"cpu";
        var a=gpu?live.GpuRows:live.CpuRows;
        var v=gpu?levels.GpuRows:levels.CpuRows;
        var hero=gpu?live.Gpu:live.Cpu;
        var load=a.FirstOrDefault(x=>x.Key==key+".load");
        var level=v.FirstOrDefault(x=>x.Key==key+".load")?.Fill;
        var clock=a.FirstOrDefault(x=>x.Key==key+".clock");
        var power=a.FirstOrDefault(x=>x.Key==key+".power");
        Text(gpu?"GPU":"CPU",22,22,21,I,59);
        var model=gpu?live.GpuName:live.CpuName;
        if(cfg.ShowHardwareNames&&!string.IsNullOrWhiteSpace(model))
        {
            Rule(82,14,82,32);
            Text(model,92,23,16.5f,K,334,Align.Left,White,true);
        }
        Tank("cpu",128,135,223,188,level,Heat((gpu?levels.Gpu:levels.Cpu)?.Temp),gpu?3:0,level??0,(gpu?levels.Gpu:levels.Cpu)?.Temp);
        var more=new List<(string Caption,string Value)>();
        foreach(var f in a.Where(x=>x.Tone==Tone.Fan).Take(2))more.Add((f.Label.StartsWith("Pump")?"Pump":more.Count==0?"Fan":"Fan 2",f.Value+" "+f.Unit));
        foreach(var (k2,cap) in gpu?new[]{("gpu.hotspot","Hotspot"),("gpu.vram","VRAM"),("gpu.memjunction","Mem temp"),("gpu.voltage","Volt")}:new[]{("cpu.voltage","Volt"),("cpu.hotspot","Hotspot")})
            if(a.FirstOrDefault(x=>x.Key==k2) is { } extra)more.Add((cap,(extra.Value+" "+extra.Unit).Trim()));
        if(more.Count>0&&rect.Height>=141)
        {
            // every reading, two to a line, spread beside the tank
            string hz=clock is null?"—":clock.Value+" "+clock.Unit;
            if(clock?.Unit=="MHz"&&double.TryParse(clock.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var m2))hz=(m2*.001).ToString("0.00",CultureInfo.InvariantCulture)+" GHz";
            int lines=2+(Math.Min(more.Count,4)+1)/2;
            float step=192f/lines,y0=40;
            void Pair(int row,string v1,string c1,string v2,string c2,float size,SKColor? t1=null,SKColor? t2=null)
            {
                float y=y0+step*(row+.5f)-8;
                Text(v1,290,y,size,B,96,Align.Center,t1);Text(c1,290,y+19,13,K,92,Align.Center,Soft);
                if(v2.Length>0){Text(v2,388,y,size,B,92,Align.Center,t2);Text(c2,388,y+19,13,K,92,Align.Center,Soft);}
            }
            Pair(0,hero?.Temp is null?"—":Num(hero.Temp)+" °C","Temp",load==null?"—":load.Value+" %","Load",26,Warm(hero?.Temp,null),Warm(null,load?.Fill));
            Pair(1,hz,"Clock",power==null?"—":power.Value+" "+power.Unit,"Power",18.5f);
            for(int i=0;i<Math.Min(more.Count,4);i+=2)
                Pair(2+i/2,more[i].Value,more[i].Caption,i+1<more.Count?more[i+1].Value:"",i+1<more.Count?more[i+1].Caption:"",18.5f,
                    more[i].Caption=="Hotspot"?Warm(double.TryParse(a.First(x=>x.Key==key+".hotspot").Value,out var h1)?h1:null,null):null,
                    i+1<more.Count&&more[i+1].Caption=="Hotspot"?Warm(double.TryParse(a.First(x=>x.Key==key+".hotspot").Value,out var h2)?h2:null,null):null);
            return;
        }
        float left=291,right=387;
        bool labels=rect.Height>=141;
        float baseline=labels?94:86;
        Text(Num(hero?.Temp)+(hero?.Temp!=null?" °C":""),left,baseline,28,B,92,Align.Center,Warm(hero?.Temp,null));
        Text(load==null?"—":load.Value+" %",right,baseline,28,B,91,Align.Center,Warm(null,load?.Fill));
        if(labels)
        {
            Text("Temp",left,119,14,K,76,Align.Center,Soft);
            Text("Load",right,119,14,K,76,Align.Center,Soft);
        }
        Rule(247,139,428,139);
        string frequency=clock is null?"—":clock.Value+" "+clock.Unit;
        if(clock?.Unit=="MHz"&&double.TryParse(clock.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var mhz))
            frequency=(mhz*.001).ToString("0.00",CultureInfo.InvariantCulture)+" GHz";
        Text(frequency,294,168,17.5f,M,97,Align.Center);
        Rule(350,159,350,178);
        Text(power==null?"—":power.Value+" "+power.Unit,392,168,17.5f,M,73,Align.Center);
    }
    void Cores()
    {
        int n=live.Cores.Count;
        Text("CORES",22,22,21,I,142);
        Text(n==0?"—":n+(live.CoresAreThreads?(n==1?" thread":" threads"):(n==1?" core":" cores")),425,22,16,K,220,Align.Right);
        if(n==0)
        {
            Tank("ram",224,130,390,140,null,0,1);
            Text("—",224,130,17,K,110,Align.Center);
            return;
        }
        int maxCols=Math.Max(rect.Width>=294?16:12,(int)(W(412)/22));
        int rows=(n+maxCols-1)/maxCols,cols=(n+rows-1)/rows;
        float step=412f/cols,rowHeight=132f/rows;
        bool values=rect.Height*rowHeight/178>=38;
        float bottom=values?Math.Max(29,15*178/rect.Height):3;
        for(int i=0;i<n;i++)
        {
            int col=i%cols,row=i/cols;
            float x=18+step*(col+.5f),top=42+row*rowHeight;
            double v=i<levels.Cores.Count?levels.Cores[i]:live.Cores[i];
            float height=Math.Max(3,rowHeight-bottom-3);
            Tank("core",x,top+height*.5f,Math.Min(step*.80f,32),height,v*.01,Heat(levels.Cpu?.Temp),i+1);
            if(values)CoreNumber(Num(Math.Clamp(live.Cores[i],0,100)),x,top+rowHeight-bottom*.48f,step,col);
        }
    }
    // At 300 px, 16 tabular runs of "100" would need 342 px. Use the narrower
    // natural "1" and a tighter advance in that one case. Glyphs keep their full size.
    void CoreNumber(string value,float x,float y,float step,int column)
    {
        if(value!="100" || Ink.Measure(value,B,11)<=W(step-.6f))
        {
            Text(value,x,y,15,B,step-.6f,Align.Center);
            return;
        }
        const float size=11;
        using var font=new SKFont(Fonts.ExoSemi,size){Subpixel=true,Hinting=SKFontHinting.None,Edging=SKFontEdging.Antialias};
        using var p=new SKPaint{Typeface=font.Typeface,TextSize=size,SubpixelText=true,Color=column%2==0?White:Soft,IsAntialias=true};
        float advance=Math.Min(p.MeasureText(value),W(step)-1.9f);
        float trim=(p.MeasureText(value)-advance)/2;
        float left=X(x)-advance/2, baseline=Y(y)+size*.35f, cursor=left;
        var run=new Ink(c){Owner=ink.Owner};
        foreach(char ch in value)
        {
            string s=ch.ToString();
            run.Text(s,cursor+p.MeasureText(s)*.5f,baseline,Fonts.ExoSemi,size,p.Color,Align.Center);
            cursor+=p.MeasureText(s)-trim;
        }
        if(run.Boxes.Count==0)return;
        // Register the tightly tracked three-digit run as one reading, in host coordinates.
        var box=new SKRect(left,run.Boxes[0].Box.Top,left+advance,run.Boxes[0].Box.Bottom);
        box=ink.TextBoundsTransform is SKMatrix m?m.MapRect(box):new SKRect(
            box.Left*ink.Scale+ink.Offset.X,box.Top*ink.Scale+ink.Offset.Y,
            box.Right*ink.Scale+ink.Offset.X,box.Bottom*ink.Scale+ink.Offset.Y);
        ink.Boxes.Add(new TextBox(value,box,size,ink.Owner));
    }

    void Memory()
    {
        Text("RAM",22,23,21,I,80);
        string amount=live.Ram==null?"—":(live.Ram.Value+" "+live.RamTotal).TrimEnd();
        Text(amount,342,23,18,M,231,Align.Right);
        Text(Pct(live.Ram?.Fill),427,23,19,B,78,Align.Right);
        Tank("ram",224,97,407,104,levels.Ram?.Fill,Heat(levels.Ram?.Fill,.6,.95),21,levels.Ram?.Fill??0);
    }
    void Disks()
    {
        Text("NVMe",22,22,21,I,160);
        int count=Math.Min(2,live.Drives.Count);
        if(count==0){Tank("nvme",224,96,198,100,null,0,22);Text("—",224,163,17,K,190,Align.Center);}
        for(int i=0;i<count;i++)
        {
            var d=live.Drives[i];var level=levels.Drives.FirstOrDefault(v=>v.Key==d.Key)??d;
            float x=count==2?121+206*i:224;
            Tank("nvme",x,96,194,100,level.Fill,Heat(level.Temp,35,65),22+i,Math.Max(level.ReadFill,level.WriteFill));
            string drive=d.Letters.Trim();
            if(drive.Length>2&&drive[1]==':')drive=drive[..2];
            Text(drive.Length>0?drive:"—",x-85,164,16.5f,B,33,Align.Left,White,true);
            Text(Num(d.Temp)+(d.Temp.HasValue?" °C":""),x-22,164,16.5f,M,72,Align.Center);
            Rule(x+19,156,x+19,172);
            Text(Pct(d.Fill),x+58,164,17.5f,B,68,Align.Center);
            if(rect.Height>=110)
                for(int k=0;k<2;k++)
                {
                    float at=x-88+k*94;string rate=k==0?d.Read:d.Write;
                    if(rect.Width<340&&rate!=null)rate=rate.Replace("/s","");   // narrow: the unit goes before the number is cut
                    Text(k==0?"R":"W",at,192,15,B,19,Align.Left,new SKColor(86,200,236));
                    Text(string.IsNullOrWhiteSpace(rate)?"—":rate,at+21,192,15,M,71,Align.Left);
                }
        }
    }
    void Network()
    {
        Text("NETWORK",22,24,20.5f,I,168);
        Text(live.Net?.Link??"—",425,24,17.5f,K,226,Align.Right);
        float limit=rect.Width>=390?134:159;
        float end=411-limit;
        for(int i=0;i<2;i++)
        {
            float y=79+i*65;
            var net=levels.Net;
            string? value=i==0?live.Net?.Down:live.Net?.Up;
            double? f=value==null||value=="—"||net==null?null:i==0?net.DownFill:net.UpFill;
            Tank("network",(18+end)*.5f,y,end-18,50,f,Heat(f,.3,.9),i);
            float sign=i==0?1:-1;
            float ax=end+13;
            using var p=new SKPaint{IsAntialias=true,Color=White,StrokeWidth=Math.Clamp(1.75f*scale,1.15f,2.2f),StrokeCap=SKStrokeCap.Round};
            float dy=6*scale*sign;
            c.DrawLine(X(ax),Y(y)-dy,X(ax),Y(y)+dy,p);
            c.DrawLine(X(ax)-4*scale,Y(y)+.28f*dy,X(ax),Y(y)+dy,p);
            c.DrawLine(X(ax)+4*scale,Y(y)+.28f*dy,X(ax),Y(y)+dy,p);
            Text(value??"—",425,y,18.2f,B,limit-10,Align.Right,White,false,"999.9 MB/s");
        }
    }
    static readonly float[] Heights={238,178,238,160,222,192};
    static readonly string[] Keys={"CPU","CORES","GPU","RAM","NVMe","NETWORK"};
    void Module(int i,SKRect area)
    {
        rect=area;unitHeight=Heights[i];
        scale=Math.Clamp(Math.Min(rect.Width/448,rect.Height/unitHeight*1.16f),.65f,1.48f);
        ink.Owner="classic-flow/"+Keys[i];
        switch(i){case 0:Processor(false);break;case 1:Cores();break;case 2:Processor(true);break;
            case 3:Memory();break;case 4:Disks();break;case 5:Network();break;}
    }
    public void DrawBody()
    {
        var previous=ink.Owner;
        try
        {
            Bezel();
            if(!cfg.Fullscreen&&!cfg.Horizontal&&cfg.Columns==1)
            {
                float y=56;
                for(int i=0;i<6;i++)
                {
                    float next=y+Heights[i]*(h-67)/1228;
                    Module(i,new SKRect(0,y,w,next));
                    if(i!=5)Metal(next,13,w-13);
                    y=next;
                }
            }
            else
            {
                int rows=cfg.Fullscreen?2:cfg.Horizontal?Math.Clamp(cfg.BarRows,1,3):3;
                int cols=6/rows;
                float dx=(w-12)/cols,dy=(h-63)/rows;
                for(int k=0;k<6;k++)
                {
                    int row=k/cols,col=k%cols;
                    int id=cols==2?new[]{0,2,1,3,4,5}[k]:k;
                    float x=6+col*dx,y=56+row*dy;
                    Module(id,SKRect.Create(x,y,dx,dy));
                    if(row>0)Metal(y,x+5,x+dx-5);
                    if(col>0)Rule(0,6,0,unitHeight-6);
                }
            }
        }
        finally{ink.Owner=previous;}
    }
}
