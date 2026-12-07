using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal static class SnowTests
{
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process,int flag);
    static void Check(bool ok,string reason) {if(!ok)throw new Exception(reason);}

    static void TestSnowPhysicsAndTrampling()
    {
        SnowField field=new SnowField(42);
        field.Resize(800,360);
        Check(field.IsEmpty,"starts empty when inactive");
        Check(field.Columns==200,"800px / 4px = 200 columns");

        // Activate Santa snow
        field.SetActive(true);
        Check(!field.IsEmpty,"active snow not empty");
        for(int i=0;i<60;i++)field.Step(0.032); // ~1.9s -> full drift growth
        Check(field.Growth>=0.99,"drift reaches full growth");
        Check(field.ActiveFlakeCount>=20,"snowflakes falling");

        int midCol=80; // x = 320px
        double beforeH=field.GetHeightAtColumn(midCol);
        double leftBermBefore=field.GetHeightAtColumn(50);
        Check(beforeH>=34.0&&beforeH<=64.0,"natural drift height in range: "+beforeH);

        // 1. Hedgehog walks through the snowdrift at the bottom edge (petWidth=176, petHeight=160)
        //    petTop = 360 - 160 = 200 (bottom edge)
        double displacedWalk=0;
        for(int step=0;step<18;step++)
        {
            double px=220+step*7.5;
            displacedWalk+=field.Trample(px,200,176,160,55,0,false);
            field.Step(0.032);
        }
        double afterWalkH=field.GetHeightAtColumn(midCol);
        double afterWalkComp=field.GetCompactedAtColumn(midCol);
        Check(displacedWalk>30.0,"walking displaces snow: "+displacedWalk);
        Check(afterWalkH<beforeH-12.0,"walking noticeably depresses snow column: before="+beforeH+" after="+afterWalkH);
        Check(afterWalkComp>0.4,"trampled snow marked compacted: "+afterWalkComp);
        Check(field.GetHeightAtColumn(50)>=leftBermBefore-1.0,"flanking snow intact or raised");

        // 2. Fast throw plows an even deeper trench and kicks up more snow powder puffs
        SnowField fastField=new SnowField(42);
        fastField.Resize(800,360);
        fastField.SetActive(true);
        for(int i=0;i<60;i++)fastField.Step(0.032);
        double fastDisplaced=fastField.Trample(300,200,176,160,2600,0,true);
        int fastPuffs=fastField.ActivePuffCount;
        Check(fastDisplaced>80.0,"fast throw plows deep trench: "+fastDisplaced);
        Check(fastPuffs>=5,"fast throw kicks up snow puffs: "+fastPuffs);
        Check(fastField.GetHeightAtColumn(96)<20.0,"thrown hedgehog presses snow deep down: "+fastField.GetHeightAtColumn(96));

        // 3. Hedgehog high above the snowdrift does NOT trample the bottom snow
        double highDisplaced=fastField.Trample(500,20,176,160,1200,0,true);
        Check(highDisplaced==0.0,"high pet does not trample bottom drift");

        // 4. Snowfall gradually refills trampled trench over time
        double troughLow=field.GetHeightAtColumn(midCol);
        for(int i=0;i<250;i++)field.Step(0.04); // 10s of snowfall
        double troughAfterRefill=field.GetHeightAtColumn(midCol);
        Check(troughAfterRefill>troughLow+4.0,"snowfall refills trampled track: "+troughLow+" -> "+troughAfterRefill);

        // 5. Render premultiplied BGRA buffer & verify valid premultiplied alpha invariant
        int[] buf=new int[800*360];
        field.RenderPremultipliedBgra(buf);
        int bottomNonZero=0;
        for(int x=0;x<800;x++)if((buf[(359)*800+x]>>24)!=0)bottomNonZero++;
        Check(bottomNonZero==800,"entire bottom row covered by snow");
        Check(buf[0]==0&&buf[799]==0,"top corners transparent");
        for(int i=0;i<buf.Length;i+=13)
        {
            uint px=(uint)buf[i];
            uint a=(px>>24)&255,r=(px>>16)&255,g=(px>>8)&255,b=px&255;
            Check(r<=a&&g<=a&&b<=a,"premultiplied alpha invariant at "+i);
        }

        // 6. Deactivating Santa mode melts snow cleanly back to IsEmpty
        field.SetActive(false);
        for(int i=0;i<400;i++)field.Step(0.04);
        Check(field.IsEmpty,"snow melts completely to empty when Santa disabled (maxH="+field.MaxCurrentHeight+", flakes="+field.ActiveFlakeCount+", puffs="+field.ActivePuffCount+")");
    }

    static void TestDibSurfaceGdiCleanup()
    {
        int before=GetGuiResources(Process.GetCurrentProcess().Handle,0);
        for(int i=0;i<8;i++)
        {
            using(Native.DibSurface dib=new Native.DibSurface(320,180))
            {
                int[] px=new int[320*180];
                dib.CopyPixels(px);
            }
        }
        GC.Collect();GC.WaitForPendingFinalizers();
        int after=GetGuiResources(Process.GetCurrentProcess().Handle,0);
        Check(after<=before+4,"DibSurface releases all GDI handles cleanly ("+before+" -> "+after+")");
    }

    static void SaveVisualPreviewIfRequested(string[] args)
    {
        if(args.Length==0||args[0]!="--preview")return;
        int w=960,h=320;
        SnowField field=new SnowField(20261207);
        field.Resize(w,h);
        field.SetActive(true);
        for(int i=0;i<70;i++)field.Step(0.032);

        // Simulate walking hedgehog plowing from x=90 to x=320, plus thrown hedgehog plowing at x=640
        for(int step=0;step<28;step++)
        {
            field.Trample(70+step*9.0,h-160,176,160,70,0,false);
            field.Step(0.032);
        }
        for(int step=0;step<8;step++)
        {
            field.Trample(520+step*24.0,h-160,176,160,2400,0,true);
            field.Step(0.016);
        }

        int[] snowPx=new int[w*h];
        field.RenderPremultipliedBgra(snowPx);

        using(Bitmap canvas=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
        using(Bitmap snowBmp=new Bitmap(w,h,PixelFormat.Format32bppPArgb))
        {
            BitmapData bd=snowBmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            Marshal.Copy(snowPx,0,bd.Scan0,snowPx.Length);
            snowBmp.UnlockBits(bd);

            using(Graphics g=Graphics.FromImage(canvas))
            {
                // Left half dark desktop, right half light desktop to verify snow readability on both!
                using(SolidBrush dark=new SolidBrush(Color.FromArgb(30,36,48)))g.FillRectangle(dark,0,0,w/2,h);
                using(SolidBrush light=new SolidBrush(Color.FromArgb(245,247,250)))g.FillRectangle(light,w/2,0,w/2,h);
                // Draw Santa hedgehogs behind the top snow lip
                string walkPath="assets/santa/walk/frame-001.png";
                string throwPath="assets/santa/throw/frame-001.png";
                if(File.Exists(walkPath))
                {
                    using(Bitmap pet=new Bitmap(walkPath))
                    {
                        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.DrawImage(pet,new Rectangle(313-40,h-160-56,256,216));
                    }
                }
                if(File.Exists(throwPath))
                {
                    using(Bitmap pet=new Bitmap(throwPath))
                    {
                        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.DrawImage(pet,new Rectangle(688-40,h-160-56,256,216));
                    }
                }
                g.DrawImageUnscaled(snowBmp,0,0);
            }
            Directory.CreateDirectory("evidence");
            canvas.Save("evidence/snow-preview.png",ImageFormat.Png);
            Console.WriteLine("SAVED_SNOW_PREVIEW: evidence/snow-preview.png");
        }
    }

    static void Main(string[] args)
    {
        TestSnowPhysicsAndTrampling();
        TestDibSurfaceGdiCleanup();
        SaveVisualPreviewIfRequested(args);
        Console.WriteLine("PASS: SnowField growth/trampling/berms/puffs/refill/melt, premultiplied BGRA render & DibSurface GDI cleanup");
    }
}
