import com.dabomstew.pkrandom.romhandlers.*;
import java.util.*;
import java.lang.reflect.*;
public class ShinyWild3DS {
 static final byte[] PATTERN={1,0x50,(byte)0x85,(byte)0xe2,5,0,0x50,(byte)0xe1,(byte)0xde,(byte)0xff,(byte)0xff,(byte)0xca};
 static byte[] code(RomHandler h)throws Exception { Field f=h.getClass().getDeclaredField("code");f.setAccessible(true);return (byte[])f.get(h); }
 static int findOriginal(byte[] data){int pos=-1;for(int i=4;i<data.length-PATTERN.length;i++){boolean ok=true;for(int j=0;j<PATTERN.length;j++)if(data[i+j]!=PATTERN[j]){ok=false;break;}if(ok && (data[i-4]&255)==0x23 && (data[i-3]&255)==0 && (data[i-2]&255)==0xd4 && (data[i-1]&255)==0xe5){if(pos>=0)throw new IllegalStateException("Patron duplicado");pos=i-4;}}if(pos<0)throw new IllegalStateException("No se encontro el patron");return pos;}
 public static void main(String[] args)throws Exception {
  int percentage=Integer.parseInt(args[2]);if(percentage<1||percentage>99)throw new IllegalArgumentException("El prototipo acepta 1 a 99");
  RomHandler.Factory f=new Gen6RomHandler.Factory();if(!f.isLoadable(args[0]))f=new Gen7RomHandler.Factory();if(!f.isLoadable(args[0]))throw new IllegalArgumentException("Juego no soportado");
  RomHandler h=f.create(new Random(5));if(!h.loadRom(args[0]))throw new Exception("No se pudo leer");byte[] b=code(h);int pos=findOriginal(b);
  if((b[pos]&255)!=0x23||(b[pos+1]&255)!=0||(b[pos+2]&255)!=0xd4||(b[pos+3]&255)!=0xe5)throw new IllegalStateException("Codigo ya modificado");
  double ideal=Math.log1p(-percentage/100.0)/Math.log1p(-1.0/4096.0);int best=0,operand=0;double err=Double.MAX_VALUE;
  for(int rot=0;rot<16;rot++)for(int imm=0;imm<256;imm++){int value=Integer.rotateRight(imm,rot*2);if(value<1)continue;double e=Math.abs(value-ideal);if(e<err){err=e;best=value;operand=rot*256+imm;}}
  b[pos]=(byte)operand;b[pos+1]=(byte)(operand>>8);b[pos+2]=(byte)0xa0;b[pos+3]=(byte)0xe3;
  if(!h.saveRomFile(args[1],5))throw new Exception("No se pudo guardar");
  RomHandler check=f.create(new Random(5));if(!check.loadRom(args[1]))throw new Exception("No se pudo reabrir");byte[] out=code(check);int q=pos;if(q<0||q+PATTERN.length+4>out.length)throw new Exception("Posicion invalida");for(int i=0;i<PATTERN.length;i++)if(out[q+4+i]!=PATTERN[i])throw new Exception("El patron guardado no coincide");for(int i=0;i<4;i++)if(out[q+i]!=b[pos+i])throw new Exception("El codigo no coincide");
  System.out.printf(java.util.Locale.ROOT,"PERCENT requested=%d actual=%.4f attempts=%d operand=%04x%n",percentage,100*(1-Math.pow(4095.0/4096,best)),best,operand);
 }
}



