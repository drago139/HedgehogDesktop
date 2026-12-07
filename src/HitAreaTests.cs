using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
internal static class HitAreaTests
{
 static void Check(bool ok,string reason) {if(!ok)throw new Exception(reason);}
 static void CheckNoBodyHoles(Bitmap image,string path)
 {
  int w=image.Width,h=image.Height;
  bool[,] trans=new bool[h,w];
  bool[,] vis=new bool[h,w];
  for(int y=0;y<h;y++)for(int x=0;x<w;x++)trans[y,x]=image.GetPixel(x,y).A==0;
  Check(trans[0,0]&&trans[0,w-1]&&trans[h-1,0]&&trans[h-1,w-1],"clear corners: "+path);
  for(int x=0;x<w;x++)Check(trans[0,x]&&trans[h-1,x],"clear horizontal border: "+path);
  for(int y=0;y<h;y++)Check(trans[y,0]&&trans[y,w-1],"clear vertical border: "+path);
  Stack<int> stack=new Stack<int>();
  vis[0,0]=true;stack.Push(0);
  while(stack.Count>0)
  {
   int p=stack.Pop();int y=p/w,x=p%w;
   for(int dy=-1;dy<=1;dy++)
   {
    int ny=y+dy;if(ny<0||ny>=h)continue;
    for(int dx=-1;dx<=1;dx++)
    {
     if(dy==0&&dx==0)continue;
     int nx=x+dx;if(nx<0||nx>=w)continue;
     if(trans[ny,nx]&&!vis[ny,nx]) {vis[ny,nx]=true;stack.Push(ny*w+nx);}
    }
   }
  }
  int holes=0;
  for(int y=82;y<h;y++)for(int x=0;x<w;x++)if(trans[y,x]&&!vis[y,x])holes++;
  Check(holes==0,"no enclosed body/face holes ("+holes+" px): "+path);
 }
 static void Main()
 {
  foreach(int width in new int[]{132,176,242}) {
   int height=width*200/220;Check(PetHitArea.Contains(width,height,width/2,height/2),"center hit");
   Check(!PetHitArea.Contains(width,height,0,0)&&!PetHitArea.Contains(width,height,width-1,height-1),"corners pass through");
   RectangleF circle=PetHitArea.Circle(width,height);Check(circle.Width==circle.Height,"true circle");
   using(Bitmap image=new Bitmap(width,height,PixelFormat.Format32bppPArgb)) {
    PetHitArea.MakeClickable(image);Check(image.GetPixel(width/2,height/2).A>0,"transparent center remains clickable");
    Check(image.GetPixel(0,0).A==0,"outside untouched");Check(image.GetPixel(width/2,height/2).A<=1,"hit surface virtually invisible");
   }
  }
  string[] files=Directory.GetFiles("assets/throw","frame-*.png");Array.Sort(files,StringComparer.Ordinal);
  Check(files.Length==78,"throw frame count");
  HashSet<string> hashes=new HashSet<string>();
  foreach(string path in files)
  {
   using(SHA256 sha=SHA256.Create())hashes.Add(Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path))));
   using(Bitmap image=new Bitmap(path))
   {
    Check(image.Width==220&&image.Height==200,"220x200 throw frame: "+path);
    CheckNoBodyHoles(image,path);
    for(int y=112;y<=122;y++)for(int x=99;x<=116;x++)Check(image.GetPixel(x,y).A==255,"opaque core: "+path+" "+x+","+y);
   }
  }
  Check(hashes.Count==78,"all 78 throw frames distinct");
  // Verify intact dark nose/eye pixels on front-facing 3D throw frame (frame-070 ~ yaw -360 deg = front)
  using(Bitmap front=new Bitmap("assets/throw/frame-070.png"))
  {
   int darkFace=0;
   for(int y=110;y<=150;y++)for(int x=60;x<=160;x++)
   {
    Color c=front.GetPixel(x,y);
    if(c.A==255&&c.R<45&&c.G<45&&c.B<45)darkFace++;
   }
   Check(darkFace>=250,"intact dark eyes and nose on front throw frame (count="+darkFace+")");
  }
  Console.WriteLine("PASS: 78 distinct 3D throw frames, zero border clipping, zero body/face holes, intact eyes/nose");
  Console.WriteLine("PASS: circular hit geometry at 3 sizes, alpha1 hit surface, pass-through corners, 78 opaque sprite cores");
 }
}
