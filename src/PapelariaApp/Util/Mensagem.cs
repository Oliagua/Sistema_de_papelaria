using PapelariaApp.DAO;

namespace PapelariaApp.Util;

/// <summary>
/// Padroniza as caixas de mensagem e o tratamento de exceções na interface.
/// </summary>
public static class Mensagem
{
    public static void Info(string texto, string titulo = "Papelaria")
        => MessageBox.Show(texto, titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Aviso(string texto, string titulo = "Atenção")
        => MessageBox.Show(texto, titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void Erro(string texto, string titulo = "Erro")
        => MessageBox.Show(texto, titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static bool Confirmar(string texto, string titulo = "Confirmação")
        => MessageBox.Show(texto, titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>
    /// Executa uma ação da interface tratando os tipos de exceção esperados:
    /// validação (foca o campo), erros de banco (mensagem amigável) e erros inesperados.
    /// Retorna true se a ação foi concluída sem erros.
    /// </summary>
    public static bool Executar(Action acao)
    {
        try
        {
            Cursor.Current = Cursors.WaitCursor;
            acao();
            return true;
        }
        catch (ValidacaoException ex)
        {
            Aviso(ex.Message, "Validação");
            ex.Campo?.Focus();
        }
        catch (DaoException ex)
        {
            Erro(ex.Message, "Banco de dados");
        }
        catch (OperationCanceledException)
        {
            // usuário desistiu da operação (ex.: respondeu "Não" a uma confirmação)
        }
        catch (Exception ex)
        {
            Erro("Ocorreu um erro inesperado:\n\n" + ex.Message);
        }
        finally
        {
            Cursor.Current = Cursors.Default;
        }
        return false;
    }
}
