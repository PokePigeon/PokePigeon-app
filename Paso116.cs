using System.Xml.Linq;using System.Collections.Generic;using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;using CancellationToken=System.Threading.CancellationToken;
using System.Linq;using PKM=PKHeX.Core.PKM;using SaveFile=PKHeX.Core.SaveFile;using GameInfo=PKHeX.Core.GameInfo;using SaveUtil=PKHeX.Core.SaveUtil;
partial class Hub{

 static bool StepGb(string path){return new[]{"GD","SV","C","FR","LG","R","S","E"}.Contains(GbCode(path));}
 static int GbSite(byte[] a,bool gba){
 int site=-1;
 for(int i=16;i<a.Length-90;i+=gba?2:1){
 if(gba){
 // Thumb: increment the daycare byte, compare with 255, then check IS_EGG and FRIENDSHIP.
 if(a[i]!=255||a[i+1]!=40||a[i+3]!=209||a[i+2]<25||a[i+2]>90||
 a[i-1]!=14||a[i-3]!=6||a[i-8]!=1||a[i-7]!=48||a[i-9]!=120||a[i-10]!=a[i-6]||a[i-5]!=112)continue;
 bool egg=false,friend=false;
 for(int k=i+4;k<i+88;k+=2){
 if(a[k]==45&&a[k+1]==33)egg=true;
 if(egg&&a[k]==32&&a[k+1]==33)friend=true;}
 if(!friend)continue;
 }else{
 // GSC: the same step byte is incremented, then compared with $80 before DoEggStep.
 if(a[i]!=0xfe||a[i+1]!=0x80||a[i+2]!=0x20||a[i-3]!=0xfa||a[i+3]<6||a[i+3]>16||a[i+4]!=0x3e||a[i+6]!=0x21)continue;
 bool prev=false;for(int k=i-16;k<i-6;k++)if(a[k]==0x21&&a[k+1]==a[i-2]&&a[k+2]==a[i-1]&&a[k+3]==0x34)prev=true;
 if(!prev)continue;}
 if(site>=0)throw new IOException("No se pudo identificar una única rutina de eclosión.");
 site=i+2;}
 if(site<0)throw new IOException("La rutina de eclosión no coincide con esta ROM. Desmarca la opción para abrir el juego normal.");
 return site;}
 string HatchPatch(string rom){
 bool gba=Path.GetExtension(rom).Equals(".gba",StringComparison.OrdinalIgnoreCase);
 var a=File.ReadAllBytes(rom);int site=GbSite(a,gba);
 if(site>=0xffffff)throw new IOException("Posición de parche incompatible.");
 var path=Path.Combine(LibraryDir,"paso-"+FingerprintName(rom)+".ips");
 Directory.CreateDirectory(LibraryDir);
 File.WriteAllBytes(path,new byte[]{80,65,84,67,72,(byte)(site>>16),(byte)(site>>8),(byte)site,0,2,(byte)(gba?192:0),(byte)(gba?70:0),69,79,70});return path;}
 Button stepSwitch;
 void PrepareStep(){
 var e=Selected;if(e==null||viewingHidden)return;watch.Stop();
 try{
 CheckNewClosed();
 var doc=LoadSwitch(e.save);
 bool paldea=new[]{"SL","VL"}.Contains((string)doc.Attribute("game"));
 string text="Eclosión en un paso · Prueba experimental\n\nPrepara la próxima comprobación de los huevos del equipo. No es un cambio permanente. Guarda dentro del juego y cierra Ryujinx antes de continuar.\n\n";
 text+=paldea?"En Paldea se pondrán los huevos del equipo a cero ciclos, por debajo del mínimo normal. Solo se espera una eclosión por comprobación.":"Usa la fecha del PC para el contador. Si tu emulador usa otra fecha, el resultado puede variar.";
 if(MessageBox.Show(this,text+"\n\nSe creará una copia de seguridad. ¿Preparar esta partida?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 var before=ReadLimited(e.save);byte[] after;InspectSave(before,"paso",out after);
 CheckNewClosed();string backup=ApplyBag(e.save,before,after);swCache.Clear();RefreshLibrary(true);
 MessageBox.Show(this,"Contador preparado. Carga la partida desde el menú del juego.\n\nCopia de seguridad\n"+backup,Text);}
 catch(Exception err){MessageBox.Show(this,err.Message,Text);}finally{watch.Start();}}

 CheckBox fastEgg;
 string stepChoice="";
 static bool StepDs(Entry e){
 if(e==null||!File.Exists(e.rom))return false;
 try{using(var f=File.OpenRead(e.rom)){f.Position=12;byte[] b=new byte[3];if(f.Read(b,0,3)!=3)return false;string id=Encoding.ASCII.GetString(b);return id=="IPK"||id=="IPG"||id=="ADA"||id=="APA"||id=="CPU";}}catch{return false;}}
 void StepControl(){
 stepChoice="";
 fastEgg=new CheckBox{Bounds=console==0?new Rectangle(383,140,185,24):new Rectangle(573,139,235,42),Font=new Font("Segoe UI",10,FontStyle.Bold),ForeColor=C("#61E5C2"),Cursor=Cursors.Hand,Text="Eclosión en 1 paso",Visible=false};
 Controls.Add(fastEgg);
 help.SetToolTip(fastEgg,"Revisa en cada paso los huevos del equipo. Actívalo antes de jugar. DS requiere Java. El juego original no se modifica.");
 fastEgg.CheckedChanged+=delegate{if(stepChoice.Length==0)return;
 try{SaveMarks(stepChoice,new[]{fastEgg.Checked?"1":"0"});}catch(Exception err){MessageBox.Show(err.Message);}};}
 void StepSelected(Entry e){
 if((console!=0&&console!=GB)||fastEgg==null||fastEgg.IsDisposed)return;
 bool ok=!viewingHidden&&e!=null&&(console==GB?StepGb(e.rom):StepDs(e));fastEgg.Visible=ok;
 string next=ok?Path.Combine(LibraryDir,"paso-"+FingerprintName(e.rom)+".txt"):"";
 if(next==stepChoice)return;
 stepChoice="";fastEgg.Checked=ok&&File.Exists(next)&&File.ReadAllText(next).Trim()=="1";stepChoice=next;}
 string StepCopy(string source){
 string dir=Path.Combine(root,"Eclosion423",FingerprintName(source).Substring(0,16));
 Directory.CreateDirectory(dir);
 string dest=Path.Combine(dir,Path.GetFileName(source)),stamp=Path.Combine(dir,"version.txt");
 string hash=Fingerprint(source);
 if(File.Exists(dest)&&File.Exists(stamp)&&File.ReadAllText(stamp)==hash+" "+Fingerprint(dest))return dest;
 string jar=Path.Combine(Path.GetDirectoryName(Prepare(0,root)),"PokeRandoZX.jar");
 string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".nds");
 try{
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Paso423.class"))
 using(var output=File.Create(Path.Combine(dir,"Paso423.class")))input.CopyTo(output);
 var info=new ProcessStartInfo("java.exe","-cp "+Q(dir+";"+jar)+" Paso423 "+Q(source)+" "+Q(tmp)){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir};
 using(var p=Process.Start(info)){if(!p.WaitForExit(90000)){p.Kill();throw new IOException("Java no terminó a tiempo.");}
 if(p.ExitCode!=0||!File.Exists(tmp))throw new IOException("No se pudo verificar esta edición. Desmarca la eclosión rápida para jugar con la ROM original.");}
 if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
 File.WriteAllText(stamp,hash+" "+Fingerprint(dest));return dest;
 }finally{if(File.Exists(tmp))File.Delete(tmp);}}
}


