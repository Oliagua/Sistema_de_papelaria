using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>CRUD e pesquisa de clientes.</summary>
public class FrmClientes : FrmCadastroBase
{
    private readonly ClienteDAO _dao = new();

    private readonly ComboBox cboTipo = CampoLista();
    private readonly TextBox txtNome = new() { MaxLength = 120 };
    private readonly TextBox txtCpfCnpj = new() { MaxLength = 18 };
    private readonly TextBox txtEmail = new() { MaxLength = 120 };
    private readonly TextBox txtTelefone = new() { MaxLength = 20 };
    private readonly TextBox txtLogradouro = new() { MaxLength = 150 };
    private readonly TextBox txtNumero = new() { MaxLength = 10 };
    private readonly TextBox txtBairro = new() { MaxLength = 80 };
    private readonly TextBox txtCidade = new() { MaxLength = 80 };
    private readonly TextBox txtUf = new() { MaxLength = 2, CharacterCasing = CharacterCasing.Upper };
    private readonly TextBox txtCep = new() { MaxLength = 9 };
    private readonly CheckBox chkAtivo = new() { Text = "Cliente ativo", Checked = true };
    private readonly CheckBox chkSomenteAtivos = new() { Text = "Somente ativos", AutoSize = true, Margin = new Padding(8, 8, 0, 0) };

    public FrmClientes() : base("Clientes")
    {
        cboTipo.Items.AddRange(new object[] { "F - Pessoa física", "J - Pessoa jurídica" });
        txtPesquisa.PlaceholderText = "Nome, CPF/CNPJ, e-mail, telefone ou cidade";
        pnlPesquisa.Controls.Add(chkSomenteAtivos);
        chkSomenteAtivos.CheckedChanged += (_, _) => Recarregar();

        AddCampo("Tipo de pessoa *", cboTipo);
        AddCampo("Nome / Razão social *", txtNome);
        AddLinha(("CPF/CNPJ", txtCpfCnpj, 160), ("Telefone", txtTelefone, 160));
        AddCampo("E-mail", txtEmail);
        AddLinha(("Logradouro", txtLogradouro, 240), ("Número", txtNumero, 80));
        AddCampo("Bairro", txtBairro);
        AddLinha(("Cidade", txtCidade, 180), ("UF", txtUf, 45), ("CEP", txtCep, 85));
        AddCampo("", chkAtivo);
    }

    protected override void CarregarDados(string filtro)
        => grid.DataSource = _dao.Listar(filtro, chkSomenteAtivos.Checked);

    protected override void ExibirRegistro(object item)
    {
        var c = (Cliente)item;
        cboTipo.SelectedIndex = c.TipoPessoa == "J" ? 1 : 0;
        txtNome.Text = c.Nome;
        txtCpfCnpj.Text = c.CpfCnpj;
        txtEmail.Text = c.Email;
        txtTelefone.Text = c.Telefone;
        txtLogradouro.Text = c.Logradouro;
        txtNumero.Text = c.Numero;
        txtBairro.Text = c.Bairro;
        txtCidade.Text = c.Cidade;
        txtUf.Text = c.Uf;
        txtCep.Text = c.Cep;
        chkAtivo.Checked = c.Ativo;
    }

    protected override void LimparCampos()
    {
        foreach (var t in new[] { txtNome, txtCpfCnpj, txtEmail, txtTelefone, txtLogradouro, txtNumero, txtBairro, txtCidade, txtUf, txtCep })
            t.Clear();
        cboTipo.SelectedIndex = 0;
        chkAtivo.Checked = true;
        txtNome.Focus();
    }

    protected override void SalvarRegistro()
    {
        // validações de campos obrigatórios e formato
        var nome = Validacao.Obrigatorio(txtNome, "Nome");
        Validacao.CpfCnpj(txtCpfCnpj);
        Validacao.Email(txtEmail);
        Validacao.Uf(txtUf);

        var cliente = new Cliente
        {
            Id = IdAtual ?? 0,
            TipoPessoa = cboTipo.SelectedIndex == 1 ? "J" : "F",
            Nome = nome,
            CpfCnpj = Validacao.Opcional(txtCpfCnpj),
            Email = Validacao.Opcional(txtEmail),
            Telefone = Validacao.Opcional(txtTelefone),
            Logradouro = Validacao.Opcional(txtLogradouro),
            Numero = Validacao.Opcional(txtNumero),
            Bairro = Validacao.Opcional(txtBairro),
            Cidade = Validacao.Opcional(txtCidade),
            Uf = Validacao.Opcional(txtUf),
            Cep = Validacao.Opcional(txtCep),
            Ativo = chkAtivo.Checked
        };

        if (IdAtual == null) _dao.Inserir(cliente);
        else _dao.Atualizar(cliente);
    }

    protected override bool ExcluirRegistro(int id) => _dao.Excluir(id);
}
