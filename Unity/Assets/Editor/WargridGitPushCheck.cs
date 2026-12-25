using System.Diagnostics;
using UnityEngine;
public static class WargridGitPushCheck {
 public static string Source=>System.IO.Path.GetDirectoryName(Application.dataPath);
 public static string Repo=>System.IO.Path.GetFullPath(System.IO.Path.Combine(Source,"..","_wargrid-github"));
 public static (int,string) Git(string args){
 var i=new ProcessStartInfo("git",args){WorkingDirectory=Repo,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
 i.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";i.EnvironmentVariables["GCM_INTERACTIVE"]="Never";
 using(var p=Process.Start(i)){var a=p.StandardOutput.ReadToEndAsync();var b=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(45000)){p.Kill();return (-1,"timeout");}return(p.ExitCode,System.Text.RegularExpressions.Regex.Replace(a.Result+b.Result,@"(https?://)[^/\s@]+@","$1[redacted]@"));}
 }
}
