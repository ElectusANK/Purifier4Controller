using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Purifier4 {
    // Windows locks the executable until the last handle is closed. A one-shot
    // Windows PowerShell process waits for this specific parent. No script,
    // scheduled task or helper executable is copied to the disk.
    internal static class Removal {
        internal const string Worker =
            "$ErrorActionPreference='Stop';" +
            "$path=$env:P4Target;" +
            "if(![IO.Path]::IsPathRooted($path) -or [IO.Path]::GetExtension($path) -ne '.exe'){exit 1};" +
            "$parent=[Diagnostics.Process]::GetProcessById([int]$env:P4Parent);" +
            "$sha=[Security.Cryptography.SHA256]::Create();" +
            "function IsSameFile { $f=[IO.File]::OpenRead($path); try {return ([Convert]::ToBase64String($sha.ComputeHash($f)) -ceq $env:P4Hash)} finally {$f.Dispose()} };" +
            "if(!(IsSameFile)){exit 2};" +
            "[Console]::WriteLine('READY');" +
            "if([Console]::ReadLine() -cne 'REMOVE'){exit 3};" +
            "if($parent.WaitForExit(20000)){" +
                "for($i=0;$i -lt 25;$i++){try{" +
                    "if(!(IsSameFile)){break};" +
                    "[IO.File]::Delete($path);exit 0" +
                "}catch [IO.FileNotFoundException]{exit 0}catch{Start-Sleep -Milliseconds 200}}" +
            "};" +
            "if($env:OS -eq 'Windows_NT'){Add-Type -AssemblyName System.Windows.Forms;[void][Windows.Forms.MessageBox]::Show(($env:P4Message+[Environment]::NewLine+$path),'Purifier 4 Controller')};exit 4";

        internal static async Task Start(string failure) {
            string target=Application.ExecutablePath;
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT ||
                !string.Equals(Path.GetExtension(target),".exe",StringComparison.OrdinalIgnoreCase))
                throw new PlatformNotSupportedException();
            var info=new ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoLogo -NoProfile -NonInteractive -Command \""+Worker+"\""){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                RedirectStandardOutput=true,WorkingDirectory=Environment.SystemDirectory
            };
            info.EnvironmentVariables["P4Target"]=target;
            info.EnvironmentVariables["P4Message"]=failure;
            using(var parent=Process.GetCurrentProcess())
                info.EnvironmentVariables["P4Parent"]=parent.Id.ToString();
            using(var stream=File.OpenRead(target))
            using(var sha=SHA256.Create())
                info.EnvironmentVariables["P4Hash"]=Convert.ToBase64String(sha.ComputeHash(stream));
            using(var worker=Process.Start(info))
            using(var input=worker.StandardInput){
                var response=worker.StandardOutput.ReadLineAsync();
                if(await Task.WhenAny(response,Task.Delay(10000))!=response || await response!="READY")
                    throw new IOException();
                // On cleanup failure the helper sees EOF and cannot delete the EXE.
                Store.Removing=true;
                try{
                    Store.ClearAll();
                    input.WriteLine("REMOVE");input.Flush();
                }catch{Store.Removing=false;throw;}
            }
        }
    }
}
