using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>Acesso a dados da tabela categorias.</summary>
public class CategoriaDAO : BaseDAO
{
    public List<Categoria> Listar(string? filtro = null, bool somenteAtivas = false)
    {
        const string sql = @"
            SELECT c.id_categoria, c.nome, c.descricao, c.ativo,
                   (SELECT COUNT(*) FROM produtos p WHERE p.id_categoria = c.id_categoria) AS qtd
            FROM categorias c
            WHERE (@filtro IS NULL OR c.nome LIKE @filtro OR c.descricao LIKE @filtro)
              AND (@ativas = 0 OR c.ativo = 1)
            ORDER BY c.nome";
        return Consultar(sql, r => new Categoria
        {
            Id = r.Inteiro("id_categoria"),
            Nome = r.Texto("nome"),
            Descricao = r.TextoOuNulo("descricao"),
            Ativo = r.Logico("ativo"),
            QuantidadeProdutos = r.Inteiro("qtd")
        },
        P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"),
        P("@ativas", somenteAtivas ? 1 : 0));
    }

    public int Inserir(Categoria c)
    {
        var id = Convert.ToInt32(Escalar(
            "INSERT INTO categorias (nome, descricao, ativo) VALUES (@nome, @desc, @ativo); SELECT LAST_INSERT_ID();",
            P("@nome", c.Nome), P("@desc", c.Descricao), P("@ativo", c.Ativo)));
        AuditoriaDAO.Registrar("INSERIR", "categorias", id, c.Nome);
        return id;
    }

    public void Atualizar(Categoria c)
    {
        Executar("UPDATE categorias SET nome=@nome, descricao=@desc, ativo=@ativo WHERE id_categoria=@id",
            P("@nome", c.Nome), P("@desc", c.Descricao), P("@ativo", c.Ativo), P("@id", c.Id));
        AuditoriaDAO.Registrar("ALTERAR", "categorias", c.Id, c.Nome);
    }

    /// <summary>Exclui a categoria ou, se houver produtos vinculados, apenas a inativa.</summary>
    public bool Excluir(int id)
    {
        bool excluido = ExcluirOuInativar("categorias", "id_categoria", id);
        AuditoriaDAO.Registrar(excluido ? "EXCLUIR" : "INATIVAR", "categorias", id, null);
        return excluido;
    }
}
