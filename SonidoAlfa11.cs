using System;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
internal static class SonidoVial {
 internal static void Tocar(){
  ThreadPool.QueueUserWorkItem(delegate{
   try{using(var audio=typeof(SonidoVial).Assembly.GetManifestResourceStream("curaAlfa11.wav"))
       using(var player=new System.Media.SoundPlayer(audio))player.PlaySync();}
   catch(Exception ex){Debug.WriteLine(ex);}
  });
 } // Dos retornos Thumb en el bloque propio de PokeVial. Contador compartido en +0xf0.
 internal static void PrepararHG(string path){
  using(var f=new FileStream(path,FileMode.Open,FileAccess.ReadWrite)){
   var b=new byte[Math.Min(f.Length,0x500000)];int n=f.Read(b,0,b.Length);
   int pos=-1;
   for(int i=0;i+0x200<n;i++){
    if(b[i]!=0x10||b[i+1]!=0xb5||b[i+2]!=0||b[i+3]!=0x68||b[i+4]!=0xc0||b[i+5]!=0x68||
       BitConverter.ToUInt32(b,i+14)!=0xbd102000||BitConverter.ToUInt32(b,i+256)!=0x6804b530||
       BitConverter.ToUInt32(b,i+292)!=0xbd3084c1)continue;
    if(pos>=0)return;pos=i;
   }
   if(pos<0)return;
   for(int j=0;j<2;j++){
    int t=pos+256*j+0x80,r=pos+(j==0?14:292);
    // ldr r2, literal; ldrb r3; adds r3,1; strb r3; retorno original
    byte[] code={2,0x4a,0x13,0x78,1,0x33,0x13,0x70,b[r],b[r+1],b[r+2],b[r+3],0xf0,0xc0,0x3c,2};
    f.Position=t;f.Write(code,0,16);
    f.Position=r;f.Write(BitConverter.GetBytes((ushort)(0xe000+(t-r-4)/2)),0,2);
   }
  }
 }
}

