using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>Perfis de acesso e suas permissões (relacionamento N:N perfil_permissao).</summary>
public class PerfilDAO : BaseDAO
{
    public List<Perfil> Listar()
        => Consultar("SELECT * FROM perfis ORDER BY id_perfil", r => new Perfil
        {
            Id = r.Inteiro("id_perfil"),
            Nome = r.Texto("nome"),
            Descricao = r.TextoOuNulo("descricao")
        });

    public List<PermissaoAcesso> ListarPermissoes()
        => Consultar("SELECT * FROM permissoes ORDER BY descricao", r => new PermissaoAcesso
        {
            Id = r.Inteiro("id_permissao"),
            Codigo = r.Texto("codigo"),
            Descricao = r.Texto("descricao")
        });

    public List<int> ListarIdsPermissao(int idPerfil)
        => Consultar("SELECT id_permissao FROM perfil_permissao WHERE id_perfil = @id",
                     r => r.Inteiro("id_permissao"), P("@id", idPerfil));

    public List<string> ListarCodigosPermissao(int idPerfil)
        => Consultar(@"SELECT p.codigo FROM perfil_permissao pp
                       JOIN permissoes p ON p.id_permissao = pp.id_permissao
                       WHERE pp.id_perfil = @id", r => r.Texto("codigo"), P("@id", idPerfil));

    /// <summary>Substitui as permissões do perfil (transação).</summary>
    public void SalvarPermissoes(int idPerfil, IEnumerable<int> idsPermissao)
    {
        var ids = idsPermissao.ToList();
        EmTransacao((c, t) =>
        {
            using (var cmd = Comando(c, t, "DELETE FROM perfil_permissao WHERE id_perfil=@perfil", P("@perfil", idPerfil)))
                cmd.ExecuteNonQuery();
            foreach (var id in ids)
            {
                using var cmd = Comando(c, t, "INSERT INTO perfil_permissao (id_perfil, id_permissao) VALUES (@perfil, @perm)",
                                        P("@perfil", idPerfil), P("@perm", id));
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("ALTERAR", "perfil_permissao", idPerfil, $"{ids.Count} permissões", c, t);
        });
    }
}
