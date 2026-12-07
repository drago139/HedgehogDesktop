using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class SnowOverlay : Form
{
    readonly SnowField field=new SnowField(20261207);
    Native.DibSurface dib;
    int[] pixels;
    Rectangle area;
    double renderAccum;
    bool shownOnce;

    protected override bool ShowWithoutActivation {get {return true;}}
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p=base.CreateParams;
            // WS_EX_LAYERED | WS_EX_TRANSPARENT (click-through) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
            p.ExStyle|=0x00080000|0x00000020|0x00000080|0x08000000;
            p.Style&=~0x00C00000;
            return p;
        }
    }

    internal SnowOverlay()
    {
        Text="Hedgehog Snow Overlay";Name="HedgehogSnowOverlay";
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        TopMost=true;
        StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None;
        DoubleBuffered=false;
    }

    protected override void OnPaintBackground(PaintEventArgs e) {}

    protected override void WndProc(ref Message message)
    {
        if(message.Msg==0x0084) {message.Result=new IntPtr(-1);return;} // HTTRANSPARENT
        if(message.Msg==0x0021) {message.Result=new IntPtr(3);return;}  // MA_NOACTIVATE
        base.WndProc(ref message);
    }

    void EnsureSurface(Rectangle target)
    {
        if(target.Width<64||target.Height<64)return;
        if(dib!=null&&area==target&&pixels!=null)return;
        ReleaseSurface();
        area=target;
        field.Resize(area.Width,area.Height);
        dib=new Native.DibSurface(area.Width,area.Height);
        pixels=new int[area.Width*area.Height];
        renderAccum=1.0;
    }

    void ReleaseSurface()
    {
        if(dib!=null) {dib.Dispose();dib=null;}
        pixels=null;
    }

    internal void SyncAndAdvance(double dt,PetForm[] pets)
    {
        if(IsDisposed)return;
        bool anySanta=false;
        Rectangle targetArea=area;
        for(int i=0;i<pets.Length;i++)
        {
            PetForm p=pets[i];
            if(p==null||p.IsDisposed||p.IsPetHidden)continue;
            if(p.ActiveHat==HatType.Santa)
            {
                if(!anySanta)targetArea=p.CurrentArea;
                anySanta=true;
            }
        }

        if(!anySanta&&field.IsEmpty)
        {
            if(Visible)Hide();
            ReleaseSurface();
            return;
        }

        if(targetArea.Width<64||targetArea.Height<64)
            targetArea=Screen.PrimaryScreen.WorkingArea;

        EnsureSurface(targetArea);
        if(dib==null||pixels==null)return;

        field.SetActive(anySanta);

        if(!Visible)
        {
            Location=new Point(area.Left,area.Top);
            ClientSize=new Size(area.Width,area.Height);
            Show();
            shownOnce=true;
            renderAccum=1.0;
        }

        double displaced=0;
        for(int i=0;i<pets.Length;i++)
        {
            PetForm p=pets[i];
            if(p==null||p.IsDisposed||p.IsPetHidden)continue;
            if(p.CurrentArea!=area)continue;
            displaced+=field.Trample(
                p.PetX-area.Left,
                p.PetY-area.Top,
                p.PetWidth,
                p.PetHeight,
                p.MotionVelocityX,
                p.MotionVelocityY,
                p.IsThrown);
        }

        field.Step(dt);

        if(!anySanta&&field.IsEmpty)
        {
            Hide();
            ReleaseSurface();
            return;
        }

        renderAccum+=dt;
        if(renderAccum>=0.032||displaced>2.0)
        {
            renderAccum=0;
            if(IsHandleCreated&&shownOnce)
            {
                field.RenderPremultipliedBgra(pixels);
                dib.CopyPixels(pixels);
                Native.Display(Handle,dib,area.Left,area.Top);
            }
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ReleaseSurface();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing)ReleaseSurface();
        base.Dispose(disposing);
    }
}
