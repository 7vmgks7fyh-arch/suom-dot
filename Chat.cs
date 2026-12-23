using System.Windows.Controls.Primitives;
using System.Net.Http;
using System.Text;
using System.Diagnostics;
using System.Text.Json;
namespace InkBall;
sealed class Chat:FloatWindow
{
    readonly Ball ball;
    readonly Profile profile;
    readonly List<Exchange> turns=new();
    readonly StackPanel log=new();
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new(2,0,4,0)};
    readonly TextBox input=new(){FontSize=16,Foreground=Ink(Dark),Background=Brushes.Transparent,BorderThickness=new(0),CaretBrush=Ink(Blue),AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,Padding=new(0,2,0,2),MaxLines=4,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly Grid panel=new();
    readonly Border shell,composer;
    readonly TextBlock hint;
    readonly Button send,avatar,crop,fold;
    readonly Button voice;
    TextBlock agentName=new(),modelName=new();
    readonly StackPanel bottom=new();
    readonly Grid header;
    readonly ContentControl preview=new(){Visibility=Visibility.Collapsed,HorizontalContentAlignment=HorizontalAlignment.Left};
    Snip? shot;
    Highlight? highlight;
    CancellationTokenSource? pending;
    readonly VoiceCapture voiceCapture=new();
    bool recording;
    public bool Busy=>pending!=null;
    bool expanded;
    bool disposed;
    bool previewRun=>Environment.GetCommandLineArgs().Contains("--preview");
    public Chat(Ball parent,Profile p)
    {
        ball=parent;profile=p;Title="小黑球 · "+p.Name;
        header=Columns(Row(Btn(Glyph("close",Dark,12),ball.Fold,"收起  Esc"),Btn(Glyph("new",Dark,16),Reset,"新对话")),AgentButton(),Row(Btn(Glyph("more",Dark,16),()=>ball.Menu(header!),"Agent 菜单")));
        header.Margin=new(0,0,0,10);header.Background=Brushes.Transparent;
        header.MouseLeftButtonDown+=(_,e)=>Drag(this,e);
        ((FrameworkElement)header.Children[0]).Width=64;
        ((FrameworkElement)header.Children[2]).Width=64;((StackPanel)header.Children[2]).Children.Insert(0,new Border{Width=32});
        hint=LabelText("给 "+p.Name+" 发消息",16,"#9399A3");hint.IsHitTestVisible=false;hint.Margin=new(2,0,0,0);hint.TextTrimming=TextTrimming.CharacterEllipsis;
        var field=new Grid{Margin=new(6,0,6,0),Children={hint,input}};
        avatar=Btn(Face(24),()=>ball.Menu(avatar!),"切换或配置 Agent",36,36);
        crop=Btn(Glyph("crop",Dark,16),ball.Capture,"框选屏幕",32,32,"#EDEFF2");
        send=Btn(Glyph("send","White",15),Submit,"发送  Enter",34,34,Dark);send.Margin=new(6,0,0,0);
        voice=Btn(Glyph("mic",Dark,15),ToggleVoice,"语音输入",32,32,"#EDEFF2");voice.Margin=new(3,0,0,0);
        fold=Btn(Glyph("close",Muted,11),ball.Fold,"收起  Esc",26,32);fold.Margin=new(1,0,4,0);
        composer=Box(Columns(avatar,field,Row(fold,voice,crop,send)),24);composer.Padding=new(6,6,7,6);
        composer.BorderBrush=Ink("#DDE0E5");composer.MinHeight=48;
        preview.Margin=new(4,0,0,7);bottom.Children.Add(preview);bottom.Children.Add(composer);
        scroll.Content=log;scroll.Margin=new(0,0,0,12);
        foreach(var len in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})panel.RowDefinitions.Add(new(){Height=len});
        panel.Children.Add(header);Grid.SetRow(scroll,1);panel.Children.Add(scroll);Grid.SetRow(bottom,2);panel.Children.Add(bottom);
        shell=Box(panel,26);Inset(shell);
        Width=636;
        AllowDrop=true;
        DragOver+=(_,e)=>e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
        Drop+=(_,e)=>HandleDrop(e);
        input.TextChanged+=(_,_)=>{UpdateSend();if(!expanded&&IsVisible)Dispatcher.InvokeAsync(()=>{if(!expanded&&IsVisible)Layout(false);});};
        input.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift)==0){e.Handled=true;if(!Busy)Submit();}
        };
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){e.Handled=true;ball.Fold();}
            else if(e.Key==Key.V && Keyboard.Modifiers==ModifierKeys.Control)
            {
                try
                {
                    if(Clipboard.ContainsImage()&&!Clipboard.ContainsText())
                    {
                        var src=Clipboard.GetImage();if(src==null)return;
                        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(src));
                        using var m=new MemoryStream();enc.Save(m);Attach(new Snip(m.ToArray(),Rect.Empty));Layout(true);e.Handled=true;
                    }
                }catch{}
            }
        };
        Closing+=(_,e)=>{if(!disposed){e.Cancel=true;ball.Fold();}};
        LoadTurns();
        UpdateSend();
    }
    void LoadTurns()
    {
        try
        {
            var file=Config.SessionFile(profile);
            if(!File.Exists(file))return;
            turns.AddRange(JsonSerializer.Deserialize<List<Exchange>>(File.ReadAllText(file))??[]);
            foreach(var turn in turns.TakeLast(20)){Bubble(turn.Question,true);Bubble(turn.Reply,false);}
        }catch{}
    }
    void HandleDrop(DragEventArgs e)
    {
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
        var files=(string[])e.Data.GetData(DataFormats.FileDrop)!;
        foreach(var file in files.Take(8))
        {
            var ext=Path.GetExtension(file).ToLowerInvariant();
            if(new[]{".png",".jpg",".jpeg",".bmp",".gif"}.Contains(ext))
            {
                try{Attach(new Snip(File.ReadAllBytes(file),Rect.Empty));continue;}catch{}
            }
            if(new[]{".txt",".md",".json",".cs",".js",".ts",".py",".html",".css",".xml",".yaml",".yml"}.Contains(ext))
            {
                try{var content=File.ReadAllText(file);input.AppendText("\n\n【"+Path.GetFileName(file)+"】\n"+content[..Math.Min(content.Length,120000)]);continue;}catch{}
            }
            input.AppendText((input.Text.Length>0?"\n":"")+"【附件路径】 "+file);
        }
        input.Focus();input.CaretIndex=input.Text.Length;UpdateSend();
    }
    void SaveTurns()
    {
        try
        {
            var file=Config.SessionFile(profile);Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file+".new",JsonSerializer.Serialize(turns.TakeLast(20).ToArray()));File.Move(file+".new",file,true);
        }catch{}
    }
    public void Export()
    {
        try
        {
            var file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"InkBall-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".md");
            var text=new StringBuilder("# "+profile.Name+"\n\n");
            foreach(var turn in turns){text.AppendLine("## 用户");text.AppendLine(turn.Question);text.AppendLine("\n## Agent");text.AppendLine(turn.Reply);text.AppendLine();}
            File.WriteAllText(file,text.ToString(),Encoding.UTF8);Process.Start(new ProcessStartInfo("explorer.exe",$"/select,\"{file}\""){UseShellExecute=true});
        }catch(Exception ex){MessageBox.Show(this,"导出失败："+ex.Message,"小黑球");}
    }
    Button AgentButton()
    {
        agentName=LabelText(profile.Name,13,Dark,true);agentName.MaxWidth=130;agentName.TextTrimming=TextTrimming.CharacterEllipsis;
        modelName=LabelText(ModelLabel()+"  ·  思考"+Agent.ReasoningLabel(profile.Reasoning),10,Muted);modelName.MaxWidth=150;modelName.TextTrimming=TextTrimming.CharacterEllipsis;
        var detail=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new(7,0,5,0)};detail.Children.Add(agentName);detail.Children.Add(modelName);
        var b=Btn(Row(Face(19),detail,Glyph("down",Muted,9)),()=>ball.Menu(this),"选择 Agent 和模型",0,38,Soft);
        b.HorizontalAlignment=HorizontalAlignment.Center;return b;
    }
    string ModelLabel()=>string.IsNullOrWhiteSpace(profile.Model)?"默认模型":profile.Model;
    public void RefreshHeader()
    {
        agentName.Text=profile.Name;modelName.Text=ModelLabel()+"  ·  思考"+Agent.ReasoningLabel(profile.Reasoning);hint.Text="给 "+profile.Name+" 发消息";Title="小黑球 · "+profile.Name;
    }
    void UpdateSend()
    {
        hint.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        send.IsEnabled=Busy||shot!=null||input.Text.Trim().Length>0;
        send.Background=Ink(send.IsEnabled?Dark:"#535861");
        send.Content=Busy?(object)Box(new Border{Width=11,Height=11},2):Glyph("send","White",15);
        send.ToolTip=Busy?"停止生成":"发送  Enter";crop.IsEnabled=!Busy;
        voice.IsEnabled=!Busy;voice.Content=recording?Glyph("stop","#B52C3B",13):Glyph("mic",Dark,15);
        voice.ToolTip=recording?"结束录音":"语音输入";
    }
    public void Open()
    {
        if(shot!=null && !shot.Area.IsEmpty && highlight==null){highlight=new(shot.Area);highlight.Show();}
        if(!IsVisible)Layout(true);
        Raise();input.Focus();Keyboard.Focus(input);
    }
    void Layout(bool place)
    {
        bool big=expanded;
        fold.Visibility=big?Visibility.Collapsed:Visibility.Visible;
        var anchor=shot?.Area??Rect.Empty;
        var target=!anchor.IsEmpty?anchor.TopLeft:ball.Center;
        Rect work=Desk(target);
        header.Visibility=scroll.Visibility=big?Visibility.Visible:Visibility.Collapsed;
        composer.BorderThickness=new(big||shot!=null?1:0);
        shell.Padding=big?new Thickness(12,11,12,12):shot!=null?new Thickness(8):new Thickness(0);
        shell.Background=Ink(big||shot!=null?"White":"#F7F8FA");
        composer.Background=Ink(big||shot!=null?"White":"#F7F8FA");
        Width=Math.Min(work.Width+24,big?636:shot!=null?462:424);
        bottom.Measure(new Size(Width-50-shell.Padding.Left*2,double.PositiveInfinity));
        double old=Height;
        Height=big?Math.Min(456,work.Height+18):Math.Ceiling(bottom.DesiredSize.Height)+50+shell.Padding.Top*2;
        double x=target.X-Width/2,y=target.Y-Height+50;
        if(!place && double.IsFinite(old)){x=Left;y=Top+old-Height;}
        else if(!anchor.IsEmpty)
        {
            x=anchor.Left-24;y=anchor.Top-Height+13;
            if(y<work.Top-15)y=anchor.Bottom+10-24;
        }
        Place(x,y,work,15);
        if(place&&!previewRun)
        {
            shell.RenderTransformOrigin=new(.5,.58);
            var slide=new TranslateTransform();var grow=new ScaleTransform();
            shell.RenderTransform=new TransformGroup{Children={grow,slide}};
            Animate(grow,ScaleTransform.ScaleXProperty,big?.95:.78,1,215);
            Animate(grow,ScaleTransform.ScaleYProperty,.94,1,180);
            Animate(slide,TranslateTransform.YProperty,9,0,185);
            shell.BeginAnimation(OpacityProperty,new DoubleAnimation(.45,1,TimeSpan.FromMilliseconds(145)));
        }
    }
    public void Stow(){highlight?.Close();highlight=null;Hide();}
    public void DisposeChat(){disposed=true;pending?.Cancel();voiceCapture.Dispose();highlight?.Close();Close();}
    public (string,Snip?) TakeDraft()
    {
        var res=(input.Text,shot);input.Clear();Remove();return res;
    }
    public void RestoreDraft((string text,Snip? snap) draft)
    {
        input.Text=draft.text;input.CaretIndex=input.Text.Length;if(draft.snap!=null)Attach(draft.snap);
    }
    public void Attach(Snip snip)
    {
        Remove();shot=snip;
        var img=Picture(snip.Data,66,35);img.Cursor=Cursors.Hand;
        img.ToolTip=Picture(snip.Data,480,300);
        img.MouseLeftButtonDown+=(_,_)=>{var image=Picture(snip.Data,Math.Min(Desk(Pointer).Width*.76,1100),Desk(Pointer).Height*.76);
            var popup=new Popup{PlacementTarget=img,Placement=PlacementMode.MousePoint,StaysOpen=false,AllowsTransparency=true,Child=Box(image,9,"White",6)};
            image.MouseDown+=(_,_)=>popup.IsOpen=false;popup.IsOpen=true;};
        var tag=LabelText((profile.Ocr?"本地识字  ·  ":"截图  ·  ")+img.Source.Width.ToString("0")+" × "+img.Source.Height.ToString("0"),12,Muted);
        tag.Margin=new(8,0,2,0);
        var chip=Box(Row(img,tag,Btn(Glyph("close",Muted,10),()=>{Remove();Layout(false);input.Focus();},"移除截图",24,24)),11,Soft);chip.Padding=new(6,4,4,4);
        preview.Content=Row(chip,Quick("翻译","翻译成中文"),Quick("解释","请解释图中的内容"));
        preview.Visibility=Visibility.Visible;UpdateSend();
    }
    async void ToggleVoice()
    {
        if(Busy)return;
        if(!recording)
        {
            try
            {
                recording=true;UpdateSend();
                await voiceCapture.Start();
            }
            catch(Exception ex)
            {
                recording=false;UpdateSend();
                MessageBox.Show(this,ex.Message,"语音输入");
            }
            return;
        }
        recording=false;UpdateSend();
        try
        {
            var text=await voiceCapture.StopAndTranscribe();
            if(text.Length>0)
            {
                if(input.Text.Length>0&&!char.IsWhiteSpace(input.Text[^1]))input.AppendText(" ");
                input.AppendText(text);input.CaretIndex=input.Text.Length;input.Focus();
            }
        }
        catch(Exception ex){MessageBox.Show(this,ex.Message,"语音识别");}
        finally{UpdateSend();}
    }
    public void VoiceToggle()=>ToggleVoice();
    Button Quick(string label,string prompt)
    {
        var b=Btn(LabelText(label,13,Blue),()=>{input.Text=prompt;input.CaretIndex=prompt.Length;input.Focus();},"填入提问",0,29,"#ECF4FF");b.Margin=new(6,0,0,0);return b;
    }
    void Remove(){highlight?.Close();highlight=null;shot=null;preview.Visibility=Visibility.Collapsed;preview.Content=null;UpdateSend();}
    void Reset()
    {
        if(Busy)return;
        turns.Clear();SaveTurns();log.Children.Clear();Remove();input.Clear();expanded=false;Layout(true);input.Focus();
    }
    Border Bubble(string text,bool user,byte[]? png=null,bool error=false)
    {
        var body=new StackPanel();
        if(png!=null){var pic=Picture(png,220,96);pic.Margin=new(0,1,0,6);pic.HorizontalAlignment=HorizontalAlignment.Right;pic.ToolTip=Picture(png,470,300);body.Children.Add(pic);}
        var msg=new TextBox{Text=text,IsReadOnly=true,IsReadOnlyCaretVisible=false,TextWrapping=TextWrapping.Wrap,FontSize=15,Foreground=user?Brushes.White:Ink(error?"#AA3928":Dark),MaxWidth=Math.Min(440,Width-138),Padding=new(0),BorderThickness=new(0),Background=Brushes.Transparent,Cursor=Cursors.IBeam};
        TextBlock.SetLineHeight(msg,23);
        body.Children.Add(msg);
        var bubble=Box(body,16,user?Dark:error?"#FFF0EB":"#F2F3F5");bubble.Padding=new(12,8,12,9);
        var copy=Btn(Glyph("copy",Muted,13),()=>{try{Clipboard.SetText(text);}catch{}},"复制",26,26);
        copy.Visibility=Visibility.Hidden;copy.VerticalAlignment=VerticalAlignment.Bottom;
        var speak=Btn(Glyph("speak",Muted,13),()=>Speech.Speak(text),"朗读",26,26);
        speak.Visibility=Visibility.Hidden;speak.VerticalAlignment=VerticalAlignment.Bottom;
        var row=user?Row(copy,bubble):Row(bubble,speak,copy);
        row.MouseEnter+=(_,_)=>{copy.Visibility=Visibility.Visible;if(!user)speak.Visibility=Visibility.Visible;};
        row.MouseLeave+=(_,_)=>{copy.Visibility=Visibility.Hidden;speak.Visibility=Visibility.Hidden;};
        row.HorizontalAlignment=user?HorizontalAlignment.Right:HorizontalAlignment.Left;
        row.Margin=new(1,5,1,6);log.Children.Add(row);
        while(log.Children.Count>40)log.Children.RemoveAt(0);
        return bubble;
    }
    async void Submit()
    {
        if(pending!=null){pending.Cancel();return;}
        var png=shot?.Data;var question=input.Text.Trim();
        if(question==""&&png==null)return;
        if(question=="")question="请解释这张截图。";
        bool opening=!expanded;
        expanded=true;input.Clear();Remove();Layout(false);
        if(opening&&!previewRun)
        {
            var panelScale=new ScaleTransform();
            shell.RenderTransformOrigin=new(.5,.95);shell.RenderTransform=panelScale;
            Animate(panelScale,ScaleTransform.ScaleXProperty,.75,1,225);
            Animate(panelScale,ScaleTransform.ScaleYProperty,.48,1,235);
        }
        Bubble(question,true,png);
        var state=LabelText("正在思考",14,Muted);state.Margin=new(9,0,0,0);
        var eyes=Face(19);
        eyes.BeginAnimation(OpacityProperty,new DoubleAnimation(.36,1,TimeSpan.FromMilliseconds(640)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
        var waiting=Row(eyes,state);waiting.Margin=new(7,12,0,13);log.Children.Add(waiting);scroll.ScrollToEnd();
        using var cancel=new CancellationTokenSource(TimeSpan.FromMinutes(4));
        pending=cancel;UpdateSend();input.Focus();
        try
        {
            var reply=await Agent.Ask(profile,turns,question,png,cancel.Token,s=>state.Text=s);
            cancel.Token.ThrowIfCancellationRequested();
            if(string.IsNullOrWhiteSpace(reply))throw new Exception("Agent 返回了空消息。");
            turns.Add(new(question,reply));if(turns.Count>20)turns.RemoveAt(0);SaveTurns();
            Bubble(reply,false);
        }
        catch(Exception ex)
        {
            if(disposed)return;
            var msg=cancel.IsCancellationRequested?"已停止或请求超时。":ex is HttpRequestException && profile.Kind==Driver.Ollama?"无法连接 Ollama，请先启动本机 Ollama 并检查模型名称。":ex.Message;
            Bubble(msg,false,null,true);
            if(input.Text==""&&shot==null){input.Text=question;input.CaretIndex=question.Length;if(png!=null)Attach(new(png,Rect.Empty));}
        }
        finally
        {
            pending=null;eyes.BeginAnimation(OpacityProperty,null);log.Children.Remove(waiting);UpdateSend();
            if(!disposed){scroll.ScrollToEnd();if(!IsVisible)ball.Show();}
        }
    }
#if DEBUG
    public void Demo()
    {
        expanded=true;Layout(true);Bubble("帮我翻译一下",true);
        Bubble("这三项分别是\n\n•  帮我构建一个网页应用\n•  给应用添加 Gemini 功能\n•  从其他开发工具导入我的配置",false);
    }
#endif
}
