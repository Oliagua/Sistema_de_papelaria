using PapelariaApp.DAO;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.Forms;

/// <summary>CRUD de categorias de produtos.</summary>
public class FrmCategorias : FrmCadastroBase
{
    private readonly CategoriaDAO _dao = new();

    private readonly TextBox txtNome = new() { MaxLength = 60 };
    private readonly TextBox txtDescricao = new() { MaxLength = 200, Multiline = true, Height = 80 };
    private readonly CheckBox chkAtivo = new() { Text = "Categoria ativa", Checked = true };

    public FrmCategorias() : base("Categorias")
    {
        AddCampo("Nome *", txtNome);
        AddCampo("Descrição", txtDescricao);
        AddCampo("", chkAtivo);
    }

    protected override void CarregarDados(string filtro) => grid.DataSource = _dao.Listar(filtro);

    protected override void ExibirRegistro(object item)
    {
        var c = (Categoria)item;
        txtNome.Text = c.Nome;
        txtDescricao.Text = c.Descricao;
        chkAtivo.Checked = c.Ativo;
    }

    protected override void LimparCampos()
    {
        txtNome.Clear();
        txtDescricao.Clear();
        chkAtivo.Checked = true;
        txtNome.Focus();
    }

    protected override void SalvarRegistro()
    {
        var categoria = new Categoria
        {
            Id = IdAtual ?? 0,
            Nome = Validacao.Obrigatorio(txtNome, "Nome"),
            Descricao = Validacao.Opcional(txtDescricao),
            Ativo = chkAtivo.Checked
        };
        if (IdAtual == null) _dao.Inserir(categoria);
        else _dao.Atualizar(categoria);
    }

    protected override bool ExcluirRegistro(int id) => _dao.Excluir(id);
}
