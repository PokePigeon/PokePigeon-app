using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Acceso experimental a memoria del emulador. No se conecta a la aplicación todavía.
internal sealed class PokeVial5DSProceso : IDisposable, PokeVial5DS.IMemoria {
 const uint PROCESS_VM_OPERATION=8,PROCESS_VM_READ=16,PROCESS_VM_WRITE=32,PROCESS_QUERY_INFORMATION=0x400;
 const uint THREAD_SUSPEND_RESUME=2, MEM_COMMIT=0x1000, PAGE_GUARD=0x100, PAGE_NOACCESS=1;
 [StructLayout(LayoutKind.Sequential)] struct MBI { public ulong BaseAddress,AllocationBase;public uint AllocationProtect;public ushort PartitionId,Padding;public ulong RegionSize;public uint State,Protect,Type,Padding2; }
 [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr OpenProcess(uint a,bool inherit,int id);
 [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr OpenThread(uint a,bool inherit,uint id);
 [DllImport("kernel32.dll",SetLastError=true)] static extern uint SuspendThread(IntPtr h);
 [DllImport("kernel32.dll",SetLastError=true)] static extern uint ResumeThread(IntPtr h);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool ReadProcessMemory(IntPtr h,IntPtr a,byte[] b,UIntPtr size,out UIntPtr count);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool WriteProcessMemory(IntPtr h,IntPtr a,byte[] b,UIntPtr size,out UIntPtr count);
 [DllImport("kernel32.dll",SetLastError=true)] static extern UIntPtr VirtualQueryEx(IntPtr h,IntPtr a,out MBI info,UIntPtr size);
 readonly Process proceso;IntPtr handle;ulong memoria;readonly List<IntPtr> pausados=new List<IntPtr>();
 internal PokeVial5DSProceso(Process p){if(p==null)throw new ArgumentNullException("p");proceso=p;handle=OpenProcess(PROCESS_QUERY_INFORMATION|PROCESS_VM_READ|PROCESS_VM_WRITE|PROCESS_VM_OPERATION,false,p.Id);if(handle==IntPtr.Zero)throw new IOException("No se pudo acceder al emulador.");}
 static bool Writable(uint p){uint v=p&0xff;return v==4||v==8||v==0x40||v==0x80;}
 byte[] LeerHost(ulong addr,int len){byte[] b=new byte[len];UIntPtr n;if(!ReadProcessMemory(handle,new IntPtr(unchecked((long)addr)),b,(UIntPtr)(uint)len,out n)||n.ToUInt64()!=(ulong)len)throw new IOException("No se pudo leer la memoria del emulador.");return b;}
 readonly byte[] firma=PokeVial5DS.Firma;readonly uint direccion=PokeVial5DS.Curacion;
 internal PokeVial5DSProceso(Process p,PerfilDS perfil):this(p){if(perfil!=null){firma=perfil.firma;direccion=perfil.direccion;}}
 internal void Buscar(){
  if(memoria!=0){
   try{if(System.Linq.Enumerable.SequenceEqual(Leer(direccion,firma.Length),firma))return;}
   catch(IOException){}
   memoria=0;
  }
  var matches=new HashSet<ulong>();ulong addr=0;
  while(addr<0x00007fffffffffffUL){MBI info; if(VirtualQueryEx(handle,new IntPtr(unchecked((long)addr)),out info,(UIntPtr)(uint)Marshal.SizeOf(typeof(MBI)))==UIntPtr.Zero)break;
   if(info.RegionSize==0||info.BaseAddress+info.RegionSize<=addr)break;
   if(info.State==MEM_COMMIT&&(info.Protect&(PAGE_GUARD|PAGE_NOACCESS))==0&&Writable(info.Protect)&&info.RegionSize>=0x210000){
    ulong start=info.BaseAddress,end=info.BaseAddress+info.RegionSize;const int block=1048576;int overlap=firma.Length-1;
    for(ulong pos=start;pos<end;){int size=(int)Math.Min((ulong)(block+overlap),end-pos);byte[] b;try{b=LeerHost(pos,size);}catch(IOException){pos+=(ulong)block;continue;}
     for(int i=0;i+firma.Length<=b.Length;i++){if(b[i]!=firma[0])continue;int j=1;while(j<firma.Length&&b[i+j]==firma[j])j++;if(j!=firma.Length)continue;
      ulong hit=pos+(ulong)i;uint offset=direccion-0x02000000;if(hit<offset)continue;ulong baseRam=hit-offset;if(baseRam<start||baseRam+0x400000>end)continue;matches.Add(baseRam);}
     if(end-pos<=(ulong)block)break;pos+=(ulong)block;}
   } addr=info.BaseAddress+info.RegionSize;
  }
  if(matches.Count!=1)throw new IOException("No se ha podido identificar de forma única la memoria del juego.");foreach(ulong found in matches)memoria=found;
 }
 public byte[] Leer(uint address,int length){if(memoria==0||address<0x02000000||(ulong)address+(uint)length>0x02400000)throw new IOException("Memoria DS no disponible.");return LeerHost(memoria+address-0x02000000,length);}
 public void Escribir(uint address,byte[] b){if(memoria==0||address<0x02000000||(ulong)address+(uint)b.Length>0x02400000)throw new IOException("Memoria DS no disponible.");UIntPtr n;if(!WriteProcessMemory(handle,new IntPtr(unchecked((long)(memoria+address-0x02000000))),b,(UIntPtr)(uint)b.Length,out n)||n.ToUInt64()!=(ulong)b.Length)throw new IOException("No se ha podido escribir la memoria.");}
 internal void Pausar(){try{proceso.Refresh();foreach(ProcessThread t in proceso.Threads){IntPtr h=OpenThread(THREAD_SUSPEND_RESUME,false,(uint)t.Id);if(h==IntPtr.Zero)throw new IOException("No se pudo detener el emulador.");if(SuspendThread(h)==uint.MaxValue){CloseHandle(h);throw new IOException("No se pudo detener un hilo del emulador.");}pausados.Add(h);}if(pausados.Count==0)throw new IOException("El emulador se cerró.");}catch{Reanudar();throw;}}
 internal void Reanudar(){bool error=false;for(int i=pausados.Count-1;i>=0;i--){if(ResumeThread(pausados[i])==uint.MaxValue)error=true;CloseHandle(pausados[i]);}pausados.Clear();if(error)throw new IOException("No se pudieron reanudar todos los hilos del emulador.");}
 public void Dispose(){try{Reanudar();}finally{if(handle!=IntPtr.Zero){CloseHandle(handle);handle=IntPtr.Zero;}}}
}



