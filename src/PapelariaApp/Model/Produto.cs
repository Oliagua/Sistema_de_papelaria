using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>
/// Produto (tabela produtos) com os dados de estoque (tabela estoque),
/// carregados a partir da view vw_produtos_estoque.
/// </summary>
public class Produto
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Cód. barras")] public string CodigoBarras { get; set; } = string.Empty;
    [DisplayName("Nome")] public string Nome { get; set; } = string.Empty;
    [Browsable(false)] public string? Descricao { get; set; }
    [Browsable(false)] public int IdCategoria { get; set; }
    [DisplayName("Categoria")] public string Categoria { get; set; } = string.Empty;
    [DisplayName("Un.")] public string Unidade { get; set; } = "UN";
    [DisplayName("Preço custo")] public decimal PrecoCusto { get; set; }
    [DisplayName("Preço venda")] public decimal PrecoVenda { get; set; }
    [DisplayName("Estoque")] public int Quantidade { get; set; }
    [DisplayName("Mínimo")] public int EstoqueMinimo { get; set; }
    [DisplayName("Localização")] public string? Localizacao { get; set; }
    [DisplayName("Ativo")] public bool Ativo { get; set; } = true;

    [Browsable(false)] public bool EstoqueBaixo => Quantidade <= EstoqueMinimo;

    /// <summary>Texto usado em ComboBox: "código - nome".</summary>
    [Browsable(false)] public string Descritivo => $"{CodigoBarras} - {Nome}";

    /// <summary>Fornecedores do produto (N:N), usado apenas no cadastro.</summary>
    [Browsable(false)] public List<ProdutoFornecedor> Fornecedores { get; set; } = new();

    public override string ToString() => Descritivo;
}

/// <summary>Associação N:N produto x fornecedor (tabela produto_fornecedor).</summary>
public class ProdutoFornecedor
{
    [Browsable(false)] public int IdProduto { get; set; }
    [Browsable(false)] public int IdFornecedor { get; set; }
    [DisplayName("Fornecedor")] public string Fornecedor { get; set; } = string.Empty;
    [DisplayName("Cód. fornecedor")] public string? CodigoFornecedor { get; set; }
    [DisplayName("Custo")] public decimal PrecoCusto { get; set; }
    [DisplayName("Prazo (dias)")] public int PrazoEntregaDias { get; set; }
}
