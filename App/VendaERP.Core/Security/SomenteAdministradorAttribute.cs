using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace VendaERP.Core.Security
{
    /// <summary>
    /// Deixa um controller inteiro, ou uma ação, só para o administrador da licença (o usuário gerenciador da
    /// conta no ERP). Os outros usuários recebem 403.
    ///
    ///     [SomenteAdministrador]
    ///     public IActionResult Configuracoes() { ... }
    ///
    /// Para regras mais finas, leia LicencaMiddleware.UsuarioAtual(HttpContext) e decida no seu código: o Id do
    /// usuário é estável e pode ser a chave de uma coleção de permissões do seu app.
    ///
    /// Só o token assinado do ERP diz quem é o usuário. Enquanto o app for aberto com o token antigo, o usuário
    /// é desconhecido e a área restrita fica fechada para todos.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class SomenteAdministradorAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext contexto)
        {
            if (LicencaMiddleware.UsuarioAtual(contexto.HttpContext)?.Administrador == true)
                return;

            contexto.Result = new ContentResult
            {
                StatusCode = StatusCodes.Status403Forbidden,
                ContentType = "text/plain; charset=utf-8",
                Content = "Esta área é só para o administrador da conta."
            };
        }
    }
}
