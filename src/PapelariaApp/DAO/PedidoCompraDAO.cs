using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.DAO;

/// <summary>
/// Pedidos de compra a fornecedores. O recebimento do pedido gera a entrada
/// dos produtos no estoque em uma única transação.
/// </summary>
public class PedidoCompraDAO : BaseDAO
{
    public List<PedidoCompra> Listar(string? status = null)
    {
        const string sql = @"
            SELECT pc.*, COALESCE(f.nome_fantasia, f.razao_social) AS fornecedor, u.nome AS usuario
            FROM pedidos_compra pc
            JOIN fornecedores f ON f.id_fornecedor = pc.id_fornecedor
            JOIN usuarios u     ON u.id_usuario    = pc.id_usuario
            WHERE (@status IS NULL OR pc.status = @status)
            ORDER BY pc.data_pedido DESC";
        return Consultar(sql, r => new PedidoCompra
        {
            Id = r.Inteiro("id_pedido_compra"),
            IdFornecedor = r.Inteiro("id_fornecedor"),
            Fornecedor = r.Texto("fornecedor"),
            Usuario = r.Texto("usuario"),
            DataPedido = r.Data("data_pedido"),
            DataRecebimento = r.DataOuNula("data_recebimento"),
            Status = r.Texto("status"),
            ValorTotal = r.Decimal("valor_total"),
            Observacao = r.TextoOuNulo("observacao")
        }, P("@status", string.IsNullOrWhiteSpace(status) ? null : status));
    }

    public List<ItemPedidoCompra> ListarItens(int idPedido)
    {
        const string sql = @"
            SELECT i.*, p.nome FROM itens_pedido_compra i
            JOIN produtos p ON p.id_produto = i.id_produto
            WHERE i.id_pedido_compra = @id ORDER BY p.nome";
        return Consultar(sql, r => new ItemPedidoCompra
        {
            IdPedidoCompra = r.Inteiro("id_pedido_compra"),
            IdProduto = r.Inteiro("id_produto"),
            Produto = r.Texto("nome"),
            Quantidade = r.Inteiro("quantidade"),
            CustoUnitario = r.Decimal("custo_unitario")
        }, P("@id", idPedido));
    }

    /// <summary>Custo cadastrado para o produto no fornecedor (produto_fornecedor), se houver.</summary>
    public decimal? ObterCustoFornecedor(int idProduto, int idFornecedor)
    {
        var valor = Escalar("SELECT preco_custo FROM produto_fornecedor WHERE id_produto=@p AND id_fornecedor=@f",
                            P("@p", idProduto), P("@f", idFornecedor));
        return valor == null ? null : Convert.ToDecimal(valor);
    }

    /// <summary>Grava o pedido e seus itens (transação).</summary>
    public int Inserir(PedidoCompra pedido)
    {
        if (pedido.Itens.Count == 0) throw new DaoException("O pedido não possui itens.");

        return EmTransacao((c, t) =>
        {
            int id;
            using (var cmd = Comando(c, t, @"
                INSERT INTO pedidos_compra (id_fornecedor, id_usuario, status, valor_total, observacao)
                VALUES (@forn, @usuario, 'ABERTO', @total, @obs)",
                P("@forn", pedido.IdFornecedor), P("@usuario", Sessao.IdUsuario ?? 1),
                P("@total", pedido.Itens.Sum(i => i.Subtotal)), P("@obs", pedido.Observacao)))
            {
                cmd.ExecuteNonQuery();
                id = (int)cmd.LastInsertedId;
            }

            foreach (var item in pedido.Itens)
            {
                using var cmd = Comando(c, t, @"
                    INSERT INTO itens_pedido_compra (id_pedido_compra, id_produto, quantidade, custo_unitario, subtotal)
                    VALUES (@ped, @prod, @qtd, @custo, @sub)",
                    P("@ped", id), P("@prod", item.IdProduto), P("@qtd", item.Quantidade),
                    P("@custo", item.CustoUnitario), P("@sub", item.Subtotal));
                cmd.ExecuteNonQuery();
            }

            AuditoriaDAO.Registrar("INSERIR", "pedidos_compra", id, $"{pedido.Itens.Count} itens", c, t);
            return id;
        });
    }

    /// <summary>
    /// Recebe o pedido: dá entrada de todos os itens no estoque, atualiza o
    /// custo do produto e marca o pedido como RECEBIDO (transação).
    /// </summary>
    public void Receber(int idPedido)
    {
        EmTransacao((c, t) =>
        {
            using (var cmd = Comando(c, t, "SELECT status FROM pedidos_compra WHERE id_pedido_compra=@id FOR UPDATE", P("@id", idPedido)))
            {
                var status = cmd.ExecuteScalar() as string ?? throw new DaoException("Pedido não encontrado.");
                if (status != "ABERTO") throw new DaoException($"Somente pedidos ABERTOS podem ser recebidos (status atual: {status}).");
            }

            var itens = new List<(int IdProduto, int Quantidade, decimal Custo)>();
            using (var cmd = Comando(c, t, "SELECT id_produto, quantidade, custo_unitario FROM itens_pedido_compra WHERE id_pedido_compra=@id", P("@id", idPedido)))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) itens.Add((r.Inteiro("id_produto"), r.Inteiro("quantidade"), r.Decimal("custo_unitario")));

            foreach (var (idProduto, quantidade, custo) in itens)
            {
                EstoqueDAO.AlterarSaldo(c, t, idProduto, quantidade);
                EstoqueDAO.RegistrarMovimentacao(c, t, idProduto, TipoMovimentacao.ENTRADA, quantidade,
                                                 $"Recebimento pedido de compra nº {idPedido}", null, idPedido);
                using var upd = Comando(c, t, "UPDATE produtos SET preco_custo=@custo WHERE id_produto=@id",
                                        P("@custo", custo), P("@id", idProduto));
                upd.ExecuteNonQuery();
            }

            using (var cmd = Comando(c, t, "UPDATE pedidos_compra SET status='RECEBIDO', data_recebimento=NOW() WHERE id_pedido_compra=@id", P("@id", idPedido)))
                cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar("RECEBER", "pedidos_compra", idPedido, "Pedido recebido e estoque atualizado", c, t);
        });
    }

    public void Cancelar(int idPedido)
    {
        int linhas = Executar("UPDATE pedidos_compra SET status='CANCELADO' WHERE id_pedido_compra=@id AND status='ABERTO'",
                              P("@id", idPedido));
        if (linhas == 0) throw new DaoException("Somente pedidos ABERTOS podem ser cancelados.");
        AuditoriaDAO.Registrar("CANCELAR", "pedidos_compra", idPedido, null);
    }
}
