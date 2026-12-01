using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Venda (tabela vendas). Também usada como resumo (view vw_vendas_resumo).</summary>
public class Venda
{
    [DisplayName("Nº")] public int Id { get; set; }
    [DisplayName("Data")] public DateTime Data { get; set; }
    [Browsable(false)] public int? IdCliente { get; set; }
    [DisplayName("Cliente")] public string Cliente { get; set; } = string.Empty;
    [Browsable(false)] public int IdUsuario { get; set; }
    [DisplayName("Vendedor")] public string Vendedor { get; set; } = string.Empty;
    [Browsable(false)] public int IdFormaPagamento { get; set; }
    [DisplayName("Pagamento")] public string FormaPagamento { get; set; } = string.Empty;
    [DisplayName("Itens")] public int QuantidadeItens { get; set; }
    [DisplayName("Subtotal")] public decimal Subtotal { get; set; }
    [DisplayName("Desconto")] public decimal Desconto { get; set; }
    [DisplayName("Total")] public decimal Total { get; set; }
    [DisplayName("Status")] public string Status { get; set; } = "CONCLUIDA";
    [Browsable(false)] public string? Observacao { get; set; }

    /// <summary>Desconto adicional concedido na venda (além das promoções dos itens).</summary>
    [Browsable(false)] public decimal DescontoAdicional { get; set; }

    [Browsable(false)] public List<ItemVenda> Itens { get; set; } = new();
}

/// <summary>Item de venda: relacionamento N:N venda x produto (tabela itens_venda).</summary>
public class ItemVenda
{
    [Browsable(false)] public int IdVenda { get; set; }
    [Browsable(false)] public int IdProduto { get; set; }
    [DisplayName("Cód. barras")] public string CodigoBarras { get; set; } = string.Empty;
    [DisplayName("Produto")] public string Produto { get; set; } = string.Empty;
    [DisplayName("Qtd.")] public int Quantidade { get; set; }
    [DisplayName("Preço unit.")] public decimal PrecoUnitario { get; set; }
    [DisplayName("Desc. unit.")] public decimal DescontoUnitario { get; set; }
    [Browsable(false)] public int? IdPromocao { get; set; }
    [DisplayName("Promoção")] public string? Promocao { get; set; }

    /// <summary>Subtotal = quantidade x (preço - desconto unitário).</summary>
    [DisplayName("Subtotal")] public decimal Subtotal => Quantidade * (PrecoUnitario - DescontoUnitario);
}

/// <summary>Forma de pagamento (tabela formas_pagamento).</summary>
public class FormaPagamento
{
    public int Id { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public override string ToString() => Descricao;
}
