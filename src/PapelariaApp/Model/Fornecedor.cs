using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Fornecedor (tabela fornecedores).</summary>
public class Fornecedor
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Razão social")] public string RazaoSocial { get; set; } = string.Empty;
    [DisplayName("Nome fantasia")] public string? NomeFantasia { get; set; }
    [DisplayName("CNPJ")] public string Cnpj { get; set; } = string.Empty;
    [DisplayName("E-mail")] public string? Email { get; set; }
    [DisplayName("Telefone")] public string? Telefone { get; set; }
    [DisplayName("Contato")] public string? Contato { get; set; }
    [DisplayName("Cidade")] public string? Cidade { get; set; }
    [DisplayName("UF")] public string? Uf { get; set; }
    [DisplayName("Ativo")] public bool Ativo { get; set; } = true;

    /// <summary>Nome exibido em listas (nome fantasia, se houver).</summary>
    [Browsable(false)]
    public string NomeExibicao => string.IsNullOrWhiteSpace(NomeFantasia) ? RazaoSocial : NomeFantasia;

    public override string ToString() => NomeExibicao;
}
