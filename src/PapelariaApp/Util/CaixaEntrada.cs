namespace PapelariaApp.Util;

/// <summary>Diálogo simples para solicitar um texto ao usuário.</summary>
public static class CaixaEntrada
{
    /// <summary>Retorna o texto digitado ou string vazia se o usuário cancelar.</summary>
    public static string Perguntar(string mensagem, string titulo, string valorPadrao = "")
    {
        using var form = new Form
        {
            Text = titulo,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ClientSize = new Size(440, 170),
            Font = Tema.Fonte,
            BackColor = Tema.Superficie
        };
        var lbl = new Label { Text = mensagem, Location = new Point(16, 14), Size = new Size(410, 60) };
        var txt = new TextBox { Text = valorPadrao, Location = new Point(16, 80), Width = 408, MaxLength = 200 };
        var ok = Tema.Botao("OK", Tema.Sucesso, 90);
        var cancelar = Tema.Botao("Cancelar", Tema.Neutro, 90);
        ok.Location = new Point(236, 122);
        cancelar.Location = new Point(334, 122);
        ok.DialogResult = DialogResult.OK;
        cancelar.DialogResult = DialogResult.Cancel;
        form.Controls.AddRange(new Control[] { lbl, txt, ok, cancelar });
        form.AcceptButton = ok;
        form.CancelButton = cancelar;
        return form.ShowDialog() == DialogResult.OK ? txt.Text : string.Empty;
    }
}
