using System.Globalization;
using PapelariaApp.Forms;
using PapelariaApp.Util;

namespace PapelariaApp;

/// <summary>Ponto de entrada da aplicação.</summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Configurações gerais: cultura brasileira (moeda/datas) e licença do QuestPDF
        var cultura = new CultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

        ApplicationConfiguration.Initialize();

        // Tratamento global de exceções não capturadas
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Mensagem.Erro("Erro inesperado:\n\n" + e.Exception.Message);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Mensagem.Erro("Erro fatal:\n\n" + (e.ExceptionObject as Exception)?.Message);

        // Modo especial: gera as capturas de tela usadas no README
        int idx = Array.IndexOf(args, "--screenshots");
        if (idx >= 0)
        {
            var pasta = args.Length > idx + 1 ? args[idx + 1] : Path.Combine(AppContext.BaseDirectory, "screenshots");
            CapturaTelas.Executar(pasta);
            return;
        }

        // Modo especial: teste automatizado das regras de negócio
        idx = Array.IndexOf(args, "--autoteste");
        if (idx >= 0)
        {
            var saida = args.Length > idx + 1 ? args[idx + 1] : Path.Combine(AppContext.BaseDirectory, "autoteste.txt");
            Environment.ExitCode = AutoTeste.Executar(saida);
            return;
        }

        // Ciclo login -> tela principal (permite "Sair / trocar usuário")
        while (true)
        {
            using (var login = new FrmLogin())
            {
                if (login.ShowDialog() != DialogResult.OK) break;
            }

            bool logout;
            using (var principal = new FrmPrincipal())
            {
                principal.ShowDialog();
                logout = principal.Logout;
            }
            Sessao.Encerrar();
            if (!logout) break;
        }
    }
}
