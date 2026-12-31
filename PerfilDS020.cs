using System;
using System.IO;
using System.Linq;
using PKHeX.Core;
internal class PerfilDS {
 internal byte[] firma;
 internal uint direccion;internal uint equipo,dex,pasos;
 internal bool quinta,segunda; internal bool sinRepelente { get { return pasos==0; } }
 uint baseSave;
 internal static PerfilDS Crear(string rom){
  if(!File.Exists(rom)||!rom.EndsWith(".nds",StringComparison.OrdinalIgnoreCase))return null;
  using(var f=File.OpenRead(rom)){
   var p=new PerfilDS{firma=new byte[32]};
   if(f.Read(p.firma,0,32)!=32)return null;
   switch(System.Text.Encoding.ASCII.GetString(p.firma,12,3)){
    case "IPK":case "IPG":p.equipo=0x90;p.dex=0x12b8;p.pasos=0x6909;break;
    case "CPU":p.equipo=0x98;p.dex=0x1328;p.pasos=0x8073;break;
    case "ADA":case "APA":p.equipo=0x98;p.dex=0x12dc;p.pasos=0x72d0+0x110;break; // Bloque de encuentros DP, sub_0202AB4C
    case "IRE":case "IRD":p.segunda=true;goto case "IRA";
    case "IRA":case "IRB":p.quinta=true;p.equipo=0x18e00;p.dex=p.segunda?0x21400u:0x21600u;p.pasos=p.segunda?0x2192du:0x21b31u;break;
    default:return null;
   }
   var header=new byte[16];if(f.Read(header,0,16)!=16)return null;
   p.direccion=BitConverter.ToUInt32(header,8)+0x100;
   if(p.direccion<0x02000000||p.direccion>0x023fff00)return null;
   f.Position=(long)BitConverter.ToUInt32(header,0)+0x100;
   if(f.Read(p.firma,0,32)!=32||p.firma.Distinct().Count()<6)return null;
   return p;
  }
 }
 internal uint Base(PokeVial5DS.IMemoria m){
  if(baseSave==0){
   var ram=m.Leer(0x02000000,0x400000);uint found=0;
   for(int i=(int)equipo;i+8<ram.Length;i+=4){
    if(ram[i]!=6||BitConverter.ToUInt32(ram,i)!=6||BitConverter.ToUInt32(ram,i+4)-1>5)continue;
    int b=i-(int)equipo;
    if(b+dex+4>ram.Length||b+pasos+2>ram.Length||BitConverter.ToUInt32(ram,b+(int)dex)!=0xbeefcafe)continue;
    if(found!=0)throw new IOException("Hay varias copias del equipo en memoria.");
    found=0x02000000+(uint)b;
   }
   if(found==0)throw new IOException("Espera a tener un equipo y entrar al mapa.");
   baseSave=found;
  }
  var h=m.Leer(baseSave+equipo,8);
  if(BitConverter.ToUInt32(h,0)!=6||BitConverter.ToUInt32(h,4)-1>5||BitConverter.ToUInt32(m.Leer(baseSave+dex,4),0)!=0xbeefcafe){baseSave=0;throw new IOException("La partida ha cambiado. Vuelve al mapa.");}
  return baseSave;
 }
}


