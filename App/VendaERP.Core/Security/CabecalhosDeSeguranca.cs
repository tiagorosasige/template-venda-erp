namespace VendaERP.Core.Security
{
    /// <summary>
    /// Cabeçalhos de segurança de todas as respostas do app.
    /// O ERP abre o app em uma aba nova, e não dentro de outra página, então nenhum outro site
    /// precisa (nem pode) embutir o app. O próprio app continua podendo usar iframe das suas telas.
    /// </summary>
    public class CabecalhosDeSeguranca
    {
        private readonly RequestDelegate _proximo;

        public CabecalhosDeSeguranca(RequestDelegate proximo)
        {
            _proximo = proximo;
        }

        public Task InvokeAsync(HttpContext contexto)
        {
            var cabecalhos = contexto.Response.Headers;

            // Impede que outro site mostre o app dentro de uma página dele para induzir cliques.
            cabecalhos["X-Frame-Options"] = "SAMEORIGIN";
            cabecalhos["Content-Security-Policy"] = "frame-ancestors 'self'; object-src 'none'; base-uri 'self'";

            // O navegador não tenta adivinhar o tipo de um arquivo enviado.
            cabecalhos["X-Content-Type-Options"] = "nosniff";

            // O endereço das telas do app não vaza para os sites que ele abrir.
            cabecalhos["Referrer-Policy"] = "no-referrer";

            return _proximo(contexto);
        }
    }
}
