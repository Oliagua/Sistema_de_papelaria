using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>CRUD e pesquisa de fornecedores.</summary>
public class FrmFornecedores : FrmCadastroBase
{
    private readonly FornecedorDAO _dao = new();

    private readonly TextBox txtRazao = new() { MaxLength = 150 };
    private readonly TextBox txtFantasia = new() { MaxLength = 120 };
    private readonly TextBox txtCnpj = new() { MaxLength = 18 };
    private readonly TextBox txtEmail = new() { MaxLength = 120 };
    private readonly TextBox txtTelefone = new() { MaxLength = 20 };
    private readonly TextBox txtContato = new() { MaxLength = 80 };
    private readonly TextBox txtCidade = new() { MaxLength = 80 };
    private readonly TextBox txtUf = new() { MaxLength = 2, CharacterCasing = CharacterCasing.Upper };
    private readonly CheckBox chkAtivo = new() { Text = "Fornecedor ativo", Checked = true };

    public FrmFornecedores() : base("Fornecedores")
    {
        txtPesquisa.PlaceholderText = "Razão social, fantasia, CNPJ, cidade...";
        AddCampo("Razão social *", txtRazao);
        AddCampo("Nome fantasia", txtFantasia);
        AddCampo("CNPJ *", txtCnpj);
        AddLinha(("E-mail", txtEmail, 185), ("Telefone", txtTelefone, 135));
        AddCampo("Pessoa de contato", txtContato);
        AddLinha(("Cidade", txtCidade, 260), ("UF", txtUf, 60));
        AddCampo("", chkAtivo);
    }

    protected override void CarregarDados(string filtro) => grid.DataSource = _dao.Listar(filtro);

    protected override void ExibirRegistro(object item)
    {
        var f = (Fornecedor)item;
        txtRazao.Text = f.RazaoSocial;
        txtFantasia.Text = f.NomeFantasia;
        txtCnpj.Text = f.Cnpj;
        txtEmail.Text = f.Email;
        txtTelefone.Text = f.Telefone;
        txtContato.Text = f.Contato;
        txtCidade.Text = f.Cidade;
        txtUf.Text = f.Uf;
        chkAtivo.Checked = f.Ativo;
    }

    protected override void LimparCampos()
    {
        foreach (var t in new[] { txtRazao, txtFantasia, txtCnpj, txtEmail, txtTelefone, txtContato, txtCidade, txtUf })
            t.Clear();
        chkAtivo.Checked = true;
        txtRazao.Focus();
    }

    protected override void SalvarRegistro()
    {
        var razao = Validacao.Obrigatorio(txtRazao, "Razão social");
        var cnpj = Validacao.Obrigatorio(txtCnpj, "CNPJ");
        Validacao.CpfCnpj(txtCnpj, obrigatorio: true);
        Validacao.Email(txtEmail);
        Validacao.Uf(txtUf);

        var fornecedor = new Fornecedor
        {
            Id = IdAtual ?? 0,
            RazaoSocial = razao,
            NomeFantasia = Validacao.Opcional(txtFantasia),
            Cnpj = cnpj,
            Email = Validacao.Opcional(txtEmail),
            Telefone = Validacao.Opcional(txtTelefone),
            Contato = Validacao.Opcional(txtContato),
            Cidade = Validacao.Opcional(txtCidade),
            Uf = Validacao.Opcional(txtUf),
            Ativo = chkAtivo.Checked
        };
        if (IdAtual == null) _dao.Inserir(fornecedor);
        else _dao.Atualizar(fornecedor);
    }

    protected override bool ExcluirRegistro(int id) => _dao.Excluir(id);
}
