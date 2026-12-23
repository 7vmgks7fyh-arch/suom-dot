using Forms=System.Windows.Forms;
using Draw=System.Drawing;
using System.Windows.Shapes;
namespace InkBall;
record Snip(byte[] Data,Rect Area);

sealed class Selection:FloatWindow
{
    readonly Canvas layer=new();
    readonly Rectangle box=new(){Stroke=Ink(Blue),StrokeThickness=1.5,Fill=Ink("#322675EF"),RadiusX=3,RadiusY=3};
    readonly Border hint=Box(LabelText("单击选取  ·  拖动框选  ·  Esc 取消",13,"White",true),18,Blue,10);
    readonly System.Windows.Shapes.Path pointer=new(){Data=Geometry.Parse("M1,1 L23,8 12,12 8,23 Z"),Stroke=Brushes.White,StrokeThickness=1.6,Fill=Ink(Blue),StrokeLineJoin=PenLineJoin.Round};
    readonly BlockFinder blocks;
    Rect hover=Rect.Empty;
    readonly RectangleGeometry hole=new();
    readonly Draw.Bitmap raw;
    Point? origin;
    Snip? result;
    public Selection(Action<Snip?> done)
    {
        var bounds=Forms.SystemInformation.VirtualScreen;
        raw=new Draw.Bitmap(bounds.Width,bounds.Height,Draw.Imaging.PixelFormat.Format32bppRgb);
        using(var g=Draw.Graphics.FromImage(raw))
            g.CopyFromScreen(bounds.Left,bounds.Top,0,0,raw.Size);
        Left=bounds.Left/Dpi;Top=bounds.Top/Dpi;Width=bounds.Width/Dpi;Height=bounds.Height/Dpi;
        var data=raw.LockBits(new(0,0,raw.Width,raw.Height),Draw.Imaging.ImageLockMode.ReadOnly,raw.PixelFormat);
        var src=BitmapSource.Create(raw.Width,raw.Height,96*Dpi,96*Dpi,PixelFormats.Bgr32,null,data.Scan0,data.Stride*raw.Height,data.Stride);
        blocks=new BlockFinder(data,raw.Width,raw.Height);
        raw.UnlockBits(data);
        layer.Children.Add(new Image{Source=src,Width=Width,Height=Height,Stretch=Stretch.Fill});
        layer.Children.Add(new System.Windows.Shapes.Path{Data=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(0,0,Width,Height)),hole),Fill=Ink("#160A1632")});
        layer.Children.Add(box);box.Visibility=Visibility.Hidden;
        layer.Children.Add(hint);hint.Padding=new(13,6,13,7);hint.Effect=Shadow(2,9);
        layer.Children.Add(pointer);pointer.IsHitTestVisible=false;pointer.Effect=Shadow(1,4,.18);
        Content=layer;Cursor=Cursors.None;
        KeyDown+=(_,e)=>{if(e.Key==Key.Escape)Close();};
        MouseRightButtonDown+=(_,_)=>Close();
        MouseLeftButtonDown+=(_,e)=>{Move(e.GetPosition(layer));origin=e.GetPosition(layer);CaptureMouse();};
        MouseMove+=(_,e)=>Move(e.GetPosition(layer));
        Loaded+=(_,_)=>Move(Mouse.GetPosition(layer));
        MouseLeftButtonUp+=(_,e)=>{
            if(origin==null)return;
            var pt=e.GetPosition(layer);
            var rect=(pt-origin.Value).Length<5?hover:Region(pt);
            ReleaseMouseCapture();origin=null;
            if(rect.IsEmpty||rect.Width<6||rect.Height<6){Move(pt);return;}
            int x=(int)Math.Floor(rect.Left*Dpi),y=(int)Math.Floor(rect.Top*Dpi);
            int w=Math.Min(raw.Width-x,(int)Math.Ceiling(rect.Width*Dpi)),h=Math.Min(raw.Height-y,(int)Math.Ceiling(rect.Height*Dpi));
            using var crop=raw.Clone(new Draw.Rectangle(x,y,w,h),raw.PixelFormat);
            using var m=new MemoryStream();
            crop.Save(m,Draw.Imaging.ImageFormat.Png);
            result=new(m.ToArray(),new Rect(rect.Left+Left,rect.Top+Top,rect.Width,rect.Height));Close();
        };
        Closed+=(_,_)=>{raw.Dispose();done(result);};
    }
    Rect Region(Point pt)=>Rect.Intersect(new Rect(0,0,Width,Height),new Rect(origin!.Value,pt));
    void Move(Point p)
    {
        Canvas.SetLeft(pointer,p.X-1);Canvas.SetTop(pointer,p.Y-1);
        Canvas.SetLeft(hint,Fit(p.X+21,0,Width-hint.ActualWidth-4));Canvas.SetTop(hint,p.Y+55>Height?p.Y-43:p.Y+20);
        if(origin==null)hover=blocks.Find(p);
        bool drag=origin!=null && (p-origin.Value).Length>=5;
        var rect=drag?Region(p):hover;
        ((TextBlock)hint.Child).Text=drag?$"{Math.Round(rect.Width*Dpi)} × {Math.Round(rect.Height*Dpi)}    松开选取":hover.IsEmpty?"拖动框选  ·  Esc 取消":"单击选取  ·  拖动框选  ·  Esc 取消";
        if(rect.IsEmpty){hole.Rect=Rect.Empty;box.Visibility=Visibility.Hidden;return;}
        hole.Rect=rect;box.Visibility=Visibility.Visible;
        Canvas.SetLeft(box,rect.X);Canvas.SetTop(box,rect.Y);box.Width=rect.Width;box.Height=rect.Height;
    }
}
sealed class Highlight:FloatWindow
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int GetWindowLong(IntPtr hwnd,int index);
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int SetWindowLong(IntPtr hwnd,int index,int value);
    public Highlight(Rect area)
    {
        ShowActivated=false;Left=area.Left;Top=area.Top;Width=area.Width;Height=area.Height;
        Content=new Border{Background=Ink("#232982FF"),CornerRadius=new(3),BorderBrush=Ink(Blue),BorderThickness=new(1.2)};
        SourceInitialized+=(_,_)=>{var h=new WindowInteropHelper(this).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20|0x08000000);};
    }
}
