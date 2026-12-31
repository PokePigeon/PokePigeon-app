using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

// Analiza las asignaciones explicitas de teclado del perfil activo de Azahar.
// No cambia configuraciones ni afirma admitir controles SDL u otros motores.
internal static class PokeVial3DSControles {
    internal sealed class BotonSDL {
        internal readonly string Guid;
        internal readonly int Puerto;
        internal readonly int Boton;
        internal BotonSDL(string guid,int puerto,int boton) { Guid=guid;Puerto=puerto;Boton=boton; }
    }
    static readonly HashSet<string> Botones = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "a", "b", "x", "y", "up", "down", "left", "right", "l", "r", "start", "select", "zl", "zr"
    };

    internal static int? TeclaVirtualQt(int key) {
        if ((key >= 0x30 && key <= 0x39) || (key >= 0x41 && key <= 0x5a) || key == 0x20) return key;
        if (key >= 0x01000030 && key <= 0x01000047) return 0x70 + key - 0x01000030;
        switch (key) {
            case 0x01000000: return 0x1b; case 0x01000001: return 0x09;
            case 0x01000003: return 0x08; case 0x01000004: case 0x01000005: return 0x0d;
            case 0x01000006: return 0x2d; case 0x01000007: return 0x2e;
            case 0x01000010: return 0x24; case 0x01000011: return 0x23;
            case 0x01000012: return 0x25; case 0x01000013: return 0x26;
            case 0x01000014: return 0x27; case 0x01000015: return 0x28;
            case 0x01000016: return 0x21; case 0x01000017: return 0x22;
            case 0x01000020: return 0x10; case 0x01000021: return 0x11;
            case 0x01000023: return 0x12; default: return null;
        }
    }

    static Dictionary<string,string> Campos(string texto, string boton) {
        if (texto == null || boton == null) throw new ArgumentNullException();
        boton = boton.Trim().ToLowerInvariant();
        if (!Botones.Contains(boton)) throw new ArgumentException("Boton 3DS no valido.");
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string section = "";
        using (var reader = new StringReader(texto)) {
            string raw;
            while ((raw = reader.ReadLine()) != null) {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                if (line[0] == '[' && line[line.Length-1] == ']') { section = line.Substring(1,line.Length-2); continue; }
                int sep = line.IndexOf('=');
                if (!section.Equals("Controls",StringComparison.OrdinalIgnoreCase) || sep < 0) continue;
                string key = line.Substring(0,sep).Trim(), value = line.Substring(sep+1).Trim();
                if (values.ContainsKey(key)) throw new InvalidDataException("Entrada de control duplicada.");
                values.Add(key,value);
            }
        }
        int profile; string rawProfile;
        if (!values.TryGetValue("profile",out rawProfile) || !Int32.TryParse(rawProfile,NumberStyles.None,CultureInfo.InvariantCulture,out profile) || profile<0 || profile>=1000) return null;
        string input;
        if (!values.TryGetValue("profiles\\" + (profile+1).ToString(CultureInfo.InvariantCulture) + "\\button_" + boton,out input)) return null;
        if (input.Length>=2 && input[0]=='"' && input[input.Length-1]=='"') input=input.Substring(1,input.Length-2);
        var fields = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach (string part in input.Split(',')) {
            int colon=part.IndexOf(':');if(colon<0)return null;
            string key=part.Substring(0,colon).Trim(), value=part.Substring(colon+1).Trim();
            if(fields.ContainsKey(key))return null;fields.Add(key,value);
        }
        return fields;
    }

    internal static int? Resolver(string texto, string boton) {
        var fields=Campos(texto,boton);
        if(fields==null)return null;
        string engine, code;int qt;
        if(fields.Count!=2 || !fields.TryGetValue("engine",out engine) || !engine.Equals("keyboard",StringComparison.OrdinalIgnoreCase) ||
           !fields.TryGetValue("code",out code) || !Int32.TryParse(code,NumberStyles.None,CultureInfo.InvariantCulture,out qt)) return null;
        return TeclaVirtualQt(qt);
    }

    internal static BotonSDL ResolverSDL(string texto,string boton) {
        var fields=Campos(texto,boton);if(fields==null || fields.Count!=4)return null;
        string engine,guid,portText,buttonText;int port,button;
        if(!fields.TryGetValue("engine",out engine)||!engine.Equals("sdl",StringComparison.OrdinalIgnoreCase)||
           !fields.TryGetValue("guid",out guid)||guid.Length!=32||
           !fields.TryGetValue("port",out portText)||!Int32.TryParse(portText,NumberStyles.None,CultureInfo.InvariantCulture,out port)||port<0||port>255||
           !fields.TryGetValue("button",out buttonText)||!Int32.TryParse(buttonText,NumberStyles.None,CultureInfo.InvariantCulture,out button)||button<0||button>255)return null;
        foreach(char c in guid)if(!Uri.IsHexDigit(c))return null;
        return new BotonSDL(guid.ToLowerInvariant(),port,button);
    }
}
