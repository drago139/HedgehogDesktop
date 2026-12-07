using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
internal sealed class PetApplication : ApplicationContext
{
    readonly PetRoster<PetForm> pets=new PetRoster<PetForm>();
    readonly SnowOverlay snow=new SnowOverlay();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly Timer timer=new Timer();
    static readonly Stopwatch clock=Stopwatch.StartNew();
    internal static double Now {get {return clock.Elapsed.TotalSeconds;}}
    PetForm[] active=new PetForm[0];
    double lastTick;
    bool closing,codeDialogOpen;
    int ordinal;
    internal PetApplication()
    {
        menu.Font=new Font("Segoe UI",10);
        menu.Items.Add("Add hedgehog",null,delegate {AddPet();});
        menu.Items.Add("Bring hedgehog to cursor",null,delegate {PetForm[] list=pets.Snapshot();if(list.Length>0)list[0].Summon();});
        menu.Items.Add("Enter secret code...",null,delegate {PromptSecretCodeForAll();});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Remove all hedgehogs",null,delegate {CloseAll();});
        using(Bitmap bitmap=new Bitmap(32,32))
        {
            using(Graphics graphics=Graphics.FromImage(bitmap)) {graphics.Clear(Color.Transparent);graphics.DrawImage(PetFrames.Frames[0],new Rectangle(0,0,32,32));}
            IntPtr handle=bitmap.GetHicon();
            try {using(Icon icon=Icon.FromHandle(handle))tray.Icon=(Icon)icon.Clone();}finally {Native.DestroyIcon(handle);}
        }
        tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate {AddPet();};
        AddPet();tray.Visible=true;
        lastTick=Now;
        timer.Interval=16;timer.Tick+=UpdatePets;timer.Start();
    }
    void PromptSecretCodeForAll()
    {
        if(codeDialogOpen||closing)return;
        codeDialogOpen=true;
        try
        {
            using(SecretCodeDialog dialog=new SecretCodeDialog())
            {
                if(dialog.ShowDialog()==DialogResult.OK&&dialog.Action!=SecretCodeAction.Unknown)
                {
                    HatType target=PetForm.ActionToHat(dialog.Action);
                    foreach(PetForm pet in pets.Snapshot())if(!pet.IsDisposed)pet.ApplyHat(target);
                }
            }
        }
        finally {codeDialogOpen=false;}
    }
    void UpdatePets(object sender,EventArgs e)
    {
        double now=Now;
        double dt=Math.Max(0,Math.Min(0.1,now-lastTick));
        lastTick=now;
        Point cursor=Cursor.Position;
        foreach(PetForm pet in active)if(!pet.IsDisposed)pet.Advance(now,cursor);
        snow.SyncAndAdvance(dt,active);
    }
    void AddPet()
    {
        if(closing)return;
        PetForm pet=new PetForm(AddPet,CloseAll,ordinal++);
        pets.Add(pet);
        active=pets.Snapshot();
        pet.FormClosed+=delegate {pets.Remove(pet);active=pets.Snapshot();UpdateTray();if(pets.Count==0&&!closing)ExitThread();};
        try {pet.Show();UpdateTray();}
        catch {pets.Remove(pet);active=pets.Snapshot();pet.Dispose();throw;}
    }
    void UpdateTray() {tray.Text="Hedgehogs: "+pets.Count+" - right-click for menu";}
    void CloseAll()
    {
        if(closing)return;closing=true;
        try {foreach(PetForm pet in pets.Snapshot())pet.Close();}
        finally {ExitThread();}
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing)
        {
            timer.Stop();timer.Dispose();
            closing=true;foreach(PetForm pet in pets.Snapshot()) {pet.Close();pet.Dispose();}
            if(!snow.IsDisposed) {snow.Close();snow.Dispose();}
            tray.Visible=false;if(tray.Icon!=null)tray.Icon.Dispose();tray.Dispose();menu.Dispose();PetRenderCache.Release();PetFrames.Release();
        }
        base.Dispose(disposing);
    }
}
