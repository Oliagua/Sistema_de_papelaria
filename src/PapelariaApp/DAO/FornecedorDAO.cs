using MySqlConnector;
using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>Acesso a dados da tabela fornecedores.</summary>
public class FornecedorDAO : BaseDAO
{
    private static Fornecedor Mapear(MySqlDataReader r) => new()
    {
        Id = r.Inteiro("id_fornecedor"),
        RazaoSocial = r.Texto("razao_social"),
        NomeFantasia = r.TextoOuNulo("nome_fantasia"),
        Cnpj = r.Texto("cnpj"),
        Email = r.TextoOuNulo("email"),
        Telefone = r.TextoOuNulo("telefone"),
        Contato = r.TextoOuNulo("contato"),
        Cidade = r.TextoOuNulo("cidade"),
        Uf = r.TextoOuNulo("uf"),
        Ativo = r.Logico("ativo")
    };

    public List<Fornecedor> Listar(string? filtro = null, bool somenteAtivos = false)
    {
        const string sql = @"
            SELECT * FROM fornecedores
            WHERE (@filtro IS NULL OR razao_social LIKE @filtro OR nome_fantasia LIKE @filtro
                   OR cnpj LIKE @filtro OR cidade LIKE @filtro OR contato LIKE @filtro)
              AND (@ativos = 0 OR ativo = 1)
            ORDER BY razao_social";
        return Consultar(sql, Mapear,
            P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"),
            P("@ativos", somenteAtivos ? 1 : 0));
    }

    public int Inserir(Fornecedor f)
    {
        const string sql = @"
            INSERT INTO fornecedores (razao_social, nome_fantasia, cnpj, email, telefone, contato, cidade, uf, ativo)
            VALUES (@razao, @fantasia, @cnpj, @email, @tel, @contato, @cidade, @uf, @ativo);
            SELECT LAST_INSERT_ID();";
        var id = Convert.ToInt32(Escalar(sql, Parametros(f)));
        AuditoriaDAO.Registrar("INSERIR", "fornecedores", id, f.RazaoSocial);
        return id;
    }

    public void Atualizar(Fornecedor f)
    {
        const string sql = @"
            UPDATE fornecedores SET razao_social=@razao, nome_fantasia=@fantasia, cnpj=@cnpj, email=@email,
                   telefone=@tel, contato=@contato, cidade=@cidade, uf=@uf, ativo=@ativo
            WHERE id_fornecedor=@id";
        Executar(sql, Parametros(f).Append(P("@id", f.Id)).ToArray());
        AuditoriaDAO.Registrar("ALTERAR", "fornecedores", f.Id, f.RazaoSocial);
    }

    public bool Excluir(int id)
    {
        bool excluido = ExcluirOuInativar("fornecedores", "id_fornecedor", id);
        AuditoriaDAO.Registrar(excluido ? "EXCLUIR" : "INATIVAR", "fornecedores", id, null);
        return excluido;
    }

    private static MySqlParameter[] Parametros(Fornecedor f) => new[]
    {
        P("@razao", f.RazaoSocial), P("@fantasia", f.NomeFantasia), P("@cnpj", f.Cnpj), P("@email", f.Email),
        P("@tel", f.Telefone), P("@contato", f.Contato), P("@cidade", f.Cidade),
        P("@uf", f.Uf?.ToUpperInvariant()), P("@ativo", f.Ativo)
    };
}
