using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using System.Xml.Linq;

internal sealed class PetForm : Form
{
    readonly List<Bitmap> frames=PetFrames.Frames;
    readonly Walker walker=new Walker(Guid.NewGuid().GetHashCode());
    readonly ThrowMotion thrown=new ThrowMotion();
    readonly FlickGesture flick=new FlickGesture();
    readonly HatState hat=new HatState();
    bool drawnThrow;
    int drawnHatState=-1;
    readonly FrameClock animation=new FrameClock(75,25);
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly Action addPet,closeAll;
    readonly string settingsPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.xml");
    readonly uint summonMessage=Native.RegisterWindowMessage("HedgehogDesktop.Summon.20261022");
    ToolStripMenuItem pauseItem;
    Rectangle area;
    bool dragging,dialogOpen;
    Point dragOffset;
    double lastTime,hiddenUntil;
    int drawnFrame=-1,petWidth=176;
    int drawnX=Int32.MinValue,drawnY=Int32.MinValue;
    int drawnOffsetX,drawnOffsetY;
    bool drawnRight;
    double dragVx,dragVy,lastDragTime,lastDragX,lastDragY;

    int petHeight { get {return petWidth*200/220;} }
    internal HatType ActiveHat {get {return hat.PersistedHat;}}
    internal bool WearingCowboyHat {get {return hat.PersistedHat==HatType.Cowboy;}}
    internal Rectangle CurrentArea {get {return area;}}
    internal double PetX {get {return RenderX;}}
    internal double PetY {get {return RenderY;}}
    internal int PetWidth {get {return petWidth;}}
    internal int PetHeight {get {return petHeight;}}
    internal bool IsThrown {get {return thrown.Active;}}
    internal bool IsPetHidden {get {return hiddenUntil>0||!Visible;}}
    internal double MotionVelocityX
    {
        get
        {
            if(thrown.Active)return thrown.VelocityX;
            if(dragging)return (PetApplication.Now-lastDragTime<=0.08)?dragVx:0;
            return walker.Walking?walker.DirectionX*walker.Speed:0;
        }
    }
    internal double MotionVelocityY
    {
        get
        {
            if(thrown.Active)return thrown.VelocityY;
            if(dragging)return (PetApplication.Now-lastDragTime<=0.08)?dragVy:0;
            return walker.Walking?walker.DirectionY*walker.Speed:0;
        }
    }

    protected override bool ShowWithoutActivation {get {return true;} }
    protected override CreateParams CreateParams
    {
        get {CreateParams p=base.CreateParams;p.ExStyle|=0x00080000|0x00000080|0x08000000;p.Style&=~0x00C00000;return p;}
    }

    internal PetForm(Action add,Action removeAll,int ordinal)
    {
        addPet=add;closeAll=removeAll;
        Text="Hedgehog Desktop";Name="HedgehogDesktop";AccessibleName="Desktop hedgehog";
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
        StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
        DoubleBuffered=false;

        LoadSettings();
        area=Screen.PrimaryScreen.WorkingArea;
        walker.Place(area.Right-petWidth-90-(ordinal%5)*(petWidth+12),area.Bottom-petHeight-8-(ordinal/5%3)*(petHeight+12),area,petWidth,petHeight);
        ClientSize=new Size(petWidth,petHeight);Location=new Point((int)walker.X,(int)walker.Y);
        BuildMenu();ContextMenuStrip=menu;
        SystemEventsSubscribe();
    }

    ToolStripMenuItem Add(string title,EventHandler action)
    {ToolStripMenuItem item=new ToolStripMenuItem(title);if(action!=null)item.Click+=action;menu.Items.Add(item);return item;}
    void BuildMenu()
    {
        menu.Font=new Font("Segoe UI",10);
        Add("My hedgehog",null).Enabled=false;
        Add("Add hedgehog",delegate {addPet();});
        menu.Items.Add(new ToolStripSeparator());
        pauseItem=Add("Pause",delegate {thrown.Stop();walker.Paused=!walker.Paused;SaveSettings();});
        Add("Bring to cursor",delegate {Summon();});
        ToolStripMenuItem speed=Add("Speed",null);
        foreach(int value in new int[]{30,55,95})
        {
            int selected=value;ToolStripMenuItem item=new ToolStripMenuItem(value==30?"Slow":value==55?"Normal":"Fast");
            item.Tag=value;item.Click+=delegate {walker.Speed=selected;SaveSettings();};speed.DropDownItems.Add(item);
        }
        ToolStripMenuItem size=Add("Size",null);
        foreach(int value in new int[]{132,176,242})
        {
            int selected=value;ToolStripMenuItem item=new ToolStripMenuItem(value==132?"Small":value==176?"Medium":"Large");
            item.Tag=value;item.Click+=delegate {thrown.Stop();petWidth=selected;walker.Place(walker.X,walker.Y,area,petWidth,petHeight);drawnFrame=-1;DrawPet();SaveSettings();};size.DropDownItems.Add(item);
        }
        ToolStripMenuItem route=Add("Walking area",null);
        ToolStripMenuItem all=new ToolStripMenuItem("Entire screen");all.Tag=false;
        all.Click+=delegate {thrown.Stop();walker.BottomOnly=false;walker.Place(walker.X,walker.Y,area,petWidth,petHeight);SaveSettings();};route.DropDownItems.Add(all);
        ToolStripMenuItem bottom=new ToolStripMenuItem("Bottom edge only");bottom.Tag=true;
        bottom.Click+=delegate {thrown.Stop();walker.BottomOnly=true;walker.Place(walker.X,walker.Y,area,petWidth,petHeight);DrawPet();SaveSettings();};route.DropDownItems.Add(bottom);
        ToolStripMenuItem monitor=Add("Move to next monitor",delegate {
            thrown.Stop();Screen[] screens=Screen.AllScreens;int index=0;
            for(int i=0;i<screens.Length;i++) if(screens[i].WorkingArea==area) index=i;
            area=screens[(index+1)%screens.Length].WorkingArea;
            walker.Place(area.Right-petWidth-40,area.Bottom-petHeight,area,petWidth,petHeight);DrawPet();
        });
        monitor.Enabled=Screen.AllScreens.Length>1;
        Add("Hide for 30 seconds",delegate {hiddenUntil=PetApplication.Now+30;Hide();});
        Add("Enter secret code...",delegate {PromptSecretCode();});
        menu.Items.Add(new ToolStripSeparator());
        Add("Drag quickly and release to throw",null).Enabled=false;
        Add("Remove this hedgehog",delegate {Close();});
        Add("Remove all hedgehogs",delegate {closeAll();});
        menu.Opening+=delegate {
            pauseItem.Text=walker.Paused?"Resume walking":"Pause";pauseItem.Checked=walker.Paused;
            foreach(ToolStripMenuItem i in speed.DropDownItems) i.Checked=(int)i.Tag==(int)walker.Speed;
            foreach(ToolStripMenuItem i in size.DropDownItems) i.Checked=(int)i.Tag==petWidth;
            foreach(ToolStripMenuItem i in route.DropDownItems) i.Checked=(bool)i.Tag==walker.BottomOnly;
        };
    }

    internal static HatType ActionToHat(SecretCodeAction action)
    {
        if(action==SecretCodeAction.CowboyHat)return HatType.Cowboy;
        if(action==SecretCodeAction.SantaHat)return HatType.Santa;
        return HatType.None;
    }

    void PromptSecretCode()
    {
        if(dialogOpen)return;
        dialogOpen=true;
        try
        {
            using(SecretCodeDialog dialog=new SecretCodeDialog())
            {
                if(dialog.ShowDialog()==DialogResult.OK&&dialog.Action!=SecretCodeAction.Unknown)
                    ApplyHat(ActionToHat(dialog.Action));
            }
        }
        finally
        {
            dialogOpen=false;
            lastTime=PetApplication.Now;
        }
    }

    internal void ApplyHat(HatType target)
    {
        thrown.Stop();
        hat.ApplyHat(target);
        drawnFrame=-1;
        DrawPet();
        SaveSettings();
    }

    internal void ToggleCowboyHat()
    {
        thrown.Stop();
        hat.TriggerToggle();
        drawnFrame=-1;
        DrawPet();
        SaveSettings();
    }

    internal void SetCowboyHat(bool wearing)
    {
        ApplyHat(wearing?HatType.Cowboy:HatType.None);
    }

    protected override void OnShown(EventArgs e) {base.OnShown(e);lastTime=PetApplication.Now;DrawPet();}
    protected override void OnPaintBackground(PaintEventArgs e) {}

    internal void Advance(double now,Point cursor)
    {
        double elapsed=Math.Max(0,now-lastTime),dt=Math.Min(0.1,elapsed);lastTime=now;
        if(hiddenUntil>0)
        {
            if(now<hiddenUntil) return;
            hiddenUntil=0;Show();drawnFrame=-1;
        }
        if(dragging||menu.Visible||dialogOpen) return;
        Point mouse=PointToClient(cursor);
        bool hovering=PetHitArea.Contains(petWidth,petHeight,mouse.X-drawnOffsetX,mouse.Y-drawnOffsetY);
        bool wasThrown=thrown.Active;
        if(wasThrown)
        {
            thrown.Step(elapsed,area,petWidth,petHeight);
            if(!thrown.Active)walker.Place(thrown.X,thrown.Y,area,petWidth,petHeight);
        }
        else if(hat.IsAnimating)
        {
            hat.Advance(elapsed);
        }
        else if(!hovering)walker.Step(dt,area,petWidth,petHeight);
        if(!hat.IsAnimating)animation.Advance(elapsed,walker.Paused);
        if(CurrentRenderFrame!=drawnFrame||walker.FacingRight!=drawnRight||drawnThrow!=thrown.Active||CurrentHatDrawState!=drawnHatState) DrawPet();
        else
        {
            int x=(int)Math.Round(RenderX)-drawnOffsetX,y=(int)Math.Round(RenderY)-drawnOffsetY;
            if(x!=drawnX||y!=drawnY)
            {Native.SetWindowPos(Handle,IntPtr.Zero,x,y,0,0,0x0001|0x0004|0x0010);drawnX=x;drawnY=y;}
        }
    }

    double RenderX {get {return thrown.Active?thrown.X:walker.X;}}
    double RenderY {get {return thrown.Active?thrown.Y:walker.Y;}}
    bool UseHatSurface {get {return hat.UsesHatSurface;}}
    HatSurfaceKind CurrentHatKind {get {return thrown.Active?HatSurfaceKind.Throw:hat.SurfaceKind;}}
    int CurrentHatDrawState {get {return UseHatSurface?((int)hat.ActiveType*10+1+(int)CurrentHatKind):0;}}
    int CurrentRenderFrame
    {
        get
        {
            if(thrown.Active)return (int)thrown.Phase%(UseHatSurface?PetFrames.GetHatFrames(hat.ActiveType,HatSurfaceKind.Throw).Count:PetFrames.ThrowFrames.Count);
            if(hat.IsAnimating)return hat.AnimationFrame;
            return animation.Frame;
        }
    }
    void DrawPet()
    {
        if(!IsHandleCreated) return;
        bool useHat=UseHatSurface;
        int frame=CurrentRenderFrame;
        int offX=useHat?HatState.OffsetX(petWidth):0;
        int offY=useHat?HatState.OffsetY(petWidth):0;
        Native.Surface prepared=useHat
            ?PetRenderCache.GetHat(petWidth,frame,hat.ActiveType,CurrentHatKind,walker.FacingRight)
            :PetRenderCache.Get(petWidth,frame,thrown.Active,walker.FacingRight);
        int wx=(int)Math.Round(RenderX)-offX,wy=(int)Math.Round(RenderY)-offY;
        Native.Display(Handle,prepared,wx,wy);
        drawnX=wx;drawnY=wy;drawnOffsetX=offX;drawnOffsetY=offY;
        drawnFrame=frame;drawnRight=walker.FacingRight;drawnThrow=thrown.Active;drawnHatState=CurrentHatDrawState;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Left) {
            double x=RenderX,y=RenderY;thrown.Stop();bool bottom=walker.BottomOnly;walker.BottomOnly=false;
            walker.Place(x,y,area,petWidth,petHeight);walker.BottomOnly=bottom;
            dragging=true;dragOffset=new Point(e.Location.X-drawnOffsetX,e.Location.Y-drawnOffsetY);
            dragVx=0;dragVy=0;lastDragTime=PetApplication.Now;lastDragX=Cursor.Position.X;lastDragY=Cursor.Position.Y;
            flick.Begin(lastDragTime,lastDragX,lastDragY);Capture=true;
        }

    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(dragging)
        {
            double now=PetApplication.Now;
            Point cursor=Cursor.Position;
            double ddt=now-lastDragTime;
            if(ddt>0.002) {dragVx=(cursor.X-lastDragX)/ddt;dragVy=(cursor.Y-lastDragY)/ddt;lastDragTime=now;lastDragX=cursor.X;lastDragY=cursor.Y;}
            flick.Move(now,cursor.X,cursor.Y);area=Screen.FromPoint(cursor).WorkingArea;
            walker.Place(cursor.X-dragOffset.X,cursor.Y-dragOffset.Y,area,petWidth,petHeight);DrawPet();
        }
    }
    protected override void OnMouseUp(MouseEventArgs e) {base.OnMouseUp(e);if(e.Button==MouseButtons.Left&&dragging) {
        PointF velocity=flick.Release(PetApplication.Now,Cursor.Position.X,Cursor.Position.Y);
        dragging=false;dragVx=0;dragVy=0;Capture=false;
        if(velocity!=PointF.Empty) {hat.SnapOnThrow();walker.Paused=false;thrown.Launch(walker.X,walker.Y,velocity.X,velocity.Y);DrawPet();}
    }}
    protected override void OnMouseCaptureChanged(EventArgs e) {base.OnMouseCaptureChanged(e);if(!Capture) dragging=false;}
    protected override void OnMouseDoubleClick(MouseEventArgs e) {base.OnMouseDoubleClick(e);if(e.Button==MouseButtons.Left) {thrown.Stop();walker.Paused=!walker.Paused;SaveSettings();}}

    internal void Summon()
    {
        thrown.Stop();hiddenUntil=0;Point p=Cursor.Position;area=Screen.FromPoint(p).WorkingArea;
        walker.Place(p.X-petWidth/2,p.Y-petHeight/2,area,petWidth,petHeight);Show();DrawPet();
    }
    protected override void WndProc(ref Message message)
    {
        if(message.Msg==0x0084) {
            long point=message.LParam.ToInt64();int x=(short)(point&65535),y=(short)((point>>16)&65535);
            Point local=PointToClient(new Point(x,y));
            message.Result=new IntPtr(PetHitArea.Contains(petWidth,petHeight,local.X-drawnOffsetX,local.Y-drawnOffsetY)?1:-1);return;
        }
        if(message.Msg==summonMessage) {addPet();return;}
        if(message.Msg==0x0021) {message.Result=new IntPtr(3);return;}
        base.WndProc(ref message);
    }

    void LoadSettings()
    {
        try
        {
            XElement root=XElement.Load(settingsPath);
            int width=(int?)root.Element("Width")??176;
            petWidth=width==132||width==176||width==242?width:176;
            double speed=(double?)root.Element("Speed")??55;
            walker.Speed=speed==30||speed==55||speed==95?speed:55;
            walker.BottomOnly=(bool?)root.Element("BottomOnly")??false;
            XElement hatElement=root.Element("Hat");
            if(hatElement!=null)
            {
                HatType parsed;
                if(Enum.TryParse<HatType>(hatElement.Value,true,out parsed)&&Enum.IsDefined(typeof(HatType),parsed))
                    hat.RestoreHat(parsed);
                else
                    hat.RestoreHat(HatType.None);
            }
            else
            {
                hat.RestoreWearing((bool?)root.Element("CowboyHat")??false);
            }
        }
        catch { }
    }
    void SaveSettings()
    {
        try
        {
            new XElement("Hedgehog",
                new XElement("Width",petWidth),
                new XElement("Speed",walker.Speed),
                new XElement("BottomOnly",walker.BottomOnly),
                new XElement("Hat",hat.PersistedHat.ToString()),
                new XElement("CowboyHat",hat.PersistedHat==HatType.Cowboy)
            ).Save(settingsPath);
        }
        catch { }
    }
    void SystemEventsSubscribe() {Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=DisplayChanged;}
    void DisplayChanged(object sender,EventArgs e)
    {
        if(IsDisposed)return;
        BeginInvoke((MethodInvoker)delegate {area=Screen.FromPoint(new Point((int)Math.Round(RenderX)+petWidth/2,(int)Math.Round(RenderY)+petHeight/2)).WorkingArea;walker.Place(walker.X,walker.Y,area,petWidth,petHeight);DrawPet();});
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        SaveSettings();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=DisplayChanged;
        menu.Dispose();
        base.OnFormClosed(e);
    }
}
