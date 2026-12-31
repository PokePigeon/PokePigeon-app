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
 Button eggsButton;
 void CheckEggClosed(){CheckClosed();CheckNewClosed();}
 void AddEggs(){
 var e=Selected;if(e==null||viewingHidden||e.save=="")return;
 watch.Stop();
 try{
 CheckEggClosed();
 var path=e.save;
 var before=ReadLimited(path);byte[] after;
 var preview=InspectSave(before,"eggs",out after);
 int gen=(int)preview.Attribute("gen");
 if((gen<=3?GB:gen<=5?0:gen==6||gen==7?1:NS)!=console)throw new IOException("La consola no coincide con la partida.");
 string target=(string)preview.Attribute("target");
 using(var f=new Form{Text="PokéRando  /  Huevos sorpresa",ClientSize=new Size(560,535),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=C("#101521"),ShowInTaskbar=false}){
 Write(f,"30 huevos sorpresa",22,18,19,"#FFFFFF",true);
 Write(f,((int)preview.Attribute("capacity")<30?"Cajas ":"Caja ")+target+"   ·   "+(string)preview.Attribute("ot")+"   ·   "+(string)preview.Attribute("game"),24,65,11,"#61E5C2",true);
 Write(f,"Pásalos al equipo y camina para que eclosionen.",24,100,11,"#CAD5E6",false);
 string[] labels={"Excluir legendarios y singulares","Evitar especies repetidas","Solo primeras fases evolutivas","Permitir variocolor por azar","Habilidades aleatorias","IV perfectos","Asegurar un Pokémon shiny (variocolor)"};
 string[] tips={"Excluye también los legendarios menores.","Cada una de las 30 especies será diferente.","Incluye Pokémon sin evoluciones y la primera fase de cada línea.","Permite que el azar produzca un variocolor. No lo garantiza.","Sortea una de las habilidades de cada especie. Desactivado usa la primera.","Maximiza los seis valores individuales.","Garantiza un huevo variocolor en una posición secreta. Si permites otros por azar, pueden salir más."};
 var options=new CheckBox[7];using(var hints=new ToolTip{AutoPopDelay=10000}){
 for(int i=0;i<7;i++){
 var box=options[i]=new CheckBox{Bounds=new Rectangle(26,132+i*35,505,31),Font=new Font("Segoe UI",11),ForeColor=Color.White,Text=labels[i],Checked=i<3,Cursor=Cursors.Hand};
 if(gen==2&&i==4){box.Enabled=false;box.Text+="   ·   No disponible en esta edición";}
 if(gen==2&&i==5)box.Text="DV perfectos";
 f.Controls.Add(box);hints.SetToolTip(box,tips[i]);}
 if(gen==2)options[5].CheckedChanged+=delegate{options[6].Enabled=options[3].Enabled=!options[5].Checked;if(options[5].Checked)options[6].Checked=options[3].Checked=false;};
 var note=new Label{Bounds=new Rectangle(23,389,516,70),Font=new Font("Segoe UI",10),ForeColor=C("#FFCA74"),Text="Se guardará una copia de seguridad. Las especies evolucionadas o legendarias pueden dar huevos que no existen en la cría normal."};
 if(gen!=2)options[6].CheckedChanged+=delegate{note.Text=options[6].Checked?"Un huevo al azar será variocolor. Activa también «Permitir variocolor por azar» si quieres que puedan salir más.": "Se guardará una copia de seguridad. Las especies evolucionadas o legendarias pueden dar huevos que no existen en la cría normal.";};
 if(gen==2)note.Text="Se guardará una copia de seguridad. En esta generación, los DV perfectos impiden que un Pokémon sea variocolor.";
 f.Controls.Add(note);
 var cancel=new Button{Bounds=new Rectangle(24,466,171,45),Text="Cancelar",FlatStyle=FlatStyle.Flat,ForeColor=Color.White,DialogResult=DialogResult.Cancel};
 var ok=new Button{Bounds=new Rectangle(213,466,320,45),Text="Añadir 30 huevos",Font=new Font("Segoe UI",11,FontStyle.Bold),BackColor=C("#61E5C2"),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};
 f.Controls.Add(cancel);f.Controls.Add(ok);f.CancelButton=cancel;
 if(f.ShowDialog(this)!=DialogResult.OK)return;
 int flags=0;for(int i=0;i<7;i++)if(options[i].Checked)flags|=1<<i;
 CheckEggClosed();UseWaitCursor=true;
 var doc=InspectSave(before,"eggs"+flags,out after);
 if(after==null||(string)doc.Attribute("target")!=target)throw new IOException("No se pudo verificar el destino.");
 CheckEggClosed();var backup=ApplyBag(path,before,after);
 UseWaitCursor=false;swCache.Clear();boxes=true;locations=false;boxIndex=int.Parse(target.Split(' ')[0])-1;
 RefreshLibrary(true);
 MessageBox.Show(this,"Se añadieron 30 huevos sorpresa. Abre la partida desde el guardado del juego, sin cargar un estado rápido.\n\nCopia de seguridad\n"+backup,Text);}}}
 catch(Exception err){MessageBox.Show(this,err.Message,Text);}
 finally{UseWaitCursor=false;watch.Start();}}
}
