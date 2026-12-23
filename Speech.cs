using System.Diagnostics;
using System.Text;
namespace InkBall;
static class Speech
{
    public static async void Speak(string text)
    {
        if(string.IsNullOrWhiteSpace(text))return;
        try
        {
            var ps=Path.Combine(Environment.SystemDirectory,"WindowsPowerShell","v1.0","powershell.exe");
            var script="Add-Type -AssemblyName System.Speech; $s=New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.Rate=0; $s.Speak([Console]::In.ReadToEnd())";
            var info=new ProcessStartInfo(ps){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true,StandardInputEncoding=Encoding.UTF8};
            foreach(var arg in new[]{"-NoProfile","-NonInteractive","-Command",script})info.ArgumentList.Add(arg);
            using var process=Process.Start(info);if(process==null)return;
            await process.StandardInput.WriteAsync(text);process.StandardInput.Close();await process.WaitForExitAsync();
        }catch{}
    }
}
