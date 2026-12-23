using System.Runtime.InteropServices;
using System.Drawing.Imaging;
namespace InkBall;

// Label nearby patches of contrasting pixels once per selection. This never needs
// accessibility permission, network access or a list of other windows' contents.
sealed class BlockFinder
{
    readonly int cell,w,h,width,height;
    readonly int[,] map;
    readonly List<Rect> areas=[Rect.Empty];
    public BlockFinder(BitmapData data,int width,int height)
    {
        this.width=width;this.height=height;
        cell=Math.Max(4,(int)Math.Round(Dpi*6));
        w=(width+cell-1)/cell;h=(height+cell-1)/cell;
        map=new int[w,h];
        var row=new int[width];
        for(int y=1;y<height;y+=2)
        {
            Marshal.Copy(IntPtr.Add(data.Scan0,data.Stride*y),row,0,width);
            for(int x=1;x<width;x++)
            {
                int a=row[x],b=row[x-1];
                if(Math.Abs((a&255)-(b&255))+Math.Abs(((a>>8)&255)-((b>>8)&255))+Math.Abs(((a>>16)&255)-((b>>16)&255))>105)
                    map[x/cell,y/cell]=-1;
            }
        }
        for(int y=0;y<h;y++)
        for(int x=0;x<w;x++)
        {
            if(map[x,y]!=-1)continue;
            int id=areas.Count,x0=x,y0=y,x1=x,y1=y;
            var queue=new Queue<(int,int)>();queue.Enqueue((x,y));map[x,y]=id;
            while(queue.Count>0)
            {
                var (cx,cy)=queue.Dequeue();
                x0=Math.Min(x0,cx);y0=Math.Min(y0,cy);x1=Math.Max(x1,cx);y1=Math.Max(y1,cy);
                for(int j=Math.Max(0,cy-3);j<=Math.Min(h-1,cy+3);j++)
                {
                    int reach=Math.Abs(cy-j)<=1?5:2;
                    for(int i=Math.Max(0,cx-reach);i<=Math.Min(w-1,cx+reach);i++)
                    {
                        if(map[i,j]!=-1)continue;
                        map[i,j]=id;queue.Enqueue((i,j));
                    }
                }
            }
            int dx=x1-x0+1,dy=y1-y0+1;
            if(dx<2||dy<2||dx>140||dy>59){areas.Add(Rect.Empty);continue;}
            areas.Add(Rect.Intersect(new Rect(0,0,width/Dpi,height/Dpi),new Rect((x0-1)*cell/Dpi,(y0-1)*cell/Dpi,(dx+2)*cell/Dpi,(dy+2)*cell/Dpi)));
        }
    }
    public Rect Find(Point p)
    {
        int x=(int)(p.X*Dpi/cell),y=(int)(p.Y*Dpi/cell);
        int best=50;Rect found=Rect.Empty;
        for(int j=Math.Max(0,y-4);j<=Math.Min(h-1,y+4);j++)
        for(int i=Math.Max(0,x-6);i<=Math.Min(w-1,x+6);i++)
        {
            int d=(i-x)*(i-x)+2*(j-y)*(j-y);
            if(d>=best||map[i,j]==0||areas[map[i,j]].IsEmpty)continue;
            best=d;found=areas[map[i,j]];
        }
        return found;
    }
}
