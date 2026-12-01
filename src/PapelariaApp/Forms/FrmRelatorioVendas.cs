using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Relatório gerencial de vendas por período: indicadores, faturamento diário,
/// produtos mais vendidos, vendas por categoria e por forma de pagamento,
/// com gráficos e exportação para PDF/Excel.
/// </summary>
public class FrmRelatorioVendas : Form
{
    private readonly RelatorioDAO _dao = new();
    private readonly DateTimePicker dtInicio = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly DateTimePicker dtFim = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly FlowLayoutPanel pnlIndicadores = new() { Dock = DockStyle.Top, Height = 84, WrapContents = false };
    private readonly TabControl abas = new() { Dock = DockStyle.Fill, Font = Tema.Fonte, Padding = new Point(14, 6) };
    private readonly List<(string Titulo, DataGridView Grid)> _grids = new();
    private ResumoVendas _resumo = new();

    private readonly (GraficoBarras Grafico, DataGridView Grid) _diario;
    private readonly (GraficoBarras Grafico, DataGridView Grid) _produtos;
    private readonly (GraficoBarras Grafico, DataGridView Grid) _categorias;
    private readonly (GraficoBarras Grafico, DataGridView Grid) _pagamentos;

    public FrmRelatorioVendas()
    {
        Text = "Relatório de Vendas";
        Tema.AplicarForm(this);
        Size = new Size(1250, 760);
        Padding = new Padding(16, 8, 16, 8);

        dtInicio.Value = DateTime.Today.AddDays(-29);
        dtFim.Value = DateTime.Today;

        var btnGerar = Tema.Botao("Gerar relatório", Tema.Primaria, 140, 30);
        var btnExcel = Tema.Botao("Exportar Excel", Tema.Sucesso, 130, 30);
        var btnPdf = Tema.Botao("Exportar PDF", Tema.Perigo, 120, 30);
        var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 62, WrapContents = false };
        filtros.Controls.Add(Campo("De", dtInicio));
        filtros.Controls.Add(Campo("Até", dtFim));
        foreach (var (texto, dias) in new[] { ("Hoje", 0), ("7 dias", 6), ("30 dias", 29), ("90 dias", 89) })
        {
            var b = Tema.Botao(texto, Tema.Neutro, 70, 30);
            b.Margin = new Padding(0, 20, 6, 0);
            b.Click += (_, _) => { dtInicio.Value = DateTime.Today.AddDays(-dias); dtFim.Value = DateTime.Today; Gerar(); };
            filtros.Controls.Add(b);
        }
        foreach (var b in new[] { btnGerar, btnExcel, btnPdf })
        {
            b.Margin = new Padding(10, 20, 0, 0);
            filtros.Controls.Add(b);
        }

        _diario = CriarAba("Faturamento diário", false, true);
        _produtos = CriarAba("Produtos mais vendidos", true, false);
        _categorias = CriarAba("Por categoria", true, true);
        _pagamentos = CriarAba("Por forma de pagamento", true, true);

        Controls.Add(abas);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
        Controls.Add(pnlIndicadores);
        Controls.Add(filtros);
        abas.BringToFront();

        btnGerar.Click += (_, _) => Gerar();
        btnExcel.Click += (_, _) => Exportador.ParaExcel(GridAtual().Grid, $"Relatório - {GridAtual().Titulo}", Periodo());
        btnPdf.Click += (_, _) => Exportador.ParaPdf(GridAtual().Grid, $"Relatório de Vendas - {GridAtual().Titulo}", Periodo(), LinhasResumo());

        Load += (_, _) => Gerar();
    }

    private (string Titulo, DataGridView Grid) GridAtual() => _grids[Math.Max(0, abas.SelectedIndex)];

    private string Periodo() => $"Período: {dtInicio.Value:dd/MM/yyyy} a {dtFim.Value:dd/MM/yyyy}";

    private IEnumerable<string> LinhasResumo() => new[]
    {
        $"Vendas concluídas: {_resumo.QuantidadeVendas}   |   Itens vendidos: {_resumo.ItensVendidos}   |   Canceladas: {_resumo.Canceladas}",
        $"Faturamento bruto: {_resumo.Bruto:C2}   |   Descontos: {_resumo.Descontos:C2}   |   Faturamento líquido: {_resumo.Liquido:C2}   |   Ticket médio: {_resumo.TicketMedio:C2}"
    };

    private static Control Campo(string rotulo, Control controle)
    {
        var painel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 10, 0) };
        painel.Controls.Add(Tema.Rotulo(rotulo));
        controle.Margin = new Padding(0);
        painel.Controls.Add(controle);
        return painel;
    }

    private (GraficoBarras, DataGridView) CriarAba(string titulo, bool horizontal, bool moeda)
    {
        var aba = new TabPage(titulo) { BackColor = Tema.Fundo, Padding = new Padding(8) };
        var grafico = new GraficoBarras { Dock = DockStyle.Fill, Titulo = titulo, Horizontal = horizontal, FormatoMoeda = moeda || !horizontal };
        var grid = new DataGridView { Dock = DockStyle.Fill };
        Tema.EstilizarGrid(grid);
        // grid à esquerda (40%) e gráfico à direita (60%)
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        grid.Margin = new Padding(0, 0, 10, 0);
        grafico.Margin = new Padding(0);
        layout.Controls.Add(grid, 0, 0);
        layout.Controls.Add(grafico, 1, 0);
        aba.Controls.Add(layout);
        abas.TabPages.Add(aba);
        _grids.Add((titulo, grid));
        return (grafico, grid);
    }

    private void AdicionarIndicador(string titulo, string valor, Color cor)
    {
        var card = new Panel { Width = 178, Height = 74, BackColor = Tema.Superficie, Margin = new Padding(0, 0, 10, 0) };
        card.Controls.Add(new Label { Text = valor, Font = new Font("Segoe UI Semibold", 15f), ForeColor = cor, Location = new Point(12, 30), AutoSize = true });
        card.Controls.Add(new Label { Text = titulo, ForeColor = Tema.TextoSuave, Font = Tema.FontePequena, Location = new Point(12, 9), AutoSize = true });
        card.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 4, BackColor = cor });
        pnlIndicadores.Controls.Add(card);
    }

    public void Gerar()
    {
        if (dtFim.Value.Date < dtInicio.Value.Date) { Mensagem.Aviso("Período inválido."); return; }
        Mensagem.Executar(() =>
        {
            DateTime ini = dtInicio.Value, fim = dtFim.Value;
            _resumo = _dao.Resumo(ini, fim);

            pnlIndicadores.SuspendLayout();
            pnlIndicadores.Controls.Clear();
            AdicionarIndicador("Vendas concluídas", _resumo.QuantidadeVendas.ToString(), Tema.Primaria);
            AdicionarIndicador("Itens vendidos", _resumo.ItensVendidos.ToString(), Tema.Info);
            AdicionarIndicador("Faturamento líquido", _resumo.Liquido.ToString("C2"), Tema.Sucesso);
            AdicionarIndicador("Descontos concedidos", _resumo.Descontos.ToString("C2"), Tema.Destaque);
            AdicionarIndicador("Ticket médio", _resumo.TicketMedio.ToString("C2"), Tema.Primaria);
            AdicionarIndicador("Vendas canceladas", _resumo.Canceladas.ToString(), Tema.Perigo);
            pnlIndicadores.ResumeLayout();

            var diario = _dao.VendasPorDia(ini, fim);
            _diario.Grid.DataSource = diario;
            _diario.Grafico.DefinirDados(diario);

            var produtos = _dao.ProdutosMaisVendidos(ini, fim, 15);
            _produtos.Grid.DataSource = produtos;
            _produtos.Grafico.DefinirDados(produtos.Take(10).Select(p => new PontoGrafico(p.Produto, p.Quantidade)));
            _produtos.Grafico.Titulo = "Top 10 - quantidade vendida";

            var categorias = _dao.VendasPorCategoria(ini, fim);
            _categorias.Grid.DataSource = categorias;
            _categorias.Grafico.DefinirDados(categorias);

            var pagamentos = _dao.VendasPorFormaPagamento(ini, fim);
            _pagamentos.Grid.DataSource = pagamentos;
            _pagamentos.Grafico.DefinirDados(pagamentos);
        });
    }
}
