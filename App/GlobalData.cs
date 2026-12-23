// NÃO ALTERE ESTE ARQUIVO.
// No upload, o Painel do Parceiro troca este arquivo inteiro pelo de produção, que busca no Painel
// a conexão da licença que abriu o app. Esta versão só existe para o projeto compilar e rodar no
// seu computador: ela devolve a conexão que você preencheu no appsettings.Local.json.
//
// Para ver no seu computador a tela de quem ainda não contratou o usuário de banco de dados,
// abra o app com ?token=sem-usuario

namespace Template.Pages
{
    public class GlobalData
    {
        public static string? ApplicationToken { get; set; }
        public static string? DbHost { get; set; }
        public static string? DBUser { get; set; }
        public static string? DBPassword { get; set; }
        public static string? DBName { get; set; }

        public static Task FetchDbAccessInfoAsync(string token)
        {
            var configuracao = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddJsonFile("appsettings.Local.json", optional: true)
                .Build()
                .GetSection("MongoConnection");

            if (token == "sem-usuario")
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
