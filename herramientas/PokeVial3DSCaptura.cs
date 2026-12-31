using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

// Componente experimental: detecta un flanco, pero no muestra dialogos ni cura.
// Solo se consulta el teclado mientras la ventana del emulador tiene el foco.
internal sealed class PokeVial3DSPulsacion {
    readonly Func<bool> foco;
    readonly Func<bool> tecla;
    bool liberada;
    bool confirmacion;

    internal PokeVial3DSPulsacion(Func<bool> foco, Func<bool> tecla) {
        if (foco == null || tecla == null) throw new ArgumentNullException();
        this.foco = foco;
        this.tecla = tecla;
    }

    // Ejecutar en el hilo de interfaz. Devuelve true solo una vez por pulsacion.
    internal bool Sondear() {
        if (!foco()) { liberada = false; return false; }
        bool pulsada = tecla();
        if (!pulsada) { liberada = true; return false; }
        if (!liberada || confirmacion) return false;
        liberada = false;
        confirmacion = true;
        return true;
    }

    internal void CerrarConfirmacion() {
        if (!confirmacion) throw new InvalidOperationException("No hay confirmacion pendiente.");
        confirmacion = false;
        // Exigir una nueva liberacion tras cerrar, incluso si se perdio el foco.
        liberada = false;
    }
}

internal static class PokeVial3DSTeclado {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr ventana, out uint pid);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int tecla);

    internal static Func<bool> FocoDelEmulador(Process emulador) {
        if (emulador == null) throw new ArgumentNullException("emulador");
        uint id = checked((uint)emulador.Id);
        return delegate {
            try {
                if (emulador.HasExited) return false;
                IntPtr ventana = GetForegroundWindow();
                if (ventana == IntPtr.Zero) return false;
                uint pid;
                GetWindowThreadProcessId(ventana, out pid);
                return pid == id;
            } catch (InvalidOperationException) { return false; }
        };
    }
    internal static PokeVial3DSPulsacion Crear(Process emulador, int teclaVirtual) {
        if (teclaVirtual < 1 || teclaVirtual > 0xfe) throw new ArgumentOutOfRangeException("teclaVirtual");
        Func<bool> activo = FocoDelEmulador(emulador);
        Func<bool> presionada = delegate { return (GetAsyncKeyState(teclaVirtual) & 0x8000) != 0; };
        return new PokeVial3DSPulsacion(activo, presionada);
    }
}
