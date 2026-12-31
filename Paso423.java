import com.dabomstew.pkrandom.newnds.NDSRom;
import java.util.Arrays;
import java.io.*;
public class Paso423 {
 static int find(byte[] b)throws IOException{
  int found=-1;
  for(int i=14;i<b.length-160;i+=2){
   // CMP two low registers, BNE beyond the party loop, set step count to zero.
   boolean cmp=(b[i+1]==0x42&&(b[i]&0xc0)==0x80)||((b[i+1]&248)==40&&b[i]==-1);
   if(!cmp||(b[i+3]&255)!=0xd1||
     (b[i+2]&255)<30||(b[i+2]&255)>100||!((b[i+6]==0&&b[i+7]==0x21)||(b[i+4]==0&&b[i+5]==0x21)))continue;
   boolean egg=false,friend=false,reset=false;
   for(int j=i+8;j<i+126;j+=2){
    if(b[j]==76&&b[j+1]==33)egg=true;
    if(egg&&b[j]==9&&b[j+1]==33)friend=true;}
   for(int j=i-14;j<i-2;j+=2)if((b[j+1]&248)==240&&(b[j+3]&248)==248)reset=true;
   if(!egg||!friend||!reset)continue;
   if(found!=-1)throw new IOException("Firma ambigua");found=i+2;}
  return found;
 }
 public static void main(String[] args)throws Exception{
  int count;
  try(RandomAccessFile f=new RandomAccessFile(args[0],"r")){f.seek(84);count=Integer.reverseBytes(f.readInt())/32;}
  if(count<1||count>1024)throw new IOException("Tabla incompatible");
  NDSRom rom=new NDSRom(args[0]);byte[] data=null;int where=-1,at=-1;
  try{
   for(int id=-1;id<count;id++){
    byte[] b=id<0?rom.getARM9():rom.getOverlay(id);
    if(b==null)continue;int p=find(b);if(p<0)continue;
    if(data!=null)throw new IOException("Más de una firma");
    where=id;at=p;data=b.clone();}
   if(data==null)throw new IOException("No se reconoce la rutina");
   rom.closeROM();rom=new NDSRom(args[0]);
   data[at]=(byte)0xc0;data[at+1]=0x46;
   if(where==-1)rom.writeARM9(data.clone());else rom.writeOverlay(where,data.clone());
   rom.saveTo(args[1]);
  }finally{rom.closeROM();}
  NDSRom test=new NDSRom(args[1]);try{if(!Arrays.equals(data,where<0?test.getARM9():test.getOverlay(where)))throw new IOException("Error de verificación");}finally{test.closeROM();}
 }
}
