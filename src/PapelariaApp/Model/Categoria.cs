using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Categoria de produtos (tabela categorias).</summary>
public class Categoria
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Nome")] public string Nome { get; set; } = string.Empty;
    [DisplayName("Descrição")] public string? Descricao { get; set; }
    [DisplayName("Produtos")] public int QuantidadeProdutos { get; set; }
    [DisplayName("Ativa")] public bool Ativo { get; set; } = true;

    public override string ToString() => Nome;
}
