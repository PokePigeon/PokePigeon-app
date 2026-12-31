using System;
using System.IO;

// Lectura experimental de estructuras inferidas por analisis estatico.
// No escribe memoria ni ejecuta curacion; no se ha probado en juego.
internal static class PokeVial3DSContexto {
    internal sealed class Perfil {
        internal readonly string Nombre;internal readonly uint Curacion, Global;
        internal readonly int[] Offsets;
        internal Perfil(string nombre,uint curacion,uint global,int a,int b,int c) { Nombre=nombre;Curacion=curacion;Global=global;Offsets=new[]{a,b,c}; }
    }
    internal sealed class Equipo {
        internal readonly uint Direccion;internal readonly int Cantidad;
        internal Equipo(uint direccion,int cantidad){Direccion=direccion;Cantidad=cantidad;}
    }
    internal static readonly Perfil X=new Perfil("X",0x0039e0ec,0x005ae748,0x0c,0x1c,0x14);
    internal static readonly Perfil RubiOmega=new Perfil("Rubi Omega",0x003b5d34,0x005f46fc,0x0c,0x1c,0x14);
    internal static readonly Perfil Sol=new Perfil("Sol",0x0031ea20,0x0063e290,0x1c,0x24,0x0c);
    static readonly byte[] Firma={0x70,0x40,0x2d,0xe9,0x00,0x60,0xa0,0xe1,0x18,0x50,0xd0,0xe5,0x00,0x40,0xa0,0xe3};

    static byte[] Leer(Func<uint,int,byte[]> lectura,uint address,int size) {
        if(address<0x100000 || (ulong)address+(uint)size>0x40000000UL)throw new InvalidDataException("Direccion de memoria invalida.");
        byte[] value=lectura(address,size);
        if(value==null || value.Length!=size)throw new InvalidDataException("Lectura de memoria incompleta.");
        return value;
    }
    static uint Puntero(Func<uint,int,byte[]> lectura,uint address) {
        byte[] b=Leer(lectura,address,4);
        uint value=(uint)(b[0]|b[1]<<8|b[2]<<16|b[3]<<24);
        if((value&3)!=0 || value<0x100000 || value>=0x40000000)throw new InvalidDataException("Puntero no valido o no inicializado.");
        return value;
    }
    internal static Equipo Obtener(Perfil perfil,Func<uint,int,byte[]> lectura) {
        if(perfil==null || lectura==null)throw new ArgumentNullException();
        byte[] actual=Leer(lectura,perfil.Curacion,Firma.Length);
        for(int i=0;i<Firma.Length;i++)if(actual[i]!=Firma[i])throw new InvalidDataException("El codigo del juego no coincide.");
        uint manager=Puntero(lectura,perfil.Global);
        uint campo=Puntero(lectura,checked(manager+(uint)perfil.Offsets[0]));
        uint estado=Puntero(lectura,checked(campo+(uint)perfil.Offsets[1]));
        uint equipo=Puntero(lectura,checked(estado+(uint)perfil.Offsets[2]));
        int cantidad=Leer(lectura,checked(equipo+0x18),1)[0];
        if(cantidad>6)throw new InvalidDataException("Numero de miembros fuera de rango.");
        for(int i=0;i<cantidad;i++)Puntero(lectura,checked(equipo+(uint)(i*4)));
        return new Equipo(equipo,cantidad);
    }
}
