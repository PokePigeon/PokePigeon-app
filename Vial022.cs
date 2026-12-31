using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
partial class Hub {
 CheckBox pokeVial;string vialChoice="";
 static readonly int[] VialOffsets={0xac,0x9fc68,0xf8dcc,0xd637c,0xd6580,0x1aa7a0,0x1a9a44,0x9d7a4,0x1ab750,0xfd872,0xfd8a8,0xfce10,0x1974f0,0x586c8c};
 static readonly string[] VialSignatures={"42504553","a1a71a08","f0b557464e464546e0b481b0002080462a480078804549d2","f0b50004070c09040d0c381c00f02eff000600283dd0d3f0","f0b557464e464546e0b482b00004000c814609040d0c00f0","00b5034a0020052100f074f801bc0047","00b50348418a0348814205d101200ae0","10b50004040c201cfff7a8ff002809d0","70b54e46454660b484b0051c0e1c9046","0b49a8004019c00040180e21405e0028","034a281c211c99f01ffe30bc01bc0047","10b5041c2406240e002001219af00cf9","70b584b0041c0d1c161c2406240efff7","acacacacacacacacff0000000000000000000000802958080000010439e40f08000000000000000000000000"};
 static byte[] HexVial(string s){return Enumerable.Range(0,s.Length/2).Select(i=>Convert.ToByte(s.Substring(i*2,2),16)).ToArray();}
 static bool VialSupported(string rom){
  if(!String.Equals(Path.GetExtension(rom),".gba",StringComparison.OrdinalIgnoreCase)||!File.Exists(rom))return false;
  try{using(var f=File.OpenRead(rom)){
   if(f.Length!=0x1000000)return false;
   for(int i=0;i<VialOffsets.Length;i++){var sig=HexVial(VialSignatures[i]);var actual=new byte[sig.Length];f.Position=VialOffsets[i];if(f.Read(actual,0,actual.Length)!=actual.Length||!actual.SequenceEqual(sig))return false;}
   f.Position=0xfe0000;for(int i=0;i<0x200;i++)if(f.ReadByte()!=255)return false;
   return true;
  }}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 void VialControl(){
  vialChoice="";pokeVial=new CheckBox{Bounds=console==0?new Rectangle(620,165,180,24):new Rectangle(573,182,200,24),Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=C("#61E5C2"),Cursor=Cursors.Hand,Text="PokeVial",Visible=false};Controls.Add(pokeVial);
  help.SetToolTip(pokeVial,"Experimental: añade PokeVial al abrir la mochila en Esmeralda o HeartGold español compatible. Actívalo antes de jugar. La ROM original no cambia. En HeartGold se conserva una copia del guardado.");
  pokeVial.CheckedChanged+=delegate{if(vialChoice.Length==0)return;try{SaveMarks(vialChoice,new[]{pokeVial.Checked?"1":"0"});string atajo=Path.ChangeExtension(vialChoice,".atajo");if(File.Exists(atajo))File.Delete(atajo);}catch(Exception err){MessageBox.Show(err.Message);}};
 }
 void VialSelected(Entry e){
  if(pokeVial==null||pokeVial.IsDisposed)return;
  bool ok=!viewingHidden&&e!=null&&(console==GB?(VialSupported(e.rom)||DatosGba(e.rom)!=null):console==1?PerfilVial(e.key)!=null:console==0&&(VialDsSupported(e.rom)||PerfilDS.Crear(e.rom)!=null));pokeVial.Visible=ok;if(console==GB&&ok)help.SetToolTip(pokeVial,VialSupported(e.rom)?"Objeto en la mochila.":"Elige una tecla al jugar. Úsala desde el mapa.");if(console==0&&e!=null&&!VialDsSupported(e.rom)&&PerfilDS.Crear(e.rom)!=null)help.SetToolTip(pokeVial,"Atajo de prueba de DS. Usa una tecla o un botón DS asignado al teclado. Cierra menús antes de curar.");if(console==1)help.SetToolTip(pokeVial,"Prueba 3DS. Elige el atajo al continuar. Úsalo en el mapa, fuera de combate y sin guardar.");
  string next=ok?Path.Combine(LibraryDir,"vial-"+FingerprintName(e.rom)+".txt"):"";
  if(next==vialChoice)return;vialChoice="";pokeVial.Checked=ok&&File.Exists(next)&&File.ReadAllText(next).Trim()=="1";vialChoice=next;
 }
 string VialPatch(string rom,bool hatch){
  if(!VialSupported(rom))throw new IOException("Esta ROM de Esmeralda no coincide con la edición comprobada de PokeVial.");
  byte[] vial;using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("pokevial442.ips"))using(var memory=new MemoryStream()){input.CopyTo(memory);vial=memory.ToArray();}
  if(vial.Length<8||!vial.Take(5).SequenceEqual(new byte[]{80,65,84,67,72})||!vial.Skip(vial.Length-3).SequenceEqual(new byte[]{69,79,70}))throw new InvalidDataException("El parche de PokeVial no es válido.");
  byte[] result=vial;
  if(hatch){byte[] egg=File.ReadAllBytes(HatchPatch(rom));if(egg.Length!=15||!egg.Take(5).SequenceEqual(new byte[]{80,65,84,67,72})||!egg.Skip(12).SequenceEqual(new byte[]{69,79,70}))throw new InvalidDataException("El parche de eclosión no es válido.");
   int pos=(egg[5]<<16)|(egg[6]<<8)|egg[7];if((pos<0x9fc6c&&pos+2>0x9fc68)||(pos<0x586c8c+44&&pos+2>0x586c8c)||(pos<0xfe0200&&pos+2>0xfe0000))throw new InvalidDataException("Los parches coinciden en la misma posición.");
   result=vial.Take(vial.Length-3).Concat(egg.Skip(5).Take(7)).Concat(new byte[]{69,79,70}).ToArray();}
  Directory.CreateDirectory(LibraryDir);string path=Path.Combine(LibraryDir,"pokevial-"+FingerprintName(rom)+".ips");File.WriteAllBytes(path,result);return path;
 }

 static bool VialDsSupported(string path){
  if(!String.Equals(Path.GetExtension(path),".nds",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))return false;
  try{using(var f=File.OpenRead(path)){if(f.Length<16)return false;f.Position=12;return f.ReadByte()==73&&f.ReadByte()==80&&f.ReadByte()==75&&f.ReadByte()==83;}}
  catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 void BackupVialSave(Entry e){
  if(String.IsNullOrEmpty(e.save)||!File.Exists(e.save))return;
  string digest=Fingerprint(e.save), folder=CrearCopiaDir(e.save,"PokeVial");
  string dest=Path.Combine(folder,Path.GetFileName(e.save)+".bak");
  File.Copy(e.save,dest,false);if(Fingerprint(dest)!=digest)throw new IOException("No se pudo verificar la copia de seguridad de PokeVial.");
 }
 string VialDsCopy(string source,string original,bool hatch){
  if(!VialDsSupported(source))throw new IOException("PokeVial DS requiere HeartGold español compatible.");
  string dir=Path.Combine(root,"PokeVial443",FingerprintName(original).Substring(0,16));Directory.CreateDirectory(dir);
  string dest=Path.Combine(dir,Path.GetFileName(original)),stamp=Path.Combine(dir,"version.txt"),hash=Fingerprint(source);
  if(File.Exists(dest)&&File.Exists(stamp)&&File.ReadAllText(stamp)=="443audio22 "+hash+" "+hatch+" "+Fingerprint(dest))return dest;
  string helper=Path.Combine(dir,Guid.NewGuid().ToString("N")+".exe"),tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".nds");
  try{
   using(var fs=new FileStream(helper,FileMode.CreateNew,FileAccess.Write))using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("PokeVialHeartGold.exe"))stream.CopyTo(fs);
   var info=new ProcessStartInfo(helper,Q(source)+" "+Q(tmp)){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,RedirectStandardOutput=true,RedirectStandardError=true};
   using(var p=Process.Start(info)){
    var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();
    if(!p.WaitForExit(180000)){p.Kill();throw new IOException("PokeVial no terminó a tiempo.");}
    string log=o.Result+"\r\n"+e.Result;File.WriteAllText(Path.Combine(dir,"PokeVial.txt"),log);
    if(p.ExitCode!=0||!File.Exists(tmp))throw new IOException("No se pudo preparar PokeVial para esta ROM. Consulta PokeVial.txt en "+dir);
   }
   SonidoVial.PrepararHG(tmp);if(hatch)ApplyHeartGoldHatch(tmp);
   if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
   File.WriteAllText(stamp,"443audio22 "+hash+" "+hatch+" "+Fingerprint(dest));return dest;
  }finally{if(File.Exists(helper))File.Delete(helper);if(File.Exists(tmp))File.Delete(tmp);}
 }

 static void ApplyHeartGoldHatch(string path){
  byte[] signature=HexVial("fff790ff611c81423dd100980021bcf7bdfa381c");
  using(var f=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
   if(f.Length<0x100000)throw new IOException("ROM de prueba incompleta.");
   byte[] header=new byte[0x30];if(f.Read(header,0,header.Length)!=header.Length)throw new IOException("Cabecera incompleta.");
   uint armStart=BitConverter.ToUInt32(header,0x20),armSize=BitConverter.ToUInt32(header,0x2c);
   if(armSize<0x6cdc0||(long)armStart+0x6cdc0>f.Length)throw new IOException("La rutina de eclosión no está disponible.");
   f.Position=(long)armStart+0x6cdac;byte[] current=new byte[signature.Length];
   if(f.Read(current,0,current.Length)!=current.Length||!current.SequenceEqual(signature))throw new IOException("No coincide la rutina de eclosión de este HeartGold.");
   f.Position=(long)armStart+0x6cdb4;f.WriteByte(0xc0);f.WriteByte(0x46);f.Flush(true);
   f.Position=(long)armStart+0x6cdb4;if(f.ReadByte()!=0xc0||f.ReadByte()!=0x46)throw new IOException("No se pudo verificar eclosión rápida.");
  }
 }
}







