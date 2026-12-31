using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Confirmacion experimental de Windows mostrada sobre la ventana del emulador.
// No es un cuadro nativo del juego; aun no esta integrada ni verificada en pantalla.
internal sealed class PokeVial3DSConfirmacion : IPokeVial3DSConfirmacion {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr ventana,out uint proceso);
    readonly Process emulador;
    sealed class Ventana:IWin32Window {
        readonly IntPtr handle;internal Ventana(IntPtr handle){this.handle=handle;}
        public IntPtr Handle {get{return handle;}}
    }
    internal PokeVial3DSConfirmacion(Process emulador) {
        if(emulador==null)throw new ArgumentNullException("emulador");this.emulador=emulador;
    }
    public bool Preguntar() {
        if(emulador.HasExited)throw new InvalidOperationException("El emulador ya se ha cerrado.");
        IntPtr ventana=GetForegroundWindow();uint pid;
        if(ventana==IntPtr.Zero || GetWindowThreadProcessId(ventana,out pid)==0 || pid!=(uint)emulador.Id)
            throw new InvalidOperationException("La ventana del emulador ya no esta activa.");
        return MessageBox.Show(new Ventana(ventana),"¿Quieres curar a tu equipo Pokémon?","PokeVial",
            MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }
}
