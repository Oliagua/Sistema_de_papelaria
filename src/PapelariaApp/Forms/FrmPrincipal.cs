using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>
/// Tela principal: menu lateral (exibe apenas os módulos permitidos ao perfil
/// do usuário), barra superior e área de conteúdo onde os módulos são abertos.
/// </summary>
public class FrmPrincipal : Form
{
    /// <summary>Definição de um item de menu.</summary>
    private record ItemMenu(string Chave, string Texto, string? Permissao, Func<Control> Criar);

    private readonly Panel pnlMenu = new() { Dock = DockStyle.Left, Width = 230, BackColor = Tema.PrimariaEscura };
    private readonly Panel pnlTopo = new() { Dock = DockStyle.Top, Height = 60, BackColor = Tema.Superficie, Padding = new Padding(20, 0, 20, 0) };
    private readonly Panel pnlConteudo = new() { Dock = DockStyle.Fill, Padding = new Padding(16) };
    private readonly Label lblPagina = new() { Dock = DockStyle.Left, AutoSize = false, Width = 500, Font = Tema.FonteTitulo, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label lblUsuario = new() { Dock = DockStyle.Right, Width = 520, TextAlign = ContentAlignment.MiddleRight, ForeColor = Tema.TextoSuave };
    private readonly Dictionary<string, Button> _botoes = new();
    private readonly List<ItemMenu> _itens;
    private UcDashboard? _dashboard;
    private Control? _atual;

    /// <summary>Indica que o usuário clicou em "Sair" para trocar de usuário.</summary>
    public bool Logout { get; private set; }

    public FrmPrincipal()
    {
        Text = "Papelaria - Sistema de Gerenciamento";
        Tema.AplicarForm(this);
        Size = new Size(1366, 800);
        MinimumSize = new Size(1150, 680);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        KeyPreview = true;

        _itens = new List<ItemMenu>
        {
            new("inicio",       "Início",              null,                     () => CriarDashboard()),
            new("venda",        "Nova venda (PDV)",     Permissao.Vendas,         () => new FrmVenda()),
            new("historico",    "Histórico de vendas",  Permissao.Historico,      () => new FrmHistoricoVendas()),
            new("relatorio",    "Relatório de vendas",  Permissao.Relatorios,     () => new FrmRelatorioVendas()),
            new("clientes",     "Clientes",             Permissao.Clientes,       () => new FrmClientes()),
            new("produtos",     "Produtos",             Permissao.Produtos,       () => new FrmProdutos()),
            new("categorias",   "Categorias",           Permissao.Categorias,     () => new FrmCategorias()),
            new("estoque",      "Estoque",              Permissao.Estoque,        () => new FrmEstoque()),
            new("fornecedores", "Fornecedores",         Permissao.Fornecedores,   () => new FrmFornecedores()),
            new("compras",      "Pedidos de compra",    Permissao.Compras,        () => new FrmPedidosCompra()),
            new("promocoes",    "Promoções",            Permissao.Promocoes,      () => new FrmPromocoes()),
            new("usuarios",     "Usuários",             Permissao.Usuarios,       () => new FrmUsuarios()),
            new("auditoria",    "Auditoria",            Permissao.Auditoria,      () => new FrmAuditoria()),
        };

        MontarMenu();
        MontarTopo();

        Controls.Add(pnlConteudo);
        Controls.Add(pnlTopo);
        Controls.Add(pnlMenu);
        pnlConteudo.BringToFront();

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F12) { AbrirModulo("venda"); e.Handled = true; }
        };
        Load += (_, _) => AbrirModulo("inicio");
    }

    private void MontarMenu()
    {
        var logo = new Label
        {
            Text = "PAPELARIA\nSistema de Gestão",
            Dock = DockStyle.Top,
            Height = 86,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 13f),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Tema.Primaria
        };
        var faixa = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Tema.Destaque };

        var lista = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 12, 0, 0)
        };

        foreach (var item in _itens.Where(i => i.Permissao == null || Sessao.Pode(i.Permissao)))
        {
            var botao = new Button
            {
                Text = "   " + item.Texto,
                Width = pnlMenu.Width,
                Height = 42,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(220, 226, 240),
                BackColor = Tema.PrimariaEscura,
                Font = new Font("Segoe UI", 10.5f),
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                Tag = item.Chave
            };
            botao.FlatAppearance.BorderSize = 0;
            botao.FlatAppearance.MouseOverBackColor = Tema.PrimariaHover;
            botao.Click += (_, _) => AbrirModulo(item.Chave);
            _botoes[item.Chave] = botao;
            lista.Controls.Add(botao);
        }

        var btnSair = new Button
        {
            Text = "Sair / trocar usuário",
            Dock = DockStyle.Bottom,
            Height = 44,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(150, 50, 50),
            Font = Tema.FonteNegrito,
            Cursor = Cursors.Hand
        };
        btnSair.FlatAppearance.BorderSize = 0;
        btnSair.Click += (_, _) =>
        {
            if (!Mensagem.Confirmar("Deseja sair do sistema e trocar de usuário?")) return;
            Logout = true;
            Close();
        };

        pnlMenu.Controls.Add(lista);
        pnlMenu.Controls.Add(btnSair);
        pnlMenu.Controls.Add(faixa);
        pnlMenu.Controls.Add(logo);
        lista.BringToFront();
    }

    private void MontarTopo()
    {
        var u = Sessao.UsuarioAtual;
        lblUsuario.Text = u == null ? "" : $"{u.Nome}  |  Perfil: {u.Perfil}  |  {DateTime.Now:dd/MM/yyyy}";
        pnlTopo.Controls.Add(lblUsuario);
        pnlTopo.Controls.Add(lblPagina);
        pnlTopo.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Tema.Borda });
    }

    private UcDashboard CriarDashboard()
    {
        _dashboard = new UcDashboard();
        _dashboard.AbrirEstoqueBaixo += (_, _) =>
        {
            if (!Sessao.Pode(Permissao.Estoque)) return;
            AbrirModulo("estoque");
            (_atual as FrmEstoque)?.MostrarSomenteEstoqueBaixo();
        };
        return _dashboard;
    }

    /// <summary>Abre um módulo dentro da área de conteúdo (formulários "embutidos").</summary>
    public Control? AbrirModulo(string chave)
    {
        var item = _itens.FirstOrDefault(i => i.Chave == chave);
        if (item == null || (item.Permissao != null && !Sessao.Pode(item.Permissao)))
        {
            Mensagem.Aviso("Você não tem permissão para acessar este módulo.");
            return null;
        }

        Control? novo = null;
        if (!Mensagem.Executar(() => novo = item.Criar()) || novo == null) return null;

        pnlConteudo.SuspendLayout();
        if (_atual != null)
        {
            pnlConteudo.Controls.Remove(_atual);
            _atual.Dispose();
        }

        if (novo is Form form)
        {
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            form.Dock = DockStyle.Fill;
            form.Padding = new Padding(0);
            pnlConteudo.Controls.Add(form);
            form.Show();
            lblPagina.Text = form.Text;
        }
        else
        {
            pnlConteudo.Controls.Add(novo);
            lblPagina.Text = "Painel de indicadores";
        }
        _atual = novo;
        pnlConteudo.ResumeLayout();

        if (novo is UcDashboard dash) dash.Atualizar();

        // destaca o item ativo no menu
        foreach (var (k, b) in _botoes)
        {
            b.BackColor = k == chave ? Tema.Primaria : Tema.PrimariaEscura;
            b.ForeColor = k == chave ? Color.White : Color.FromArgb(220, 226, 240);
        }
        return novo;
    }
}
