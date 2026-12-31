using System;
using System.Drawing;
using System.Windows.Forms;

// Selector experimental para integrar cuando el atajo de curacion este listo.
// No captura mandos fisicos ni activa PokeVial por si mismo.
internal sealed class PokeVial3DSSeleccion : Form {
    readonly RadioButton tresds, teclado;
    readonly ComboBox botones;
    readonly Button capturar, aceptar;
    readonly Label elegida;
    bool escuchando;
    int tecla;

    internal bool EsBoton3DS { get { return tresds.Checked; } }
    internal string Boton3DS { get { return botones.SelectedItem as string; } }
    internal int TeclaVirtual { get { return tecla; } }

    internal PokeVial3DSSeleccion() {
        Text="Elegir atajo de PokeVial"; StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(440,205); FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false; MinimizeBox=false; ShowInTaskbar=false; KeyPreview=true;
        tresds=new RadioButton { Text="Botón de la 3DS", Left=20, Top=20, Width=165, Checked=true };
        botones=new ComboBox { Left=205, Top=17, Width=210, DropDownStyle=ComboBoxStyle.DropDownList };
        botones.Items.AddRange(new object[]{"L","R","A","B","X","Y","START","SELECT","UP","DOWN","LEFT","RIGHT","ZL","ZR"});
        botones.SelectedIndex=0;
        teclado=new RadioButton { Text="Tecla del ordenador", Left=20, Top=65, Width=175 };
        capturar=new Button { Text="Elegir tecla", Left=205, Top=59, Width=115, Height=31 };
        elegida=new Label { Text="Sin elegir", Left=327, Top=66, Width=90, AutoEllipsis=true };
        var ayuda=new Label { Text="Pulsa el atajo para curar directamente.", Left=20, Top=108, Width=395 };
        aceptar=new Button { Text="Aceptar", Left=236, Top=153, Width=85, DialogResult=DialogResult.None };
        var cancelar=new Button { Text="Cancelar", Left=330, Top=153, Width=85, DialogResult=DialogResult.Cancel };
        Controls.AddRange(new Control[]{tresds,botones,teclado,capturar,elegida,ayuda,aceptar,cancelar});
        CancelButton=cancelar;
        tresds.CheckedChanged+=delegate { Actualizar(); };
        teclado.CheckedChanged+=delegate { Actualizar(); };
        capturar.Click+=delegate { escuchando=true; elegida.Text="Pulsa una tecla…"; };
        aceptar.Click+=delegate {
            if(teclado.Checked && tecla==0) { MessageBox.Show(this,"Elige una tecla antes de continuar.",Text);return; }
            escuchando=false; DialogResult=DialogResult.OK; Close();
        };
        Actualizar();
    }

    void Actualizar() { botones.Enabled=tresds.Checked;capturar.Enabled=teclado.Checked;if(!teclado.Checked)escuchando=false; }

    bool TomarTecla(Keys keyData) {
        if(!escuchando || !teclado.Checked)return false;
        int value=(int)(keyData & Keys.KeyCode);
        if(value>0 && value<=0xfe) {
            tecla=value; escuchando=false;
            elegida.Text=new KeysConverter().ConvertToString((Keys)value);
        }
        return true;
    }
    protected override void OnKeyDown(KeyEventArgs e) {
        if(TomarTecla(e.KeyData)) { e.Handled=true;e.SuppressKeyPress=true;return; }
        base.OnKeyDown(e);
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
        if(TomarTecla(keyData))return true;
        return base.ProcessCmdKey(ref msg,keyData);
    }
}
