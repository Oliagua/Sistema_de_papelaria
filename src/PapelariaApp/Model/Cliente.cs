using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Cliente da papelaria (tabela clientes).</summary>
public class Cliente
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Tipo")] public string TipoPessoa { get; set; } = "F";
    [DisplayName("Nome / Razão social")] public string Nome { get; set; } = string.Empty;
    [DisplayName("CPF/CNPJ")] public string? CpfCnpj { get; set; }
    [DisplayName("E-mail")] public string? Email { get; set; }
    [DisplayName("Telefone")] public string? Telefone { get; set; }
    [Browsable(false)] public string? Logradouro { get; set; }
    [Browsable(false)] public string? Numero { get; set; }
    [Browsable(false)] public string? Bairro { get; set; }
    [DisplayName("Cidade")] public string? Cidade { get; set; }
    [DisplayName("UF")] public string? Uf { get; set; }
    [Browsable(false)] public string? Cep { get; set; }
    [DisplayName("Ativo")] public bool Ativo { get; set; } = true;

    public override string ToString() => Nome;
}
