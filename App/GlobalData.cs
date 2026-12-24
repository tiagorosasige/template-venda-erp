// NÃO ALTERE ESTE ARQUIVO.
// No upload, o Painel do Parceiro troca este arquivo inteiro pelo de produção, que busca no Painel
// a conexão da licença que abriu o app. Esta versão só existe para o projeto compilar e rodar no
// seu computador: ela devolve a conexão que você preencheu no appsettings.Local.json.
//
// Para ver no seu computador a tela de quem ainda não tem este app liberado,
// abra o app com ?token=nao-liberado
//
// No seu computador o usuário é simulado como administrador da conta.
// Para ver o app como um usuário comum, abra com ?token=usuario-comum

namespace Template.Pages
{
    public class GlobalData
    {
        public static string? ApplicationToken { get; set; }
        public static string? DbHost { get; set; }
        public static string? DBUser { get; set; }
        public static string? DBPassword { get; set; }
        public static string? DBName { get; set; }

        // Em produção, o Painel preenche estes campos quando o ERP abre o app com o token assinado.
        public static string? TokenDeSessao { get; set; }
        public static string? UsuarioId { get; set; }
        public static string? UsuarioNome { get; set; }
        public static string? UsuarioEmail { get; set; }
        public static bool UsuarioAdministrador { get; set; }
        public static string? AppId { get; set; }
        // Endereço da logomarca e das cores do parceiro da licença.
        public static string? VisualUrl { get; set; }

        public static Task FetchDbAccessInfoAsync(string token)
        {
            var configuracao = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddJsonFile("appsettings.Local.json", optional: true)
                .Build()
                .GetSection("MongoConnection");

            var usuarioComum = token == "usuario-comum";
            TokenDeSessao = null;
            UsuarioId = usuarioComum ? "usuario-comum" : "administrador";
            UsuarioNome = usuarioComum ? "Usuário comum (simulado)" : "Administrador (simulado)";
            UsuarioEmail = string.Empty;
            UsuarioAdministrador = !usuarioComum;
            VisualUrl = configuracao["VisualUrl"];

            if (token == "nao-liberado")
            {
                DbHost = configuracao["DbHost"] ?? string.Empty;
                DBName = "simulacao";
                DBUser = string.Empty;
                DBPassword = string.Empty;
                return Task.CompletedTask;
            }

            DbHost = configuracao["DbHost"] ?? string.Empty;
            DBUser = configuracao["DBUser"] ?? string.Empty;
            DBPassword = configuracao["DBPassword"] ?? string.Empty;
            DBName = configuracao["DBName"] ?? string.Empty;

            return Task.CompletedTask;
        }
    }
}
