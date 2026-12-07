using System;

internal sealed class SnowField
{
    internal const int CellWidth=4;
    internal const double MaxDriftHeight=76.0;
    const int MaxFlakes=96;
    const int MaxPuffs=180;

    struct Flake
    {
        internal bool Alive;
        internal double X,Y,Vy,Phase,Amp;
        internal int Size;
    }

    struct Puff
    {
        internal bool Alive;
        internal double X,Y,Vx,Vy,Life,MaxLife;
        internal int Size;
    }

    readonly Random rng;
    readonly Flake[] flakes=new Flake[MaxFlakes];
    readonly Puff[] puffs=new Puff[MaxPuffs];

    double[] heights=new double[0];
    double[] targets=new double[0];
    double[] compacted=new double[0];
    double[] scratch=new double[0];

    int width,height,columns;
    bool active;
    double elapsed,spawnAccum,growth;

    internal int Width {get {return width;}}
    internal int Height {get {return height;}}
    internal int Columns {get {return columns;}}
    internal bool Active {get {return active;}}
    internal double Growth {get {return growth;}}

    internal int ActiveFlakeCount
    {
        get
        {
            int c=0;
            for(int i=0;i<flakes.Length;i++)if(flakes[i].Alive)c++;
            return c;
        }
    }

    internal int ActivePuffCount
    {
        get
        {
            int c=0;
            for(int i=0;i<puffs.Length;i++)if(puffs[i].Alive)c++;
            return c;
        }
    }

    internal double MaxCurrentHeight
    {
        get
        {
            double m=0;
            for(int i=0;i<columns;i++)if(heights[i]>m)m=heights[i];
            return m;
        }
    }

    internal bool IsEmpty
    {
        get {return !active&&growth<=0.001&&MaxCurrentHeight<=0.25&&ActiveFlakeCount==0&&ActivePuffCount==0;}
    }

    internal SnowField(int seed)
    {
        rng=new Random(seed);
    }

    internal double GetHeightAtColumn(int col)
    {
        if(col<0||col>=columns)return 0;
        return heights[col];
    }

    internal double GetCompactedAtColumn(int col)
    {
        if(col<0||col>=columns)return 0;
        return compacted[col];
    }

    internal void Resize(int w,int h)
    {
        w=Math.Max(64,w);
        h=Math.Max(64,h);
        if(w==width&&h==height&&columns>0)return;
        width=w;
        height=h;
        columns=(w+CellWidth-1)/CellWidth;
        heights=new double[columns];
        targets=new double[columns];
        compacted=new double[columns];
        scratch=new double[columns];

        for(int i=0;i<columns;i++)
        {
            double u=i/(double)Math.Max(1,columns-1);
            // Natural rolling winter drifts (42..58 px tall above taskbar, deep enough to reach hedgehog belly)
            double hill=49.0
                +6.5*Math.Sin(u*Math.PI*3.4+0.6)
                +3.5*Math.Sin(u*Math.PI*8.2+1.9)
                +1.8*Math.Cos(u*Math.PI*17.0+0.3);
            targets[i]=Math.Max(34.0,Math.Min(64.0,hill));
            heights[i]=active?targets[i]*growth:0.0;
            compacted[i]=0.0;
        }
        for(int i=0;i<flakes.Length;i++)flakes[i].Alive=false;
        for(int i=0;i<puffs.Length;i++)puffs[i].Alive=false;
    }

    internal void SetActive(bool on)
    {
        if(active==on)return;
        active=on;
        if(on&&columns>0)
        {
            // Seed an initial batch of snowflakes already in flight so winter starts immediately
            for(int i=0;i<MaxFlakes/2;i++)
            {
                if(!flakes[i].Alive)
                {
                    SpawnFlakeAt(i,rng.NextDouble()*Math.Max(1,height-70));
                }
            }
            if(growth<0.35)
            {
                growth=0.35;
                for(int i=0;i<columns;i++)
                {
                    double seedH=targets[i]*growth;
                    if(heights[i]<seedH)heights[i]=seedH;
                }
            }
        }
    }

    void SpawnFlakeAt(int idx,double y)
    {
        flakes[idx].Alive=true;
        flakes[idx].X=rng.NextDouble()*width;
        flakes[idx].Y=y;
        flakes[idx].Vy=42.0+rng.NextDouble()*48.0;
        flakes[idx].Phase=rng.NextDouble()*Math.PI*2.0;
        flakes[idx].Amp=12.0+rng.NextDouble()*18.0;
        int r=rng.Next(10);
        flakes[idx].Size=r<5?2:(r<9?3:4);
    }

    void SpawnPuff(double x,double y,double vx,double vy,int size)
    {
        for(int i=0;i<puffs.Length;i++)
        {
            if(!puffs[i].Alive)
            {
                puffs[i].Alive=true;
                puffs[i].X=x;
                puffs[i].Y=y;
                puffs[i].Vx=vx;
                puffs[i].Vy=vy;
                puffs[i].Life=0;
                puffs[i].MaxLife=0.32+rng.NextDouble()*0.42;
                puffs[i].Size=size;
                return;
            }
        }
    }

    /// <summary>
    /// Press/carve snow columns overlapped by a hedgehog's lower body/paws,
    /// push displaced snow sideways into soft berms, and kick up snow powder puffs.
    /// Coordinates are local to the snow overlay area (0..Width, 0..Height).
    /// </summary>
    internal double Trample(double petLeft,double petTop,double petWidth,double petHeight,double vx,double vy,bool isThrown)
    {
        if(columns==0||(!active&&MaxCurrentHeight<=0.5))return 0;

        // Visible paws sit at ~85% of petHeight during walk, ~91% during splayed throw
        double pawY=petTop+petHeight*(isThrown?0.91:0.855);
        double clearanceFromBottom=height-pawY;
        if(clearanceFromBottom>MaxDriftHeight+12.0)return 0;

        // Footprint spans the central ~74% of the hedgehog's width (body + paws)
        double footLeft=petLeft+petWidth*0.13;
        double footRight=petLeft+petWidth*0.87;
        int cStart=Math.Max(0,(int)Math.Floor(footLeft/CellWidth));
        int cEnd=Math.Min(columns-1,(int)Math.Ceiling(footRight/CellWidth));
        if(cEnd<cStart)return 0;

        double centerX=(footLeft+footRight)*0.5;
        double halfW=Math.Max(CellWidth,(footRight-footLeft)*0.5);
        double speed=Math.Sqrt(vx*vx+vy*vy);
        double totalDisplaced=0;

        // Carve target height: press snow smoothly down to just under the hedgehog's paws (leave a ~6px packed floor)
        double baseTarget=Math.Max(6.0,clearanceFromBottom-6.0);
        if(isThrown)baseTarget=Math.Max(4.0,clearanceFromBottom-10.0);

        double leftBermMass=0,rightBermMass=0;
        for(int c=cStart;c<=cEnd;c++)
        {
            double cx=c*CellWidth+CellWidth*0.5;
            double norm=Math.Abs(cx-centerX)/halfW;
            if(norm>1.0)continue;
            // Smooth rounded trough profile: deepest under center paws, softer near outer edges
            double edgeLift=norm*norm*11.0;
            double desired=baseTarget+edgeLift;
            if(heights[c]>desired)
            {
                double diff=heights[c]-desired;
                // Instant squash under paws, deeper/faster when moving fast or thrown
                double pressFrac=isThrown?0.92:0.78;
                double delta=diff*pressFrac;
                heights[c]-=delta;
                compacted[c]=Math.Min(1.0,compacted[c]+0.35+delta*0.035);
                totalDisplaced+=delta;
                if(cx<centerX)leftBermMass+=delta*0.26;
                else rightBermMass+=delta*0.26;
            }
            else if(heights[c]>=baseTarget-6.0&&speed>15.0)
            {
                // Walking along an already-trampled trench keeps the snow packed
                compacted[c]=Math.Min(1.0,compacted[c]+0.06);
            }
        }

        // Push displaced snow up onto soft berms flanking the left and right edges of the hedgehog
        if(leftBermMass>0.1)DistributeBerm(cStart-1,-1,leftBermMass);
        if(rightBermMass>0.1)DistributeBerm(cEnd+1,1,rightBermMass);

        // Kick up flying snow powder puffs when carving fresh snow or sliding fast across snow
        if(totalDisplaced>1.5||(speed>180.0&&clearanceFromBottom<45.0))
        {
            int puffCount=(int)Math.Min(12,Math.Floor(totalDisplaced/5.5)+(speed>250.0?Math.Min(6,(int)(speed/420.0)):0));
            if(puffCount==0&&totalDisplaced>2.0&&rng.NextDouble()<0.55)puffCount=1;
            double surfY=Math.Max(4.0,Math.Min(height-4.0,pawY-2.0));
            for(int i=0;i<puffCount;i++)
            {
                double px=footLeft+rng.NextDouble()*(footRight-footLeft);
                double spreadVx=(rng.NextDouble()-0.5)*(110.0+Math.Min(260.0,speed*0.22));
                double kickVx=-vx*0.18+spreadVx;
                double kickVy=-(65.0+rng.NextDouble()*(95.0+Math.Min(200.0,speed*0.12)));
                int sz=rng.Next(10)<5?2:(rng.Next(10)<8?3:4);
                SpawnPuff(px,surfY,kickVx,kickVy,sz);
            }
        }

        return totalDisplaced;
    }

    void DistributeBerm(int startCol,int dir,double mass)
    {
        double[] weights=new double[]{0.18,0.16,0.14,0.12,0.10,0.09,0.08,0.07,0.06};
        for(int k=0;k<weights.Length;k++)
        {
            int col=startCol+dir*k;
            if(col<0||col>=columns)break;
            heights[col]=Math.Min(MaxDriftHeight,heights[col]+mass*weights[k]);
            // Freshly pushed berm powder looks fluffy again
            compacted[col]=Math.Max(0.0,compacted[col]-0.16*weights[k]);
        }
    }

    internal void Step(double dt)
    {
        if(columns==0||dt<=0||Double.IsNaN(dt)||Double.IsInfinity(dt))return;
        dt=Math.Min(0.1,dt);
        elapsed+=dt;

        if(active)
        {
            // Smooth 1.4-second initial winter blanket rise
            if(growth<1.0)
            {
                double prevG=growth;
                growth=Math.Min(1.0,growth+dt*0.72);
                double stepG=growth-prevG;
                for(int i=0;i<columns;i++)
                {
                    if(heights[i]<targets[i]*growth)
                        heights[i]=Math.Min(targets[i],heights[i]+targets[i]*stepG*1.15);
                }
            }
            else
            {
                // Very slow ambient snowfall refill so trampled tracks stay visible ~25-40s then gradually recover
                double refill=dt*0.85;
                for(int i=0;i<columns;i++)
                {
                    if(heights[i]<targets[i])
                    {
                        heights[i]=Math.Min(targets[i],heights[i]+refill);
                        compacted[i]=Math.Max(0.0,compacted[i]-dt*0.032);
                    }
                    else if(heights[i]>targets[i]+2.0)
                    {
                        // Tall pushed-up berms slowly settle back over time
                        heights[i]=Math.Max(targets[i],heights[i]-dt*0.45);
                    }
                }
            }

            // Spawn falling snowflakes
            spawnAccum+=dt*28.0;
            while(spawnAccum>=1.0)
            {
                spawnAccum-=1.0;
                for(int i=0;i<flakes.Length;i++)
                {
                    if(!flakes[i].Alive) {SpawnFlakeAt(i,-4.0);break;}
                }
            }
        }
        else
        {
            // Smooth melt when switched back to Plain or Cowboy
            growth=Math.Max(0.0,growth-dt*0.85);
            double meltRate=dt*46.0;
            for(int i=0;i<columns;i++)
            {
                heights[i]=Math.Max(0.0,heights[i]-meltRate);
                compacted[i]=Math.Max(0.0,compacted[i]-dt*0.8);
            }
        }

        // Gentle angle-of-repose relaxation so snow trenches and berms have natural fluffy slopes (no sharp spikes)
        if(columns>2)
        {
            double maxSlope=2.6;
            double relax=Math.Min(0.42,dt*10.0);
            for(int pass=0;pass<2;pass++)
            {
                Array.Copy(heights,scratch,columns);
                for(int i=1;i<columns-1;i++)
                {
                    double avg=0.5*(scratch[i-1]+scratch[i+1]);
                    double dL=scratch[i]-scratch[i-1],dR=scratch[i]-scratch[i+1];
                    if(Math.Abs(dL)>maxSlope||Math.Abs(dR)>maxSlope)
                        heights[i]=scratch[i]+(avg-scratch[i])*relax;
                }
            }
        }

        // Update falling snowflakes
        for(int i=0;i<flakes.Length;i++)
        {
            if(!flakes[i].Alive)continue;
            flakes[i].Y+=flakes[i].Vy*dt;
            flakes[i].X+=Math.Sin(elapsed*1.6+flakes[i].Phase)*flakes[i].Amp*dt;
            if(flakes[i].X<0)flakes[i].X+=width;
            else if(flakes[i].X>=width)flakes[i].X-=width;

            int col=Math.Max(0,Math.Min(columns-1,(int)(flakes[i].X/CellWidth)));
            double surfaceY=height-heights[col];
            if(flakes[i].Y>=surfaceY)
            {
                if(active&&heights[col]<targets[col]+4.0)
                {
                    heights[col]=Math.Min(MaxDriftHeight,heights[col]+0.38);
                    compacted[col]=Math.Max(0.0,compacted[col]-0.05);
                }
                if(active)SpawnFlakeAt(i,-4.0);
                else flakes[i].Alive=false;
            }
        }

        // Update kicked-up snow powder puffs
        for(int i=0;i<puffs.Length;i++)
        {
            if(!puffs[i].Alive)continue;
            puffs[i].Life+=dt;
            if(puffs[i].Life>=puffs[i].MaxLife) {puffs[i].Alive=false;continue;}
            puffs[i].Vy+=480.0*dt;
            puffs[i].Vx*=Math.Exp(-2.2*dt);
            puffs[i].X+=puffs[i].Vx*dt;
            puffs[i].Y+=puffs[i].Vy*dt;
            if(puffs[i].X<0||puffs[i].X>=width||puffs[i].Y>=height)
                puffs[i].Alive=false;
        }
    }

    static int PackPremul(int a,int r,int g,int b)
    {
        if(a<=0)return 0;
        if(a>255)a=255;
        int pr=(r*a+127)/255;
        int pg=(g*a+127)/255;
        int pb=(b*a+127)/255;
        return (a<<24)|(pr<<16)|(pg<<8)|pb;
    }

    static int BlendPremulOver(int dst,int src)
    {
        if(dst==0)return src;
        int sa=(src>>24)&255;
        if(sa>=255)return src;
        if(sa<=0)return dst;
        int inv=255-sa;
        int da=(dst>>24)&255,dr=(dst>>16)&255,dg=(dst>>8)&255,db=dst&255;
        int sr=(src>>16)&255,sg=(src>>8)&255,sb=src&255;
        int oa=sa+(da*inv+127)/255;
        int or_=sr+(dr*inv+127)/255;
        int og=sg+(dg*inv+127)/255;
        int ob=sb+(db*inv+127)/255;
        if(oa>255)oa=255;
        if(or_>oa)or_=oa;
        if(og>oa)og=oa;
        if(ob>oa)ob=oa;
        return (oa<<24)|(or_<<16)|(og<<8)|ob;
    }

    internal void RenderPremultipliedBgra(int[] pixels)
    {
        if(pixels==null||pixels.Length<width*height)return;
        Array.Clear(pixels,0,width*height);

        // 1. Falling snowflakes (crisp voxel squares with subtle cool rim so readable on both dark & white desktops)
        int flakeWhite=PackPremul(238,244,250,255);
        int flakeRim=PackPremul(155,172,204,232);
        for(int i=0;i<flakes.Length;i++)
        {
            if(!flakes[i].Alive)continue;
            int fx=(int)flakes[i].X,fy=(int)flakes[i].Y,sz=flakes[i].Size;
            for(int dy=0;dy<sz;dy++)
            {
                int py=fy+dy;if(py<0||py>=height)continue;
                int row=py*width;
                for(int dx=0;dx<sz;dx++)
                {
                    int px=fx+dx;if(px<0||px>=width)continue;
                    bool edge=sz>=3&&(dx==0||dy==0||dx==sz-1||dy==sz-1);
                    pixels[row+px]=edge?flakeRim:flakeWhite;
                }
            }
        }

        // 2. Bottom snowdrift blanket (layered Minecraft-style snow columns with compacted-track shading)
        int cRimUntouched=PackPremul(195,174,202,228);
        int cRimPacked=PackPremul(230,132,172,212);
        int cTopFresh=PackPremul(248,252,254,255);
        int cTopPacked=PackPremul(242,196,222,246);
        int cMidLight=PackPremul(240,236,245,253);
        int cMidAlt=PackPremul(238,224,237,250);
        int cMidPacked=PackPremul(236,176,206,236);
        int cDeepLight=PackPremul(235,208,226,244);
        int cDeepAlt=PackPremul(235,196,216,238);

        for(int c=0;c<columns;c++)
        {
            int hPx=(int)Math.Round(heights[c]);
            if(hPx<=0)continue;
            int yTop=Math.Max(0,height-hPx);
            int x0=c*CellWidth;
            int x1=Math.Min(width,x0+CellWidth);
            double comp=compacted[c];
            bool packed=comp>0.22;

            for(int y=yTop;y<height;y++)
            {
                int depth=y-yTop;
                int colVal;
                if(depth==0)
                {
                    colVal=packed?cRimPacked:cRimUntouched;
                }
                else if(depth<=5)
                {
                    colVal=packed?cTopPacked:cTopFresh;
                }
                else if(depth<=16)
                {
                    bool dither=((c+(y/4))&1)==0;
                    colVal=packed?cMidPacked:(dither?cMidLight:cMidAlt);
                }
                else
                {
                    bool dither=((c+(y/4))&1)==0;
                    colVal=dither?cDeepLight:cDeepAlt;
                }
                int row=y*width;
                for(int x=x0;x<x1;x++)pixels[row+x]=colVal;
            }
        }

        // 3. Kicked-up snow powder puffs (SrcOver blended cleanly over both empty space and white snowdrifts)
        for(int i=0;i<puffs.Length;i++)
        {
            if(!puffs[i].Alive)continue;
            double remain=1.0-puffs[i].Life/puffs[i].MaxLife;
            int a=(int)(remain*242.0);
            if(a<=12)continue;
            int colPuff=PackPremul(a,246,251,255);
            int px0=(int)puffs[i].X,py0=(int)puffs[i].Y,sz=puffs[i].Size;
            for(int dy=0;dy<sz;dy++)
            {
                int py=py0+dy;if(py<0||py>=height)continue;
                int row=py*width;
                for(int dx=0;dx<sz;dx++)
                {
                    int px=px0+dx;if(px<0||px>=width)continue;
                    pixels[row+px]=BlendPremulOver(pixels[row+px],colPuff);
                }
            }
        }
    }
}
