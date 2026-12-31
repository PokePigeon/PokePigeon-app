using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Componente experimental de captura; no se integra aun en el programa.
// Solo admite un mando con el GUID configurado y puerto cero: con varios
// identicos SDL puede asignar puertos en distinto orden entre procesos.
internal interface IPokeVialSDL : IDisposable {
    int Numero();
    string Guid(int indice);
    IntPtr Abrir(int indice);
    int NumeroBotones(IntPtr mando);
    bool Conectado(IntPtr mando);
    void Actualizar();
    bool Pulsado(IntPtr mando,int boton);
    void Cerrar(IntPtr mando);
}

internal sealed class PokeVial3DSMandoSDL : IDisposable {
    readonly IPokeVialSDL sdl;
    readonly IntPtr mando;
    readonly int boton;
    bool disposed;

    internal static PokeVial3DSMandoSDL Crear(string sdlPath,PokeVial3DSControles.BotonSDL binding) {
        var native=new PokeVialSDLNativo(sdlPath);
        try { return new PokeVial3DSMandoSDL(native,binding); }
        catch { native.Dispose();throw; }
    }

    internal PokeVial3DSMandoSDL(IPokeVialSDL sdl, PokeVial3DSControles.BotonSDL binding) {
        if(sdl==null || binding==null)throw new ArgumentNullException();
        if(binding.Puerto!=0)throw new NotSupportedException("No se puede identificar de forma segura este puerto SDL.");
        this.sdl=sdl;boton=binding.Boton;
        int cantidad=sdl.Numero(), elegido=-1, coincidencias=0;
        if(cantidad<0 || cantidad>256)throw new IOException("No se pudieron enumerar los mandos.");
        for(int i=0;i<cantidad;i++) if(String.Equals(sdl.Guid(i),binding.Guid,StringComparison.OrdinalIgnoreCase)) { elegido=i;coincidencias++; }
        if(coincidencias!=1)throw new IOException("El mando configurado no esta disponible de forma inequivoca.");
        mando=sdl.Abrir(elegido);
        if(mando==IntPtr.Zero)throw new IOException("No se pudo abrir el mando configurado.");
        int n=sdl.NumeroBotones(mando);
        if(n<0 || boton>=n) { sdl.Cerrar(mando);throw new IOException("El boton configurado no existe."); }
    }
    internal bool EstaPulsado() {
        if(disposed)throw new ObjectDisposedException("PokeVial3DSMandoSDL");
        sdl.Actualizar();
        if(!sdl.Conectado(mando))return false;
        return sdl.Pulsado(mando,boton);
    }
    internal PokeVial3DSPulsacion CrearCaptura(Process emulador) {
        return new PokeVial3DSPulsacion(PokeVial3DSTeclado.FocoDelEmulador(emulador),EstaPulsado);
    }
    public void Dispose() { if(disposed)return;disposed=true;sdl.Cerrar(mando);sdl.Dispose(); }
}

// Carga un SDL2 elegido mediante ruta absoluta; la biblioteca y su licencia
// deben proporcionarse al distribuir. No usa ni altera el SDL del emulador.
internal sealed class PokeVialSDLNativo : IPokeVialSDL {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibrary(string path);
    [DllImport("kernel32.dll",CharSet=CharSet.Ansi,SetLastError=true)] static extern IntPtr GetProcAddress(IntPtr module,string name);
    [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
    [StructLayout(LayoutKind.Sequential)] struct SdlGuid { internal ulong a,b; }
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Init(uint flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Quit(uint flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int SetHint([MarshalAs(UnmanagedType.LPStr)] string name,[MarshalAs(UnmanagedType.LPStr)] string value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Num();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate SdlGuid DeviceGuid(int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Open(int index);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int NumButtons(IntPtr joystick);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Attached(IntPtr joystick);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Update();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate byte GetButton(IntPtr joystick,int button);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Close(IntPtr joystick);
    const uint Joystick=0x200;
    IntPtr module; bool initialized;
    Quit quit; Num num; DeviceGuid guid; Open open; NumButtons numButtons;
    Attached attached; Update update; GetButton button; Close close;
    T Func<T>(string name) where T:class {
        IntPtr p=GetProcAddress(module,name);if(p==IntPtr.Zero)throw new IOException("Falta funcion SDL: "+name);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(p,typeof(T));
    }
    internal PokeVialSDLNativo(string path) {
        if(String.IsNullOrEmpty(path) || !Path.IsPathRooted(path) || !File.Exists(path))throw new FileNotFoundException("No se encontro SDL2.");
        module=LoadLibrary(Path.GetFullPath(path));if(module==IntPtr.Zero)throw new IOException("No se pudo cargar SDL2.");
        try {
            var init=Func<Init>("SDL_InitSubSystem");quit=Func<Quit>("SDL_QuitSubSystem");
            var hint=Func<SetHint>("SDL_SetHint");num=Func<Num>("SDL_NumJoysticks");guid=Func<DeviceGuid>("SDL_JoystickGetDeviceGUID");
            open=Func<Open>("SDL_JoystickOpen");numButtons=Func<NumButtons>("SDL_JoystickNumButtons");
            attached=Func<Attached>("SDL_JoystickGetAttached");update=Func<Update>("SDL_JoystickUpdate");
            button=Func<GetButton>("SDL_JoystickGetButton");close=Func<Close>("SDL_JoystickClose");
            hint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS","1");
            if(init(Joystick)!=0)throw new IOException("No se pudo iniciar SDL para mandos.");initialized=true;
        } catch { Dispose();throw; }
    }
    public int Numero(){return num();}
    public string Guid(int index){SdlGuid g=guid(index);var bytes=new byte[16];Buffer.BlockCopy(BitConverter.GetBytes(g.a),0,bytes,0,8);Buffer.BlockCopy(BitConverter.GetBytes(g.b),0,bytes,8,8);var s=new StringBuilder(32);foreach(byte b in bytes)s.Append(b.ToString("x2"));return s.ToString();}
    public IntPtr Abrir(int index){return open(index);}
    public int NumeroBotones(IntPtr joystick){return numButtons(joystick);}
    public bool Conectado(IntPtr joystick){return attached(joystick)!=0;}
    public void Actualizar(){update();}
    public bool Pulsado(IntPtr joystick,int index){return button(joystick,index)!=0;}
    public void Cerrar(IntPtr joystick){close(joystick);}
    public void Dispose(){if(module==IntPtr.Zero)return;if(initialized){quit(Joystick);initialized=false;}FreeLibrary(module);module=IntPtr.Zero;}
}
