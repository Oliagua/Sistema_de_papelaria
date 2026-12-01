using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>CRUD de usuários e acesso à configuração de permissões por perfil.</summary>
public class FrmUsuarios : FrmCadastroBase
{
    private readonly UsuarioDAO _dao = new();

    private readonly TextBox txtNome = new() { MaxLength = 100 };
    private readonly TextBox txtLogin = new() { MaxLength = 40 };
    private readonly TextBox txtEmail = new() { MaxLength = 120 };
    private readonly ComboBox cboPerfil = CampoLista();
    private readonly TextBox txtSenha = new() { UseSystemPasswordChar = true, MaxLength = 50 };
    private readonly TextBox txtConfirma = new() { UseSystemPasswordChar = true, MaxLength = 50 };
    private readonly Label lblDicaSenha = new() { AutoSize = true, ForeColor = Tema.TextoSuave, Font = Tema.FontePequena };
    private readonly CheckBox chkAtivo = new() { Text = "Usuário ativo", Checked = true };

    public FrmUsuarios() : base("Usuários")
    {
        var btnPermissoes = Tema.Botao("Perfis e permissões", Tema.Destaque, 160, 30);
        btnPermissoes.Margin = new Padding(8, 0, 0, 0);
        btnPermissoes.Click += (_, _) =>
        {
            using var frm = new FrmPermissoes();
            frm.ShowDialog(this);
        };
        pnlPesquisa.Controls.Add(btnPermissoes);

        cboPerfil.DisplayMember = "Nome";
        cboPerfil.ValueMember = "Id";
        cboPerfil.DataSource = new PerfilDAO().Listar();

        AddCampo("Nome completo *", txtNome);
        AddCampo("Login *", txtLogin);
        AddCampo("E-mail", txtEmail);
        AddCampo("Perfil de acesso *", cboPerfil);
        AddCampo("Senha *", txtSenha);
        AddCampo("Confirmar senha *", txtConfirma);
        pnlCampos.Controls.Add(lblDicaSenha);
        AddCampo("", chkAtivo);
    }

    protected override void CarregarDados(string filtro) => grid.DataSource = _dao.Listar(filtro);

    protected override void ExibirRegistro(object item)
    {
        var u = (Usuario)item;
        txtNome.Text = u.Nome;
        txtLogin.Text = u.Login;
        txtEmail.Text = u.Email;
        cboPerfil.SelectedValue = u.IdPerfil;
        chkAtivo.Checked = u.Ativo;
        txtSenha.Clear();
        txtConfirma.Clear();
        lblDicaSenha.Text = "Deixe a senha em branco para mantê-la.";
    }

    protected override void LimparCampos()
    {
        foreach (var t in new[] { txtNome, txtLogin, txtEmail, txtSenha, txtConfirma }) t.Clear();
        if (cboPerfil.Items.Count > 0) cboPerfil.SelectedIndex = cboPerfil.Items.Count - 1;
        chkAtivo.Checked = true;
        lblDicaSenha.Text = "A senha deve ter no mínimo 6 caracteres.";
        txtNome.Focus();
    }

    protected override void SalvarRegistro()
    {
        var nome = Validacao.Obrigatorio(txtNome, "Nome");
        var login = Validacao.Obrigatorio(txtLogin, "Login");
        Validacao.Email(txtEmail);
        var idPerfil = Validacao.SelecionadoObrigatorio(cboPerfil, "Perfil");

        bool novo = IdAtual == null;
        string? senha = string.IsNullOrEmpty(txtSenha.Text) ? null : txtSenha.Text;
        if (novo && senha == null) throw new ValidacaoException("Informe a senha do novo usuário.", txtSenha);
        if (senha != null)
        {
            if (senha.Length < 6) throw new ValidacaoException("A senha deve ter no mínimo 6 caracteres.", txtSenha);
            if (senha != txtConfirma.Text) throw new ValidacaoException("A confirmação não confere com a senha.", txtConfirma);
        }
        if (!novo && IdAtual == Sessao.IdUsuario && !chkAtivo.Checked)
            throw new ValidacaoException("Você não pode inativar o próprio usuário.", chkAtivo);

        var usuario = new Usuario
        {
            Id = IdAtual ?? 0, Nome = nome, Login = login, Email = Validacao.Opcional(txtEmail),
            IdPerfil = idPerfil, Ativo = chkAtivo.Checked
        };
        if (novo) _dao.Inserir(usuario, senha!);
        else _dao.Atualizar(usuario, senha);
    }

    protected override bool ExcluirRegistro(int id) => _dao.Excluir(id);
}

/// <summary>Configuração das permissões de cada perfil (N:N perfil_permissao).</summary>
public class FrmPermissoes : Form
{
    private readonly PerfilDAO _dao = new();
    private readonly ComboBox cboPerfil = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top };
    private readonly CheckedListBox lstPermissoes = new() { Dock = DockStyle.Fill, CheckOnClick = true, BorderStyle = BorderStyle.None };
    private List<PermissaoAcesso> _permissoes = new();

    public FrmPermissoes()
    {
        Text = "Perfis e permissões";
        Tema.AplicarForm(this);
        Size = new Size(460, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        Padding = new Padding(16);

        var btnSalvar = Tema.Botao("Salvar permissões", Tema.Sucesso, 160);
        var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        rodape.Controls.Add(btnSalvar);
        var lbl = new Label { Text = "Perfil:", Dock = DockStyle.Top, Height = 22 };
        var lbl2 = new Label { Text = "Módulos liberados para o perfil:", Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.BottomLeft };

        Controls.Add(lstPermissoes);
        Controls.Add(lbl2);
        Controls.Add(cboPerfil);
        Controls.Add(lbl);
        Controls.Add(rodape);

        Load += (_, _) => Mensagem.Executar(() =>
        {
            _permissoes = _dao.ListarPermissoes();
            lstPermissoes.Items.AddRange(_permissoes.Cast<object>().ToArray());
            cboPerfil.DisplayMember = "Nome";
            cboPerfil.ValueMember = "Id";
            cboPerfil.DataSource = _dao.Listar();
        });
        cboPerfil.SelectedIndexChanged += (_, _) => CarregarPermissoes();
        btnSalvar.Click += (_, _) => Salvar();
    }

    private void CarregarPermissoes()
    {
        if (cboPerfil.SelectedValue is not int idPerfil) return;
        Mensagem.Executar(() =>
        {
            var marcadas = _dao.ListarIdsPermissao(idPerfil);
            for (int i = 0; i < _permissoes.Count; i++)
                lstPermissoes.SetItemChecked(i, marcadas.Contains(_permissoes[i].Id));
        });
    }

    private void Salvar()
    {
        if (cboPerfil.SelectedValue is not int idPerfil) return;
        var ids = lstPermissoes.CheckedItems.Cast<PermissaoAcesso>().Select(p => p.Id).ToList();
        if (idPerfil == 1 && ids.Count < _permissoes.Count &&
            !Mensagem.Confirmar("Você está removendo permissões do perfil Administrador. Continuar?"))
            return;
        if (Mensagem.Executar(() => _dao.SalvarPermissoes(idPerfil, ids)))
            Mensagem.Info("Permissões salvas. Elas valem a partir do próximo login dos usuários deste perfil.");
    }
}
