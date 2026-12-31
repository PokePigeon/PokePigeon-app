using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

// Los desplazamientos del bloque de encuentros corresponden a Negro 2 español.
internal static class RepelenteNegro2 {
 static uint Ptr(PokeVial5DS.IMemoria m,uint addr){
  uint value=BitConverter.ToUInt32(m.Leer(addr,4),0);
  if((value&3)!=0||value<0x02000000||value>=0x02400000)throw new IOException("Espera a que se cargue la partida.");
  return value;
 }
 internal static uint Contador(PokeVial5DS.IMemoria m){
  var firma=m.Leer(PokeVial5DS.Curacion,PokeVial5DS.Firma.Length);
  if(!System.Linq.Enumerable.SequenceEqual(firma,PokeVial5DS.Firma))throw new IOException("La versión del juego no es compatible con el repelente.");
  uint gs=Ptr(m,PokeVial5DS.Global),data=Ptr(m,gs+0x1c),party=Ptr(m,data+0x194);
  var header=m.Leer(party,8);
  int count=BitConverter.ToInt32(header,4);
  if(BitConverter.ToInt32(header,0)!=6||count<1||count>6||party<0x02018e00)throw new IOException("Espera a tener un equipo Pokémon.");
  uint addr=checked(party-0x18e00+0x2192d);
  if(addr<0x02000000||addr>=0x02400000)throw new IOException("No se ha podido localizar el repelente.");
  return addr;
 }
 internal static void Actualizar(PokeVial5DS.IMemoria m,bool activo){
  EscribirPasos(m,Contador(m),activo,true);
 }
 internal static void EscribirPasos(PokeVial5DS.IMemoria m,uint addr,bool activo,bool tipoItem){
  byte[] antes=m.Leer(addr,tipoItem?2:1);
  byte next=activo?(antes[0]<200?(byte)250:antes[0]):(byte)0;
  if(!tipoItem){if(antes[0]!=next){m.Escribir(addr,new[]{next});if(m.Leer(addr,1)[0]!=next)throw new IOException("No se pudo verificar el repelente.");}return;}
  byte tipo=activo?(byte)77:antes[1];
  if(antes[0]==next&&antes[1]==tipo)return;
  try{
   m.Escribir(addr,new[]{next,tipo});
   if(!System.Linq.Enumerable.SequenceEqual(m.Leer(addr,2),new[]{next,tipo}))throw new IOException("No se ha podido verificar el repelente.");
  }catch{m.Escribir(addr,antes);throw;}
 }
}


