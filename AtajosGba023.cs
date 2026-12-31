using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using PKHeX.Core;
partial class Hub {
 static string DatosGba(string rom){
  if(!File.Exists(rom)||!rom.EndsWith(".gba",StringComparison.OrdinalIgnoreCase))return null;
  using(var f=File.OpenRead(rom)){
   f.Position=0xac;byte[] b=new byte[4];if(f.Read(b,0,4)!=4)return null;
   f.Position=0xb2;if(f.ReadByte()!=0x96)return null;string c=Encoding.ASCII.GetString(b);if(!"ESFID".Contains(c[3]))return null;
   bool usa=c[3]=='E';
   switch(c.Substring(0,3)){
    case "AXV":case "AXP":return (usa?"0x3004350,0x3004360":"0x3004360,0x3004370")+",0,0x1382";
    case "BPE":return "0x20244e9,0x20244ec,0x3005d8c,0x13de";
    case "BPR":case "BPG":return "0x2024029,0x2024284,"+(usa?"0x3005008":"0x3004f58")+",0x1040";
   }
  }return null;
 }
 int? TeclaGba(Entry e,bool spray){
  string path=Path.Combine(LibraryDir,(spray?"repelente-":"vial-")+FingerprintName(e.rom)+".atajo");
  int key;if(File.Exists(path)&&int.TryParse(File.ReadAllText(path),out key)&&key>0&&key<256)return key;
  using(var dlg=new PokeVial5DSSeleccion()){
   dlg.Text=spray?"Repelente Infinito":"PokéVial";
   foreach(Control c in dlg.Controls){
    if(c is RadioButton){((RadioButton)c).Checked=c.Text.Contains("ordenador");c.Visible=((RadioButton)c).Checked;}
    if(c is ComboBox)c.Hide();
    if(spray&&c.Text.Contains("atajo"))c.Text="Pulsa la tecla para activar o desactivar el repelente.";
   }
   if(dlg.ShowDialog(this)!=DialogResult.OK)return null;
   Directory.CreateDirectory(LibraryDir);File.WriteAllText(path,dlg.TeclaVirtual.ToString());return dlg.TeclaVirtual;
  }
 }
 internal static byte[] EquipoGba(byte[] raw,bool sanar){
  if(raw.Length<100||raw.Length>600||raw.Length%100!=0)throw new IOException("Espera a tener equipo.");
  var nuevo=(byte[])raw.Clone();
  for(int i=0;i<raw.Length;i+=100){
   var original=raw.Skip(i).Take(100).ToArray();
   var mon=new PK3((byte[])original.Clone(),null);
   if(!mon.Valid||mon.Species<1||mon.Species>386||!original.SequenceEqual(mon.EncryptedPartyData))throw new IOException("Equipo no reconocido. Vuelve al mapa.");
   if(!sanar||mon.IsEgg)continue;
   if(mon.Stat_Level<1||mon.Stat_Level>100||mon.Stat_HPMax<1||mon.Stat_HPMax>999||mon.Stat_HPCurrent>mon.Stat_HPMax||mon.Moves.Any(x=>x>354))throw new IOException("Estadísticas no válidas.");
   mon.Stat_HPCurrent=mon.Stat_HPMax;Array.Clear(mon.Data,80,4);
   mon.Move1_PP=mon.GetMovePP(mon.Move1,mon.Move1_PPUps);
   mon.Move2_PP=mon.GetMovePP(mon.Move2,mon.Move2_PPUps);
   mon.Move3_PP=mon.GetMovePP(mon.Move3,mon.Move3_PPUps);
   mon.Move4_PP=mon.GetMovePP(mon.Move4,mon.Move4_PPUps);
   mon.RefreshChecksum();mon.EncryptedPartyData.CopyTo(nuevo,i);
  }return nuevo;
 }
 const string ScriptGba=@"
local active=false
local ticks=0
local old=nil
local function read(name)
 local f=io.open(root..name,'rb')
 if not f then return end
 local v=f:read('*a') f:close() return v
end
local function send(name,v)
 local f=assert(io.open(root..name..'.tmp','wb'))
 f:write(v) f:close() os.rename(root..name..'.tmp',root..name)
end
local function party()
 local n=emu:read8(count)
 if n<1 or n>6 then return '' end
 return emu:readRange(team,n*100)
end
local function repel(on)
 local base=ptr==0 and 0x2025734 or emu:read32(ptr)
 if base<0x2000000 or base>0x203c000 or base%4~=0 or emu:read16(base+offset)>250 then return false end
 if active and active~=base and not on then active=false end
 emu:write16(base+offset,on and 250 or 0)
 active=on and base or false
 return true
end
callbacks:add('frame',function()
 ticks=ticks+1
 if ticks%4~=0 then return end
 if active and ticks%60==0 and #party()>0 then repel(true) end
 local cmd=read('cmd')
 if not cmd then return end
 os.remove(root..'cmd')
 if cmd=='?' then old=party() send('data',old) return end
 local ok=old and #old>0 and old==party()
 if ok and #cmd==#old then
  for i=1,#old do if old:byte(i)~=cmd:byte(i) then emu:write8(team+i-1,cmd:byte(i)) end end
  ok=party()==cmd
 elseif ok and (cmd=='+' or cmd=='-') then ok=repel(cmd=='+')
 else ok=false end
 old=nil send('done',ok and '1' or '0')
end)
";
 static byte[] PeticionGba(string dir,byte[] cmd,string name){
  File.WriteAllBytes(dir+"tmp",cmd);File.Move(dir+"tmp",dir+"cmd");
  for(int i=0;i<150;i++){Thread.Sleep(20);if(File.Exists(dir+name)){var data=File.ReadAllBytes(dir+name);File.Delete(dir+name);return data;}}
  throw new TimeoutException("mGBA no respondió. Cierra y vuelve a abrir el juego.");
 }
 void AbrirGba(Entry e,ProcessStartInfo launch,bool vial,bool spray){
  int? v=vial?TeclaGba(e,false):null;if(vial&&!v.HasValue)return;
  int? r=spray?TeclaGba(e,true):null;if(spray&&!r.HasValue)return;
  if(v.HasValue&&v==r)throw new IOException("Elige dos teclas diferentes. Desactiva y activa una opción para cambiarla.");
  BackupVialSave(e);
  string dir=Path.Combine(Path.GetTempPath(),"pigeon"+Guid.NewGuid().ToString("N"))+Path.DirectorySeparatorChar;
  Directory.CreateDirectory(dir);
  File.WriteAllText(dir+"game.lua","local root=[["+dir.Replace('\\','/')+"]]\nlocal count,team,ptr,offset="+DatosGba(e.rom)+ScriptGba+(VialSupported(e.rom)&&!vial&&pokeVial.Checked?"\nemu:setBreakpoint(function() send('vial','1') end,0x08fe000a)\n":""),new UTF8Encoding(false));
  launch.Arguments="--script "+Q(dir+"game.lua")+" "+launch.Arguments;
  var proc=Process.Start(launch);
  var worker=new Thread(delegate(){
   try{
    var cura=vial?PokeVial3DSTeclado.Crear(proc,v.Value):null;
    var rep=spray?PokeVial3DSTeclado.Crear(proc,r.Value):null;
    bool activo=false;
    while(!proc.HasExited){
     Thread.Sleep(20);if(File.Exists(dir+"vial")){File.Delete(dir+"vial");SonidoVial.Tocar();}bool heal=vial&&cura.Sondear();if(!heal&&!(spray&&rep.Sondear()))continue;
     try{
      
      var party=EquipoGba(PeticionGba(dir,new byte[]{63},"data"),heal);
      var ok=PeticionGba(dir,heal?party:Encoding.ASCII.GetBytes(activo?"-":"+"),"done");
      if(ok.Length!=1||ok[0]!=49)throw new IOException("El equipo o el mapa cambió. Vuelve a intentarlo.");
      if(heal)SonidoVial.Tocar();else{activo=!activo;if(activo)Aerosol();EstadoRepelente(activo);}
     }catch(IOException ex){MessageBox.Show(ex.Message,"PokePigeon");}
     finally{(heal?cura:rep).CerrarConfirmacion();}
    }
   }catch(Exception ex){if(!proc.HasExited)MessageBox.Show(ex.Message,"PokePigeon");}
   finally{if(proc.HasExited)try{Directory.Delete(dir,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
  });worker.IsBackground=true;worker.Start();
 }
}


