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
 const int NS=2;
 string ReadDir{get{return Path.Combine(root,"Lector024");}}
 string Lector(string operation,string input,string xml,string output){
 string dll=Path.Combine(ReadDir,"Lector.dll");
 if(!File.Exists(dll)){
 Directory.CreateDirectory(root);
 string tmp=ReadDir+Guid.NewGuid().ToString("N");
 try{using(var r=Assembly.GetExecutingAssembly().GetManifestResourceStream("lector024.zip"))
 using(var zip=new ZipArchive(r))zip.ExtractToDirectory(tmp);
 Directory.Move(tmp,ReadDir);}finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}}
 string host=Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432")??Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"dotnet","dotnet.exe");
 if(!File.Exists(host))throw new IOException("Instala .NET 10 Runtime x64 para consultar guardados de Switch y añadir caramelos.");
 var info=new ProcessStartInfo(host,Q(dll)+" "+operation+" "+Q(input)+" "+Q(xml)+" "+Q(output)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=ReadDir};
 using(var p=Process.Start(info)){
 var err=p.StandardError.ReadToEndAsync();
 if(!p.WaitForExit(30000)){p.Kill();throw new IOException("El lector no respondió.");}
 if(p.ExitCode!=0)throw new IOException(err.Result.Contains("Microsoft.NETCore.App")?"Se necesita .NET 10 Runtime x64.":err.Result.Trim());}
 return xml;}
 XElement InspectSave(byte[] source,string op,out byte[] edited){
 string dir=Path.Combine(root,"tmp-"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(dir);edited=null;
 try{
 string input=Path.Combine(dir,"main"),output=Path.Combine(dir,"nuevo"),xml=Path.Combine(dir,"datos.xml");
 File.WriteAllBytes(input,source);var doc=XElement.Load(Lector(op,input,xml,output));
 if(File.Exists(output))edited=File.ReadAllBytes(output);return doc;}
 finally{Directory.Delete(dir,true);}}
 static byte[] ReadLimited(string path){
 using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(f.Length<32768||f.Length>32*1024*1024)throw new IOException("Tamaño de guardado no compatible.");
 using(var br=new BinaryReader(f)){int n=(int)f.Length;var b=br.ReadBytes(n);if(b.Length!=n)throw new IOException("Guardado en curso.");return b;}}}
 static void ClosedFor(string name){
 foreach(var proc in Process.GetProcessesByName(name))using(proc)if(!proc.HasExited)throw new IOException("Cierra "+name+" antes de editar la partida.");}
 void CheckNewClosed(){
 if(console==0||console==1){CheckClosed();return;}if(console==NS){ClosedFor("Ryujinx");ClosedFor("Ryujinx.Ava");ClosedFor("Ryubing");}
 else{ClosedFor("mGBA");ClosedFor("mgba-sdl");}}
 static string Mirror(string path){
 var parent=Directory.GetParent(path);if(parent==null||parent.Name!="0"||parent.Parent==null)return null;
 var paired=Path.Combine(parent.Parent.FullName,"1",Path.GetFileName(path));
 return File.Exists(paired)&&File.Exists(Path.Combine(parent.Parent.FullName,"ExtraData0"))?paired:null;}
 string ApplyBag(string path,byte[] before,byte[] after){
 if(after==null||after.Length!=before.Length)throw new IOException("No se pudo verificar el resultado.");
 var files=new List<string>{path};
 var pair=console==NS?Mirror(path):null;if(pair!=null)files.Add(pair);
 string dir=CrearCopiaDir(path,"Partida");
 Directory.CreateDirectory(dir);
 File.WriteAllLines(Path.Combine(dir,"archivos.txt"),files);
 var temps=new List<string>();int done=0;
 try{
 for(int i=0;i<files.Count;i++){
 string f=files[i];if(!ReadLimited(f).SequenceEqual(before))throw new IOException("Los archivos de la partida difieren. Cierra el emulador y vuelve a guardar antes de editar.");
 string bak=Path.Combine(dir,i+"-"+Path.GetFileName(f)+".bak");
 File.WriteAllBytes(bak,before);
 string tmp=f+"."+Guid.NewGuid().ToString("N")+".tmp";temps.Add(tmp);
 File.WriteAllBytes(tmp,after);
 if(!File.ReadAllBytes(tmp).SequenceEqual(after)||!File.ReadAllBytes(bak).SequenceEqual(before))throw new IOException("No se pudo verificar la copia de seguridad.");}
 for(int i=0;i<files.Count;i++){
 CheckNewClosed();using(var f=new FileStream(files[i],FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
 using(var r=new BinaryReader(f)){
 if(f.Length!=before.Length||!r.ReadBytes(before.Length).SequenceEqual(before))throw new IOException("La partida ha cambiado. Actualiza la biblioteca.");
 File.Replace(temps[i],files[i],null);done++;}
 if(!ReadLimited(files[i]).SequenceEqual(after))throw new IOException("Error al verificar el archivo.");}
 return dir;
 }catch(Exception ex){
 for(int i=0;i<done;i++)try{if(ReadLimited(files[i]).SequenceEqual(after)){File.WriteAllBytes(temps[i],before);File.Replace(temps[i],files[i],null);}}catch{}
 throw new IOException(ex.Message+"\nCopias disponibles en "+dir);}
 finally{foreach(var tmp in temps)if(File.Exists(tmp))File.Delete(tmp);}}
 void AddNewCandy(Entry e){
 CheckNewClosed();byte[] before=ReadLimited(e.save),after;
 var doc=InspectSave(before,"edit",out after);
 if(((int)doc.Attribute("gen")<4)!=(console==GB))throw new IOException("La consola no coincide con la partida.");
 int n=(int)doc.Attribute("count"),limit=(int)doc.Attribute("limit");
 if(n>=limit){MessageBox.Show(this,"Ya tienes "+n+" Caramelos Raros.",Text);return;}
 if(MessageBox.Show(this,"¿Completar los Caramelos Raros de "+(string)doc.Attribute("ot")+" hasta "+limit+"?\n\n"+e.title+"     "+n+" → "+limit+"\n"+e.save+"\n\nSe guardará una copia de seguridad. Continúa desde el guardado del juego, sin cargar un estado rápido.",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 var dir=ApplyBag(e.save,before,after);swCache.Clear();RefreshLibrary(true);
 MessageBox.Show(this,"La mochila contiene "+limit+" Caramelos Raros.\n\nCopia de seguridad\n"+dir,Text);}
 string RyujinxPath(){
 string exe=File.Exists(EmuFile(NS))?File.ReadAllText(EmuFile(NS)).Trim():"";
 if(File.Exists(exe))return exe;
 string folder=Path.Combine(gamesRoot,"Ryujinx");
 return Directory.Exists(folder)?Directory.GetFiles(folder,"Ryujinx.exe",SearchOption.AllDirectories).FirstOrDefault()??"":"";}
 void ChooseRyujinx(){
 using(var d=new OpenFileDialog{Title="Selecciona Ryujinx",Filter="Ryujinx|Ryujinx.exe;Ryujinx.Ava.exe;Ryubing.exe"}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 try{Directory.CreateDirectory(LibraryDir);File.WriteAllText(EmuFile(NS),d.FileName);RefreshLibrary(true);}catch(Exception err){MessageBox.Show(err.Message);}}}
 Button swCura,swRep;
 string MarcaEspada(Entry e){return Path.Combine(LibraryDir,"repel-sw-"+FingerprintName(e.save)+".txt");}
 void CambiarEspada(string op){
  try{var e=Selected;if(e==null)return;
   bool activar=op=="toggle"&&!File.Exists(MarcaEspada(e));
   if(op=="toggle")op=activar?"swon":"swoff";
   EscribirEspada(e,op);
   if(op!="swheal"){Directory.CreateDirectory(LibraryDir);if(activar)File.WriteAllText(MarcaEspada(e),"1");else File.Delete(MarcaEspada(e));}
   if(op=="swheal")SonidoVial.Tocar();else if(activar)Aerosol();
   ShowSwitch(e);
   status.Text=op=="swheal"?"Equipo curado.":activar?"Repelente activo. Se recargará al abrir Ryujinx desde aquí.":"Repelente desactivado.";
  }catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
 }
 void EscribirEspada(Entry e,string op){
  CheckNewClosed();byte[] before=ReadLimited(e.save),after;
  InspectSave(before,op,out after);
  if(!before.SequenceEqual(after))ApplyBag(e.save,before,after);
  swCache.Clear();
 }
 void OpenRyujinx(){
 try{var exe=RyujinxPath();if(!File.Exists(exe)){ChooseRyujinx();exe=RyujinxPath();}
 if(File.Exists(exe)&&Selected!=null&&swRep!=null&&swRep.Visible&&File.Exists(MarcaEspada(Selected)))EscribirEspada(Selected,"swon");
 if(File.Exists(exe))Process.Start(new ProcessStartInfo(exe){WorkingDirectory=Path.GetDirectoryName(exe)});}
 catch(Exception err){MessageBox.Show(err.Message);}}
 static string SwTitle(string code){
 switch(code){case "SW":return "Espada";case "SH":return "Escudo";case "GP":return "Let's Go Pikachu";case "GE":return "Let's Go Eevee";case "BD":return "Diamante Brillante";case "SP":return "Perla Reluciente";case "PLA":return "Leyendas Arceus";case "SL":return "Escarlata";case "VL":return "Púrpura";default:return code;}}
 readonly Dictionary<string,Tuple<DateTime,XElement>> swCache=new Dictionary<string,Tuple<DateTime,XElement>>(StringComparer.OrdinalIgnoreCase);
 XElement LoadSwitch(string path){
 var time=File.GetLastWriteTimeUtc(path);Tuple<DateTime,XElement> cache;
 if(swCache.TryGetValue(path,out cache)&&cache.Item1==time)return cache.Item2;
 byte[] ignore;var doc=InspectSave(ReadLimited(path),"show",out ignore);
 swCache[path]=Tuple.Create(time,doc);return doc;}
 static string Primary(string f){
 var d=Directory.GetParent(f);
 if(d!=null&&d.Name=="1"&&d.Parent!=null){
 var path=Path.Combine(d.Parent.FullName,"0",Path.GetFileName(f));if(File.Exists(path)&&Mirror(path)!=null)return path;}
 return f;}
 void PickSwitch(){
 using(var d=new OpenFileDialog{Title="Selecciona el guardado de Pokémon",Filter="Partida de Switch|main;SaveData.bin;*.sav|Todos los archivos|*.*"}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 try{string path=Primary(d.FileName);LoadSwitch(path);Register(NS,path);var hidden=HiddenIds();if(hidden.Remove("save="+path))SaveMarks(HiddenFile,hidden);ForgetRemoved("save="+path);viewingHidden=false;RefreshLibrary(true);
 foreach(Entry row in library.Items)if(row.save==path){library.SelectedItem=row;break;}}
 catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}}}
 string swIssue;
 List<Entry> ScanSwitch(){
 var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(File.Exists(RomList(NS)))foreach(var p in File.ReadAllLines(RomList(NS)))if(File.Exists(p))paths.Add(Primary(p));
 var bases=new List<string>{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Ryujinx")};
 string exe=RyujinxPath();if(File.Exists(exe))bases.Add(Path.Combine(Path.GetDirectoryName(exe),"portable"));
 foreach(var b in bases){
 string dir=Path.Combine(b,@"bis\user\save");if(!Directory.Exists(dir))continue;
 foreach(var sub in Directory.GetDirectories(dir))foreach(var name in new[]{"main","SaveData.bin"}){
 var f=Path.Combine(sub,"0",name);if(File.Exists(f))paths.Add(f);}}
 var rows=new List<Entry>();
 string issue=null;
 foreach(var f in paths)try{
 long tick=File.GetLastWriteTimeUtc(f).Ticks,invalid;
 if(unreadable.TryGetValue(f,out invalid)&&invalid==tick)continue;
 var doc=LoadSwitch(f);rows.Add(new Entry{save=f,time=File.GetLastWriteTime(f),title=SwTitle((string)doc.Attribute("game"))+" · "+(string)doc.Attribute("ot")});}
 catch(Exception ex){issue=ex.Message;unreadable[f]=File.GetLastWriteTimeUtc(f).Ticks;}
 swIssue=issue;
 return rows.OrderByDescending(r=>r.time).ToList();}
 // Read-only view models. PK7 holds only shared display fields and is never exported.
 static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PKM,XElement> swFields=new System.Runtime.CompilerServices.ConditionalWeakTable<PKM,XElement>();
 static XElement Meta(PKM p){XElement m;return swFields.TryGetValue(p,out m)?m:null;}
 static bool Sparkle(PKM p){var m=Meta(p);return m==null?p.IsShiny:(bool)m.Attribute("shiny");}
 static int LevelOf(PKM p){var m=Meta(p);return m==null?p.CurrentLevel:(int)m.Attribute("level");}
 static PKM ViewMon(XElement m){
 var p=new PKHeX.Core.PK7{Species=(int)m.Attribute("id"),AltForm=(int)m.Attribute("form"),IsEgg=(bool)m.Attribute("egg"),Stat_HPCurrent=(int)m.Attribute("hp"),Stat_HPMax=(int)m.Attribute("max")};
 swFields.Add(p,m);return p;}
 static int[] Points(XElement m,string key){return ((string)m.Attribute(key)).Split(',').Select(int.Parse).ToArray();}
 static string[] SwValues(XElement m){
 return new[]{"place","met","nickname","ability","nature","item","moves"}.Select(k=>k=="met"&&(int)m.Attribute(k)==0?"Sin registrar":(string)m.Attribute(k)).ToArray();}
 List<string> SwitchPlaces(Entry e,Dictionary<string,string> methods=null){
 var result=new List<string>();
 foreach(var zone in LoadSwitch(e.save).Elements("zone")){
 string key=RouteKey((string)zone.Attribute("name"));if(!result.Contains(key))result.Add(key);if(methods!=null)methods[key]=(string)zone.Attribute("codes");}
 return result;}
 void ShowSwitch(Entry e){stepSwitch.Visible=false;swCura.Visible=swRep.Visible=false;
 linkRom.Visible=false;newGame.Left=(int)(383*sx);playNow.Left=(int)(573*sx);playNow.Width=(int)(452*sx);
 playNow.Enabled=true;playNow.Text="Abrir Ryujinx   →";candy.Enabled=false;
 summary.Text="Añade un archivo main o SaveData.bin.";where.Text="";status.Text=swIssue??"Se detectan automáticamente los guardados de Ryujinx.";
 if(e==null)return;
 try{
 var doc=LoadSwitch(e.save);var team=doc.Elements("m").Where(m=>(int)m.Attribute("slot")<0).Select(ViewMon).ToList();
 var pc=doc.Elements("m").Where(m=>(int)m.Attribute("slot")>=0).ToDictionary(m=>(int)m.Attribute("slot"),ViewMon);
 swCura.Visible=swRep.Visible=!locations&&!viewingHidden&&(string)doc.Attribute("game")=="SW";
 if(swRep.Visible)swRep.Text=File.Exists(MarcaEspada(e))?"Desactivar repelente":"Activar repelente";
 stepSwitch.Visible=!locations&&!viewingHidden&&new[]{"BD","SP","SL","VL"}.Contains((string)doc.Attribute("game"));eggsButton.Enabled=!viewingHidden&&!new[]{"GP","GE","PLA"}.Contains((string)doc.Attribute("game"));candy.Enabled=!viewingHidden;
 where.Text=e.save;help.SetToolTip(where,e.save);gameTitle.Text="Pokémon "+SwTitle((string)doc.Attribute("game"));
 summary.Text="Entrenador  "+(string)doc.Attribute("ot")+"    /    "+(string)doc.Attribute("h")+" h "+((int)doc.Attribute("min")).ToString("D2")+" min    /    Equipo  "+team.Count+" de 6";
 status.Text="Último guardado   ·   "+e.time.ToString("dd/MM/yyyy   HH:mm")+"     ·     Pulsa un Pokémon para ver su ficha.";
 if(locations){RenderRoutes(team,team.Concat(pc.Values).ToList(),e,"Switch");status.Text="Las capturas se leen del equipo y las cajas. «Sin registrar» indica que el juego no guardó el lugar.";return;}
 if(!boxes){RenderTeam(team);return;}
 int count=(int)doc.Attribute("boxes");if(count<1){status.Text="Esta partida no tiene cajas.";return;}
 if(boxIndex<0||boxIndex>=count)boxIndex=Math.Max(0,Math.Min(count-1,(int)doc.Attribute("current")));
 changingBox=true;try{boxList.Items.Clear();for(int i=1;i<=count;i++)boxList.Items.Add("Caja "+i);boxList.SelectedIndex=boxIndex;}finally{changingBox=false;}
 boxList.Visible=prevBox.Visible=nextBox.Visible=true;
 int w=details.Width/6,h=details.Height/5,n=0;
 for(int k=0;k<30;k++){PKM p;pc.TryGetValue(30*boxIndex+k,out p);
 var tile=Tile(details,p,"Caja "+(boxIndex+1),p==null?"Vacío":Place(p),true,new Rectangle(k%6*w,k/6*h,w-2,h-2),k+k/6);
 if(p==null)tile.Enabled=false;else n++;}
 status.Text="Caja "+(boxIndex+1)+" de "+count+"     ·     "+n+" / 30";}
 catch(Exception ex){status.Text=ex.Message;}}
}

