using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
partial class Hub {
 string CarpetaCopias { get { return Path.Combine(LibraryDir,"Copias de seguridad"); } }
 static string NombreCarpeta(string name){
  if(String.IsNullOrWhiteSpace(name))name="Sin identificar";
  foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,' ');
  name=name.Trim().TrimEnd('.');
  return name.Length==0?"Sin identificar":name.Length>100?name.Substring(0,100).TrimEnd('.',' '):name;
 }
 string CrearCopiaDir(string ruta,string operacion,string nombre=null){
  if(nombre==null && library!=null && !library.IsDisposed && Selected!=null){var e=Selected;if(ruta==null||String.Equals(e.save,ruta,StringComparison.OrdinalIgnoreCase))nombre=e.rom!=""?RomName(e):e.title;}
  if(String.IsNullOrWhiteSpace(nombre))nombre=String.IsNullOrWhiteSpace(ruta)?"Sin identificar":Path.GetFileNameWithoutExtension(ruta);
  string folder=Path.Combine(CarpetaCopias,NombreCarpeta(nombre),DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff")+" - "+NombreCarpeta(operacion)+" - "+Guid.NewGuid().ToString("N").Substring(0,8));
  Directory.CreateDirectory(folder);
  if(!String.IsNullOrEmpty(ruta))File.WriteAllText(Path.Combine(folder,"origen.txt"),ruta);
  return folder;
 }
 void AbrirCopias(){try{Directory.CreateDirectory(CarpetaCopias);Process.Start("explorer.exe",CarpetaCopias);}catch(Exception ex){MessageBox.Show(this,"No se pudo abrir la carpeta de copias. "+ex.Message,Text);}}
}
