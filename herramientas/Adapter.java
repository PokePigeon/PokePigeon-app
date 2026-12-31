import com.dabomstew.pkrandom.*;
import java.io.*;
import java.lang.reflect.*;
public class Adapter{
 public static void main(String[] args)throws Exception{
 Settings s;
 try(FileInputStream in=new FileInputStream(args[0])){s=Settings.read(in);}
 for(int i=1;i<args.length;i++){
 String[] a=args[i].split("=");
 if(a.length==1){Settings.class.getMethod("set"+a[0],boolean.class).invoke(s,true);continue;}
 if(a[1].startsWith("#")){Settings.class.getMethod("set"+a[0],int.class).invoke(s,Integer.parseInt(a[1].substring(1)));continue;}
 boolean[] b=new boolean[Integer.parseInt(a[1])];b[Integer.parseInt(a[2])]=true;
 Settings.class.getMethod("set"+a[0],boolean[].class).invoke(s,b);}
 try(FileOutputStream out=new FileOutputStream(args[0])){s.write(out);}
 try(FileInputStream in=new FileInputStream(args[0])){Settings t=Settings.read(in);
 for(int i=1;i<args.length;i++){
 String[] a=args[i].split("=");
 Method get;
 try{get=Settings.class.getMethod("get"+a[0]);}catch(NoSuchMethodException ex){get=Settings.class.getMethod("is"+a[0]);}
 Object v=get.invoke(t);System.out.println(a[0]+" "+v);
 if(a.length==1?!Boolean.TRUE.equals(v):a.length==2?!v.toString().equals(a[1].substring(1)):((Enum<?>)v).ordinal()!=Integer.parseInt(a[2]))throw new IOException(a[0]);}}
 }}
