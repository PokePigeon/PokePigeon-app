using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
partial class Hub {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="GetShortPathNameW")]
 static extern uint ShortDS(string path,StringBuilder result,int size);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="WritePrivateProfileStringW")]
 static extern bool SetDSPath(string section,string key,string value,string ini);
 static string ShortDirDS(string dir){
  var s=new StringBuilder(1024);
  uint n=ShortDS(dir,s,s.Capacity);
  return n>0&&n<s.Capacity?s.ToString():dir;
 }
 static void CheckDSWrite(string folder,string name){
  try{
   Directory.CreateDirectory(folder);
   string target=Path.Combine(folder,name);
   if(File.Exists(target)){
    using(var f=new FileStream(target,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
   }else{
    string probe=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
    using(var f=new FileStream(probe,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,4096,FileOptions.DeleteOnClose)){f.WriteByte(1);f.Flush(true);}
   }
  }catch(Exception ex){throw new IOException("No se puede guardar en "+folder+". Cierra los emuladores y comprueba los permisos antes de jugar.\r\n"+ex.Message,ex);}
 }
 Process StartDS14(Entry e,ProcessStartInfo launch){
  bool melon=Player(e)=="melonDS";
  if(melon)EnsureExtra("melonDS");
  string source=Path.GetFullPath(launch.Arguments.Trim('"'));
  string file=Path.GetFileName(source),dir=launch.WorkingDirectory;
  string folder=TargetDir(e);
  CheckDSWrite(folder,Path.ChangeExtension(file,melon?".sav":".dsv"));
  if(!melon&&launch.FileName==Included(0)){
   string ini=Path.Combine(dir,"desmume.ini");
   string path=ShortDirDS(folder);
   if(Encoding.Default.GetString(Encoding.Default.GetBytes(path))!=path||path.Length+file.Length>=255)
    throw new IOException("DeSmuME no admite esta ruta de guardado. Usa melonDS.\r\n"+folder);
   if(!SetDSPath("PathSettings","Battery",path,ini))throw new IOException("No se pudo configurar la carpeta de guardado de DeSmuME en "+ini);
  }
  using(var input=File.OpenRead(source)){
   if(input.Length<512)throw new IOException("La ROM de DS está incompleta. "+source);
  }
  string temp=null;
  try{
   if(Regex.IsMatch(file,@"^Partida(-[0-9]+)?-[a-f0-9]{8}\.nds$",RegexOptions.IgnoreCase)||source.Length>230||Regex.IsMatch(Path.GetDirectoryName(source),@"[^\x20-\x7e]")){
    string sub="DS-"+FingerprintName(e.rom.ToUpperInvariant()).Substring(0,16);
    Directory.CreateDirectory(Path.Combine(dir,sub));
    string local=Path.Combine(dir,sub,file);
    if(File.Exists(local)){
     using(var a=File.OpenRead(local))using(var b=File.OpenRead(source))
     using(var hash=System.Security.Cryptography.SHA256.Create()){
      if(a.Length!=b.Length||!System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(a),hash.ComputeHash(b)))
       throw new IOException("Hay una copia anterior diferente en "+local+". Muévela antes de continuar.");
     }
    }else{
     File.Copy(source,local,false);
     temp=local;
    }
    launch.Arguments=Q(Path.Combine(sub,file));
   }
   var p=Process.Start(launch);
   if(temp!=null){
    string copy=temp;temp=null;
    p.Exited+=delegate{CleanDS14(copy);};p.EnableRaisingEvents=true;
   }
   return p;
  }finally{if(temp!=null)CleanDS14(temp);}
 }
 static void CleanDS14(string copy){
  try{File.Delete(copy);Directory.Delete(Path.GetDirectoryName(copy),false);}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
}

