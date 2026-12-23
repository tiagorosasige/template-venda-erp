using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace VendaERP.Core.Security
{
    /// <summary>
    /// Decide, a cada requisição, de qual licença é o acesso.
    /// O ERP abre o app com ?token=...; o token é conferido no Painel, vira um cookie de sessão e sai do endereço.
    /// Dali em diante os links internos funcionam sem token, e quem chega sem sessão não entra.
    /// </summary>
    public class LicencaMiddleware
    {
        public const string NomeDoCookie = "vendaerp_licenca";
        private const string ChaveDoAcesso = "VendaERP.AcessoDaLicenca";
        private const int TamanhoMaximoDoToken = 1024;

        private readonly RequestDelegate _proximo;

        public LicencaMiddleware(RequestDelegate proximo)
        {
            _proximo = proximo;
        }

        public static AcessoDaLicenca? AcessoAtual(HttpContext? contexto)
        {
            return contexto?.Items[ChaveDoAcesso] as AcessoDaLicenca;
        }

        /// <summary>
        /// Quem está usando o app, ou nulo quando o app foi aberto com o token antigo, que não diz quem é o usuário.
        /// </summary>
        public static UsuarioDoErp? UsuarioAtual(HttpContext? contexto)
        {
            return AcessoAtual(contexto)?.Usuario;
        }

        public static IMongoDatabase BancoAtual(HttpContext? contexto)
        {
            return AcessoAtual(contexto)?.Banco
                ?? throw new InvalidOperationException("Esta requisição não tem uma licença com banco de dados liberado.");
        }

        public async Task InvokeAsync(HttpContext contexto, ConexoesPorLicenca conexoes, IOptions<DBSettings> conexaoLocal, IWebHostEnvironment ambiente)
        {
            var requisicao = contexto.Request;

            string? token = null;
            var veioPeloEndereco = false;

            if (requisicao.Query.TryGetValue("token", out var tokenDaUrl) && !string.IsNullOrWhiteSpace(tokenDaUrl))
            {
                // O token antigo vem em base64 sem codificar: o "+" chega como espaço.
                var recebido = tokenDaUrl.ToString().Replace(' ', '+');
                if (recebido.Length <= TamanhoMaximoDoToken)
                {
                    token = recebido;
                    veioPeloEndereco = true;
                }
            }

            if (token == null)
                requisicao.Cookies.TryGetValue(NomeDoCookie, out token);

            AcessoDaLicenca acesso;
            if (!string.IsNullOrEmpty(token) && token.Length <= TamanhoMaximoDoToken)
                acesso = conexoes.Obter(token);
            else if (ambiente.IsDevelopment())
                acesso = conexoes.Local(conexaoLocal.Value);
            else
                acesso = new AcessoDaLicenca { Situacao = SituacaoLicenca.SemSessao };

            // O cookie guarda o token de sessão. O link que o ERP gera vale poucos minutos: o Painel o troca por um
            // token de sessão e renova esse token enquanto o app estiver em uso.
            var tokenDaSessao = acesso.Token ?? token;
            if (!string.IsNullOrEmpty(tokenDaSessao) && (veioPeloEndereco || tokenDaSessao != token))
            {
                contexto.Response.Cookies.Append(NomeDoCookie, tokenDaSessao, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = !ambiente.IsDevelopment(),
                    SameSite = SameSiteMode.Lax,
                    IsEssential = true
                });
            }

            if (veioPeloEndereco && (HttpMethods.IsGet(requisicao.Method) || HttpMethods.IsHead(requisicao.Method)))
            {
                // Tira o token do endereço para ele não ficar no histórico nem ser copiado junto com o link.
                var semToken = requisicao.Query.Where(q => !string.Equals(q.Key, "token", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(q => q.Value, (q, valor) => new KeyValuePair<string, string?>(q.Key, valor));

                contexto.Response.Redirect(requisicao.PathBase + requisicao.Path + QueryString.Create(semToken));
                return;
            }

            contexto.Items[ChaveDoAcesso] = acesso;

            var naAreaDaLicenca = requisicao.Path.StartsWithSegments("/Licenca", StringComparison.OrdinalIgnoreCase);

            if (acesso.Situacao != SituacaoLicenca.Liberada && !naAreaDaLicenca)
            {
                // Nenhuma tela do app roda sem banco liberado: a requisição vira a tela de aviso.
                requisicao.Method = HttpMethods.Get;
                requisicao.Path = "/Licenca/Aviso";
                requisicao.QueryString = QueryString.Empty;
            }

            await _proximo(contexto);
        }
    }
}
