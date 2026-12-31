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
partial class Hub {
 const int GB=3;
 string MgDir {get{return Path.Combine(root,"Emuladores","mGBA-0.11.0");}}
 string MgExe {get{return Path.Combine(MgDir,"mGBA.exe");}}
 void EnsureMg(){
 if(File.Exists(MgExe))return;
 Directory.CreateDirectory(Path.GetDirectoryName(MgDir));
 string tmp=MgDir+"-"+Guid.NewGuid().ToString("N");
 try{
 using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("mgba.zip"))
 using(var zip=new ZipArchive(input))zip.ExtractToDirectory(tmp);
 if(!File.Exists(Path.Combine(tmp,"mGBA.exe")))throw new IOException("Falta mGBA.exe");
 File.WriteAllText(Path.Combine(tmp,"FUENTES.txt"),"mGBA 0.11.0 · MPL 2.0 · https://github.com/mgba-emu/mgba/tree/0.11.0");
 PresetMg(tmp); Directory.Move(tmp,MgDir);
 }finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
 }
 void PlayGroup(int i){
 if(i==0){Library(GB);return;}
 if(i==1){Library(-1);return;}
 Library(NS);}
 static bool GbFile(string path){return new[]{".gb",".gbc",".gba",".sgb"}.Contains(Path.GetExtension(path).ToLowerInvariant());}
 static string GbCode(string path){
 try{using(var f=File.OpenRead(path)){
 byte[] data=new byte[16];bool gba=Path.GetExtension(path).ToLowerInvariant()==".gba";
 f.Position=gba?0xac:0x134;f.Read(data,0,data.Length);string name=Encoding.ASCII.GetString(data).ToUpperInvariant();
 if(gba)switch(name.Substring(0,3)){case "BPR":return "FR";case "BPG":return "LG";case "BPE":return "E";case "AXV":return "R";case "AXP":return "S";}
 foreach(var pair in new[]{"CRYSTAL:C","ORO:GD","PLATA:SV","CRISTAL:C","ROJO:RD","AZUL:BU","AMARILLO:YW","POKEMON_GLD:GD","POKEMON_SLV:SV","GOLD:GD","SILVER:SV","YELLOW:YW","PIKACHU:YW","RED:RD","GREEN:GN","BLUE:BU"})if(name.Contains(pair.Split(':')[0]))return pair.Split(':')[1];}}
 catch(IOException){}return "";}
 static string GbName(string id){
 switch(id){case "FR":return "Rojo Fuego";case "LG":return "Verde Hoja";case "R":return "Rubí";case "S":return "Zafiro";case "E":return "Esmeralda";case "RD":return "Rojo";case "BU":return "Azul";case "GN":return "Verde";case "YW":return "Amarillo";case "GD":return "Oro";case "SV":return "Plata";case "C":return "Cristal";default:return id;}}
 List<Entry> GbScan(IEnumerable<string> paths){
 var games=new HashSet<string>(paths,StringComparer.OrdinalIgnoreCase);
 string baseDir=Path.Combine(gamesRoot,@"Juegos\Juego base");
 if(!testing&&Directory.Exists(baseDir))foreach(string folder in new[]{baseDir}.Concat(Directory.GetDirectories(baseDir)))foreach(string f in FilesAt(folder,"*"))if(GbFile(f))games.Add(f);
 return games.Select(rom=>{
 string sav=Path.ChangeExtension(rom,".sav");
 if(!File.Exists(sav))sav="";
 return new Entry{rom=rom,key=Path.GetFileNameWithoutExtension(rom),title=Path.GetFileNameWithoutExtension(rom),save=sav,time=sav==""?DateTime.MinValue:File.GetLastWriteTime(sav)};
 }).OrderByDescending(e=>e.time).ThenBy(e=>e.title).ToList();}
 string gbEdition;
 static string GbId(PKM m){return String.Join("-",m.TID,m.OT_Name,m.IV_ATK,m.IV_DEF,m.IV_SPE,m.IV_SPA);}
 string GbNote(PKM m){return NoteFile(Selected)+"."+FingerprintName(GbId(m))+".lugar";}
 bool MissingPlace(PKM m){return m.Format==1||(m.Format==2&&m.Met_Location==0);}
 void AssignPlace(Form card,PKM m){
 var list=Places(gbEdition);
 string extra=NoteFile(Selected)+".zonas";
 if(File.Exists(extra))list.AddRange(File.ReadAllLines(extra));
 list.Insert(0,"Sin asignar");
 using(var f=new Form{Text="Lugar de captura",ClientSize=new Size(405,125),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=C("#101521")}){
 var box=new ComboBox{Bounds=new Rectangle(16,16,372,32),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",12),MaxDropDownItems=14};
 box.Items.AddRange(list.ToArray());box.SelectedIndex=Math.Max(0,list.IndexOf(Place(m)));f.Controls.Add(box);
 var ok=new Button{Text="Guardar ruta",Bounds=new Rectangle(220,65,168,40),BackColor=C("#61E5C2"),DialogResult=DialogResult.OK};f.Controls.Add(ok);f.AcceptButton=ok;
 if(f.ShowDialog(card)!=DialogResult.OK)return;
 var file=GbNote(m);if(box.SelectedIndex==0)File.Delete(file);else SaveMarks(file,new[]{box.Text});
 card.Close();ShowData();}}
 static List<string> GbPlaces(string edition,Dictionary<string,string> methods){
 string kanto="88esf 101g 89sf 122gsf 102gx 126g 103g 104gsf 99e 127w 91sfx 124gsf 125gsf 105g 106gsf 93sfx 111gsfx 131w 109g 110gsf 138w 108g 107g 94sfe 140we 116ge 117g 118gx 95sf 136gsfr 112gsfe 113g 114g 115g 98ex 134e 119sf 120sf 139wsfe 96sfex 135w 121gsf 142we 123gsfr 132w 141wsfe";
 string islands="143sf 150gsfr 175wre 151gsf 152gsf 153gsf 176gsfe 154sf 185w 146sfe 177wsf 147sf 161gsf 162gsf 159sf 160sf 181w 149sf 164gsf 165sf 182g 183w 148sf 167sf 168gsf 169gsf 166sf 188w 189w 190w 191w 192w 193w 194w 174e 187e";
 string johto="1sfe 2gt 45gt 3sf 4gsft 5gsft 44wr 6sfxe 7w 20gte 9wsf 8gsft 10wsfe 11gt 12t 13wsf 14gsft 15gsfte 16sfxe 18gsft 19ge 21gt 22sfe 24wre 25gt 26gt 27sfxe 30sfr 32sf 33sfre 31wsfe 34gsft 35wsfe 37gsft 38sfe 39gsft 40w 41sfx 42sfe 43gsf 23we 92gsf 93wsf 91gsf 88w 61sf 60gsf 58g 63g 71sfe 78g 79g 80g 81sf 77g 76gx 75g 74gsf 73g 64g 67sf 66w 65g 55sf 56gsf 57gsf 62w 50g 53w 52g 54g 49sf 48g 47sf 86gsf 85sf 83sf 82sf 87gsf 94gsf 46wsfe";
 string hoenn="16ge 18gsf 17gsf 7sf 19gsf 59g 10x 31g 60w 30gsf 2sfx 21sf 55wr 22sf 23sf 61wsf 24sf 8sf 25gsf 32gsf 5sf 26gsfr 27g 74w 28g 29gsfr 63wsf 76g 3e 82e 62w 33gsf 34gsfe 35gsfe 36gsf 57gsfr 37sf 65gw 38gsf 12sf 39sf 50d 13sfe 40sf 67wsf 41sf 51d 14sf 72w 42sf 43sf 68wsf 44sf 45sf 46sf 85we 6sf 47sf 48sf 49sf 20sf 81e 83e 15sf 70wsfr 73e";
 string raw;int gen=3;
 switch(edition){
 case "RD":case "BU":case "GN":case "YW":case "RB":case "RBY":
 raw=kanto.Replace("136gsfr","136gsf").Replace("123gsfr","123gsf").Replace("104gsf","104gsfe").Replace(" 99e","").Replace(" 134e","");break;
 case "FR":case "LG":case "FRLG":raw=kanto.Replace(" 142we"," "+islands.Substring(0,islands.IndexOf("146sf"))+"142we")+" "+islands.Substring(islands.IndexOf("146sf"));break;
 case "GD":case "SV":case "C":case "GS":case "GSC":gen=2;raw=johto;break;
 case "R":case "S":case "RS":case "RSE":raw=hoenn;break;
 case "E":raw=hoenn.Replace("82e","199w 82e")+" 58sfe 202w 203we 205we 210w 200e 201e 211e";break;
 default:return null;}
 var result=new List<string>();
 foreach(var token in raw.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
 int length=token.TakeWhile(char.IsDigit).Count(),id=int.Parse(token.Substring(0,length));
 string place=PlaceFor(GameInfo.GetLocationName(false,id,gen,gen),edition);
 if(result.Contains(place))continue;
 result.Add(place);if(methods!=null)methods[place]=token.Substring(length);}
 return result;}
}


