using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
internal sealed class PalomasBorde:Control {
 internal bool Sentada;
 internal bool Secreto;
 int clicks, vuelo;
 float origenX, origenY, escala, px, py;
 protected override void OnMouseUp(MouseEventArgs e){
  base.OnMouseUp(e);
  if(!Sentada || !Secreto || vuelo!=0 || e.Button!=MouseButtons.Left || !ClientRectangle.Contains(e.Location))return;
  if(++clicks!=13)return;
  escala=Math.Min(Width/90f,Height/72f);
  origenX=Left+Width*.55f; origenY=Bottom-2*escala;
  BringToFront();reloj.Interval=25;Despegar();
 }
 void Despegar(){
  if(Parent==null)return;
  if(++vuelo>=116){reloj.Stop();Visible=false;return;}
  float t=Math.Max(0,(vuelo-42)/73f);
  float avance=t*(.48f+.52f*t);
  float x=origenX+(Parent.ClientSize.Width+90*escala-origenX)*avance;
  float y=origenY-(origenY+60*escala)*(.86f*avance+.14f*t);
  int lado=(int)Math.Ceiling(136*escala);
  int izq=Math.Max(0,Math.Min(Parent.ClientSize.Width-lado,(int)x-lado/2));
  int arriba=Math.Max(0,Math.Min(Parent.ClientSize.Height-lado,(int)y-(int)(100*escala)));
  px=x-izq;py=y-arriba;
  SetBounds(izq,arriba,lado,lado);
 }
 protected override void WndProc(ref Message m){
  if(vuelo>0 && m.Msg==0x84){m.Result=new IntPtr(-1);return;}
  base.WndProc(ref m);
 }
 protected override void OnPaintBackground(PaintEventArgs e){
  base.OnPaintBackground(e);
  if(vuelo==0 || Parent==null)return;
  // WinForms solo pinta el fondo del padre en controles transparentes.
  for(int i=Parent.Controls.Count-1;i>=0;i--){
   Control c=Parent.Controls[i];
   if(c==this || !c.Visible || !Bounds.IntersectsWith(c.Bounds))continue;
   using(var fondo=new Bitmap(c.Width,c.Height)){
    c.DrawToBitmap(fondo,c.ClientRectangle);
    e.Graphics.DrawImageUnscaled(fondo,c.Left-Left,c.Top-Top);
   }
  }
 }
 static void Cera(Graphics g,float x,float y,bool frente){
  using(var rosa=new SolidBrush(Color.FromArgb(245,238,151,177))){
   g.FillEllipse(rosa,x-2.9f,y-1.7f,4,3.4f);
   g.FillEllipse(rosa,x-.7f,y-1.7f,frente?3.4f:2.6f,3.2f);
   g.FillEllipse(Brushes.MistyRose,x-2.1f,y-1.2f,1.6f,1);
  }
 }
 static void Ala(Graphics g,Pen p,float angulo,float amplitud){
  var t=g.Save();g.RotateTransform(angulo);g.ScaleTransform(amplitud,1);
  using(var ala=new GraphicsPath())
  using(var fino=new Pen(Color.FromArgb(189,149,186,225),1.2f))
  using(var relleno=new SolidBrush(Color.FromArgb(230,37,48,72))){
   ala.AddBezier(0,-3,11,-14,19,-7,37,-17);
   ala.AddBezier(37,-17,37,-13,34,-8,29,-5);
   ala.AddBezier(29,-5,37,-9,32,-1,25,1);
   ala.AddBezier(25,1,31,0,26,6,20,6);
   ala.AddBezier(20,6,15,12,5,12,0,8);
   g.FillPath(relleno,ala);g.DrawPath(p,ala);
   g.DrawBezier(fino,7,-4,12,-2,13,1,18,-2);
   g.DrawBezier(fino,18,-2,21,0,24,-4,29,-5);
   g.DrawLine(fino,17,3,25,1);g.DrawLine(fino,21,-4,32,-11);
   g.DrawBezier(p,10,-8,8,-2,12,5,15,8);
   g.DrawBezier(p,15,-9,13,-4,16,3,20,6);
  }
  g.Restore(t);
 }
 readonly Timer reloj=new Timer{Interval=45};
 internal int cuadro, pausa;
 readonly Random azar=new Random();
 int espera, pico;
 internal PalomasBorde(){
  DoubleBuffered=true;
  SetStyle(ControlStyles.SupportsTransparentBackColor,true);
  BackColor=Color.Transparent;
  reloj.Tick+=delegate{Paso();Invalidate();};
 }
 internal void Paso(){
  if(Width<=0 || Height<=0)return;
  if(vuelo>0){Despegar();return;} if(Sentada){cuadro=(cuadro+1)%360;return;}
  if(pico>0)pico--;
  else if(--espera<=0){pico=9;espera=azar.Next(25,92);}
  float k=Math.Min(Width/1060f,Height/80f);
  if((cuadro-pausa)*2.6f>=Width/(2*k)+265 && pausa<48) pausa++;
  cuadro++;
  if((cuadro-pausa)*2.6f>Width/k+320){cuadro=pausa=0;}
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);reloj.Start();}
 protected override void OnHandleDestroyed(EventArgs e){reloj.Stop();base.OnHandleDestroyed(e);}
 protected override void Dispose(bool disposing){if(disposing)reloj.Dispose();base.Dispose(disposing);}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new Pen(Color.FromArgb(110,150,184,220),2.1f)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
   if(vuelo>0){
    p.Color=Color.FromArgb(215,160,197,238);
    Dibujar(g,p,px,py,escala,4,0,vuelo>12 && vuelo<=42);return;
   }
   if(Sentada){float s=Math.Min(Width/90f,Height/72f);Dibujar(g,p,Width*.55f,Height-2*s,s,3,0,false);return;}
   float k=Math.Min(Width/1060f,Height/80f);float x=Width+(45-cuadro*2.6f)*k;float y=Height-2*k;
   Dibujar(g,p,x,y,k,0,cuadro,false);Dibujar(g,p,x+110*k,y,k,1,cuadro+5,false);Dibujar(g,p,x+(220+pausa*2.6f)*k,y,k,2,cuadro-pausa+9,pausa>0&&pausa<48);
  }
 }
 void Dibujar(Graphics g,Pen p,float x,float y,float s,int tipo,int frame,bool abre){
  var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(s,s);
  if(tipo==3){g.ScaleTransform(-1,1);g.TranslateTransform(0,6);}
  bool quieta=tipo==3;
  float fase=(frame%8)/8f;
  // La cabeza permanece fija respecto al suelo y avanza al cambiar el apoyo.
  float h=quieta?0:(fase<.625f?fase*20.8f:(1-fase)*13/.375f)-6.5f;
  float levantada=tipo==4?Math.Min(1,vuelo/12f):0;
  bool aireLibre=tipo==4 && vuelo>42;
  float batir=(float)Math.Sin((vuelo-42)*Math.PI/7);
  if(tipo==4 && !abre){
   g.ScaleTransform(-1,1);
   g.TranslateTransform(0,6*(1-levantada));
   h=0;
   if(aireLibre){
    g.TranslateTransform(0,-27+3*batir);
    g.RotateTransform(12);g.TranslateTransform(0,27);
   }
  }
  if(abre){
   int paso=tipo==4?vuelo-12:pausa;
   float a=(float)Math.Cos(paso*Math.PI/(tipo==4?7.5:8));
   float apertura=Math.Min(1,Math.Min(paso,(tipo==4?31:48)-paso)/5f);
   for(int lado=-1;lado<=1;lado+=2){
    var t=g.Save();g.ScaleTransform(lado,1);
    g.TranslateTransform(13,-32);
    Ala(g,p,65+(a*36-83)*apertura,.46f+.54f*apertura);
    g.Restore(t);
   }
   using(var cuerpo=new GraphicsPath())
   using(var fino=new Pen(Color.FromArgb(185,147,183,224),1.25f))
   using(var cuello=new Pen(Color.FromArgb(190,101,207,192),1.7f))
   using(var fondo=new SolidBrush(Color.FromArgb(37,48,72))){
    cuerpo.AddBezier(-10,-44,-10,-35,-18,-34,-16,-24);
    cuerpo.AddBezier(-16,-24,-14,-6,14,-6,16,-24);
    cuerpo.AddBezier(16,-24,18,-34,10,-35,10,-44);
    cuerpo.AddBezier(10,-44,13,-65,-13,-65,-10,-44);
    g.FillPath(fondo,cuerpo);g.DrawPath(p,cuerpo);
    for(int lado=-1;lado<=1;lado+=2){
     float iris=lado*5.7f;
     g.DrawEllipse(fino,iris-2.3f,-53,4.6f,4.6f);
     g.FillEllipse(Brushes.SandyBrown,iris-1.2f,-52,2.4f,2.4f);
     g.DrawBezier(fino,lado*13,-31,lado*9,-28,lado*13,-24,lado*8,-20);
    }
    g.DrawBezier(cuello,-10,-41,-6,-34,6,-34,10,-41);
    g.DrawBezier(fino,-11,-37,-6,-30,6,-30,11,-37);
    g.DrawLine(p,-3,-46,0,-41);g.DrawLine(p,0,-41,3,-46);
    Cera(g,0,-46,true);
   }
  }else{
   float aire=quieta?(float)Math.Sin(cuadro*Math.PI/36):0;
   float mira=quieta?(float)Math.Pow(Math.Sin(cuadro*Math.PI/120),12):0;
   float n=tipo==4?9*(1-levantada):quieta?9+1.6f*aire+4*mira:0;
   if(quieta)h=2*aire-5*mira;
   float pecho=-28-aire;
   using(var fino=new Pen(Color.FromArgb(155,147,183,224),1.25f))
   using(var cuello=new Pen(Color.FromArgb(155,101,207,192),1.7f))
   using(var ojo=new SolidBrush(Color.FromArgb(220,247,185,101)))
   using(var sombra=new SolidBrush(Color.FromArgb(24,138,178,232)))
   using(var b=new GraphicsPath()){
    fino.StartCap=fino.EndCap=LineCap.Round;
    b.AddBezier(-26+h,-50+n,-28+h,-65+n,-4+h,-65+n,-6+h,-50+n);
    b.AddBezier(-6+h,-50+n,-6+h,-38+n,7,-40,24,-28);
    b.AddLine(24,-28,43,-17);b.AddLine(43,-17,41,-14);b.AddLine(41,-14,18,-18);
    b.AddBezier(18,-18,0,-6,pecho,-9,pecho,-28);
    b.AddBezier(pecho,-28,pecho,-36,-21+h,-40+n,-26+h,-50+n);
    using(var azul=new SolidBrush(Color.FromArgb(37,48,72)))g.FillPath(aireLibre?azul:sombra,b);g.DrawPath(p,b);
    // Cera, pico corto articulado y anillo del iris.
    float gap=tipo==0?5*(float)Math.Sin(pico*Math.PI/9):0;
    g.DrawBezier(p,-26+h,-54+n,-30+h,-55+n,-29+h,-52+n,-35+h,-49+n);
    g.DrawLine(fino,-35+h,-49+n,-26+h,-50+n);
    g.DrawLine(fino,-26+h,-50+n,-34+h,-49+n+gap);
    g.DrawLine(fino,-34+h,-49+n+gap,-25+h,-47+n);
    Cera(g,-28+h,-53+n,false); if(quieta && cuadro%119<3)g.DrawLine(fino,-22+h,-54+n,-18+h,-54+n);
    else{
     g.DrawEllipse(fino,-23+h,-57+n,6,6);
     g.FillEllipse(ojo,-21.5f+h,-55.5f+n,3,3);
    }
    g.DrawBezier(cuello,-22+h,-43+n,-19+h,-40+n,-13+h,-40+n,-9+h,-45+n);
    g.DrawBezier(fino,-21+h,-39+n,-17+h,-36+n,-14+h,-37+n,-11+h,-39+n);
    // Hombro redondeado, dos barras alares y remeras largas.
    using(var ala=new GraphicsPath()){
     ala.AddBezier(-15,-27,-14,-42,9,-35,31,-21);
     ala.AddBezier(31,-21,14,-22,-12,-12,-15,-27);
     g.FillPath(sombra,ala);g.DrawPath(p,ala);
    }
    g.DrawBezier(p,3,-34,3,-29,1,-24,-3,-21);
    g.DrawBezier(p,10,-32,10,-29,8,-24,5,-21);
    g.DrawLine(fino,13,-27,24,-23);g.DrawLine(fino,11,-24,19,-23);
    g.DrawLine(fino,24,-19,39,-16);
    g.DrawBezier(fino,-12,-28,-10,-26,-9,-26,-7,-28);
    g.DrawBezier(fino,-7,-28,-5,-26,-4,-26,-3,-28);
   }
   if(tipo==1){g.DrawLine(p,-29+h,-56,-49+h,-38);g.DrawLine(p,-43+h,-43,-49+h,-44);}
  }
  if(aireLibre){
   g.DrawLine(p,2,-13,15,-12);g.DrawLine(p,15,-12,21,-14);
   g.TranslateTransform(-6,-30);Ala(g,p,-20+55*batir,1.25f);
  }else if(tipo==4 && !abre){
   for(int i=0;i<2;i++){
    float raiz=i==0?-9:7, pie=raiz-7*(1-levantada), nivel=-7*(1-levantada);
    g.DrawLine(p,raiz,-13,pie,nivel);g.DrawLine(p,pie,nivel,pie-7,nivel);
   }
  }else if(quieta){
   g.DrawLine(p,-9,-14,-16,-7);g.DrawLine(p,-16,-7,-25,-7);
   g.DrawLine(p,7,-13,1,-7);g.DrawLine(p,1,-7,-7,-7);
  }else for(int i=0;i<2;i++){
   float f=((frame+i*8)%16)/8f;
   float dx=abre?0:20.8f*(f<1?f:2-f)-10.4f;
   float pie=abre||f<1?0:-5*(float)Math.Sin((f-1)*Math.PI);
   float baseX=i==0?-7:6;
   g.DrawLine(p,baseX,-12,baseX+dx,pie);
   g.DrawLine(p,baseX+dx,pie,baseX+dx-6,pie);
  }
  g.Restore(st);
 }
}
