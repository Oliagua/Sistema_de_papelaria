using PapelariaApp.DAO;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>Consulta da trilha de auditoria (quem fez o quê e quando).</summary>
public class FrmAuditoria : Form
{
    private readonly AuditoriaDAO _dao = new();
    private readonly DateTimePicker dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(0, 3, 8, 0) };
    private readonly DateTimePicker dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110, Margin = new Padding(0, 3, 8, 0) };
    private readonly TextBox txtFiltro = new() { Width = 260, PlaceholderText = "Ação, tabela, usuário ou detalhes", Margin = new Padding(0, 3, 8, 0) };
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };

    public FrmAuditoria()
    {
        Text = "Auditoria de Operações";
        Tema.AplicarForm(this);
        Size = new Size(1200, 720);
        Padding = new Padding(16, 8, 16, 8);
        dtInicio.Value = DateTime.Today.AddDays(-90);
        dtFim.Value = DateTime.Today;

        var btnFiltrar = Tema.Botao("Filtrar", Tema.Primaria, 90, 30);
        var btnExcel = Tema.Botao("Excel", Tema.Sucesso, 70, 30);
        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 0), WrapContents = false };
        barra.Controls.AddRange(new Control[]
        {
            new Label { Text = "De:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) }, dtInicio,
            new Label { Text = "Até:", AutoSize = true, Margin = new Padding(0, 8, 4, 0) }, dtFim,
            txtFiltro, btnFiltrar, btnExcel
        });

        Tema.EstilizarGrid(grid);
        Controls.Add(grid);
        Controls.Add(barra);
        grid.BringToFront();

        btnFiltrar.Click += (_, _) => Carregar();
        txtFiltro.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Carregar(); } };
        btnExcel.Click += (_, _) => Exportador.ParaExcel(grid, "Auditoria");
        grid.DataBindingComplete += (_, _) =>
        {
            if (grid.Columns["Detalhes"] is { } c) c.FillWeight = 300;
        };

        Load += (_, _) => Carregar();
    }

    private void Carregar()
        => Mensagem.Executar(() => grid.DataSource = _dao.Listar(dtInicio.Value, dtFim.Value, txtFiltro.Text));
}
