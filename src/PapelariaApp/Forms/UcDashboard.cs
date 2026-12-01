using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Painel inicial (dashboard): indicadores de vendas e estoque, gráfico de
/// faturamento dos últimos 14 dias, produtos mais vendidos e alertas de
/// estoque baixo.
/// </summary>
public class UcDashboard : UserControl
{
    private readonly TableLayoutPanel cards = new() { Dock = DockStyle.Top, Height = 104, ColumnCount = 4, RowCount = 1 };
    private readonly GraficoBarras graficoDias = new() { Dock = DockStyle.Fill, Titulo = "Faturamento - últimos 14 dias" };
    private readonly GraficoBarras graficoTop = new() { Dock = DockStyle.Fill, Titulo = "Top 5 produtos (30 dias) - qtd.", Horizontal = true, FormatoMoeda = false, CorBarra = Tema.Info };
    private readonly DataGridView gridEstoque = new() { Dock = DockStyle.Fill };
    private readonly DataGridView gridUltimas = new() { Dock = DockStyle.Fill };

    /// <summary>Disparado ao clicar no card de estoque baixo.</summary>
    public event EventHandler? AbrirEstoqueBaixo;

    public UcDashboard()
    {
        Dock = DockStyle.Fill;
        BackColor = Tema.Fundo;
        Font = Tema.Fonte;

        for (int i = 0; i < 4; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        var graficos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        graficos.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        graficos.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        graficoDias.Margin = graficoTop.Margin = new Padding(0, 0, 10, 10);
        graficos.Controls.Add(graficoDias, 0, 0);
        graficos.Controls.Add(graficoTop, 1, 0);
        graficos.Controls.Add(Secao("Produtos com estoque baixo", gridEstoque), 0, 1);
        graficos.Controls.Add(Secao("Últimas vendas", gridUltimas), 1, 1);

        Tema.EstilizarGrid(gridEstoque);
        Tema.EstilizarGrid(gridUltimas);
        gridEstoque.CellFormatting += (_, e) => { if (e.RowIndex >= 0) e.CellStyle!.ForeColor = Tema.Perigo; };

        Controls.Add(graficos);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6 });
        Controls.Add(cards);
        graficos.BringToFront();
    }

    private static Control Secao(string titulo, Control conteudo)
    {
        var painel = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie, Padding = new Padding(10, 6, 10, 10), Margin = new Padding(0, 0, 10, 0) };
        painel.Controls.Add(conteudo);
        painel.Controls.Add(new Label { Text = titulo, Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI Semibold", 10.5f) });
        return painel;
    }

    private Control Card(string titulo, string valor, string detalhe, Color cor, EventHandler? clique = null)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie, Margin = new Padding(0, 0, 10, 0) };
        var lblTitulo = new Label { Text = titulo.ToUpperInvariant(), Font = Tema.FontePequena, ForeColor = Tema.TextoSuave, Location = new Point(18, 12), AutoSize = true };
        var lblValor = new Label { Text = valor, Font = Tema.FonteGrande, ForeColor = cor, Location = new Point(16, 32), AutoSize = true };
        var lblDetalhe = new Label { Text = detalhe, Font = Tema.FontePequena, ForeColor = Tema.TextoSuave, Location = new Point(18, 74), AutoSize = true };
        card.Controls.AddRange(new Control[] { lblTitulo, lblValor, lblDetalhe });
        card.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 5, BackColor = cor });
        if (clique != null)
        {
            card.Cursor = Cursors.Hand;
            foreach (Control c in card.Controls) c.Click += clique;
            card.Click += clique;
        }
        return card;
    }

    /// <summary>Recarrega todos os indicadores do banco.</summary>
    public void Atualizar()
    {
        Mensagem.Executar(() =>
        {
            var rel = new RelatorioDAO();
            var ind = rel.ObterIndicadores();

            cards.SuspendLayout();
            cards.Controls.Clear();
            cards.Controls.Add(Card("Vendas hoje", ind.FaturamentoHoje.ToString("C2"), $"{ind.VendasHoje} venda(s) concluída(s)", Tema.Sucesso), 0, 0);
            cards.Controls.Add(Card("Faturamento 30 dias", ind.FaturamentoMes.ToString("C2"), $"{ind.VendasMes} vendas | ticket médio {ind.TicketMedioMes:C2}", Tema.Primaria), 1, 0);
            cards.Controls.Add(Card("Estoque baixo", ind.ProdutosEstoqueBaixo.ToString(), $"de {ind.TotalProdutos} produtos ativos - clique para ver",
                                    ind.ProdutosEstoqueBaixo > 0 ? Tema.Perigo : Tema.Sucesso, (_, _) => AbrirEstoqueBaixo?.Invoke(this, EventArgs.Empty)), 2, 0);
            cards.Controls.Add(Card("Clientes ativos", ind.TotalClientes.ToString(), $"{ind.PedidosAbertos} pedido(s) de compra em aberto", Tema.Destaque), 3, 0);
            cards.ResumeLayout();

            graficoDias.DefinirDados(rel.VendasPorDia(DateTime.Today.AddDays(-13), DateTime.Today));
            graficoTop.DefinirDados(rel.ProdutosMaisVendidos(DateTime.Today.AddDays(-29), DateTime.Today, 5)
                                       .Select(p => new PontoGrafico(p.Produto, p.Quantidade)));

            gridEstoque.DataSource = new ProdutoDAO().Listar(somenteAtivos: true, somenteEstoqueBaixo: true)
                .Select(p => new { Produto = p.Nome, p.Categoria, Estoque = p.Quantidade, Minimo = p.EstoqueMinimo })
                .ToList();
            gridUltimas.DataSource = new VendaDAO().Listar(DateTime.Today.AddDays(-30), DateTime.Today, status: "CONCLUIDA")
                .Take(8)
                .Select(v => new { Nº = v.Id, Data = v.Data.ToString("dd/MM HH:mm"), v.Cliente, v.Total })
                .ToList();
            gridEstoque.ClearSelection();
            gridUltimas.ClearSelection();
        });
    }
}
