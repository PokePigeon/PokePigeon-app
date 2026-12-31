using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class ConsolaTarjeta:Panel {
 internal int Tipo; internal bool Doble; internal bool Inicio;
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias; if(Inicio){DibujarInicio(g);return;} if(Doble){var s=g.Save();g.TranslateTransform(125,40);g.ScaleTransform(.65f,.65f);Pintar(g,0);g.TranslateTransform(190,0);Pintar(g,1);g.Restore(s);return;} Pintar(g,Tipo); } void Pintar(Graphics g,int tipo){
  var estado=g.Save();g.TranslateTransform(Width*.72f,Height*.72f);g.RotateTransform(-17);
  float k=(tipo==2?1.23f:1.1f)*Math.Min(Width/320f,Height/244f);g.ScaleTransform(k,k);
  using(var pen=new Pen(Color.FromArgb(65,150,184,220),3)){
   if(tipo==0){
    Marco(g,pen,-68,-94,136,188,12);
    Marco(g,pen,-55,-80,110,81,5);
    g.DrawRectangle(pen,-44,-68,88,57);
    using(var fino=new Pen(pen.Color,2)){
     g.DrawEllipse(fino,-48,-38,5,5);
     Marco(g,fino,-57,70,20,7,3);Marco(g,fino,-27,70,20,7,3);
     for(int j=0;j<5;j++)g.DrawLine(fino,31+j*6,63,45+j*6,49);
     g.DrawLine(fino,-42,-90,-15,-90);g.DrawLine(fino,-10,-90,26,-90);
    }
    g.DrawLine(pen,-40,32,-40,62);g.DrawLine(pen,-55,47,-25,47);g.DrawEllipse(pen,20,36,13,13);g.DrawEllipse(pen,42,26,13,13);
    g.DrawLine(pen,17,76,45,68);
   }else if(tipo==1){
    Marco(g,pen,-82,-100,164,92,9);
    g.DrawRectangle(pen,-59,-82,118,57);
    Marco(g,pen,-82,5,164,96,10);
    g.DrawRectangle(pen,-46,17,92,55);
    using(var fino=new Pen(pen.Color,2)){
     g.DrawEllipse(fino,-3,-94,6,6);
     foreach(int lado in new[]{-1,1}){
      for(int y=-63;y<=-45;y+=6)g.DrawLine(fino,lado*67,y,lado*74,y);
      Marco(g,fino,lado<0?-78:46,-7,32,11,4);
     }
     g.DrawLine(fino,-46,-2,46,-2);
     g.DrawEllipse(fino,-75,18,21,21);g.DrawEllipse(fino,-71,22,13,13);
     g.DrawLine(pen,-64,51,-64,71);g.DrawLine(pen,-74,61,-54,61);
     Botones(g,fino,64,35);
     Marco(g,fino,-10,79,20,7,3);
    }
   }else{
    Marco(g,pen,-108,-56,216,112,21);
    g.DrawRectangle(pen,-66,-47,132,94);
    using(var fino=new Pen(pen.Color,2)){
     foreach(int x in new[]{-74,74})g.DrawLine(fino,x,-56,x,56);
     g.DrawLine(pen,-90,-44,-81,-44);
     g.DrawLine(pen,81,-44,90,-44);g.DrawLine(pen,86,-49,86,-39);
     g.DrawEllipse(fino,-102,-34,22,22);g.DrawEllipse(fino,-98,-30,14,14);
     Botones(g,fino,-91,10);Botones(g,fino,91,-22);
     g.DrawRectangle(fino,-89,31,8,8);
     g.DrawEllipse(fino,80,0,22,22);g.DrawEllipse(fino,84,4,14,14);
     g.DrawEllipse(fino,80,30,10,10);
    }
   }
  }
  g.Restore(estado);
 }
 static void Botones(Graphics g,Pen p,int x,int y){
  foreach(int d in new[]{-10,10}){g.DrawEllipse(p,x+d-3,y-3,6,6);g.DrawEllipse(p,x-3,y+d-3,6,6);}
 }
 void DibujarInicio(Graphics g){
  var st=g.Save();g.TranslateTransform(Width*.74f,Height*.72f);g.RotateTransform(-17);float k=Math.Min(Width/320f,Height/244f);g.ScaleTransform(k,k);
  using(var p=new Pen(Color.FromArgb(65,150,184,220),3)){p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
   if(Tipo==0){
    using(var cuerpo=new GraphicsPath()){
     cuerpo.AddBezier(-78,-45,-72,-66,-58,-70,-35,-70);
     cuerpo.AddLine(-35,-70,35,-70);
     cuerpo.AddBezier(35,-70,58,-70,72,-66,78,-45);
     cuerpo.AddBezier(78,-45,85,-24,96,11,94,29);
     cuerpo.AddBezier(94,29,92,55,76,62,63,51);
     cuerpo.AddBezier(63,51,53,43,47,24,39,14);
     cuerpo.AddBezier(39,14,35,9,31,8,24,8);
     cuerpo.AddLine(24,8,-24,8);
     cuerpo.AddBezier(-24,8,-31,8,-35,9,-39,14);
     cuerpo.AddBezier(-39,14,-47,24,-53,43,-63,51);
     cuerpo.AddBezier(-63,51,-76,62,-92,55,-94,29);
     cuerpo.AddBezier(-94,29,-96,11,-85,-24,-78,-45);
     cuerpo.CloseFigure();g.DrawPath(p,cuerpo);
    }
    using(var f=new Pen(p.Color,2)){
     g.DrawBezier(f,-76,-48,-83,-60,-66,-77,-40,-77);g.DrawLine(f,-40,-77,-28,-70);
     g.DrawBezier(f,76,-48,83,-60,66,-77,40,-77);g.DrawLine(f,40,-77,28,-70);
     g.DrawBezier(f,-78,-35,-68,-18,-56,-3,-39,14);g.DrawBezier(f,78,-35,68,-18,56,-3,39,14);
     g.DrawEllipse(p,-68,-54,34,34);g.DrawEllipse(f,-64,-50,26,26);g.DrawEllipse(f,-60,-46,18,18);
     g.DrawEllipse(p,8,-25,34,34);g.DrawEllipse(f,12,-21,26,26);g.DrawEllipse(f,16,-17,18,18);
     foreach(var q in new[]{new Point(51,-57),new Point(64,-44),new Point(51,-31),new Point(38,-44)})g.DrawEllipse(p,q.X-5,q.Y-5,10,10);
     using(var path=new GraphicsPath()){path.AddPolygon(new[]{new Point(-39,-17),new Point(-31,-17),new Point(-31,-9),new Point(-23,-9),new Point(-23,-1),new Point(-31,-1),new Point(-31,7),new Point(-39,7),new Point(-39,-1),new Point(-47,-1),new Point(-47,-9),new Point(-39,-9)});g.DrawPath(p,path);}
     g.DrawEllipse(f,-25,-62,9,9);g.DrawLine(f,-23,-58,-18,-58);
     g.DrawEllipse(f,20,-62,9,9);g.DrawLine(f,22,-58,27,-58);g.DrawLine(f,24,-60,24,-55);
     Marco(g,f,-18,-49,7,7,2);g.DrawEllipse(f,10,-49,7,7);
     g.DrawLine(f,-3,-68,-3,-53);g.DrawLine(f,3,-68,3,-53);
     g.DrawEllipse(f,-9,-66,4,4);g.DrawEllipse(f,5,-58,4,4);
     g.DrawBezier(f,-88,16,-86,34,-80,44,-72,47);g.DrawBezier(f,88,16,86,34,80,44,72,47);
    }
   }else if(Tipo==1){
    g.DrawEllipse(p,-63,-65,126,126);g.DrawLine(p,-63,-2,63,-2);g.DrawEllipse(p,-12,-14,24,24);g.DrawEllipse(p,-6,-8,12,12);
    g.DrawLine(p,-70,67,48,67);g.DrawLine(p,48,67,34,55);g.DrawLine(p,48,67,34,79);g.DrawLine(p,65,41,-45,41);g.DrawLine(p,-45,41,-31,29);g.DrawLine(p,-45,41,-31,53);
   }else{
    Marco(g,p,-65,-70,88,113,6);g.DrawLine(p,-49,-48,5,-48);g.DrawLine(p,-49,-34,5,-34);g.DrawLine(p,-49,-20,-14,-20);g.DrawLine(p,-49,-6,-25,-6);
    Marco(g,p,-6,-30,73,93,6);g.DrawLine(p,8,-8,51,-8);g.DrawLine(p,8,6,51,6);g.DrawLine(p,8,20,37,20);
    g.DrawLine(p,-47,59,-12,59);g.DrawLine(p,-12,59,-21,50);g.DrawLine(p,-12,59,-21,68);g.DrawLine(p,40,-50,5,-50);g.DrawLine(p,5,-50,14,-59);g.DrawLine(p,5,-50,14,-41);
   }
  }g.Restore(st);
 }
 static void Marco(Graphics g,Pen p,int x,int y,int w,int h,int r){
  using(var path=new GraphicsPath()){
   int d=r*2;
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
   path.CloseFigure();g.DrawPath(p,path);
  }
 }
}

