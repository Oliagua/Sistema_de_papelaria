using PapelariaApp.Conexao;
using PapelariaApp.DAO;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>Tela de login. Autentica o usuário e inicia a sessão com suas permissões.</summary>
public class FrmLogin : Form
{
    private readonly TextBox txtLogin = new() { Width = 300, Font = new Font("Segoe UI", 12f) };
    private readonly TextBox txtSenha = new() { Width = 300, Font = new Font("Segoe UI", 12f), UseSystemPasswordChar = true };
    private readonly Label lblErro = new() { Width = 300, Height = 40, ForeColor = Tema.Perigo };
    private readonly Label lblConexao = new() { Dock = DockStyle.Bottom, Height = 26, TextAlign = ContentAlignment.MiddleCenter, Font = Tema.FontePequena };
    private int _tentativas;

    public FrmLogin()
    {
        Text = "Papelaria - Acesso ao sistema";
        Tema.AplicarForm(this);
        BackColor = Tema.Superficie;
        ClientSize = new Size(400, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var cabecalho = new Panel { Dock = DockStyle.Top, Height = 150, BackColor = Tema.Primaria };
        cabecalho.Controls.Add(new Label
        {
            Text = "PAPELARIA",
            Font = new Font("Segoe UI Semibold", 24f),
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 90,
            TextAlign = ContentAlignment.BottomCenter
        });
        cabecalho.Controls.Add(new Label
        {
            Text = "Sistema de Gerenciamento",
            ForeColor = Color.FromArgb(210, 220, 245),
            Dock = DockStyle.Bottom,
            Height = 50,
            TextAlign = ContentAlignment.TopCenter
        });
        var faixa = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = Tema.Destaque };

        var corpo = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(50, 24, 0, 0)
        };
        var btnEntrar = Tema.Botao("Entrar", Tema.Primaria, 300, 42);
        btnEntrar.Font = Tema.FonteSubtitulo;
        btnEntrar.Margin = new Padding(0, 14, 0, 6);
        var lblDica = new Label
        {
            Text = "Usuários de teste:\nadmin/admin123 · gerente/gerente123 · vendedor/vendedor123",
            Width = 320, Height = 36, ForeColor = Tema.TextoSuave, Font = Tema.FontePequena
        };

        corpo.Controls.AddRange(new Control[]
        {
            new Label { Text = "Usuário", AutoSize = true, Margin = new Padding(0, 0, 0, 4) }, txtLogin,
            new Label { Text = "Senha", AutoSize = true, Margin = new Padding(0, 12, 0, 4) }, txtSenha,
            btnEntrar, lblErro, lblDica
        });

        Controls.Add(corpo);
        Controls.Add(lblConexao);
        Controls.Add(faixa);
        Controls.Add(cabecalho);
        corpo.BringToFront();

        AcceptButton = btnEntrar;
        btnEntrar.Click += (_, _) => Entrar();
        Shown += (_, _) => { VerificarConexao(); txtLogin.Focus(); };
    }

    private void VerificarConexao()
    {
        if (ConexaoBD.Testar(out var erro))
        {
            lblConexao.Text = "● Conectado ao banco de dados MySQL";
            lblConexao.ForeColor = Tema.Sucesso;
        }
        else
        {
            lblConexao.Text = "● Sem conexão com o banco de dados";
            lblConexao.ForeColor = Tema.Perigo;
            Mensagem.Erro("Não foi possível conectar ao MySQL.\n\n" + erro +
                          "\n\nVerifique se o servidor está em execução, se o script database/papelaria.sql foi executado " +
                          "e se a string de conexão do arquivo appsettings.json está correta.", "Conexão");
        }
    }

    private void Entrar()
    {
        lblErro.Text = "";
        Mensagem.Executar(() =>
        {
            var login = Validacao.Obrigatorio(txtLogin, "Usuário");
            var senha = Validacao.Obrigatorio(txtSenha, "Senha");

            var resultado = new UsuarioDAO().Autenticar(login, senha);
            if (resultado is not { } r)
            {
                _tentativas++;
                lblErro.Text = "Usuário ou senha inválidos.";
                AuditoriaDAO.Registrar("LOGIN_FALHA", "usuarios", null, $"Tentativa de login: {login}");
                if (_tentativas >= 5)
                {
                    Mensagem.Erro("Número máximo de tentativas excedido. O sistema será encerrado.");
                    DialogResult = DialogResult.Abort;
                }
                txtSenha.Clear();
                txtSenha.Focus();
                return;
            }

            Sessao.Iniciar(r.usuario, r.permissoes);
            AuditoriaDAO.Registrar("LOGIN", "usuarios", r.usuario.Id, "Acesso ao sistema");
            DialogResult = DialogResult.OK;
        });
    }
}
