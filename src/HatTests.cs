using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

internal static class HatTests
{
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process,int flag);
    static void Check(bool ok,string reason) {if(!ok)throw new Exception(reason);}

    static void TestSecretCode()
    {
        string h="\uD83E\uDD94",c="\uD83E\uDD20",s="\uD83C\uDF85";
        string skinLight="\uD83C\uDFFB",skinDark="\uD83C\uDFFF";

        // Plain hedgehog code (🦔)
        Check(SecretCode.Parse(h)==SecretCodeAction.Plain,"plain exact");
        Check(SecretCode.Parse("  "+h+"\uFE0F\r\n")==SecretCodeAction.Plain,"plain with spaces and VS16");
        Check(SecretCode.IsKnownCode(h),"plain is known");
        Check(!SecretCode.IsCowboyHatCode(h),"plain is not cowboy");

        // Cowboy hat code (🦔🤠)
        Check(SecretCode.Parse(h+c)==SecretCodeAction.CowboyHat,"cowboy exact");
        Check(SecretCode.IsCowboyHatCode(h+c),"cowboy compat exact");
        Check(SecretCode.IsCowboyHatCode(h+"  "+c),"spaces between emojis");
        Check(SecretCode.IsCowboyHatCode("  "+h+" + "+c+"\r\n"),"spaces and plus");
        Check(SecretCode.IsCowboyHatCode(h+"\uFE0F"+c+"\uFE0F"),"variation selectors");

        // Santa hat code (🦔🎅) including Fitzpatrick skin-tone modifiers
        Check(SecretCode.Parse(h+s)==SecretCodeAction.SantaHat,"santa exact");
        Check(SecretCode.Parse(" "+h+" + "+s+" ")==SecretCodeAction.SantaHat,"santa spaces and plus");
        Check(SecretCode.Parse(h+s+skinLight)==SecretCodeAction.SantaHat,"santa light skin tone");
        Check(SecretCode.Parse(h+s+skinDark+"\uFE0F")==SecretCodeAction.SantaHat,"santa dark skin tone + VS16");
        Check(SecretCode.IsKnownCode(h+s),"santa is known");

        // Rejected codes
        Check(SecretCode.Parse("")==SecretCodeAction.Unknown,"empty rejected");
        Check(SecretCode.Parse(null)==SecretCodeAction.Unknown,"null rejected");
        Check(SecretCode.Parse(c)==SecretCodeAction.Unknown,"single cowboy rejected");
        Check(SecretCode.Parse(s)==SecretCodeAction.Unknown,"single santa rejected");
        Check(SecretCode.Parse(c+h)==SecretCodeAction.Unknown,"reversed cowboy rejected");
        Check(SecretCode.Parse(s+h)==SecretCodeAction.Unknown,"reversed santa rejected");
        Check(SecretCode.Parse("cowboy")==SecretCodeAction.Unknown,"plain text rejected");
        Check(!SecretCode.IsKnownCode("santa"),"plain text santa rejected");
    }

    static void TestHatState()
    {
        HatState st=new HatState();
        Check(st.Mode==HatMode.None&&st.ActiveType==HatType.None&&!st.UsesHatSurface&&st.PersistedHat==HatType.None&&!st.PersistedWearing,"initial None");

        // Exact integer geometry at all 3 sizes
        Check(HatState.SurfaceWidth(132)==192&&HatState.SurfaceHeight(132)==162&&HatState.OffsetX(132)==30&&HatState.OffsetY(132)==42,"size 132 exact");
        Check(HatState.SurfaceWidth(176)==256&&HatState.SurfaceHeight(176)==216&&HatState.OffsetX(176)==40&&HatState.OffsetY(176)==56,"size 176 exact");
        Check(HatState.SurfaceWidth(242)==352&&HatState.SurfaceHeight(242)==297&&HatState.OffsetX(242)==55&&HatState.OffsetY(242)==77,"size 242 exact");

        // None -> Cowboy (Equipping 34f -> Wearing)
        st.ApplyHat(HatType.Cowboy);
        Check(st.Mode==HatMode.Equipping&&st.ActiveType==HatType.Cowboy&&st.IsAnimating&&st.UsesHatSurface&&st.PersistedHat==HatType.Cowboy&&st.AnimationFrame==0,"cowboy equip start");
        st.Advance(0.04);Check(st.AnimationFrame==1,"equip frame 1");
        for(int i=0;i<32;i++)st.Advance(0.04);
        Check(st.Mode==HatMode.Equipping&&st.AnimationFrame==33,"equip final frame");
        st.Advance(0.04);
        Check(st.Mode==HatMode.Wearing&&st.ActiveType==HatType.Cowboy&&!st.IsAnimating&&st.UsesHatSurface&&st.PersistedHat==HatType.Cowboy,"cowboy wearing");

        // Cowboy -> Santa directly (Equipping 34f -> Wearing Santa)
        st.ApplyHat(HatType.Santa);
        Check(st.Mode==HatMode.Equipping&&st.ActiveType==HatType.Santa&&st.IsAnimating&&st.PersistedHat==HatType.Santa&&st.AnimationFrame==0,"switch to santa equip");
        for(int i=0;i<34;i++)st.Advance(0.04);
        Check(st.Mode==HatMode.Wearing&&st.ActiveType==HatType.Santa&&!st.IsAnimating&&st.PersistedHat==HatType.Santa,"santa wearing");

        // Santa -> Plain (Unequipping 16f keeps ActiveType=Santa until finished, then None)
        st.ApplyHat(HatType.None);
        Check(st.Mode==HatMode.Unequipping&&st.ActiveType==HatType.Santa&&st.IsAnimating&&st.UsesHatSurface&&st.PersistedHat==HatType.None&&st.AnimationFrame==0,"santa unequip start");
        for(int i=0;i<15;i++)st.Advance(0.04);
        Check(st.Mode==HatMode.Unequipping&&st.ActiveType==HatType.Santa&&st.AnimationFrame==15,"santa unequip final frame");
        st.Advance(0.04);
        Check(st.Mode==HatMode.None&&st.ActiveType==HatType.None&&!st.IsAnimating&&!st.UsesHatSurface&&st.PersistedHat==HatType.None,"transition to plain none");

        // Plain -> Plain is a no-op
        st.ApplyHat(HatType.None);
        Check(st.Mode==HatMode.None&&st.ActiveType==HatType.None&&!st.IsAnimating,"plain to plain noop");

        // Snap on throw finishes transitions cleanly
        st.ApplyHat(HatType.Santa);st.Advance(0.2);st.SnapOnThrow();
        Check(st.Mode==HatMode.Wearing&&st.ActiveType==HatType.Santa,"snap santa equip -> wearing");
        st.ApplyHat(HatType.None);st.Advance(0.1);st.SnapOnThrow();
        Check(st.Mode==HatMode.None&&st.ActiveType==HatType.None,"snap santa unequip -> none");

        // RestoreHat from settings skips equip animation
        st.RestoreHat(HatType.Santa);
        Check(st.Mode==HatMode.Wearing&&st.ActiveType==HatType.Santa&&!st.IsAnimating,"restore santa");
        st.RestoreWearing(true);
        Check(st.Mode==HatMode.Wearing&&st.ActiveType==HatType.Cowboy&&!st.IsAnimating,"restore legacy cowboy");
        st.RestoreHat(HatType.None);
        Check(st.Mode==HatMode.None&&st.ActiveType==HatType.None&&!st.IsAnimating,"restore none");
    }

    static void CheckHatPack(HatType type,string label)
    {
        Check(PetFrames.GetHatFrames(type,HatSurfaceKind.Walk).Count==75,label+" 75 walk frames");
        Check(PetFrames.GetHatFrames(type,HatSurfaceKind.Equip).Count==HatState.EquipFrameCount,label+" 34 equip frames");
        Check(PetFrames.GetHatFrames(type,HatSurfaceKind.Unequip).Count==HatState.UnequipFrameCount,label+" 16 unequip frames");
        Check(PetFrames.GetHatFrames(type,HatSurfaceKind.Throw).Count==78,label+" 78 throw frames");

        foreach(Bitmap b in PetFrames.GetHatFrames(type,HatSurfaceKind.Walk))
        {
            Check(b.Width==HatState.SourceWidth&&b.Height==HatState.SourceHeight,label+" walk dim 320x270");
            Check(b.GetPixel(0,0).A==0&&b.GetPixel(319,0).A==0&&b.GetPixel(0,269).A==0&&b.GetPixel(319,269).A==0,label+" walk clear corners");
        }
        foreach(Bitmap b in PetFrames.GetHatFrames(type,HatSurfaceKind.Equip))
        {
            Check(b.Width==HatState.SourceWidth&&b.Height==HatState.SourceHeight,label+" equip dim 320x270");
            Check(b.GetPixel(0,0).A==0&&b.GetPixel(319,0).A==0,label+" equip clear top corners");
        }
        foreach(Bitmap b in PetFrames.GetHatFrames(type,HatSurfaceKind.Unequip))
        {
            Check(b.Width==HatState.SourceWidth&&b.Height==HatState.SourceHeight,label+" unequip dim 320x270");
            Check(b.GetPixel(0,0).A==0&&b.GetPixel(319,0).A==0,label+" unequip clear top corners");
        }
        foreach(Bitmap b in PetFrames.GetHatFrames(type,HatSurfaceKind.Throw))
        {
            Check(b.Width==HatState.SourceWidth&&b.Height==HatState.SourceHeight,label+" throw dim 320x270");
            Check(b.GetPixel(0,0).A==0&&b.GetPixel(319,0).A==0&&b.GetPixel(0,269).A==0&&b.GetPixel(319,269).A==0,label+" throw clear corners");
        }
    }

    static void TestHatAssetsAndCache()
    {
        int before=GetGuiResources(Process.GetCurrentProcess().Handle,0);
        try
        {
            CheckHatPack(HatType.Cowboy,"cowboy");
            CheckHatPack(HatType.Santa,"santa");

            foreach(int w in new int[]{132,176,242})
            {
                Native.Surface cWalkL=PetRenderCache.GetHat(w,0,HatType.Cowboy,HatSurfaceKind.Walk,false);
                Native.Surface cWalkR=PetRenderCache.GetHat(w,0,HatType.Cowboy,HatSurfaceKind.Walk,true);
                Native.Surface cEquip=PetRenderCache.GetHat(w,11,HatType.Cowboy,HatSurfaceKind.Equip,false);
                Native.Surface cUnequip=PetRenderCache.GetHat(w,6,HatType.Cowboy,HatSurfaceKind.Unequip,true);
                Native.Surface cThrowL=PetRenderCache.GetHat(w,40,HatType.Cowboy,HatSurfaceKind.Throw,false);
                Native.Surface cThrowR=PetRenderCache.GetHat(w,40,HatType.Cowboy,HatSurfaceKind.Throw,true);

                Native.Surface sWalkL=PetRenderCache.GetHat(w,0,HatType.Santa,HatSurfaceKind.Walk,false);
                Native.Surface sWalkR=PetRenderCache.GetHat(w,0,HatType.Santa,HatSurfaceKind.Walk,true);
                Native.Surface sEquip=PetRenderCache.GetHat(w,11,HatType.Santa,HatSurfaceKind.Equip,false);
                Native.Surface sUnequip=PetRenderCache.GetHat(w,6,HatType.Santa,HatSurfaceKind.Unequip,true);
                Native.Surface sThrowL=PetRenderCache.GetHat(w,40,HatType.Santa,HatSurfaceKind.Throw,false);
                Native.Surface sThrowR=PetRenderCache.GetHat(w,40,HatType.Santa,HatSurfaceKind.Throw,true);

                Check(cWalkL.Width==HatState.SurfaceWidth(w)&&cWalkL.Height==HatState.SurfaceHeight(w),"cowboy surface size");
                Check(sWalkL.Width==HatState.SurfaceWidth(w)&&sWalkL.Height==HatState.SurfaceHeight(w),"santa surface size");
                Check(Object.ReferenceEquals(cWalkL,PetRenderCache.GetHat(w,0,HatSurfaceKind.Walk,false)),"cowboy compat reuse");
                Check(Object.ReferenceEquals(sWalkL,PetRenderCache.GetHat(w,0,HatType.Santa,HatSurfaceKind.Walk,false)),"santa cache reuse");
                Check(!Object.ReferenceEquals(cWalkL,cWalkR),"cowboy left/right distinct");
                Check(!Object.ReferenceEquals(sWalkL,sWalkR),"santa left/right distinct");
                Check(!Object.ReferenceEquals(cWalkL,sWalkL),"cowboy/santa walk distinct");
                Check(!Object.ReferenceEquals(cEquip,sEquip),"cowboy/santa equip distinct");
                Check(!Object.ReferenceEquals(cUnequip,sUnequip),"cowboy/santa unequip distinct");
                Check(!Object.ReferenceEquals(cThrowL,sThrowL),"cowboy/santa throw distinct");
                Check(Object.ReferenceEquals(cThrowL,cThrowR),"cowboy throw shares unmirrored rotation");
                Check(Object.ReferenceEquals(sThrowL,sThrowR),"santa throw shares unmirrored rotation");
                Check(!Object.ReferenceEquals(cWalkL,cEquip)&&!Object.ReferenceEquals(cWalkL,cUnequip)&&!Object.ReferenceEquals(cWalkL,cThrowL),"cowboy kind distinct");
                Check(!Object.ReferenceEquals(sWalkL,sEquip)&&!Object.ReferenceEquals(sWalkL,sUnequip)&&!Object.ReferenceEquals(sWalkL,sThrowL),"santa kind distinct");

                // Ensure no collision with base Get() cache key
                Native.Surface sBase=PetRenderCache.Get(w,0,false,false);
                Check(sBase.Width==w&&!Object.ReferenceEquals(sBase,cWalkL)&&!Object.ReferenceEquals(sBase,sWalkL),"no base key collision");
            }

            Check(PetRenderCache.Bytes<=64L*1024*1024&&PetRenderCache.Count<=512,"cache bounded");
            PetRenderCache.Release();Check(PetRenderCache.Count==0&&PetRenderCache.Bytes==0,"release zero");
            PetFrames.Release();GC.Collect();GC.WaitForPendingFinalizers();
            Check(GetGuiResources(Process.GetCurrentProcess().Handle,0)<=before+8,"GDI cleanup");
        }
        finally {PetRenderCache.Release();PetFrames.Release();}
    }

    static void Main()
    {
        TestSecretCode();
        TestHatState();
        TestHatAssetsAndCache();
        Console.WriteLine("PASS: SecretCode (plain/cowboy/santa), HatState multi-hat transitions, 406 hat frames (Cowboy+Santa 320x270), render cache & GDI cleanup");
    }
}
