namespace InkBall;
sealed class AgentEditor:FloatWindow
{
    public Profile Profile;
    public bool Removed,Saved;
    readonly TextBox name=Field(),url=Field(),model=Field(),command=Field(),arguments=Field(),instructions=Field();
    readonly ComboBox reasoning=new(){Height=34,FontSize=14,Padding=new(9,5,5,5),VerticalContentAlignment=VerticalAlignment.Center};
    readonly ComboBox permission=new(){Height=34,FontSize=14,Padding=new(9,5,5,5),VerticalContentAlignment=VerticalAlignment.Center};
    readonly PasswordBox key=new(){Background=Brushes.Transparent,BorderThickness=new(0),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center};
    readonly CheckBox ocr=new(){Content="先在本机识别文字，仅发送识别结果",VerticalContentAlignment=VerticalAlignment.Center,Margin=new(0,15,0,4),Foreground=Ink(Dark)};
    readonly StackPanel fields=new();
    readonly TextBlock description=LabelText("",13,Muted),error=LabelText("",12,"#B53A28");
    readonly ComboBox kind=new(){ItemsSource=new[]{"Codex CLI","Claude Code CLI","Ollama","OpenAI 兼容接口","自定义 HTTP Agent","命令行 Agent / Harness","ACP Agent / Harness"},Height=34,FontSize=14,Padding=new(9,5,5,5),VerticalContentAlignment=VerticalAlignment.Center};
    static TextBox Field()=>new(){Background=Brushes.Transparent,BorderThickness=new(0),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center,CaretBrush=Ink(Blue),Padding=new(0)};
    public AgentEditor(Profile p,bool allowRemove,Point location)
    {
        Profile=p;Title="小黑球 · Agent 设置";Width=472;
        var work=Desk(location);Height=Math.Min(736,work.Height+22);Place(location.X-Width/2,location.Y-Height/2,work,14);
        var title=LabelText(p.Name==""?"添加 Agent":"配置 Agent",20,Dark,true);title.Margin=new(12,0,0,0);
        var top=Columns(Face(30),title,Btn(Glyph("close",Muted,13),Close,"取消"));top.Background=Brushes.Transparent;
        top.Margin=new(0,0,0,12);top.MouseLeftButtonDown+=(_,e)=>Drag(this,e);
        var save=Btn(LabelText("保存并使用",14,"White",true),Save,"",116,39,Dark);
        var cancel=Btn(LabelText("取消",14,Muted),Close,"",69,39);cancel.Margin=new(0,0,9,0);
        var remove=Btn(LabelText("移除",14,"#B43B31"),()=>{
            if(MessageBox.Show(this,"移除这个 Agent 和它在小黑球里的对话？","小黑球",MessageBoxButton.OKCancel)==MessageBoxResult.OK){Removed=true;Close();}
        },"",56,38);remove.Visibility=allowRemove?Visibility.Visible:Visibility.Hidden;
        var bottom=Columns(remove,new Border(),Row(cancel,save));bottom.Margin=new(0,6,0,0);
        var panel=new DockPanel();DockPanel.SetDock(top,Dock.Top);panel.Children.Add(top);
        DockPanel.SetDock(bottom,Dock.Bottom);panel.Children.Add(bottom);
        error.TextWrapping=TextWrapping.Wrap;DockPanel.SetDock(error,Dock.Bottom);panel.Children.Add(error);
        panel.Children.Add(new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new(0,0,7,0)});
        Inset(Box(panel,24,"White",22));
        name.Text=p.Name;name.MaxLength=24;url.Text=p.Url;model.Text=p.Model;command.Text=p.Command;arguments.Text=p.Arguments;instructions.Text=p.Instruction;
        reasoning.ItemsSource=new[]{"自动","关闭","低","中","高","很高","最大"};
        reasoning.SelectedIndex=Array.IndexOf(new[]{"","none","low","medium","high","xhigh","max"},p.Reasoning);
        if(reasoning.SelectedIndex<0)reasoning.SelectedIndex=0;
        permission.ItemsSource=new[]{"只读","允许修改工作区"};permission.SelectedIndex=p.Permission=="workspace-write"?1:0;
        instructions.TextWrapping=TextWrapping.Wrap;instructions.AcceptsReturn=true;instructions.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        try{key.Password=p.Key();}catch{error.Text="无法解密已有密钥，请重新填写。";}
        ocr.IsChecked=p.Ocr;kind.SelectedIndex=(int)p.Kind;
        description.TextWrapping=TextWrapping.Wrap;description.LineHeight=20;description.Margin=new(0,5,0,0);
        kind.SelectionChanged+=(_,_)=>{key.Clear();url.Clear();model.Clear();command.Clear();arguments.Clear();ocr.IsChecked=kind.SelectedIndex==2;Build();};
        Build();
        KeyDown+=(_,e)=>{if(e.Key==Key.Escape)Close();};
    }
    void Add(string label,Control field,int h=36)
    {
        var title=LabelText(label,13,Muted);title.Margin=new(1,10,0,5);fields.Children.Add(title);
        if(field==kind){fields.Children.Add(field);return;}
        if(field.Parent is Border b)b.Child=null;
        var wrap=Box(field,9,"#F5F6F8");wrap.Height=h;wrap.Padding=new(9,4,9,4);wrap.BorderThickness=new(1);wrap.BorderBrush=Ink(Line);
        fields.Children.Add(wrap);
    }
    void Build()
    {
        fields.Children.Clear();Add("名称",name);Add("连接方式",kind);
        var k=(Driver)kind.SelectedIndex;
        bool local=k is Driver.Codex or Driver.Claude;
        bool process=k is Driver.Command or Driver.Acp;
        description.Text=k switch{
            Driver.Codex or Driver.Claude=>Agent.Find(k==Driver.Codex?"codex":"claude")==null?"没有找到 CLI，请先安装并登录。":"已找到本机命令行工具，将使用当前登录账号。",
            Driver.Command=>"适配任意命令行 Agent 或 Harness。参数模板支持 {prompt}、{model}、{reasoning} 和 {image}，程序不会经过 Shell。",
            Driver.Acp=>"通过 Agent Client Protocol 连接标准 Harness。通常参数填写 --acp。",
            Driver.OpenAI=>"填写含 /v1 的基础地址，或完整的对话接口地址。",
            Driver.Ollama=>"请先启动 Ollama。纯文本模型建议开启本机识字。",
            _=>"POST JSON 包含 input、history、system、model 和 image_base64。返回 reply 字段或纯文本。"
        };
        fields.Children.Add(description);
        if(k==Driver.Codex)
        {
            Add("思考强度",reasoning);
        }
        if(k is Driver.Codex or Driver.Command or Driver.Acp)Add("工具权限",permission);
        if(process)
        {
            Add("可执行文件",command);
            Add("参数模板",arguments,56);
        }
        else if(!local)
        {
            if(k==Driver.Ollama&&url.Text=="")url.Text="http://127.0.0.1:11434";
            Add(k==Driver.Webhook?"完整请求地址":"服务地址",url);
        }
        Add(local||k==Driver.Webhook||process?"模型名（可留空）":"模型名",model);
        if(!local&&!process)Add("API Key（可留空，使用 Windows 账户加密）",key);
        Add("对话偏好（可选）",instructions,58);fields.Children.Add(ocr);
    }
    void Save()
    {
        try
        {
            var p=Profile;
            p.Kind=(Driver)kind.SelectedIndex;p.Name=name.Text.Trim();p.Url=url.Text.Trim();p.Model=model.Text.Trim();
            p.Command=command.Text.Trim();p.Arguments=arguments.Text.Trim();
            p.Permission=permission.SelectedIndex==1?"workspace-write":"read-only";
            if(p.Kind==Driver.Codex)p.Reasoning=new[]{"","none","low","medium","high","xhigh","max"}[Math.Max(0,reasoning.SelectedIndex)];
            p.Ocr=ocr.IsChecked==true;p.Instruction=instructions.Text.Trim();
            if(p.Name=="")p.Name=(string)kind.SelectedItem;
            if(p.Kind is Driver.Command or Driver.Acp && (p.Command==""||!File.Exists(p.Command)))throw new Exception("请选择存在的命令行程序。");
            if(p.Kind==Driver.Command && p.Arguments=="")p.Arguments="-p {prompt}";
            if(p.Kind==Driver.Acp && p.Arguments=="")p.Arguments="--acp";
            if(p.Kind is Driver.Ollama or Driver.OpenAI && p.Model=="")throw new Exception("请填写模型名。");
            if(p.Kind is not (Driver.Codex or Driver.Claude or Driver.Command or Driver.Acp))
            {
                var endpoint=Agent.Endpoint(p);
                if(endpoint.Scheme=="http"&&!endpoint.IsLoopback&&MessageBox.Show(this,"此地址使用明文 HTTP，消息、截图和密钥可能被读取。仍要使用吗？","小黑球",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
            }
            p.SetKey(key.Password.Trim());Saved=true;Close();
        }catch(Exception e){error.Text=e.Message;}
    }
}
