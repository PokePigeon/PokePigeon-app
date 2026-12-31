using System;
using System.Runtime.ExceptionServices;

// Coordinador experimental; las operaciones de juego aun no tienen backend.
// Debe ejecutarse en el hilo de la interfaz y no se integra en la version actual.
internal interface IPokeVial3DSJuego {
    void Detener();
    void Curar();
    void Continuar();
}
internal interface IPokeVial3DSConfirmacion {
    bool Preguntar();
}
internal sealed class PokeVial3DSCoordinador {
    readonly PokeVial3DSPulsacion pulsacion;
    readonly IPokeVial3DSJuego juego;
    readonly IPokeVial3DSConfirmacion confirmacion;
    bool ocupado;
    internal PokeVial3DSCoordinador(PokeVial3DSPulsacion pulsacion,IPokeVial3DSJuego juego,IPokeVial3DSConfirmacion confirmacion) {
        if(pulsacion==null || juego==null || confirmacion==null)throw new ArgumentNullException();
        this.pulsacion=pulsacion;this.juego=juego;this.confirmacion=confirmacion;
    }
    internal void Sondear() {
        if(ocupado || !pulsacion.Sondear())return;
        ocupado=true;bool detenido=false;Exception problema=null,reanudacion=null;
        try {
            juego.Detener();detenido=true;
            juego.Curar();
        } catch(Exception error) { problema=error; }
        try { if(detenido)juego.Continuar(); }
        catch(Exception error) { reanudacion=error; }
        finally { pulsacion.CerrarConfirmacion();ocupado=false; }
        if(problema!=null && reanudacion!=null)throw new AggregateException("Fallo la operacion y la reanudacion.",problema,reanudacion);
        if(problema!=null)ExceptionDispatchInfo.Capture(problema).Throw();
        if(reanudacion!=null)ExceptionDispatchInfo.Capture(reanudacion).Throw();
    }
}
