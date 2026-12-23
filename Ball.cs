using Forms=System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace InkBall;
sealed class Ball:FloatWindow
{
    [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,uint mods,int key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")]static extern IntPtr FindWindow(string? cls,string title);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    const string WindowId="小黑球 · InkBall 1.0";
    const int Wake=0x8123;
    readonly Forms.NotifyIcon tray;
    readonly DispatcherTimer frame=new(){Interval=TimeSpan.FromMilliseconds(24)};
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly TranslateTransform look=new(),floatY=new();
    readonly ScaleTransform blink=new(),zoom=new();
    readonly RotateTransform tilt=new();
    readonly Config cfg;
    readonly Dictionary<string,Chat> chats=new();
    internal Profile Current=>cfg.Items[cfg.Index];
    internal Point Center=>new(Left+39,Top+39);
    Chat Chat=>chats.TryGetValue(Current.Id,out var c)?c:chats[Current.Id]=new Chat(this,Current);
    Selection? selection;
    AgentEditor? editor;
    bool selecting,dragged,hotChat,hotCapture,hotVoice,quitting;
    double nextBlink=2.2;
    Point? down;
    Point start;
    IntPtr handle;
    bool testing;
    [STAThread] public static void Main(string[] args)
    {
        bool test=false;
#if DEBUG
        test=args.Contains("--preview");
#endif
        using var single=new Mutex(true,@"Local\InkBall.App.V1"+(test?".Preview":""),out var first);
        if(!first){PostMessage(FindWindow(null,WindowId),Wake,IntPtr.Zero,IntPtr.Zero);return;}
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        Theme(app);
        try
        {
            var ball=new Ball(test?new():Config.Read(),test);
            app.MainWindow=ball;ball.Show();
#if DEBUG
            if(test)ball.Dispatcher.InvokeAsync(ball.Preview,DispatcherPriority.ApplicationIdle);
#endif
            app.Run();
        }
        catch(Exception e){MessageBox.Show(e.Message,"小黑球 · 启动失败");}
    }
    public Ball(Config c,bool test)
    {
        testing=test;if(!test){c.Discover();try{c.Save();}catch{}}cfg=c;Title=test?"InkBallPreview":WindowId;ShowActivated=false;
        Width=Height=78;
        Rect work=Desk(Pointer);
        if(c.X.HasValue && c.Y.HasValue)
        {
            var saved=new Point(c.X.Value+39,c.Y.Value+39);
            Place(saved.X-39,saved.Y-39,Desk(saved),9);
        }
        else Place(work.Right-116,work.Bottom-224,work);
        SetSkin(cfg);
        var face=Face(52);
        face.Effect=Shadow(2.7,6.5,.16);
        ((FrameworkElement)face.Child).RenderTransformOrigin=new(.5,.5);
        face.Child.RenderTransform=new TransformGroup{Children={blink,look}};
        face.RenderTransformOrigin=new(.5,.5);face.RenderTransform=new TransformGroup{Children={zoom,tilt,floatY}};
        Cursor=Cursors.Hand;face.ToolTip="单击提问  ·  右键选择 Agent  ·  拖动移位";
        ToolTipService.SetInitialShowDelay(face,850);Content=face;
        face.MouseEnter+=(_,_)=>Scale(1.085);face.MouseLeave+=(_,_)=>{if(down==null)Scale(1);};
        face.MouseLeftButtonDown+=(_,e)=>{down=Pointer;start=new(Left,Top);dragged=false;face.CaptureMouse();Scale(.93);e.Handled=true;};
        face.MouseMove+=(_,e)=>{
            if(down==null || e.LeftButton!=MouseButtonState.Pressed)return;
            var d=Pointer-down.Value;if(d.Length>4)dragged=true;
            if(dragged)Place(start.X+d.X,start.Y+d.Y,Desk(Pointer),9);
        };
        face.MouseLeftButtonUp+=(_,e)=>{
            if(down==null)return;down=null;face.ReleaseMouseCapture();Scale(1);
            if(!dragged)Open();else{cfg.X=Left;cfg.Y=Top;Save();}
        };
        face.LostMouseCapture+=(_,_)=>{down=null;Scale(1);};
        face.MouseRightButtonUp+=(_,_)=>Menu(face);
        frame.Tick+=(_,_)=>Tick();
        IsVisibleChanged+=(_,_)=>frame.IsEnabled=IsVisible;
        tray=new Forms.NotifyIcon{Text="小黑球 · "+ShortName(Current.Name),Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!),Visible=!test};
        tray.MouseClick+=(_,e)=>Dispatcher.InvokeAsync(()=>{if(e.Button==Forms.MouseButtons.Right)Menu(this);else Open();});
        SourceInitialized+=(_,_)=>{
            handle=new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle).AddHook(Hook);
            if(!testing){hotChat=RegisterHotKey(handle,1,0x4003,0x20);hotCapture=RegisterHotKey(handle,2,0x4003,0x53);hotVoice=RegisterHotKey(handle,3,0x4003,0x56);}
        };
        Closing+=(_,e)=>{if(!quitting){e.Cancel=true;Dispatcher.InvokeAsync(Quit);}};
        SystemEventsInit();
    }
    static string ShortName(string n)=>n.Length>22?n[..22]:n;
    void SystemEventsInit()
    {
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=(_,_)=>Dispatcher.InvokeAsync(()=>Place(Left,Top,Desk(Center),9));
    }
    void Scale(double value){Animate(zoom,ScaleTransform.ScaleXProperty,zoom.ScaleX,value,145);Animate(zoom,ScaleTransform.ScaleYProperty,zoom.ScaleY,value,145);}
    void Tick()
    {
        double t=clock.Elapsed.TotalSeconds;var d=Pointer-Center;
        var m=Math.Max(76,d.Length);bool busy=chats.TryGetValue(Current.Id,out var chat)&&chat.Busy;
        bool cloud=cfg.Skin=="Dot";
        look.X+=((busy?Math.Sin(t*4)*4:d.X/m*(cloud?4.3:5.2))-look.X)*.22;
        look.Y+=((busy?-2:d.Y/m*(cloud?3.85:4.9))-look.Y)*.22;
        tilt.Angle=cloud?look.X*.74+Math.Sin(t*1.72)*.88:0;
        blink.ScaleY=1-.9*Math.Max(0,1-Math.Abs(t-nextBlink)/.083);
        if(t>nextBlink+.1)nextBlink=t+Random.Shared.NextDouble()*3+2.8;
        floatY.Y=down!=null?0:busy?Math.Sin(t*5)*2.4:Math.Sin(t*1.8)*(cloud?1.6:.62);
    }
    IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled)
    {
        if(msg==Wake || msg==0x312)
        {
            handled=true;Dispatcher.InvokeAsync(()=>{if(w.ToInt32()==2)Capture();else if(w.ToInt32()==3)Chat.VoiceToggle();else Open();});
        }
        return IntPtr.Zero;
    }
    public void Open()
    {
        if(selecting)return;
        if(editor!=null){editor.Raise();return;}
        Hide();Chat.Open();
    }
    public void Fold()
    {
        if(quitting)return;
        Chat.Stow();Show();Scale(1);
    }
    public async void Capture()
    {
        if(selecting||editor!=null)return;
        if(Chat.Busy){Open();return;}
        bool was=Chat.IsVisible;
        selecting=true;Chat.Stow();Hide();
        try
        {
            await Task.Delay(165);
            if(quitting)return;
            selection=new Selection(s=>{
                selection=null;selecting=false;
                if(quitting)return;
                if(s!=null){Chat.Attach(s);Open();}
                else if(was)Open();else Fold();
            });
            selection.Raise();
        }
        catch(Exception ex){selecting=false;Fold();MessageBox.Show("无法框选屏幕。"+ex.Message,"小黑球");}
    }
    void Save(){if(testing)return;try{cfg.Save();}catch(Exception e){MessageBox.Show("设置未能保存。"+e.Message,"小黑球");}}
    void Skin(string skin)
    {
        if(skin=="File")
        {
            var picker=new Microsoft.Win32.OpenFileDialog{Title="选择头像",Filter="图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif"};
            if(picker.ShowDialog()!=true)return;
            try
            {
                using var stream=File.OpenRead(picker.FileName);
                var src=new BitmapImage();
                src.BeginInit();src.StreamSource=stream;src.DecodePixelWidth=384;src.CacheOption=BitmapCacheOption.OnLoad;src.EndInit();
                int side=Math.Min(src.PixelWidth,src.PixelHeight);
                var crop=new CroppedBitmap(src,new Int32Rect((src.PixelWidth-side)/2,(src.PixelHeight-side)/2,side,side));
                using var m=new MemoryStream();var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(crop));enc.Save(m);
                cfg.Portrait=Convert.ToBase64String(m.ToArray());
                skin="Custom";
            }
            catch(Exception e){MessageBox.Show("无法读取图片。"+e.Message,"小黑球");return;}
        }
        cfg.Skin=skin;SetSkin(cfg);Save();
    }
    void Choose(int index)
    {
        if(index!=cfg.Index)
        {
            if(Chat.Busy){Open();return;}
            var draft=Chat.TakeDraft();Chat.Stow();cfg.Index=index;
            Chat.RestoreDraft(draft);
            tray.Text="小黑球 · "+ShortName(Current.Name);Save();
        }
        Open();
    }
    void ChooseModel(string model)
    {
        if(Chat.Busy)return;
        Current.Model=model=="默认模型"?"":model;Save();Chat.RefreshHeader();Open();
    }
    void ChooseReasoning(string effort)
    {
        if(Chat.Busy)return;
        Current.Reasoning=effort;Save();Chat.RefreshHeader();Open();
    }
    void Edit(bool create)
    {
        if(editor!=null){editor.Raise();return;}
        if(Chat.Busy)return;
        var draft=Chat.TakeDraft();Chat.Stow();Hide();
        editor=new AgentEditor(create?new Profile{Kind=Driver.OpenAI}:Current.Copy(),!create&&cfg.Items.Count>1,Center);
        editor.Closed+=(_,_)=>{
            var form=editor;editor=null;if(quitting)return;
            if(form.Saved||form.Removed)
            {
                if(!create){Chat.DisposeChat();chats.Remove(Current.Id);}
                if(form.Removed){cfg.Items.RemoveAt(cfg.Index);cfg.Index=0;}
                else if(create){cfg.Items.Add(form.Profile);cfg.Index=cfg.Items.Count-1;}
                else cfg.Items[cfg.Index]=form.Profile;
                tray.Text="小黑球 · "+ShortName(Current.Name);Save();
            }
            Chat.RestoreDraft(draft);Open();
        };
        editor.Raise();
    }
    public void Menu(FrameworkElement source)
    {
        if(editor!=null){editor.Raise();return;}
        if(selecting)return;
        var menu=new ContextMenu{FontFamily=FontFamily,FontSize=14,Background=Brushes.White,BorderBrush=Ink(Line),Padding=new(4,6,4,6),MinWidth=230,
            PlacementTarget=source,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint};
        void Item(string name,Action go,bool enabled=true,bool active=false,string shortcut="")
        {
            var it=new MenuItem{Header=name.Replace("_","__"),IsEnabled=enabled,Padding=new(9,7,10,7),InputGestureText=shortcut};
            if(active)it.Icon=Glyph("check",Blue,13);
            it.Click+=(_,_)=>Dispatcher.InvokeAsync(go);menu.Items.Add(it);
        }
        Item("对话",Open,true,false,hotChat?"Ctrl+Alt+空格":"");
        Item("框选提问",Capture,!Chat.Busy,false,hotCapture?"Ctrl+Alt+S":"");
        Item("语音输入",()=>Chat.VoiceToggle(),!Chat.Busy,false,hotVoice?"Ctrl+Alt+V":"");
        menu.Items.Add(new Separator());
        for(int i=0;i<cfg.Items.Count;i++){int idx=i;Item(cfg.Items[idx].Name,()=>Choose(idx),!Chat.Busy,idx==cfg.Index);}
        Item("扫描本机命令行 Agent / Harness",()=>{cfg.Discover();Save();Open();},!Chat.Busy);
        Item("＋  添加 Agent",()=>Edit(true),!Chat.Busy);
        Item("配置 "+Current.Name,()=>Edit(false),!Chat.Busy);
        Item("检查当前 Agent",async ()=>{var result=await Agent.Check(Current);MessageBox.Show(this,result,"Agent 健康检查");},!Chat.Busy);
        Item("导出当前对话",()=>Chat.Export(),!Chat.Busy);
        var models=new MenuItem{Header="切换模型",Padding=new(9,7,10,7),IsEnabled=!Chat.Busy};
        foreach(var model in Agent.Models(Current))
        {
            var value=model;var item=new MenuItem{Header=value,Padding=new(8,7,9,7),IsChecked=(Current.Model==value)||(value=="默认模型"&&Current.Model=="")};
            item.Click+=(_,_)=>Dispatcher.InvokeAsync(()=>ChooseModel(value));models.Items.Add(item);
        }
        var customModel=new MenuItem{Header="手动填写模型…",Padding=new(8,7,9,7)};
        customModel.Click+=(_,_)=>Dispatcher.InvokeAsync(()=>Edit(false));models.Items.Add(customModel);menu.Items.Add(models);
        var thinking=new MenuItem{Header="思考强度  ·  "+Agent.ReasoningLabel(Current.Reasoning),Padding=new(9,7,10,7),IsEnabled=!Chat.Busy};
        var effortOptions=new[]{("", "自动"),("none","关闭"),("low","低"),("medium","中"),("high","高"),("xhigh","很高"),("max","最大")};
        foreach(var (value,label) in effortOptions)
        {
            var effort=value;var item=new MenuItem{Header=label,Padding=new(8,7,9,7),IsChecked=Current.Reasoning==effort};
            item.Click+=(_,_)=>Dispatcher.InvokeAsync(()=>ChooseReasoning(effort));thinking.Items.Add(item);
        }
        menu.Items.Add(thinking);
        menu.Items.Add(new Separator());
        var styles=new MenuItem{Header="更换头像",Padding=new(9,7,10,7)};
        void Option(string id,string name)
        {
            var opt=new MenuItem{Header=name,Padding=new(8,7,9,7)};
            if(cfg.Skin==id)opt.Icon=Glyph("check",Blue,13);
            opt.Click+=(_,_)=>Dispatcher.InvokeAsync(()=>Skin(id));
            styles.Items.Add(opt);
        }
        Option("Dot","Dot  ·  云朵");Option("White","小白球");Option("Black","小黑球");
        if(cfg.Portrait!="")Option("Custom","我的头像");
        Option("File","从图片导入…");menu.Items.Add(styles);
        Item("退出小黑球",Quit);
        menu.IsOpen=true;
    }
    public void Quit()
    {
        if(quitting)return;
        quitting=true;
        UnregisterHotKey(handle,1);UnregisterHotKey(handle,2);UnregisterHotKey(handle,3);
        tray.Visible=false;tray.Dispose();
        foreach(var c in chats.Values.ToArray())c.DisposeChat();
        Application.Current.Shutdown();
    }
#if DEBUG
    void Preview()
    {
        try
        {
            Snap(this,"ball");Skin("Black");Snap(this,"ink");Skin("Dot");Open();Snap(Chat,"ask");Chat.Demo();Snap(Chat,"chat");
            var panel=new AgentEditor(new Profile{Kind=Driver.OpenAI,Name="我的助手"},false,Center);
            panel.Show();Snap(panel,"editor");panel.Close();
        }
        finally{Quit();}
    }
    static void Snap(Window window,string name)
    {
        window.UpdateLayout();
        var render=new RenderTargetBitmap((int)window.Width*2,(int)window.Height*2,192,192,PixelFormats.Pbgra32);
        render.Render(window);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(render));
        using var file=File.Create(name+".png");enc.Save(file);
    }
#endif
}


