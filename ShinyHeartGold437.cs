using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;
partial class Hub {
 static bool HeartGoldSupported(string path) {
  if(!String.Equals(Path.GetExtension(path),".nds",StringComparison.OrdinalIgnoreCase))return false;
  using(var f=File.OpenRead(path)){
   if(f.Length!=134217728)return false;
   using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")=="9E0F7A1A4A18D9015936678722CE081D08B6A5D882FD648E89B624307F8F9E19";
  }
 }
 async Task RunHeartGoldHelper(string helper,string parameters,string outdir){
  var info=new ProcessStartInfo(helper,parameters){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
  using(var p=Process.Start(info)){
   var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();
   await Task.Run(()=>p.WaitForExit());
   File.AppendAllText(Path.Combine(outdir,"ShinyHeartGold.txt"),await o+"\r\n"+await e);
   if(p.ExitCode!=0)throw new Exception("No se pudo aplicar o verificar el ajuste shiny de HeartGold. Consulta ShinyHeartGold.txt.");
  }
 }
}
