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
partial class Hub:Form {

 readonly Timer watch=new Timer{Interval=2500};
 static readonly string deskPath=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
 static readonly string gamesRoot=Path.Combine(deskPath,"Pokemon");
 static readonly string[] defaults={Path.Combine(gamesRoot,@"desmume-0.9.13-win64\DeSmuME_0.9.13_x64.exe"),Path.Combine(gamesRoot,@"Citra\citra-windows-msvc-20240717-518f723\citra-qt.exe")};
 static readonly string[] emNames={"DeSmuME","Azahar"};
 bool choosePlay;
 int console;
 bool testing;
 string LibraryDir{get{return Path.Combine(root,"Biblioteca");}}
 string RomList(int i){return Path.Combine(LibraryDir,"juegos-"+i+".txt");}
 string EmuFile(int i){return Path.Combine(LibraryDir,"emulador-"+i+".txt");}
 string Bundle(int i){return Path.Combine(root,"Emuladores",i==0?"DeSmuME-0.9.13":"Azahar-2127.1.1");}
 string Included(int i){return Path.Combine(Bundle(i),i==0?"DeSmuME_0.9.13_x64.exe":@"azahar-windows-mxe-2127.1.1\azahar.exe");}
 string LimeDir{get{return Path.Combine(root,"Emuladores","Lime3DS-2119.1");}}
 string LimeExe{get{return Path.Combine(LimeDir,@"Lime3DS\lime3ds.exe");}}
 string LimeSaves{get{return Path.Combine(LimeDir,@"Lime3DS\user\sdmc\Nintendo 3DS");}}
 void EnsureLime(){
 if(File.Exists(LimeExe))return;
 string tmp=LimeDir+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(tmp);
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("lime-input49.zip"))
 using(var zip=new ZipArchive(input))zip.ExtractToDirectory(tmp);
 Directory.CreateDirectory(Path.Combine(tmp,@"Lime3DS\user"));
 if(!Directory.Exists(LimeDir))Directory.Move(tmp,LimeDir);
 else foreach(string f in Directory.GetFiles(tmp,"*",SearchOption.AllDirectories)){
 var dest=Path.Combine(LimeDir,f.Substring(tmp.Length+1));Directory.CreateDirectory(Path.GetDirectoryName(dest));if(!File.Exists(dest))File.Copy(f,dest);}
 Preset3DS(Path.Combine(LimeDir,"Lime3DS")); Directory.CreateDirectory(Path.GetDirectoryName(Path.GetDirectoryName(LimeSaves)));
 if(!File.Exists(LimeExe))throw new IOException("No se pudo preparar Lime3DS.");}
 ComboBox emuPick;bool settingEmu;
 string ChoiceFile(Entry e,bool byTitle){
 return Path.Combine(LibraryDir,(console==0?"ds-":"3ds-")+FingerprintName((byTitle||e.rom==""?"title:"+e.key:"rom:"+e.rom).ToUpperInvariant())+".txt");}
 string MelonDir{get{return Path.Combine(root,"Emuladores","melonDS-1.1");}}
 string MelonSaves{get{return Path.Combine(MelonDir,"Saves");}}
 string CitraDir{get{return Path.Combine(root,"Emuladores","Citra-518f723");}}
 string CitraSaves{get{return Path.Combine(CitraDir,@"user\sdmc\Nintendo 3DS");}}
 string CitraExe{get{return Path.Combine(CitraDir,"citra-qt.exe");}}
 string MelonExe{get{return Path.Combine(MelonDir,"melonDS.exe");}}
 void EnsureExtra(string player){
 bool ds=player=="melonDS";string dir=ds?MelonDir:CitraDir;
 string exe=ds?MelonExe:CitraExe;
 if(!File.Exists(exe)){
 string tmp=dir+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(tmp);
 var asm=Assembly.GetExecutingAssembly();
 using(var stream=asm.GetManifestResourceStream(ds?"melon411.zip":"citra411.zip"))
 using(var zip=new ZipArchive(stream))zip.ExtractToDirectory(tmp);
 if(ds)foreach(var name in new[]{"melon-license411.txt","melonsrc411.zip"})
 using(var input=asm.GetManifestResourceStream(name))using(var output=File.Create(Path.Combine(tmp,name)))input.CopyTo(output);
 if(!Directory.Exists(dir))Directory.Move(tmp,dir);
 else foreach(var f in Directory.GetFiles(tmp,"*",SearchOption.AllDirectories)){
 var dest=Path.Combine(dir,f.Substring(tmp.Length+1));Directory.CreateDirectory(Path.GetDirectoryName(dest));if(!File.Exists(dest))File.Copy(f,dest);}
 if(!File.Exists(exe))throw new IOException("No se pudo preparar "+player);}
 if(ds){
 Directory.CreateDirectory(MelonSaves);
 string config=Path.Combine(dir,@"portable\melonDS.toml");
 Directory.CreateDirectory(Path.GetDirectoryName(config));
 if(!File.Exists(config))PresetWrite(config,PresetMelon(MelonSaves));
 }else {Directory.CreateDirectory(Path.Combine(dir,"user"));Preset3DS(dir);}}
 string[] Players{get{return console==GB?new[]{"mGBA"}:console==0?new[]{"DeSmuME","melonDS"}:new[]{"Azahar","Lime3DS","Citra"};}}
 string Player(Entry e){if(console==GB)return "mGBA";
 if(e!=null){
 string file=ChoiceFile(e,false);if(!File.Exists(file)&&e.rom!="")file=ChoiceFile(e,true);
 if(File.Exists(file)){string p=File.ReadAllText(file).Trim();if(Players.Contains(p))return p;}
 if(console==1&&e.rom.StartsWith(LimeSaves+"\\",StringComparison.OrdinalIgnoreCase))return "Lime3DS";
 if(console==1&&e.rom.StartsWith(CitraSaves+"\\",StringComparison.OrdinalIgnoreCase))return "Citra";
 if(console==0&&e.save.StartsWith(MelonSaves+"\\",StringComparison.OrdinalIgnoreCase))return "melonDS";}
 return emNames[console];}
 bool UsesLime(Entry e){return Player(e)=="Lime3DS";}
 string Launcher(Entry e){if(console==GB)return MgExe;switch(Player(e)){case "Citra":return CitraExe;case "melonDS":return MelonExe;case "Lime3DS":return LimeExe;default:return Emu(console);}}
 string TargetDir(Entry e){switch(Player(e)){case "Citra":return CitraSaves;case "melonDS":return MelonSaves;case "Lime3DS":return LimeSaves;default:return SaveDir(console);}}
 void ShowChoice(Entry e){
 if(emuPick==null)return;
 settingEmu=true;try{if(!emuPick.Items.Cast<string>().SequenceEqual(Players)){emuPick.Items.Clear();emuPick.Items.AddRange(Players);}emuPick.Enabled=console!=GB&&e!=null&&!viewingHidden;emuPick.SelectedIndex=e==null?-1:Array.IndexOf(Players,Player(e));}
 finally{settingEmu=false;}}
 void StoreChoice(Entry e,bool lime){StoreChoice(e,lime?"Lime3DS":"Azahar");}
 void StoreChoice(Entry e,string choice){
 if(!Players.Contains(choice))throw new InvalidOperationException("Emulador incompatible.");
 if(choice=="Lime3DS")EnsureLime();
 if(choice=="Citra"||choice=="melonDS")EnsureExtra(choice);
 SaveMarks(ChoiceFile(e,false),new[]{choice});}
 static void CopyDs(string source,string dest){
 byte[] original=File.ReadAllBytes(source);
 if(original.Length<524288||original.Length>525312)throw new IOException("Tamaño de guardado de DS incompatible.");
 var raw=original.Take(524288).ToArray();
 var check=SaveUtil.GetVariantSAV((byte[])raw.Clone());
 if(check==null||!check.ChecksumsValid)throw new IOException("No se pudo validar la partida de DS.");
 using(var output=new BinaryWriter(new FileStream(dest,FileMode.CreateNew,FileAccess.Write))){
 output.Write(raw);
 if(dest.EndsWith(".dsv",StringComparison.OrdinalIgnoreCase)){
 output.Write(System.Text.Encoding.ASCII.GetBytes("|<--Snip above here to create a raw sav by excluding this DeSmuME savedata footer:"));
 foreach(int n in new[]{524288,524288,6,3,524288,0})output.Write(n);
 output.Write(System.Text.Encoding.ASCII.GetBytes("|-DESMUME SAVE-|"));}}}
 void SwitchPlayer(){
 var e=Selected;if(settingEmu||e==null||viewingHidden||emuPick.SelectedIndex<0)return;
 string choice=Players[emuPick.SelectedIndex];bool lime=choice=="Lime3DS";if(choice==Player(e))return;
 try{
 CheckClosed();
 if(lime&&!File.Exists(LimeExe)&&!testing&&MessageBox.Show(this,"Lime3DS 2119.1 procede del ZIP de Google Drive. Su origen no se ha podido verificar con el proyecto oficial, que ya no recibe actualizaciones. ¿Prepararlo para esta partida?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){ShowChoice(e);return;}
 UseWaitCursor=true;StoreChoice(e,choice);RefreshLibrary(true);
 if(!testing)status.Text=Player(e)+" guardado para esta partida. Cada emulador conserva sus propios guardados.";
 }catch(Exception ex){ShowChoice(e);if(testing)throw;MessageBox.Show(ex.Message,Text);}finally{UseWaitCursor=false;}}
 void MatchSave(Entry row,List<Entry> candidates){
 var dir=TargetDir(row)+"\\";
 var best=candidates.FirstOrDefault(c=>c.key==row.key&&c.save.StartsWith(dir,StringComparison.OrdinalIgnoreCase));
 if(best!=null){row.save=best.save;row.time=best.time;}}
 string Emu(int i){
 if(i==1)return Included(1);
 var config=EmuFile(i)+".46";
 if(!testing&&File.Exists(config)){var path=File.ReadAllText(config);if(File.Exists(path))return path;}
 return Included(i);}
 string SaveDir(int i){
 string folder=Path.GetDirectoryName(Emu(i));
 if(i==0)return Path.Combine(folder,"Battery");
 return Path.Combine(Directory.Exists(Path.Combine(folder,"user"))?Path.Combine(folder,"user"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),Path.GetFileName(Emu(i)).Equals("citra-qt.exe",StringComparison.OrdinalIgnoreCase)?"Citra":"Azahar"),@"sdmc\Nintendo 3DS");}
 void EnsureBundle(int i){
 if(File.Exists(Included(i)))return;
 if(!Environment.Is64BitOperatingSystem)throw new Exception("Los emuladores incluidos requieren Windows de 64 bits.");
 string dir=Bundle(i),temp=dir+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(temp);
 var asm=Assembly.GetExecutingAssembly();
 using(var stream=asm.GetManifestResourceStream(i==0?"ds46.zip":"az46.zip"))
 using(var zip=new ZipArchive(stream))zip.ExtractToDirectory(temp);
 string sources=Path.Combine(temp,"Fuentes");Directory.CreateDirectory(sources);
 foreach(string item in i==0?new[]{"ds46.tar.xz"}:new[]{"azsrc46.tar.xz","Azahar-GPL.txt"}){
 using(var stream=asm.GetManifestResourceStream(item))
 using(var output=File.Create(Path.Combine(sources,item)))stream.CopyTo(output);}
 File.WriteAllText(Path.Combine(sources,"LEEME.txt"),(i==0?"DeSmuME 0.9.13 · GPL v2 o posterior · https://github.com/TASEmulators/desmume/releases/tag/release_0_9_13":"Azahar 2127.1.1 MXE · GPL v3 · https://github.com/azahar-emu/azahar/releases/tag/2127.1.1")+"\r\nEjecutable original sin modificar y código fuente correspondiente. Ilustraciones de PokeAPI/sprites, variocolor creados por DevMike123, JoseBaGra y Pokétwo. Pokémon pertenece a sus respectivos titulares.");
 if(i==1)Directory.CreateDirectory(Path.Combine(temp,@"azahar-windows-mxe-2127.1.1\user"));
 if(!Directory.Exists(dir))Directory.Move(temp,dir);
 else foreach(var f in Directory.GetFiles(temp,"*",SearchOption.AllDirectories)){
 var dest=Path.Combine(dir,f.Substring(temp.Length+1));Directory.CreateDirectory(Path.GetDirectoryName(dest));if(!File.Exists(dest))File.Copy(f,dest);}
 if(i==0)PresetDeS(dir);else Preset3DS(Path.GetDirectoryName(Included(i))); if(!File.Exists(Included(i)))throw new IOException("Falta el ejecutable del emulador.");}
 IEnumerable<string> SaveRoots(){
 string current=SaveDir(console);yield return current;
 if(console==0)yield return MelonSaves;else yield return CitraSaves;
 
 if(Emu(console)!=Included(console))yield break;
 string legacy=File.Exists(EmuFile(console))?File.ReadAllText(EmuFile(console)):defaults[console];
 if(console==0){if(File.Exists(legacy))yield return Path.Combine(Path.GetDirectoryName(legacy),"Battery");}
 else foreach(string name in new[]{"Azahar","Citra"})yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),name,@"sdmc\Nintendo 3DS");if(console==1)yield return LimeSaves;}
 bool ImportOld(Entry e){
 var dir=TargetDir(e);
 if(String.IsNullOrEmpty(e.save)||e.save.StartsWith(dir+"\\",StringComparison.OrdinalIgnoreCase))return true;
 string zero=new string('0',32);
 string dest=console==0?Path.Combine(dir,e.key+(Player(e)=="melonDS"?".sav":".dsv")):Path.Combine(dir,zero,zero,@"title\00040000",e.key,@"data\00000001\main");
 if(File.Exists(dest))throw new IOException("Ya existe una partida en el emulador integrado. Actualiza la biblioteca.");
 if(MessageBox.Show(this,"¿Copiar esta partida a "+Player(e)+" para continuar? El original se conservará. Los siguientes guardados se harán en la copia.",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return false;
 Directory.CreateDirectory(Path.GetDirectoryName(dest));
 var old=NoteFile(e);var next=NoteFile(new Entry{save=dest});
 foreach(string ext in new[]{"",".zonas"})if(File.Exists(old+ext)&&!File.Exists(next+ext))File.Copy(old+ext,next+ext);
 if(console==0)CopyDs(e.save,dest);else File.Copy(e.save,dest);return true;}
 void Register(int i,string rom){
 if(testing)return;Directory.CreateDirectory(LibraryDir);
 string list=RomList(i);if(!File.Exists(list)||!File.ReadAllLines(list).Contains(rom,StringComparer.OrdinalIgnoreCase))File.AppendAllText(list,rom+Environment.NewLine);}
 void Landing(){Cards(false);}
 static long ReadBE(byte[] b,int at,int count){
 long value=0;checked{for(int j=0;j<count;j++)value=value*256+b[at+j];}return value;}
 static long Aligned(long size){return checked((size+63)&~63L);}
 static void RequireCIA(bool ok,string error="Paquete CIA incompleto o incompatible."){if(!ok)throw new InvalidDataException(error);}
 static byte[] Block(FileStream f,long pos,int size){
 RequireCIA(pos>=0&&pos<=f.Length-size);
 f.Position=pos;var b=new byte[size];int n=0;
 while(n<size){int r=f.Read(b,n,size-n);if(r==0)throw new EndOfStreamException();n+=r;}return b;}
 sealed class Part{public int slot;public long offset,size;public byte[] header;public string file;}
 static List<Part> PlainParts(FileStream f){
 var head=Block(f,0,0x2020);RequireCIA(BitConverter.ToUInt32(head,0)==0x2020);
 long tmd=Aligned(0x2020)+Aligned(BitConverter.ToUInt32(head,8))+Aligned(BitConverter.ToUInt32(head,12));
 long length=BitConverter.ToUInt32(head,16),pos=tmd+Aligned(length);
 RequireCIA(length>=0xb34&&length<=0xb04+65536L*48);
 var meta=Block(f,tmd,(int)length);
 RequireCIA(ReadBE(meta,0,4)==0x10004&&ReadBE(meta,0x18c,4)==0x40000,"Selecciona un juego base de 3DS. No se admiten actualizaciones ni DLC.");
 int count=(int)ReadBE(meta,0x1de,2);
 RequireCIA(count>0&&count<=8&&length>=0xb04+count*48,"El juego debe tener entre una y ocho particiones compatibles.");
 var parts=new List<Part>();long total=0;
 const string encrypted="Solo se admiten juegos sin cifrar. No se ha creado ningún archivo.";
 for(int i=0;i<count;i++){
 int k=0xb04+48*i,index=(int)ReadBE(meta,k+4,2);
 RequireCIA((meta[k+7]&1)==0,encrypted);
 RequireCIA(index<8&&!parts.Any(p=>p.slot==index)&&(head[32]&(128>>index))!=0,"Faltan contenidos o hay particiones incompatibles.");
 long size=ReadBE(meta,k+8,8);
 RequireCIA(size>=512&&size%512==0&&size<=f.Length-pos&&size<=8589934592L-total);
 var h=Block(f,pos,512);
 RequireCIA(BitConverter.ToUInt32(h,256)==0x4843434e&&BitConverter.ToUInt32(h,260)*512L==size&&h[0x18e]==0,"El contenido no es una partición NCCH estándar.");
 RequireCIA((h[0x18f]&4)!=0,encrypted);
 if(index==0)RequireCIA((h[0x18d]&2)!=0&&BitConverter.ToUInt64(h,0x118)==(ulong)ReadBE(meta,0x18c,8)&&BitConverter.ToUInt32(h,0x1a4)>0,"El ejecutable del juego está ausente o no coincide con el paquete.");
 parts.Add(new Part{slot=index,offset=pos,size=size,header=h});pos+=size;total+=size;}
 RequireCIA(parts.Any(p=>p.slot==0)&&BitConverter.ToUInt64(head,24)==(ulong)total);
 return parts.OrderBy(p=>p.slot).ToList();}
 static byte[] CartHeader(List<Part> parts){
 var b=new byte[0x4000];var main=parts[0].header;
 System.Text.Encoding.ASCII.GetBytes("NCSD").CopyTo(b,0x100);
 Buffer.BlockCopy(main,0x118,b,0x108,8);
 b[0x18d]=1;for(int j=0x200;j<0x204;j++)b[j]=255;
 Buffer.BlockCopy(main,0x100,b,0x1100,256);
 uint units=32;
 foreach(var p in parts){
 int table=0x120+p.slot*8;
 BitConverter.GetBytes(units).CopyTo(b,table);
 BitConverter.GetBytes((uint)(p.size/512)).CopyTo(b,table+4);
 Buffer.BlockCopy(p.header,0x108,b,0x190+p.slot*8,8);
 units+=(uint)(p.size/512);}
 BitConverter.GetBytes(units).CopyTo(b,0x104);return b;}
 static void ConvertPlain(string source,string target,Action<int> progress,System.Threading.CancellationToken cancel){
 if(!IsCia(source)||!Path.GetExtension(target).Equals(".cci",StringComparison.OrdinalIgnoreCase))throw new IOException("Selecciona una entrada .cia y una salida .cci.");
 if(File.Exists(target))throw new IOException("El destino ya existe. Elige otro nombre para conservarlo.");
 using(var input=File.OpenRead(source)){
 var parts=PlainParts(input);var head=CartHeader(parts);long size=parts.Sum(p=>p.size),done=0;
 var temp=Path.Combine(Path.GetDirectoryName(target),Guid.NewGuid().ToString("N")+".tmp");
 int last=-1;var buffer=new byte[1024*1024];
 using(var hash=System.Security.Cryptography.SHA256.Create()){
 try{
 using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
 output.Write(head,0,head.Length);
 foreach(var p in parts){
 input.Position=p.offset;
 for(long left=p.size;left>0;){
 cancel.ThrowIfCancellationRequested();
 int n=input.Read(buffer,0,(int)Math.Min(left,buffer.Length));if(n==0)throw new EndOfStreamException();
 hash.TransformBlock(buffer,0,n,buffer,0);output.Write(buffer,0,n);left-=n;done+=n;
 int pct=(int)(done*75/size);if(pct!=last)progress(last=pct);}}
 output.Flush(true);}
 hash.TransformFinalBlock(buffer,0,0);var expected=hash.Hash;hash.Initialize();
 using(var output=File.OpenRead(temp)){
 RequireCIA(output.Length==size+head.Length&&Block(output,0,head.Length).SequenceEqual(head),"Cabecera de salida incorrecta.");
 int n;while((n=output.Read(buffer,0,buffer.Length))>0){
 cancel.ThrowIfCancellationRequested();hash.TransformBlock(buffer,0,n,buffer,0);int pct=75+(int)((output.Position-head.Length)*24/size);if(pct!=last)progress(last=pct);}
 hash.TransformFinalBlock(buffer,0,0);RequireCIA(hash.Hash.SequenceEqual(expected),"La copia no coincide con el contenido original.");}
 cancel.ThrowIfCancellationRequested();File.Move(temp,target);progress(100);
 }finally{if(File.Exists(temp))File.Delete(temp);}}}}
 sealed class PackageInfo{public string kind="",titleId="";public bool encrypted;public int parts,version;}
 static string HexId(long value,int digits){return value.ToString("x"+digits,System.Globalization.CultureInfo.InvariantCulture);}
 static PackageInfo InspectPackage(string path){
 string ext=Path.GetExtension(path).ToLowerInvariant();
 if(ext==".cia"){
 using(var f=File.OpenRead(path)){
 try{
 var head=Block(f,0,0x2020);RequireCIA(BitConverter.ToUInt32(head,0)==0x2020,"El archivo no es un paquete CIA válido.");
 long offset=checked(Aligned(0x2020)+Aligned(BitConverter.ToUInt32(head,8))+Aligned(BitConverter.ToUInt32(head,12)));
 int length=checked((int)BitConverter.ToUInt32(head,16));long pos=checked(offset+Aligned(length));
 RequireCIA(length>=0xb34&&length<=0xb04+65536L*48,"El paquete CIA está incompleto o no es compatible.");
 var meta=Block(f,offset,length);
 RequireCIA(ReadBE(meta,0,4)==0x10004,"El paquete CIA no tiene un manifiesto TMD compatible.");
 long prefix=ReadBE(meta,0x18c,4);int count=(int)ReadBE(meta,0x1de,2);
 RequireCIA(count>0&&count<=64&&length>=0xb04+count*48,"El paquete CIA no contiene particiones compatibles.");
 var info=new PackageInfo{titleId=HexId(ReadBE(meta,0x18c,8),16),parts=count,version=(int)ReadBE(meta,0x1dc,2)};
 info.kind=prefix==0x40000?"base":prefix==0x4000e?"patch":prefix==0x4008c?"dlc":"otro";
 RequireCIA(info.kind!="otro","Solo se admiten juegos base, actualizaciones o DLC de Nintendo 3DS.");
 for(int i=0;i<count;i++){
 int k=0xb04+48*i;bool sealedPart=(meta[k+7]&1)!=0;long size=ReadBE(meta,k+8,8);
 RequireCIA(size>=512&&size%512==0&&pos<=f.Length-size,"El paquete CIA contiene un contenido fuera de rango.");
 if(sealedPart)info.encrypted=true;
 else{
 var h=Block(f,pos,512);
 RequireCIA(BitConverter.ToUInt32(h,256)==0x4843434e&&BitConverter.ToUInt32(h,260)*512L==size,"El contenido del paquete CIA no es una partición NCCH estándar.");
 if((h[0x18f]&4)==0)info.encrypted=true;
 }
 pos+=size;
 }
 return info;
 }catch(OverflowException){throw new InvalidDataException("El paquete CIA está dañado o no es compatible.");}
 }
 }
 if(ext==".3ds"){
 using(var f=File.OpenRead(path)){
 try{
 RequireCIA(f.Length>=0x4000,"La imagen 3DS está incompleta.");
 var head=Block(f,0,0x4000);
 RequireCIA(System.Text.Encoding.ASCII.GetString(head,0x100,4)=="NCSD","El archivo no es una imagen 3DS (NCSD) válida.");
 var info=new PackageInfo{kind="3ds"};
 for(int i=0;i<8;i++){
 long off=BitConverter.ToUInt32(head,0x120+i*8)*512L,size=BitConverter.ToUInt32(head,0x124+i*8)*512L;
 if(size==0)continue;
 RequireCIA(off>=0x4000&&size>=512&&off<=f.Length-size,"La imagen 3DS contiene una partición fuera de rango.");
 var h=Block(f,off,512);
 RequireCIA(BitConverter.ToUInt32(h,256)==0x4843434e,"La imagen 3DS contiene una partición NCCH no válida.");
 if(i==0)info.titleId=BitConverter.ToUInt32(h,0x118).ToString("x8");
 if((h[0x18f]&4)==0)info.encrypted=true;info.parts++;
 }
 RequireCIA(info.parts>0,"La imagen 3DS no contiene particiones utilizables.");return info;
 }catch(OverflowException){throw new InvalidDataException("La imagen 3DS está dañada o no es compatible.");}
 }
 }
 throw new InvalidDataException("Selecciona un paquete .cia o una imagen .3ds.");
 }
 static bool CanConvert(PackageInfo i){return i.kind=="base"||i.kind=="3ds"||i.encrypted;}
 static string Describe(PackageInfo i){
 if(i.kind=="3ds")return i.encrypted?"Imagen 3DS cifrada · se descifrará y recortará como .3ds":"Imagen 3DS sin cifrar · se recortará y empaquetará como .3ds";
 if(i.kind=="base")return i.encrypted?"Juego base cifrado · se descifrará y convertirá a .cci":"Juego base sin cifrar · se copiará a .cci con verificación";
 if(i.kind=="patch")return i.encrypted?"Actualización cifrada · se descifrará a un .cia instalable":"Actualización ya descifrada · instálala directamente en el emulador";
 return i.encrypted?"DLC cifrado · se descifrará a un .cia instalable":"DLC ya descifrado · instálalo directamente en el emulador";
 }
 static string TargetExtension(PackageInfo i){return i.kind=="base"?".cci":i.kind=="3ds"?".3ds":".cia";}
 static string SuggestedTarget(string source,PackageInfo i){
 if(i.kind=="base")return Path.ChangeExtension(source,".cci");
 return Path.Combine(Path.GetDirectoryName(source),Path.GetFileNameWithoutExtension(source)+(i.kind=="3ds"?"-decrypted.3ds":"-decrypted.cia"));
 }
 string Tools3dsDir{get{return Path.Combine(root,"Herramientas","3DSConversor-1");}}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateHardLink(string newLink,string existing,IntPtr security);
 static void LinkOrCopy(string source,string dest){
 if(File.Exists(dest))throw new IOException("La carpeta de trabajo contiene un archivo repetido.");
 if(!CreateHardLink(dest,source,IntPtr.Zero))File.Copy(source,dest,false);
 }
 void Ensure3dsTools(){
 string[] names={"decrypt.exe","ctrtool.exe","makerom.exe"};string dir=Tools3dsDir;
 if(names.All(n=>File.Exists(Path.Combine(dir,n))))return;
 Directory.CreateDirectory(Path.GetDirectoryName(dir));
 string tmp=dir+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(tmp);
 try{
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("3dsconv.zip")){
 if(stream==null)throw new IOException("No se encontraron las herramientas 3DS integradas.");
 using(var zip=new ZipArchive(stream))zip.ExtractToDirectory(tmp);}
 if(!names.All(n=>File.Exists(Path.Combine(tmp,n))))throw new IOException("El paquete de herramientas 3DS está incompleto.");
 if(!Directory.Exists(dir))Directory.Move(tmp,dir);
 else foreach(string f in Directory.GetFiles(tmp)){string dest=Path.Combine(dir,Path.GetFileName(f));if(!File.Exists(dest))File.Copy(f,dest);}
 }finally{if(Directory.Exists(tmp))try{Directory.Delete(tmp,true);}catch{}}
 if(!names.All(n=>File.Exists(Path.Combine(dir,n))))throw new IOException("No se pudieron preparar las herramientas 3DS.");
 }
 string SaveConversionLog(string log){
 try{string dir=Path.Combine(root,"Registros");Directory.CreateDirectory(dir);string file=Path.Combine(dir,"conversor-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".txt");File.WriteAllText(file,log??"",new System.Text.UTF8Encoding(false));return file;}catch{return "";}
 }
 static int RunTool(string exe,string args,string cwd,StringBuilder log,CancellationToken cancel){
 lock(log)log.AppendLine("> "+Path.GetFileName(exe)+(args==""?"":" "+args));
 var psi=new ProcessStartInfo{FileName=exe,Arguments=args,WorkingDirectory=cwd,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
 using(var proc=new Process{StartInfo=psi}){
 DataReceivedEventHandler read=delegate(object s,DataReceivedEventArgs e){if(e.Data!=null)lock(log)log.AppendLine(e.Data);};
 proc.OutputDataReceived+=read;proc.ErrorDataReceived+=read;
 try{proc.Start();}catch(Exception ex){throw new IOException("No se pudo iniciar "+Path.GetFileName(exe)+". "+ex.Message,ex);}
 proc.StandardInput.WriteLine();proc.StandardInput.Close();proc.BeginOutputReadLine();proc.BeginErrorReadLine();
 while(true){
 if(cancel.IsCancellationRequested){
 try{var kill=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/PID "+proc.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true});if(kill!=null)kill.WaitForExit(5000);}catch{}
 try{if(!proc.HasExited)proc.Kill();}catch{}
 throw new OperationCanceledException(cancel);
 }
 if(proc.WaitForExit(100))break;
 }
 proc.WaitForExit();return proc.ExitCode;
 }
 }
 static List<Part> DecryptedParts(string job,string prefix,bool named){
 var found=new Dictionary<int,Part>();string[] names={"Main","Manual","DownloadPlay","Partition4","Partition5","Partition6","N3DSUpdateData","UpdateData"};
 foreach(string file in Directory.GetFiles(job,prefix+".*.ncch")){
 string suffix=Path.GetFileName(file).Substring(prefix.Length+1);suffix=suffix.Substring(0,suffix.Length-5);int slot;
 if(named){int n=Array.IndexOf(names,suffix);if(n>=0)slot=n;else if(!Int32.TryParse(suffix,out slot))continue;}
 else if(!Int32.TryParse(suffix,out slot))continue;
 RequireCIA(slot>=0&&slot<8&&!found.ContainsKey(slot),"El descifrador produjo particiones incompatibles o repetidas.");
 long length=new FileInfo(file).Length;
 using(var f=File.OpenRead(file)){
 RequireCIA(length>=512,"Una partición descifrada está incompleta.");
 var h=Block(f,0,512);
 RequireCIA(BitConverter.ToUInt32(h,256)==0x4843434e&&BitConverter.ToUInt32(h,0x104)*512L<=length,"Una partición descifrada no es NCCH.");
 RequireCIA((h[0x18f]&4)!=0,"El contenido sigue cifrado. La herramienta no pudo descifrarlo.");}
 found.Add(slot,new Part{slot=slot,size=length,file=Path.GetFileName(file)});
 }
 RequireCIA(found.Count>0,"El descifrador no generó ninguna partición. Comprueba que sea una copia compatible y sin daños.");
 return found.Values.OrderBy(p=>p.slot).ToList();
 }
 static void ValidateCart(string path){
 using(var f=File.OpenRead(path)){
 try{
 RequireCIA(f.Length>=0x4000,"La imagen generada está incompleta.");
 var h=Block(f,0,0x4000);RequireCIA(System.Text.Encoding.ASCII.GetString(h,0x100,4)=="NCSD","La imagen generada no tiene cabecera NCSD.");
 int count=0;long maxEnd=0;
 for(int i=0;i<8;i++){
 long off=BitConverter.ToUInt32(h,0x120+i*8)*512L,size=BitConverter.ToUInt32(h,0x124+i*8)*512L;if(size==0)continue;
 RequireCIA(off>=0x4000&&size>=512&&off<=f.Length-size,"La imagen generada contiene una partición fuera de rango.");
 var nh=Block(f,off,512);RequireCIA(BitConverter.ToUInt32(nh,256)==0x4843434e&&(nh[0x18f]&4)!=0,"La imagen generada conserva contenido cifrado o dañado.");count++;if(off+size>maxEnd)maxEnd=off+size;
 }
 RequireCIA(count>0&&maxEnd<=f.Length&&f.Length-maxEnd<0x100000,"El tamaño de la imagen generada no coincide con sus particiones.");
 }catch(OverflowException){throw new InvalidDataException("La imagen generada está dañada.");}
 }
 }
 static void ValidateDecryptedCia(string path){
 using(var f=File.OpenRead(path)){
 try{
 var head=Block(f,0,0x2020);RequireCIA(BitConverter.ToUInt32(head,0)==0x2020,"El CIA generado no es válido.");
 long offset=checked(Aligned(0x2020)+Aligned(BitConverter.ToUInt32(head,8))+Aligned(BitConverter.ToUInt32(head,12)));int length=checked((int)BitConverter.ToUInt32(head,16));
 RequireCIA(length>=0xb34&&length<=0xb04+65536L*48,"El CIA generado tiene un manifiesto incompatible.");
 var meta=Block(f,offset,length);RequireCIA(ReadBE(meta,0,4)==0x10004,"El CIA generado no tiene un TMD compatible.");
 int count=(int)ReadBE(meta,0x1de,2);long pos=checked(offset+Aligned(length));
 RequireCIA(count>0&&count<=64&&length>=0xb04+count*48&&pos<=f.Length,"El CIA generado está incompleto.");
 for(int i=0;i<count;i++){
 long size=ReadBE(meta,0xb04+48*i+8,8);RequireCIA(size>=512&&size%512==0&&pos<=f.Length-size,"El CIA generado contiene un contenido fuera de rango.");
 var h=Block(f,pos,512);RequireCIA(BitConverter.ToUInt32(h,256)==0x4843434e&&BitConverter.ToUInt32(h,260)*512L==size&&(h[0x18f]&4)!=0,"El CIA generado conserva contenido cifrado o dañado.");pos+=size;
 }
 RequireCIA(pos==f.Length,"El tamaño del CIA generado no coincide con su manifiesto.");
 }catch(OverflowException){throw new InvalidDataException("El CIA generado está dañado.");}
 }
 }
 void ConvertWithTools(string source,string target,PackageInfo info,Action<string> progress,CancellationToken cancel){
 string ext=Path.GetExtension(target).ToLowerInvariant();
 if(info.kind=="base"&&ext!=".cci")throw new IOException("La salida de un juego base debe ser .cci.");
 if((info.kind=="patch"||info.kind=="dlc")&&ext!=".cia")throw new IOException("La salida de una actualización o DLC debe ser .cia.");
 if(info.kind=="3ds"&&ext!=".3ds"&&ext!=".cci")throw new IOException("La salida de una imagen 3DS debe ser .3ds o .cci.");
 if(File.Exists(target))throw new IOException("El destino ya existe. Elige otro nombre para conservarlo.");
 cancel.ThrowIfCancellationRequested();Ensure3dsTools();
 var log=new StringBuilder();log.AppendLine("PokeRando 4.15 · Conversor 3DS");log.AppendLine("Origen: "+source);log.AppendLine("Destino: "+target);log.AppendLine("Tipo: "+info.kind+(info.encrypted?" cifrado":" sin cifrar")+" · Title ID "+info.titleId);
 string job=Path.Combine(Path.GetTempPath(),"PokeRando-3DS-"+Guid.NewGuid().ToString("N"));
 try{
 Directory.CreateDirectory(job);string inputName="entrada"+(info.kind=="3ds"?".3ds":".cia");
 progress("Preparando la copia de trabajo…");
 LinkOrCopy(source,Path.Combine(job,inputName));
 foreach(string tool in new[]{"decrypt.exe","ctrtool.exe","makerom.exe"})LinkOrCopy(Path.Combine(Tools3dsDir,tool),Path.Combine(job,tool));
 string seedDb=Path.Combine(Tools3dsDir,"seeddb.bin");if(File.Exists(seedDb))LinkOrCopy(seedDb,Path.Combine(job,"seeddb.bin"));
 cancel.ThrowIfCancellationRequested();
 progress(info.encrypted?"Paso 1 de "+(info.kind=="3ds"?"2":"3")+" · Descifrando el contenido…":"Paso 1 de 2 · Extrayendo las particiones…");
 int code=RunTool(Path.Combine(job,"decrypt.exe"),inputName,job,log,cancel);
 if(code!=0)throw new IOException("El descifrador 3DS terminó con error (código "+code+").");
 var parts=DecryptedParts(job,"entrada",info.kind=="3ds");cancel.ThrowIfCancellationRequested();
 string outputName;
 if(info.kind=="base"){
 progress("Paso 2 de 3 · Empaquetando el paquete intermedio…");
 var a=new StringBuilder("-f cia -ignoresign -target p -o intermedio.cia");
 for(int i=0;i<parts.Count;i++)a.Append(" -i \""+parts[i].file+":"+i+":"+i+"\"");
 code=RunTool(Path.Combine(job,"makerom.exe"),a.ToString(),job,log,cancel);
 if(code!=0||!File.Exists(Path.Combine(job,"intermedio.cia")))throw new IOException("makerom no pudo crear el paquete CIA intermedio (código "+code+").");
 cancel.ThrowIfCancellationRequested();progress("Paso 3 de 3 · Generando la imagen CCI…");outputName="salida.cci";
 code=RunTool(Path.Combine(job,"makerom.exe"),"-ciatocci intermedio.cia -o "+outputName,job,log,cancel);
 if(code!=0||!File.Exists(Path.Combine(job,outputName)))throw new IOException("makerom no pudo convertir el paquete a CCI (código "+code+").");
 File.Delete(Path.Combine(job,"intermedio.cia"));
 }else if(info.kind=="3ds"){
 progress("Paso 2 de 2 · Empaquetando la imagen 3DS…");outputName="salida"+(ext==".cci"?".cci":".3ds");
 var a=new StringBuilder("-f cci -ignoresign -target p -o "+outputName);
 foreach(var p in parts)a.Append(" -i \""+p.file+":"+p.slot+":"+p.slot+"\"");
 code=RunTool(Path.Combine(job,"makerom.exe"),a.ToString(),job,log,cancel);
 if(code!=0||!File.Exists(Path.Combine(job,outputName)))throw new IOException("makerom no pudo crear la imagen 3DS (código "+code+").");
 }else{
 progress("Paso 2 de 3 · Leyendo el manifiesto TMD…");
 code=RunTool(Path.Combine(job,"ctrtool.exe"),"-tmd "+inputName,job,log,cancel);
 if(code!=0)throw new IOException("ctrtool no pudo leer el manifiesto TMD (código "+code+").");
 var ids=new List<uint>();lock(log)foreach(Match m in Regex.Matches(log.ToString(),@"^\s*Content id:\s+([0-9A-Fa-f]{8})\s*$",RegexOptions.Multiline))ids.Add(UInt32.Parse(m.Groups[1].Value,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture));
 if(ids.Count<parts.Count)throw new IOException("El manifiesto TMD no coincide con las particiones descifradas.");
 progress("Paso 3 de 3 · Empaquetando el paquete CIA…");outputName="salida.cia";
 var a=new StringBuilder("-f cia"+(info.kind=="dlc"?" -dlc":"")+" -ignoresign -target p -ver "+info.version+" -o "+outputName);
 for(int i=0;i<parts.Count;i++)a.Append(" -i \""+parts[i].file+":"+i+":"+ids[i]+"\"");
 code=RunTool(Path.Combine(job,"makerom.exe"),a.ToString(),job,log,cancel);
 if(code!=0||!File.Exists(Path.Combine(job,outputName)))throw new IOException("makerom no pudo crear el CIA descifrado (código "+code+").");
 }
 cancel.ThrowIfCancellationRequested();progress("Comprobando el archivo generado…");
 string generated=Path.Combine(job,outputName);
 if(info.kind=="base"||info.kind=="3ds")ValidateCart(generated);else ValidateDecryptedCia(generated);
 cancel.ThrowIfCancellationRequested();
 if(File.Exists(target)||String.Equals(Path.GetFullPath(source),Path.GetFullPath(target),StringComparison.OrdinalIgnoreCase))throw new IOException("El destino ya existe. Elige otro nombre para conservarlo.");
 if(String.Equals(Path.GetPathRoot(Path.GetFullPath(target)),Path.GetPathRoot(Path.GetFullPath(job)),StringComparison.OrdinalIgnoreCase))File.Move(generated,target);
 else try{File.Copy(generated,target,false);File.Delete(generated);}catch{if(File.Exists(target))try{File.Delete(target);}catch{};throw;}
 }catch(OperationCanceledException){throw;}
 catch(Exception ex){
 string saved=SaveConversionLog(log.ToString()),message=ex.Message;
 if(saved!=""&&message.IndexOf("Registro",StringComparison.Ordinal)<0)message+="\n\nSe guardó un registro técnico en:\n"+saved;
 throw new IOException(message,ex);
 }finally{try{if(Directory.Exists(job))Directory.Delete(job,true);}catch{}}
 }
 void ConvertAny(string source,string target,PackageInfo info,Action<int> copied,Action<string> stage,CancellationToken cancel){
 if(info==null)throw new InvalidDataException("Selecciona primero un archivo de origen.");
 if(!File.Exists(source))throw new FileNotFoundException("No se encontró el archivo de origen.",source);
 if(info.kind=="base"&&!info.encrypted){ConvertPlain(source,target,copied,cancel);return;}
 if(info.kind=="base"||info.kind=="3ds"||info.encrypted){ConvertWithTools(source,target,info,stage,cancel);return;}
 throw new IOException("Este paquete ya está sin cifrar. Instálalo directamente en el emulador; no necesita conversión.");
 }
 System.Threading.CancellationTokenSource converting;
 protected override void OnFormClosing(FormClosingEventArgs e){
 if(converting!=null){e.Cancel=true;converting.Cancel();status.Text="Cancelando la conversión…";}base.OnFormClosing(e);}
 void Converter(){
 choosePlay=false;Page("Conversor","Nintendo 3DS    /    Descifra tus copias y convierte entre CIA, CCI y 3DS");
 Btn("←  Inicio",34,600,154,Landing).Name="back";
 var panel=new Panel{Bounds=new Rectangle(34,155,992,382),BackColor=C("#1D2638")};Controls.Add(panel);
 var paths=new string[2];var labels=new Label[2];var select=new Button[2];PackageInfo info=null;Button go=null;
 for(int i=0;i<2;i++){
 int y=184+100*i;
 Write(panel,i==0?"JUEGO DE ORIGEN   ·   .CIA o .3DS":"ARCHIVO DE SALIDA",23,22+100*i,10,"#61E5C2",true);
 var l=labels[i]=Write(panel,i==0?"Elige una copia propia de Nintendo 3DS.":"Se propondrá un nombre junto al original.",23,52+100*i,11,"#FFFFFF",false);
 l.AutoSize=false;l.Size=new Size(691,35);l.AutoEllipsis=true;l.UseMnemonic=false;
 select[i]=Btn(i==0?"Seleccionar archivo":"Elegir destino",776,y,222,delegate{},false);panel.Controls.Add(select[i]);select[i].Location=new Point(742,y-155);
 }
 select[1].Enabled=false;
 var mode=Write(panel,"",23,196,11,"#61E5C2",true);
 Write(panel,"Se conserva el original. Usa solo copias propias y legales.",23,222,11,"#CAD5E6",false);
 Write(panel,"Algunos juegos con cifrado por semilla (9.6+) necesitan seeddb.bin opcional.",23,245,10,"#A7B7D1",false);
 var bar=new ProgressBar{Bounds=new Rectangle(25,270,938,16),Style=ProgressBarStyle.Continuous};panel.Controls.Add(bar);
 var label=Write(panel,"Esperando un archivo",23,300,11,"#61E5C2",true);
 var open=Btn("Abrir carpeta",560,600,192,delegate{Process.Start("explorer.exe","/select,"+Q(paths[1]));});open.Visible=false;
 Action refresh=delegate{
 if(info==null||paths[0]==null||paths[1]==null)return;
 bool ready=File.Exists(paths[0])&&!String.Equals(Path.GetFullPath(paths[0]),Path.GetFullPath(paths[1]),StringComparison.OrdinalIgnoreCase)&&CanConvert(info);
 if(go!=null)go.Enabled=ready&&!File.Exists(paths[1]);
 if(!CanConvert(info))status.Text="Este archivo ya está sin cifrar. Puedes usarlo directamente en el emulador.";
 else if(File.Exists(paths[1]))status.Text="El archivo de destino ya existe. Elige otro nombre para conservarlo.";
 else status.Text=(info.kind=="base"&&!info.encrypted)?"Listo para copiar y verificar.":"Listo para descifrar y convertir.";
 };
 select[0].Click+=delegate{
 using(var d=new OpenFileDialog{Title="Elige una copia propia de Nintendo 3DS",Filter="Copias de Nintendo 3DS|*.cia;*.3ds|Paquete CIA|*.cia|Imagen 3DS|*.3ds"}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 PackageInfo next;try{next=InspectPackage(d.FileName);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Conversor");return;}
 info=next;paths[0]=d.FileName;paths[1]=SuggestedTarget(paths[0],info);
 labels[0].Text=paths[0];labels[1].Text=paths[1];help.SetToolTip(labels[0],paths[0]);help.SetToolTip(labels[1],paths[1]);
 mode.Text=Describe(info);open.Visible=false;bar.Style=ProgressBarStyle.Continuous;bar.Value=0;label.Text="Esperando conversión";select[1].Enabled=true;refresh();
 }
 };
 select[1].Click+=delegate{
 if(paths[0]==null||info==null)return;
 using(var d=new SaveFileDialog{Filter=info.kind=="base"?"Imagen CCI de Nintendo 3DS|*.cci":info.kind=="3ds"?"Imagen 3DS o CCI|*.3ds;*.cci":"Paquete CIA|*.cia",DefaultExt=TargetExtension(info).TrimStart('.'),FileName=Path.GetFileName(paths[1]),InitialDirectory=Path.GetDirectoryName(paths[1]),OverwritePrompt=false}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 paths[1]=d.FileName;labels[1].Text=paths[1];help.SetToolTip(labels[1],paths[1]);open.Visible=false;bar.Style=ProgressBarStyle.Continuous;bar.Value=0;label.Text="Esperando conversión";refresh();
 }
 };
 go=Btn("Convertir",767,600,258,()=>{},true);go.Name="go";go.Enabled=false;
 go.Click+=async delegate{
 if(converting!=null){converting.Cancel();return;}
 if(info==null||paths[0]==null||paths[1]==null)return;
 converting=new System.Threading.CancellationTokenSource();var token=converting.Token;var chosen=info;
 Controls["back"].Enabled=select[0].Enabled=select[1].Enabled=open.Visible=false;go.Text="Cancelar";status.Text="";bar.Style=ProgressBarStyle.Continuous;bar.Value=0;label.Text="Comprobando el archivo…";
 IProgress<int> progress=new Progress<int>(v=>{if(converting!=null&&chosen.kind=="base"&&!chosen.encrypted){bar.Value=v;label.Text=(v<75?"Copiando":"Verificando")+"   ·   "+v+" %";}});
 IProgress<string> stage=new Progress<string>(s=>{if(converting!=null){label.Text=s;bar.Style=ProgressBarStyle.Marquee;}});
 bool ok=false;
 try{await Task.Run(()=>ConvertAny(paths[0],paths[1],chosen,progress.Report,stage.Report,token));ok=true;bar.Style=ProgressBarStyle.Continuous;bar.Value=100;label.Text="Conversión completada";open.Visible=true;status.Text="Archivo guardado. Puedes seleccionarlo en Jugar o Randomizar.";}
 catch(OperationCanceledException){bar.Style=ProgressBarStyle.Continuous;bar.Value=0;label.Text="Conversión cancelada";status.Text="No se modificó el archivo original.";}
 catch(Exception ex){bar.Style=ProgressBarStyle.Continuous;bar.Value=0;label.Text="No se pudo convertir";MessageBox.Show(this,ex.Message,"Conversor");}
 finally{converting.Dispose();converting=null;Controls["back"].Enabled=select[0].Enabled=select[1].Enabled=true;go.Text="Convertir";refresh();if(ok){go.Enabled=false;status.Text="Archivo guardado. Puedes seleccionarlo en Jugar o Randomizar.";}}
 };
 FitWindow();
 }
 void Cards(bool choose,bool dual=false){
 Page(choose?"Jugar":"PokePigeon",choose?"Elige una consola para ver tus partidas y continuar la aventura.":"Elige qué quieres hacer.");
 string[] titles=choose&&!dual?new[]{"Game Boy","DS y 3DS","Switch"}:choose?new[]{"Nintendo DS","Nintendo 3DS"}:new[]{"Jugar","Randomizar","Conversor"};
 int width=dual?488:320;
 for(int j=0;j<titles.Length;j++){int i=j;int x=34+(width+16)*i;
 var p=!dual?(Panel)new ConsolaTarjeta{Tipo=i,Inicio=!choose,Location=new Point(x,171),Size=new Size(width,244),BackColor=C("#1D2638")}:new Panel{Location=new Point(x,171),Size=new Size(width,244),BackColor=C("#1D2638")};Controls.Add(p);
 Write(p,choose&&!dual?new[]{"MGBA","DeSmuME  ·  melonDS\r\nAzahar  ·  Lime3DS  ·  Citra","RYUJINX"}[i]:choose?(i==1?"AZAHAR   /   LIME3DS   /   CITRA":"DESMUME   /   MELONDS"):new[]{"BIBLIOTECA","NUEVA PARTIDA","NINTENDO 3DS"}[i],23,24,11,colors[i],true);
 Write(p,titles[i],20,78,choose?25:22,"#FFFFFF",true);
 if(!choose||dual)Write(p,choose&&!dual?new[]{"GB, Color y Advance","Generaciones IV a VII","Biblioteca de Ryujinx"}[i]:choose?(i==0?"Generaciones IV y V":"Generaciones VI y VII"):new[]{"Continúa tu partida.","Elige tus reglas.","Descifra y convierte CIA, CCI y 3DS."}[i],23,151,12,"#CAD5E6",false);
 if(!choose||dual)Write(p,choose&&!dual?new[]{"Generaciones I a III","Todos tus juegos y partidas","Emulador instalado en tu PC"}[i]:choose?"Emulador incluido   ·   Windows 64 bits":new[]{"GB   /   DS   /   Switch","GB   /   DS   /   3DS   /   Switch","CIA   /   CCI   /   3DS"}[i],23,196,10,"#A7B7D1",false);
 Btn(choose&&i==2?"Ver emulador   →":choose?"Ver partidas   →":titles[i]+"   →",x,425,width,()=>{if(choose&&!dual)PlayGroup(i);else if(choose)Library(i);else if(i==0)Cards(true);else if(i==1)Home();else Converter();},true);}
 if(!dual)AgregarPalomas(538,!choose);
 if(dual)Btn("←  Consolas",34,538,150,()=>Cards(true));else if(choose)Btn("←  Inicio",34,538,150,Landing);else { Btn("Copias de seguridad",34,538,240,AbrirCopias); Btn("Buscar actualizaciones",290,538,225,BuscarActualizaciones); }
 FitWindow();}
 class Entry{
 public int device=-1;
 public string save="",rom="",title="",key=""; public DateTime time; public string display="";
 public override string ToString(){return (device==0?"[DS]  ":device==1?"[3DS]  ":"")+(display==""?title:display);}}
 ListBox library;

 static readonly Dictionary<string,Bitmap> sprites=new Dictionary<string,Bitmap>();
 static readonly Lazy<ZipArchive> icons=new Lazy<ZipArchive>(()=>new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("sprites41.zip")));
 bool boxes,changingBox;
 int boxIndex=-1;
 Button boxView,prevBox,nextBox;
 ComboBox boxList;
 void ChangeBox(int step){
 if(boxList.Items.Count==0)return;
 boxList.SelectedIndex=(boxIndex+step+boxList.Items.Count)%boxList.Items.Count;}
 void RenderBoxes(SaveFile sav){
 if(!sav.HasBox||sav.BoxCount<1||sav.BoxSlotCount<1||sav.BoxSlotCount>30){status.Text="Este guardado no permite mostrar cajas.";return;}
 var slots=sav.BoxData;
 if(boxIndex<0||boxIndex>=sav.BoxCount)boxIndex=Math.Max(0,Math.Min(sav.CurrentBox,sav.BoxCount-1));
 changingBox=true;
 try{
 boxList.Items.Clear();
 for(int i=0;i<sav.BoxCount;i++){
 string name=sav.GetBoxName(i);
 boxList.Items.Add(String.IsNullOrWhiteSpace(name)?"Caja "+(i+1):name.Trim());}
 boxList.SelectedIndex=boxIndex;
 }finally{changingBox=false;}
 boxList.Visible=prevBox.Visible=nextBox.Visible=true;
 int slotsN=sav.BoxSlotCount,colsN=slotsN==20?5:6,rowsN=(slotsN+colsN-1)/colsN;int gap=Math.Max(2,details.Height/75),h=details.Height/rowsN,w=Math.Min(details.Width/colsN,h*2),start=(details.Width-colsN*w)/2;
 int occupied=0;
 for(int k=0;k<slotsN;k++){
 var p=slots[boxIndex*slotsN+k];if(p!=null&&(p.Species==0||!p.Valid))p=null;
 var cell=Tile(details,p,"Caja "+(boxIndex+1),p==null?"Vacío":Place(p),true,new Rectangle(start+k%colsN*w,k/colsN*h,w-gap,h-gap),k+k/colsN);
 if(p==null)cell.Enabled=false;else{occupied++;help.SetToolTip(cell,null);}}
 status.Text="Caja "+(boxIndex+1)+" de "+sav.BoxCount+"     ·     "+occupied+" / "+slotsN+"     ·     Pulsa un Pokémon para ver su ficha.";}
 static readonly Lazy<ZipArchive> shiny=new Lazy<ZipArchive>(()=>new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("shiny46.zip")));
 static string ShinyKey(PKM m){
 int f=m.AltForm,n=m.Species;
 if(f>0){
 int[] alola={19,20,0,0,0,0,0,0,0,26,27,28,37,38,50,51,52,53,74,75,76,88,89,103,105};
 int idx=Array.IndexOf(alola,n);
 if(idx>=0)return (10091+idx).ToString();
 if(n==741&&f<=3)return (10122+f).ToString();
 if(n==745&&f<=2)return f==1?"10126":"10152";
 if(n==800&&f<=3)return (10154+f).ToString();
 if(n==386&&f<=3)return (10000+f).ToString();
 if(n==413&&f<=2)return (10003+f).ToString();
 if(n==479&&f<=5)return (10007+f).ToString();
 if(n==487)return "10007";if(n==492)return "10006";
 if(n==646&&f<=2)return f==1?"10023":"10022";
 if(n==641)return "10019";if(n==642)return "10020";if(n==645)return "10021";
 if(n==718&&(f==1||f==2))return "10118";
 }
 return n.ToString();}
 static readonly Lazy<ZipArchive> imagenesHD=new Lazy<ZipArchive>(()=>new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("pokemon-hd.zip")));
 static Bitmap Sprite(PKM m){
 if(m.IsEgg){
  Bitmap cached;if(sprites.TryGetValue("hd/huevo",out cached))return cached;
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("huevo-home.png"))
  using(var bmp=new Bitmap(stream)){
   int x=bmp.Width,y=bmp.Height,r=-1,b=-1;
   for(int i=0;i<bmp.Width;i++)for(int j=0;j<bmp.Height;j++)if(bmp.GetPixel(i,j).A>12){x=Math.Min(x,i);y=Math.Min(y,j);r=Math.Max(i,r);b=Math.Max(j,b);}
   if(r>=x){cached=bmp.Clone(Rectangle.FromLTRB(x,y,r+1,b+1),System.Drawing.Imaging.PixelFormat.Format32bppArgb);sprites["hd/huevo"]=cached;return cached;}
  }
 }
 if(!m.IsEgg){
  string id=ShinyKey(m),prefijo=Sparkle(m)?"shiny/":"";
  string hd=prefijo+id+".png";
  var entrada=imagenesHD.Value.GetEntry(hd);
  if(entrada==null){hd=prefijo+m.Species+".png";entrada=imagenesHD.Value.GetEntry(hd);}
  if(entrada!=null){
   Bitmap cached;if(sprites.TryGetValue("hd/"+hd,out cached))return cached;
   using(var stream=entrada.Open())using(var bmp=new Bitmap(stream)){
    int x=bmp.Width,y=bmp.Height,r=-1,b=-1;
    for(int i=0;i<bmp.Width;i++)for(int j=0;j<bmp.Height;j++)if(bmp.GetPixel(i,j).A>12){x=Math.Min(x,i);y=Math.Min(y,j);r=Math.Max(i,r);b=Math.Max(j,b);}
    if(r>=x){cached=bmp.Clone(Rectangle.FromLTRB(x,y,r+1,b+1),System.Drawing.Imaging.PixelFormat.Format32bppArgb);sprites["hd/"+hd]=cached;return cached;}
   }
  }
 }
 string key=m.IsEgg?"egg":m.Species.ToString();
 if(!m.IsEgg&&m.AltForm>0&&icons.Value.GetEntry(key+"_"+m.AltForm+".png")!=null)key+="_"+m.AltForm;
 var archive=icons.Value;
 if(Sparkle(m)&&!m.IsEgg&&shiny.Value.GetEntry(ShinyKey(m)+".png")!=null){archive=shiny.Value;key=ShinyKey(m);}
 string cacheKey=(archive==icons.Value?"":"shiny/")+key;
 Bitmap img;if(sprites.TryGetValue(cacheKey,out img))return img;
 var e=archive.GetEntry(key+".png");if(e==null)return null;
 using(var f=e.Open())using(var bmp=new Bitmap(f)){
 int x=bmp.Width,y=bmp.Height,r=-1,b=-1;
 for(int i=0;i<bmp.Width;i++)for(int j=0;j<bmp.Height;j++)if(bmp.GetPixel(i,j).A>12){x=Math.Min(x,i);y=Math.Min(y,j);r=Math.Max(i,r);b=Math.Max(j,b);}
 if(r<x)return null;img=bmp.Clone(Rectangle.FromLTRB(x,y,r+1,b+1),System.Drawing.Imaging.PixelFormat.Format32bppArgb);}
 sprites[cacheKey]=img;return img;}
 static void DrawIcon(Graphics g,PKM m,Rectangle box){
 var img=Sprite(m);
 if(img==null){TextRenderer.DrawText(g,Species(m),SystemFonts.MessageBoxFont,box,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
 float z=Math.Min((float)box.Width/img.Width,(float)box.Height/img.Height);
 int w=(int)(img.Width*z),h=(int)(img.Height*z);
 var state=g.Save();g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
 g.DrawImage(img,new Rectangle(box.Left+(box.Width-w)/2,box.Top+(box.Height-h)/2,w,h),0,0,img.Width,img.Height,GraphicsUnit.Pixel);g.Restore(state);}
 class PokeButton:Button{
 public PKM mon;public string place,slot;public bool route;
 public PokeButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;FlatAppearance.MouseOverBackColor=C("#324761");FlatAppearance.MouseDownBackColor=C("#3B5470");Cursor=Cursors.Hand;DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);var g=e.Graphics;int w=Width,h=Height;
 if(route){
 if(mon!=null)DrawIcon(g,mon,new Rectangle(2,2,w-4,h-4));
 }else if(mon!=null){
 DrawIcon(g,mon,new Rectangle(6,h/8,w*40/100-6,h*3/4));
 int x=w*44/100,d=w*50/100;
 using(var f=new Font(Font,FontStyle.Bold))TextRenderer.DrawText(g,mon.IsEgg?"Huevo":"Nv. "+LevelOf(mon)+(Sparkle(mon)?"  ★":""),f,new Rectangle(x,h/7,d,h/3),Color.White,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
 if(!mon.IsEgg){
 TextRenderer.DrawText(g,"PS "+mon.Stat_HPCurrent+" / "+mon.Stat_HPMax,Font,new Rectangle(x,h*42/100,d,h/4),C("#D4DFED"),TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
 double ratio=Math.Max(0,Math.Min(1,mon.Stat_HPCurrent/(double)Math.Max(1,mon.Stat_HPMax)));
 int bar=Math.Max(4,h/17);g.FillRectangle(Brushes.DimGray,x+3,h*74/100,d-6,bar);
 using(var brush=new SolidBrush(C(ratio<=.2?"#FF8195":ratio<=.5?"#FFCA74":"#61E5C2")))g.FillRectangle(brush,x+3,h*74/100,(int)((d-6)*ratio),bar);}
 }
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);}
 static void Cell(Graphics g,string value,Font f,int x,int w,int h,Color color){
 TextRenderer.DrawText(g,value,f,new Rectangle(x+3,0,w-6,h),color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);}}
 Panel details;
 void ClearDetails(){
 while(details.Controls.Count>0){var c=details.Controls[0];help.SetToolTip(c,null);c.Dispose();}
 }
 PokeButton Tile(Control parent,PKM p,string slot,string place,bool route,Rectangle rect,int index){
 var b=new PokeButton{Bounds=rect,route=route,slot=slot,place=place,mon=p,BackColor=C(route&&index%2==1?"#233048":"#1D293E"),Font=new Font("Segoe UI",(float)((route?10:9.5)*Math.Min(sx,sy))),AccessibleName=p==null?place:Species(p)+" · "+place};
 if(p!=null){help.SetToolTip(b,Species(p)+" · Ver ficha");b.Click+=delegate{if(p.IsEgg){MessageBox.Show(this,"Huevo sorpresa. Llévalo en el equipo para descubrir qué Pokémon nacerá.",Text);return;}using(var card=Card(p,slot))card.ShowDialog(this);};}
 else{b.Cursor=Cursors.Default;b.TabStop=false;}
 parent.Controls.Add(b);return b;}
 void RenderTeam(List<PKM> team){
 int gap=(int)(6*sx),w=(details.Width-2*gap)/3,h=(details.Height-gap)/2;
 for(int i=0;i<team.Count&&i<6;i++)Tile(details,team[i],"Equipo",Place(team[i]),false,new Rectangle(i%3*(w+gap),i/3*(h+gap),w,h),i);
 if(team.Count==0)Write(details,"No hay Pokémon en el equipo.",10,10,11,"#CAD5E6",false);}

 ComboBox jump;
 Panel routeBody;
 readonly List<int> rowOffsets=new List<int>();
 string previousSave="";
 int savedScroll;

 static string RouteKey(string text){
 string value=text.Trim().TrimEnd('●').Trim();
 var match=System.Text.RegularExpressions.Regex.Match(value,@"^ruta\s*0*([1-9]\d*)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 if(match.Success)return "Ruta "+match.Groups[1].Value;
 return value.Replace("Calle Victoria(B2/W2)","Calle Victoria").Replace("Calle Victoria(B/W)","Calle Victoria").Replace(" (X/Y)","").Replace(" (OR/AS)","");}
  // Encounter methods keyed by edition and met-location ID. Separate from mutable route notes.
 static Dictionary<string,string> MethodMap(string edition){
 string raw;
 switch(edition){
 case "HG": case "SS": case "HGSS": raw="126=sft 127=sft 128=sfxt 129=t 130=sfr 132=sfx 133=sft 135=sfte 136=sfx 137=gsft 138=sft 139=sft 140=xte 141=sft 143=sftr 144=st 145=sft 146=sf 149=gt 150=gt 151=gt 152=gsft 153=gt 154=gsft 155=gt 156=gt 157=gsf 158=gsfe 159=gte 160=sfte 161=gsft 162=gt 163=gt 164=gt 165=g 166=gt 167=sfr 168=sf 169=gsft 170=gsft 172=gsf 173=gsfte 174=gsft 175=gsft 176=gsft 177=gt 178=gsft 179=gsft 180=gsft 181=gt 182=gsft 183=gsft 184=gte 185=gt 186=gt 187=gt 188=sf 189=sf 190=gsft 191=gsft 192=gsft 193=gft 194=gt 195=gsft 196=gt 197=wx 198=wsf 199=wsfre 200=wr 202=gsf 203=wsfe 204=w 205=we 206=we 207=gt 209=wsfr 210=wsfe 211=wsf 213=e 214=gsfte 216=wsf 217=w 218=wsfe 219=wsfte 220=wsfr 221=wr 222=sf 223=wsf 224=gt 227=t 228=wr 232=e 234=sf";break;
 case "D": case "P": case "DP": raw="1=sf 5=sf 7=sf 9=sfx 11=sf 13=sf 15=sf 16=g 17=g 18=gsf 19=gsf 20=gsfm 21=gm 22=gm 23=gsfm 24=gsfme 25=gsfm 26=gm 27=gsfm 28=gsfm 29=gsfm 30=gm 31=g 32=g 33=gsfm 34=sf 35=sf 36=gsfm 37=gsfm 38=sf 39=gsf 40=gsf 41=gsfx 42=gsf 43=gsf 44=gsf 45=gsf 46=w 47=gsfme 48=gm 49=gsfm 50=wsf 51=e 52=gsf 53=w 54=wsf 57=wsf 58=m 59=wsf 61=gsf 62=we 64=we 65=w 66=w 67=w 68=g 69=wsf 70=we 73=g 74=g 76=gsf 77=gsf 78=gsf 83=sf 84=we 88=e 89=e";break;
 case "DPPt": case "Pt": raw="1=sf 5=sf 7=sf 9=sfx 11=sf 13=sf 15=sf 16=g 17=g 18=gsf 19=gsf 20=gsfm 21=gm 22=gm 23=gsfm 24=gsfme 25=gsfm 26=gm 27=gsfm 28=gsfm 29=gsfm 30=gm 31=g 32=g 33=gsfm 34=sf 35=sf 36=gsfm 37=gsfm 38=sf 39=gsf 40=gsf 41=gsfx 42=gsf 43=gsf 44=gsf 45=gsf 46=w 47=gsfme 48=gm 49=gsfm 50=wsf 51=e 52=gsf 53=w 54=wsf 57=wsf 58=m 59=wsf 61=gsf 62=we 63=e 64=we 65=w 66=w 67=w 68=g 69=wsf 70=we 73=g 74=g 76=gsf 77=gsf 78=gsf 79=e 83=sf 84=we 88=e 89=e 117=e 123=e 124=e 125=e";break;
 case "B": case "BW": raw="6=sf 8=e 10=sfx 12=gsf 14=gsf 15=g 16=gsf 17=wsf 18=g 19=gsfe 20=gx 21=gsf 22=g 23=ge 24=gsf 25=ge 26=gsf 27=gsf 28=gx 29=g 30=sf 31=gsf 32=ge 33=gsf 34=we 35=we 36=g 37=w 38=g 39=gsfe 40=gwsf 42=sfx 45=e 53=wsf 54=g 55=e 56=w 57=gsf 59=gsf 61=gwsfe 62=e 63=gsf 65=w 67=gsf 68=w 70=gsfe 71=sf 72=gsfe 73=we 74=we";break;
 case "W": raw="6=sf 8=e 10=sfx 12=gsf 14=gsf 15=g 16=gsf 17=wsf 18=g 19=gsfe 20=gx 21=gsf 22=g 23=ge 24=gsf 25=ge 26=gsf 27=gsf 28=gx 29=g 30=sf 31=gsf 32=ge 33=gsf 34=we 35=we 36=g 37=w 38=g 39=gsfe 40=gwsf 42=sfx 45=e 51=gs 53=wsf 54=g 55=e 56=w 57=gsf 59=gsf 61=gwsfe 62=e 63=gsf 65=w 67=gsf 68=w 70=gsfe 71=sf 72=gsfe 73=we 74=we";break;
 case "B2": case "B2W2": raw="6=sf 7=e 8=g 12=gsf 14=gsf 15=gh 16=gsfh 17=wsfxe 18=gh 19=gsfeh 20=gxh 21=gsf 22=gh 24=gsfe 25=g 26=gsfeh 27=gsf 28=gx 29=g 30=sf 31=gsfh 32=ge 33=gsfh 34=w 35=we 37=w 38=ge 39=gsfe 42=sf 53=wsf 54=w 56=we 57=gsf 61=gwsfeh 63=gsf 65=w 67=gsf 68=we 70=gsfh 71=sfe 72=gsfh 74=w 117=sf 118=sf 119=sfx 124=gsf 125=gsf 126=sf 127=gsfeh 128=gsfeh 129=wsf 130=gsfh 131=gsf 132=gwe 133=w 134=gwsf 136=wsf 137=wsf 141=wsfe 143=h 147=gsfe 149=w 150=we 151=we 152=we";break;
 case "W2": raw="6=sf 7=e 8=g 12=gsf 14=gsf 15=gh 16=gsfh 17=wsfxe 18=gh 19=gsfeh 20=gxh 21=gsf 22=gh 24=gsfe 25=g 26=gsfeh 27=gsf 28=gx 29=g 30=sf 31=gsfh 32=ge 33=gsfh 34=w 35=we 37=w 38=ge 39=gsfe 42=sf 53=wsf 54=w 56=we 57=gsf 61=gwsfeh 63=gsf 65=w 67=gsf 68=we 70=gsfh 71=sfe 72=gsfh 74=w 117=sf 118=sf 119=sfx 124=gsf 125=gsf 126=sf 127=gsfeh 128=gsfeh 129=wsf 130=gsfh 131=gsf 132=gwe 133=w 134=gwsf 136=wsf 137=wsf 141=wsfe 143=h 147=gsfe 149=w 150=we 151=we 152=we";break;
 case "XY": case "X": case "Y": raw="12=g 14=g 16=gsf 20=g 28=g 34=g 36=f 38=ge 40=sfxr 42=gsfr 44=sfr 46=w 50=g 54=g 56=w 58=sf 62=gsfr 66=wr 68=gsf 70=f 74=gsf 78=gsf 82=wsf 84=w 88=gr 90=sf 92=gsf 96=g 98=gsfe 100=gsf 102=gsf 104=gsfr 112=gsfr 132=wr 134=w 138=e 140=wre 142=we 146=e 148=g 168=e";break;
 case "OR": case "ORAS": raw="174=sf 176=e 182=sfx 184=sf 186=sf 194=sfr 196=sfe 198=sf 200=sf 204=g 206=gsf 208=gsf 210=gsf 212=sf 214=sf 216=dsf 218=sf 220=sf 222=gsf 224=wsfr 226=g 228=g 230=gsfr 232=gsf 234=g 236=gsf 238=gsf 240=gsf 242=gsf 244=g 246=sf 248=gsf 250=dsf 252=sf 254=dsf 256=sf 258=dsf 260=dsf 262=dsf 264=sf 266=sf 268=sf 270=sf 272=wsf 274=wr 278=e 280=wr 282=g 286=w 288=w 290=gw 294=wsfr 296=we 298=wsf 300=wsfr 302=we 304=sfe 306=e 308=e 310=sf 312=wsfe 314=sfe 316=we 318=sf 320=e 324=gsf 326=gr 328=wr 330=gr 332=wr 334=e 336=e 338=e 340=e 342=e 344=e 348=e";break;
 case "AS": raw="174=sf 176=e 182=sfx 184=sf 186=sf 194=sfr 196=sfe 198=sf 200=sf 204=g 206=gsf 208=gsf 210=gsf 212=sf 214=sf 216=dsf 218=sf 220=sf 222=gsf 224=wsfr 226=g 228=g 230=gsfr 232=gsf 234=g 236=gsf 238=gsf 240=gsf 242=gsf 244=g 246=sf 248=gsf 250=dsf 252=sf 254=dsf 256=sf 258=dsf 260=dsf 262=dsf 264=sf 266=sf 268=sf 270=sf 272=wsf 274=wr 278=e 280=wr 282=g 286=w 288=w 290=gw 292=sfe 294=wsfr 296=we 298=wsf 300=wsfr 302=we 304=sfe 306=e 308=e 310=sf 312=wsfe 314=sf 316=we 318=sf 320=e 324=gsf 326=gr 328=wr 330=gr 332=wr 334=e 336=e 338=e 340=e 342=e 344=e 348=e";break;
 case "SN": case "SM": raw="6=gs 8=g 10=gbe 12=gxbe 14=gsfe 16=sf 18=s 20=ge 30=e 34=wse 36=ge 38=ge 40=ge 42=wsfe 44=b 46=w 50=gbe 52=gxbe 54=ge 56=wsfe 58=gsfbe 60=f 64=ws 68=f 76=ge 78=g 82=ge 86=gsfe 88=sf 90=gwe 92=e 94=gfe 100=we 106=gbe 108=ge 110=sfb 112=f 114=gxe 116=gsf 118=gbe 120=gbe 122=g 124=w 126=sf 128=ge 134=gfe 136=ge 138=ge 140=e 146=gw 150=w 156=gfe 158=gsfbe 160=ge 162=wfw 164=ge 166=gbe 168=w 170=gsfe 172=fx 174=gwsf 176=e 180=e 182=we 184=ge 192=gx";break;
 case "MN": raw="6=gs 8=g 10=gbe 12=gxbe 14=gsfe 16=sf 18=s 20=ge 30=e 34=wse 36=ge 38=ge 40=g 42=wsfe 44=b 46=we 50=gbe 52=gxbe 54=ge 56=wsfe 58=gsfbe 60=f 64=ws 68=f 76=ge 78=g 82=ge 86=gsfe 88=sf 90=gwe 92=e 94=gfe 100=we 106=gbe 108=ge 110=sfb 112=f 114=gxe 116=gsf 118=gbe 120=gb 122=g 124=we 126=sf 128=ge 134=gfe 136=ge 138=ge 140=e 146=gw 150=w 156=gfe 158=gsfbe 160=ge 162=wfw 164=ge 166=gbe 168=w 170=gsfe 172=fx 174=gwsf 176=e 178=e 180=e 182=we 184=ge 192=gx";break;
 case "US": case "USUM": raw="6=gs 8=g 10=gbe 12=gxbe 14=gsfe 16=sf 18=s 20=ge 28=e 30=e 34=wse 36=g 38=ge 40=g 42=wsfe 44=b 46=w 50=gbe 52=gxbe 54=ge 56=wsfe 58=gsfxbe 60=fe 64=ws 68=f 72=e 76=g 78=g 82=g 86=gsfe 88=sf 90=gw 92=e 94=gfe 100=w 106=gbe 108=ge 110=be 112=f 114=gxe 116=gsf 118=gbe 120=gbe 122=g 124=w 126=sfe 128=ge 134=gf 136=ge 138=ge 140=e 146=gwe 150=w 156=gfe 158=gbe 160=ge 162=sfw 164=ge 166=gbe 168=w 170=gsfe 172=fx 174=gwsf 180=e 182=we 184=ge 190=e 192=g 200=ws 210=e 216=e 218=e 220=e 222=e 224=e 230=ge 232=w";break;
 case "UM": raw="6=gs 8=g 10=gbe 12=gxbe 14=gsfe 16=sf 18=s 20=ge 28=e 30=e 34=wse 36=g 38=ge 40=g 42=wsfe 44=b 46=w 50=gbe 52=gxbe 54=ge 56=wsfe 58=gsfxbe 60=fe 64=ws 68=f 72=e 76=g 78=g 82=g 86=gsfe 88=sf 90=gw 92=e 94=gfe 100=w 106=gbe 108=ge 110=be 112=f 114=gxe 116=gsfe 118=gbe 120=gbe 122=g 124=w 126=sfe 128=ge 134=gf 136=ge 138=ge 140=e 146=gwe 150=w 156=gfe 158=gbe 160=ge 162=sfw 164=ge 166=gbe 168=w 170=gsfe 172=fx 174=gwsf 180=e 182=we 184=ge 190=e 192=g 200=ws 210=e 212=e 214=e 216=e 218=e 220=e 222=e 224=e 230=ge 232=w";break;
 default:raw="";break;}
 return raw.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Select(p=>p.Split('=')).ToDictionary(p=>p[0],p=>p[1]);}
 static readonly Dictionary<char,string> methodNames=new Dictionary<char,string>{
 {'g',"Hierba alta o flores"},{'s',"Surf"},{'f',"Pesca con caña"},{'x',"Intercambio con un personaje del juego"},
 {'w',"Encuentros al caminar o explorar el terreno"},{'t',"Golpe Cabeza en árboles"},{'r',"Golpe Roca"},
 {'m',"Árbol de miel"},{'b',"Montones de bayas"},{'h',"Claro oculto"},{'e',"Encuentro especial o fijo. Puede requerir un evento o avanzar en la historia."},{'d',"Buceo"}};
 sealed class MethodIcon:Control{
 readonly char code;
 public MethodIcon(char c){code=c;AccessibleName=methodNames[c];AccessibleRole=AccessibleRole.Graphic;TabStop=false;DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs args){
 var g=args.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 g.ScaleTransform(Width/24f,Height/24f);
 using(var p=new Pen(Color.White,2.6f)){
 p.StartCap=p.EndCap=System.Drawing.Drawing2D.LineCap.Round;p.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
 switch(code){
 case 'g':
 g.FillPolygon(Brushes.LightGreen,new[]{new Point(5,21),new Point(1,7),new Point(8,13),new Point(10,2),new Point(15,13),new Point(22,5),new Point(18,21)});break;
 case 's':
 p.Color=Color.DeepSkyBlue;
 foreach(int y in new[]{6,12,18})g.DrawCurve(p,new[]{new Point(2,y+1),new Point(7,y-2),new Point(16,y+1),new Point(22,y-2)});break;
 case 'f':
 p.Color=Color.Gold;g.DrawEllipse(p,14,2,5,5);g.DrawLine(p,16.5f,7,16.5f,15);g.DrawArc(p,4.5f,9,12,12,0,180);g.DrawLines(p,new[]{new Point(4,15),new Point(4,11),new Point(8,14)});break;
 case 'x':
 p.Color=Color.Plum;for(int i=0;i<2;i++){g.DrawLines(p,new[]{new Point(3,8),new Point(21,8),new Point(16,3)});g.TranslateTransform(24,24);g.RotateTransform(180);}break;
 case 'w':
 foreach(int i in new[]{0,1}){int x=4+i*10,y=7-5*i;g.FillEllipse(Brushes.Wheat,x,y,7,9);g.FillEllipse(Brushes.Wheat,x+1,y+10,5,5);}break;
 case 'e':
 g.FillPolygon(Brushes.Orange,Enumerable.Range(0,10).Select(i=>new PointF(12+(float)Math.Sin(i*Math.PI/5)*(i%2==0?12:5),12-(float)Math.Cos(i*Math.PI/5)*(i%2==0?12:5))).ToArray());break;
 case 'd':p.Color=Color.Aqua;g.DrawLine(p,12,3,12,21);g.DrawLines(p,new[]{new Point(5,14),new Point(12,21),new Point(19,14)});break;
 case 'r':g.FillPolygon(Brushes.LightGray,new[]{new Point(1,19),new Point(7,5),new Point(16,4),new Point(23,19)});p.Color=BackColor;g.DrawLines(p,new[]{new Point(14,4),new Point(9,12),new Point(14,12),new Point(10,20)});break;
 case 'b':g.FillEllipse(Brushes.LightGreen,10,2,10,5);g.FillEllipse(Brushes.Salmon,2,8,11,12);g.FillEllipse(Brushes.HotPink,12,9,10,12);break;
 default:
 g.FillRectangle(Brushes.BurlyWood,10,14,4,8);var leaf=code=='m'?Brushes.Gold:Brushes.MediumSpringGreen;
 g.FillEllipse(leaf,5,2,14,12);g.FillEllipse(leaf,2,7,20,10);
 if(code=='h')g.FillEllipse(Brushes.DarkSlateGray,8,10,8,9);break;
 }} }}
 static List<string> Places(string edition,Dictionary<string,string> methods=null){var gb=GbPlaces(edition,methods);if(gb!=null)return gb;
 var g=GameInfo.Strings;string[] table;string ids;
 switch(edition){
 case "HG":case "SS":case "HGSS":table=g.metHGSS_00000;ids="126 177 194 127 178 179 220 128 204 180 209 210 181 129 211 214 182 183 207 184 185 133 206 205 186 187 132 188 189 130 195 228 196 227 202 234 218 190 216 191 135 213 192 217 136 222 193 175 223 174 221 143 154 153 156 158 200 157 141 172 173 155 144 164 165 166 145 163 162 161 160 159 197 150 224 140 151 198 152 139 170 149 138 169 146 168 203 167 199 176 137 219 232";break;
 case "D":case "P":case "DP":table=g.metHGSS_00000;ids="1 16 76 17 19 57 18 59 22 46 20 47 58 48 9 26 70 21 65 50 23 24 53 25 30 29 66 67 73 28 11 52 27 68 5 49 34 35 36 33 7 69 77 31 32 74 78 51 88 89 37 13 38 15 54 39 61 62 64 40 41 42 84 43 44 83 45";break;
 case "Pt":case "DPPt":table=g.metHGSS_00000;ids="1 16 76 17 18 59 46 22 19 57 20 47 58 48 9 26 70 21 65 50 23 24 53 25 30 29 66 67 73 28 11 52 27 68 5 49 34 35 36 33 7 69 123 31 32 124 74 78 77 51 117 61 88 89 37 13 38 15 54 39 63 62 64 40 41 42 84 43 125 44 83 45 79";break;
 case "B":case "W":case "BW":table=g.metBW2_00000;ids="14 15 6 32 16 53 33 8 62 17 34 35 29 72 18 65 10 36 19 37 20 56 38 12 39 21 57 22 30 31 63 54 74 55 23 40 73 45 24 67 25 26 61 42 71 27 70 59 28 68";
 if(edition=="W")ids=ids.Replace("59 28","59 51 28");break;
 case "B2":case "W2":case "B2W2":table=g.metBW2_00000;ids="117 124 125 130 118 131 129 136 8 17 34 35 29 72 18 143 65 19 54 74 37 20 56 133 132 42 71 27 70 26 25 67 24 22 119 127 126 141 61 128 134 28 68 137 149 150 151 152 38 12 39 21 57 33 7 16 53 6 32 15 14 30 31 63 147";break;
 case "XY":case "X":case "Y":table=g.metXY_00000;ids="12 14 16 102 20 28 34 36 38 134 42 44 46 132 40 50 54 56 58 62 112 66 68 70 74 142 78 82 84 138 88 140 90 92 96 98 100 104 148 146 168";break;
 case "AS":case "OR":case "ORAS":table=g.metXY_00000;ids="204 208 206 184 210 282 234 274 212 214 174 280 216 218 220 186 222 236 224 226 288 228 230 272 232 286 176 304 238 320 240 242 244 324 246 290 248 194 314 250 196 252 300 256 258 294 254 198 296 312 302 260 262 264 182 266 268 270 310 306 278 308 348 326 328 330 332 334 336 338 340 342 344 200 298 316 318";
 if(edition=="AS")ids=ids.Replace("314","292");break;
 case "SM":case "SN":case "MN":table=g.metSM_00000;ids="6 8 18 20 12 38 44 46 10 40 42 14 34 36 16 50 68 78 52 86 88 54 56 82 58 90 100 60 76 94 64 134 192 106 136 108 122 138 110 112 114 126 150 116 118 128 120 124 172 162 158 160 184 174 176 146 30 92 140 180 156 166 164 170 168 182";
 if(edition=="MN")ids=ids.Replace("176","178");break;
 case "US":case "UM":case "USUM":table=g.metSM_00000;ids="6 8 230 18 20 12 38 44 46 10 40 42 14 200 34 36 16 50 68 78 52 86 88 54 56 82 232 58 90 100 60 76 72 94 64 134 192 106 136 108 122 138 110 112 114 126 150 116 118 128 120 124 172 162 158 160 184 174 222 28 146 30 92 140 180 156 166 164 170 168 182 224 190 210 220 216 218";
 if(edition=="UM")ids=ids.Replace("216 218","212 214");break;
 default:return new List<string>();}
 if(methods!=null){
 var map=MethodMap(edition);
 foreach(string id in ids.Split(' ')){
 string key=PlaceFor(table[int.Parse(id)],edition),prev,codes;
 methods.TryGetValue(key,out prev);
 if(map.TryGetValue(id,out codes))methods[key]=new string(((prev??"")+codes).Distinct().ToArray());}}
 return ids.Split(' ').Select(id=>PlaceFor(table[int.Parse(id)],edition)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();}
 static string Edition(SaveFile sav){
 var game=((PKHeX.Core.GameVersion)sav.Game).ToString();
 switch(game){case "B":case "W":case "B2":case "W2":case "SN":case "MN":case "US":case "UM":return game;}
 return sav.Version.ToString();}
 static string PlaceFor(string name,string edition){
 var value=RouteKey(name);
 if(value=="Mansión Azulona"&&new[]{"FR","LG","FRLG","RD","GN","BU","YW","RB","RBY"}.Contains(edition))return "Mansión Pokémon";
 if(value=="Alm. Frigoríficos/PWT")return edition.Contains("2")?"PWT":"Almacenes Frigoríficos";
 if(value=="Alm. Frigoríficos")return "Almacenes Frigoríficos";
 return value;}
 Button addZone;
 Label zoneCount;
 void GoToPlace(int n){
 if(n<0||n>=rowOffsets.Count||routeBody==null)return;
 routeBody.AutoScrollPosition=new Point(0,rowOffsets[n]);}
 void AddZone(){
 var e=Selected;if(e==null||e.save=="")return;
 using(var f=new Form{Text="Añadir subzona",BackColor=BackColor,ClientSize=new Size(500,182),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
 Write(f,"Zona de captura y subzona, p. ej. «Ruta 1 · Norte»",13,14,11,"#FFFFFF",false);
 var input=new TextBox{Bounds=new Rectangle(16,54,465,32),MaxLength=62,Font=new Font("Segoe UI",12)};
 f.Controls.Add(input);Write(f,"Las capturas automáticas seguirán en la zona que indica el juego.",13,92,10,"#CAD5E6",false);
 var b=new Button{Bounds=new Rectangle(325,128,156,38),Text="Añadir",BackColor=C("#61E5C2"),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
 f.Controls.Add(b);f.AcceptButton=b;
 if(f.ShowDialog(this)!=DialogResult.OK||String.IsNullOrWhiteSpace(input.Text))return;
 try{var name=RouteKey(input.Text);if(name.Length==0)return;
 int index=jump.FindStringExact(name);if(index<0&&!(console==NS?SwitchPlaces(e):Places(console==GB?gbEdition:Edition(ReadSave(e.save)))).Any(n=>name.StartsWith(n+" · ",StringComparison.OrdinalIgnoreCase))){MessageBox.Show("Escribe el nombre de una zona de captura seguido de « · » y el nombre de la subzona.",Text);return;}
 if(index<0){string file=NoteFile(e)+".zonas";var zones=File.Exists(file)?File.ReadAllLines(file):new string[0];SaveMarks(file,zones.Concat(new[]{name}));ShowData();index=jump.FindStringExact(name);}
 if(index>0){jump.SelectedIndex=index;GoToPlace(index-1);}
 }catch(Exception err){MessageBox.Show(err.Message,Text);}}}
 static void SaveMarks(string file,IEnumerable<string> values){
 Directory.CreateDirectory(Path.GetDirectoryName(file));
 string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{File.WriteAllLines(temp,values);if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
 finally{if(File.Exists(temp))File.Delete(temp);}}
 void PaintMark(Panel row,Button action,bool failed,int index){
 row.BackColor=failed?C("#632736"):C(index%2==1?"#233048":"#1D293E");
 foreach(Control ctrl in row.Controls)if(ctrl!=action){ctrl.BackColor=row.BackColor;ctrl.ForeColor=failed?C("#FFD6DB"):Color.White;}
 action.Text=failed?"Fallida  ·  Deshacer":"Marcar como fallida";
 action.BackColor=failed?C("#A93248"):C("#32445F");
 action.ForeColor=Color.White;}
 void RenderRoutes(List<PKM> team,List<PKM> all,Entry e,string edition){
 var file=NoteFile(e);
 var failed=new HashSet<string>((File.Exists(file)?File.ReadAllLines(file):new string[0]).Select(v=>PlaceFor(v,edition)).Where(v=>v.Length>0),StringComparer.OrdinalIgnoreCase);
 var groups=all.Where(m=>!m.IsEgg).ToLookup(m=>PlaceFor(Place(m),edition),StringComparer.OrdinalIgnoreCase);
 var methods=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 var names=console==NS?SwitchPlaces(e,methods):Places(edition,methods);if(console==GB||console==NS)foreach(var group in groups)if(!names.Contains(group.Key))names.Add(group.Key);
 var zones=File.Exists(file+".zonas")?File.ReadAllLines(file+".zonas"):new string[0];
 foreach(var extra in zones.Reverse()){
 int pos=names.FindIndex(n=>extra.StartsWith(n+" · ",StringComparison.OrdinalIgnoreCase));
 if(pos>=0&&!names.Contains(extra,StringComparer.OrdinalIgnoreCase))names.Insert(pos+1,extra);}
 int top=(int)(28*sy),rh=(int)(46*sy),height=details.Height-top;
 int w=details.Width-SystemInformation.VerticalScrollBarWidth;
 int[] x={0,w*39/100,w*68/100,w};
 for(int i=0;i<3;i++){var l=Write(details,new[]{"Ruta o lugar","Capturas","Estado"}[i],x[i],0,(int)(10*Math.Min(sx,sy)),"#61E5C2",true);l.AutoSize=false;l.TextAlign=ContentAlignment.MiddleCenter;l.Size=new Size(x[i+1]-x[i],top);}
 var body=routeBody=new Panel{Bounds=new Rectangle(0,top,details.Width,height),AutoScroll=true,BackColor=BackColor};
 details.Controls.Add(body);body.SuspendLayout();jump.BeginUpdate();
 jump.Items.Add("Buscar lugar…");rowOffsets.Clear();int offset=0;
 for(int k=0;k<names.Count;k++){
 string place=names[k];int idx=k;var mons=groups[place].ToArray();
 int cols=Math.Max(1,(x[2]-x[1])/rh),h=Math.Max(1,(mons.Length+cols-1)/cols)*rh;
 var row=new Panel{Bounds=new Rectangle(0,offset,w,h-1),Name=place};
 rowOffsets.Add(offset);jump.Items.Add(place);offset+=h;
 var placeLabel=Write(row,place,0,0,(int)(10*Math.Min(sx,sy)),"#FFFFFF",false);
 if(place.Length>24)help.SetToolTip(placeLabel,place);
 placeLabel.AutoSize=false;placeLabel.Size=new Size(x[1],h-1);if(place.Length>25)placeLabel.Font=new Font("Segoe UI",(float)(8.7*Math.Min(sx,sy)));placeLabel.AutoEllipsis=true;placeLabel.UseMnemonic=false;placeLabel.TextAlign=ContentAlignment.MiddleCenter;
 string codes;
 if(methods.TryGetValue(place.Split(new[]{" · "},StringSplitOptions.None)[0],out codes)){
 int size=Math.Min((int)(18*sy),x[1]/(codes.Length+1)),gap=Math.Max(2,size/4);
 int start=(x[1]-codes.Length*(size+gap)+gap)/2;
 placeLabel.Height=rh-size-3;placeLabel.Top=(h-rh)/2;
 for(int j=0;j<codes.Length;j++){
 var icon=new MethodIcon(codes[j]){Bounds=new Rectangle(start+j*(size+gap),placeLabel.Bottom,size,size)};
 row.Controls.Add(icon);help.SetToolTip(icon,methodNames[codes[j]]);}
 }
 for(int j=0;j<mons.Length;j++){
 var m=mons[j];int n=Math.Min(cols,mons.Length-j/cols*cols);
 int left=x[1]+(x[2]-x[1]-n*rh)/2+(j%cols)*rh;
 Tile(row,m,team.Contains(m)?"Equipo":"PC",Place(m),true,new Rectangle(left,j/cols*rh,rh,rh-1),idx);}
 int bh=(int)(30*sy);
 var action=new Button{Bounds=new Rectangle(x[2]+6,(h-bh)/2,w-x[2]-12,bh),Font=new Font("Segoe UI",(float)(9.5*Math.Min(sx,sy)),FontStyle.Bold),Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,AccessibleName="Cambiar estado de "+place};
 action.FlatAppearance.BorderSize=0;row.Controls.Add(action);PaintMark(row,action,failed.Contains(place),idx);
 action.Click+=delegate{
 bool next=!failed.Contains(place);
 try{
 var updated=new HashSet<string>(failed,StringComparer.OrdinalIgnoreCase);
 if(next)updated.Add(place);else updated.Remove(place);
 SaveMarks(file,updated);failed=updated;PaintMark(row,action,next,idx);
 status.Text=place+(next?" marcada como fallida.":" sin marca de fallo.")+"   ·   El guardado del juego no se modifica.";
 }catch(Exception err){MessageBox.Show(this,err.Message,"No se pudo guardar la marca");}};
 body.Controls.Add(row);}
 jump.SelectedIndex=0;jump.EndUpdate();jump.Visible=true;addZone.Visible=true;zoneCount.Visible=true;zoneCount.Text=names.Count+" lugares";body.ResumeLayout(true);
 body.AutoScrollPosition=new Point(0,savedScroll);
 }
 static string Lookup(string[] list,int id){return id>=0&&id<list.Length?list[id]:"N.º "+id;}
 Form Card(PKM m,string slot){
 var g=GameInfo.Strings;
 var f=new Form{Text="Ficha de Pokémon",ClientSize=new Size(572,496),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=C("#101521"),ShowInTaskbar=false};
 var sprite=new Panel{Bounds=new Rectangle(20,18,142,120),BackColor=C("#1D293E")};sprite.Paint+=(sender,args)=>DrawIcon(args.Graphics,m,new Rectangle(10,9,122,102));f.Controls.Add(sprite);
 Write(f,slot.ToUpperInvariant()+(m.IsEgg?"":"   /   N.º "+m.Species.ToString("D3")+(Sparkle(m)?"   /   Variocolor":"")),180,20,10,"#61E5C2",true);
 Write(f,Species(m),176,44,21,"#FFFFFF",true);
 Write(f,m.IsEgg?"Pendiente de eclosión":"Nivel "+LevelOf(m)+(slot=="Equipo"?"     ·     PS "+m.Stat_HPCurrent+" / "+m.Stat_HPMax:"     ·     Guardado en el PC"),180,94,12,"#D4DFED",true);
 var info=new Panel{Bounds=new Rectangle(0,194,572,246),BackColor=f.BackColor};
 var graph=new Panel{Bounds=info.Bounds,BackColor=f.BackColor,Visible=false};
 f.Controls.Add(info);f.Controls.Add(graph);
 var general=new Button{Text="Datos",Bounds=new Rectangle(20,148,259,36)};
 var stats=new Button{Text=m.Format<3?"Experiencia y DV":"EV e IV",Bounds=new Rectangle(287,148,265,36)};
 foreach(var tab in new[]{general,stats}){
 tab.FlatStyle=FlatStyle.Flat;tab.FlatAppearance.BorderSize=0;tab.Font=new Font("Segoe UI",10,FontStyle.Bold);tab.Cursor=Cursors.Hand;f.Controls.Add(tab);}
 Action<bool> toggle=show=>{
 info.Visible=!show;graph.Visible=show;
 general.BackColor=stats.ForeColor=C(show?"#27344C":"#61E5C2");
 stats.BackColor=general.ForeColor=C(show?"#61E5C2":"#27344C");};
 general.Click+=delegate{toggle(false);};stats.Click+=delegate{toggle(true);};toggle(false);
 var ev=Meta(m)!=null?Points(Meta(m),"ev"):new[]{m.EV_HP,m.EV_ATK,m.EV_DEF,m.EV_SPA,m.EV_SPD,m.EV_SPE};
 var iv=Meta(m)!=null?Points(Meta(m),"iv"):new[]{m.IV_HP,m.IV_ATK,m.IV_DEF,m.IV_SPA,m.IV_SPD,m.IV_SPE};
 var attributes=new[]{"PS","Ataque","Defensa","At. especial","Def. especial","Velocidad"};
 Write(graph,"Estadística",20,2,10,"#91AECC",true);
 Write(graph,m.Format<3?"Exp. de estadística":"EV   ·   "+ev.Sum()+" / 510",151,2,10,"#61E5C2",true);
 Write(graph,m.Format<3?"DV":"IV   ·   "+iv.Sum()+" / 186",358,2,10,"#B9A6FF",true);
 for(int i=0;i<6;i++){
 int y=32+30*i;
 Write(graph,attributes[i],20,y,10,"#FFFFFF",false);
 for(int j=0;j<2;j++){
 int x=j==0?153:360,value=j==0?ev[i]:iv[i],max=m.Format<3?(j==0?65535:15):j==0?(m.Format<=5?255:252):31;
 var bar=new Panel{Bounds=new Rectangle(x,y+5,139,11),BackColor=C("#27344C"),AccessibleName=attributes[i]+(j==0?" EV ":" IV ")+value+" / "+max};
 if(value>0)bar.Controls.Add(new Panel{Bounds=new Rectangle(0,0,Math.Max(1,Math.Min(139,(int)Math.Round(value*139.0/max))),11),BackColor=C(j==0?"#61E5C2":"#B9A6FF")});
 graph.Controls.Add(bar);Write(graph,value.ToString(),x+145,y,10,"#FFFFFF",true);}
 }
 Write(graph,m.Format<3?"Máximo por atributo     ·     65.535 de experiencia     ·     15 DV":"Máximo por atributo     ·     "+(m.Format<=5?"255":"252")+" EV     ·     31 IV",20,216,10,"#91AECC",false);
 string[] moves=new[]{m.Move1,m.Move2,m.Move3,m.Move4}.Where(id=>id>0).Select(id=>Lookup(g.movelist,id)).ToArray();
 string[] labels={"Lugar de encuentro","Nivel de encuentro","Apodo","Habilidad","Naturaleza","Objeto","Movimientos"};
 string[] values=Meta(m)!=null?SwValues(Meta(m)):new[]{Place(m),m.Met_Level>0?m.Met_Level.ToString():"Sin registrar",m.IsNicknamed?m.Nickname:"Sin apodo",Lookup(g.abilitylist,m.Ability),Lookup(g.natures,m.Nature),m.HeldItem==0?"Ninguno":Lookup(g.itemlist,m.HeldItem),String.Join("  ·  ",moves)};
 if(m.Format<3){values[3]=values[4]="—";if(m.Format==1)values[5]="—";}for(int i=0;i<labels.Length;i++){
 Write(info,labels[i],20,4+31*i,10,"#91AECC",true);
 var l=Write(info,m.IsEgg?"—":values[i],185,3+31*i,11,"#FFFFFF",false);l.UseMnemonic=false;l.AutoSize=false;l.Size=new Size(373,i==6?59:30);}
 var close=new Button{Text="Cerrar",Bounds=new Rectangle(421,444,131,38),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK,BackColor=C("#61E5C2"),ForeColor=f.BackColor,Font=new Font("Segoe UI",10,FontStyle.Bold)};
 if(console==GB&&Selected!=null&&!m.IsEgg&&MissingPlace(m)){var assign=new Button{Text="Asignar o cambiar ruta",Bounds=new Rectangle(20,444,264,38),FlatStyle=FlatStyle.Flat,ForeColor=Color.White};assign.Click+=delegate{try{AssignPlace(f,m);}catch(Exception err){MessageBox.Show(err.Message);}};f.Controls.Add(assign);}f.Controls.Add(close);f.CancelButton=close;f.AcceptButton=close;return f;}

 readonly Dictionary<string,long> unreadable=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
 bool IsReadable(string file,DateTime time){
 long tick;if(unreadable.TryGetValue(file,out tick)&&Math.Abs(tick)==time.Ticks)return tick>0;
 try{var sv=ReadSave(file);bool ok=sv!=null&&sv.ChecksumsValid;unreadable[file]=ok?time.Ticks:-time.Ticks;return ok;}catch{return false;}}
 Label summary,where,gameTitle;
 Button playNow,linkRom,partyView,locationView;
 bool locations;
 string lastScan="";
 static string TitleID(string path){
 try{using(var f=File.OpenRead(path)){var b=new byte[0x200];if(f.Read(b,0,b.Length)!=b.Length)return "";
 string type=System.Text.Encoding.ASCII.GetString(b,0x100,4);
 if(type=="NCCH")return BitConverter.ToUInt32(b,0x118).ToString("x8");
 if(type=="NCSD"){f.Position=(long)BitConverter.ToUInt32(b,0x120)*512;if(f.Read(b,0,b.Length)==b.Length&&System.Text.Encoding.ASCII.GetString(b,0x100,4)=="NCCH")return BitConverter.ToUInt32(b,0x118).ToString("x8");}}}catch{}return "";}
 static string Title3(string id){
 switch(id.ToLowerInvariant()){
 case "00055d00":return "Pokémon X";case "00055e00":return "Pokémon Y";
 case "0011c400":return "Rubí Omega";case "0011c500":return "Zafiro Alfa";
 case "00164800":return "Sol";case "00175e00":return "Luna";
 case "001b5000":return "Ultrasol";case "001b5100":return "Ultraluna";default:return "";}}
 static string IDFromSave(string f){return new FileInfo(f).Directory.Parent.Parent.Name.ToLowerInvariant();}
 static bool ValidRom(int i,string f){string ext=Path.GetExtension(f).ToLowerInvariant();return i==GB?GbFile(f):i==0?ext==".nds":ext==".3ds"||ext==".cxi"||ext==".cci"||ext==".app";}
 static IEnumerable<string> FilesAt(string dir,string mask){try{return Directory.GetFiles(dir,mask);}catch{return new string[0];}}
 List<Entry> Scan(){if(console==NS)return ScanSwitch();
 var found=new List<Entry>();
 var roms=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(File.Exists(RomList(console)))foreach(var f in File.ReadAllLines(RomList(console)))if(ValidRom(console,f)&&File.Exists(f))roms.Add(f);
 if(console==GB)return GbScan(roms);foreach(string dir in SaveRoots().Distinct(StringComparer.OrdinalIgnoreCase)){
 if(console==0){
 string ext=dir==MelonSaves?".sav":".dsv";
 string baseDir=Path.Combine(gamesRoot,@"Juegos\Juego base");
 if(Directory.Exists(baseDir))foreach(string d in new[]{baseDir}.Concat(Directory.GetDirectories(baseDir)))foreach(string f in FilesAt(d,"*.nds"))roms.Add(f);
 foreach(var f in FilesAt(deskPath,"*.nds"))if(FilesAt(dir,Path.GetFileNameWithoutExtension(f)+ext).Any())roms.Add(f);
 if(Directory.Exists(deskPath))foreach(var d in Directory.GetDirectories(deskPath,"PokeRando-*")){
 foreach(var f in FilesAt(d,"*.nds"))roms.Add(f);
 foreach(var sub in Directory.GetDirectories(d,"Partida-*"))if(!sub.EndsWith("-INCOMPLETA"))foreach(var f in FilesAt(sub,"*.nds"))roms.Add(f);}
 foreach(var f in FilesAt(dir,"*"+ext)){
 var info=new FileInfo(f);if(info.Length<524288||info.Length>525312)continue;
 string name=Path.GetFileNameWithoutExtension(f);if(!IsReadable(f,info.LastWriteTime))continue;
 found.Add(new Entry{save=f,title=name,key=name,time=info.LastWriteTime});}}
 else{
 if(Directory.Exists(dir))foreach(var a in Directory.GetDirectories(dir))foreach(var b in Directory.GetDirectories(a)){
 string titles=Path.Combine(b,@"title\00040000");if(!Directory.Exists(titles))continue;
 foreach(var d in Directory.GetDirectories(titles)){
 string f=Path.Combine(d,@"data\00000001\main");string id=Path.GetFileName(d).ToLowerInvariant();string title=Title3(id);
 if(title!=""&&(dir==SaveDir(1)||dir==LimeSaves||dir==CitraSaves)){string app=InstalledApp(d,id);if(app!=null)roms.Add(app);}
 if(title!=""&&File.Exists(f))found.Add(new Entry{save=f,key=id,title=title,time=File.GetLastWriteTime(f)});}}}
 }
 var candidates=found.ToList();
 found=savesTab?found:found.GroupBy(a=>a.key,StringComparer.OrdinalIgnoreCase).Select(a=>new Entry{save=a.First().save,time=a.First().time,title=a.First().title,key=a.Key}).ToList();
 foreach(var f in roms){
 string name=Path.GetFileNameWithoutExtension(f);string key=console==0?name:TitleID(f);if(console==1&&Title3(key)=="")continue;
 if(console==1&&Path.GetExtension(f).Equals(".app",StringComparison.OrdinalIgnoreCase))name=Title3(key)+(f.StartsWith(LimeSaves,StringComparison.OrdinalIgnoreCase)?" (Lime3DS)":f.StartsWith(CitraSaves,StringComparison.OrdinalIgnoreCase)?" (Citra)":" (Azahar)");
 var existing=found.FirstOrDefault(e=>e.save!=""&&String.Equals(e.key,key,StringComparison.OrdinalIgnoreCase)&&e.rom=="");
 if(savesTab){foreach(var entry in found.Where(e=>String.Equals(e.key,key,StringComparison.OrdinalIgnoreCase)&&e.rom==""))entry.rom=f;} else if(existing!=null)existing.rom=f;
 else found.Add(new Entry{rom=f,key=key,title=name,time=File.GetLastWriteTime(f)});}
 if(!savesTab)foreach(var row in found)MatchSave(row,candidates);
 return found.OrderByDescending(e=>e.save!="").ThenByDescending(e=>e.time).ToList();}

 void DibujarEntrada(object sender,DrawItemEventArgs e){
  e.DrawBackground();if(e.Index<0)return;var entry=library.Items[e.Index] as Entry;if(entry==null)return;
  bool selected=(e.State&DrawItemState.Selected)!=0;Color color=selected?SystemColors.HighlightText:library.ForeColor;
  var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix;
  string prefix=entry.device==0?"[DS]":entry.device==1?"[3DS]":"";
  string name=entry.display==""?entry.title:entry.display;
  if(prefix.Length>0){TextRenderer.DrawText(e.Graphics,prefix,e.Font,new Point(e.Bounds.Left,e.Bounds.Top+(e.Bounds.Height-e.Font.Height)/2),color,flags);TextRenderer.DrawText(e.Graphics,name,e.Font,new Point(e.Bounds.Left+TextRenderer.MeasureText(e.Graphics,"[3DS]  ",e.Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width,e.Bounds.Top+(e.Bounds.Height-e.Font.Height)/2),color,flags);}
  else TextRenderer.DrawText(e.Graphics,name,e.Font,new Point(e.Bounds.Left,e.Bounds.Top+(e.Bounds.Height-e.Font.Height)/2),color,flags);
  e.DrawFocusRectangle();
 }
 ListBox ListArea(int x,int y,int w,int h){
 var b=new ListBox{Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",11),BackColor=C("#202F45"),ForeColor=Color.White,BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true};Controls.Add(b);return b;}
 Label Line(int x,int y,int w,int h,int font,string color,bool bold){
 var l=Write(this,"",x,y,font,color,bold);l.AutoSize=false;l.UseMnemonic=false;l.AutoEllipsis=true;l.Size=new Size(w,h);return l;}
 Entry Selected{get{return library.SelectedItem as Entry;}}
 bool combined; bool savesTab; Button romTab,saveTab;
 List<Entry> VisibleEntries(){
 int previous=console;
 try{
 var result=new List<Entry>();
 foreach(int system in combined?new[]{0,1}:new[]{console}){
 console=system;
 var removed=RemovedIds();
 foreach(var row in Scan()){
 if(removed.Contains(RowId(row)))continue; if(savesTab ? row.save=="" : row.rom=="")continue;
 if(!savesTab && row.rom!="" && !Path.GetExtension(row.rom).Equals(".app",StringComparison.OrdinalIgnoreCase) && (!File.Exists(RomList(system)) || !File.ReadAllLines(RomList(system)).Contains(row.rom,StringComparer.OrdinalIgnoreCase)))continue; if(!savesTab)row.display=RomName(row); if(combined)row.device=system; if(savesTab&&row.save!=""){string path=row.save; string source=path.StartsWith(LimeSaves,StringComparison.OrdinalIgnoreCase)?"Lime3DS":path.StartsWith(CitraSaves,StringComparison.OrdinalIgnoreCase)?"Citra":path.StartsWith(SaveDir(system),StringComparison.OrdinalIgnoreCase)?(system==1?"Azahar":system==0?"DeSmuME":"mGBA"):system==0&&path.StartsWith(MelonSaves,StringComparison.OrdinalIgnoreCase)?"melonDS":"Guardado";row.display=row.title+"  ·  "+source;}
 result.Add(row);}}
 return combined?result.OrderByDescending(row=>row.save!="").ThenByDescending(row=>row.time).ToList():result;
 }finally{console=previous;}}
 void Library(int i){
 combined=i==-1; savesTab=i==NS;
 if(combined){i=0;
 if(Emu(1)==Included(1))try{UseWaitCursor=true;EnsureBundle(1);}catch(Exception ex){if(testing)throw;MessageBox.Show(ex.Message);}finally{UseWaitCursor=false;}}
 if(i==NS){}else if(i==GB){try{EnsureMg();}catch(Exception ex){if(testing)throw;MessageBox.Show(ex.Message);return;}}else if(Emu(i)==Included(i)){
 try{UseWaitCursor=true;EnsureBundle(i);}catch(Exception ex){if(testing)throw;MessageBox.Show("No se pudo preparar el emulador. "+ex.Message);}finally{UseWaitCursor=false;}}
 choosePlay=true;console=i;viewingHidden=false;boxes=false;boxIndex=-1;locations=false;lastScan="";
 Page(combined?"Nintendo DS y 3DS":i==GB?"Game Boy, Color y Advance":systems[i],(combined?"El emulador se guarda por partida.":i==NS?"Ryujinx":i==GB?"mGBA 0.11.0":i==1?"Azahar, Lime3DS y Citra":"DeSmuME y melonDS")+"    /    Los datos se actualizan al guardar desde el menú del juego.");
 Btn("←  Consolas",34,140,150,()=>Cards(true));if(i==NS){Btn("Añadir partida",193,140,160,PickSwitch);Btn("Elegir Ryujinx",813,140,212,ChooseRyujinx);}else Btn("Añadir juego",193,140,160,()=>PickGame(false));
 emuPick=null;
 if(i==NS){swCura=Btn("PokéVial",383,140,155,()=>CambiarEspada("swheal"));swRep=Btn("Repelente",548,140,245,()=>CambiarEspada("toggle"));swCura.Visible=swRep.Visible=false;help.SetToolTip(swCura,"Con Ryujinx cerrado, cura el equipo del guardado y crea una copia.");help.SetToolTip(swRep,"65.535 pasos por sesión. Recarga al abrir Ryujinx desde aquí. Requiere el emulador cerrado.");stepSwitch=Btn("Preparar 1 paso",383,140,183,PrepareStep);stepSwitch.Visible=false;help.SetToolTip(stepSwitch,"Experimental. Adelanta una comprobación para los huevos del equipo. No es un modo permanente.");}
 if(i==1)VialControl();if(i==GB){StepControl();VialControl();RepelenteControl();}
 if(i==0){StepControl();VialControl();RepelenteControl();}
 if(i!=NS){
 Write(this,"EMULADOR DE ESTA PARTIDA",814,129,9,"#61E5C2",true);
 emuPick=Pick(813,150,212,Players);
 emuPick.SelectedIndexChanged+=delegate{SwitchPlayer();};
 help.SetToolTip(emuPick,"Tu elección se guarda para esta partida. Cada emulador usa su propia carpeta de guardados.");}
 Write(this,"BIBLIOTECA",32,204,10,"#61E5C2",true);
 romTab=Btn("ROMs",34,235,156,()=>SetLibraryTab(false)); saveTab=Btn("Saves",197,235,156,()=>SetLibraryTab(true));romTab.Padding=saveTab.Padding=Padding.Empty;romTab.TextAlign=saveTab.TextAlign=ContentAlignment.MiddleCenter; restoreGame=romTab;
 library=ListArea(34,285,319,188);library.DrawMode=DrawMode.OwnerDrawFixed;library.ItemHeight=library.Font.Height+4;library.FontChanged+=delegate{library.ItemHeight=library.Font.Height+4;};library.DrawItem+=DibujarEntrada;
 newGame=Btn("Nueva Partida",553,600,180,NewGame);
 removeGame=new Button();
 deleteGame=Btn("Eliminar",34,482,319,DeleteGame);
 help.SetToolTip(newGame,"Borra los guardados identificados para empezar de nuevo. La ROM se conserva.");
 help.SetToolTip(deleteGame,"Elimina los guardados y datos identificados y retira el juego de la lista. La ROM se conserva.");
 candy=Btn("Añadir Caramelos",34,538,156,AddCandy);
 eggsButton=Btn("30 huevos",197,538,156,AddEggs);
 help.SetToolTip(eggsButton,"Añade 30 huevos sorpresa a cajas vacías. Cierra el emulador y guarda desde el menú del juego.");
 help.SetToolTip(candy,"Completa los Caramelos Raros hasta el límite de la mochila y guarda una copia de seguridad. Cierra el emulador primero.");
 help.SetToolTip(removeGame,"Oculta o recupera esta entrada sin borrar archivos.");
 gameTitle=Line(380,207,640,35,16,"#FFFFFF",true);
 summary=Line(381,249,640,32,11,"#CAD5E6",false);
 partyView=Btn("Equipo",383,295,106,()=>{boxes=locations=false;ShowData();});
 boxView=Btn("Cajas",496,295,100,()=>{boxes=true;locations=false;ShowData();});
 locationView=Btn("Rutas y capturas",603,295,178,()=>{boxes=false;locations=true;ShowData();});
 prevBox=Btn("‹",789,295,38,()=>ChangeBox(-1));
 nextBox=Btn("›",987,295,38,()=>ChangeBox(1));
 boxList=Pick(832,301,150,"Caja");boxList.DropDownWidth=275;boxList.DropDownHeight=300;
 boxList.SelectedIndexChanged+=delegate{if(!changingBox&&boxes&&boxList.SelectedIndex>=0&&boxIndex!=boxList.SelectedIndex){boxIndex=boxList.SelectedIndex;ShowData();}};
 help.SetToolTip(prevBox,"Caja anterior");help.SetToolTip(nextBox,"Caja siguiente");
  jump=Pick(789,301,236,"Buscar lugar…");jump.Visible=false;jump.DropDownHeight=270;
 jump.DropDownStyle=ComboBoxStyle.DropDown;jump.AutoCompleteMode=AutoCompleteMode.SuggestAppend;jump.AutoCompleteSource=AutoCompleteSource.ListItems;jump.DropDownWidth=450;
 jump.SelectionChangeCommitted+=delegate{GoToPlace(jump.SelectedIndex-1);};
 jump.Enter+=delegate{jump.SelectAll();};
 jump.KeyDown+=delegate(object sender,KeyEventArgs args){if(args.KeyCode==Keys.Enter){
 var index=jump.FindStringExact(jump.Text);
 if(index<0)for(int n=1;n<jump.Items.Count;n++)if(System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(jump.Items[n].ToString(),jump.Text,System.Globalization.CompareOptions.IgnoreCase|System.Globalization.CompareOptions.IgnoreNonSpace)>=0){index=n;break;}
 args.SuppressKeyPress=true;jump.DroppedDown=false;if(index>0){jump.SelectedIndex=index;GoToPlace(index-1);}else status.Text="No se encontró ese lugar.";}};
 addZone=Btn("Añadir subzona",383,140,183,AddZone);addZone.Visible=false;
 help.SetToolTip(addZone,"Añade un lugar que el guardado no distingue, como una planta de una cueva.");
 zoneCount=Line(585,148,207,30,11,"#61E5C2",true);zoneCount.Visible=false;
 previousSave="";routeBody=null;savedScroll=0;
 details=new Panel{Bounds=new Rectangle(383,352,642,189),BackColor=BackColor};Controls.Add(details);
 where=Line(381,550,640,36,10,"#CAD5E6",false);
 Btn("Actualizar",34,600,154,()=>RefreshLibrary(true));Btn("Ver guardado",197,600,156,ShowSave);editorPokemon=Btn("PKHaX",915,295,110,AbrirEditorPokemon);editorPokemon.Visible=false;
 linkRom=Btn("Vincular juego",383,600,160,()=>PickGame(true));
 playNow=Btn("Jugar   →",743,600,282,()=>{if(savesTab)PlaySelected();else AbrirRom();},true);
 library.SelectedIndexChanged+=delegate{ShowData();};
 library.DoubleClick+=delegate{if(savesTab&&Selected!=null)PlaySelected();};
 status.AutoSize=false;status.AutoEllipsis=true;status.Size=new Size(991,36);
 FitWindow();RefreshLibrary(true);watch.Start();}
 static string RomName(Entry e){string known=Title3(e.key);if(known!="")return known;string n=Path.GetFileNameWithoutExtension(e.rom);string norm=new string(n.ToLowerInvariant().Where(Char.IsLetterOrDigit).ToArray());foreach(string title in new[]{"HeartGold","SoulSilver","Esmeralda","Rubí Omega","Zafiro Alfa","Platino","Diamante","Perla","Blanco 2","Negro 2","Blanco","Negro","Rojo Fuego","Verde Hoja","Rubí","Zafiro"}){string key=new string(title.ToLowerInvariant().Where(Char.IsLetterOrDigit).ToArray());if(norm.Contains(key))return "Pokémon "+title;}return n;}
 void SetLibraryTab(bool saves){if(savesTab==saves)return;savesTab=saves;lastScan="";library.ClearSelected();RefreshLibrary(true);}
 void RefreshLibrary(bool force){
 try{
 if(force){unreadable.Clear();}var cur=Selected;var entries=VisibleEntries();
 romTab.BackColor=C(savesTab?"#27344C":"#61E5C2");romTab.ForeColor=C(savesTab?"#FFFFFF":"#101521"); saveTab.BackColor=C(savesTab?"#61E5C2":"#27344C");saveTab.ForeColor=C(savesTab?"#101521":"#FFFFFF");

 string stamp=String.Join("|",entries.Select(e=>e.rom+";"+e.save+";"+e.time.Ticks));if(!force&&stamp==lastScan)return;
 lastScan=stamp;library.BeginUpdate();library.Items.Clear();foreach(var e in entries)library.Items.Add(e);
 int idx=cur==null?-1:entries.FindIndex(e=>savesTab?cur.save==e.save:cur.rom==e.rom);
 library.EndUpdate();if(entries.Count>0)library.SelectedIndex=Math.Max(idx,0);else ShowData();}
 catch(Exception ex){status.Text="No se pudo leer la biblioteca. "+ex.Message;}}
 static bool readerReady;
 static string GameName(string v){switch(v){
 case "HGSS":return "HeartGold / SoulSilver";case "DP":return "Diamante / Perla";case "Pt":return "Platino";
 case "B2W2":return "Negro 2 / Blanco 2";case "BW":return "Negro / Blanco";
 case "OR":return "Rubí Omega";case "AS":return "Zafiro Alfa";default:return v;}}
 static string Species(PKM p){if(Meta(p)!=null)return p.IsEgg?"Huevo":(string)Meta(p).Attribute("species");
 if(p.IsEgg)return "Huevo";var species=GameInfo.Strings.specieslist;return p.Species>0&&p.Species<species.Length?species[p.Species]:"N.º "+p.Species;}
 string Place(PKM p){if(p.IsEgg)return "Huevo";if(Meta(p)!=null)return (string)Meta(p).Attribute("place");if(MissingPlace(p)&&console==GB&&Selected!=null){string file=GbNote(p);return File.Exists(file)?File.ReadAllText(file).Trim():"Sin asignar";}if(p.Format==3&&p.Met_Location==135)return "Mansión Pokémon";if(p.Format==2||p.Format==3)return GameInfo.GetLocationName(false,p.Met_Location,p.Format,p.Format)??"Sin asignar";
 try{var s=GameInfo.GetLocationName(false,p.Met_Location,p.Format,p.GenNumber);if(!String.IsNullOrWhiteSpace(s))return s;}catch{}return "Zona "+p.Met_Location;}
 static SaveFile ReadSave(string f){
 if(!readerReady){GameInfo.Strings=GameInfo.GetStrings("es");readerReady=true;}
 byte[] b;
 using(var file=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(file.Length>3000000||file.Length<32768)return null;
 using(var br=new BinaryReader(file))b=br.ReadBytes(f.EndsWith(".dsv",StringComparison.OrdinalIgnoreCase)?524288:(int)file.Length);}
 if(b.Length>32768&&b.Length<33024)Array.Resize(ref b,32768);if(b.Length>65536&&b.Length<65792)Array.Resize(ref b,65536);if(b.Length>131072&&b.Length<131328)Array.Resize(ref b,131072);return SaveUtil.GetVariantSAV(b);}
 string testNotes;
 string NoteFile(Entry e){return Path.Combine(testNotes??LibraryDir,"rutas-"+FingerprintName(e.save)+".txt");}
 static string FingerprintName(string value){using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(value))).Replace("-","");}
 Button editorPokemon;
 void ShowData(){
 var e=Selected;editorPokemon.Visible=savesTab&&!boxes&&!locations&&e!=null&&e.save!="";if(combined){console=e==null?0:e.device;if(console!=0)fastEgg.Visible=false;}ShowChoice(e);StepSelected(e);VialSelected(e);RepelenteSeleccionado(e);
 if(routeBody!=null&&!routeBody.IsDisposed)savedScroll=-routeBody.AutoScrollPosition.Y;

 routeBody=null;jump.Visible=false;addZone.Visible=false;zoneCount.Visible=false;jump.Items.Clear();
 if(e!=null&&previousSave!=e.save){boxIndex=-1;savedScroll=0;previousSave=e.save;}
 ClearDetails();gameTitle.Text=e==null?(savesTab?"Tus partidas":"Tus ROMs"):(savesTab?e.title:RomName(e));
 foreach(var control in new Control[]{partyView,boxView,locationView,details,where,linkRom,newGame,candy,eggsButton})control.Visible=savesTab;
 if(!savesTab){boxList.Visible=prevBox.Visible=nextBox.Visible=jump.Visible=addZone.Visible=zoneCount.Visible=false;summary.Text=e==null?"Añade una ROM para verla aquí.":"ROM añadida a tu biblioteca";deleteGame.Enabled=e!=null;playNow.Visible=true;playNow.Enabled=e!=null;playNow.Text="Comenzar partida   →";if(emuPick!=null)emuPick.Visible=true;status.Text=e==null?"Usa «Añadir juego» para cargar una ROM.":Path.GetFileName(e.rom);return;}
 playNow.Visible=true;if(emuPick!=null)emuPick.Visible=true;
 boxList.Visible=prevBox.Visible=nextBox.Visible=false;
 foreach(var tab in new[]{partyView,boxView,locationView}){
 bool active=tab==(locations?locationView:boxes?boxView:partyView);
 tab.BackColor=C(active?"#61E5C2":"#27344C");tab.ForeColor=active?BackColor:Color.White;}
  eggsButton.Enabled=false;candy.Visible=true;removeGame.Enabled=e!=null;newGame.Enabled=e!=null&&!viewingHidden&&e.save!="";deleteGame.Enabled=e!=null;candy.Enabled=false;if(console==NS){ShowSwitch(e);return;}playNow.Enabled=!viewingHidden&&e!=null&&File.Exists(Launcher(e));linkRom.Visible=console!=GB;linkRom.Enabled=console!=GB&&!viewingHidden&&e!=null&&e.save!="";
 if(console==GB){newGame.Left=(int)(383*sx);playNow.Left=(int)(573*sx);playNow.Width=(int)(452*sx);}else{newGame.Left=(int)(553*sx);playNow.Left=(int)(743*sx);playNow.Width=(int)(282*sx);}playNow.Text=e!=null&&e.rom==""?"Vincular para jugar   →":e!=null&&e.save!=""?"Continuar partida   →":"Jugar   →";
 summary.Text=e==null?"Añade una ROM para empezar.":"Sin guardado detectado";
 where.Text=e==null?"":e.rom==""?"Falta vincular la ROM original.":Path.GetFileName(e.rom);
 help.SetToolTip(where,e==null?"":e.rom);
 status.Text=!File.Exists(Launcher(e))?"Selecciona el ejecutable de "+Player(e)+".":e==null?"Selecciona «Añadir juego» para empezar.":e.save==""?"Guarda desde el menú del juego para consultar el equipo.":"Último guardado   ·   "+e.time.ToString("dd/MM/yyyy   HH:mm");
 if(viewingHidden&&e==null){summary.Text="No hay partidas ocultas.";status.Text="Pulsa Volver para ver la biblioteca.";}
 if(e==null||e.save=="")return;
 try{
 var sav=ReadSave(e.save);
 if(sav==null||!sav.ChecksumsValid){summary.Text="Guardado vacío, incompleto o incompatible.";return;}
 
 eggsButton.Enabled=!viewingHidden&&sav.Generation>1;candy.Enabled=!viewingHidden;if(console==GB){gbEdition=GbCode(e.rom);if(gbEdition=="")gbEdition=Edition(sav);};
 string game=console==GB?GbName(gbEdition):console==0?GameName(sav.Version.ToString()):Title3(e.key);
 gameTitle.Text=e.title==game?game:e.title+"   ·   "+game;
 summary.Text="Entrenador  "+sav.OT+"     /     "+sav.PlayedHours+" h "+sav.PlayedMinutes.ToString("D2")+" min     /     Equipo  "+sav.PartyCount+" de 6";
 var team=sav.PartyData.Where(m=>m!=null&&m.Species>0&&m.Valid).ToList();
 if(boxes)RenderBoxes(sav);else if(!locations){RenderTeam(team);if(team.Count>0)status.Text+="     ·     Pulsa un Pokémon para ver su ficha.";}
 else{
 var all=new List<PKM>(team);if(sav.HasBox)all.AddRange(sav.BoxData.Where(m=>m!=null&&m.Species>0&&m.Valid));
 RenderRoutes(team,all,e,console==GB?gbEdition:Edition(sav));
 status.Text=console==GB&&sav.Generation<3?"Para registrar una captura sin lugar, abre su ficha en Equipo o Cajas y pulsa «Asignar o cambiar ruta».":"Pasa el ratón sobre los iconos para ver los métodos de captura. Busca un lugar con Intro.";}
 }catch(Exception ex){summary.Text="No se ha podido leer esta partida.";status.Text=ex.Message;lastScan="";}}
 void PickEmulator(){
 if(Emu(console)!=Included(console)&&MessageBox.Show("¿Volver al emulador integrado?",Text,MessageBoxButtons.YesNo)==DialogResult.Yes){
 File.WriteAllText(EmuFile(console)+".46",Included(console));Library(console);return;}
 using(var d=new OpenFileDialog{Title="Selecciona "+emNames[console],Filter="Aplicación de Windows|*.exe"}){
 if(d.ShowDialog()!=DialogResult.OK)return;
 string file=Path.GetFileName(d.FileName).ToLowerInvariant();
 if(console!=0||!file.StartsWith("desmume")){MessageBox.Show("Selecciona el ejecutable de "+emNames[console]+".");return;}
 try{Directory.CreateDirectory(LibraryDir);File.WriteAllText(EmuFile(console)+".46",d.FileName);RefreshLibrary(true);}catch(Exception ex){MessageBox.Show(ex.Message,Text);}}}
 static bool IsCia(string path){return Path.GetExtension(path).Equals(".cia",StringComparison.OrdinalIgnoreCase);}
 static string CiaGame(string path){
 using(var r=new BinaryReader(File.OpenRead(path))){
 byte[] header=r.ReadBytes(32);
 if(header.Length<32||BitConverter.ToUInt32(header,0)<0x2020)return "";
 long offset=0;
 foreach(int n in new[]{0,8,12})offset+=(BitConverter.ToUInt32(header,n)+63L)&~63L;
 if(offset+0x194>r.BaseStream.Length||BitConverter.ToUInt32(header,16)<0x194)return "";
 r.BaseStream.Position=offset;
 if(r.ReadUInt32()!=0x04000100)return "";
 r.BaseStream.Position=offset+0x18c;
 if(r.ReadUInt32()!=0x400)return "";
 return BitConverter.ToString(r.ReadBytes(4)).Replace("-","").ToLowerInvariant();}}
 static string InstalledApp(string folder,string id){
 return FilesAt(Path.Combine(folder,"content"),"*.app").Where(f=>TitleID(f)==id).OrderByDescending(f=>new FileInfo(f).Length).FirstOrDefault();}
 string FindApp(string id,string dir){
 if(!Directory.Exists(dir))return null;
 foreach(string a in Directory.GetDirectories(dir))foreach(string b in Directory.GetDirectories(a)){
 string app=InstalledApp(Path.Combine(b,@"title\00040000",id),id);if(app!=null)return app;}
 return null;}
 ProcessStartInfo InstallCommand(Entry selected,string path){
 string exe=Launcher(selected);
 return new ProcessStartInfo(exe,"--install "+Q(path)){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)};}
 static int InstallPackage(ProcessStartInfo start){
 using(var proc=Process.Start(start)){proc.WaitForExit();return proc.ExitCode;}}
 async Task<string> InstallGame(string path,string id,Entry selected){
 var start=InstallCommand(selected,path);
 string player=Player(selected),dir=TargetDir(selected);
 if(!File.Exists(start.FileName))throw new Exception("No se encuentra "+player+". Vuelve a seleccionarlo en la biblioteca.");
 if(Process.GetProcessesByName(Path.GetFileNameWithoutExtension(start.FileName)).Length!=0)throw new Exception("Cierra "+player+" antes de instalar el juego.");
 var app=FindApp(id,dir);if(app!=null)return app;
 if(player=="Citra"){
 if(MessageBox.Show(this,"Esta versión de Citra instala los CIA desde su menú Archivo. ¿Abrir Citra? Una vez instalado el juego compatible, cierra el emulador para volver a la biblioteca.",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return null;
 watch.Stop();Enabled=false;try{
 using(var proc=Process.Start(new ProcessStartInfo(start.FileName){WorkingDirectory=start.WorkingDirectory,UseShellExecute=false}))await Task.Run(()=>proc.WaitForExit());
 app=FindApp(id,dir);if(app==null)throw new IOException("No se encontró "+Title3(id)+" en Citra. Comprueba que se haya instalado el juego base.");
 return app;}finally{Enabled=true;watch.Start();}}
 if(MessageBox.Show(this,"¿Instalar "+Title3(id)+" en "+player+"? El paquete CIA debe ser compatible y estar sin cifrar. Se conservará el archivo original.",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return null;
 watch.Stop();Enabled=false;UseWaitCursor=true;status.Text="Instalando "+Title3(id)+" en "+player+"…";
 try{
 int code=await Task.Run(()=>InstallPackage(start));
 if(code==7)throw new Exception(player+" ha rechazado el CIA de "+Title3(id)+" porque está cifrado. Selecciona una copia sin cifrar de tu juego.");
 if(code!=0)throw new Exception(player+" no pudo instalar "+Title3(id)+" (código "+code+"). Selecciona un CIA compatible del juego base.");
 app=FindApp(id,dir);if(app==null)throw new Exception(player+" terminó la instalación, pero no se encontró el juego en su carpeta de títulos. Comprueba la ubicación de la tarjeta SD en "+player+".");
 return app;
 }finally{Enabled=true;UseWaitCursor=false;watch.Start();ShowData();}}
 async void PickGame(bool link){
 var e=Selected;
 using(var d=new OpenFileDialog{Title=link?"Selecciona la ROM de esta partida":"Añadir juego",Filter=combined&&!link?"Nintendo DS y 3DS|*.nds;*.3ds;*.cxi;*.cci;*.cia;*.app|Nintendo DS|*.nds|Nintendo 3DS|*.3ds;*.cxi;*.cci;*.cia;*.app":console==GB?"Game Boy, Color y Advance|*.gb;*.gbc;*.gba;*.sgb":console==0?"Nintendo DS|*.nds":"Nintendo 3DS|*.3ds;*.cxi;*.cci;*.cia|Paquete CIA|*.cia"}){
 if(d.ShowDialog()!=DialogResult.OK)return;
 try{
 var path=d.FileName;
 if(combined&&!link){console=ValidRom(0,path)?0:1;if(e!=null&&e.device!=console)e=null;}
 bool cia=console==1&&IsCia(path);
 string key=console!=1?Path.GetFileNameWithoutExtension(path):cia?CiaGame(path):TitleID(path);
 if(cia&&Title3(key)=="")throw new Exception("Selecciona un CIA del juego base de Pokémon. No se admiten actualizaciones, DLC ni paquetes sin identificar.");
 if(console==1&&Title3(key)=="")throw new Exception("No se reconoce la edición. Elige una ROM de Pokémon de 3DS compatible.");
 if(link&&e!=null&&!String.Equals(e.key,key,StringComparison.OrdinalIgnoreCase)){
 if(console==1)throw new Exception("La ROM corresponde a otra edición. Selecciona la que usaste al guardar.");
 throw new Exception(Player(e)+" busca la partida por nombre. Selecciona la ROM original con el nombre "+e.key+".nds.");}
 if(console==0&&library.Items.Cast<Entry>().Any(x=>x.device!=1&&x.key.Equals(key,StringComparison.OrdinalIgnoreCase)&&x.rom!=""&&!x.rom.Equals(path,StringComparison.OrdinalIgnoreCase)))throw new Exception("Ya hay otra ROM con ese nombre. El emulador compartiría el guardado. Usa un nombre distinto para la nueva partida.");
 if(cia){string choice=Player(e);path=await InstallGame(path,key,e);if(path==null)return;StoreChoice(new Entry{key=key,rom=path},choice);}
 if(!cia&&link&&e!=null){var linked=new Entry{key=key,rom=path};if(!File.Exists(ChoiceFile(linked,false)))StoreChoice(linked,Player(e));}
 if(!cia)Register(combined?(ValidRom(0,path)?0:1):console,path);if(combined)console=ValidRom(0,path)?0:1;var hidden=HiddenIds();if(hidden.Remove("rom="+path))SaveMarks(HiddenFile,hidden);ForgetRemoved("rom="+path);viewingHidden=false;RefreshLibrary(true);
 foreach(Entry x in library.Items)if(x.rom.Equals(path,StringComparison.OrdinalIgnoreCase)){library.SelectedItem=x;break;}
 }catch(Exception ex){MessageBox.Show(this,ex.Message,Text); }finally{if(combined)console=Selected==null?0:Selected.device;}}}
 Button removeGame,restoreGame,candy,newGame,deleteGame;
 string HiddenFile{get{return Path.Combine(LibraryDir,"ocultas-"+console+".txt");}}
 string RemovedFile{get{return Path.Combine(LibraryDir,"eliminadas-"+console+".txt");}}
 HashSet<string> RemovedIds(){return new HashSet<string>(File.Exists(RemovedFile)?File.ReadAllLines(RemovedFile):new string[0],StringComparer.OrdinalIgnoreCase);}
 void ForgetRemoved(string id){var ids=RemovedIds();if(ids.Remove(id))SaveMarks(RemovedFile,ids);}
 void MarkRemoved(Entry e){var id=RowId(e);var ids=RemovedIds();ids.Add(id);SaveMarks(RemovedFile,ids);var hidden=HiddenIds();if(hidden.Remove(id))SaveMarks(HiddenFile,hidden);}
 HashSet<string> HiddenIds(){return new HashSet<string>(File.Exists(HiddenFile)?File.ReadAllLines(HiddenFile):new string[0],StringComparer.OrdinalIgnoreCase);}
 static string RowId(Entry e){return e.rom!=""?"rom="+e.rom:"save="+e.save;}
 bool viewingHidden;
 void SetHidden(Entry e,bool hide){
 var ids=HiddenIds();if(hide)ids.Add(RowId(e));else ids.Remove(RowId(e));
 SaveMarks(HiddenFile,ids);}
 void ToggleEntry(){
 var e=Selected;if(e==null)return;
 if(!viewingHidden&&MessageBox.Show(this,"¿Quitar «"+e.title+"» de la lista? La partida y el juego seguirán en el ordenador. Puedes recuperarla desde «Ocultas».",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
 try{SetHidden(e,!viewingHidden);if(viewingHidden)viewingHidden=false;RefreshLibrary(true);
 if(!viewingHidden&&library.Items.Contains(e))library.SelectedItem=e;}
 catch(Exception ex){MessageBox.Show(ex.Message,Text);}}
 const int RareCandy=50;
 static PKHeX.Core.InventoryItem CandySlot(PKHeX.Core.InventoryPouch[] inv){
 var pocket=inv.SingleOrDefault(p=>p.Type.ToString()=="Medicine"&&p.LegalItems.Contains((ushort)RareCandy));
 if(pocket==null||pocket.MaxCount<999)throw new InvalidDataException("Esta mochila no admite 999 Caramelos Raros.");
 var slot=pocket.Items.SingleOrDefault(p=>p.Index==RareCandy)??pocket.Items.FirstOrDefault(p=>p.Index==0);
 if(slot==null)throw new InvalidDataException("No hay espacio libre en el bolsillo de medicinas.");
 return slot;}
 static string Bag(PKHeX.Core.InventoryPouch[] inv){
 return String.Join("|",inv.SelectMany(p=>p.Items.Select(i=>p.Type+"/"+i.Index+"/"+i.Count+"/"+i.FreeSpace+"/"+i.New)));}
 static void CheckClosed(){
 foreach(var name in new[]{"DeSmuME_0.9.13_x64","DeSmuME","melonDS","azahar","lime3ds","citra-qt","citra"})
 if(Process.GetProcessesByName(name).Length>0)throw new IOException("Cierra los emuladores antes de editar el guardado.");}
 string FillCandy(string path,byte[] before){
 bool ds=path.EndsWith(".dsv",StringComparison.OrdinalIgnoreCase);
 int len=ds?524288:before.Length;
 if(before.Length<len||before.Length>3000000)throw new InvalidDataException("Tamaño de guardado incorrecto.");
 var sav=SaveUtil.GetVariantSAV(before.Take(len).ToArray());
 if(sav==null||!sav.ChecksumsValid)throw new InvalidDataException("Guardado incompleto o incompatible.");
 var bag=sav.Inventory;var slot=CandySlot(bag);
 if(slot.Index==RareCandy&&slot.Count>=999)return "";
 slot.Index=RareCandy;slot.Count=999;
 string expected=Bag(bag);sav.Inventory=bag;
 byte[] data=sav.Write(false,false);
 if(data.Length!=len)throw new InvalidDataException("El tamaño del guardado ha cambiado.");
 var check=SaveUtil.GetVariantSAV((byte[])data.Clone());
 if(check==null||!check.ChecksumsValid||check.OT!=sav.OT||check.Version!=sav.Version||Bag(check.Inventory)!=expected||CandySlot(check.Inventory).Count!=999)
 throw new InvalidDataException("No se pudo validar la mochila. Se conserva el original.");
 byte[] after=(byte[])before.Clone();Buffer.BlockCopy(data,0,after,0,len);
 string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 string backup=Path.Combine(CrearCopiaDir(path,"Caramelos"),Path.GetFileName(path)+".bak");
 try{
 using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(after,0,after.Length);f.Flush(true);}
 if(!File.ReadAllBytes(temp).SequenceEqual(after))throw new IOException("Error al verificar la escritura.");
 using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
 using(var br=new BinaryReader(file)){
 if(file.Length!=before.Length||!br.ReadBytes(before.Length).SequenceEqual(before))throw new IOException("El archivo ha cambiado. Actualiza la biblioteca e inténtalo de nuevo.");
 File.Copy(path,backup,false);if(!File.ReadAllBytes(backup).SequenceEqual(before))throw new IOException("No se pudo verificar la copia de seguridad.");File.Replace(temp,path,null);}
 return backup;
 }finally{if(File.Exists(temp))File.Delete(temp);}}
 void AddCandy(){if(console==NS||console==GB){if(Selected==null||Selected.save==""||viewingHidden)return;watch.Stop();try{AddNewCandy(Selected);}catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}finally{watch.Start();}return;}
 var e=Selected;if(e==null||e.save==""||viewingHidden)return;
 try{
 CheckClosed();
 if(new FileInfo(e.save).Length>3000000)throw new IOException("Guardado demasiado grande.");
 var before=File.ReadAllBytes(e.save);var sav=ReadSave(e.save);
 if(sav==null||!sav.ChecksumsValid)throw new InvalidDataException("Guardado incompleto o incompatible.");
 var slot=CandySlot(sav.Inventory);int count=slot.Index==RareCandy?slot.Count:0;
 if(count>=999){MessageBox.Show(this,"Ya tienes "+count+" Caramelos Raros. No se ha modificado la partida.",Text);return;}
 if(MessageBox.Show(this,"¿Completar la mochila de "+sav.OT+" hasta 999 Caramelos Raros?\n\n"+e.title+"   ·   "+count+" → 999\n"+e.save+"\n\nSe guardará una copia de seguridad en la biblioteca. Continúa desde el guardado del juego para conservar el cambio.",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 CheckClosed();string backup=FillCandy(e.save,before);
 RefreshLibrary(true);
 if(backup!="")MessageBox.Show(this,"La mochila contiene 999 Caramelos Raros.\n\nCopia de seguridad\n"+backup,Text);
 }catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}}
 void ShowSave(){var e=Selected;if(e==null||e.save==""){status.Text="Todavía no hay un archivo de guardado para este juego.";return;}try{Process.Start("explorer.exe","/select,"+Q(e.save));}catch(Exception ex){status.Text=ex.Message;}}
 ProcessStartInfo GameStart(Entry e){
 string exe=Launcher(e);
 if(!File.Exists(exe)||!File.Exists(e.rom)||!ValidRom(console,e.rom))throw new Exception("Comprueba las rutas del emulador y del juego.");
 return new ProcessStartInfo(exe,Q(e.rom)){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false};}
 void AbrirRom(){
 var e=Selected;if(e==null||e.rom=="")return;
 try{
 var saves=GameSaves(e);
 if(saves.Count>0 && MessageBox.Show(this,"Ya existe un guardado asociado a esta ROM. Al abrir el juego podría continuar esa partida. Para empezar desde cero, usa «Nueva Partida» en la pestaña Saves.\n\n¿Quieres abrir el juego?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 PlaySelected();
 }catch(Exception ex){MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Error);}
 }
 void PlaySelected(){if(console==NS){OpenRyujinx();return;}
 if(viewingHidden){ToggleEntry();return;}
 var e=Selected;if(e==null)return;if(e.rom==""){PickGame(true);return;}
 try{
 CheckClosed();
 if(Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Launcher(e))).Length>0){MessageBox.Show("Ya está abierto "+Player(e)+". Cierra el juego anterior para evitar conflictos de guardado.");return;}
 if((console==1||e.save!="")&&MessageBox.Show(this,console==1?"El emulador comparte el guardado entre ROM de la misma edición. ¿Quieres abrir "+Path.GetFileName(e.rom)+"?":Player(e)+" busca el guardado por el nombre del archivo. ¿Continuar con "+Path.GetFileName(e.rom)+" y "+Path.GetFileName(e.save)+"?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 if(console==0&&PerfilDS.Crear(e.rom)!=null&&((pokeVial!=null&&!pokeVial.IsDisposed&&pokeVial.Checked)||(repelente!=null&&!repelente.IsDisposed&&repelente.Checked))){AbrirVial5DS(e);return;}
 var launch=GameStart(e);
 if(console==GB){
 bool hatch=fastEgg!=null&&fastEgg.Checked&&StepGb(e.rom), vial=pokeVial!=null&&!pokeVial.IsDisposed&&pokeVial.Checked;
 bool objeto=vial&&VialSupported(e.rom);if(objeto)launch.Arguments="-p "+Q(VialPatch(e.rom,hatch))+" "+Q(e.rom);
 else if(hatch)launch.Arguments="-p "+Q(HatchPatch(e.rom))+" "+Q(e.rom);
 bool spray=repelente!=null&&!repelente.IsDisposed&&repelente.Checked;
 if(DatosGba(e.rom)!=null&&(vial||spray)){AbrirGba(e,launch,vial&&!objeto,spray);return;}
 }
 if(console==0){
 bool hatch=fastEgg!=null&&fastEgg.Checked&&StepDs(e), vial=pokeVial!=null&&!pokeVial.IsDisposed&&pokeVial.Checked;
 if(hatch||vial){try{
 UseWaitCursor=true;status.Text="Preparando la copia de juego…";status.Refresh();
 string source=e.rom;
 if(vial){BackupVialSave(e);source=VialDsCopy(source,e.rom,hatch);}
 else if(hatch)source=StepCopy(e.rom);
 launch.Arguments=Q(source);
 }finally{UseWaitCursor=false;}}
 }
 if(console!=GB&&!ImportOld(e))return;if(console==1&&pokeVial!=null&&!pokeVial.IsDisposed&&pokeVial.Checked&&PerfilVial(e.key)!=null){AbrirVial(e,launch);return;}if(console==0)StartDS14(e,launch);else Process.Start(launch);status.Text="Juego abierto en "+Player(e)+". La biblioteca se actualizará al guardar.";
 }catch(Exception ex){MessageBox.Show(ex.Message,Text);}}
 static Assembly ResolveReader(object sender,ResolveEventArgs args){
 if(new AssemblyName(args.Name).Name!="PKHeX.Core")return null;
 using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("PKHeX.Core.dll"))
 using(var ms=new MemoryStream()){src.CopyTo(ms);return Assembly.Load(ms.ToArray());}}
 void CheckInstallSelection(Entry original,List<string> report){
 string zero=new string('0',32);
 foreach(bool lime in new[]{true,false}){
 StoreChoice(original,lime);
 var start=InstallCommand(original,"Juego de prueba.cia");
 string expected=lime?LimeExe:Included(1);
 if(start.FileName!=expected||start.Arguments!="--install \"Juego de prueba.cia\""||start.WorkingDirectory!=Path.GetDirectoryName(expected))throw new Exception("Instalador incorrecto");
 Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(Included(1)),"user"));string dir=lime?LimeSaves:SaveDir(1);if(!testing||!dir.StartsWith(root+"\\"))throw new Exception("Carpeta de prueba no válida");
 string folder=Path.Combine(dir,zero,zero,@"title\00040000",original.key,"content");
 Directory.CreateDirectory(folder);
 string app=Path.Combine(folder,"00000003.app");
 var mock=new byte[512];System.Text.Encoding.ASCII.GetBytes("NCCH").CopyTo(mock,256);BitConverter.GetBytes(Convert.ToUInt32(original.key,16)).CopyTo(mock,280);
 File.WriteAllBytes(app,mock);
 if(FindApp(original.key,TargetDir(original))!=app)throw new Exception("Carpeta CIA incorrecta");
 var row=new Entry{key=original.key,rom=app};StoreChoice(row,lime);
 var entry=Scan().Single(x=>x.rom==app);
 if(GameStart(entry).FileName!=expected||GameStart(entry).Arguments!=Q(app))throw new Exception("Arranque CIA incorrecto");
 report.Add(Player(entry)+" CIA OK");}
 }
 void CheckLibrary(){
 testing=true;var report=new List<string>();Landing();Cards(true);
 for(int i=0;i<2;i++){
 Library(i);int ok=0,bound=0;
 if(i==1&&library.Items.Count>=2){
 var one=Selected;var two=(Entry)library.Items[1];
 StoreChoice(one,false);StoreChoice(two,false);ShowData();emuPick.SelectedIndex=1;
 if(Launcher(one)!=LimeExe||Launcher(two)!=Included(1)||!File.Exists(LimeExe))throw new Exception("Selector");
 Library(1);library.SelectedItem=library.Items.Cast<Entry>().First(x=>x.key==one.key);
 if(emuPick.SelectedIndex!=1||!UsesLime(Selected))throw new Exception("Persistencia");
 var probe=new Hub{root=root,console=1,testing=true};
 if(!probe.UsesLime(one)||probe.UsesLime(two))throw new Exception("Reinicio");
 var dest=Path.Combine(LimeSaves,new string('0',32),new string('0',32),@"title\00040000",one.key,@"data\00000001\main");
 Directory.CreateDirectory(Path.GetDirectoryName(dest));if(!File.Exists(dest))File.Copy(one.save,dest);
 RefreshLibrary(true);
 if(!Selected.save.StartsWith(LimeSaves))throw new Exception("Carpeta Lime");
 Opacity=0;Show();Application.DoEvents();
 using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(0,0,Width,Height));b.Save("lime49.png");}
 emuPick.SelectedIndex=0;
 if(Launcher(Selected)!=Included(1)||Selected.save.StartsWith(LimeSaves))throw new Exception("Carpeta Azahar");
 report.Add("Azahar / Lime3DS OK");
 probe.root=Path.Combine(Environment.CurrentDirectory,"ci"+Guid.NewGuid().ToString("N").Substring(0,7));probe.EnsureBundle(1);probe.CheckInstallSelection(new Entry{key=one.key},report);}
 if(Selected!=null){
 var baseRow=Selected;var original=Player(baseRow);string other=i==0?"melonDS":"Citra";
 emuPick.SelectedIndex=Array.IndexOf(Players,other);
 using(var again=new Hub{root=root,console=i,testing=true}){
 if(again.Player(baseRow)!=other||!File.Exists(again.Launcher(baseRow)))throw new Exception("Selector "+other);}
 if(i==0&&baseRow.save!=""){
 var temp=Path.Combine(root,"prueba.sav");var back=Path.Combine(root,"prueba.dsv");
 if(!File.Exists(temp))CopyDs(baseRow.save,temp);if(!File.Exists(back))CopyDs(temp,back);
 if(new FileInfo(back).Length!=524410||!ReadSave(back).ChecksumsValid||!ReadSave(temp).ChecksumsValid||!File.ReadAllBytes(back).Take(524288).SequenceEqual(File.ReadAllBytes(temp)))throw new Exception("Conversión DS");
 }
 report.Add(other+" OK");emuPick.SelectedIndex=Array.IndexOf(Players,original);}
 var first=Selected;if(first!=null){SetHidden(first,true);RefreshLibrary(true);if(!library.Items.Cast<Entry>().Any(t=>RowId(t)==RowId(first)))throw new Exception("Biblioteca visible");SetHidden(first,false);RefreshLibrary(true);}
 for(int k=0;k<library.Items.Count;k++){library.SelectedIndex=k;Entry e=Selected;
 if(e.save!=""&&summary.Text.StartsWith("Entrenador")){
 ok++;boxes=true;ShowData();
 if(details.Controls.OfType<PokeButton>().Count()!=30)throw new Exception("PC "+status.Text);
 ChangeBox(1);ChangeBox(-1);
 var check=ReadSave(e.save);
 var copy=Path.Combine(root,"test-"+Guid.NewGuid().ToString("N")+Path.GetExtension(e.save));
 File.Copy(e.save,copy);var before=File.ReadAllBytes(copy);int count=CandySlot(check.Inventory).Count;
 var bak=FillCandy(copy,before);var result=ReadSave(copy);
 if(!result.ChecksumsValid||CandySlot(result.Inventory).Count!=Math.Max(count,999)||(count<999&&!File.ReadAllBytes(bak).SequenceEqual(before))||!File.ReadAllBytes(copy).Skip(524288).SequenceEqual(before.Skip(524288))||FillCandy(copy,File.ReadAllBytes(copy))!="")throw new Exception("Caramelos "+check.Version);
 report.Add(check.Version+" "+count+" -> "+CandySlot(result.Inventory).Count);
 if(!details.Controls.OfType<PokeButton>().Select(b=>b.mon==null?0:b.mon.Species).SequenceEqual(check.BoxData.Skip(30*boxIndex).Take(30).Select(m=>m.Valid?m.Species:0)))throw new Exception("Posiciones PC");
 if(e.title=="PokemonNegro2"){
 boxIndex=0;ShowData();Opacity=0;Show();Application.DoEvents();
 using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(0,0,Width,Height));b.Save("boxes46.png");}
 var sample=check.PartyData.First().Clone();sample.SetShinySID();if(!sample.IsShiny||Sprite(sample)==null)throw new Exception("Shiny");
 using(var card=Card(sample,"Caja 1")){card.Opacity=0;card.Show();Application.DoEvents();using(var b=new Bitmap(card.Width,card.Height)){card.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save("shinyTest46.png");card.Controls.OfType<Button>().Single(t=>t.Text=="EV e IV").PerformClick();Application.DoEvents();card.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save("stats47.png");}}}
 boxes=false;locations=true;ShowData();if(!summary.Text.StartsWith("Entrenador"))throw new Exception(status.Text);locations=false;
 if(e.rom!=""){GameStart(e);bound++;}}}
 report.Add(systems[i]+" saves="+ok+" linked="+bound+" rows="+library.Items.Count+" "+summary.Text.Substring(0,Math.Min(10,summary.Text.Length))+" "+(ok==0?status.Text:""));}
 File.WriteAllLines("play-report.txt",report);watch.Stop();}


 static string[] names={"Universal Randomizer ZX","pkNX","KM Editor","PokeFeur"};
 static string[] files={"launcher_WINDOWS.bat","pkNX.exe","km-editor-desktop.exe","Launch-CustomSwShRandomizer.bat"};
 static string[] tags={"GB  /  GBC  /  GBA  /  DS  /  3DS","SWITCH","SWITCH","SWITCH"};
 static string[] desc={"Generaciones I a VII · Java","Editor de juegos extraídos · .NET 10","Editor de proyectos · Incluye KM Tools","Espada y Escudo · Versión 1.3.2"};
 static string[] colors={"#61E5C2","#8DBDFF","#FFCA74","#FF94AF"};
  static Color C(string s){
  switch(s.ToUpperInvariant()){
   case "#101521":s="#141628";break;
   case "#1D2638":s="#242842";break;
   case "#202F45":s="#22263D";break;
   case "#34445E":case "#27344C":case "#27344A":s="#343A59";break;
   case "#57E5C0":case "#61E5C2":s="#65DCC5";break;
   case "#CAD5E6":s="#C3CAE0";break;
  }
  return ColorTranslator.FromHtml(s);
 }
 Label status;
 readonly ToolTip help=new ToolTip{InitialDelay=450,ReshowDelay=120,AutoPopDelay=15000,ShowAlways=true};
 protected override void Dispose(bool disposing){if(disposing&&watch!=null)watch.Dispose();if(disposing && help!=null)help.Dispose();base.Dispose(disposing);}
 string Explain(string name){
 if(name=="Excluir legendarios" && pg==pages[2])return "Evita que los entrenadores reciban Pokémon legendarios al sortear sus equipos.";
 if(name=="Objetos equipados aleatorios" && Sw)return "Cambia el objeto de los Pokémon de entrenadores que ya llevaban uno.";
 switch(name){
 case "Configurar   →": return "Abre los ajustes de esta consola. Podrás elegir los archivos al terminar.";
 case "ZX · GB a 3DS": return "Abre la interfaz original de Universal Pokémon Randomizer ZX.";
 case "pkNX": return "Abre el editor pkNX para juegos de Switch extraídos.";
 case "KM Editor": return "Abre KM Editor para trabajar con tus proyectos de Switch.";
 case "PokeFeur": return "Abre el programa original para Espada y Escudo.";
 case "Pokémon": return "Configura los iniciales, tipos, estadísticas, habilidades y evoluciones.";
 case "Salvajes": return "Elige qué especies aparecen en el mapa y a qué nivel.";
 case "Entrenadores": return "Ajusta los equipos, niveles y objetos. Abajo puedes reforzar a los líderes, la Liga y los rivales.";
 case "Movimientos": return "Cambia los ataques que se aprenden y sus características.";
 case "Objetos y MT": return "Configura los objetos que encuentras y las máquinas técnicas.";
 case "←  Volver": return "Vuelve a elegir consola. Se perderán los ajustes de esta pantalla.";
 case "Selecciona la RomFS":return "Elige la carpeta romfs con los datos del juego. Puedes revisarla o cambiarla antes de generar la partida.";
 case "Selecciona el ExeFS":return "Elige la carpeta exefs que contiene main.npdm. Debe ser de la misma edición y versión que la RomFS.";
 case "Examinar carpetas":return "Abre el selector de carpetas. Cancelar conserva la selección anterior.";
 case "Randomizar   →":return "Comprueba ambas carpetas y elige dónde guardar las partidas.";
 case "Elegir archivos y randomizar   →": return "Elige el juego y la carpeta de destino. El resultado se guarda por separado.";
 case "Iniciales": return "Elige los Pokémon que te ofrecen al empezar. «Tres fases» sortea especies que pueden evolucionar dos veces, como Charmander.";
 case "Edición": return "Selecciona Espada o Escudo según la copia que has extraído.";
 case "El rival conserva su inicial": return "Tu rival seguirá usando su inicial en los siguientes combates y podrá evolucionarlo.";
 case "Tipos": return "Cambia los tipos de cada especie. «Según evolución» relaciona los tipos de las especies de una misma familia.";
 case "Estadísticas base": return "«Mezclar» intercambia valores entre estadísticas. «Redistribuir» reparte los puntos de nuevo entre ellas.";
 case "Habilidades aleatorias": return "Cambia las habilidades que puede tener cada especie, como Intimidación o Levitación.";
 case "Habilidades según evolución": return "Al sortear habilidades, mantiene la relación entre las de un Pokémon y las de sus evoluciones.";
 case "Permitir evoluciones imposibles":return "Sustituye requisitos como los intercambios. También adapta evoluciones de lugares inaccesibles según el juego. Conserva el requisito de amistad.";
 case "Evolución por intercambio al nivel 37": return "Los Pokémon que normalmente requieren un intercambio podrán evolucionar al alcanzar el nivel 37.";
 case "Evoluciones aleatorias": return "Sortea en qué especie se transforma cada Pokémon. Por ejemplo, Charmander podría evolucionar en otra especie distinta de Charmeleon.";
 case "Máximo de tres fases al randomizar": return "Si cambias las evoluciones, limita cada familia a tres fases como máximo. Puede haber familias más cortas.";
 case "Amistad por nivel (30)": return "Sustituye el requisito de amistad por alcanzar el nivel 30.";
 case "Facilitar evoluciones":return "Adelanta evoluciones de nivel alto. Reduce la amistad necesaria de 220 a 160 puntos.";
 case "Modelo 3D en el mapa": return "Elige qué Pokémon ves caminando. «Aleatorio en cada aparición» sortea un modelo cada vez que aparece uno en el mapa.";
 case "Especie al entrar en combate": return "Sortea el rival al comenzar la batalla. Puedes ver a Garchomp y luchar contra Charmander. También pueden coincidir por azar.";
 case "Permitir legendarios en el mapa": return "Incluye modelos de legendarios en el sorteo de Pokémon visibles.";
 case "Permitir legendarios en combate": return "Permite que el rival salvaje sorteado al entrar en combate sea legendario.";
 case "Cambiar también tablas de hierba": return "En Espada, si ambos sorteos son aleatorios, las tablas de hierba y del mapa se cambian automáticamente aunque esta casilla esté desmarcada. En los demás casos, marca esta opción para cambiar la hierba.";
 case "Encuentros salvajes": return "«Por zona» mantiene el mismo reemplazo dentro de cada área. «En todo el juego» usa el mismo reemplazo en todas las áreas.";
 case "Excluir legendarios": return "Evita que salgan legendarios al sortear los Pokémon salvajes.";
 case "Potencia similar": return "Busca sustitutos con estadísticas base parecidas a las del Pokémon original.";
 case "Según la hora del día": return "Separa los encuentros según el momento del día o la estación, dependiendo del juego.";
 case "Aumentar captura mínima": return "Facilita capturar a las especies más difíciles al aumentar su índice mínimo de captura.";
 case "Objetos equipados de salvajes": return "Cambia los objetos que pueden llevar los Pokémon que encuentras en libertad.";
 case "Encuentros estáticos": return "Cambia los Pokémon que aparecen en lugares o eventos concretos, como un legendario que espera en una cueva.";
 case "Shiny salvajes del mapa (%)": return "0 mantiene la probabilidad original. Con 50, cada aparición compatible tiene aproximadamente un 50 % de probabilidad. Sincroniza el mod con Ryujinx.";
 case "Nivel de salvajes (%)": return "Ajusta los niveles de los Pokémon salvajes. Con +20 %, uno de nivel 30 pasa al 36. Con 0 se mantiene el nivel.";
 case "Equipos de entrenadores": return "Sortea las especies de los equipos rivales. «Potencia similar» busca sustitutos con estadísticas base parecidas.";
 case "Nivel de entrenadores (%)": return "Ajusta el nivel de los equipos rivales. Con −20 %, un Pokémon de nivel 30 pasa al 24.";
 case "Permitir legendarios": return "Los entrenadores pueden recibir Pokémon legendarios en sus equipos.";
 case "Última fase desde el nivel":case "Nivel de evolución final":return "Desde el nivel elegido, los Pokémon de entrenadores estarán en su última fase evolutiva. El nivel indicado también cuenta.";
 case "Dificultad":return "Amplía los equipos y elige qué grupos llevan objetos útiles para combatir.";
 case "Líderes y Liga":return "Cambia el tamaño de los equipos de líderes, Liga y otros jefes según la clasificación del juego. El límite habitual es de seis Pokémon.";
 case "Rivales y otros combates importantes":return Sw?"Incluye a los rivales y a otros jefes que el juego distingue de los gimnasios y la Liga.":"Incluye rivales, amigos y otros entrenadores destacados. ZX conserva el tamaño del equipo en los primeros duelos marcados como tutorial.";
 case "Objetos competitivos para líderes":case "Objetos competitivos para rivales":return Sw?"Busca objetos recomendados por Smogon para cada especie. Si faltan datos, sortea un objeto de combate.":"ZX elige objetos útiles para cada Pokémon del grupo. Puede respetar objetos especiales que el juego necesita.";
 case "Filtros":return "Excluye habilidades del sorteo y configura el objeto del inicial en juegos compatibles.";
 case "Excluir habilidades de trampeo":return "Evita que el sorteo asigne Sombra Trampa, Trampa Arena o Imán.";
 case "Excluir Superguarda":return "Evita que el sorteo asigne Superguarda a otras especies. Desmarca esta opción para permitirla.";
 case "Objeto aleatorio para el inicial":return "Al recibir tu inicial, llevará un objeto sorteado.";
 case "Excluir habilidades negativas":return "Excluye del sorteo habilidades perjudiciales para quien las tiene, según la lista de ZX.";
 case "Excluir habilidades poco útiles":return "Evita las habilidades que ZX considera de poca utilidad en combate.";
 case "Objetos equipados aleatorios": return "Sortea los objetos que llevan los Pokémon de los entrenadores durante los combates.";
 case "Cuatro movimientos aleatorios": return "Obligatoria para sortear cuatro ataques por Pokémon rival. Cambiar solo el equipo no activa el sorteo de ataques.";
 case "Mejorar movimientos de rivales": return "Intenta asignar ataques más útiles a los Pokémon de los entrenadores.";
 case "Equipos de seis": return "Amplía los equipos de los entrenadores hasta seis Pokémon cuando el juego lo permite.";
 case "Combates dobles": return "Convierte los combates compatibles en batallas de dos Pokémon contra dos.";
 case "Naturalezas aleatorias": return "Sortea la naturaleza de los Pokémon de los entrenadores. Puede cambiar qué estadísticas se benefician o se reducen.";
 case "Nombres aleatorios": return "Cambia los nombres propios de los entrenadores.";
 case "Intercambios aleatorios": return "Cambia los Pokémon que te ofrecen a cambio de los tuyos los personajes del juego.";
 case "Regalos aleatorios": return "Sortea las especies que recibes de regalo durante la aventura.";
 case "Clases de entrenador aleatorias": return "Cambia títulos de entrenador como «Montañero» o «Pescador».";
 case "Movimientos por nivel": return "Cambia los ataques que aprende cada especie al subir de nivel.";
 case "Potencia": return "Cambia la fuerza base de los ataques que hacen daño.";
 case "Precisión": return "Cambia la probabilidad de que un movimiento acierte al objetivo.";
 case "PP": return "Cambia cuántas veces puedes usar un movimiento antes de recuperar sus puntos de poder.";
 case "Tipo": return "Cambia el tipo elemental de los ataques. Por ejemplo, un ataque de Fuego podría pasar a ser de Agua.";
 case "Categoría física o especial": return "Cambia si un ataque usa el Ataque y la Defensa físicos o las estadísticas especiales.";
 case "Discos técnicos aleatorios": return "Sortea qué movimiento enseña cada disco técnico de un solo uso.";
 case "Ordenar ataques por potencia": return "Ordena los ataques que hacen daño para aprender primero los más débiles y después los más fuertes.";
 case "Compatibilidad de MT": return "Elige qué Pokémon pueden aprender cada máquina técnica. «Universal» permite que todos aprendan todas las MT.";
 case "MT aleatorias": return "Sortea qué movimiento enseña cada máquina técnica.";
 case "Objetos del mapa": return Sw?"Sortea los objetos del suelo y los premios de los árboles. Las Poké Balls doradas contienen MT aleatorias.":"Sortea los objetos que recoges al explorar caminos, cuevas y otras zonas.";
 case "Tiendas aleatorias": return Sw?"Sortea las tiendas secundarias sin repetir artículos. Las MT cuestan como máximo 1.000.":"Cambia los artículos que venden las tiendas del juego.";
 case "Objetos de Recogida aleatorios": return "Cambia los objetos que puede encontrar un Pokémon con la habilidad Recogida después de combatir.";
 case "Tutores compatibles con todos": return "Permite que cualquier Pokémon aprenda los movimientos que ofrecen los tutores compatibles.";
 case "Objetos ocultos": return "Cambia los objetos escondidos que puedes encontrar aunque no veas una Poké Ball en el suelo.";
 case "Evitar objetos poco útiles": return "Excluye del sorteo del mapa los objetos que ZX considera poco útiles.";
 case "Guardar perfil":return "Guarda las opciones de las cinco pestañas en un archivo con el nombre que elijas.";case "Cargar perfil":return "Recupera los ajustes de un perfil de esta consola. Sustituye la configuración actual.";case "Partidas":return "Genera de 1 a 99 partidas independientes con los mismos ajustes. La cantidad no se guarda en el perfil.";case "Parar al terminar esta":return "Termina la partida en curso y conserva todas las que ya se han generado.";default:return "";}}
 string Exclusions(string name){
 if(!Sw){
 if(name=="Objeto aleatorio para el inicial")return "HeartGold, SoulSilver, Negro, Blanco, Negro 2 y Blanco 2.";
 if(name=="Según la hora del día")return "Diamante, Perla, Platino, X, Y, Rubí Omega y Zafiro Alfa.";
 if(name=="Tutores compatibles con todos")return "Diamante, Perla, Negro, Blanco, X, Y, Sol y Luna.";}
 if(platform==2&&name=="Objeto aleatorio para el inicial")return "Espada y Escudo.";
 return "";}
 void Hint(Control ctrl,string name){
 string t=Explain(name);if(t=="")return;
 string lines="";int n=0;
 foreach(string w in t.Split(' ')){if(n>0&&n+w.Length>49){lines+="\r\n";n=0;}if(n>0){lines+=" ";n++;}lines+=w;n+=w.Length;}
 string excluded=Exclusions(name);
 if(excluded!=""){
 lines+="\r\n\r\nNo compatible con:";n=18;
 foreach(string w in excluded.Split(' ')){if(n+w.Length>49){lines+="\r\n";n=0;}if(n>0){lines+=" ";n++;}lines+=w;n+=w.Length;}}
 help.SetToolTip(ctrl,lines);
 if(ctrl is NumericUpDown)foreach(Control part in ctrl.Controls)help.SetToolTip(part,lines);}
 int Audit(Control parent){
 int total=0;
 foreach(Control c in parent.Controls){
 if(c is Panel){total+=Audit(c);continue;}
 if(c is Button||c is CheckBox||c is ComboBox||c is NumericUpDown){
 if(string.IsNullOrEmpty(help.GetToolTip(c)))throw new Exception("Falta ayuda: "+c.Text);
 total++;}
 }
 return total;}

 Label Write(Control p,string s,int x,int y,int size,string color,bool bold){
 var l=new Label{Text=s,AutoSize=true,Location=new Point(x,y),ForeColor=C(color),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular)};if(p is ConsolaTarjeta)l.BackColor=Color.Transparent;p.Controls.Add(l);return l;}
 ComboBox starter,game;
 CheckBox[] opts=new CheckBox[5];
 int platform;
 string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PokeRandoHub");
 Button Btn(string title,int x,int y,int w,Action action,bool primary=false){
 var b=new Button{Text=title,Location=new Point(x,y),Size=new Size(w,42),FlatStyle=FlatStyle.Flat,BackColor=C(primary?"#57E5C0":"#34445E"),ForeColor=C(primary?"#101521":"#FFFFFF"),Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand,TextAlign=ContentAlignment.MiddleCenter};b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=C(primary?"#78E8D2":"#495273");b.FlatAppearance.MouseDownBackColor=C("#26334A");Controls.Add(b);Hint(b,title);b.Click+=delegate{action();};return b;}
 ComboBox Pick(int x,int y,int width,params string[] items){
 var b=new ComboBox{Location=new Point(x,y),Width=width,DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",11)};b.Items.AddRange(items);b.SelectedIndex=0;Controls.Add(b);return b;}
 void Page(string title,string sub){
  watch.Stop();help.RemoveAll();AutoScrollPosition=Point.Empty;foreach(var animacion in Controls.OfType<PalomasBorde>().ToArray()){Controls.Remove(animacion);animacion.Dispose();}Controls.Clear();
 if(title!="PokePigeon")Write(this,"POKEPIGEON",32,14,12,"#FFFFFF",true);
 var navInicio=Btn("Inicio",575,7,90,Landing);navInicio.Height=29;
 var navJugar=Btn("Jugar",674,7,116,()=>Cards(true));navJugar.Height=29;
 var navRandom=Btn("Randomizar",799,7,132,Home);navRandom.Height=29;
 var navCopias=Btn("Copias",940,7,85,AbrirCopias);navCopias.Height=29; help.SetToolTip(navInicio,"Volver al inicio.");help.SetToolTip(navJugar,"Abrir la biblioteca de juegos y partidas.");help.SetToolTip(navRandom,"Configurar una partida aleatoria.");help.SetToolTip(navCopias,"Abrir las copias de seguridad.");
 if(title=="PokePigeon"){var logo=new PictureBox{Bounds=new Rectangle(32,43,30,30),SizeMode=PictureBoxSizeMode.Zoom,Image=Icon.ToBitmap()};Controls.Add(logo);Write(this,title,71,39,23,"#FFFFFF",true);}else Write(this,title,29,39,23,"#FFFFFF",true);Write(this,sub,33,90,11,"#CAD5E6",false);
 status=Write(this,"",32,657,10,"#FFCA74",false);}
 string[] systems={"Nintendo DS","Nintendo 3DS","Nintendo Switch"};
 Hub(){
 Text="PokePigeon  /  Alfa 1.6";Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);BackColor=C("#101521");var desk=Screen.FromPoint(Cursor.Position).WorkingArea;AutoScroll=true;ClientSize=new Size(Math.Min(1590,desk.Width-25),Math.Min(1065,desk.Height-42));StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;watch.Tick+=delegate{RefreshLibrary(false);};Landing();}
 const string SharedTitle="Nintendo DS y 3DS";
 string ProfileName{get{return Sw?systems[2]:SharedTitle;}}
 static int ZXPlatform(string path){
 switch(Path.GetExtension(path).ToLowerInvariant()){
 case ".gb":case ".gbc":case ".gba":case ".sgb":case ".nds":return 0;
 case ".3ds":case ".cci":case ".cxi":case ".cia":case ".app":return 1;
 default:throw new InvalidDataException("Selecciona una ROM compatible de Game Boy, DS o 3DS.");}}
 void Home(){choosePlay=false;
 Page("Elige tu consola","Configura una partida y guarda el resultado por separado.");
 for(int j=0;j<2;j++){int i=j==0?0:2;int x=34+j*504;
 var p=new ConsolaTarjeta{Tipo=2,Doble=j==0,Location=new Point(x,155),Size=new Size(488,206),BackColor=C("#1D2638")};Controls.Add(p);
 Write(p,j==0?"01   /   UNIVERSAL RANDOMIZER ZX":"02   /   POKÉFEUR",20,22,11,colors[i],true);
 Write(p,j==0?"Game Boy, DS y 3DS":systems[i],18,75,19,"#FFFFFF",true);
 Write(p,j==0?"Generaciones I a VII":"Espada y Escudo 1.3.2",20,139,12,"#CAD5E6",false);
 Btn("Configurar   →",x,367,488,()=>Config(i),true);}
 Btn("←  Inicio",34,538,150,Landing);
 AgregarPalomas(538);FitWindow();}
 void AgregarPalomas(int botonY,bool inicio=false){
  var grupo=new PalomasBorde{Bounds=new Rectangle(0,630,1060,80)};Controls.Add(grupo);grupo.SendToBack();
  var sentada=new PalomasBorde{Sentada=true,Secreto=inicio,Bounds=new Rectangle(75,botonY-70,90,70)};Controls.Add(sentada);sentada.SendToBack();
 }
 double sx,sy;
 void FitWindow(){
 sx=Math.Max(1,Math.Min(1.5,ClientSize.Width/1060.0));sy=Math.Max(1,Math.Min(1.5,ClientSize.Height/710.0));
 SuspendLayout();FitControls(this);ResumeLayout(true);}
 void FitControls(Control parent){
 foreach(Control c in parent.Controls){
 var r=c.Bounds;
 if(c is Panel)FitControls(c);
 else c.Font=new Font(c.Font.FontFamily,(float)(c.Font.Size*(1+0.8*(Math.Min(sx,sy)-1))),c.Font.Style);
 c.SetBounds((int)Math.Round(r.X*sx),(int)Math.Round(r.Y*sy),(int)Math.Round(r.Width*sx),(int)Math.Round(r.Height*sy));
 }}

 Panel[] pages=new Panel[7]; Button[] tabs=new Button[5];
 ComboBox bossSize,rivalSize;CheckBox bossGear,rivalGear;
 NumericUpDown threshold;CheckBox force,trap,guard,held;
 ComboBox visible,battle,trainer,statics,types,stats,learn,compat,wild;
 NumericUpDown tl,wl;
 System.Collections.Generic.Dictionary<CheckBox,string[]> extras=new System.Collections.Generic.Dictionary<CheckBox,string[]>();
 bool Sw{get{return platform==2;}}
 Panel pg;
 ComboBox SelectMode(string label,int x,int y,params string[] items){
 Hint(Write(pg,label,x,y,10,"#61E5C2",true),label);var b=Pick(x+2,y+26,318,items);pg.Controls.Add(b);b.Name=label;Hint(b,label);return b;}
 NumericUpDown shinyWild,shinyTrainer,shinyWild3DS;
 string TitleId {get{return game.SelectedIndex==0?"0100ABF008968000":"01008DB008C2C000";}}
 bool LiveRequested {get{return visible.SelectedIndex!=0||battle.SelectedIndex!=0||shinyWild.Value>0;}}
 NumericUpDown Level(string label,int x,int y){
 Hint(Write(pg,label,x,y,10,"#61E5C2",true),label);var n=new NumericUpDown{Location=new Point(x+2,y+27),Minimum=-50,Maximum=50,Increment=5,Width=125,Font=new Font("Segoe UI",11)};pg.Controls.Add(n);n.Name=label;Hint(n,label);return n;}
 CheckBox Box(string label,int x,int y,bool on=false){
 var c=new CheckBox{Text=label,Location=new Point(x,y),AutoSize=true,ForeColor=Color.White,Font=new Font("Segoe UI",10),Checked=on};pg.Controls.Add(c);c.Name=label;Hint(c,label);return c;}
 void Extra(string label,int x,int y,string zx,string sw){
 if((Sw?sw:zx)!="")extras.Add(Box(label,x,y),new[]{zx,sw});}
 Dictionary<string,Control> Fields(){
 var fields=new Dictionary<string,Control>();
 for(int i=0;i<pages.Length;i++)foreach(Control c in pages[i].Controls)
 if(c is CheckBox||c is ComboBox||c is NumericUpDown)fields.Add(i+"/"+c.Name,c);
 return fields;}
 XElement Snapshot(){
 var xml=new XElement("PokeRando",new XAttribute("version",3),new XAttribute("consola",ProfileName));
 foreach(var pair in Fields()){
 Control c=pair.Value;
 string value=c is CheckBox?(((CheckBox)c).Checked?"1":"0"):c is ComboBox?((ComboBox)c).SelectedItem.ToString():((NumericUpDown)c).Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
 xml.Add(new XElement("opcion",new XAttribute("nombre",pair.Key),value));}
 return xml;}
 void SaveProfile(string file){
 string temp=Path.Combine(Path.GetDirectoryName(file),Guid.NewGuid().ToString("N")+".tmp");
 try{Snapshot().Save(temp);if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
 finally{if(File.Exists(temp))File.Delete(temp);}}
 void LoadProfile(string file){
 XElement data;
 using(var input=File.OpenRead(file))
 using(var reader=System.Xml.XmlReader.Create(input,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536}))data=XElement.Load(reader);
 bool old=(string)data.Attribute("version")=="1";if(data.Name!="PokeRando"||(!old&&(string)data.Attribute("version")!="2"&&(string)data.Attribute("version")!="3"))throw new InvalidDataException("Formato de perfil incompatible.");
 string console=(string)data.Attribute("consola");
 if(console!=ProfileName&&(Sw||(console!=systems[0]&&console!=systems[1])))throw new InvalidDataException("El perfil no corresponde a "+ProfileName+".");
 var fields=Fields();var apply=new List<Action>();
 foreach(var entry in data.Elements()){
 string key=(string)entry.Attribute("nombre");Control c;
 if(!Sw&&key=="1/Shiny salvajes 3DS (%) · 0 original")key="1/"+shinyWild3DS.Name;
 if(old&&key=="2/Evolución final desde el nivel 40")key="2/"+force.Name;
 if(entry.Name!="opcion"||key==null||!fields.TryGetValue(key,out c))throw new InvalidDataException("El perfil contiene una opción desconocida o repetida.");
 fields.Remove(key);string v=entry.Value;
 if(c is CheckBox && (v=="1"||v=="0"))apply.Add(()=>((CheckBox)c).Checked=v=="1");
 else if(c is ComboBox && ((ComboBox)c).Items.Contains(v))apply.Add(()=>((ComboBox)c).SelectedItem=v);
 else if(c is NumericUpDown){
 var n=(NumericUpDown)c;int num;
 if(!int.TryParse(v,System.Globalization.NumberStyles.Integer,System.Globalization.CultureInfo.InvariantCulture,out num)||num<n.Minimum||num>n.Maximum)throw new InvalidDataException("Porcentaje de nivel fuera de rango.");
 apply.Add(()=>n.Value=num);}
 else throw new InvalidDataException("Hay un valor incorrecto en el perfil.");}
 if(old){
 foreach(Control field in pages[5].Controls)if(field is CheckBox){var box=(CheckBox)field;fields.Remove("5/"+box.Name);apply.Add(()=>box.Checked=box==guard);}
 fields.Remove("2/"+threshold.Name);apply.Add(()=>threshold.Value=40);}
 if((string)data.Attribute("version")!="3"){
 foreach(Control c in pages[6].Controls)fields.Remove("6/"+c.Name);
 apply.Add(()=>{bossSize.SelectedIndex=rivalSize.SelectedIndex=0;bossGear.Checked=rivalGear.Checked=false;});}
 if(!Sw&&fields.Remove("1/"+shinyWild3DS.Name))apply.Add(()=>shinyWild3DS.Value=0);
 if(!Sw&&fields.Remove("1/"+shinyTrainer.Name))apply.Add(()=>shinyTrainer.Value=-1);
 if(Sw&&fields.Remove("1/"+shinyWild.Name))apply.Add(()=>shinyWild.Value=0);
 if(Sw&&fields.Remove("6/"+leagueLabel))apply.Add(()=>noLeagueMax.Checked=false);
 if(Sw&&fields.Remove("6/"+maxLabel))apply.Add(()=>noMax.Checked=false); if(fields.Count>0)throw new InvalidDataException("Faltan opciones en el perfil.");
 foreach(var change in apply)change();}
 void ProfileDialog(bool save){
 try{
 string folder=Path.Combine(root,"Perfiles",ProfileName);Directory.CreateDirectory(folder);
 using(FileDialog d=save?(FileDialog)new SaveFileDialog{OverwritePrompt=true}:new OpenFileDialog{CheckFileExists=true}){
 d.Title=(save?"Guardar perfil de ":"Cargar perfil de ")+ProfileName;
 if(!save&&!Sw){
 var parent=Path.GetDirectoryName(folder);
 if(!Directory.EnumerateFiles(folder,"*.prando").Any())folder=parent;
 foreach(var name in systems.Take(2)){var oldDir=Path.Combine(parent,name);if(Directory.Exists(oldDir))d.CustomPlaces.Add(oldDir);}
 }
 d.InitialDirectory=folder;d.DefaultExt="prando";d.AddExtension=true;d.Filter="Perfil de PokéRando (*.prando)|*.prando";d.RestoreDirectory=true;
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 if(save)SaveProfile(d.FileName);else LoadProfile(d.FileName);
 status.Text=(save?"Perfil guardado · ":"Perfil cargado · ")+Path.GetFileNameWithoutExtension(d.FileName);}}
 catch(Exception ex){MessageBox.Show(this,ex.Message,save?"No se pudo guardar el perfil":"No se pudo cargar el perfil",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
 string TestProfiles(){
 string summary="";
 for(int i=0;i<3;i++){
 Config(i);string f=Path.GetFullPath("prueba á "+i+".prando");
 SaveProfile(f);
 foreach(Control c in Fields().Values){
 if(c is CheckBox)((CheckBox)c).Checked=!((CheckBox)c).Checked;
 if(c is ComboBox){var b=(ComboBox)c;b.SelectedIndex=(b.SelectedIndex+1)%b.Items.Count;}
 if(c is NumericUpDown)((NumericUpDown)c).Value=c==threshold?55:c==tl?25:c==shinyWild?50:c==shinyTrainer?50:c==shinyWild3DS?50:-15;}
 var expected=Snapshot();SaveProfile(f);
 var fresh=new Hub();fresh.Config(i);fresh.LoadProfile(f);
 if(!XNode.DeepEquals(expected,fresh.Snapshot()))throw new Exception("Error al restaurar "+i);
 var legacy=Snapshot();legacy.SetAttributeValue("version",1);
 foreach(var e in new List<XElement>(legacy.Elements())){string key=(string)e.Attribute("nombre");if((Sw&&key=="1/"+shinyWild.Name)||(!Sw&&key=="1/"+shinyTrainer.Name)||(!Sw&&key=="1/"+shinyWild3DS.Name)||key.StartsWith("6/")||key.StartsWith("5/")||key=="2/"+threshold.Name)e.Remove();else if(key=="2/"+force.Name)e.SetAttributeValue("nombre","2/Evolución final desde el nivel 40");}
 legacy.Save(f);fresh.force.Checked=false;fresh.LoadProfile(f);if((Sw&&fresh.shinyWild.Value!=0)||!fresh.force.Checked||fresh.threshold.Value!=40||!fresh.guard.Checked)throw new Exception("perfil antiguo");
 expected.Save(f);summary+=systems[i]+" "+Fields().Count+" OK. ";
 if(i<2){expected.SetAttributeValue("consola",systems[i]);expected.Save(f);Config(1-i);LoadProfile(f);
 expected.SetAttributeValue("consola",SharedTitle);if(!XNode.DeepEquals(expected,Snapshot()))throw new Exception("Perfil ZX anterior");expected.Save(f);}
 Config(i==2?0:2);var before=Snapshot();
 try{LoadProfile(f);throw new Exception("Consola incorrecta aceptada");}catch(InvalidDataException){}
 if(!XNode.DeepEquals(before,Snapshot()))throw new Exception("Cambios parciales");
 Config(i);before=Snapshot();expected.FirstNode.Remove();expected.Save(f);
 try{LoadProfile(f);throw new Exception("Perfil incompleto aceptado");}catch(InvalidDataException){}
 if(!XNode.DeepEquals(before,Snapshot()))throw new Exception("Perfil incompleto aplicado");
 fresh.Dispose();}
 return summary;}
 string[] paths=new string[2];
 Panel[] sources=new Panel[2];
 Button[] sourceTabs=new Button[2];
 Label[,] summaries=new Label[2,2];
 Button startSwitch;
 string[] sourceNames={"RomFS","ExeFS"};
 void SourceControls(){
 paths=new string[2];
 for(int j=0;j<2;j++){
 int k=j;
 sourceTabs[j]=Btn(j==0?"Selecciona la RomFS":"Selecciona el ExeFS",470+j*189,612,183,()=>{Tab(k+5);if(paths[k]==null)ChooseSource(k);});
 var p=sources[j]=new Panel{Location=new Point(34,177),Size=new Size(992,421),BackColor=C("#1D2638")};Controls.Add(p);
 Write(p,"PASO "+(j+1)+" DE 2",23,22,10,"#61E5C2",true);
 Write(p,sourceTabs[j].Text,20,51,19,"#FFFFFF",true);
 Write(p,j==0?"Elige la carpeta romfs que contiene los datos extraídos del juego.":"Elige la carpeta exefs que contiene main.npdm para aplicar los cambios durante la partida.",22,100,11,"#CAD5E6",false);
 var b=Btn("Examinar carpetas",25,145,222,()=>ChooseSource(k),true);p.Controls.Add(b);
 Write(p,"Carpetas de la partida",22,227,12,"#FFFFFF",true);
 for(int m=0;m<2;m++){
 Write(p,sourceNames[m],23,272+m*42,11,"#61E5C2",true);
 var l=summaries[j,m]=Write(p,"",127,272+m*42,11,"#CAD5E6",false);
 l.AutoSize=false;l.AutoEllipsis=true;l.Size=new Size(830,31);}
 Write(p,"Usa carpetas de la misma edición de Espada o Escudo, versión 1.3.2.",23,374,10,"#CAD5E6",false);
 }
 startSwitch=Btn("Randomizar   →",848,612,178,Run,true);RefreshSources();}
 void RefreshSources(){
 for(int m=0;m<2;m++){
 for(int j=0;j<2;j++){var l=summaries[j,m];l.Text=paths[m]??"Pendiente de selección";l.UseMnemonic=false;help.SetToolTip(l,paths[m]??"");}
 sourceTabs[m].Text=paths[m]==null?(m==0?"Selecciona la RomFS":"Selecciona el ExeFS"):"✓  "+sourceNames[m]+" elegida";}
 startSwitch.Enabled=paths[0]!=null&&paths[1]!=null;
 status.Text=startSwitch.Enabled?"Carpetas seleccionadas. Pulsa «Randomizar» para elegir el destino.":paths[0]==null?"Selecciona la RomFS para continuar.":"Falta seleccionar el ExeFS.";}
 string CheckSource(int k,string dir){
 if(String.IsNullOrEmpty(dir)||!Directory.Exists(dir))throw new IOException("Selecciona una carpeta "+sourceNames[k]+" existente.");
 string path=Path.GetFullPath(dir).TrimEnd('\\','/');
 if(k==0){
 if(!String.Equals(Path.GetFileName(path),"romfs",StringComparison.OrdinalIgnoreCase))path=Path.Combine(path,"romfs");
 if(!Directory.Exists(path)||!System.Linq.Enumerable.Any(Directory.EnumerateFileSystemEntries(path)))throw new IOException("Selecciona la carpeta romfs con los datos del juego. No puede estar vacía.");}
 else if(!File.Exists(Path.Combine(path,"main.npdm")))throw new IOException("No se encontró main.npdm. Selecciona la carpeta exefs del juego.");
 if(String.Equals(path,paths[1-k],StringComparison.OrdinalIgnoreCase))throw new IOException("RomFS y ExeFS deben ser carpetas distintas.");
 return path;}
 void ChooseSource(int k){
 using(var d=new FolderBrowserDialog{Description=k==0?"Selecciona la carpeta romfs del juego":"Selecciona la carpeta exefs que contiene main.npdm",ShowNewFolderButton=false}){
 d.SelectedPath=paths[k]??(paths[1-k]==null?"":Path.GetDirectoryName(paths[1-k]));
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 try{paths[k]=CheckSource(k,d.SelectedPath);RefreshSources();}
 catch(Exception e){MessageBox.Show(this,e.Message,sourceNames[k],MessageBoxButtons.OK,MessageBoxIcon.Warning);}}}
 void Tab(int i){
 if(Sw)for(int j=0;j<2;j++){bool on=i==j+5;sources[j].Visible=on;sourceTabs[j].BackColor=C(on?"#61E5C2":"#27344C");sourceTabs[j].ForeColor=on?BackColor:Color.White;}
 pages[5].Visible=i==0;pages[6].Visible=i==2;for(int j=0;j<5;j++){pages[j].Visible=j==i;tabs[j].BackColor=C(j==i?"#61E5C2":"#27344C");tabs[j].ForeColor=j==i?BackColor:Color.White;}}
 void Config(int i){ SuspendLayout();
 platform=i;extras.Clear();
 Page(Sw?ProfileName:"Game Boy, DS y 3DS",Sw?"Espada y Escudo 1.3.2   ·   Ryujinx   ·   Carpetas romfs y exefs":"GB, GBC y GBA  ·  .gb, .gbc, .gba   DS  ·  .nds      3DS  ·  .3ds, .cci, .cxi, .cia o .app sin cifrar");
 for(int j=0;j<5;j++){int k=j;tabs[j]=Btn(new[]{"Pokémon","Salvajes","Entrenadores","Movimientos","Objetos y MT"}[j],34+199*j,127,196,()=>Tab(k));}
 for(int j=0;j<7;j++){pages[j]=new Panel{Location=new Point(34,j==6?421:j==5?455:177),Size=new Size(992,j==2?236:j==6?177:j==0?270:j==5?143:421),BackColor=C("#1D2638")};Controls.Add(pages[j]);}
 pg=pages[0];starter=SelectMode("Iniciales",15,10,"Sin cambios","Aleatorios","Tres fases · primera de tres");starter.SelectedIndex=2;
 if(Sw){game=SelectMode("Edición",369,10,"Espada","Escudo");help.SetToolTip(starter,"En Espada los modelos del mapa muestran los Pokémon que recibirás.");}
 else Extra("El rival conserva su inicial",369,38,"RivalCarriesStarterThroughout","");
 types=SelectMode("Tipos",15,80,"Sin cambios","Aleatorios","Aleatorios según evolución");
 stats=SelectMode("Estadísticas base",369,80,"Sin cambios","Mezclar valores","Redistribuir al azar");
 opts[3]=Box("Habilidades aleatorias",17,153);
 Extra("Habilidades según evolución",371,153,"AbilitiesFollowEvolutions","-FollowEvolutionsForAbilities");
 opts[4]=Box(Sw?"Evolución por intercambio al nivel 37":"Permitir evoluciones imposibles",17,188);
 Extra("Evoluciones aleatorias",371,188,"EvolutionsMod=3=1","-EvolutionMode Random");
 Extra("Máximo de tres fases al randomizar",371,223,"EvosMaxThreeStages","-EvolutionLimitToThreeStages");
 Extra(Sw?"Amistad por nivel (30)":"Facilitar evoluciones",17,223,"MakeEvolutionsEasier","-NormalizeFriendshipEvolutions:$true");
 Write(pg,"«Tres fases» usa las cadenas originales. Cambiar evoluciones puede alterar su longitud.",14,238,10,"#CAD5E6",false);
 pg=pages[1];
 if(Sw){
 visible=SelectMode("Modelo 3D en el mapa",15,11,"Original","Aleatorio en cada aparición","Fijo por zona","Fijo en todo el juego");
 battle=SelectMode("Especie al entrar en combate",369,11,"Original","Aleatoria en cada combate","Fija por zona","Fija en todo el juego");
 visible.SelectedIndex=battle.SelectedIndex=1;
 Extra("Permitir legendarios en el mapa",17,78,"","-AllowLegendaryLiveVisible");Extra("Permitir legendarios en combate",371,78,"","-AllowLegendaryLiveBattle");
 Write(pg,"Dos sorteos independientes. Pueden coincidir por azar. Sincroniza el mod tras instalarlo.",15,117,10,"#FFCA74",false);
 opts[0]=Box("Cambiar también tablas de hierba",17,156);
 }else{
 wild=SelectMode("Encuentros salvajes",15,11,"Sin cambios","Aleatorios","Por zona","En todo el juego");wild.SelectedIndex=1;
 opts[0]=new CheckBox();
 Extra("Excluir legendarios",371,34,"BlockWildLegendaries","");
 Extra("Potencia similar",17,84,"WildPokemonRestrictionMod=4=1","");
 Extra("Según la hora del día",371,84,"UseTimeBasedEncounters","");
 Extra("Aumentar captura mínima",17,157,"UseMinimumCatchRate MinimumCatchRateLevel=#2","");}
 Extra("Objetos equipados de salvajes",371,156,"RandomizeWildPokemonHeldItems","-RandomizeWildHeldItems");
 statics=SelectMode("Encuentros estáticos",15,202,"Sin cambios","Aleatorios","Potencia similar");
 wl=Level("Nivel de salvajes (%)",369,202);
 if(Sw){
 shinyWild=Level("Shiny salvajes del mapa (%)",369,259);
 shinyWild.Minimum=0;shinyWild.Maximum=100;shinyWild.Increment=1;
 Write(pg,"0 = original · 1 a 100 % por aparición",514,289,10,"#CAD5E6",false);
 var sync=new Button{Text="Sincronizar mod con Ryujinx",Bounds=new Rectangle(16,269,360,35),BackColor=C("#27344A"),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};help.SetToolTip(sync,"Con Ryujinx cerrado, selecciona el mod instalado de la edición elegida. Guarda los archivos sustituidos y sincroniza los encuentros con la SD virtual.");sync.Click+=delegate{SyncSword();};pg.Controls.Add(sync);}
 else {
 shinyWild3DS=Level("Shiny salvajes (%) · 0 original",15,259);shinyWild3DS.Minimum=0;shinyWild3DS.Maximum=99;shinyWild3DS.Increment=1;
 help.SetToolTip(shinyWild3DS,"0 conserva la probabilidad original. De 1 a 99 modifica los salvajes en Pokémon Oro español, la edición española de Esmeralda comprobada, HeartGold español comprobado, Negro, Blanco y sus secuelas con código compatible y juegos compatibles de 3DS. En HeartGold el segundo Pokémon de encuentros dobles y los estáticos conservan la probabilidad original; Gran Encanto puede reducirla y Safari o el concurso pueden tardar más. En Oro, Unown conserva la probabilidad original. En Esmeralda los encuentros pueden tardar más. En 3DS puede afectar huevos y regalos, y se respetan los bloqueos shiny.");
 shinyTrainer=Level("Shiny entrenadores Sol y Luna (%)",369,259);shinyTrainer.Minimum=-1;shinyTrainer.Maximum=100;shinyTrainer.Value=-1;shinyTrainer.Increment=1;
 
 help.SetToolTip(shinyTrainer,"-1 conserva los originales. De 0 a 100 selecciona el porcentaje de Pokémon de entrenadores en Sol, Luna, Ultrasol y Ultraluna. En los demás juegos se ignora.");
 
 }
 pg=pages[2];
 trainer=SelectMode("Equipos de entrenadores",15,12,Sw?new[]{"Sin cambios","Aleatorios","Potencia similar"}:new[]{"Sin cambios","Aleatorios","Potencia similar","Tema por tipo","Distribuidos"});trainer.SelectedIndex=1;
 opts[1]=new CheckBox();tl=Level("Nivel de entrenadores (%)",369,12);
 Extra(Sw?"Permitir legendarios":"Excluir legendarios",17,90,"TrainersBlockLegendaries","-AllowLegendaryTrainers");
 force=Box("Última fase desde el nivel",371,90);
 threshold=new NumericUpDown{Name="Nivel de evolución final",Minimum=1,Maximum=100,Value=40,Width=82,Location=new Point(608,87),Font=new Font("Segoe UI",11)};
 pg.Controls.Add(threshold);Hint(threshold,threshold.Name);
 Extra("Objetos equipados aleatorios",17,131,"RandomizeHeldItemsForBossTrainerPokemon RandomizeHeldItemsForImportantTrainerPokemon RandomizeHeldItemsForRegularTrainerPokemon","ITEM");
 Extra(Sw?"Cuatro movimientos aleatorios":"Mejorar movimientos de rivales",371,131,"BetterTrainerMovesets","MOVE");
 Extra(Sw?"Equipos de seis":"Combates dobles",17,172,"DoubleBattleMode","-ForceAllTeamsToSix");
 Extra(Sw?"Naturalezas aleatorias":"Nombres aleatorios",371,172,"RandomizeTrainerNames","-RandomizeTrainerNatures");
 Extra("Intercambios aleatorios",17,213,"InGameTradesMod=3=1","-TradeMode Random");
 Extra(Sw?"Regalos aleatorios":"Clases de entrenador aleatorias",371,213,"RandomizeTrainerClassNames","-GiftMode Random");

 if(Sw)Write(pg,"Activa «Cuatro movimientos aleatorios» para sortear los ataques de los rivales.",15,241,10,"#FFCA74",false);
 pg=pages[3];learn=SelectMode("Movimientos por nivel",15,12,"Sin cambios","Aleatorios");
 string[] labels={"Potencia","Precisión","PP","Tipo","Categoría física o especial"};
 string[] z={"Powers","Accuracies","PPs","Types","Category"},s={"Power","Accuracy","PP","Types","Category"};
 for(int k=0;k<5;k++)Extra(labels[k],17+k%2*354,101+k/2*42,"RandomizeMove"+z[k],"-RandomizeMove"+s[k]);
 Extra(Sw?"Discos técnicos aleatorios":"Ordenar ataques por potencia",371,185,"ReorderDamagingMoves","-RandomizeTechnicalRecords");
 Write(pg,"Estos ajustes modifican las características de los ataques para todos los Pokémon.",15,267,10,"#CAD5E6",false);
 pg=pages[4];compat=SelectMode("Compatibilidad de MT",15,12,"Sin cambios","Aleatoria","Favorecer el mismo tipo","Universal");
 Extra("MT aleatorias",371,40,"TmsMod=2=1","-TmMoveMode Random");
 opts[2]=Box("Objetos del mapa",17,99,true);
 Extra("Tiendas aleatorias",371,99,"ShopItemsMod=3=2","-RandomizeShopItems");
 Extra("Objetos de Recogida aleatorios",17,145,"PickupItemsMod=2=1","-RandomizePickupItems");
 Extra("Tutores compatibles con todos",371,145,"MoveTutorsCompatibilityMod=4=3","-TutorCompatibilityMode Full");
 Extra(Sw?"Objetos ocultos":"Evitar objetos poco útiles",17,191,"BanBadRandomFieldItems","-RandomizeHiddenItems");
 
 if(Sw){
 Btn("←  Volver",34,612,108,Home);Btn("Guardar perfil",148,612,155,()=>ProfileDialog(true));Btn("Cargar perfil",309,612,155,()=>ProfileDialog(false));SourceControls();
 }else{Btn("←  Volver",34,612,126,Home);Btn("Guardar perfil",172,612,171,()=>ProfileDialog(true));Btn("Cargar perfil",355,612,171,()=>ProfileDialog(false));Btn("Elegir archivos y randomizar   →",668,612,358,Run,true);}
 pg=pages[5];
 Write(pg,"Filtros de habilidades",15,10,12,"#61E5C2",true);
 Write(pg,"Se aplican al activar «Habilidades aleatorias».",15,40,10,"#CAD5E6",false);
 trap=Box("Excluir habilidades de trampeo",17,73);
 guard=Box("Excluir Superguarda",17,105,true);
 Extra("Excluir habilidades negativas",295,73,"BanNegativeAbilities","");
 Extra("Excluir habilidades poco útiles",295,105,"BanBadAbilities","");
 Write(pg,"Objeto del inicial",473,10,12,"#61E5C2",true);
 held=Sw?null:Box("Objeto aleatorio para el inicial",475,73);
 if(Sw)Hint(Write(pg,"Objeto aleatorio para el inicial",475,73,10,"#CAD5E6",false),"Objeto aleatorio para el inicial");
 if(Sw)Write(pg,"No compatible con: "+Exclusions("Objeto aleatorio para el inicial"),473,105,10,"#FFCA74",false);
 pg=pages[6];
 Write(pg,"Dificultad de los combates importantes",22,10,12,"#FFFFFF",true);
 string[] sizes={"Tamaño original","Añadir 1 Pokémon","Añadir 2 Pokémon","Añadir 3 Pokémon","Añadir 4 Pokémon","Completar hasta 6 Pokémon"};
 bossSize=SelectMode("Líderes y Liga",15,41,sizes);
 rivalSize=SelectMode("Rivales y otros combates importantes",369,41,sizes);
 bossGear=Box("Objetos competitivos para líderes",17,105);
 rivalGear=Box("Objetos competitivos para rivales",371,105);
 if(Sw){noMax=Box(maxLabel,17,139);help.SetToolTip(noMax,"Afecta a los ocho gimnasios de Espada. Conserva la Liga, las revanchas y el Dinamax del jugador.");noLeagueMax=Box(leagueLabel,371,139);
 help.SetToolTip(noLeagueMax,"En Espada, impide que tus rivales usen Dinamax o Gigamax desde las semifinales hasta Lionel, incluido el combate contra Berto. No afecta al jugador, los gimnasios ni las revanchas.");
 game.SelectedIndexChanged+=delegate{noMax.Enabled=noLeagueMax.Enabled=game.SelectedIndex==0;};} else Write(pg,"ZX conserva el tamaño de algunos equipos, como el del primer duelo con el rival.",22,141,10,"#FFCA74",false);
 for(int j=0;j<7;j++)foreach(Control c in pages[j].Controls){
 if(c.Left==608)c.Left=846;
 else if(c.Left>=369)c.Left+=144;
 else if(c.Left<20)c.Left+=7;
 if(c is ComboBox)c.Width=443;
 if(j==2&&c.Top>=80)c.Top=78+(int)((c.Top-90)*0.89);
 if(j==0&&c.Top>=153&&c.Top<=223)c.Top=144+(int)((c.Top-153)*0.88);
 if(j!=0&&j!=2&&j!=5&&j!=6)c.Top=14+(int)(c.Top*1.25);
 }
 CountPicker();status.Top=670;status.AutoSize=false;status.AutoEllipsis=true;status.Size=new Size(992,30);Tab(Sw?1:0);FitWindow();ResumeLayout(true);}
 string Advanced(){
 string a="";bool item=false,move=false;
 if(bossSize.SelectedIndex>0)a+=(Sw?" -TrainerExtraPokemonBoss ":" AdditionalBossTrainerPokemon=#")+bossSize.SelectedIndex;
 if(rivalSize.SelectedIndex>0)a+=(Sw?" -TrainerExtraPokemonImportant ":" AdditionalImportantTrainerPokemon=#")+rivalSize.SelectedIndex;
 if(bossGear.Checked)a+=Sw?" -BossBattleItems":" RandomizeHeldItemsForBossTrainerPokemon";
 if(rivalGear.Checked)a+=Sw?" -ImportantBattleItems":" RandomizeHeldItemsForImportantTrainerPokemon";
 if(!Sw&&(bossGear.Checked||rivalGear.Checked))a+=" SensibleItemsOnlyForTrainers";
 if(force.Checked)a+=Sw?" -ForceTrainerFullyEvolved -TrainerFullyEvolvedLevel "+threshold.Value:" TrainersForceFullyEvolved TrainersForceFullyEvolvedLevel=#"+threshold.Value;
 if(trap.Checked)a+=Sw?" -BanTrappingAbilities":" BanTrappingAbilities";
 if(!guard.Checked)a+=Sw?" -AllowWonderGuard":" AllowWonderGuard";
 if(!Sw&&held.Checked)a+=" RandomizeStartersHeldItems";
 foreach(var x in extras)if(x.Key.Checked){string v=x.Value[Sw?1:0];if(v=="ITEM")item=true;else if(v=="MOVE")move=true;else a+=" "+v;}
 int t=trainer.SelectedIndex;int ty=types.SelectedIndex;int c=compat.SelectedIndex;
 if(Sw){
 string[] live={"Vanilla","Random","Zone","Global"},m={"Unchanged","Random","SimilarBST"};
 if(shinyWild.Value>0)a+=" -ModOverworldShiny -OverworldShinyBoostPercent "+shinyWild.Value;
 a+=" -LiveVisibleMode "+live[visible.SelectedIndex]+" -LiveBattleMode "+live[battle.SelectedIndex]+" -OverworldVisiblePoolMode All";
 a+=" -TrainerSpeciesMode "+m[t]+" -TrainerMoveMode "+(move?"Random4":"Unchanged")+" -TrainerItemMode "+(item?"RandomWhenPresent":"Unchanged");
 a+=" -TrainerLevelMultiplier "+(1+tl.Value/100).ToString(System.Globalization.CultureInfo.InvariantCulture)+" -WildLevelPercent "+wl.Value;
 a+=" -StaticEncounterMode "+m[statics.SelectedIndex]+" -TypeMode "+m[Math.Min(ty,1)]+(ty==2?" -FollowEvolutionsForTypes":"");
 a+=" -StatMode "+new[]{"Unchanged","Shuffle","Redistribute"}[stats.SelectedIndex]+" -TmCompatibilityMode "+new[]{"Unchanged","Random","SameType","Full"}[c]+" -LearnsetMoveMode "+m[learn.SelectedIndex];
 }else{
 a+=" WildPokemonMod=4="+wild.SelectedIndex+" TrainersMod=6="+new[]{0,1,1,4,2}[t]+(t==2?" TrainersUsePokemonOfSimilarStrength":"");
 a+=" StaticPokemonMod=4="+new[]{0,2,3}[statics.SelectedIndex]+" TypesMod=3="+new[]{0,2,1}[ty]+" BaseStatisticsMod=3="+stats.SelectedIndex;
 a+=" TmsHmsCompatibilityMod=4="+new[]{0,2,1,3}[c]+" MovesetsMod=4="+(learn.SelectedIndex*2);
 if(tl.Value!=0)a+=" TrainersLevelModified TrainersLevelModifier=#"+tl.Value;
 if(wl.Value!=0)a+=" WildLevelsModified WildLevelModifier=#"+wl.Value;}
 return a;}
 string Folder(string title){
 using(var d=new FolderBrowserDialog{Description=title})return d.ShowDialog()==DialogResult.OK?d.SelectedPath:null;}
 string Q(string s){return "\""+s+"\"";}
 string Mode(int i){return opts[i].Checked?"Random":"Unchanged";}
 string PS(string s){return "'"+s.Replace("'","''")+"'";}
 CheckBox noMax,noLeagueMax;
 const string leagueLabel="Sin Dinamax en la Liga Pokémon";
 const string maxLabel="Sin Dinamax en gimnasios de Espada";
 bool WildBackup{get{return Sw&&game.SelectedIndex==0&&visible.SelectedIndex==1&&battle.SelectedIndex==1;}}
 static readonly int[] gyms={32,36,37,77,108,135,107,144};
 // Roxy, Paul (tres iniciales), Berto, Cathy, Judith, Roy y Lionel (tres iniciales).
 static readonly int[] league={145,130,131,132,134,210,211,213,149,189,190};
 static int RemoveMax(string input,string output,int[] ids){
 int changed=0;
 foreach(int id in ids){
 string rel=@"bin\trainer\trainer_poke\trainer_poke_"+id.ToString("000")+".bin";
 string file=Path.Combine(output,rel);
 var data=File.ReadAllBytes(File.Exists(file)?file:Path.Combine(input,rel));
 if(data.Length==0||data.Length%32!=0||data.Length>192)throw new InvalidDataException("Equipo de entrenador incompatible. ID "+id);
 bool edit=false;
 for(int k=31;k<data.Length;k+=32)if((data[k]&128)!=0){data[k]&=127;changed++;edit=true;}
 if(edit){Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllBytes(file,data);}
 }
 return changed;}
 static void StarterGuide(string dir,string target){
 string file=Path.Combine(dir,@"reports\randomizer-report.json");
 if(!File.Exists(file))return;
 var list=Regex.Match(File.ReadAllText(file),"\"finalStarterSpecies\"\\s*:\\s*\\[([^\\]]+)\\]");
 var rows=Regex.Matches(list.Groups[1].Value,"\"id\"\\s*:\\s*(\\d+)[^}]*?\"en\"\\s*:\\s*\"([^\"]+)\"");
 if(rows.Count!=3)return;
 string html="<!doctype html><html lang=es><meta charset=utf-8><title>Iniciales · PokéRando</title><style>body{background:#101521;color:white;font:18px Segoe UI,sans-serif;text-align:center;padding:8vh 0}main{display:flex;justify-content:center;flex-wrap:wrap;gap:16px}article{background:#1d2738;padding:26px;width:185px;border-radius:16px}img{width:144px;image-rendering:pixelated}b{color:#61e5c2;display:block;font-size:23px}</style><h1>Elige tu inicial</h1><p>En el mapa se muestra el modelo de la especie que recibirás.</p><main>";
 for(int i=0;i<3;i++){
 string id=rows[i].Groups[1].Value;
 html+="<article>Opción "+(i+1)+"<br>";
 var sprite=icons.Value.GetEntry(id+".png");
 if(sprite!=null)using(var s=sprite.Open())using(var bytes=new MemoryStream()){s.CopyTo(bytes);html+="<img alt='' src='data:image/png;base64,"+Convert.ToBase64String(bytes.ToArray())+"'>";}
 html+="<b>"+System.Net.WebUtility.HtmlEncode(rows[i].Groups[2].Value)+"</b>N.º "+id+"</article>";}
 File.WriteAllText(target,html+"</main></html>",Encoding.UTF8);}
 const string LiveConfig=@"config\swsh-mods-exl\config.toml";
 static string Payload(string engine,string title,string name){return Path.Combine(engine,"assets","exlaunch",title,name+"_ryujinx");}
 static void InstallLive(string engine,string title,string mod,string sd,string backup){
 var files=new Dictionary<string,string>();
 foreach(string name in new[]{"main.npdm","subsdk9"})files.Add(Path.Combine(mod,"exefs",name),Payload(engine,title,name));
 if(sd!=null)files.Add(Path.Combine(sd,LiveConfig),Path.Combine(mod,"sdmc",LiveConfig));
 foreach(var pair in files)if(!File.Exists(pair.Value))throw new IOException("Falta "+pair.Value);
 var changed=new List<string>();
 try{foreach(var pair in files){
 var dest=pair.Key;
 if(File.Exists(dest)&&Fingerprint(dest)==Fingerprint(pair.Value))continue;
 Directory.CreateDirectory(Path.GetDirectoryName(dest));
 if(backup!=null&&File.Exists(dest)){Directory.CreateDirectory(backup);File.Copy(dest,Path.Combine(backup,Path.GetFileName(dest)));}
 changed.Add(dest);File.Copy(pair.Value,dest,true);
 if(Fingerprint(dest)!=Fingerprint(pair.Value))throw new IOException("Error al verificar "+dest);
 }}catch{if(backup!=null)foreach(string dest in changed){var old=Path.Combine(backup,Path.GetFileName(dest));if(File.Exists(old))File.Copy(old,dest,true);else File.Delete(dest);}throw;}}
 void SyncSword(){
 try{
 if(Process.GetProcesses().Any(p=>p.ProcessName.StartsWith("Ryujinx",StringComparison.OrdinalIgnoreCase)))throw new IOException("Cierra Ryujinx antes de sincronizar.");
 string mod=Folder(@"Selecciona el mod instalado en Ryujinx\mods\contents\"+TitleId+" que contiene exefs, romfs y sdmc.");
 if(mod==null)return;
 var title=new DirectoryInfo(mod).Parent;
 if(title==null||title.Name.ToUpperInvariant()!=TitleId||title.Parent.Name!="contents"||title.Parent.Parent.Name!="mods"||!Directory.Exists(Path.Combine(mod,"romfs"))||!File.Exists(Path.Combine(mod,@"exefs\subsdk9")))throw new IOException("Elige la carpeta de PokéRando dentro de mods\\contents\\"+TitleId+".");
 string sd=Path.Combine(title.Parent.Parent.Parent.FullName,"sdcard");
 string conf=Path.Combine(mod,"sdmc",LiveConfig);
 if(!Directory.Exists(sd)||!File.Exists(conf)||!Regex.IsMatch(File.ReadAllText(conf),@"(?m)^\[(?:randomizer|overworld_shiny)\]\s+active\s*=\s*true"))throw new IOException("Falta la SD o la configuración activa del mod. Copia también la carpeta sdmc al mod.");
 string backup=CrearCopiaDir(null,"Mod Ryujinx",game.SelectedIndex==0?"Pokémon Espada":"Pokémon Escudo");
 if(MessageBox.Show(this,"Se actualizarán main.npdm y subsdk9 de este mod y la configuración compartida de la SD virtual. Activa solo este randomizador en Ryujinx.\n\n"+mod+"\n"+sd+"\n\nCopia de los archivos sustituidos en "+backup+"\n¿Continuar?",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 InstallLive(Path.GetDirectoryName(Prepare(3,root)),title.Name.ToUpperInvariant(),mod,sd,backup);
 MessageBox.Show(this,"Configuración sincronizada. En el registro de Ryujinx comprueba que aparezca «Loaded config».",Text);
 }catch(Exception err){MessageBox.Show(this,err.Message,Text);}}

 void FinalizeSword(string src,string dest,string outdir){
 var notes=new List<string>();
 if(starter.SelectedIndex!=0)StarterGuide(outdir,Path.Combine(outdir,"Iniciales.html"));
 if(noMax.Checked)notes.Add("Dinamax desactivado en los ocho gimnasios. Permisos retirados: "+RemoveMax(src,dest,gyms));
 if(noLeagueMax.Checked)notes.Add("Dinamax desactivado en la Liga Pokémon hasta Lionel, incluidas las variantes según el inicial. Permisos retirados: "+RemoveMax(src,dest,league));
 if(WildBackup){
 const string rel=@"bin\archive\field\resident\data_table.gfpak";
 string file=Path.Combine(dest,rel),report=Path.Combine(outdir,@"reports\encounter-zones.json");
 if(!File.Exists(file)||Fingerprint(file)==Fingerprint(Path.Combine(src,rel))||!File.Exists(report))throw new Exception("Falta la tabla de encuentros modificada.");
 int models=0,grass=0;
 foreach(var line in File.ReadLines(report)){
 if(line.Contains("\"symbolOverworldEncounter\""))models++;
 if(line.Contains("\"grassEncounter\""))grass++;}
 if(models==0||grass==0)throw new Exception("No se verificaron los encuentros visibles y de hierba.");
 notes.Add("Entradas visibles en el informe: "+models+". Hierba: "+grass+".");
 notes.Add("Si Ryujinx no consigue leer la SD, se usarán las tablas aleatorias. El modelo y el combate pueden coincidir.");}
 if(LiveRequested){
 notes.Add(@"Con Ryujinx cerrado, coloca romfs, exefs y sdmc juntas en mods\contents\0100ABF008968000\Randomizer, dentro de la carpeta de datos de Ryujinx.");
 notes.Add(@"Pulsa Sincronizar mod con Ryujinx en Salvajes y selecciona la carpeta instalada. Alternativa manual: copia sdmc\config\swsh-mods-exl\config.toml a sdcard\config\swsh-mods-exl\config.toml en esa misma carpeta de datos. Guarda una copia de tu mod anterior primero.");
 notes.Add("Para los dos sorteos independientes, busca «Loaded config» en el registro del juego. «MountSD failed» indica un fallo al montar la tarjeta virtual.");}
 if(notes.Count>0)File.WriteAllLines(Path.Combine(outdir,"Espada.txt"),notes,System.Text.Encoding.UTF8);}

 string SwitchArgs(string src,string exe,string dest,int seed=0){
 string a="& .\\CustomSwShRandomizer.ps1 -NoGui -WriteInstallationPackage:$false -InstallToRyujinx:$false -SourceRomfs "+PS(src)+" -SourceExefs "+PS(exe)+" -OutputRomfs "+PS(dest)+" -GameVersion "+(game.SelectedIndex==0?"Sword":"Shield")+" -GrassEncounterMode "+(WildBackup?"Random -EncounterDrawMode FullRandom":Mode(0))+" -AbilityMode "+Mode(3)+Advanced();
 if(opts[2].Checked)a+=" -RandomizeFieldItems";
 if(opts[4].Checked)a+=" -NormalizeTradeEvolutions:$true -TradeEvolutionLevel 37";
 if(starter.SelectedIndex==1)a+=" -StarterMode Random";
 if(starter.SelectedIndex==2){
 var pool=new System.Collections.Generic.List<int>{1,4,7,10,43,60,66,92,111,147,172,173,174,220,246,252,255,258,270,273,280,293,304,328,355,363,371,374,403,440,506,519,524,532,535,543,551,574,577,582,599,607,610,633,661,679,704,722,725,728,736,761,782,810,813,816,821,824,837,856,859,885};
 
 var r=seed==0?new Random():new Random(seed);for(int k=1;k<=3;k++){int n=r.Next(pool.Count);a+=" -Starter"+k+" "+pool[n];pool.RemoveAt(n);}}
 return seed==0?a:a+" -Seed "+seed;}
 async void Run(){opts[1].Checked=trainer.SelectedIndex!=0;if(!Sw)opts[0].Checked=wild.SelectedIndex!=0;
 bool sw=platform==2;string src="",exe="",outdir="";
 try{
 if(sw){
 for(int k=0;k<2;k++)try{paths[k]=CheckSource(k,paths[k]);}catch{paths[k]=null;Tab(5+k);RefreshSources();throw;}
 src=paths[0];exe=paths[1];}
 else{using(var d=new OpenFileDialog{Title="Elige tu juego de Game Boy, DS o 3DS",Filter="Game Boy, DS y 3DS (ZX)|*.gb;*.gbc;*.gba;*.sgb;*.nds;*.3ds;*.cci;*.cxi;*.cia;*.app|Game Boy, Color y Advance|*.gb;*.gbc;*.gba;*.sgb|Nintendo DS|*.nds|Nintendo 3DS|*.3ds;*.cci;*.cxi;*.cia;*.app"}){if(d.ShowDialog()!=DialogResult.OK)return;src=d.FileName;platform=ZXPlatform(src);}}
 if(platform==0&&!GbFile(src)&&held.Checked){
 byte[] code=new byte[3];using(var f=File.OpenRead(src)){f.Position=12;f.Read(code,0,3);}
 string id=System.Text.Encoding.ASCII.GetString(code);
 if(id!="ADA"&&id!="APA"&&id!="CPU"){Tab(0);MessageBox.Show("Objeto aleatorio para el inicial\r\nNo compatible con: "+Exclusions("Objeto aleatorio para el inicial")+"\r\nDesmarca la opción para continuar.",Text);return;}}
 string parent=Folder("Selecciona dónde crear la carpeta de resultados");if(parent==null)return;
 if(sw)foreach(string path in new[]{src,exe})if((parent+"\\").StartsWith(path.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("Guarda el resultado fuera de romfs y exefs.");
 outdir=Path.Combine(parent,"PokeRando-"+Guid.NewGuid().ToString("N").Substring(0,8));
 int total=(int)count.Value;
 Busy(true);
 await Batch(outdir,total,OutputExtension(src),(o,f,n)=>Generate(src,exe,o,f,n));
 status.Text=completed==total?(total==1?"Partida generada.":"Se han generado "+total+" partidas."):"Lote detenido. Partidas terminadas: "+completed+" de "+total+".";
 }catch(Exception e){status.Text="Proceso interrumpido.";MessageBox.Show(e.Message,Text);}
 finally{Busy(false);}
 if(Directory.Exists(outdir))try{Process.Start(outdir);}catch(Exception){MessageBox.Show(outdir,Text);}
 }
 // ZX rebuilds 3DS titles as NCCH (.cxi), regardless of the input container.
 string OutputExtension(string src){return platform==1?".cxi":Path.GetExtension(src);}
 async Task<string> TestBatch(){
 var ctx=System.Threading.SynchronizationContext.Current;
 System.Threading.SynchronizationContext.SetSynchronizationContext(null);
 try{
 string tmp=Path.Combine(Environment.CurrentDirectory,"lote-"+Guid.NewGuid().ToString("N"));
 for(int k=0;k<3;k++){
 Config(k==1?0:k);if(k!=2)platform=ZXPlatform(k==0?"input.NDS":"input.CCI");count.Value=3;var seeds=new HashSet<int>();
 string dir=Path.Combine(tmp,k.ToString());
 await Batch(dir,3,OutputExtension(k==0?"input.nds":"input.cci"),(o,f,n)=>{
 if(k==1&&Path.GetExtension(f)!=".cxi")throw new Exception("Extensión 3DS");if(!seeds.Add(n))throw new Exception("Semilla repetida");
 if(Sw){Directory.CreateDirectory(f);File.WriteAllText(Path.Combine(f,"test.txt"),SwitchArgs("romfs","exefs",f,n));}
 else File.WriteAllText(f,n.ToString());
 return Task.FromResult(0);});
 if(completed!=3||Directory.GetDirectories(dir).Length!=3)throw new Exception("Lote");
 }
 Config(0);bool rejected=false;
 try{await Batch(Path.Combine(tmp,"duplicados"),3,".nds",(o,f,n)=>{File.WriteAllText(f,"igual");return Task.FromResult(0);});}
 catch(Exception e){rejected=e.InnerException is InvalidDataException;}
 if(!rejected||completed!=1)throw new Exception("Duplicados");
 await Batch(Path.Combine(tmp,"parada"),3,".nds",(o,f,n)=>{File.WriteAllText(f,"ok");stopping=true;return Task.FromResult(0);});
 if(completed!=1)throw new Exception("Parada");
 return "Lotes simulados OK "+tmp+" ";
 }finally{System.Threading.SynchronizationContext.SetSynchronizationContext(ctx);}}
 NumericUpDown count;
 Button stop;
 bool stopping;
 int completed;
 void CountPicker(){
 const string title="Partidas";
 Hint(Write(this,title,786,48,11,"#61E5C2",true),title);
 count=new NumericUpDown{Minimum=1,Maximum=99,Value=1,Location=new Point(884,45),Width=142,Font=new Font("Segoe UI",12)};
 Controls.Add(count);Hint(count,title);
 stop=Btn("Parar al terminar esta",776,663,250,()=>{stopping=true;stop.Text="Parando al terminar…";stop.Enabled=false;});
 stop.Visible=false;}
 void Busy(bool busy){
 foreach(Control c in Controls)if(c!=stop&&c!=status)c.Enabled=!busy;
 if(Sw&&!busy)startSwitch.Enabled=paths[0]!=null&&paths[1]!=null;
 stop.Enabled=true;stop.Text="Parar al terminar esta";stop.Visible=busy&&count.Value>1;status.Width=(int)(sx*(busy?726:992));}
 static string Fingerprint(string file){
 using(var stream=File.OpenRead(file))using(var hash=System.Security.Cryptography.SHA256.Create())
 return Convert.ToBase64String(hash.ComputeHash(stream));}
 async Task Batch(string folder,int total,string ext,Func<string,string,int,Task> generate){
 completed=0;stopping=false;
 var hashes=new HashSet<string>();var seeds=new HashSet<int>();var rng=new Random();
 Directory.CreateDirectory(folder);
 for(int i=1;i<=total&&!stopping;i++){
 string name=total==1?"Partida":"Partida-"+i.ToString("D2");
 string output=total==1?folder:Path.Combine(folder,name);
 Directory.CreateDirectory(output);
 string file=Path.Combine(output,Sw?"romfs":name+(platform==0&&!testing?"-"+Path.GetFileName(folder).Replace("PokeRando-",""):"")+ext);
 status.Text="Generando partida "+i+" de "+total+"…";
 int seed;do{seed=rng.Next(1,int.MaxValue);}while(!seeds.Add(seed));
 try{
 await generate(output,file,seed);
 if(total>1&&!Sw){
 status.Text="Verificando partida "+i+" de "+total+"…";
 string key=await Task.Run(()=>Fingerprint(file));
 if(!hashes.Add(key))throw new InvalidDataException("La ROM coincide con otra del lote. Activa más opciones aleatorias.");}
 if(!Sw&&!testing)try{Register(GbFile(file)?GB:platform,file);}catch(IOException){}catch(UnauthorizedAccessException){}
 completed++;
 }catch(Exception e){
 if(total>1)try{Directory.Move(output,output+"-INCOMPLETA");}catch(IOException){}catch(UnauthorizedAccessException){}
 throw new Exception("Partida "+i+" de "+total+". "+e.Message,e);}
 }}
 async Task Generate(string src,string exe,string outdir,string dest,int seed){
 bool sw=Sw;
 bool emerald=!sw&&shinyWild3DS.Value>0&&platform==0&&EmeraldSupported(src);
 bool heartGold=!sw&&shinyWild3DS.Value>0&&platform==0&&HeartGoldSupported(src);
 bool gold=platform==0&&shinyWild3DS.Value>0&&GoldSupported(src);
int idx=starter.SelectedIndex;
 for(int k=0;k<5;k++)if(opts[k].Checked)idx+=3*(1<<k);
 string cmd=sw?SwitchArgs(src,exe,dest,seed):"";
 string dir=await Task.Run(()=>Path.GetDirectoryName(Prepare(sw?3:0,root)));
 string args;
 string dsHelper=Path.Combine(outdir,"ShinyHeartGold.exe"), dsPre=Path.Combine(outdir,"shiny-heartgold-temporal.nds");
 bool dsHelperOwned=false, dsPreOwned=false;
 try{
 if(sw)args="-NoProfile -ExecutionPolicy RemoteSigned -EncodedCommand "+Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes("$ErrorActionPreference='Stop'; "+cmd));
 else{
 string preset=Path.Combine(outdir,"Ajustes.rnqs");
 using(var z=new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("4.zip")))z.GetEntry(idx+".rnqs").ExtractToFile(preset);
 string helper=Path.Combine(outdir,"Adapter.class");
 using(var fs=File.Create(helper))using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Adapter.class"))stream.CopyTo(fs);
 var prep=new ProcessStartInfo("java.exe","-cp "+Q(outdir+";"+Path.Combine(dir,"PokeRandoZX.jar"))+" Adapter "+Q(preset)+Advanced()){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var p=Process.Start(prep)){var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();await Task.Run(()=>p.WaitForExit());File.WriteAllText(Path.Combine(outdir,"Opciones.txt"),await stdout+await stderr);if(p.ExitCode!=0)throw new Exception("Error al crear el perfil. Consulta Opciones.txt.");}
 File.Delete(helper);
 string zxSource=src;
 if(heartGold){
 if(File.Exists(dsHelper)||File.Exists(dsPre))throw new IOException("Ya existen archivos temporales de HeartGold en la carpeta de resultados.");
 using(var fs=new FileStream(dsHelper,FileMode.CreateNew,FileAccess.Write)){dsHelperOwned=true;using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ShinyHeartGold.exe"))stream.CopyTo(fs);}
 await RunHeartGoldHelper(dsHelper,"create "+Q(src)+" "+Q(dsPre)+" "+shinyWild3DS.Value,outdir);
 dsPreOwned=true;zxSource=dsPre;
 }
 args="-Xmx4608M -jar PokeRandoZX.jar cli -s "+Q(preset)+" -i "+Q(zxSource)+" -o "+Q(dest)+" -l";}

 var info=new ProcessStartInfo(sw?Path.Combine(Environment.SystemDirectory,"WindowsPowerShell\\v1.0\\powershell.exe"):"java.exe",args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,RedirectStandardError=true,RedirectStandardOutput=true};
 if(sw){
 var py=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Python");
 if(Directory.Exists(py))foreach(var d in Directory.GetDirectories(py,"Python3*"))if(File.Exists(Path.Combine(d,"python.exe")))info.EnvironmentVariables["PATH"]=d+";"+info.EnvironmentVariables["PATH"];}
 using(var proc=Process.Start(info)){
 var o=proc.StandardOutput.ReadToEndAsync();var e=proc.StandardError.ReadToEndAsync();await Task.Run(()=>proc.WaitForExit());
 File.WriteAllText(Path.Combine(outdir,"Proceso.txt"),await o+"\r\n"+await e);
 if(platform==1&&proc.ExitCode!=0)throw new Exception("ZX no pudo randomizar este archivo. Comprueba que sea un juego base compatible sin cifrar. Consulta Proceso.txt en la carpeta de resultados.");
 if(proc.ExitCode!=0 || !(sw?Directory.Exists(dest)&&Directory.GetFiles(dest,"*",SearchOption.AllDirectories).Length>0:File.Exists(dest)&&new FileInfo(dest).Length>0))throw new Exception("No se pudo generar la partida. Consulta Proceso.txt en la carpeta de resultados.");}
 if(heartGold)await RunHeartGoldHelper(dsHelper,"verify "+Q(dsPre)+" "+Q(dest),outdir);
 }catch{if(heartGold&&dsPreOwned)File.WriteAllText(Path.Combine(outdir,"NO_VERIFICADO.txt"),"El resultado no ha superado la verificación shiny de HeartGold. Consulta ShinyHeartGold.txt y Proceso.txt.");throw;}
 finally{if(dsHelperOwned&&File.Exists(dsHelper))File.Delete(dsHelper);if(dsPreOwned&&File.Exists(dsPre))File.Delete(dsPre);}
 if(platform==0&&shinyWild3DS.Value>0&&!heartGold&&Path.GetExtension(src).Equals(".nds",StringComparison.OrdinalIgnoreCase)){
 string helper=Path.Combine(outdir,"WildFive.class"),tmp=Path.Combine(outdir,Guid.NewGuid().ToString("N")+".nds");
 using(var fs=new FileStream(helper,FileMode.CreateNew,FileAccess.Write))
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("WildFive.class"))stream.CopyTo(fs);
 try{
 var psi=new ProcessStartInfo("java.exe","-Xmx2048M -cp "+Q(outdir+";"+Path.Combine(dir,"PokeRandoZX.jar"))+" WildFive "+Q(dest)+" "+Q(tmp)+" "+shinyWild3DS.Value){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var p=Process.Start(psi)){
 var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();
 await Task.Run(()=>p.WaitForExit());
 File.AppendAllText(Path.Combine(outdir,"Proceso.txt"),"\r\n"+await o+"\r\n"+await e);
 if(p.ExitCode!=0)throw new IOException("No se pudo verificar el ajuste shiny de DS. Consulta Proceso.txt.");
 if(File.Exists(tmp))File.Replace(tmp,dest,null);
 }
 }finally{File.Delete(helper);File.Delete(tmp);}
 }
 if(gold){ApplyGoldShiny(dest,(int)shinyWild3DS.Value);File.AppendAllText(Path.Combine(outdir,"Proceso.txt"),"\r\nShiny salvajes Oro: "+shinyWild3DS.Value+" %. Unown conserva la probabilidad original.\r\n");}
 if(emerald){
 string helper=Path.Combine(outdir,"ShinyEsmeralda.exe");
 using(var fs=File.Create(helper))using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ShinyEsmeralda.exe"))stream.CopyTo(fs);
 try{
 var pinfo=new ProcessStartInfo(helper,Q(src)+" "+Q(dest)+" "+shinyWild3DS.Value){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var p=Process.Start(pinfo)){var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();await Task.Run(()=>p.WaitForExit());File.AppendAllText(Path.Combine(outdir,"Proceso.txt"),"\r\n"+await o+"\r\n"+await e);if(p.ExitCode!=0)throw new Exception("No se pudo aplicar shiny salvaje a Esmeralda. Consulta Proceso.txt.");}
 }finally{if(File.Exists(helper))File.Delete(helper);}
 }
 if(!sw&&shinyWild3DS.Value>0&&platform==1){
 string helper=Path.Combine(outdir,"ShinyWild3DS.class"), tmp=Path.Combine(outdir,"shiny-salvajes-temporal.cxi");
 using(var fs=File.Create(helper))using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ShinyWild3DS.class"))stream.CopyTo(fs);
 try{
 var pinfo=new ProcessStartInfo("java.exe","-Xmx4608M -cp "+Q(outdir+";"+Path.Combine(dir,"PokeRandoZX.jar"))+" ShinyWild3DS "+Q(dest)+" "+Q(tmp)+" "+shinyWild3DS.Value){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var p=Process.Start(pinfo)){var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();await Task.Run(()=>p.WaitForExit());File.AppendAllText(Path.Combine(outdir,"Proceso.txt"),"\r\n"+await o+"\r\n"+await e);if(p.ExitCode!=0||!File.Exists(tmp))throw new Exception("No se pudo aplicar shiny salvaje. Esta opción requiere un juego compatible de 3DS. Consulta Proceso.txt.");}
 File.Delete(dest);File.Move(tmp,dest);
 }finally{if(File.Exists(helper))File.Delete(helper);if(File.Exists(tmp))File.Delete(tmp);}
 }
 if(platform==1&&shinyTrainer.Value>=0){
 string helper=Path.Combine(outdir,"Trainer13.class"), tmp=Path.Combine(outdir,"shiny-temporal.cxi");
 using(var fs=File.Create(helper))using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Trainer13.class"))stream.CopyTo(fs);
 try{
 var pinfo=new ProcessStartInfo("java.exe","-Xmx4608M -cp "+Q(outdir+";"+Path.Combine(dir,"PokeRandoZX.jar"))+" Trainer13 "+Q(dest)+" "+Q(tmp)+" "+shinyTrainer.Value+" "+seed){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var p=Process.Start(pinfo)){var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();await Task.Run(()=>p.WaitForExit());File.AppendAllText(Path.Combine(outdir,"Proceso.txt"),"\r\n"+await o+"\r\n"+await e);if(p.ExitCode==3)return; if(p.ExitCode!=0||!File.Exists(tmp))throw new Exception("No se pudo verificar el ajuste shiny de entrenadores. Consulta Proceso.txt.");}
 File.Delete(dest);File.Move(tmp,dest);
 }finally{if(File.Exists(helper))File.Delete(helper);if(File.Exists(tmp))File.Delete(tmp);}
 }
 if(sw&&game.SelectedIndex==0)FinalizeSword(src,dest,outdir); if(sw&&(LiveRequested)){
 InstallLive(dir,TitleId,outdir,null,null);
 string config=Path.Combine(outdir,@"sdmc\config\swsh-mods-exl\config.toml");
 string content=File.Exists(config)?File.ReadAllText(config):"";
 if(shinyWild.Value>0&&!Regex.IsMatch(content,@"(?m)^\[overworld_shiny\]\s+active\s*=\s*true\s+boosted_percentage\s*=\s*"+shinyWild.Value+@"\s*$"))throw new Exception("No se verificó la probabilidad shiny.");
 if(shinyWild.Value>0)File.WriteAllText(Path.Combine(outdir,"Shiny.txt"),"Shiny salvajes del mapa: "+shinyWild.Value+" %. Instala romfs, exefs y sdmc en el mod de "+TitleId+" y pulsa Sincronizar mod con Ryujinx en Salvajes.");
 string[] modes={"vanilla","random","zone","global"};
 if(!File.Exists(Path.Combine(outdir,@"exefs\subsdk9"))||!content.Contains("visible_mode = "+Q(modes[visible.SelectedIndex]))||!content.Contains("battle_mode = "+Q(modes[battle.SelectedIndex])))throw new Exception("No se han verificado los encuentros en directo. Revisa exefs y el archivo Proceso.txt antes de instalar el mod.");}
 }
 static string Prepare(int i,string root){
 string dir=Path.Combine(root,(i==3?"v426-":"v3-")+i), file=Path.Combine(dir,files[i]);
 if(!File.Exists(file)){
 string tmp=Path.Combine(root,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
 using(var z=new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream(i+".zip")))z.ExtractToDirectory(tmp);
 if(!File.Exists(Path.Combine(tmp,files[i])))throw new IOException("Paquete incompleto.");
 Directory.Move(tmp,dir);
 }
 return file;}
 async void Launch(int i){
 Enabled=false;status.Text="Preparando "+names[i]+"…";
 try{
 string f=await Task.Run(()=>Prepare(i,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PokeRandoHub")));
 Process.Start(new ProcessStartInfo(f){WorkingDirectory=Path.GetDirectoryName(f),UseShellExecute=true});
 status.Text="Inicio solicitado para "+names[i]+".";
 }catch(Exception e){status.Text="No se pudo abrir "+names[i];MessageBox.Show(e.Message,Text);}
 finally{Enabled=true;}
 }
 static void ShowStartup(bool test){
 using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("inicio429.gif")){
 if(stream==null){if(test)throw new IOException("Falta la animación de inicio.");Application.Run(new Hub());return;}
 using(var picture=Image.FromStream(stream))
 using(var splash=new Form{Text="PokéRando",StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,ClientSize=new Size(400,400),BackColor=ColorTranslator.FromHtml("#101521")})
 using(var box=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=ColorTranslator.FromHtml("#101521"),Image=picture})
 using(var timer=new System.Windows.Forms.Timer{Interval=20})
 using(var context=new ApplicationContext()){
 Form main=null;var clock=new Stopwatch();long fadeStart=-1;
 splash.Controls.Add(box);
 timer.Tick+=delegate{
 if(fadeStart<0){if(clock.ElapsedMilliseconds<1650)return;
 main=test?new Form{Text="Prueba de transición",ShowInTaskbar=false,ClientSize=new Size(500,350),StartPosition=FormStartPosition.CenterScreen,BackColor=ColorTranslator.FromHtml("#101521")}:new Hub();
 main.Opacity=0;context.MainForm=main;main.Show();splash.BringToFront();fadeStart=clock.ElapsedMilliseconds;return;}
 double t=Math.Min(1.0,(clock.ElapsedMilliseconds-fadeStart)/400.0);double eased=t*t*(3-2*t);
 main.Opacity=eased;splash.Opacity=1.0-eased;
 if(t>=1){timer.Stop();main.Opacity=1;box.Image=null;splash.Close();main.Activate();if(test)main.Close();}};
 splash.Shown+=delegate{clock.Start();timer.Start();};splash.Show();Application.Run(context);}}}
 [STAThread] static void Main(string[] args){if(Hub.RunUpdateHelper(args))return;Hub.ScheduleUpdateCleanup();AppDomain.CurrentDomain.AssemblyResolve+=ResolveReader;Start(args);} static void Start(string[] args){
 if(args.Length==1 && args[0]=="--test-splash"){Application.EnableVisualStyles();ShowStartup(true);return;}
 if(args.Length==1 && args[0]=="--test"){try{
Application.EnableVisualStyles();var h=new Hub();h.testing=true;h.root=Path.Combine(Environment.CurrentDirectory,"t410"+Guid.NewGuid().ToString("N").Substring(0,5));h.CheckLibrary();var test=h.TestBatch();while(!test.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(5);}string audit=test.GetAwaiter().GetResult()+h.TestProfiles()+"Inicio "+h.Audit(h);for(int i=0;i<3;i++){h.Config(i);h.bossSize.SelectedIndex=h.rivalSize.SelectedIndex=5;h.bossGear.Checked=h.rivalGear.Checked=true;File.WriteAllText("difficulty"+i+".txt",h.Sw?h.SwitchArgs("romfs","exefs","salida"):h.Advanced());int warnings=0;foreach(var field in h.Fields().Values){string tip=h.help.GetToolTip(field);if(tip.Contains("No compatible con:")){warnings++;File.AppendAllText("tips40.txt",i+" "+field.Name+" "+tip+"\r\n");}if(field.Name=="Facilitar evoluciones"&&tip.Contains("No compatible con:"))throw new Exception("Amistad");}if(warnings!=new[]{3,3,0}[i])throw new Exception("Avisos "+warnings);audit+=" "+h.systems[i]+" "+h.Audit(h);if(h.starter.SelectedIndex!=2)throw new Exception();h.CreateControl();File.WriteAllText("normal"+i+".txt",h.Sw?h.SwitchArgs("romfs","exefs","salida"):h.Advanced());foreach(var pair in h.extras)pair.Key.Checked=true;h.force.Checked=h.trap.Checked=true;h.threshold.Value=55;h.guard.Checked=false;if(!h.Sw)h.held.Checked=true;h.tl.Value=20;h.wl.Value=-10;h.trainer.SelectedIndex=2;h.learn.SelectedIndex=1;h.compat.SelectedIndex=2;h.types.SelectedIndex=2;h.stats.SelectedIndex=2;h.statics.SelectedIndex=2;if(!h.Sw)File.WriteAllText("advanced.txt",h.Advanced());}
File.WriteAllText("switch-test.txt",h.SwitchArgs("romfs","exefs","salida"));
using(var z=new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("4.zip")))for(int k=0;k<96;k++)if(z.GetEntry(k+".rnqs").Length==0)throw new Exception();
h.ShowInTaskbar=false;h.Opacity=0;h.Show();foreach(Size size in new[]{new Size(1060,710),new Size(1340,850),new Size(1590,1065)}){h.ClientSize=size;
for(int i=-1;i<3;i++){
 if(i<0){h.Home();if(h.Controls.OfType<Button>().Count(b=>b.Text.StartsWith("Configurar"))!=2)throw new Exception("Menú");}else h.Config(i);
 for(int j=0;j<(i<0?1:i==2?7:5);j++){
 if(i>=0)h.Tab(j);Application.DoEvents();
 if(i>=0&&h.pages[5].Visible!=(j==0))throw new Exception("Filtros");
 if(i>=0&&h.pages[6].Visible!=(j==2))throw new Exception("Dificultad");
 foreach(Control p in h.Controls)if(p.Visible&&p is Panel)foreach(Control c in p.Controls){
 if(!p.ClientRectangle.Contains(c.Bounds))throw new Exception("Fuera "+c.Text+" "+c.Bounds);
 foreach(Control other in p.Controls)if(c!=other&&c.Bounds.IntersectsWith(other.Bounds))throw new Exception("Solapamiento "+c.Text+" / "+other.Text);}
 if(i==2&&j==5)using(var b=new Bitmap(h.ClientSize.Width,h.ClientSize.Height)){h.DrawToBitmap(b,h.ClientRectangle);b.Save("view39-"+size.Width+".png");}
 }}
 }h.Config(2);h.Show();Application.DoEvents();
 string dir=Path.Combine(Environment.CurrentDirectory,"source-test-"+Guid.NewGuid().ToString("N"));
 string rom=Path.Combine(dir,"romfs"),exe=Path.Combine(dir,"exefs");Directory.CreateDirectory(rom);Directory.CreateDirectory(exe);
 File.WriteAllText(Path.Combine(rom,"sample"),"test");File.WriteAllText(Path.Combine(exe,"main.npdm"),"test");
 if(h.startSwitch.Enabled)throw new Exception("inicial");
 try{h.CheckSource(1,rom);throw new Exception("incorrecta");}catch(IOException){}
 h.paths[0]=h.CheckSource(0,dir);h.RefreshSources();if(h.startSwitch.Enabled)throw new Exception("parcial");
 h.paths[1]=h.CheckSource(1,exe);h.RefreshSources();h.Tab(1);h.Tab(6);
 if(!h.startSwitch.Enabled||h.paths[0]!=rom||h.paths[1]!=exe)throw new Exception("selección");
 h.CheckLibrary();h.ClientSize=new Size(1590,1065);for(int view=0;view<4;view++){
 if(view==0)h.Landing();else if(view==1)h.Cards(true);else h.Library(view-2);
 if(view==2)h.SetLibraryTab(true); if(view==2)for(int ii=0;ii<h.library.Items.Count;ii++){h.library.SelectedIndex=ii;if(h.Selected.title=="PokemonNegro2")break;}
 Application.DoEvents();using(var b=new Bitmap(h.ClientSize.Width,h.ClientSize.Height)){h.DrawToBitmap(b,h.ClientRectangle);b.Save("team41"+view+".png");}
 if(view==2&&h.library.Items.Count>0){
 var mon=h.details.Controls.OfType<PokeButton>().First(c=>c.mon.Species==81).mon;
 if(LevelOf(mon)!=29||mon.Stat_HPCurrent!=60)throw new Exception("Datos de Magnemite");
 using(var f=h.Card(mon,"Equipo")){f.Opacity=0;f.Show();Application.DoEvents();using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(0,0,f.Width,f.Height));b.Save("poke41.png");}}
 h.testNotes=Path.Combine(Environment.CurrentDirectory,"marcas-"+Guid.NewGuid().ToString("N"));h.locations=true;h.ShowData();Application.DoEvents();
 if(h.routeBody.Controls[1].Name!="Ruta 19"||h.routeBody.Controls[2].Name!="Ruta 20"||h.routeBody.Controls[3].Name!="Rancho Ocre")throw new Exception("Orden");
 if(!h.routeBody.Controls["Pasadizo Ancestral"].Controls.OfType<PokeButton>().Any(c=>c.mon.Species==81))throw new Exception("Capturas");
 if(!h.routeBody.Controls.ContainsKey("Cueva Loza")||h.routeBody.Controls.ContainsKey("Pueblo Arcilla")||!h.routeBody.Controls.ContainsKey("Ciudad Engobe"))throw new Exception("Faltan zonas");
 h.GoToPlace(h.jump.FindStringExact("Rancho Ocre")-1);Application.DoEvents();
 if(h.routeBody.Controls["Rancho Ocre"].Top!=0)throw new Exception("Salto");
 using(var screenshot=new Bitmap(h.ClientSize.Width,h.ClientSize.Height)){h.DrawToBitmap(screenshot,h.ClientRectangle);screenshot.Save("catalog43.png");}
 h.GoToPlace(0);var act=h.routeBody.Controls[1].Controls.OfType<Button>().Last();act.PerformClick();h.ShowData();Application.DoEvents();
 if(h.routeBody.Controls[1].BackColor!=C("#632736"))throw new Exception("Marca");
 using(var b=new Bitmap(h.ClientSize.Width,h.ClientSize.Height)){h.DrawToBitmap(b,h.ClientRectangle);b.Save("routes42.png");}
 h.routeBody.Controls[1].Controls.OfType<Button>().Last().PerformClick();h.ShowData();if(h.routeBody.Controls[1].BackColor==C("#632736"))throw new Exception("Deshacer");h.testNotes=null;
 }} 
 var reports=new List<string>();
 foreach(var edition in new[]{"HGSS","DP","Pt","B","W","B2","W2","X","Y","OR","AS","SN","MN","US","UM"}){
 var map=new Dictionary<string,string>();var list=Places(edition,map);if(list.Any(n=>!map.ContainsKey(n)||!map[n].All(methodNames.ContainsKey)))throw new Exception("Métodos "+edition);if(list.Count<35||list.Any(n=>n.StartsWith("Gimnasio")||String.IsNullOrWhiteSpace(n))||list.Distinct().Count()!=list.Count)throw new Exception("Catálogo "+edition);
 reports.Add(edition+" "+list.Count+" "+String.Join("|",list));}
 File.WriteAllLines("report414.txt",reports);
 h.Close();File.WriteAllText("check414.txt","OK "+audit);}catch(Exception ex){File.WriteAllText("check414.txt",ex.ToString());}return;}
 Application.EnableVisualStyles();ShowStartup(false);}
}





























































































