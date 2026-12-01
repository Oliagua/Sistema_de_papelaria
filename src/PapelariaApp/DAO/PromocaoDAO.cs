using MySqlConnector;
using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>Promoções e seus produtos (relacionamento N:N promocao_produto).</summary>
public class PromocaoDAO : BaseDAO
{
    public List<Promocao> Listar(string? filtro = null)
    {
        const string sql = @"
            SELECT pr.*, (SELECT COUNT(*) FROM promocao_produto pp WHERE pp.id_promocao = pr.id_promocao) AS qtd
            FROM promocoes pr
            WHERE (@filtro IS NULL OR pr.nome LIKE @filtro OR pr.descricao LIKE @filtro)
            ORDER BY pr.data_inicio DESC";
        return Consultar(sql, r => new Promocao
        {
            Id = r.Inteiro("id_promocao"),
            Nome = r.Texto("nome"),
            Descricao = r.TextoOuNulo("descricao"),
            PercentualDesconto = r.Decimal("percentual_desconto"),
            DataInicio = r.Data("data_inicio"),
            DataFim = r.Data("data_fim"),
            Ativo = r.Logico("ativo"),
            QuantidadeProdutos = r.Inteiro("qtd")
        }, P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"));
    }

    public List<int> ListarIdsProdutos(int idPromocao)
        => Consultar("SELECT id_produto FROM promocao_produto WHERE id_promocao=@id",
                     r => r.Inteiro("id_produto"), P("@id", idPromocao));

    public int Inserir(Promocao p)
    {
        return EmTransacao((c, t) =>
        {
            using (var cmd = Comando(c, t, @"
                INSERT INTO promocoes (nome, descricao, percentual_desconto, data_inicio, data_fim, ativo)
                VALUES (@nome, @desc, @perc, @ini, @fim, @ativo)", Parametros(p)))
            {
                cmd.ExecuteNonQuery();
                p.Id = (int)cmd.LastInsertedId;
            }
            GravarProdutos(c, t, p);
            AuditoriaDAO.Registrar("INSERIR", "promocoes", p.Id, p.Nome, c, t);
            return p.Id;
        });
    }

    public void Atualizar(Promocao p)
    {
        EmTransacao((c, t) =>
        {
            using (var cmd = Comando(c, t, @"
                UPDATE promocoes SET nome=@nome, descricao=@desc, percentual_desconto=@perc,
                       data_inicio=@ini, data_fim=@fim, ativo=@ativo
                WHERE id_promocao=@id", Parametros(p).Append(P("@id", p.Id)).ToArray()))
                cmd.ExecuteNonQuery();
            GravarProdutos(c, t, p);
            AuditoriaDAO.Registrar("ALTERAR", "promocoes", p.Id, p.Nome, c, t);
        });
    }

    /// <summary>
    /// Exclui a promoção. Itens de venda que a utilizaram mantêm o desconto
    /// gravado (FK com ON DELETE SET NULL).
    /// </summary>
    public void Excluir(int id)
    {
        Executar("DELETE FROM promocoes WHERE id_promocao=@id", P("@id", id));
        AuditoriaDAO.Registrar("EXCLUIR", "promocoes", id, null);
    }

    private static void GravarProdutos(MySqlConnection c, MySqlTransaction t, Promocao p)
    {
        using (var cmd = Comando(c, t, "DELETE FROM promocao_produto WHERE id_promocao=@id", P("@id", p.Id)))
            cmd.ExecuteNonQuery();
        foreach (var idProduto in p.IdsProdutos.Distinct())
        {
            using var cmd = Comando(c, t, "INSERT INTO promocao_produto (id_promocao, id_produto) VALUES (@promo, @prod)",
                                    P("@promo", p.Id), P("@prod", idProduto));
            cmd.ExecuteNonQuery();
        }
    }

    private static MySqlParameter[] Parametros(Promocao p) => new[]
    {
        P("@nome", p.Nome), P("@desc", p.Descricao), P("@perc", p.PercentualDesconto),
        P("@ini", p.DataInicio.Date), P("@fim", p.DataFim.Date), P("@ativo", p.Ativo)
    };
}
