using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using PKHeX.Core;

internal sealed class VialLive : IPokeVial3DSJuego {
 readonly PokeVial3DSGdb g;
 readonly PokeVial3DSContexto.Perfil perfil;
 internal VialLive(PokeVial3DSGdb cliente,PokeVial3DSContexto.Perfil juego){g=cliente;perfil=juego;}
 public void Detener(){g.Interrumpir();}
 public void Continuar(){g.Continuar();}
 internal static byte[] Sanar(byte[] original,bool sol){
  byte[] datos=(byte[])original.Clone();
  PKM p=sol?(PKM)new PK7(datos,null):new PK6(datos,null);
  if(!p.Valid||p.Species<1||p.Species>(sol?802:721)||!original.SequenceEqual(p.EncryptedPartyData))
   throw new IOException("Datos del Pokémon sin validar. Prueba en el mapa fuera de combate.");
  if(p.IsEgg)return original;
  if(p.Stat_Level<1||p.Stat_Level>100||p.Stat_HPMax<1||p.Stat_HPMax>999||p.Stat_HPCurrent>p.Stat_HPMax)
   throw new IOException("Estadísticas del equipo sin validar.");
  p.Stat_HPCurrent=p.Stat_HPMax;
  Array.Clear(p.Data,232,4);
  int[] ups={p.Move1_PPUps,p.Move2_PPUps,p.Move3_PPUps,p.Move4_PPUps};
  int[] moves=p.Moves;
  for(int i=0;i<4;i++){
   if(ups[i]>3||moves[i]>(sol?719:621))throw new IOException("Movimiento desconocido.");
   if(moves[i]!=0)p.Data[0x62+i]=(byte)p.GetMovePP(moves[i],ups[i]);
  }
  p.RefreshChecksum();
  return p.EncryptedPartyData;
 }
 public void Curar(){Aplicar(perfil,g.Leer,g.Escribir);SonidoVial.Tocar();}
 internal static void Aplicar(PokeVial3DSContexto.Perfil perfil,Func<uint,int,byte[]> leer,Action<uint,byte[]> escribir){
  var equipo=PokeVial3DSContexto.Obtener(perfil,leer);
  if(equipo.Cantidad==0)throw new IOException("No hay equipo activo.");
  Func<uint,uint> ptr=a=>{
   uint v=BitConverter.ToUInt32(leer(a,4),0);
   if(v<0x600000||v>=0x40000000||(v&3)!=0)throw new IOException("Equipo sin inicializar.");
   return v;
  };
  var cambios=new List<Tuple<uint,byte[],byte[]>>();
  for(uint i=0;i<equipo.Cantidad;i++){
   uint acceso=ptr(ptr(equipo.Direccion+4*i)+12);
   uint stats=ptr(acceso+4), box=ptr(acceso+8);
   var raw=leer(box,232).Concat(leer(stats,28)).ToArray();
   var nuevo=Sanar(raw,perfil==PokeVial3DSContexto.Sol);
   foreach(int offset in new[]{0,232}){
    int len=offset==0?232:28;
    uint addr=offset==0?box:stats;
    if(cambios.Any(c=>addr<c.Item1+c.Item2.Length&&c.Item1<addr+len))throw new IOException("Datos solapados.");
    cambios.Add(Tuple.Create(addr,raw.Skip(offset).Take(len).ToArray(),nuevo.Skip(offset).Take(len).ToArray()));
   }
  }
  var pendientes=new Stack<Tuple<uint,byte[],byte[]>>();
  try{
   foreach(var c in cambios){
    if(c.Item2.SequenceEqual(c.Item3))continue;
    if(!leer(c.Item1,c.Item2.Length).SequenceEqual(c.Item2))throw new IOException("El equipo ha cambiado.");
    pendientes.Push(c);
    escribir(c.Item1,c.Item3);
    if(!leer(c.Item1,c.Item3.Length).SequenceEqual(c.Item3))throw new IOException("No se pudo verificar la cura.");
   }
  }catch{
   bool fallo=false;
   foreach(var c in pendientes)try{escribir(c.Item1,c.Item2);if(!leer(c.Item1,c.Item2.Length).SequenceEqual(c.Item2))fallo=true;}catch{fallo=true;}
   if(fallo)throw new IOException("No se pudo recuperar el equipo. Cierra sin guardar.");
   throw;
  }
 }
}
partial class Hub {
 static PokeVial3DSContexto.Perfil PerfilVial(string id){
  switch(id){
   case "00055d00":case "00055e00":return PokeVial3DSContexto.X;
   case "0011c400":case "0011c500":return PokeVial3DSContexto.RubiOmega;
   case "00164800":case "00175e00":return PokeVial3DSContexto.Sol;
   default:return null;
  }
 }
 static string Ajustar(string texto,string clave,string valor){
  string patron="(?m)^"+System.Text.RegularExpressions.Regex.Escape(clave)+"=[^\r\n]*";
  if(!System.Text.RegularExpressions.Regex.IsMatch(texto,patron))throw new IOException("Abre Citra una vez y guarda sus ajustes.");
  return System.Text.RegularExpressions.Regex.Replace(texto,patron,clave+"="+valor);
 }
 void AbrirVial(Entry e,ProcessStartInfo launch){
  string ini=Path.Combine(Directory.GetParent(TargetDir(e)).Parent.FullName,@"config\qt-config.ini");
  string config=File.Exists(ini)?File.ReadAllText(ini):"";
  int? tecla;
  string archivoAtajo=Path.Combine(LibraryDir,"vial-"+FingerprintName(e.rom)+".atajo");
  int guardada;
  if(File.Exists(archivoAtajo)&&Int32.TryParse(File.ReadAllText(archivoAtajo),out guardada)&&guardada>0&&guardada<255)tecla=guardada;
  else using(var selector=new PokeVial3DSSeleccion()){
   if(selector.ShowDialog(this)!=DialogResult.OK)return;
   tecla=selector.EsBoton3DS?PokeVial3DSControles.Resolver(config,selector.Boton3DS):selector.TeclaVirtual;
   if(!tecla.HasValue)throw new IOException("El botón no está asignado al teclado. Elige una tecla de PC.");
   Directory.CreateDirectory(LibraryDir);File.WriteAllText(archivoAtajo,tecla.Value.ToString());
  }
  var perfil=PerfilVial(e.key);
  bool citra=Player(e)=="Citra";
  var listener=new TcpListener(IPAddress.Loopback,0);
  listener.Start();
  int puerto=((IPEndPoint)listener.LocalEndpoint).Port;
  listener.Stop();
  launch.Arguments="-g "+(citra?"":puerto+" ")+launch.Arguments;
  Action restaurar=delegate{};
  if(citra){
   string[] claves={@"use_gdbstub\default","use_gdbstub",@"gdbstub_port\default","gdbstub_port"};
   string[] valores={"false","true","false",puerto.ToString()};
   string cambiado=config;
   for(int i=0;i<4;i++)cambiado=Ajustar(cambiado,claves[i],valores[i]);
   restaurar=delegate{
    string actual=File.ReadAllText(ini);
    for(int i=0;i<4;i++){
     string linea=config.Split('\n').First(s=>s.StartsWith(claves[i]+"="));
     actual=Ajustar(actual,claves[i],linea.Split('=')[1].Trim());
    }
    File.WriteAllText(ini,actual);
   };
   File.WriteAllText(ini,cambiado);
  }
  Process proceso;
  try{proceso=Process.Start(launch);}catch{restaurar();throw;}
  status.Text="PokeVial de prueba activo. Úsalo solo en el mapa y mantén PokéRando abierto.";
  var hilo=new Thread(delegate(){
   try{
    TcpClient conectado=null;
    for(int i=0;i<600;i++){
     if(proceso.HasExited)return;
     var intento=new TcpClient();
     try{intento.Connect(IPAddress.Loopback,puerto);conectado=intento;break;}
     catch(SocketException){intento.Close();Thread.Sleep(200);}
    }
    if(conectado==null)throw new IOException("El emulador no abrió la conexión de PokeVial en dos minutos.");
    using(var cliente=conectado){
     cliente.ReceiveTimeout=4000;cliente.SendTimeout=4000;cliente.NoDelay=true;
     var g=new PokeVial3DSGdb(cliente.GetStream());
     g.ConsultarParada();
     g.Continuar();
     var control=new PokeVial3DSCoordinador(PokeVial3DSTeclado.Crear(proceso,tecla.Value),new VialLive(g,perfil),new PokeVial3DSConfirmacion(proceso));
     while(!proceso.HasExited){
      Thread.Sleep(20);
      try{control.Sondear();}catch(Exception ex){
       if(g.EstadoActual!=PokeVial3DSGdb.EstadoSesion.Ejecutando)throw;
       MessageBox.Show(ex.Message,"PokeVial");
      }
     }
    }
   }catch(Exception ex){if(!proceso.HasExited)MessageBox.Show("Se perdió la conexión. Si el juego queda detenido, ciérralo sin guardar. "+ex.Message,"PokeVial");}
   finally{
    proceso.WaitForExit();
    try{restaurar();}catch(Exception ex){MessageBox.Show(ex.Message,"Restaurar configuración de Citra");}
    proceso.Dispose();
   }
  });
  hilo.SetApartmentState(ApartmentState.STA);
  hilo.Start();
 }
}

