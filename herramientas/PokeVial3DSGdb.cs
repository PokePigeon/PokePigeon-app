using System;
using System.Globalization;
using System.IO;
using System.Text;

// Protocolo GDB experimental de solo lectura para los tres emuladores.
// Recibe un Stream ya conectado; no habilita GDB, no escribe memoria ni cura.
// El propietario del Stream debe establecer tiempos de espera y gestionar el
// estado de ejecucion del juego. Aun no se ha probado con emuladores reales.
internal sealed class PokeVial3DSGdb {
    internal enum EstadoSesion { SinSesion, Detenido, Ejecutando, Desconocido }
    readonly Stream stream;
    EstadoSesion estado=EstadoSesion.SinSesion;
    internal EstadoSesion EstadoActual { get { return estado; } }
    internal PokeVial3DSGdb(Stream stream) {
        if(stream==null || !stream.CanRead || !stream.CanWrite) throw new ArgumentException("Conexion GDB invalida.");
        this.stream=stream;
    }
    static int Hex(int n) { if(n>='0'&&n<='9')return n-'0';if(n>='a'&&n<='f')return n-'a'+10;if(n>='A'&&n<='F')return n-'A'+10;return -1; }
    int LeerByte() { int c=stream.ReadByte();if(c<0)throw new EndOfStreamException("Conexion GDB cerrada.");return c; }
    static byte[] Paquete(string payload) {
        byte[] body=Encoding.ASCII.GetBytes(payload);int sum=0;foreach(byte b in body)sum=(sum+b)&255;
        return Encoding.ASCII.GetBytes("$"+payload+"#"+sum.ToString("x2",CultureInfo.InvariantCulture));
    }
    bool Enviar(string command) {
        byte[] request=Paquete(command);stream.Write(request,0,request.Length);stream.Flush();
        bool parada=false;
        // Algunos stubs envian una segunda notificacion de parada al
        // interrumpir. Confirmarla antes de esperar el ACK de la peticion.
        for(int i=0;i<8;i++) {
            int ack=LeerByte();if(ack=='+')return parada;
            if(ack=='$') {
                string stop=LeerPaquete(true);
                // Citra/Lime pueden dejar una respuesta vacia a una peticion
                // anterior; descartar solo esa respuesta y paradas validas.
                if(stop.Length==0)continue;
                ComprobarParada(stop);
                parada=true;
                if(estado==EstadoSesion.Ejecutando)estado=EstadoSesion.Detenido;
                continue;
            }
            throw new InvalidDataException("GDB no confirmo la peticion (byte 0x"+ack.ToString("x2",CultureInfo.InvariantCulture)+").");
        }
        throw new InvalidDataException("Demasiadas notificaciones GDB pendientes.");
    }
    string LeerPaquete(bool inicioLeido=false) {
        if(!inicioLeido && LeerByte()!='$')throw new InvalidDataException("Paquete GDB invalido.");
        var body=new MemoryStream();int sum=0;
        while(true) {
            int c=LeerByte();if(c=='#')break;
            if(c=='$' || c=='}' || c=='*' || body.Length>=4096)throw new InvalidDataException("Respuesta GDB no admitida.");
            body.WriteByte((byte)c);sum=(sum+c)&255;
        }
        int hi=Hex(LeerByte()),lo=Hex(LeerByte());
        if(hi<0 || lo<0 || ((hi<<4)|lo)!=sum)throw new InvalidDataException("Comprobacion de GDB incorrecta.");
        stream.WriteByte((byte)'+');stream.Flush();
        return Encoding.ASCII.GetString(body.ToArray());
    }
    string Solicitar(string command) { Enviar(command);return LeerPaquete(); }
    static void ComprobarParada(string reply) {
        if(reply.Length<3 || (reply[0]!='S' && reply[0]!='T') || Hex(reply[1])<0 || Hex(reply[2])<0)
            throw new InvalidDataException("El emulador no confirmo una parada valida (respuesta de "+reply.Length+" caracteres, tipo "+(reply.Length>0?reply[0].ToString():"vacio")+").");
    }
    // Intercambios experimentales: no se conectan ni controlan ningun emulador
    // hasta que el llamador provea un Stream y un proceso ya verificado.
    internal void ConsultarParada() {
        if(estado!=EstadoSesion.SinSesion)throw new InvalidOperationException("Ya hay una sesion.");
        try { string reply=Solicitar("?");ComprobarParada(reply);estado=EstadoSesion.Detenido; }
        catch { estado=EstadoSesion.Desconocido;throw; }
    }
    internal void Continuar() {
        if(estado!=EstadoSesion.Detenido)throw new InvalidOperationException("El juego no esta detenido por esta sesion.");
        try { bool parado=Enviar("c");estado=parado?EstadoSesion.Detenido:EstadoSesion.Ejecutando; }
        catch { estado=EstadoSesion.Desconocido;throw; }
    }
    internal void Interrumpir() {
        if(estado!=EstadoSesion.Ejecutando)throw new InvalidOperationException("El juego no esta ejecutandose en esta sesion.");
        try { stream.WriteByte(3);stream.Flush();string reply=LeerPaquete();ComprobarParada(reply);estado=EstadoSesion.Detenido; }
        catch { estado=EstadoSesion.Desconocido;throw; }
    }
    internal void Desprender() {
        if(estado!=EstadoSesion.Detenido)throw new InvalidOperationException("Deten el juego antes de desconectar.");
        try { string reply=Solicitar("D");if(reply!="OK")throw new IOException("No se pudo cerrar la sesion GDB (respuesta: "+(reply.Length==0?"vacia":reply)+").");estado=EstadoSesion.SinSesion; }
        catch { estado=EstadoSesion.Desconocido;throw; }
    }
    internal byte[] Leer(uint address,int size) {
        if(size<1 || size>512 || (ulong)address+(uint)size>0x100000000UL)throw new ArgumentOutOfRangeException("size");
        string reply=Solicitar("m"+address.ToString("x",CultureInfo.InvariantCulture)+","+size.ToString("x",CultureInfo.InvariantCulture));
        if(reply.Length>0 && reply[0]=='E')throw new IOException("El emulador no pudo leer esa memoria.");
        if(reply.Length!=size*2)throw new InvalidDataException("Lectura GDB incompleta.");
        byte[] result=new byte[size];
        for(int i=0;i<size;i++) { int hi=Hex(reply[i*2]),lo=Hex(reply[i*2+1]);if(hi<0||lo<0)throw new InvalidDataException("Lectura GDB invalida.");result[i]=(byte)((hi<<4)|lo); }
        return result;
    }
    internal void Escribir(uint addr,byte[] datos){
        if(estado!=EstadoSesion.Detenido || datos.Length<1 || datos.Length>232 || addr<0x600000 || addr+datos.Length>0x40000000)throw new InvalidOperationException();
        if(Solicitar("M"+addr.ToString("x")+","+datos.Length.ToString("x")+":"+BitConverter.ToString(datos).Replace("-","").ToLowerInvariant())!="OK")throw new IOException("El emulador rechazó la escritura.");
    }
    internal string LeerRegistros() {
        if(estado!=EstadoSesion.Detenido)throw new InvalidOperationException("Se necesita un proceso detenido.");
        string reply=Solicitar("g");
        if(reply.Length>0 && reply[0]=='E')throw new IOException("El emulador no pudo leer los registros.");
        if(reply.Length==0 || (reply.Length&1)!=0 || reply.Length>4096)throw new InvalidDataException("Formato de registros GDB invalido.");
        foreach(char c in reply)if(Hex(c)<0)throw new InvalidDataException("Registro GDB no hexadecimal.");
        return reply;
    }
}

