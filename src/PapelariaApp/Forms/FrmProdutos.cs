using System.ComponentModel;
using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// CRUD de produtos com pesquisa, filtro por categoria e cadastro dos
/// fornecedores do produto (relacionamento N:N produto_fornecedor).
/// </summary>
public class FrmProdutos : FrmCadastroBase
{
    private readonly ProdutoDAO _dao = new();
    private readonly BindingList<ProdutoFornecedor> _fornecedores = new();

    private readonly TextBox txtCodigo = new() { MaxLength = 20 };
    private readonly TextBox txtNome = new() { MaxLength = 120 };
    private readonly TextBox txtDescricao = new() { MaxLength = 255 };
    private readonly ComboBox cboCategoria = CampoLista();
    private readonly ComboBox cboUnidade = new() { DropDownStyle = ComboBoxStyle.DropDown, MaxLength = 5 };
    private readonly NumericUpDown numCusto = CampoMoeda();
    private readonly NumericUpDown numVenda = CampoMoeda();
    private readonly Label lblMargem = new() { AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 0, 0, 6) };
    private readonly NumericUpDown numEstoqueInicial = CampoInteiro();
    private readonly NumericUpDown numMinimo = CampoInteiro();
    private readonly TextBox txtLocal = new() { MaxLength = 30 };
    private readonly CheckBox chkAtivo = new() { Text = "Produto ativo", Checked = true };

    // fornecedores (N:N)
    private readonly ComboBox cboFornecedor = CampoLista();
    private readonly TextBox txtCodFornecedor = new() { MaxLength = 30 };
    private readonly NumericUpDown numCustoFornecedor = CampoMoeda();
    private readonly NumericUpDown numPrazo = CampoInteiro(365);
    private readonly DataGridView gridFornecedores = new() { Height = 120 };

    // filtros
    private readonly ComboBox cboFiltroCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, Margin = new Padding(8, 4, 0, 0) };
    private readonly CheckBox chkSomenteAtivos = new() { Text = "Somente ativos", AutoSize = true, Checked = true, Margin = new Padding(8, 8, 0, 0) };

    public FrmProdutos() : base("Produtos")
    {
        pnlEdicao.Width = 450;
        txtPesquisa.PlaceholderText = "Nome ou código de barras";

        // filtro por categoria
        var categorias = new CategoriaDAO().Listar();
        cboFiltroCategoria.DisplayMember = "Nome";
        cboFiltroCategoria.ValueMember = "Id";
        cboFiltroCategoria.DataSource = new[] { new Categoria { Id = 0, Nome = "Todas as categorias" } }.Concat(categorias).ToList();
        pnlPesquisa.Controls.Add(cboFiltroCategoria);
        pnlPesquisa.Controls.Add(chkSomenteAtivos);
        cboFiltroCategoria.SelectedIndexChanged += (_, _) => Recarregar();
        chkSomenteAtivos.CheckedChanged += (_, _) => Recarregar();

        cboCategoria.DisplayMember = "Nome";
        cboCategoria.ValueMember = "Id";
        cboCategoria.DataSource = categorias.Where(c => c.Ativo).ToList();
        cboUnidade.Items.AddRange(new object[] { "UN", "CX", "PCT", "RESMA", "KIT" });

        AddLinha(("Código de barras *", txtCodigo, 170), ("Unidade *", cboUnidade, 80), ("Categoria *", cboCategoria, 120));
        AddCampo("Nome *", txtNome);
        AddCampo("Descrição", txtDescricao);
        AddLinha(("Preço de custo", numCusto, 120), ("Preço de venda *", numVenda, 120), ("Estoque inicial", numEstoqueInicial, 120));
        pnlCampos.Controls.Add(lblMargem);
        AddLinha(("Estoque mínimo", numMinimo, 120), ("Localização", txtLocal, 120));
        AddCampo("", chkAtivo);

        // ---- seção de fornecedores (N:N) ----
        var titulo = new Label { Text = "Fornecedores do produto", Font = Tema.FonteNegrito, ForeColor = Tema.Primaria, AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
        pnlCampos.Controls.Add(titulo);
        cboFornecedor.DisplayMember = "NomeExibicao";
        cboFornecedor.ValueMember = "Id";
        cboFornecedor.DataSource = new FornecedorDAO().Listar(somenteAtivos: true);
        AddLinha(("Fornecedor", cboFornecedor, 170), ("Cód. fornecedor", txtCodFornecedor, 105), ("Prazo (dias)", numPrazo, 80));
        var btnAddForn = Tema.Botao("Adicionar", Tema.Info, 95, 28);
        var btnRemForn = Tema.Botao("Remover", Tema.Neutro, 95, 28);
        var linhaBotoes = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
        var pnlCusto = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
        pnlCusto.Controls.Add(Tema.Rotulo("Custo no fornecedor"));
        numCustoFornecedor.Width = 170;
        pnlCusto.Controls.Add(numCustoFornecedor);
        btnAddForn.Margin = new Padding(0, 20, 8, 0);
        btnRemForn.Margin = new Padding(0, 20, 0, 0);
        linhaBotoes.Controls.AddRange(new Control[] { pnlCusto, btnAddForn, btnRemForn });
        pnlCampos.Controls.Add(linhaBotoes);

        Tema.EstilizarGrid(gridFornecedores);
        gridFornecedores.Width = LarguraCampo;
        gridFornecedores.DataSource = _fornecedores;
        pnlCampos.Controls.Add(gridFornecedores);

        btnAddForn.Click += (_, _) => AdicionarFornecedor();
        btnRemForn.Click += (_, _) =>
        {
            if (gridFornecedores.CurrentRow?.DataBoundItem is ProdutoFornecedor pf) _fornecedores.Remove(pf);
        };
        numCusto.ValueChanged += (_, _) => AtualizarMargem();
        numVenda.ValueChanged += (_, _) => AtualizarMargem();

        // destaca em vermelho produtos com estoque baixo
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].DataBoundItem is Produto { EstoqueBaixo: true })
                e.CellStyle!.BackColor = Tema.LinhaAlerta;
        };
    }

    private void AtualizarMargem()
    {
        if (numVenda.Value == 0) { lblMargem.Text = ""; return; }
        var margem = (numVenda.Value - numCusto.Value) / numVenda.Value * 100;
        lblMargem.Text = $"Margem de lucro: {margem:N1}%";
        lblMargem.ForeColor = margem < 0 ? Tema.Perigo : Tema.TextoSuave;
    }

    private void AdicionarFornecedor()
    {
        if (cboFornecedor.SelectedItem is not Fornecedor f) return;
        var existente = _fornecedores.FirstOrDefault(x => x.IdFornecedor == f.Id);
        if (existente != null) _fornecedores.Remove(existente);
        _fornecedores.Add(new ProdutoFornecedor
        {
            IdFornecedor = f.Id,
            Fornecedor = f.NomeExibicao,
            CodigoFornecedor = Validacao.Opcional(txtCodFornecedor),
            PrecoCusto = numCustoFornecedor.Value > 0 ? numCustoFornecedor.Value : numCusto.Value,
            PrazoEntregaDias = (int)numPrazo.Value
        });
        txtCodFornecedor.Clear();
        numCustoFornecedor.Value = 0;
    }

    protected override void CarregarDados(string filtro)
    {
        int? categoria = cboFiltroCategoria.SelectedValue is int id && id > 0 ? id : null;
        grid.DataSource = _dao.Listar(filtro, categoria, chkSomenteAtivos.Checked);
        // colunas secundárias ocultas no grid (continuam visíveis no painel de edição)
        foreach (var col in new[] { "Localizacao", "Unidade", "PrecoCusto" })
            if (grid.Columns[col] is { } c) c.Visible = false;
    }

    protected override void ExibirRegistro(object item)
    {
        // recarrega do banco para obter descrição e fornecedores
        var p = _dao.ObterPorId(((Produto)item).Id) ?? (Produto)item;
        txtCodigo.Text = p.CodigoBarras;
        txtNome.Text = p.Nome;
        txtDescricao.Text = p.Descricao;
        cboCategoria.SelectedValue = p.IdCategoria;
        cboUnidade.Text = p.Unidade;
        numCusto.Value = p.PrecoCusto;
        numVenda.Value = p.PrecoVenda;
        numMinimo.Value = p.EstoqueMinimo;
        txtLocal.Text = p.Localizacao;
        chkAtivo.Checked = p.Ativo;
        numEstoqueInicial.Value = p.Quantidade;
        numEstoqueInicial.Enabled = false; // saldo só muda por movimentação de estoque
        _fornecedores.Clear();
        foreach (var pf in p.Fornecedores) _fornecedores.Add(pf);
    }

    protected override void LimparCampos()
    {
        txtCodigo.Clear();
        txtNome.Clear();
        txtDescricao.Clear();
        txtLocal.Clear();
        cboUnidade.Text = "UN";
        if (cboCategoria.Items.Count > 0) cboCategoria.SelectedIndex = 0;
        numCusto.Value = numVenda.Value = numMinimo.Value = numEstoqueInicial.Value = 0;
        numMinimo.Value = 5;
        numEstoqueInicial.Enabled = true;
        chkAtivo.Checked = true;
        _fornecedores.Clear();
        txtCodigo.Focus();
    }

    protected override void SalvarRegistro()
    {
        var codigo = Validacao.Obrigatorio(txtCodigo, "Código de barras");
        var nome = Validacao.Obrigatorio(txtNome, "Nome");
        var unidade = Validacao.Obrigatorio(cboUnidade, "Unidade").ToUpperInvariant();
        var idCategoria = Validacao.SelecionadoObrigatorio(cboCategoria, "Categoria");
        if (numVenda.Value <= 0)
            throw new ValidacaoException("Informe o preço de venda.", numVenda);
        if (numVenda.Value < numCusto.Value &&
            !Mensagem.Confirmar("O preço de venda está abaixo do custo. Deseja continuar?"))
            throw new ValidacaoException("Revise os preços do produto.", numVenda);

        var produto = new Produto
        {
            Id = IdAtual ?? 0,
            CodigoBarras = codigo,
            Nome = nome,
            Descricao = Validacao.Opcional(txtDescricao),
            IdCategoria = idCategoria,
            Unidade = unidade,
            PrecoCusto = numCusto.Value,
            PrecoVenda = numVenda.Value,
            EstoqueMinimo = (int)numMinimo.Value,
            Localizacao = Validacao.Opcional(txtLocal),
            Ativo = chkAtivo.Checked,
            Fornecedores = _fornecedores.ToList()
        };

        if (IdAtual == null) _dao.Inserir(produto, (int)numEstoqueInicial.Value);
        else _dao.Atualizar(produto);
    }

    protected override bool ExcluirRegistro(int id) => _dao.Excluir(id);
}
