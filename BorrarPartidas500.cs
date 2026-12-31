using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Security.Cryptography;
partial class Hub {
 // Only explicitly identified files are ever removed; no directory is recursively deleted.
 static bool SamePath(string a,string b){return String.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);}
 static void CheckSafeFile(string file){
  string path=Path.GetFullPath(file);var item=new FileInfo(path);
  if(!item.Exists)throw new IOException("El archivo ya no existe: "+path);
  if((item.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("No se pueden eliminar enlaces: "+path);
  for(var d=item.Directory;d!=null;d=d.Parent)if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("No se pueden eliminar archivos a través de enlaces: "+path);
 }
 List<string> GameSaves(Entry e){
  var files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  Action<string> add=f=>{if(!String.IsNullOrEmpty(f)&&File.Exists(f))files.Add(Path.GetFullPath(f));};
  add(e.save);
  if(console==GB&&e.rom!="")add(Path.ChangeExtension(e.rom,".sav"));
  else if(console==0){
   if(Path.GetFileName(e.key)!=e.key)throw new IOException("Nombre de guardado no válido.");
   foreach(string dir in SaveRoots().Distinct(StringComparer.OrdinalIgnoreCase)){
    add(Path.Combine(dir,e.key+".dsv"));add(Path.Combine(dir,e.key+".sav"));
   }
  }else if(console==1){
   if(e.key.Length!=8||!e.key.All(Uri.IsHexDigit))throw new IOException("Identificador de juego no válido.");
   foreach(string root in SaveRoots().Distinct(StringComparer.OrdinalIgnoreCase)){
    if(!Directory.Exists(root))continue;
    foreach(var a in Directory.GetDirectories(root))foreach(var b in Directory.GetDirectories(a))
     add(Path.Combine(b,@"title\00040000",e.key,@"data\00000001\main"));
   }
  }else if(console==NS&&e.save!="")add(Mirror(e.save));
  foreach(string file in files){if(e.rom!=""&&SamePath(file,e.rom))throw new IOException("La ROM coincide con un guardado; no se ha borrado nada.");CheckSafeFile(file);}
  return files.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToList();
 }
 List<string> GameNotes(Entry e,IEnumerable<string> saves,bool delete){
  var files=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string save in saves){
   string note=NoteFile(new Entry{save=save});
   foreach(string f in FilesAt(Path.GetDirectoryName(note),Path.GetFileName(note)+"*"))files.Add(Path.GetFullPath(f));
  }
  if(delete&&(console==0||console==1)){
   string choice=ChoiceFile(e,false);if(File.Exists(choice))files.Add(Path.GetFullPath(choice));
  }
  foreach(string f in files){if(e.rom!=""&&SamePath(f,e.rom))throw new IOException("La ROM coincide con un archivo de datos.");CheckSafeFile(f);}
  return files.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToList();
 }
 static string Digest(string f){using(var input=File.OpenRead(f))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input));}
 Func<string,bool> removalTestConfirmation;
 bool ConfirmRemoval(string message){
  if(testing&&removalTestConfirmation!=null)return removalTestConfirmation(message);
  return MessageBox.Show(this,message,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
 }
 void NewGame(){RemoveGameData(false);}
 void DeleteGame(){RemoveGameData(true);}
 void RemoveGameData(bool delete){
  var e=Selected;if(e==null||(!delete&&viewingHidden))return;
  watch.Stop();try{
   CheckNewClosed();bool saveOnly=delete&&savesTab;var saves=saveOnly?new List<string>{e.save}:GameSaves(e);if(saveOnly){if(String.IsNullOrEmpty(e.save)||!File.Exists(e.save))throw new IOException("No se encontró el guardado.");CheckSafeFile(e.save);}var notes=GameNotes(e,saves,delete&&!saveOnly);
   if(!delete&&saves.Count==0){MessageBox.Show(this,"No se encontraron guardados para esta partida.",Text);return;}
   var files=saves.Concat(notes).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   var signatures=files.ToDictionary(f=>f,Digest,StringComparer.OrdinalIgnoreCase);
   string list=saves.Count==0?"Ninguno":String.Join("\n",saves);
   string shared=console==1?"\n\nEn 3DS, las ROM de la misma edición pueden compartir estos guardados.":"";
   string message=saveOnly?"Se eliminará este guardado y sus notas. La ROM y los demás guardados se conservarán.":delete?"Se eliminarán los guardados y datos identificados y se retirará el juego de la lista. La ROM se conservará. Los archivos que no se puedan asociar con seguridad no se borrarán.":"Se eliminarán los guardados identificados y sus marcas de rutas para empezar desde cero. La ROM se conservará.";
   if(!ConfirmRemoval(message+"\n\nJuego: "+e.title+"\n\nGuardados:\n"+list+"\n\nDatos adicionales:\n"+(notes.Count==0?"Ninguno":String.Join("\n",notes))+shared+"\n\n¿Continuar?"))return;
   if(!ConfirmRemoval("CONFIRMACIÓN FINAL\n\n"+(delete?"¿Eliminar definitivamente los datos identificados de «":"¿Borrar definitivamente los guardados de «")+e.title+"»?\n\nEsta acción no se puede deshacer. La ROM se conservará."))return;
   CheckNewClosed();
   foreach(var f in files){CheckSafeFile(f);if(Digest(f)!=signatures[f])throw new IOException("Un archivo ha cambiado desde la confirmación. Actualiza la lista y vuelve a intentarlo: "+f);}
   // A separate removal mark prevents discovery without adding the game to hidden entries.
   if(delete&&!saveOnly){MarkRemoved(e);if(e.rom!=""&&File.Exists(RomList(console))){var lines=File.ReadAllLines(RomList(console));SaveMarks(RomList(console),lines.Where(x=>!String.Equals(x,e.rom,StringComparison.OrdinalIgnoreCase)));}}
   foreach(var f in files)File.Delete(f);
   if(delete)viewingHidden=false;
   unreadable.Clear();swCache.Clear();RefreshLibrary(true);
   status.Text=saveOnly?"Guardado eliminado; ROM conservada.":delete?"Juego retirado; ROM conservada.":"Guardados eliminados. Ya puedes empezar una partida nueva.";
  }catch(Exception ex){MessageBox.Show(this,"No se pudo completar la operación. Algunos archivos podrían haberse eliminado.\n\n"+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Error);}
  finally{watch.Start();}
 }
}
