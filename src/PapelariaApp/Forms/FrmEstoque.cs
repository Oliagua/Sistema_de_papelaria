using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Controle de estoque: consulta de saldos (com filtro de estoque baixo e
/// por categoria), movimentações manuais de entrada/saída e histórico.
/// </summary>
public class FrmEstoque : Form
{
    private readonly ProdutoDAO _produtoDao = new();
    private readonly EstoqueDAO _estoqueDao = new();

    private readonly TextBox txtPesquisa = new() { Width = 230, PlaceholderText = "Nome ou código de barras" };
    private readonly ComboBox cboCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private readonly CheckBox chkBaixo = new() { Text = "Somente estoque baixo", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };
    private readonly DataGridView gridProdutos = new() { Dock = DockStyle.Fill };
    private readonly DataGridView gridMovimentos = new() { Dock = DockStyle.Fill };
    private readonly Label lblProduto = new() { Dock = DockStyle.Top, Height = 48, Font = Tema.FonteSubtitulo, ForeColor = Tema.Primaria };
    private readonly Label lblSaldo = new() { Dock = DockStyle.Top, Height = 30, Font = Tema.FonteNegrito };
    private readonly RadioButton rbEntrada = new() { Text = "Entrada", Checked = true, AutoSize = true };
    private readonly RadioButton rbSaida = new() { Text = "Saída", AutoSize = true };
    private readonly NumericUpDown numQtd = new() { Minimum = 1, Maximum = 100000, Value = 1, Width = 120 };
    private readonly ComboBox cboMotivo = new() { Width = 300 };
    private readonly NumericUpDown numMinimo = new() { Maximum = 100000, Width = 120 };
    private readonly TextBox txtLocal = new() { Width = 160, MaxLength = 30 };
    private readonly Label lblResumo = new() { Dock = DockStyle.Bottom, Height = 26, ForeColor = Tema.TextoSuave };
    private readonly Panel pnlAcoes;
    private Produto? _selecionado;

    public FrmEstoque()
    {
        Text = "Controle de Estoque";
        Tema.AplicarForm(this);
        Size = new Size(1250, 760);
        Padding = new Padding(16, 8, 16, 8);

        // ---- filtros ----
        var btnPesquisar = Tema.Botao("Pesquisar", Tema.Primaria, 100, 30);
        var btnExcel = Tema.Botao("Excel", Tema.Sucesso, 70, 30);
        var btnPdf = Tema.Botao("PDF", Tema.Perigo, 60, 30);
        var filtros = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 0), WrapContents = false };
        txtPesquisa.Margin = cboCategoria.Margin = new Padding(0, 3, 8, 0);
        filtros.Controls.AddRange(new Control[] { txtPesquisa, cboCategoria, btnPesquisar, chkBaixo, btnExcel, btnPdf });
        chkBaixo.Margin = new Padding(0, 8, 12, 0);

        // ---- painel de ações (direita) ----
        pnlAcoes = new Panel { Dock = DockStyle.Right, Width = 360, BackColor = Tema.Superficie, Padding = new Padding(16, 12, 16, 12) };
        var corpo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };

        var tituloMov = new Label { Text = "Movimentação manual", Font = Tema.FonteNegrito, AutoSize = true, Margin = new Padding(0, 6, 0, 4) };
        var tipos = new FlowLayoutPanel { AutoSize = true };
        tipos.Controls.AddRange(new Control[] { rbEntrada, rbSaida });
        cboMotivo.Items.AddRange(new object[]
        {
            "Ajuste de inventário", "Compra avulsa", "Devolução de cliente", "Perda / avaria", "Uso interno", "Transferência"
        });
        cboMotivo.SelectedIndex = 0;
        var btnMovimentar = Tema.Botao("Registrar movimentação", Tema.Sucesso, 300);
        btnMovimentar.Margin = new Padding(0, 10, 0, 10);

        var tituloPar = new Label { Text = "Parâmetros do estoque", Font = Tema.FonteNegrito, AutoSize = true, Margin = new Padding(0, 12, 0, 4) };
        var btnParametros = Tema.Botao("Salvar parâmetros", Tema.Info, 300);
        btnParametros.Margin = new Padding(0, 10, 0, 0);

        corpo.Controls.AddRange(new Control[]
        {
            tituloMov, tipos,
            Tema.Rotulo("Quantidade"), numQtd,
            Tema.Rotulo("Motivo *"), cboMotivo,
            btnMovimentar,
            tituloPar,
            Tema.Rotulo("Estoque mínimo"), numMinimo,
            Tema.Rotulo("Localização"), txtLocal,
            btnParametros
        });
        pnlAcoes.Controls.Add(corpo);
        pnlAcoes.Controls.Add(lblSaldo);
        pnlAcoes.Controls.Add(lblProduto);

        // ---- grids (produtos em cima, histórico embaixo) ----
        Tema.EstilizarGrid(gridProdutos);
        Tema.EstilizarGrid(gridMovimentos);
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 330, BackColor = Tema.Fundo };
        var lblHist = new Label { Text = "Histórico de movimentações do produto (últimos 90 dias)", Dock = DockStyle.Top, Height = 28, Font = Tema.FonteNegrito, TextAlign = ContentAlignment.BottomLeft };
        split.Panel1.Controls.Add(gridProdutos);
        split.Panel2.Controls.Add(gridMovimentos);
        split.Panel2.Controls.Add(lblHist);

        Controls.Add(split);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = 12 });
        Controls.Add(pnlAcoes);
        Controls.Add(lblResumo);
        Controls.Add(filtros);
        split.BringToFront();

        // ---- eventos ----
        btnPesquisar.Click += (_, _) => Carregar();
        txtPesquisa.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { Carregar(); e.SuppressKeyPress = true; } };
        chkBaixo.CheckedChanged += (_, _) => Carregar();
        cboCategoria.SelectedIndexChanged += (_, _) => Carregar();
        btnExcel.Click += (_, _) => Exportador.ParaExcel(gridProdutos, "Posição de Estoque");
        btnPdf.Click += (_, _) => Exportador.ParaPdf(gridProdutos, chkBaixo.Checked ? "Produtos com Estoque Baixo" : "Posição de Estoque");
        gridProdutos.SelectionChanged += (_, _) => SelecionarProduto();
        btnMovimentar.Click += (_, _) => Movimentar();
        btnParametros.Click += (_, _) => SalvarParametros();
        gridProdutos.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && gridProdutos.Rows[e.RowIndex].DataBoundItem is Produto { EstoqueBaixo: true })
            {
                e.CellStyle!.BackColor = Tema.LinhaAlerta;
                e.CellStyle.ForeColor = Tema.Perigo;
            }
        };
        gridMovimentos.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && gridMovimentos.Rows[e.RowIndex].DataBoundItem is MovimentacaoEstoque m)
                e.CellStyle!.ForeColor = m.Tipo == "ENTRADA" ? Tema.Sucesso : Tema.Perigo;
        };

        // apenas quem pode cadastrar produtos movimenta o estoque manualmente
        corpo.Enabled = Sessao.Pode(Permissao.Produtos);

        Load += (_, _) =>
        {
            Mensagem.Executar(() =>
            {
                cboCategoria.DisplayMember = "Nome";
                cboCategoria.ValueMember = "Id";
                cboCategoria.DataSource = new[] { new Categoria { Id = 0, Nome = "Todas as categorias" } }
                                          .Concat(new CategoriaDAO().Listar()).ToList();
            });
            Carregar();
        };
    }

    /// <summary>Permite abrir a tela já filtrando o estoque baixo (atalho do dashboard).</summary>
    public void MostrarSomenteEstoqueBaixo() => chkBaixo.Checked = true;

    private void Carregar()
    {
        Mensagem.Executar(() =>
        {
            int? categoria = cboCategoria.SelectedValue is int id && id > 0 ? id : null;
            var lista = _produtoDao.Listar(txtPesquisa.Text, categoria, somenteAtivos: true, somenteEstoqueBaixo: chkBaixo.Checked);
            gridProdutos.DataSource = lista;
            foreach (var col in new[] { "PrecoCusto", "Ativo", "Unidade" })
                if (gridProdutos.Columns[col] is { } c) c.Visible = false;
            lblResumo.Text = $"{lista.Count} produto(s) | {lista.Count(p => p.EstoqueBaixo)} com estoque baixo | " +
                             $"Valor em estoque (custo): {lista.Sum(p => p.Quantidade * p.PrecoCusto):C2}";
        });
        gridProdutos.ClearSelection();
        _selecionado = null;
        lblProduto.Text = "Selecione um produto";
        lblSaldo.Text = "";
        gridMovimentos.DataSource = null;
    }

    private void SelecionarProduto()
    {
        if (gridProdutos.CurrentRow is not { Selected: true, DataBoundItem: Produto p }) return;
        _selecionado = p;
        lblProduto.Text = p.Nome;
        lblSaldo.Text = $"Saldo atual: {p.Quantidade} {p.Unidade}   |   Mínimo: {p.EstoqueMinimo}";
        lblSaldo.ForeColor = p.EstoqueBaixo ? Tema.Perigo : Tema.Sucesso;
        numMinimo.Value = p.EstoqueMinimo;
        txtLocal.Text = p.Localizacao;
        Mensagem.Executar(() =>
            gridMovimentos.DataSource = _estoqueDao.ListarMovimentacoes(p.Id, DateTime.Today.AddDays(-90), DateTime.Today));
        if (gridMovimentos.Columns["Produto"] is { } col) col.Visible = false;
    }

    private void Movimentar()
    {
        if (_selecionado == null) { Mensagem.Aviso("Selecione um produto na lista."); return; }
        var tipo = rbEntrada.Checked ? TipoMovimentacao.ENTRADA : TipoMovimentacao.SAIDA;
        int qtd = (int)numQtd.Value;
        int idSelecionado = _selecionado.Id;

        var ok = Mensagem.Executar(() =>
        {
            var motivo = Validacao.Obrigatorio(cboMotivo, "Motivo");
            if (!Mensagem.Confirmar($"Confirmar {tipo} de {qtd} unidade(s) de \"{_selecionado.Nome}\"?")) throw new OperationCanceledException();
            _estoqueDao.Movimentar(idSelecionado, tipo, qtd, motivo);
        });
        if (ok)
        {
            Mensagem.Info("Movimentação registrada com sucesso.");
            Carregar();
            ReselecionarProduto(idSelecionado);
        }
    }

    private void SalvarParametros()
    {
        if (_selecionado == null) { Mensagem.Aviso("Selecione um produto na lista."); return; }
        int id = _selecionado.Id;
        if (Mensagem.Executar(() => _estoqueDao.AtualizarParametros(id, (int)numMinimo.Value, Validacao.Opcional(txtLocal))))
        {
            Mensagem.Info("Parâmetros atualizados.");
            Carregar();
            ReselecionarProduto(id);
        }
    }

    private void ReselecionarProduto(int id)
    {
        foreach (DataGridViewRow row in gridProdutos.Rows)
        {
            if (row.DataBoundItem is Produto p && p.Id == id)
            {
                row.Selected = true;
                gridProdutos.CurrentCell = row.Cells[gridProdutos.Columns.GetFirstColumn(DataGridViewElementStates.Visible)!.Index];
                SelecionarProduto();
                return;
            }
        }
    }
}
