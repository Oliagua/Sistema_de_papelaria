using System.ComponentModel;
using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Pedidos de compra: criação, recebimento (entrada automática no estoque)
/// e cancelamento.
/// </summary>
public class FrmPedidosCompra : Form
{
    private readonly PedidoCompraDAO _dao = new();
    private readonly ComboBox cboStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(0, 3, 8, 0) };
    private readonly DataGridView gridPedidos = new() { Dock = DockStyle.Fill };
    private readonly DataGridView gridItens = new() { Dock = DockStyle.Fill };

    public FrmPedidosCompra()
    {
        Text = "Pedidos de Compra";
        Tema.AplicarForm(this);
        Size = new Size(1250, 760);
        Padding = new Padding(16, 8, 16, 8);

        cboStatus.Items.AddRange(new object[] { "Todos", "ABERTO", "RECEBIDO", "CANCELADO" });
        cboStatus.SelectedIndex = 0;
        var btnNovo = Tema.Botao("Novo pedido", Tema.Info, 120, 30);
        var btnReceber = Tema.Botao("Receber pedido", Tema.Sucesso, 140, 30);
        var btnCancelar = Tema.Botao("Cancelar pedido", Tema.Perigo, 140, 30);
        var btnPdf = Tema.Botao("PDF", Tema.Neutro, 60, 30);
        var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 0), WrapContents = false };
        barra.Controls.AddRange(new Control[] { new Label { Text = "Status:", AutoSize = true, Margin = new Padding(0, 8, 6, 0) }, cboStatus, btnNovo, btnReceber, btnCancelar, btnPdf });

        Tema.EstilizarGrid(gridPedidos);
        Tema.EstilizarGrid(gridItens);
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 340 };
        split.Panel1.Controls.Add(gridPedidos);
        split.Panel2.Controls.Add(gridItens);
        split.Panel2.Controls.Add(new Label { Text = "Itens do pedido selecionado", Dock = DockStyle.Top, Height = 28, Font = Tema.FonteNegrito, TextAlign = ContentAlignment.BottomLeft });

        Controls.Add(split);
        Controls.Add(barra);
        split.BringToFront();

        cboStatus.SelectedIndexChanged += (_, _) => Carregar();
        gridPedidos.SelectionChanged += (_, _) =>
        {
            if (gridPedidos.CurrentRow?.DataBoundItem is PedidoCompra p)
                Mensagem.Executar(() => gridItens.DataSource = _dao.ListarItens(p.Id));
        };
        gridPedidos.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || gridPedidos.Rows[e.RowIndex].DataBoundItem is not PedidoCompra p) return;
            e.CellStyle!.ForeColor = p.Status switch { "ABERTO" => Tema.Info, "CANCELADO" => Tema.Perigo, _ => Tema.Texto };
        };
        btnNovo.Click += (_, _) =>
        {
            using var frm = new FrmNovoPedido();
            if (frm.ShowDialog(this) == DialogResult.OK) Carregar();
        };
        btnReceber.Click += (_, _) => Receber();
        btnCancelar.Click += (_, _) => Cancelar();
        btnPdf.Click += (_, _) => Exportador.ParaPdf(gridPedidos, "Pedidos de Compra");

        Load += (_, _) => Carregar();
    }

    private PedidoCompra? Selecionado()
    {
        if (gridPedidos.CurrentRow?.DataBoundItem is PedidoCompra p) return p;
        Mensagem.Aviso("Selecione um pedido.");
        return null;
    }

    private void Carregar()
    {
        Mensagem.Executar(() => gridPedidos.DataSource = _dao.Listar(cboStatus.SelectedIndex > 0 ? cboStatus.Text : null));
        gridItens.DataSource = null;
    }

    private void Receber()
    {
        if (Selecionado() is not { } p) return;
        if (!Mensagem.Confirmar($"Confirmar o recebimento do pedido nº {p.Id} ({p.Fornecedor})?\nTodos os itens entrarão no estoque.")) return;
        if (Mensagem.Executar(() => _dao.Receber(p.Id)))
        {
            Mensagem.Info("Pedido recebido. Estoque e custos atualizados.");
            Carregar();
        }
    }

    private void Cancelar()
    {
        if (Selecionado() is not { } p) return;
        if (!Mensagem.Confirmar($"Cancelar o pedido nº {p.Id}?")) return;
        if (Mensagem.Executar(() => _dao.Cancelar(p.Id)))
        {
            Mensagem.Info("Pedido cancelado.");
            Carregar();
        }
    }
}

/// <summary>Diálogo de criação de um pedido de compra.</summary>
public class FrmNovoPedido : Form
{
    private readonly PedidoCompraDAO _dao = new();
    private readonly BindingList<ItemPedidoCompra> _itens = new();
    private readonly ComboBox cboFornecedor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly ComboBox cboProduto = new() { Width = 360, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
    private readonly NumericUpDown numQtd = new() { Minimum = 1, Maximum = 100000, Value = 10, Width = 90 };
    private readonly NumericUpDown numCusto = new() { DecimalPlaces = 2, Maximum = 100000, Width = 110 };
    private readonly TextBox txtObs = new() { Width = 560, MaxLength = 255 };
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    private readonly Label lblTotal = new() { Dock = DockStyle.Bottom, Height = 30, Font = Tema.FonteSubtitulo, TextAlign = ContentAlignment.MiddleRight };

    public FrmNovoPedido()
    {
        Text = "Novo pedido de compra";
        Tema.AplicarForm(this);
        Size = new Size(820, 600);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(16);
        MinimizeBox = false;

        var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 120 };
        topo.Controls.Add(Campo("Fornecedor *", cboFornecedor));
        topo.Controls.Add(Campo("Observação", txtObs));
        topo.SetFlowBreak(topo.Controls[1], true);
        topo.Controls.Add(Campo("Produto", cboProduto));
        topo.Controls.Add(Campo("Quantidade", numQtd));
        topo.Controls.Add(Campo("Custo unitário", numCusto));
        var btnAdd = Tema.Botao("Adicionar", Tema.Info, 100, 28);
        btnAdd.Margin = new Padding(0, 18, 0, 0);
        topo.Controls.Add(btnAdd);

        var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var btnSalvar = Tema.Botao("Salvar pedido", Tema.Sucesso, 140);
        var btnRemover = Tema.Botao("Remover item", Tema.Neutro, 130);
        rodape.Controls.AddRange(new Control[] { btnSalvar, btnRemover });

        Tema.EstilizarGrid(grid);
        grid.DataSource = _itens;
        Controls.Add(grid);
        Controls.Add(lblTotal);
        Controls.Add(rodape);
        Controls.Add(topo);
        grid.BringToFront();

        cboProduto.DisplayMember = "Descritivo";
        cboProduto.SelectedIndexChanged += (_, _) => SugerirCusto();
        cboFornecedor.SelectedIndexChanged += (_, _) => SugerirCusto();
        btnAdd.Click += (_, _) => Adicionar();
        btnRemover.Click += (_, _) => { if (grid.CurrentRow?.DataBoundItem is ItemPedidoCompra i) _itens.Remove(i); };
        btnSalvar.Click += (_, _) => Salvar();
        _itens.ListChanged += (_, _) => lblTotal.Text = $"Total do pedido: {_itens.Sum(i => i.Subtotal):C2}";

        Load += (_, _) => Mensagem.Executar(() =>
        {
            cboFornecedor.DisplayMember = "NomeExibicao";
            cboFornecedor.ValueMember = "Id";
            cboFornecedor.DataSource = new FornecedorDAO().Listar(somenteAtivos: true);
            cboProduto.DataSource = new ProdutoDAO().Listar(somenteAtivos: true);
            lblTotal.Text = "Total do pedido: R$ 0,00";
        });
    }

    private static Control Campo(string rotulo, Control controle)
    {
        var painel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 10, 6) };
        painel.Controls.Add(Tema.Rotulo(rotulo));
        controle.Margin = new Padding(0);
        painel.Controls.Add(controle);
        return painel;
    }

    /// <summary>Sugere o custo cadastrado no vínculo produto x fornecedor (ou o custo do produto).</summary>
    private void SugerirCusto()
    {
        if (cboProduto.SelectedItem is not Produto p || cboFornecedor.SelectedValue is not int idForn) return;
        Mensagem.Executar(() => numCusto.Value = _dao.ObterCustoFornecedor(p.Id, idForn) ?? p.PrecoCusto);
    }

    private void Adicionar()
    {
        if (cboProduto.SelectedItem is not Produto p) { Mensagem.Aviso("Selecione um produto."); return; }
        if (numCusto.Value <= 0) { Mensagem.Aviso("Informe o custo unitário."); numCusto.Focus(); return; }
        var existente = _itens.FirstOrDefault(i => i.IdProduto == p.Id);
        if (existente != null) _itens.Remove(existente);
        _itens.Add(new ItemPedidoCompra
        {
            IdProduto = p.Id,
            Produto = p.Nome,
            Quantidade = (int)numQtd.Value + (existente?.Quantidade ?? 0),
            CustoUnitario = numCusto.Value
        });
    }

    private void Salvar()
    {
        var ok = Mensagem.Executar(() =>
        {
            var idForn = Validacao.SelecionadoObrigatorio(cboFornecedor, "Fornecedor");
            if (_itens.Count == 0) throw new ValidacaoException("Adicione ao menos um item ao pedido.", cboProduto);
            var id = _dao.Inserir(new PedidoCompra
            {
                IdFornecedor = idForn,
                Observacao = Validacao.Opcional(txtObs),
                Itens = _itens.ToList()
            });
            Mensagem.Info($"Pedido nº {id} criado com status ABERTO.");
        });
        if (ok) DialogResult = DialogResult.OK;
    }
}
