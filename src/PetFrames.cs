using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;

internal static class PetFrames
{
    sealed class HatPack
    {
        internal List<Bitmap> Walk,Equip,Unequip,Throw;
        internal void Dispose()
        {
            DisposeList(ref Walk);DisposeList(ref Equip);DisposeList(ref Unequip);DisposeList(ref Throw);
        }
    }

    static List<Bitmap> frames,throwFrames;
    static HatPack cowboyPack,santaPack;

    internal static List<Bitmap> ThrowFrames {get {if(throwFrames==null)throwFrames=LoadThrow();return throwFrames;}}
    internal static List<Bitmap> HatWalkFrames {get {return Cowboy.Walk;}}
    internal static List<Bitmap> HatEquipFrames {get {return Cowboy.Equip;}}
    internal static List<Bitmap> HatUnequipFrames {get {return Cowboy.Unequip;}}
    internal static List<Bitmap> HatThrowFrames {get {return Cowboy.Throw;}}

    internal static List<Bitmap> SantaWalkFrames {get {return Santa.Walk;}}
    internal static List<Bitmap> SantaEquipFrames {get {return Santa.Equip;}}
    internal static List<Bitmap> SantaUnequipFrames {get {return Santa.Unequip;}}
    internal static List<Bitmap> SantaThrowFrames {get {return Santa.Throw;}}

    static HatPack Cowboy {get {if(cowboyPack==null)cowboyPack=LoadHatPack("HatFrames");return cowboyPack;}}
    static HatPack Santa {get {if(santaPack==null)santaPack=LoadHatPack("SantaFrames");return santaPack;}}

    internal static List<Bitmap> GetHatFrames(HatType type,HatSurfaceKind kind)
    {
        HatPack pack=type==HatType.Santa?Santa:Cowboy;
        if(kind==HatSurfaceKind.Throw)return pack.Throw;
        if(kind==HatSurfaceKind.Equip)return pack.Equip;
        if(kind==HatSurfaceKind.Unequip)return pack.Unequip;
        return pack.Walk;
    }

    static List<Bitmap> LoadThrow()
    {
        List<Bitmap> loaded=new List<Bitmap>();
        try {
            using(Stream resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("ThrowFrames"))
            using(ZipArchive zip=new ZipArchive(resource,ZipArchiveMode.Read))
            {
                List<ZipArchiveEntry> entries=new List<ZipArchiveEntry>(zip.Entries);
                entries.Sort(delegate(ZipArchiveEntry a,ZipArchiveEntry b) {return String.CompareOrdinal(a.FullName,b.FullName);});
                foreach(ZipArchiveEntry entry in entries)using(Stream stream=entry.Open())using(Bitmap bitmap=new Bitmap(stream))loaded.Add(new Bitmap(bitmap));
            }
            if(loaded.Count!=78)throw new InvalidDataException("Expected78 throw frames");return loaded;
        } catch {foreach(Bitmap frame in loaded)frame.Dispose();throw;}
    }

    static HatPack LoadHatPack(string resourceName)
    {
        List<Bitmap> walk=new List<Bitmap>(),equip=new List<Bitmap>(),unequip=new List<Bitmap>(),throwList=new List<Bitmap>();
        try
        {
            using(Stream resource=Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if(resource==null)throw new InvalidDataException("Missing "+resourceName+" resource");
                using(ZipArchive zip=new ZipArchive(resource,ZipArchiveMode.Read))
                {
                    List<ZipArchiveEntry> entries=new List<ZipArchiveEntry>(zip.Entries);
                    entries.Sort(delegate(ZipArchiveEntry a,ZipArchiveEntry b)
                    {
                        return String.CompareOrdinal(a.FullName.Replace('\\','/'),b.FullName.Replace('\\','/'));
                    });
                    foreach(ZipArchiveEntry entry in entries)
                    {
                        string name=entry.FullName.Replace('\\','/');
                        if(!name.EndsWith(".png",StringComparison.OrdinalIgnoreCase))continue;
                        using(Stream stream=entry.Open())using(Bitmap bitmap=new Bitmap(stream))
                        {
                            if(name.StartsWith("walk/",StringComparison.OrdinalIgnoreCase))walk.Add(new Bitmap(bitmap));
                            else if(name.StartsWith("equip/",StringComparison.OrdinalIgnoreCase))equip.Add(new Bitmap(bitmap));
                            else if(name.StartsWith("unequip/",StringComparison.OrdinalIgnoreCase))unequip.Add(new Bitmap(bitmap));
                            else if(name.StartsWith("throw/",StringComparison.OrdinalIgnoreCase))throwList.Add(new Bitmap(bitmap));
                        }
                    }
                }
            }
            if(walk.Count!=75)throw new InvalidDataException(resourceName+": expected 75 walk frames, got "+walk.Count);
            if(equip.Count!=HatState.EquipFrameCount)throw new InvalidDataException(resourceName+": expected "+HatState.EquipFrameCount+" equip frames, got "+equip.Count);
            if(unequip.Count!=HatState.UnequipFrameCount)throw new InvalidDataException(resourceName+": expected "+HatState.UnequipFrameCount+" unequip frames, got "+unequip.Count);
            if(throwList.Count!=78)throw new InvalidDataException(resourceName+": expected 78 throw frames, got "+throwList.Count);
            return new HatPack {Walk=walk,Equip=equip,Unequip=unequip,Throw=throwList};
        }
        catch
        {
            DisposeList(ref walk);DisposeList(ref equip);DisposeList(ref unequip);DisposeList(ref throwList);
            throw;
        }
    }

    internal static List<Bitmap> Frames
    {
        get
        {
            if(frames!=null)return frames;
            List<Bitmap> loaded=new List<Bitmap>();
            try
            {
                using(Stream resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("HedgehogFrames"))
                using(ZipArchive zip=new ZipArchive(resource,ZipArchiveMode.Read))
                {
                    List<ZipArchiveEntry> entries=new List<ZipArchiveEntry>(zip.Entries);
                    entries.Sort(delegate(ZipArchiveEntry a,ZipArchiveEntry b) {return String.CompareOrdinal(a.FullName,b.FullName);});
                    foreach(ZipArchiveEntry entry in entries)
                    {
                        if(!entry.Name.EndsWith(".png",StringComparison.OrdinalIgnoreCase))continue;
                        using(Stream stream=entry.Open())using(Bitmap bitmap=new Bitmap(stream))loaded.Add(new Bitmap(bitmap));
                    }
                }
                if(loaded.Count!=75)throw new InvalidDataException("Expected75 animation frames");
                frames=loaded;return frames;
            }
            catch {foreach(Bitmap frame in loaded)frame.Dispose();throw;}
        }
    }

    static void DisposeList(ref List<Bitmap> list)
    {
        if(list!=null) {foreach(Bitmap frame in list)frame.Dispose();list=null;}
    }

    internal static void Release()
    {
        DisposeList(ref frames);
        DisposeList(ref throwFrames);
        if(cowboyPack!=null) {cowboyPack.Dispose();cowboyPack=null;}
        if(santaPack!=null) {santaPack.Dispose();santaPack=null;}
    }
}
