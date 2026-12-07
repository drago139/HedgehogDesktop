using System;

internal enum HatType
{
    None=0,
    Cowboy=1,
    Santa=2
}

internal enum HatMode
{
    None=0,
    Equipping=1,
    Wearing=2,
    Unequipping=3
}

internal enum HatSurfaceKind
{
    Walk=0,
    Equip=1,
    Unequip=2,
    Throw=3
}

internal sealed class HatState
{
    internal const int SourceWidth=320;
    internal const int SourceHeight=270;
    internal const int SourceOffsetX=50;
    internal const int SourceOffsetY=70;
    internal const int EquipFrameCount=34;
    internal const int UnequipFrameCount=16;
    internal const int AnimationFps=25;

    HatMode mode=HatMode.None;
    HatType activeType=HatType.None;
    double elapsed;

    internal HatMode Mode {get {return mode;}}
    internal HatType ActiveType {get {return activeType;}}
    internal bool IsAnimating {get {return mode==HatMode.Equipping||mode==HatMode.Unequipping;}}
    internal bool UsesHatSurface {get {return mode!=HatMode.None&&activeType!=HatType.None;}}
    internal HatType PersistedHat {get {return (mode==HatMode.Wearing||mode==HatMode.Equipping)?activeType:HatType.None;}}
    internal bool PersistedWearing {get {return PersistedHat!=HatType.None;}}

    internal static int SurfaceWidth(int petWidth) {return petWidth*SourceWidth/220;}
    internal static int SurfaceHeight(int petWidth) {return petWidth*SourceHeight/220;}
    internal static int OffsetX(int petWidth) {return petWidth*SourceOffsetX/220;}
    internal static int OffsetY(int petWidth) {return petWidth*SourceOffsetY/220;}

    internal int AnimationFrame
    {
        get
        {
            int count=mode==HatMode.Equipping?EquipFrameCount:(mode==HatMode.Unequipping?UnequipFrameCount:1);
            int idx=(int)Math.Floor(elapsed*AnimationFps+0.0000001);
            if(idx<0)return 0;
            if(idx>=count)return count-1;
            return idx;
        }
    }

    internal HatSurfaceKind SurfaceKind
    {
        get
        {
            if(mode==HatMode.Equipping)return HatSurfaceKind.Equip;
            if(mode==HatMode.Unequipping)return HatSurfaceKind.Unequip;
            return HatSurfaceKind.Walk;
        }
    }

    internal void RestoreHat(HatType type)
    {
        activeType=type;
        mode=type==HatType.None?HatMode.None:HatMode.Wearing;
        elapsed=0;
    }

    internal void RestoreWearing(bool wearing)
    {
        RestoreHat(wearing?HatType.Cowboy:HatType.None);
    }

    internal void ApplyHat(HatType target)
    {
        if(target==HatType.None)
        {
            if(mode==HatMode.Wearing||mode==HatMode.Equipping)
            {
                mode=HatMode.Unequipping;
                elapsed=0;
            }
            return;
        }
        activeType=target;
        mode=HatMode.Equipping;
        elapsed=0;
    }

    internal void TriggerToggle()
    {
        if(mode==HatMode.None||mode==HatMode.Unequipping) ApplyHat(HatType.Cowboy);
        else ApplyHat(HatType.None);
    }

    internal void SetTargetWearing(bool wearing)
    {
        ApplyHat(wearing?HatType.Cowboy:HatType.None);
    }

    internal void SnapOnThrow()
    {
        if(mode==HatMode.Equipping) {mode=HatMode.Wearing;elapsed=0;}
        else if(mode==HatMode.Unequipping) {mode=HatMode.None;activeType=HatType.None;elapsed=0;}
    }

    internal void Advance(double dt)
    {
        if(!IsAnimating||dt<=0||Double.IsNaN(dt)||Double.IsInfinity(dt))return;
        elapsed+=Math.Min(0.1,dt);
        int count=mode==HatMode.Equipping?EquipFrameCount:UnequipFrameCount;
        double duration=count/(double)AnimationFps;
        if(elapsed>=duration)
        {
            if(mode==HatMode.Equipping) mode=HatMode.Wearing;
            else {mode=HatMode.None;activeType=HatType.None;}
            elapsed=0;
        }
    }
}
