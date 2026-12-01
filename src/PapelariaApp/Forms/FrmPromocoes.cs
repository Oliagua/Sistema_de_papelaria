using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// CRUD de promoções. Cada promoção possui um percentual de desconto, um
/// período de vigência e uma lista de produtos (N:N promocao_produto).
/// O desconto é aplicado automaticamente no PDV durante a vigência.
/// </summary>
public class FrmPromocoes : FrmCadastroBase
{
    private readonly PromocaoDAO _dao = new();
    private List<Produto> _produtos = new();

    private readonly TextBox txtNome = new() { MaxLength = 80 };
    private readonly TextBox txtDescricao = new() { MaxLength = 255 };
    private readonly NumericUpDown numPercentual = new() { DecimalPlaces = 2, Minimum = 0, Maximum = 90, TextAlign = HorizontalAlignment.Right };
    private readonly DateTimePicker dtInicio = new() { Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker dtFim = new() { Format = DateTimePickerFormat.Short };
    private readonly CheckBox chkAtivo = new() { Text = "Promoção ativa", Checked = true };
    private readonly TextBox txtFiltroProduto = new() { PlaceholderText = "Filtrar produtos..." };
    private readonly CheckedListBox lstProdutos = new() { Height = 220, CheckOnClick = true };
    private readonly HashSet<int> _selecionados = new();
    private bool _atualizandoLista;

    public FrmPromocoes() : base("Promoções")
    {
        pnlEdicao.Width = 430;
        AddCampo("Nome *", txtNome);
        AddCampo("Descrição", txtDescricao);
        AddLinha(("Desconto (%) *", numPercentual, 110), ("Início *", dtInicio, 110), ("Fim *", dtFim, 110));
        AddCampo("", chkAtivo);
        AddCampo("Produtos participantes *", txtFiltroProduto);
        AddCampo("", lstProdutos);
        lstProdutos.DisplayMember = "Descritivo";

        txtFiltroProduto.TextChanged += (_, _) => PreencherListaProdutos();
        lstProdutos.ItemCheck += (_, e) =>
        {
            if (_atualizandoLista) return;
            var produto = (Produto)lstProdutos.Items[e.Index];
            if (e.NewValue == CheckState.Checked) _selecionados.Add(produto.Id);
            else _selecionados.Remove(produto.Id);
        };

        Load += (_, _) => Mensagem.Executar(() =>
        {
            _produtos = new ProdutoDAO().Listar(somenteAtivos: true);
            PreencherListaProdutos();
        });
    }

    /// <summary>Preenche a lista mantendo as seleções mesmo com filtro aplicado.</summary>
    private void PreencherListaProdutos()
    {
        _atualizandoLista = true;
        lstProdutos.BeginUpdate();
        lstProdutos.Items.Clear();
        var filtro = txtFiltroProduto.Text.Trim();
        foreach (var p in _produtos.Where(p => filtro.Length == 0 || p.Descritivo.Contains(filtro, StringComparison.OrdinalIgnoreCase)))
            lstProdutos.Items.Add(p, _selecionados.Contains(p.Id));
        lstProdutos.EndUpdate();
        _atualizandoLista = false;
    }

    protected override void CarregarDados(string filtro) => grid.DataSource = _dao.Listar(filtro);

    protected override void ExibirRegistro(object item)
    {
        var p = (Promocao)item;
        txtNome.Text = p.Nome;
        txtDescricao.Text = p.Descricao;
        numPercentual.Value = p.PercentualDesconto;
        dtInicio.Value = p.DataInicio;
        dtFim.Value = p.DataFim;
        chkAtivo.Checked = p.Ativo;
        _selecionados.Clear();
        foreach (var id in _dao.ListarIdsProdutos(p.Id)) _selecionados.Add(id);
        txtFiltroProduto.Clear();
        PreencherListaProdutos();
    }

    protected override void LimparCampos()
    {
        txtNome.Clear();
        txtDescricao.Clear();
        numPercentual.Value = 10;
        dtInicio.Value = DateTime.Today;
        dtFim.Value = DateTime.Today.AddDays(7);
        chkAtivo.Checked = true;
        _selecionados.Clear();
        txtFiltroProduto.Clear();
        PreencherListaProdutos();
        txtNome.Focus();
    }

    protected override void SalvarRegistro()
    {
        var nome = Validacao.Obrigatorio(txtNome, "Nome");
        if (numPercentual.Value <= 0)
            throw new ValidacaoException("Informe um percentual de desconto maior que zero.", numPercentual);
        if (dtFim.Value.Date < dtInicio.Value.Date)
            throw new ValidacaoException("A data final deve ser igual ou posterior à data inicial.", dtFim);
        if (_selecionados.Count == 0)
            throw new ValidacaoException("Selecione ao menos um produto para a promoção.", lstProdutos);

        var promocao = new Promocao
        {
            Id = IdAtual ?? 0,
            Nome = nome,
            Descricao = Validacao.Opcional(txtDescricao),
            PercentualDesconto = numPercentual.Value,
            DataInicio = dtInicio.Value.Date,
            DataFim = dtFim.Value.Date,
            Ativo = chkAtivo.Checked,
            IdsProdutos = _selecionados.ToList()
        };
        if (IdAtual == null) _dao.Inserir(promocao);
        else _dao.Atualizar(promocao);
    }

    protected override bool ExcluirRegistro(int id)
    {
        _dao.Excluir(id);
        return true;
    }
}
