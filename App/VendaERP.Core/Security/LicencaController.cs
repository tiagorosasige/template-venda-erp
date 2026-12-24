using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace VendaERP.Core.Security
{
    public class AvisoDaLicenca
    {
        public SituacaoLicenca Situacao { get; set; }
        public DateTime? PedidoEnviadoEm { get; set; }
        public string? Parceiro { get; set; }
        public string? Erro { get; set; }
    }

    /// <summary>
    /// Telas que aparecem no lugar do app quando a licença não tem banco de dados liberado.
    /// A principal é o pedido de liberação do app ao parceiro.
    /// </summary>
    public class LicencaController : Controller
    {
        private const string EnderecoDoPedido = "https://apipainel.vendaerp.com.br/api/DbCredentials/SolicitarUsuarioBanco";

        private readonly ConexoesPorLicenca _conexoes;
        private readonly IHttpClientFactory _http;
        private readonly ILogger<LicencaController> _logger;

        public LicencaController(ConexoesPorLicenca conexoes, IHttpClientFactory http, ILogger<LicencaController> logger)
        {
            _conexoes = conexoes;
            _http = http;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Aviso()
        {
            var acesso = LicencaMiddleware.AcessoAtual(HttpContext);
            if (acesso == null || acesso.Situacao == SituacaoLicenca.Liberada)
                return Redirect("~/");

            return Mostrar(acesso, null);
        }

        /// <summary>
        /// O site.js pergunta antes de enviar um formulário. Com a sessão vencida, o envio não sai e o que a pessoa
        /// digitou continua na tela.
        /// </summary>
        [HttpGet]
        public IActionResult Sessao()
        {
            Response.Headers.CacheControl = "no-store";
            return LicencaMiddleware.AcessoAtual(HttpContext)?.Situacao == SituacaoLicenca.Liberada
                ? NoContent()
                : StatusCode(StatusCodes.Status401Unauthorized);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Solicitar(bool ciente)
        {
            var acesso = LicencaMiddleware.AcessoAtual(HttpContext);
            if (acesso == null || acesso.Situacao == SituacaoLicenca.Liberada)
                return Redirect("~/");

            if (acesso.Situacao != SituacaoLicenca.AppNaoLiberado || string.IsNullOrEmpty(acesso.Token))
                return Mostrar(acesso, null);

            if (acesso.PedidoEnviadoEm != null)
                return RedirectToAction(nameof(Aviso));

            if (!ciente)
                return Mostrar(acesso, "Marque a caixa de ciência para enviar o pedido.");

            try
            {
                var cliente = _http.CreateClient();
                cliente.Timeout = TimeSpan.FromSeconds(15);

                var resposta = await cliente.PostAsJsonAsync(EnderecoDoPedido, new
                {
                    Token = acesso.Token,
                    Host = Request.Host.Host,
                    Ciente = true
                });

                if (!resposta.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Pedido de liberação recusado pelo Painel: HTTP {Status}", (int)resposta.StatusCode);
                    return Mostrar(acesso, "Não foi possível registrar o pedido agora. Tente de novo em alguns minutos ou fale com o suporte do seu parceiro.");
                }

                var registro = await resposta.Content.ReadFromJsonAsync<RespostaDoPedido>();
                if (registro == null || !registro.Registrado)
                    return Mostrar(acesso, "Não foi possível registrar o pedido agora. Tente de novo em alguns minutos ou fale com o suporte do seu parceiro.");

                _conexoes.RegistrarPedido(acesso.Token, registro.Parceiro);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao enviar o pedido de liberação ao Painel");
                return Mostrar(acesso, "Não foi possível registrar o pedido agora. Tente de novo em alguns minutos ou fale com o suporte do seu parceiro.");
            }

            return RedirectToAction(nameof(Aviso));
        }

        private IActionResult Mostrar(AcessoDaLicenca acesso, string? erro)
        {
            Response.StatusCode = acesso.Situacao switch
            {
                SituacaoLicenca.AppNaoLiberado => StatusCodes.Status403Forbidden,
                SituacaoLicenca.SemSessao => StatusCodes.Status401Unauthorized,
                SituacaoLicenca.PainelIndisponivel => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status200OK
            };
            Response.Headers.CacheControl = "no-store";

            return View("~/Views/Licenca/Aviso.cshtml", new AvisoDaLicenca
            {
                Situacao = acesso.Situacao,
                PedidoEnviadoEm = acesso.PedidoEnviadoEm,
                Parceiro = acesso.Parceiro,
                Erro = erro
            });
        }

        private class RespostaDoPedido
        {
            public bool Registrado { get; set; }
            public string? Parceiro { get; set; }
        }
    }
}
