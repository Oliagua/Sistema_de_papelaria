using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Formulário base para os CRUDs. Implementa o layout padrão (pesquisa,
/// grid de registros e painel de edição) e o fluxo Novo/Salvar/Excluir.
/// Os formulários concretos apenas criam seus campos e sobrescrevem os
/// métodos CarregarDados, ExibirRegistro, LimparCampos, SalvarRegistro e
/// ExcluirRegistro (padrão Template Method).
/// </summary>
public class FrmCadastroBase : Form
{
    protected readonly TextBox txtPesquisa = new() { Width = 260, PlaceholderText = "Digite para pesquisar..." };
    protected readonly FlowLayoutPanel pnlPesquisa = new()
    {
        Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 0), WrapContents = false
    };
    protected readonly DataGridView grid = new() { Dock = DockStyle.Fill };
    protected readonly Panel pnlEdicao = new() { Dock = DockStyle.Right, Width = 390, BackColor = Tema.Superficie, Padding = new Padding(16, 12, 8, 12) };
    protected readonly FlowLayoutPanel pnlCampos = new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
    };
    protected readonly Button btnNovo = Tema.Botao("Novo", Tema.Info, 100);
    protected readonly Button btnSalvar = Tema.Botao("Salvar", Tema.Sucesso, 100);
    protected readonly Button btnExcluir = Tema.Botao("Excluir", Tema.Perigo, 100);
    protected readonly Label lblModo = new() { Dock = DockStyle.Top, Height = 32, Font = Tema.FonteSubtitulo, ForeColor = Tema.Primaria };
    protected readonly Label lblStatus = new() { Dock = DockStyle.Bottom, Height = 26, ForeColor = Tema.TextoSuave, TextAlign = ContentAlignment.MiddleLeft };

    /// <summary>Id do registro em edição (null = novo registro).</summary>
    protected int? IdAtual { get; private set; }

    /// <summary>Largura padrão dos campos do painel de edição.</summary>
    protected int LarguraCampo => pnlEdicao.Width - 50;

    private bool _carregando;
    private readonly System.Windows.Forms.Timer _timerPesquisa = new() { Interval = 350 };

    public FrmCadastroBase() : this("Cadastro") { }

    protected FrmCadastroBase(string titulo)
    {
        Text = titulo;
        Tema.AplicarForm(this);
        Size = new Size(1200, 720);
        Padding = new Padding(16, 8, 16, 8);
        StartPosition = FormStartPosition.CenterScreen;

        // ---- barra de pesquisa ----
        var btnPesquisar = Tema.Botao("Pesquisar", Tema.Primaria, 100, 30);
        var btnExcel = Tema.Botao("Excel", Tema.Sucesso, 70, 30);
        var btnPdf = Tema.Botao("PDF", Tema.Perigo, 60, 30);
        txtPesquisa.Margin = new Padding(0, 3, 8, 0);
        pnlPesquisa.Controls.AddRange(new Control[] { txtPesquisa, btnPesquisar, btnExcel, btnPdf });

        btnPesquisar.Click += (_, _) => Recarregar();
        btnExcel.Click += (_, _) => Exportador.ParaExcel(grid, Text);
        btnPdf.Click += (_, _) => Exportador.ParaPdf(grid, Text);
        txtPesquisa.TextChanged += (_, _) => { _timerPesquisa.Stop(); _timerPesquisa.Start(); };
        _timerPesquisa.Tick += (_, _) => { _timerPesquisa.Stop(); Recarregar(); };

        // ---- painel de edição ----
        var pnlBotoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 8, 0, 0) };
        pnlBotoes.Controls.AddRange(new Control[] { btnNovo, btnSalvar, btnExcluir });
        pnlEdicao.Controls.Add(pnlCampos);
        pnlEdicao.Controls.Add(pnlBotoes);
        pnlEdicao.Controls.Add(lblModo);

        btnNovo.Click += (_, _) => LimparFormulario();
        btnSalvar.Click += (_, _) => Salvar();
        btnExcluir.Click += (_, _) => Excluir();

        // ---- grid ----
        Tema.EstilizarGrid(grid);
        grid.SelectionChanged += (_, _) => SelecionarLinha();

        var separador = new Panel { Dock = DockStyle.Right, Width = 12 };

        // ordem de inclusão define o encaixe (Dock): o grid (Fill) por último ocupa o espaço restante
        Controls.Add(grid);
        Controls.Add(separador);
        Controls.Add(pnlEdicao);
        Controls.Add(lblStatus);
        Controls.Add(pnlPesquisa);
        grid.BringToFront();

        Load += (_, _) =>
        {
            Recarregar();
            LimparFormulario();
        };
    }

    // ================= Métodos a serem sobrescritos =================

    /// <summary>Carrega o grid com os registros filtrados.</summary>
    protected virtual void CarregarDados(string filtro) { }

    /// <summary>Preenche os campos com o item selecionado no grid.</summary>
    protected virtual void ExibirRegistro(object item) { }

    /// <summary>Limpa os campos para um novo registro.</summary>
    protected virtual void LimparCampos() { }

    /// <summary>Valida os campos e insere (IdAtual == null) ou atualiza o registro.</summary>
    protected virtual void SalvarRegistro() { }

    /// <summary>Exclui o registro. Retorna false se o registro foi apenas inativado.</summary>
    protected virtual bool ExcluirRegistro(int id) => true;

    /// <summary>Obtém o Id do objeto exibido no grid (propriedade "Id" por padrão).</summary>
    protected virtual int ObterId(object item)
        => Convert.ToInt32(item.GetType().GetProperty("Id")?.GetValue(item) ?? 0);

    // ================= Fluxo padrão =================

    /// <summary>Recarrega o grid mantendo o filtro de pesquisa.</summary>
    protected void Recarregar()
    {
        _carregando = true;
        Mensagem.Executar(() => CarregarDados(txtPesquisa.Text));
        grid.ClearSelection();
        _carregando = false;
        lblStatus.Text = $"{grid.Rows.Count} registro(s) encontrado(s)";
    }

    protected void LimparFormulario()
    {
        IdAtual = null;
        LimparCampos();
        lblModo.Text = "Novo registro";
        btnExcluir.Enabled = false;
        grid.ClearSelection();
    }

    private void SelecionarLinha()
    {
        if (_carregando || grid.CurrentRow?.DataBoundItem is not { } item || !grid.CurrentRow.Selected) return;
        IdAtual = ObterId(item);
        Mensagem.Executar(() => ExibirRegistro(item));
        lblModo.Text = $"Editando registro nº {IdAtual}";
        btnExcluir.Enabled = true;
    }

    private void Salvar()
    {
        bool novo = IdAtual == null;
        if (Mensagem.Executar(SalvarRegistro))
        {
            Mensagem.Info(novo ? "Registro incluído com sucesso." : "Registro atualizado com sucesso.");
            Recarregar();
            LimparFormulario();
        }
    }

    private void Excluir()
    {
        if (IdAtual is not int id) return;
        if (!Mensagem.Confirmar($"Deseja realmente excluir o registro nº {id}?")) return;

        bool excluido = true;
        if (Mensagem.Executar(() => excluido = ExcluirRegistro(id)))
        {
            Mensagem.Info(excluido
                ? "Registro excluído com sucesso."
                : "O registro possui movimentações vinculadas e, para preservar o histórico, foi INATIVADO.");
            Recarregar();
            LimparFormulario();
        }
    }

    // ================= Auxiliares para montar os campos =================

    /// <summary>Adiciona um campo (rótulo + controle) ao painel de edição.</summary>
    protected T AddCampo<T>(string rotulo, T controle, int? largura = null) where T : Control
    {
        if (!string.IsNullOrEmpty(rotulo)) pnlCampos.Controls.Add(Tema.Rotulo(rotulo));
        controle.Width = largura ?? LarguraCampo;
        controle.Margin = new Padding(0, 0, 0, 4);
        pnlCampos.Controls.Add(controle);
        return controle;
    }

    /// <summary>Adiciona vários campos lado a lado na mesma linha.</summary>
    protected void AddLinha(params (string Rotulo, Control Controle, int Largura)[] campos)
    {
        var linha = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        foreach (var (rotulo, controle, largura) in campos)
        {
            var coluna = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false,
                Margin = new Padding(0, 0, 10, 0)
            };
            coluna.Controls.Add(Tema.Rotulo(rotulo));
            controle.Width = largura;
            controle.Margin = new Padding(0, 0, 0, 4);
            coluna.Controls.Add(controle);
            linha.Controls.Add(coluna);
        }
        pnlCampos.Controls.Add(linha);
    }

    /// <summary>Cria um NumericUpDown configurado para valores monetários.</summary>
    protected static NumericUpDown CampoMoeda() => new()
    {
        DecimalPlaces = 2, Maximum = 1_000_000, ThousandsSeparator = true, TextAlign = HorizontalAlignment.Right
    };

    /// <summary>Cria um NumericUpDown para quantidades inteiras.</summary>
    protected static NumericUpDown CampoInteiro(int maximo = 1_000_000) => new()
    {
        Maximum = maximo, TextAlign = HorizontalAlignment.Right
    };

    /// <summary>Cria um ComboBox somente seleção.</summary>
    protected static ComboBox CampoLista() => new() { DropDownStyle = ComboBoxStyle.DropDownList };
}
