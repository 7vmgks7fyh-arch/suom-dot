global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Input;
global using System.Windows.Media;
global using System.Windows.Media.Animation;
global using System.Windows.Media.Imaging;
global using System.Windows.Interop;
global using System.Windows.Threading;
global using static InkBall.Design;
using System.Windows.Media.Effects;
using System.Runtime.InteropServices;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using Shapes=System.Windows.Shapes;
using Forms=System.Windows.Forms;

namespace InkBall;
static class Design
{
    public const string Dark="#19191C",Muted="#767982",Soft="#F1F2F5",Blue="#2675EF",Line="#E6E7EA";
    public static Brush Ink(string col) { var b=(SolidColorBrush)new BrushConverter().ConvertFromString(col)!;b.Freeze();return b; }
    public static TextBlock LabelText(string s,double size=14,string color=Dark,bool bold=false)=>new()
    {Text=s,FontSize=size,Foreground=Ink(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
    public static Border Box(UIElement? child,double r=16,string bg="White",double pad=0)=>new(){Child=child,CornerRadius=new(r),Background=Ink(bg),Padding=new(pad)};
    public static DropShadowEffect Shadow(double depth=6,double blur=23,double opacity=.16)=>new(){Color=Color.FromRgb(19,26,40),Direction=270,ShadowDepth=depth,BlurRadius=blur,Opacity=opacity};
    public static StackPanel Row(params UIElement[] children) {var panel=new StackPanel{Orientation=Orientation.Horizontal};foreach(var x in children)panel.Children.Add(x);return panel;}
    public static Grid Columns(UIElement left,UIElement center,UIElement right)
    {
        var g=new Grid();
        foreach(var w in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})g.ColumnDefinitions.Add(new(){Width=w});
        int n=0;foreach(var x in new[]{left,center,right}){Grid.SetColumn(x,n++);g.Children.Add(x);}return g;
    }
    public static Shapes.Path Glyph(string key,string color=Dark,double size=16)
    {
        var path=key switch {
            "crop"=>"M2,9 V4 Q2,2 4,2 H9 M15,2 H20 Q22,2 22,4 V9 M22,15 V20 Q22,22 20,22 H15 M9,22 H4 Q2,22 2,20 V15 M8,12 H16 M12,8 V16",
            "send"=>"M12,21 V3 M4,11 L12,3 20,11",
            "close"=>"M5,5 L19,19 M5,19 L19,5",
            "plus"=>"M2,12 H22 M12,2 V22",
            "new"=>"M15,3 H6 Q3,3 3,6 V18 Q3,21 6,21 H18 Q21,21 21,18 V12 M20,2 L10,12 9,16 13,15 23,5 Z",
            "copy"=>"M8,8 H21 V22 H8 Z M3,16 V3 H15",
            "down"=>"M4,9 L12,17 20,9",
            "back"=>"M16,3 L7,12 16,21",
            "more"=>"M2,12 h0.15 M12,12 h0.15 M22,12 h0.15",
            "check"=>"M2,12 L9,19 22,5",
            "mic"=>"M12,3 Q8,3 8,7 V12 Q8,16 12,16 Q16,16 16,12 V7 Q16,3 12,3 M4,11 V12 Q4,20 12,20 Q20,20 20,12 V11 M12,20 V23 M8,23 H16",
            "stop"=>"M5,5 H19 V19 H5 Z",
            "speak"=>"M4,10 H8 L13,5 V19 L8,14 H4 Z M17,9 Q21,12 17,15 M19,6 Q26,12 19,18",
            _=>"M4,12 H20"
        };
        return new Shapes.Path{Data=Geometry.Parse(path),Stroke=Ink(color),StrokeThickness=key=="more"?3:1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=size,Height=key=="more"?3:key=="down"?size*.6:size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
    }
    public static Button Btn(object child,Action action,string tip="",double w=32,double h=32,string bg="Transparent")
    {
        var b=new Button{Content=child,Background=Ink(bg),MinHeight=h,Height=h,Padding=new Thickness(w==0?12:0,0, w==0?12:0,0),Cursor=Cursors.Hand,Focusable=false,FontSize=14};
        if(w>0)b.Width=w;
        if(tip!=""){b.ToolTip=tip;System.Windows.Automation.AutomationProperties.SetName(b,tip);ToolTipService.SetInitialShowDelay(b,440);}
        b.Click+=(_,_)=>action();return b;
    }
    public static void Theme(Application app)
    {
        app.Resources=(ResourceDictionary)System.Windows.Markup.XamlReader.Parse("""
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
        <Style TargetType="{x:Type Button}">
         <Setter Property="Template"><Setter.Value>
         <ControlTemplate TargetType="{x:Type Button}">
         <Grid><Border CornerRadius="20" Background="{TemplateBinding Background}"/>
         <Border x:Name="over" Background="Transparent" CornerRadius="20"/>
         <ContentPresenter Margin="{TemplateBinding Padding}" HorizontalAlignment="Center" VerticalAlignment="Center"/></Grid>
         <ControlTemplate.Triggers>
          <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="over" Property="Background" Value="#160080FF"/></Trigger>
          <Trigger Property="IsPressed" Value="True"><Setter TargetName="over" Property="Background" Value="#280068FF"/></Trigger>
          <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.45"/></Trigger>
         </ControlTemplate.Triggers>
         </ControlTemplate></Setter.Value></Setter>
        </Style>
        <Style TargetType="{x:Type ScrollBar}"><Setter Property="Width" Value="6"/><Setter Property="Template"><Setter.Value>
        <ControlTemplate TargetType="ScrollBar"><Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical"><Track.Thumb><Thumb>
        <Thumb.Template><ControlTemplate TargetType="Thumb"><Border Background="#380D1221" CornerRadius="3" Margin="1,0"/></ControlTemplate></Thumb.Template>
        </Thumb></Track.Thumb></Track></ControlTemplate>
        </Setter.Value></Setter></Style>
        </ResourceDictionary>
        """);
    }
    public static void Animate(Animatable target,DependencyProperty prop,double from,double to,int ms)
    {
        var a=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
        target.BeginAnimation(prop,a);
    }
    public static BitmapSource Bitmap(byte[] png)
    {
        using var m=new MemoryStream(png);var i=new BitmapImage();i.BeginInit();i.StreamSource=m;i.CacheOption=BitmapCacheOption.OnLoad;i.EndInit();i.Freeze();return i;
    }
    public static Image Picture(byte[] png,double maxw,double maxh)=>new(){Source=Bitmap(png),Stretch=Stretch.Uniform,MaxWidth=maxw,MaxHeight=maxh,StretchDirection=StretchDirection.DownOnly};
    static readonly List<WeakReference<Border>> Faces=new();
    static string style="Dot";
    static BitmapSource? custom;
    public static void SetSkin(Config cfg)
    {
        style=cfg.Skin;custom=null;
        if(style=="Custom")
        {
            try {custom=Bitmap(Convert.FromBase64String(cfg.Portrait));}
            catch {style=cfg.Skin="Dot";}
        }
        foreach(var item in Faces.ToArray())
            if(item.TryGetTarget(out var face))DrawFace(face);else Faces.Remove(item);
    }
    static void DrawFace(Border b)
    {
        double n=b.Width;
        bool white=style!="Black";
        var eyes=(Grid)b.Child;
        eyes.Children.Clear();
        b.CornerRadius=new(n);
        b.Background=white?Brushes.White:Brushes.Black;
        b.BorderBrush=Ink(white?"#23000000":"#38FFFFFF");b.BorderThickness=new(n>34?.85:.65);
        if(custom!=null)
        {
            b.Background=new ImageBrush(custom){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Center,AlignmentY=AlignmentY.Center};
            return;
        }
        var row=Row();row.HorizontalAlignment=HorizontalAlignment.Center;row.VerticalAlignment=VerticalAlignment.Center;
        if(style=="Dot")
        {
            b.CornerRadius=new(0);b.BorderThickness=new(0);b.Background=Dot.Paint;
            RenderOptions.SetBitmapScalingMode(b,BitmapScalingMode.HighQuality);
            row.RenderTransform=new TranslateTransform(0,-n*.103);
            for(int i=0;i<2;i++)
            {
                var eye=new Ellipse{Width=n*.094,Height=n*.148,Fill=Ink("#18181A"),Margin=new(n*.052,0,n*.052,0)};
                eye.RenderTransformOrigin=new(.5,.5);eye.RenderTransform=new RotateTransform(i==0?-7:4);
                if(n>=40)eye.Effect=new BlurEffect{Radius=.88};
                row.Children.Add(eye);
            }
            eyes.Children.Add(row);return;
        }
        for(int i=0;i<2;i++)row.Children.Add(new Rectangle{Width=n*(white?.136:.116),Height=n*(white?.157:.27),RadiusX=n*.08,RadiusY=n*.08,Fill=white?Ink("#202022"):Brushes.White,Margin=new(n*(white?.104:.093),0,n*(white?.104:.093),0)});
        eyes.Children.Add(row);
    }
    public static Border Face(double n=24)
    {
        var b=Box(new Grid(),n);b.Width=b.Height=n;b.VerticalAlignment=VerticalAlignment.Center;
        DrawFace(b);Faces.RemoveAll(item=>!item.TryGetTarget(out _));Faces.Add(new(b));return b;
    }
    public static readonly double Dpi=GetDpiForSystem()/96d;
    [DllImport("user32.dll")] static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr handle);
    public static Point Pointer {get{var p=Forms.Cursor.Position;return new Point(p.X/Dpi,p.Y/Dpi);}}
    public static Rect Desk(Point p)
    {
        var bounds=Forms.Screen.FromPoint(new((int)(p.X*Dpi),(int)(p.Y*Dpi))).WorkingArea;
        return new(bounds.X/Dpi,bounds.Y/Dpi,bounds.Width/Dpi,bounds.Height/Dpi);
    }
    public static double Fit(double v,double min,double max)=>Math.Max(min,Math.Min(max,v));
    public static void Drag(Window w,MouseButtonEventArgs e)
    {
        if(e.LeftButton==MouseButtonState.Pressed)try{w.DragMove();}catch(InvalidOperationException){}
    }
}
class FloatWindow:Window
{
    public FloatWindow()
    {
        AllowsTransparency=true;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
        Topmost=true;Background=Brushes.Transparent;FontFamily=new("Segoe UI, Microsoft YaHei UI");FontSize=14;Foreground=Ink(Dark);
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);WindowStartupLocation=WindowStartupLocation.Manual;Title="小黑球";
    }
    public void Raise()
    {
        if(!IsVisible)Show();
        Activate();SetForegroundWindow(new WindowInteropHelper(this).Handle);
    }
    public void Place(double x,double y,Rect work,int padding=0)
    {
        Left=Fit(x,work.Left-padding,work.Right-Width+padding);Top=Fit(y,work.Top-padding,work.Bottom-Height+padding);
    }
    public void Inset(Border b,int margin=24)
    {
        b.BorderBrush=Ink("#13000000");b.BorderThickness=new(1);b.Margin=new(margin);b.Effect=Shadow();Content=b;
    }
}
