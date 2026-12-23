using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace InkBall;

sealed class VoiceCapture : IDisposable
{
    Process? recorder;
    string? wav;
    static readonly UTF8Encoding Utf8=new(false);
    static string? Tool(string name)
    {
        var paths=new List<string>();
        var home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        paths.AddRange((Environment.GetEnvironmentVariable("PATH")??"").Split(';'));
        paths.Add(Path.Combine(home,"AppData","Local","Programs","Python","Python313","Scripts"));
        paths.Add(Path.Combine(home,"AppData","Local","Programs","Python","Python312","Scripts"));
        paths.Add(Path.Combine(home,"AppData","Local","Programs","Python","Python311","Scripts"));
        paths.Add(Path.Combine(home,"tools"));paths.Add(Path.Combine(local,"Programs","ffmpeg","bin"));
        return paths.Select(p=>Path.Combine(p,name+".exe")).FirstOrDefault(File.Exists);
    }
    static async Task<string> Capture(string exe,IEnumerable<string> args,CancellationToken ct=default)
    {
        var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Utf8,StandardErrorEncoding=Utf8};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        using var p=Process.Start(info)??throw new Exception("无法启动音频工具。");
        var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync(ct);return (await stdout)+"\n"+(await stderr);
    }
    public async Task Start(CancellationToken ct=default)
    {
        if(recorder!=null)throw new InvalidOperationException("正在录音。");
        var ffmpeg=Tool("ffmpeg")??throw new Exception("找不到 FFmpeg，无法访问麦克风。");
        var devices=await Capture(ffmpeg,["-hide_banner","-list_devices","true","-f","dshow","-i","dummy"],ct);
        var match=Regex.Match(devices, "\"([^\"]+)\"\\s*\\(audio\\)", RegexOptions.IgnoreCase);
        if(!match.Success)throw new Exception("Windows 没有检测到麦克风。请连接麦克风并检查系统隐私权限。");
        var dir=Path.Combine(Config.Root,"voice");Directory.CreateDirectory(dir);
        wav=Path.Combine(dir,Guid.NewGuid().ToString("N")+".wav");
        var info=new ProcessStartInfo(ffmpeg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardInput=true,
            StandardErrorEncoding=Utf8,StandardInputEncoding=Utf8};
        foreach(var arg in new[]{"-hide_banner","-loglevel","error","-f","dshow","-i",$"audio={match.Groups[1].Value}","-ac","1","-ar","16000","-c:a","pcm_s16le","-y",wav})info.ArgumentList.Add(arg);
        recorder=Process.Start(info)??throw new Exception("无法启动录音。");
    }
    public async Task<string> StopAndTranscribe(CancellationToken ct=default)
    {
        var p=recorder;recorder=null;
        if(p!=null)
        {
            try
            {
                if(!p.HasExited)
                {
                    await p.StandardInput.WriteLineAsync("q");
                    using var grace=new CancellationTokenSource(TimeSpan.FromSeconds(2));
                    await p.WaitForExitAsync(grace.Token);
                }
            }
            catch(TimeoutException){}
            catch(OperationCanceledException) when (!ct.IsCancellationRequested){}
            catch{}
            try{if(!p.HasExited)p.Kill(true);}catch{}
            try{await p.WaitForExitAsync(ct);}catch(OperationCanceledException){throw;}
            p.Dispose();
        }
        if(wav==null||!File.Exists(wav))throw new Exception("没有录到声音。");
        var file=wav;wav=null;
        try
        {
            var whisper=Tool("whisper")??throw new Exception("找不到 Whisper，请安装 whisper 或配置 PATH。");
            var dir=Path.GetDirectoryName(file)!;
            var info=new ProcessStartInfo(whisper){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Utf8,StandardErrorEncoding=Utf8};
            foreach(var arg in new[]{file,"--model","small","--language","zh","--task","transcribe","--output_format","txt","--output_dir",dir,"--fp16","False","--verbose","False"})info.ArgumentList.Add(arg);
            using var proc=Process.Start(info)??throw new Exception("无法启动 Whisper。");
            var error=proc.StandardError.ReadToEndAsync();await proc.WaitForExitAsync(ct);
            var txt=Path.Combine(dir,Path.GetFileNameWithoutExtension(file)+".txt");
            if(proc.ExitCode!=0||!File.Exists(txt))throw new Exception((await error).Trim().Length>0?(await error).Trim():"语音识别失败。");
            var result=(await File.ReadAllTextAsync(txt,Utf8,ct)).Trim();
            if(result.Length==0)throw new Exception("没有识别到清晰的语音。");
            return result;
        }
        finally{try{File.Delete(file);File.Delete(Path.ChangeExtension(file,".txt"));}catch{} }
    }
    public void Dispose()
    {
        try{if(recorder!=null&&!recorder.HasExited)recorder.Kill(true);}catch{}
        recorder?.Dispose();recorder=null;
        if(wav!=null)try{File.Delete(wav);}catch{}
    }
}
