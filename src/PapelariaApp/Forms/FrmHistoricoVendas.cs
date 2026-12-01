using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Histórico de vendas com filtros (período, cliente/vendedor/nº, status),
/// detalhamento dos itens, cancelamento com estorno de estoque e exportação.
/// </summary>
public class FrmHistoricoVendas : Form
{
    private readonly VendaDAO _dao = new();
    private readonly DateTimePicker dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly DateTimePicker dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly TextBox txtFiltro = new() { Width = 220, PlaceholderText = "Cliente, vendedor ou nº da venda" };
    private readonly ComboBox cboStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly DataGridView gridVendas = new() { Dock = DockStyle.Fill };
    private readonly DataGridView gridItens = new() { Dock = DockStyle.Fill };
    private readonly Label lblResumo = new() { Dock = DockStyle.Bottom, Height = 28, Font = Tema.FonteNegrito, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Button btnCancelarVenda = Tema.Botao("Cancelar venda", Tema.Perigo, 130, 30);

    public FrmHistoricoVendas()
    {
        Text = "Histórico de Vendas";
        Tema.AplicarForm(this);
        Size = new Size(1250, 760);
        Padding = new Padding(16, 8, 16, 8);

        dtInicio.Value = DateTime.Today.AddDays(-30);
        dtFim.Value = DateTime.Today;
        cboStatus.Items.AddRange(new object[] { "Todos", "CONCLUIDA", "CANCELADA" });
        cboStatus.SelectedIndex = 0;

        var btnFiltrar = Tema.Botao("Filtrar", Tema.Primaria, 90, 30);
        var btnExcel = Tema.Botao("Excel", Tema.Sucesso, 70, 30);
        var btnPdf = Tema.Botao("PDF", Tema.Perigo, 60, 30);
        var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 62, WrapContents = false };
        filtros.Controls.Add(Campo("De", dtInicio));
        filtros.Controls.Add(Campo("Até", dtFim));
        filtros.Controls.Add(Campo("Pesquisa", txtFiltro));
        filtros.Controls.Add(Campo("Status", cboStatus));
        foreach (var b in new[] { btnFiltrar, btnExcel, btnPdf, btnCancelarVenda })
        {
            b.Margin = new Padding(0, 20, 8, 0);
            filtros.Controls.Add(b);
        }

        Tema.EstilizarGrid(gridVendas);
        Tema.EstilizarGrid(gridItens);
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 360 };
        var lblItens = new Label { Text = "Itens da venda selecionada", Dock = DockStyle.Top, Height = 28, Font = Tema.FonteNegrito, TextAlign = ContentAlignment.BottomLeft };
        split.Panel1.Controls.Add(gridVendas);
        split.Panel2.Controls.Add(gridItens);
        split.Panel2.Controls.Add(lblItens);

        Controls.Add(split);
        Controls.Add(lblResumo);
        Controls.Add(filtros);
        split.BringToFront();

        btnFiltrar.Click += (_, _) => Carregar();
        txtFiltro.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Carregar(); } };
        cboStatus.SelectedIndexChanged += (_, _) => Carregar();
        btnExcel.Click += (_, _) => Exportador.ParaExcel(gridVendas, "Histórico de Vendas", Periodo());
        btnPdf.Click += (_, _) => Exportador.ParaPdf(gridVendas, "Histórico de Vendas", Periodo(), new[] { lblResumo.Text });
        btnCancelarVenda.Click += (_, _) => CancelarVenda();
        gridVendas.SelectionChanged += (_, _) => CarregarItens();
        gridVendas.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && gridVendas.Rows[e.RowIndex].DataBoundItem is Venda { Status: "CANCELADA" })
            {
                e.CellStyle!.ForeColor = Tema.Perigo;
                e.CellStyle.Font = new Font(Tema.Fonte, FontStyle.Strikeout);
            }
        };

        // cancelamento permitido apenas a perfis com acesso a relatórios (gerente/admin)
        btnCancelarVenda.Visible = Sessao.Pode(Permissao.Relatorios);

        Load += (_, _) => Carregar();
    }

    private static Control Campo(string rotulo, Control controle)
    {
        var painel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 10, 0) };
        painel.Controls.Add(Tema.Rotulo(rotulo));
        controle.Margin = new Padding(0);
        painel.Controls.Add(controle);
        return painel;
    }

    private string Periodo() => $"Período: {dtInicio.Value:dd/MM/yyyy} a {dtFim.Value:dd/MM/yyyy}";

    public void Carregar()
    {
        Mensagem.Executar(() =>
        {
            if (dtFim.Value.Date < dtInicio.Value.Date) throw new ValidacaoException("Período inválido.", dtFim);
            string? status = cboStatus.SelectedIndex > 0 ? cboStatus.Text : null;
            var vendas = _dao.Listar(dtInicio.Value, dtFim.Value, txtFiltro.Text, status);
            gridVendas.DataSource = vendas;
            var concluidas = vendas.Where(v => v.Status == "CONCLUIDA").ToList();
            lblResumo.Text = $"{vendas.Count} venda(s) | Concluídas: {concluidas.Count} | " +
                             $"Faturamento: {concluidas.Sum(v => v.Total):C2} | Descontos: {concluidas.Sum(v => v.Desconto):C2} | " +
                             $"Canceladas: {vendas.Count - concluidas.Count}";
        });
        gridItens.DataSource = null;
    }

    private void CarregarItens()
    {
        if (gridVendas.CurrentRow?.DataBoundItem is not Venda venda) return;
        Mensagem.Executar(() => gridItens.DataSource = _dao.ListarItens(venda.Id));
    }

    private void CancelarVenda()
    {
        if (gridVendas.CurrentRow?.DataBoundItem is not Venda venda) { Mensagem.Aviso("Selecione uma venda."); return; }
        if (venda.Status == "CANCELADA") { Mensagem.Aviso("Esta venda já está cancelada."); return; }

        var motivo = CaixaEntrada.Perguntar(
            $"Informe o motivo do cancelamento da venda nº {venda.Id} ({venda.Total:C2}).\nOs itens retornarão ao estoque.",
            "Cancelar venda", "Solicitação do cliente");
        if (string.IsNullOrWhiteSpace(motivo)) return;

        if (Mensagem.Executar(() => _dao.Cancelar(venda.Id, motivo.Trim())))
        {
            Mensagem.Info($"Venda nº {venda.Id} cancelada e estoque estornado.");
            Carregar();
        }
    }
}
