using System;
using System.Globalization;
using System.IO;
using System.Text;

// Plan experimental para el formato `g` del GDB incluido en Azahar 2127.1.1.
// Solo transforma texto en memoria: NO escribe registros ni controla emuladores.
// No demuestra que el hilo detenido sea seguro para ejecutar codigo de juego.
internal static class PokeVial3DSRegistros {
    const int RegistrosHex=16*8+8+16*16+8+8;
    internal sealed class Plan {
        internal readonly string Original,Preparado;
        internal readonly uint Retorno,Curacion,Equipo;
        internal readonly int LongitudPunto;
        internal Plan(string original,string preparado,uint retorno,uint curacion,uint equipo,int longitud){
            Original=original;Preparado=preparado;Retorno=retorno;Curacion=curacion;Equipo=equipo;LongitudPunto=longitud;
        }
    }
    static int Hex(char c) { if(c>='0'&&c<='9')return c-'0';if(c>='a'&&c<='f')return c-'a'+10;if(c>='A'&&c<='F')return c-'A'+10;return -1; }
    static uint Leer(string value,int index) {
        int at=index*8;uint result=0;
        for(int i=0;i<4;i++){int hi=Hex(value[at+i*2]),lo=Hex(value[at+i*2+1]);if(hi<0||lo<0)throw new InvalidDataException("Registro no hexadecimal.");result|=(uint)((hi<<4)|lo)<<(i*8);}
        return result;
    }
    static void Escribir(StringBuilder value,int index,uint number) {
        int at=index*8;
        for(int i=0;i<4;i++){string part=((number>>(i*8))&255).ToString("x2",CultureInfo.InvariantCulture);value[at+i*2]=part[0];value[at+i*2+1]=part[1];}
    }
    internal static Plan PrepararAzahar(string registros,uint curacion,uint equipo) {
        if(registros==null || registros.Length!=RegistrosHex)throw new InvalidDataException("Formato de registros GDB no compatible.");
        foreach(char c in registros)if(Hex(c)<0)throw new InvalidDataException("Registro no hexadecimal.");
        uint sp=Leer(registros,13),pc=Leer(registros,15),cpsr=Leer(registros,16);
        bool thumb=(cpsr&0x20)!=0;
        if((cpsr&0x1f)!=0x10 || (cpsr&0x01000200)!=0 || (sp&7)!=0 || sp<0x100000 || sp>=0x40000000)throw new InvalidDataException("Hilo o pila no compatibles.");
        if(pc<0x100000 || pc>=0x4000000 || (pc&(thumb?1U:3U))!=0)throw new InvalidDataException("Direccion de retorno incompatible.");
        if(curacion<0x100000 || curacion>=0x4000000 || (curacion&3)!=0)throw new InvalidDataException("Rutina de curacion incompatible.");
        if(equipo<0x100000 || equipo>=0x40000000 || (equipo&3)!=0)throw new InvalidDataException("Equipo incompatible.");
        var preparado=new StringBuilder(registros);
        Escribir(preparado,0,equipo);
        Escribir(preparado,14,pc|(thumb?1U:0U));
        Escribir(preparado,15,curacion);
        // Salir de Thumb y limpiar ITSTATE al entrar en ARM. Se restaura el
        // CPSR original al regresar; este plan aun no ejecuta la llamada.
        Escribir(preparado,16,cpsr&~0x0600fc20U);
        return new Plan(registros,preparado.ToString(),pc,curacion,equipo,thumb?2:4);
    }
}
