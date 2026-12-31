using System;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;

partial class Hub {
 static bool Negro2Compatible(string file){
  if(String.IsNullOrEmpty(file)||!File.Exists(file)||!Path.GetExtension(file).Equals(".nds",StringComparison.OrdinalIgnoreCase))return false;
  try{using(var f=File.OpenRead(file)){if(f.Length<16)return false;f.Position=12;return f.ReadByte()==73&&f.ReadByte()==82&&f.ReadByte()==69&&f.ReadByte()==83;}}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 static int? TeclaDS(string file,string section,string key,bool qt){
  if(!File.Exists(file))return null;bool correct=false;string value=null;
  foreach(string raw in File.ReadAllLines(file)){
   string line=raw.Trim();if(line.StartsWith("[")&&line.EndsWith("]")){correct=String.Equals(line,"["+section+"]",StringComparison.OrdinalIgnoreCase);continue;}
   int index=line.IndexOf('=');if(!correct||index<1||!String.Equals(line.Substring(0,index).Trim(),key,StringComparison.OrdinalIgnoreCase))continue;
   if(value!=null)return null;value=line.Substring(index+1).Trim();
  }
  int number;if(!Int32.TryParse(value,out number))return null;
  if(qt)return PokeVial3DSControles.TeclaVirtualQt(number);
  return number>0&&number<255?(int?)number:null;
 }
 void AbrirVial5DS(Entry e){
  string player=Player(e);int? tecla=null;
  var perfil=Negro2Compatible(e.rom)?null:PerfilDS.Crear(e.rom);
  bool objeto=VialDsSupported(e.rom)&&pokeVial.Checked;
  bool usarVial=!objeto&&pokeVial!=null&&!pokeVial.IsDisposed&&pokeVial.Checked;
  int? teclaRepelente=repelente!=null&&!repelente.IsDisposed&&repelente.Checked?ElegirRepelente(e):null;
  if(repelente!=null&&repelente.Checked&&!teclaRepelente.HasValue)return;
  if(usarVial){
  string archivoAtajo=Path.Combine(LibraryDir,"vial-"+FingerprintName(e.rom)+".atajo");
  int guardada;
  if(File.Exists(archivoAtajo)&&Int32.TryParse(File.ReadAllText(archivoAtajo),out guardada)&&guardada>0&&guardada<255)tecla=guardada;
  else using(var selector=new PokeVial5DSSeleccion()){
   if(selector.ShowDialog(this)!=DialogResult.OK)return;
   if(!selector.EsBoton3DS)tecla=selector.TeclaVirtual;
   else {
    string dir=Path.GetDirectoryName(Launcher(e));
    tecla=player=="melonDS"?TeclaDS(Path.Combine(dir,@"portable\melonDS.toml"),"Instance0.Keyboard",selector.Boton3DS,true):TeclaDS(Path.Combine(dir,"DeSmuME.ini"),"Controls",selector.Boton3DS,false);
   }
   if(!tecla.HasValue)throw new IOException("Ese botón DS no tiene una asignación de teclado compatible. Selecciona una tecla del ordenador.");
   Directory.CreateDirectory(LibraryDir);File.WriteAllText(archivoAtajo,tecla.Value.ToString());
  }
  }
  if(tecla.HasValue&&teclaRepelente.HasValue&&tecla.Value==teclaRepelente.Value)throw new IOException("PokéVial y Repelente Infinito necesitan teclas diferentes. Desactiva y activa una opción para cambiarla.");
  if(!ImportOld(e))return;
  BackupVialSave(e);
  var launch=GameStart(e);
  bool hatch=fastEgg!=null&&fastEgg.Checked&&StepDs(e);
  if(objeto)launch.Arguments=Q(VialDsCopy(e.rom,e.rom,hatch));
  else if(hatch)launch.Arguments=Q(StepCopy(e.rom));
  var proceso=StartDS14(e,launch);
  status.Text="Atajos disponibles en el mapa. Mantén PokePigeon abierto.";
  var hilo=new Thread(delegate(){
   try{
    var spray=teclaRepelente.HasValue?PokeVial3DSTeclado.Crear(proceso,teclaRepelente.Value):null;
    bool activo=false;var reloj=Stopwatch.StartNew();
    var pulsacion=!usarVial?null:PokeVial3DSTeclado.Crear(proceso,tecla.Value);
    var pregunta=new PokeVial3DSConfirmacion(proceso);
    var foco=PokeVial3DSTeclado.FocoDelEmulador(proceso);
    using(var memoria=new PokeVial5DSProceso(proceso,perfil)){
    if(proceso.WaitForExit(2500))return;
    try{memoria.Buscar();}catch(IOException){ /* El juego puede seguir cargando. */ }
    byte ultimo=0;var sonido=Stopwatch.StartNew();
    while(!proceso.HasExited){
     if(objeto&&sonido.ElapsedMilliseconds>350){
      try{memoria.Buscar();byte valor=memoria.Leer(0x023cc0f0,1)[0];if(valor!=ultimo&&valor==(byte)(ultimo+1))SonidoVial.Tocar();ultimo=valor;}
      catch(IOException){} sonido.Restart();
     }
     Thread.Sleep(20);
     bool cambio=spray!=null&&spray.Sondear();
     if(cambio||(activo&&reloj.ElapsedMilliseconds>=1500)){
      try{
       bool siguiente=cambio?!activo:activo;
       memoria.Buscar();memoria.Pausar();
       try{
        if(perfil==null)RepelenteNegro2.Actualizar(memoria,siguiente);
        else{
         uint b=perfil.Base(memoria);
         PokeVial5DS.Sanar(memoria.Leer(b+perfil.equipo+8,perfil.quinta?220:236),!perfil.quinta);
         RepelenteNegro2.EscribirPasos(memoria,b+perfil.pasos,siguiente,perfil.segunda);
        }
       }finally{memoria.Reanudar();}
       activo=siguiente;reloj.Restart();
       if(cambio){if(activo)Aerosol();EstadoRepelente(activo);}
      }catch(Exception err){activo=false;if(!proceso.HasExited)MessageBox.Show(err.Message,"Repelente Infinito");}
      finally{if(cambio)spray.CerrarConfirmacion();}
     }
     if(pulsacion==null||!pulsacion.Sondear())continue;
     try{
      memoria.Buscar();
      
      for(int espera=0;espera<15&&!foco();espera++)Thread.Sleep(10);
      for(int intento=0;;intento++){
       if(!foco())throw new IOException("Vuelve al emulador para usar PokéVial.");
       memoria.Pausar();
       try{if(perfil==null)PokeVial5DS.Aplicar(memoria);else PokeVial5DS.Curar(memoria,perfil.Base(memoria)+perfil.equipo,!perfil.quinta);SonidoVial.Tocar();break;}
       catch(PokeVial5DS.MapaOcupado){if(intento>=6)throw;}
       finally{memoria.Reanudar();}
       Thread.Sleep(50);
      }
     }catch(Exception ex){if(!proceso.HasExited)MessageBox.Show(ex.Message,"PokeVial",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
     finally{pulsacion.CerrarConfirmacion();}
    }
   }}catch(Exception ex){if(!proceso.HasExited)MessageBox.Show("El atajo de PokeVial dejó de funcionar: "+ex.Message,"PokeVial");}
   finally{proceso.Dispose();}
  });
  hilo.IsBackground=true;hilo.SetApartmentState(ApartmentState.STA);hilo.Start();
 }
}






