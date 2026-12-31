using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

partial class Hub {
 CheckBox repelente;string repelenteChoice="";
 void RepelenteControl(){
  repelente=new CheckBox{Bounds=console==GB?new Rectangle(383,182,188,24):new Rectangle(383,165,220,24),Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=C("#61E5C2"),Cursor=Cursors.Hand,Text="Repelente Infinito",Visible=false};
  Controls.Add(repelente);
  help.SetToolTip(repelente,"Una pulsación activa o desactiva el repelente durante la partida.");
  repelente.CheckedChanged+=delegate{if(repelenteChoice.Length==0)return;try{SaveMarks(repelenteChoice,new[]{repelente.Checked?"1":"0"});string key=Path.ChangeExtension(repelenteChoice,".atajo");if(File.Exists(key))File.Delete(key);}catch(Exception err){MessageBox.Show(err.Message);}};
 }
 void RepelenteSeleccionado(Entry e){
  if(repelente==null||repelente.IsDisposed)return;
  var perfil=e!=null&&console==0?PerfilDS.Crear(e.rom):null; bool ok=!viewingHidden&&((perfil!=null&&!perfil.sinRepelente)||(console==GB&&e!=null&&DatosGba(e.rom)!=null));
  repelente.Visible=ok;string next=ok?Path.Combine(LibraryDir,"repelente-"+FingerprintName(e.rom)+".txt"):"";
  if(next==repelenteChoice)return;repelenteChoice="";repelente.Checked=ok&&File.Exists(next)&&File.ReadAllText(next).Trim()=="1";repelenteChoice=next;
 }
 int? ElegirRepelente(Entry e){
  string archivo=Path.Combine(LibraryDir,"repelente-"+FingerprintName(e.rom)+".atajo");int guardada;
  if(File.Exists(archivo)&&Int32.TryParse(File.ReadAllText(archivo),out guardada)&&guardada>0&&guardada<255)return guardada;
  using(var selector=new PokeVial5DSSeleccion()){
   selector.Text="Elegir atajo del repelente";
   foreach(Control c in selector.Controls)if(c is Label&&c.Text.Contains("confirmación"))c.Text="Pulsa el atajo para activar o desactivar el repelente.";
   if(selector.ShowDialog(this)!=DialogResult.OK)return null;
   int? tecla;
   if(!selector.EsBoton3DS)tecla=selector.TeclaVirtual;
   else {string dir=Path.GetDirectoryName(Launcher(e));tecla=Player(e)=="melonDS"?TeclaDS(Path.Combine(dir,@"portable\melonDS.toml"),"Instance0.Keyboard",selector.Boton3DS,true):TeclaDS(Path.Combine(dir,"DeSmuME.ini"),"Controls",selector.Boton3DS,false);}
   if(!tecla.HasValue)throw new IOException("Ese botón no tiene una asignación de teclado compatible.");
   Directory.CreateDirectory(LibraryDir);File.WriteAllText(archivo,tecla.Value.ToString());return tecla;
  }
 }
 void EstadoRepelente(bool activo){try{if(IsHandleCreated&&!IsDisposed)BeginInvoke((Action)delegate{if(!IsDisposed)status.Text=activo?"Repelente Infinito activado.":"Repelente Infinito desactivado.";});}catch(InvalidOperationException){}}
 static void Aerosol(){
  ThreadPool.QueueUserWorkItem(delegate{
   try{using(var wav=typeof(Hub).Assembly.GetManifestResourceStream("spray116.wav"))
   using(var player=new System.Media.SoundPlayer(wav))player.PlaySync();}
   catch(Exception ex){Debug.WriteLine(ex);}
  });
 }
}




