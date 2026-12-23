namespace InkBall;

// The silhouette is defined in a 52-unit local coordinate system. The highlight,
// rim lighting and eyes are generated independently of the desktop background.
static class Dot
{
    static readonly Lazy<ImageBrush> paint=new(MakeSurface);
    public static ImageBrush Paint=>paint.Value;
    static ImageBrush MakeSurface()
    {
        const string outline="M 10.6,10.3 C 12.2,3.3 16.2,0.15 21.2,0.2 C 26.5,0.1 28.3,4.45 32.1,4.55 C 37.9,2.0 44.35,5.15 46.05,10.9 C 48.1,16.6 45.3,18.4 47.3,22.3 C 50.9,26.6 52.6,31.1 49.95,35.7 C 47.8,40.3 42.7,39.5 41,42.1 C 39.45,48.7 35.15,51.6 30.25,51.4 C 25.1,51.6 23.2,47.55 19.8,46.95 C 13.5,48.5 7.2,46.45 5.5,40.3 C 3.55,35.9 6.2,33 4.13,29.7 C 0.32,25.6 -1,20.7 1.45,16.3 C 3.33,12.4 6.3,11.85 10.6,10.3 Z";
        var figure=Geometry.Parse(outline).GetFlattenedPathGeometry(.045,ToleranceType.Absolute).Figures[0];
        var vertices=new List<Point>{figure.StartPoint};
        foreach(var seg in figure.Segments)
        {
            if(seg is PolyLineSegment many)vertices.AddRange(many.Points);
            else if(seg is LineSegment line)vertices.Add(line.Point);
        }
        vertices.Add(vertices[0]);
        int size=256;
        byte[] rgba=new byte[size*size*4];
        static double Falloff(double d,double r)=>Math.Exp(-d*d/(2*r*r));
        static byte Channel(double v)=>(byte)Math.Clamp(Math.Round(v),0,255);
        for(int j=0;j<size;j++)
        for(int i=0;i<size;i++)
        {
            double x=(i+.5)*52/size,y=(j+.5)*52/size;
            bool inside=false;double distance2=double.MaxValue;
            for(int k=1;k<vertices.Count;k++)
            {
                var a=vertices[k-1];var b=vertices[k];
                var dx=b.X-a.X;var dy=b.Y-a.Y;
                if((a.Y>y)!=(b.Y>y) && x<a.X+dx*(y-a.Y)/dy)inside=!inside;
                double len=dx*dx+dy*dy;if(len<1e-9)continue;
                double t=Math.Clamp(((x-a.X)*dx+(y-a.Y)*dy)/len,0,1);
                var px=a.X+t*dx-x;var py=a.Y+t*dy-y;
                distance2=Math.Min(distance2,px*px+py*py);
            }
            double d=Math.Sqrt(distance2)*(inside?1:-1);
            double alpha=Math.Clamp(.5+d*1.06,0,1);
            if(alpha<=0)continue;
            double glow=12*Falloff(x-11,6)*Falloff(y-10,7);
            double spot=19*Falloff(x-14+.44*(y-9),1.9)*Falloff(y-9,3.9)+14*Falloff(x-9+.9*(y-14),2.25)*Falloff(y-14,1.5);
            double shade= (x+y-49)*.096;
            double rim=Math.Exp(-Math.Max(d,0)/4.6)*Math.Clamp(17+(x+y-49)*.34,7,31);
            double lum=glow+spot;
            int index=(j*size+i)*4;
            rgba[index]=Channel(250-shade*.38-rim*.58+lum*.45);
            rgba[index+1]=Channel(238-shade*.78-rim*.84+lum*.92);
            rgba[index+2]=Channel(235-shade-rim+lum);
            rgba[index+3]=Channel(255*alpha);
        }
        var surface=BitmapSource.Create(size,size,96,96,PixelFormats.Bgra32,null,rgba,size*4);
        surface.Freeze();var brush=new ImageBrush(surface);brush.Freeze();return brush;
    }
}
