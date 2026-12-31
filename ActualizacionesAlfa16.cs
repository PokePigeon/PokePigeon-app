using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;

partial class Hub {
 const string UpdateApi="https://api.github.com/repos/PokePigeon/PokePigeon-app/releases?per_page=30";
 static readonly Version CurrentUpdateVersion=new Version(1,6);
 static string HashFile(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 static string QuoteArg(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
 class UpdateInfo {public string Name,Url,Hash;public Version Version;public long Size;}
 static UpdateInfo ReadUpdate(){
  ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
  using(var wc=new WebClient()){
   wc.Headers.Add("User-Agent","PokePigeon-Updater");wc.Headers.Add("Accept","application/vnd.github+json");
   string json=wc.DownloadString(UpdateApi);
   return ParseReleases(json);
  }
 }
 static UpdateInfo ParseReleases(string json){
   var serializer=new JavaScriptSerializer{MaxJsonLength=4*1024*1024};
   var releases=serializer.DeserializeObject(json) as object[]; UpdateInfo best=null;
   if(releases==null)throw new InvalidDataException("Respuesta de versiones no válida.");
   foreach(var item in releases){var rel=item as Dictionary<string,object>;if(rel==null||(bool)rel["draft"])continue;
    var tag=Convert.ToString(rel["tag_name"]);var m=System.Text.RegularExpressions.Regex.Match(tag,@"^alfa-(\d+)\.(\d+)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);if(!m.Success)continue;
    Version v;try{v=new Version(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value));}catch{continue;}if(v<=CurrentUpdateVersion||(best!=null&&v<=best.Version))continue;
    var assets=rel["assets"] as object[];if(assets==null)continue;
    foreach(var obj in assets){var a=obj as Dictionary<string,object>;if(a==null||Convert.ToString(a["name"])!="PokePigeon-Windows.exe")continue;
     string url=Convert.ToString(a["browser_download_url"]),digest=a.ContainsKey("digest")?Convert.ToString(a["digest"]):"";var uri=new Uri(url);
     if(uri.Scheme!="https"||uri.Host!="github.com"||!uri.AbsolutePath.StartsWith("/PokePigeon/PokePigeon-app/releases/download/",StringComparison.Ordinal)||!System.Text.RegularExpressions.Regex.IsMatch(digest,@"^sha256:[0-9a-f]{64}$"))continue;
     long size=Convert.ToInt64(a["size"]);if(size<1024*1024||size>1800000000)continue;
     best=new UpdateInfo{Name=tag,Url=url,Hash=digest.Substring(7),Version=v,Size=size};break;
    }
   }
   return best;
 }
 async void BuscarActualizaciones(){
  try{
   var info=await Task.Run(()=>ReadUpdate());
   if(info==null){MessageBox.Show(this,"No hay una versión más reciente disponible.","Actualizaciones");return;}
   if(MessageBox.Show(this,"Está disponible "+info.Name+". ¿Quieres descargarla e instalarla? El programa se reiniciará.","Actualizaciones",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   string folder=Path.Combine(Path.GetTempPath(),"PokePigeon-update-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
   string staged=Path.Combine(folder,"new.exe"),helper=Path.Combine(folder,"helper.exe");
   try{
    using(var progress=new Form{Text="Descargando actualización",Width=470,Height=130,StartPosition=FormStartPosition.CenterParent,ControlBox=false}){
     var label=new Label{Text="Preparando descarga…",Dock=DockStyle.Fill,TextAlign=System.Drawing.ContentAlignment.MiddleCenter};progress.Controls.Add(label);progress.Show(this);
     using(var wc=new WebClient()){
      wc.Headers.Add("User-Agent","PokePigeon-Updater");wc.DownloadProgressChanged+=(s,e)=>label.Text="Descargando actualización… "+e.ProgressPercentage+" %";
      await wc.DownloadFileTaskAsync(new Uri(info.Url),staged);
     }
     label.Text="Verificando archivo…";await Task.Run(()=>{if(new FileInfo(staged).Length!=info.Size||HashFile(staged)!=info.Hash)throw new InvalidDataException("La descarga no supera la comprobación de integridad.");});
    }
    string target=Application.ExecutablePath;await Task.Run(()=>File.Copy(target,helper));
    string arguments="--update-helper "+Process.GetCurrentProcess().Id+" "+QuoteArg(target)+" "+QuoteArg(staged)+" "+info.Hash;
    Process.Start(new ProcessStartInfo(helper,arguments){UseShellExecute=false,CreateNoWindow=true});Application.Exit();
   }catch{try{Directory.Delete(folder,true);}catch{}throw;}
  }catch(Exception e){MessageBox.Show(this,"No se pudo completar la actualización. "+e.Message,"Actualizaciones",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 public static void ScheduleUpdateCleanup(){
  string dir=Environment.GetEnvironmentVariable("POKEPIGEON_UPDATE_TEMP");Environment.SetEnvironmentVariable("POKEPIGEON_UPDATE_TEMP",null);
  if(String.IsNullOrEmpty(dir))return;
  try{dir=Path.GetFullPath(dir);string parent=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);if(!String.Equals(Path.GetDirectoryName(dir),parent,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(dir).StartsWith("PokePigeon-update-",StringComparison.Ordinal))return;
   Task.Run(()=>{Thread.Sleep(20000);try{File.Delete(Path.Combine(dir,"helper.exe"));File.Delete(Path.Combine(dir,"new.exe"));Directory.Delete(dir,false);}catch{}});
  }catch{}
 }
 public static bool RunUpdateHelper(string[] args){
  if(args.Length!=5||args[0]!="--update-helper")return false;
  try{
   int pid=int.Parse(args[1]);string target=Path.GetFullPath(args[2]),stage=Path.GetFullPath(args[3]),hash=args[4];
   if(!System.Text.RegularExpressions.Regex.IsMatch(hash,@"^[0-9a-f]{64}$")||HashFile(stage)!=hash)throw new Exception("Archivo inválido.");
   try{using(var original=Process.GetProcessById(pid)){if(!original.WaitForExit(30000))throw new Exception("El programa no se cerró.");}}catch(ArgumentException){}
   string backup=target+".actualizacion-"+Guid.NewGuid().ToString("N")+".bak";
   File.Move(target,backup);
   try{File.Copy(stage,target,false);if(HashFile(target)!=hash)throw new Exception("Error al verificar la instalación.");
    var launch=new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(target)}; launch.EnvironmentVariables["POKEPIGEON_UPDATE_TEMP"]=Path.GetDirectoryName(stage);
    using(var next=Process.Start(launch)){
     if(next==null||next.WaitForExit(10000))throw new Exception("La nueva versión no permaneció abierta.");
    }
    try{File.Delete(backup);}catch{}
   }catch{try{if(File.Exists(target))File.Delete(target);File.Move(backup,target);Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}catch{}throw;}
   try{File.Delete(stage);}catch{}
  }catch(Exception ex){MessageBox.Show("No se pudo instalar la actualización. "+ex.Message,"PokePigeon",MessageBoxButtons.OK,MessageBoxIcon.Error);}
  return true;
 }
}




