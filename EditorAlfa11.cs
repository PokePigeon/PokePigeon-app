using System;using System.IO;using System.IO.Compression;using System.Diagnostics;using System.Reflection;using System.Linq;using System.Windows.Forms;
partial class Hub {
 void AbrirEditorPokemon(){
  var e=Selected;if(e==null||!savesTab||String.IsNullOrEmpty(e.save)||!File.Exists(e.save)){MessageBox.Show(this,"Selecciona una partida en Saves.",Text);return;}
  try{
   if(console==NS)throw new IOException("El PKHaX proporcionado es de 2018 y no admite guardados de Switch. Los juegos hasta 3DS están disponibles.");
   CheckNewClosed();
   string save=e.save,folder=CrearCopiaDir(save,"Editor Pokémon"),copia=Path.Combine(folder,Path.GetFileName(save));
   File.Copy(save,copia,false);string hash=Fingerprint(save);if(Fingerprint(copia)!=hash)throw new IOException("No se pudo verificar la copia de seguridad.");
   string dir=Path.Combine(root,"PKHaX025");
   if(!File.Exists(Path.Combine(dir,"PKHaX.exe"))||!File.Exists(Path.Combine(dir,"PKHeX.Core.dll"))){Directory.CreateDirectory(dir);using(var zip=new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("pkhax025.zip")))foreach(var n in new[]{"PKHaX.exe","PKHeX.Core.dll"}){var item=zip.GetEntry(n);if(item==null)throw new IOException("Falta "+n);item.ExtractToFile(Path.Combine(dir,n),true);}}
   var p=Process.Start(new ProcessStartInfo(Path.Combine(dir,"PKHaX.exe"),Q(save)){WorkingDirectory=dir,UseShellExecute=true});
   p.EnableRaisingEvents=true;p.Exited+=delegate{try{BeginInvoke((Action)delegate{
    try{if(IsDisposed||!File.Exists(save)||Fingerprint(save)==hash)return;
     swCache.Clear();RefreshLibrary(true);status.Text="Partida actualizada desde PKHaX. Copia de seguridad disponible.";
    }catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
   });}catch(InvalidOperationException){}};
   status.Text="PKHaX abierto. Exporta el guardado antes de cerrarlo.";
  }catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
 }
}


