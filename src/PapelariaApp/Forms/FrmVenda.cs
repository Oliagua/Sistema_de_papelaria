using System.ComponentModel;
using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Ponto de venda (PDV). Permite adicionar produtos por código de barras ou
/// pesquisa, aplica promoções vigentes automaticamente, calcula os totais em
/// tempo real e finaliza a venda (gravação transacional com baixa de estoque).
/// </summary>
public class FrmVenda : Form
{
    private readonly VendaDAO _vendaDao = new();
    private readonly ProdutoDAO _produtoDao = new();
    private readonly BindingList<ItemVenda> _itens = new();
    private List<Produto> _produtos = new();

    private readonly ComboBox cboCliente = new() { Width = 250 };
    private readonly ComboBox cboPagamento = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly TextBox txtCodigo = new() { Width = 140, PlaceholderText = "Código de barras" };
    private readonly ComboBox cboProduto = new() { Width = 290 };
    private readonly NumericUpDown numQtd = new() { Minimum = 1, Maximum = 10000, Value = 1, Width = 70 };
    private readonly Label lblInfoProduto = new() { AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 4, 0, 0) };
    private readonly DataGridView gridItens = new() { Dock = DockStyle.Fill };
    private readonly Label lblSubtotal = ValorTotalizador();
    private readonly Label lblDescPromo = ValorTotalizador();
    private readonly NumericUpDown numDesconto = new() { DecimalPlaces = 2, Maximum = 100000, Width = 150, TextAlign = HorizontalAlignment.Right, Font = Tema.FonteSubtitulo };
    private readonly Label lblTotal = new() { Text = "R$ 0,00", Font = new Font("Segoe UI Semibold", 26f), ForeColor = Tema.Primaria, AutoSize = true };
    private readonly NumericUpDown numRecebido = new() { DecimalPlaces = 2, Maximum = 100000, Width = 150, TextAlign = HorizontalAlignment.Right, Font = Tema.FonteSubtitulo };
    private readonly Label lblTroco = ValorTotalizador();
    private readonly TextBox txtObs = new() { Width = 220, MaxLength = 255 };

    private static Label ValorTotalizador() => new() { AutoSize = true, Font = Tema.FonteSubtitulo, Margin = new Padding(0, 0, 0, 6) };

    public FrmVenda()
    {
        Text = "Ponto de Venda";
        Tema.AplicarForm(this);
        Size = new Size(1250, 760);
        Padding = new Padding(16, 8, 16, 8);
        KeyPreview = true;

        // ---- cabeçalho: cliente e pagamento ----
        var cab = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 62, WrapContents = false };
        cab.Controls.Add(Campo("Cliente (F3)", cboCliente));
        cab.Controls.Add(Campo("Forma de pagamento", cboPagamento));
        cab.Controls.Add(Campo("Observação", txtObs));
        cboCliente.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        cboCliente.AutoCompleteSource = AutoCompleteSource.ListItems;

        // ---- entrada de produtos ----
        var entrada = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Tema.Superficie, Padding = new Padding(12, 8, 12, 4) };
        var linhaEntrada = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, WrapContents = false };
        var btnAdicionar = Tema.Botao("Adicionar (F4)", Tema.Info, 130, 30);
        btnAdicionar.Margin = new Padding(0, 20, 8, 0);
        var btnRemover = Tema.Botao("Remover item selecionado (Del)", Tema.Neutro, 240, 30);
        linhaEntrada.Controls.Add(Campo("Código de barras (Enter)", txtCodigo));
        linhaEntrada.Controls.Add(Campo("Produto (F2 - pesquisar por nome)", cboProduto));
        linhaEntrada.Controls.Add(Campo("Qtd.", numQtd));
        linhaEntrada.Controls.Add(btnAdicionar);
        var rodapeItens = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 6, 0, 0) };
        rodapeItens.Controls.Add(btnRemover);
        lblInfoProduto.Dock = DockStyle.Top;
        entrada.Controls.Add(lblInfoProduto);
        entrada.Controls.Add(linhaEntrada);
        cboProduto.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        cboProduto.AutoCompleteSource = AutoCompleteSource.ListItems;
        cboProduto.DisplayMember = "Descritivo";

        // ---- painel de totais ----
        var totais = new Panel { Dock = DockStyle.Right, Width = 330, BackColor = Tema.Superficie, Padding = new Padding(20, 16, 20, 16) };
        var corpoTotais = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        var btnFinalizar = Tema.Botao("FINALIZAR VENDA (F10)", Tema.Sucesso, 290, 52);
        var btnCancelar = Tema.Botao("Cancelar venda (Esc)", Tema.Perigo, 290, 38);
        btnFinalizar.Font = Tema.FonteSubtitulo;
        btnFinalizar.Margin = new Padding(0, 16, 0, 8);
        corpoTotais.Controls.AddRange(new Control[]
        {
            new Label { Text = "Resumo da venda", Font = Tema.FonteSubtitulo, ForeColor = Tema.Primaria, AutoSize = true, Margin = new Padding(0, 0, 0, 12) },
            Tema.Rotulo("Subtotal"), lblSubtotal,
            Tema.Rotulo("Descontos de promoções"), lblDescPromo,
            Tema.Rotulo("Desconto adicional (R$)"), numDesconto,
            Tema.Rotulo("TOTAL A PAGAR"), lblTotal,
            Tema.Rotulo("Valor recebido (R$)"), numRecebido,
            Tema.Rotulo("Troco"), lblTroco,
            btnFinalizar, btnCancelar
        });
        totais.Controls.Add(corpoTotais);

        Tema.EstilizarGrid(gridItens);
        gridItens.DataSource = _itens;

        Controls.Add(gridItens);
        Controls.Add(rodapeItens);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10 });
        Controls.Add(entrada);
        Controls.Add(cab);
        Controls.Add(new Panel { Dock = DockStyle.Right, Width = 12 });
        Controls.Add(totais);
        gridItens.BringToFront();

        // ---- eventos ----
        txtCodigo.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            AdicionarPorCodigo(txtCodigo.Text, (int)numQtd.Value);
        };
        cboProduto.SelectedIndexChanged += (_, _) => MostrarInfoProduto();
        cboProduto.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AdicionarSelecionado(); } };
        btnAdicionar.Click += (_, _) => AdicionarSelecionado();
        btnRemover.Click += (_, _) => RemoverItem();
        numDesconto.ValueChanged += (_, _) => AtualizarTotais();
        numRecebido.ValueChanged += (_, _) => AtualizarTotais();
        btnFinalizar.Click += (_, _) => Finalizar();
        btnCancelar.Click += (_, _) => { if (_itens.Count == 0 || Mensagem.Confirmar("Descartar os itens desta venda?")) NovaVenda(); };
        _itens.ListChanged += (_, _) => AtualizarTotais();
        KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.F2: cboProduto.Focus(); cboProduto.DroppedDown = true; break;
                case Keys.F3: cboCliente.Focus(); break;
                case Keys.F4: AdicionarSelecionado(); break;
                case Keys.F10: Finalizar(); break;
                case Keys.Delete when gridItens.Focused: RemoverItem(); break;
                case Keys.Escape: btnCancelar.PerformClick(); break;
                default: return;
            }
            e.Handled = true;
        };

        Load += (_, _) => { CarregarListas(); NovaVenda(); };
    }

    private static Control Campo(string rotulo, Control controle)
    {
        var painel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 12, 0) };
        painel.Controls.Add(Tema.Rotulo(rotulo));
        controle.Margin = new Padding(0);
        painel.Controls.Add(controle);
        return painel;
    }

    private void CarregarListas()
    {
        Mensagem.Executar(() =>
        {
            var clientes = new List<Cliente> { new() { Id = 0, Nome = "Consumidor final" } };
            clientes.AddRange(new ClienteDAO().Listar(somenteAtivos: true));
            cboCliente.DisplayMember = "Nome";
            cboCliente.ValueMember = "Id";
            cboCliente.DataSource = clientes;

            cboPagamento.DisplayMember = "Descricao";
            cboPagamento.ValueMember = "Id";
            cboPagamento.DataSource = _vendaDao.ListarFormasPagamento();

            _produtos = _produtoDao.Listar(somenteAtivos: true);
            cboProduto.DataSource = _produtos;
            cboProduto.SelectedIndex = -1;
        });
    }

    private void NovaVenda()
    {
        _itens.Clear();
        numDesconto.Value = 0;
        numRecebido.Value = 0;
        txtObs.Clear();
        txtCodigo.Clear();
        numQtd.Value = 1;
        if (cboCliente.Items.Count > 0) cboCliente.SelectedIndex = 0;
        if (cboPagamento.Items.Count > 0) cboPagamento.SelectedIndex = 0;
        cboProduto.SelectedIndex = -1;
        lblInfoProduto.Text = "Leia o código de barras ou pesquise o produto pelo nome.";
        AtualizarTotais();
        txtCodigo.Focus();
    }

    private void MostrarInfoProduto()
    {
        if (cboProduto.SelectedItem is not Produto p) return;
        lblInfoProduto.Text = $"{p.Nome}  |  Preço: {p.PrecoVenda:C2}  |  Em estoque: {p.Quantidade} {p.Unidade}" +
                              (p.EstoqueBaixo ? "  (estoque baixo)" : "");
        lblInfoProduto.ForeColor = p.Quantidade == 0 ? Tema.Perigo : Tema.TextoSuave;
    }

    /// <summary>Adiciona um produto pelo código de barras (também usado pela captura de telas).</summary>
    public void AdicionarPorCodigo(string codigo, int quantidade)
    {
        if (string.IsNullOrWhiteSpace(codigo)) { cboProduto.Focus(); return; }
        Mensagem.Executar(() =>
        {
            var produto = _produtoDao.ObterPorCodigo(codigo)
                          ?? throw new ValidacaoException($"Produto com código \"{codigo}\" não encontrado.", txtCodigo);
            Adicionar(produto, quantidade);
            txtCodigo.Clear();
            numQtd.Value = 1;
        });
        txtCodigo.Focus();
    }

    private void AdicionarSelecionado()
    {
        if (cboProduto.SelectedItem is not Produto produto)
        {
            Mensagem.Aviso("Selecione um produto.");
            cboProduto.Focus();
            return;
        }
        Mensagem.Executar(() =>
        {
            // relê o produto para obter o saldo de estoque atualizado
            var atual = _produtoDao.ObterPorCodigo(produto.CodigoBarras) ?? produto;
            Adicionar(atual, (int)numQtd.Value);
            numQtd.Value = 1;
            cboProduto.SelectedIndex = -1;
        });
        txtCodigo.Focus();
    }

    /// <summary>Adiciona ao carrinho validando o estoque disponível.</summary>
    private void Adicionar(Produto produto, int quantidade)
    {
        var existente = _itens.FirstOrDefault(i => i.IdProduto == produto.Id);
        int totalDesejado = quantidade + (existente?.Quantidade ?? 0);
        if (totalDesejado > produto.Quantidade)
            throw new ValidacaoException($"Estoque insuficiente para \"{produto.Nome}\".\nDisponível: {produto.Quantidade}, no carrinho: {totalDesejado}.");

        if (existente != null)
        {
            existente.Quantidade = totalDesejado;
            _itens.ResetBindings();
        }
        else
        {
            _itens.Add(_vendaDao.MontarItem(produto, quantidade));
        }
        lblInfoProduto.Text = $"Adicionado: {quantidade} x {produto.Nome}";
    }

    private void RemoverItem()
    {
        if (gridItens.CurrentRow?.DataBoundItem is ItemVenda item) _itens.Remove(item);
    }

    /// <summary>Recalcula subtotal, descontos, total e troco automaticamente.</summary>
    private void AtualizarTotais()
    {
        decimal subtotal = _itens.Sum(i => i.Quantidade * i.PrecoUnitario);
        decimal descPromo = _itens.Sum(i => i.Quantidade * i.DescontoUnitario);
        decimal total = Math.Max(0, subtotal - descPromo - numDesconto.Value);

        lblSubtotal.Text = subtotal.ToString("C2");
        lblDescPromo.Text = descPromo > 0 ? "- " + descPromo.ToString("C2") : "R$ 0,00";
        lblDescPromo.ForeColor = descPromo > 0 ? Tema.Sucesso : Tema.Texto;
        lblTotal.Text = total.ToString("C2");
        decimal troco = numRecebido.Value - total;
        lblTroco.Text = numRecebido.Value > 0 ? Math.Max(0, troco).ToString("C2") : "-";
        lblTroco.ForeColor = numRecebido.Value > 0 && troco < 0 ? Tema.Perigo : Tema.Texto;
    }

    private void Finalizar()
    {
        if (_itens.Count == 0) { Mensagem.Aviso("Adicione ao menos um item à venda."); return; }

        decimal subtotal = _itens.Sum(i => i.Subtotal);
        if (numDesconto.Value > subtotal) { Mensagem.Aviso("O desconto adicional é maior que o valor da venda."); numDesconto.Focus(); return; }
        decimal total = subtotal - numDesconto.Value;
        bool dinheiro = cboPagamento.Text.Contains("Dinheiro", StringComparison.OrdinalIgnoreCase);
        if (dinheiro && numRecebido.Value > 0 && numRecebido.Value < total)
        {
            Mensagem.Aviso("O valor recebido é menor que o total da venda.");
            numRecebido.Focus();
            return;
        }
        if (!Mensagem.Confirmar($"Finalizar a venda?\n\nItens: {_itens.Sum(i => i.Quantidade)}\nTotal: {total:C2}\nPagamento: {cboPagamento.Text}"))
            return;

        int idVenda = 0;
        var venda = new Venda
        {
            IdCliente = cboCliente.SelectedValue is int idCli && idCli > 0 ? idCli : null,
            IdFormaPagamento = (int)cboPagamento.SelectedValue!,
            IdUsuario = Sessao.IdUsuario ?? 0,
            DescontoAdicional = numDesconto.Value,
            Observacao = Validacao.Opcional(txtObs),
            Itens = _itens.ToList()
        };

        if (Mensagem.Executar(() => idVenda = _vendaDao.Registrar(venda)))
        {
            var troco = dinheiro && numRecebido.Value > total ? $"\nTroco: {numRecebido.Value - total:C2}" : "";
            Mensagem.Info($"Venda nº {idVenda} registrada com sucesso!\nTotal: {total:C2}{troco}\n\nO estoque foi atualizado automaticamente.", "Venda concluída");
            CarregarListas(); // atualiza saldos exibidos
            NovaVenda();
        }
    }
}
