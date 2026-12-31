import com.dabomstew.pkrandom.newnds.NDSRom;
import java.util.Arrays;
public class WildFive {
 static final String tail="2c6a01040b0c2104220c090c51401a1c4a400121114204d00221890702b0084370bd0249084002b070bd";
 static byte[] hex(String s){
  byte[] a=new byte[s.length()/2];
  for(int i=0;i<a.length;i++)a[i]=(byte)Integer.parseInt(s.substring(i*2,i*2+2),16);
  return a;
 }
 static int find(byte[] data,byte[] sig){
  int pos=-1;
  outer:for(int i=0;i<=data.length-sig.length;i+=2){
   for(int j=0;j<sig.length;j++)if(data[i+j]!=sig[j])continue outer;
   if(pos>=0)return -1;
   pos=i;
  }
  return pos;
 }
 static void patch(byte[] data,int pos,int pct){
  // Thumb. r0 PID, r5 encounter context. Preserve gender and ability.
  // r2 low half = TID ^ SID ^ PIDlo. Keep the original parity rule on a miss.
  int[] code={0x6a2c,0x0c22,0x4062,0x4042,0x0e01,0x2900+(pct*256+50)/100,0xd205,
   0x08d2,0x04d2,0x0340,0x0b40,0x4310,0xe004,
   0x07d2,0x0040,0x0840,0x4310,0x46c0,0x46c0};
  for(int w:code){data[pos++]=(byte)w;data[pos++]=(byte)(w>>8);}
 }
 public static void main(String[] args)throws Exception{
  int pct=Integer.parseInt(args[2]);
  if(pct<1||pct>99)throw new IllegalArgumentException();
  NDSRom rom=new NDSRom(args[0]);
  byte[] data;int id;
  try{
   String game=rom.getCode();
   if(!game.matches("IR[ABDE]."))return;
   boolean sequel="DE".indexOf(game.charAt(2))>=0;
   id=sequel?36:21;
   data=rom.getOverlay(id);
   String head=sequel?"a179022914d0012912d0":"a179022912d0";
   int pos=find(data,hex(head+tail));
   if(pos<0){System.out.println("Sin firma compatible en "+game);return;}
   patch(data,pos+head.length()/2,pct);
   rom.writeOverlay(id,data);
   rom.saveTo(args[1]);
  }finally{rom.closeROM();}
  NDSRom check=new NDSRom(args[1]);
  try{if(!Arrays.equals(data,check.getOverlay(id)))throw new Exception("Overlay incorrecto");}
  finally{check.closeROM();}
  System.out.println("Shiny salvajes DS verificado: "+pct+" % aprox.");
 }
}
