using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using PKHeX.Core;

// Prototipo de acceso al equipo de Negro 2 español. No abre procesos ni se integra en la interfaz.
internal static class PokeVial5DS {
 internal sealed class MapaOcupado:IOException { internal MapaOcupado(string mensaje):base(mensaje){} }
 internal interface IMemoria { byte[] Leer(uint address,int length); void Escribir(uint address,byte[] data); }
 internal const uint Global=0x021410b4;
 internal const uint Curacion=0x02020f0c;
 internal static readonly byte[] Firma=Hex("f8b5071cfef772ff061c0025002e10dd381c291cfef7f2ffa9210022041cfbf7e5fe002802d0201cfff7c8ff6d1cb542");
 static byte[] Hex(string text){var b=new byte[text.Length/2];for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(text.Substring(i*2,2),16);return b;}
 static byte[] Read(IMemoria m,uint p,int n){if(p<0x02000000 || (ulong)p+(uint)n>0x02400000)throw new IOException("Dirección fuera de la memoria DS.");var x=m.Leer(p,n);if(x==null||x.Length!=n)throw new IOException("Lectura de memoria incompleta.");return x;}
 static uint Ptr(IMemoria m,uint p){uint x=BitConverter.ToUInt32(Read(m,p,4),0);if((x&3)!=0||x<0x02000000||x>=0x02400000)throw new IOException("La partida aún no está preparada.");return x;}
 internal static byte[] Sanar(byte[] original,bool cuarta=false){
  if(original==null||original.Length!=(cuarta?236:220))throw new IOException("Tamaño de Pokémon no válido.");
  PKM p=cuarta?(PKM)new PK4((byte[])original.Clone(),null):new PK5((byte[])original.Clone(),null);
  if(!p.Valid||p.Species<1||p.Species>(cuarta?493:649)||!original.SequenceEqual(p.EncryptedPartyData))throw new IOException("Datos del equipo no reconocidos.");
  if(p.IsEgg)return original;
  if(p.Stat_Level<1||p.Stat_Level>100||p.Stat_HPMax<1||p.Stat_HPMax>999||p.Stat_HPCurrent>p.Stat_HPMax)throw new IOException("Estadísticas del equipo no válidas.");
  p.Stat_HPCurrent=p.Stat_HPMax;
  Array.Clear(p.Data,136,4);
  var moves=p.Moves;int[] ups={p.Move1_PPUps,p.Move2_PPUps,p.Move3_PPUps,p.Move4_PPUps};
  if(moves.Any(x=>x<0||x>559)||ups.Any(x=>x<0||x>3))throw new IOException("Movimientos no reconocidos.");
  int[] pp=new int[4];for(int i=0;i<4;i++)if(moves[i]!=0)pp[i]=p.GetMovePP(moves[i],ups[i]);
  p.Move1_PP=pp[0];p.Move2_PP=pp[1];p.Move3_PP=pp[2];p.Move4_PP=pp[3];p.RefreshChecksum();
  return p.EncryptedPartyData;
 }
 internal static void Aplicar(IMemoria m){
  if(!Read(m,Curacion,Firma.Length).SequenceEqual(Firma))throw new IOException("La versión del juego no coincide con Negro 2 español.");
  uint gs=Ptr(m,Global);var context=Read(m,gs,0x38);
  if(BitConverter.ToUInt32(context,0x20)==0||BitConverter.ToUInt32(context,0x18)!=0||context[0x35]!=0)throw new MapaOcupado("Usa PokeVial desde el mapa, fuera de menús, eventos y combates.");
  uint field=Ptr(m,gs+0x20);if(BitConverter.ToUInt32(Read(m,field+0xd0,4),0)!=1)throw new MapaOcupado("Espera a que termine de cargar el mapa.");
  uint data=Ptr(m,gs+0x1c),party=Ptr(m,data+0x194);
  Curar(m,party,false);
 }
 internal static void Curar(IMemoria m,uint party,bool cuarta){
  int size=cuarta?236:220;
  byte[] header=Read(m,party,8);int cap=BitConverter.ToInt32(header,0),count=BitConverter.ToInt32(header,4);
  if(cap!=6||count<1||count>6)throw new IOException("No se ha podido identificar el equipo.");
  var changes=new List<Tuple<uint,byte[],byte[]>>();
  for(uint i=0;i<count;i++){uint addr=checked(party+8+i*(uint)size);var before=Read(m,addr,size);changes.Add(Tuple.Create(addr,before,Sanar(before,cuarta)));}
  var written=new Stack<Tuple<uint,byte[],byte[]>>();
  try{foreach(var c in changes){if(c.Item2.SequenceEqual(c.Item3))continue;if(!Read(m,c.Item1,size).SequenceEqual(c.Item2))throw new IOException("El equipo ha cambiado.");written.Push(c);m.Escribir(c.Item1,c.Item3);if(!Read(m,c.Item1,size).SequenceEqual(c.Item3))throw new IOException("No se ha podido verificar la cura.");}}
  catch{bool failed=false;foreach(var c in written)try{m.Escribir(c.Item1,c.Item2);if(!Read(m,c.Item1,size).SequenceEqual(c.Item2))failed=true;}catch{failed=true;}if(failed)throw new IOException("No se ha podido restaurar el equipo. Cierra el juego sin guardar.");throw;}
 }
}


