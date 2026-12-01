using System.Drawing.Imaging;
using PapelariaApp.DAO;
using PapelariaApp.Forms;

namespace PapelariaApp.Util;

/// <summary>
/// Gera automaticamente as capturas de tela do sistema para a documentação.
/// Uso: PapelariaApp.exe --screenshots "C:\caminho\da\pasta"
/// </summary>
public static class CapturaTelas
{
    public static void Executar(string pasta)
    {
        Directory.CreateDirectory(pasta);

        // 1) Tela de login
        using (var login = new FrmLogin())
        {
            login.StartPosition = FormStartPosition.Manual;
            login.Location = new Point(40, 40);
            login.Show();
            Processar();
            Salvar(login, pasta, "01_login.png");
            login.Hide();
        }

        // 2) Módulos como administrador
        Logar("admin", "admin123");
        var modulos = new (string Chave, string Arquivo)[]
        {
            ("inicio", "02_dashboard.png"),
            ("venda", "03_pdv_venda.png"),
            ("historico", "04_historico_vendas.png"),
            ("relatorio", "05_relatorio_vendas.png"),
            ("clientes", "06_clientes.png"),
            ("produtos", "07_produtos.png"),
            ("categorias", "08_categorias.png"),
            ("estoque", "09_estoque.png"),
            ("fornecedores", "10_fornecedores.png"),
            ("compras", "11_pedidos_compra.png"),
            ("promocoes", "12_promocoes.png"),
            ("usuarios", "13_usuarios.png"),
            ("auditoria", "14_auditoria.png"),
        };

        using (var principal = CriarPrincipal())
        {
            foreach (var (chave, arquivo) in modulos)
            {
                var modulo = principal.AbrirModulo(chave);
                Processar();
                Preparar(chave, modulo);
                Processar();
                Salvar(principal, pasta, arquivo);
            }
            principal.Hide();
        }

        // 3) Menu restrito do perfil Vendedor (controle de permissões)
        Logar("vendedor", "vendedor123");
        using (var principal = CriarPrincipal())
        {
            principal.AbrirModulo("inicio");
            Processar();
            Salvar(principal, pasta, "15_menu_vendedor.png");
            principal.Hide();
        }
        Sessao.Encerrar();
    }

    private static void Logar(string login, string senha)
    {
        var r = new UsuarioDAO().Autenticar(login, senha)
                ?? throw new InvalidOperationException($"Falha ao autenticar {login}.");
        Sessao.Iniciar(r.usuario, r.permissoes);
    }

    private static FrmPrincipal CriarPrincipal()
    {
        var principal = new FrmPrincipal
        {
            WindowState = FormWindowState.Normal,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(0, 0),
            Size = new Size(1366, 800)
        };
        principal.Show();
        Processar();
        return principal;
    }

    /// <summary>Deixa a tela em um estado interessante antes da captura.</summary>
    private static void Preparar(string chave, Control? modulo)
    {
        if (modulo is FrmVenda venda)
        {
            venda.AdicionarPorCodigo("7891040000011", 2);  // caderno (em promoção)
            venda.AdicionarPorCodigo("7891360000013", 10); // caneta azul
            venda.AdicionarPorCodigo("7896100000040", 1);  // papel A4
            return;
        }
        if (chave is "inicio" or "relatorio" or "venda") return;

        // seleciona a primeira linha do grid principal para mostrar o detalhe/edição
        var grid = Encontrar<DataGridView>(modulo).FirstOrDefault(g => g.Rows.Count > 0);
        if (grid != null)
        {
            var coluna = grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible);
            if (coluna != null)
            {
                grid.CurrentCell = grid.Rows[0].Cells[coluna.Index];
                grid.Rows[0].Selected = true;
            }
        }
    }

    private static IEnumerable<T> Encontrar<T>(Control? raiz) where T : Control
    {
        if (raiz == null) yield break;
        foreach (Control c in raiz.Controls)
        {
            if (c is T t) yield return t;
            foreach (var filho in Encontrar<T>(c)) yield return filho;
        }
    }

    private static void Processar()
    {
        for (int i = 0; i < 15; i++)
        {
            Application.DoEvents();
            Thread.Sleep(30);
        }
    }

    private static void Salvar(Form form, string pasta, string arquivo)
    {
        using var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(Point.Empty, form.Size));
        bmp.Save(Path.Combine(pasta, arquivo), ImageFormat.Png);
    }
}
