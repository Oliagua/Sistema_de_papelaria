using MySqlConnector;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.DAO;

/// <summary>
/// Controle de estoque: movimentações de entrada e saída e consulta do histórico.
/// Toda alteração de saldo gera um registro em movimentacoes_estoque.
/// </summary>
public class EstoqueDAO : BaseDAO
{
    /// <summary>
    /// Registra uma movimentação manual (ajuste, perda, devolução...) de forma
    /// transacional, bloqueando a linha do estoque (SELECT ... FOR UPDATE) para
    /// evitar inconsistências com operações simultâneas.
    /// </summary>
    public void Movimentar(int idProduto, TipoMovimentacao tipo, int quantidade, string motivo)
    {
        if (quantidade <= 0) throw new DaoException("A quantidade deve ser maior que zero.");

        EmTransacao((c, t) =>
        {
            AlterarSaldo(c, t, idProduto, tipo == TipoMovimentacao.ENTRADA ? quantidade : -quantidade);
            RegistrarMovimentacao(c, t, idProduto, tipo, quantidade, motivo, null, null);
            AuditoriaDAO.Registrar("ESTOQUE", "estoque", idProduto, $"{tipo} de {quantidade} - {motivo}", c, t);
        });
    }

    /// <summary>
    /// Soma (ou subtrai, se negativo) a quantidade no saldo do produto.
    /// Lança exceção se o saldo ficar negativo. Deve ser chamado dentro de transação.
    /// </summary>
    internal static void AlterarSaldo(MySqlConnection c, MySqlTransaction t, int idProduto, int delta)
    {
        int saldoAtual;
        string nome;
        using (var cmd = Comando(c, t, @"
            SELECT e.quantidade, p.nome FROM estoque e
            JOIN produtos p ON p.id_produto = e.id_produto
            WHERE e.id_produto = @id FOR UPDATE", P("@id", idProduto)))
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read()) throw new DaoException("Produto sem registro de estoque.");
            saldoAtual = r.Inteiro("quantidade");
            nome = r.Texto("nome");
        }

        if (saldoAtual + delta < 0)
            throw new DaoException($"Estoque insuficiente para \"{nome}\". Disponível: {saldoAtual}, solicitado: {-delta}.");

        using var upd = Comando(c, t, "UPDATE estoque SET quantidade = quantidade + @delta WHERE id_produto = @id",
                                P("@delta", delta), P("@id", idProduto));
        upd.ExecuteNonQuery();
    }

    /// <summary>Insere o registro de histórico da movimentação (dentro de transação).</summary>
    internal static void RegistrarMovimentacao(MySqlConnection c, MySqlTransaction t, int idProduto,
        TipoMovimentacao tipo, int quantidade, string motivo, int? idVenda, int? idPedidoCompra)
    {
        using var cmd = Comando(c, t, @"
            INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, id_pedido_compra)
            VALUES (@prod, @usuario, @tipo, @qtd, @motivo, @venda, @pedido)",
            P("@prod", idProduto), P("@usuario", Sessao.IdUsuario ?? 1), P("@tipo", tipo.ToString()),
            P("@qtd", quantidade), P("@motivo", motivo), P("@venda", idVenda), P("@pedido", idPedidoCompra));
        cmd.ExecuteNonQuery();
    }

    /// <summary>Histórico de movimentações com filtros opcionais.</summary>
    public List<MovimentacaoEstoque> ListarMovimentacoes(int? idProduto, DateTime inicio, DateTime fim)
    {
        const string sql = @"
            SELECT m.id_movimentacao, m.data_movimentacao, m.id_produto, p.nome AS produto,
                   m.tipo, m.quantidade, m.motivo, u.nome AS usuario
            FROM movimentacoes_estoque m
            JOIN produtos p ON p.id_produto = m.id_produto
            JOIN usuarios u ON u.id_usuario = m.id_usuario
            WHERE (@produto IS NULL OR m.id_produto = @produto)
              AND m.data_movimentacao >= @inicio AND m.data_movimentacao < @fim
            ORDER BY m.data_movimentacao DESC, m.id_movimentacao DESC
            LIMIT 500";
        return Consultar(sql, r => new MovimentacaoEstoque
        {
            Id = r.Inteiro("id_movimentacao"),
            Data = r.Data("data_movimentacao"),
            IdProduto = r.Inteiro("id_produto"),
            Produto = r.Texto("produto"),
            Tipo = r.Texto("tipo"),
            Quantidade = r.Inteiro("quantidade"),
            Motivo = r.Texto("motivo"),
            Usuario = r.Texto("usuario")
        },
        P("@produto", idProduto), P("@inicio", inicio.Date), P("@fim", fim.Date.AddDays(1)));
    }

    /// <summary>Atualiza o estoque mínimo e a localização do produto.</summary>
    public void AtualizarParametros(int idProduto, int estoqueMinimo, string? localizacao)
    {
        Executar("UPDATE estoque SET estoque_minimo=@min, localizacao=@loc WHERE id_produto=@id",
            P("@min", estoqueMinimo), P("@loc", localizacao), P("@id", idProduto));
        AuditoriaDAO.Registrar("ALTERAR", "estoque", idProduto, $"Mínimo={estoqueMinimo}; Local={localizacao}");
    }
}
