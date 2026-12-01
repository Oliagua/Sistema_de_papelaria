using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Pedido de compra a fornecedor (tabela pedidos_compra).</summary>
public class PedidoCompra
{
    [DisplayName("Nº")] public int Id { get; set; }
    [Browsable(false)] public int IdFornecedor { get; set; }
    [DisplayName("Fornecedor")] public string Fornecedor { get; set; } = string.Empty;
    [DisplayName("Solicitante")] public string Usuario { get; set; } = string.Empty;
    [DisplayName("Data do pedido")] public DateTime DataPedido { get; set; }
    [DisplayName("Recebido em")] public DateTime? DataRecebimento { get; set; }
    [DisplayName("Status")] public string Status { get; set; } = "ABERTO";
    [DisplayName("Valor total")] public decimal ValorTotal { get; set; }
    [DisplayName("Observação")] public string? Observacao { get; set; }

    [Browsable(false)] public List<ItemPedidoCompra> Itens { get; set; } = new();
}

/// <summary>Item do pedido de compra: N:N pedido x produto (tabela itens_pedido_compra).</summary>
public class ItemPedidoCompra
{
    [Browsable(false)] public int IdPedidoCompra { get; set; }
    [Browsable(false)] public int IdProduto { get; set; }
    [DisplayName("Produto")] public string Produto { get; set; } = string.Empty;
    [DisplayName("Qtd.")] public int Quantidade { get; set; }
    [DisplayName("Custo unit.")] public decimal CustoUnitario { get; set; }
    [DisplayName("Subtotal")] public decimal Subtotal => Quantidade * CustoUnitario;
}
