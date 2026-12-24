using System.Collections.Concurrent;
using MongoDB.Driver;
using Template.Pages;

namespace VendaERP.Core.Security
{
    public enum SituacaoLicenca
    {
        /// <summary>O app está liberado para a licença e a conexão está pronta.</summary>
        Liberada,
        /// <summary>A licença existe, mas o parceiro ainda não liberou este app para ela.</summary>
        AppNaoLiberado,
        /// <summary>O app foi aberto sem passar pelo menu do ERP, ou com um token que o Painel não reconhece.</summary>
        SemSessao,
        /// <summary>O Painel não respondeu. Nada foi decidido sobre a licença.</summary>
        PainelIndisponivel,
        /// <summary>Só no seu computador: o appsettings.Local.json ainda está sem a conexão.</summary>
        ConexaoLocalVazia
    }

    /// <summary>
    /// Quem está usando o app. O ERP informa o usuário no token que abre o app.
    /// Use LicencaMiddleware.UsuarioAtual(HttpContext) para ler, e [SomenteAdministrador] para restringir telas.
    /// </summary>
    public class UsuarioDoErp
    {
        /// <summary>Id do usuário no ERP. Serve de chave se o seu app guardar permissões ou preferências por usuário.</summary>
        public string Id { get; init; } = string.Empty;
        public string Nome { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        /// <summary>Verdadeiro para o usuário gerenciador da conta (o administrador da licença).</summary>
        public bool Administrador { get; init; }
    }

    public class AcessoDaLicenca
    {
        public SituacaoLicenca Situacao { get; init; }
        public IMongoDatabase? Banco { get; init; }
        /// <summary>Token de sessão: é o que fica no cookie e identifica esta licença e este usuário no Painel.</summary>
        public string? Token { get; init; }
        /// <summary>Nulo quando o app foi aberto com o token antigo, que não diz quem é o usuário.</summary>
        public UsuarioDoErp? Usuario { get; init; }
        /// <summary>Onde ficam a logomarca e as cores do parceiro desta licença. Quem usa é o VisualDoParceiro.</summary>
        public string? VisualUrl { get; init; }
        internal string? Conexao { get; init; }
        internal DateTime ValidoAte { get; init; }

        /// <summary>Preenchido depois que o usuário pediu a liberação ao parceiro.</summary>
        public DateTime? PedidoEnviadoEm { get; set; }
        public string? Parceiro { get; set; }
    }

    /// <summary>
    /// Guarda uma conexão por licença. Cada requisição recebe a conexão da licença que está na
    /// sessão do navegador, e nunca a da última licença que abriu o app.
    /// </summary>
    public class ConexoesPorLicenca
    {
        private static readonly TimeSpan ValidadeLiberada = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan ValidadeSemUsuario = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan ValidadeSemSessao = TimeSpan.FromMinutes(5);
        private const int LimiteDeLicencasEmMemoria = 5000;

        private readonly ConcurrentDictionary<string, AcessoDaLicenca> _porToken = new();

        // O GlobalData guarda a resposta do Painel em variáveis únicas do processo. A consulta e a
        // leitura dessas variáveis acontecem dentro desta trava, uma licença por vez, para que a
        // resposta de uma licença nunca seja lida como se fosse de outra.
        private static readonly object _trava = new();

        public AcessoDaLicenca Obter(string token)
        {
            if (_porToken.TryGetValue(token, out var atual) && atual.ValidoAte > DateTime.UtcNow)
                return atual;

            // Quem já está liberado não espera a fila: se outra licença está sendo consultada agora,
            // segue com a conexão que já tinha e confere de novo na próxima requisição.
            if (atual?.Situacao == SituacaoLicenca.Liberada)
            {
                if (!Monitor.TryEnter(_trava))
                    return atual;
            }
            else
            {
                Monitor.Enter(_trava);
            }

            try
            {
                if (_porToken.TryGetValue(token, out atual) && atual.ValidoAte > DateTime.UtcNow)
                    return atual;

                var novo = Consultar(token, atual);

                if (novo.Situacao == SituacaoLicenca.PainelIndisponivel)
                {
                    // Sem resposta do Painel, quem já estava liberado continua usando a conexão que tinha.
                    return atual?.Situacao == SituacaoLicenca.Liberada ? atual : novo;
                }

                if (atual != null)
                {
                    novo.PedidoEnviadoEm = atual.PedidoEnviadoEm;
                    novo.Parceiro = atual.Parceiro;
                }

                if (_porToken.Count >= LimiteDeLicencasEmMemoria)
                    RemoverVencidos();

                // Com o token assinado, o Painel devolve o token de sessão: é ele que vai para o cookie e que
                // identifica o acesso daqui em diante. O link do ERP vale uma vez só e não fica guardado.
                // Na renovação da sessão, o token anterior continua valendo até vencer.
                var chave = novo.Token ?? token;
                _porToken[chave] = novo;
                if (chave != token && atual != null)
                    _porToken[token] = novo;
                return novo;
            }
            finally
            {
                Monitor.Exit(_trava);
            }
        }

        public AcessoDaLicenca Local(DBSettings configuracao)
        {
            if (string.IsNullOrWhiteSpace(configuracao.DbHost) || string.IsNullOrWhiteSpace(configuracao.DBUser) || string.IsNullOrWhiteSpace(configuracao.DBName))
                return new AcessoDaLicenca { Situacao = SituacaoLicenca.ConexaoLocalVazia };

            return _porToken.GetOrAdd("(local)", _ =>
            {
                var conexao = MontarConexao(configuracao.DBUser, configuracao.DBPassword, configuracao.DbHost, configuracao.DBName);
                return new AcessoDaLicenca
                {
                    Situacao = SituacaoLicenca.Liberada,
                    Banco = new MongoClient(conexao).GetDatabase(configuracao.DBName),
                    Conexao = conexao,
                    ValidoAte = DateTime.MaxValue,
                    // No seu computador não há ERP: o usuário é simulado, como administrador.
                    Usuario = new UsuarioDoErp { Id = "local", Nome = "Usuário local", Administrador = true },
                    VisualUrl = configuracao.VisualUrl
                };
            });
        }

        public void RegistrarPedido(string token, string? parceiro)
        {
            if (_porToken.TryGetValue(token, out var acesso))
            {
                acesso.PedidoEnviadoEm = DateTime.Now;
                acesso.Parceiro = parceiro;
            }
        }

        private static AcessoDaLicenca Consultar(string token, AcessoDaLicenca? anterior)
        {
            GlobalData.DbHost = null;
            GlobalData.DBUser = null;
            GlobalData.DBPassword = null;
            GlobalData.DBName = null;
            GlobalData.TokenDeSessao = null;
            GlobalData.UsuarioId = null;
            GlobalData.UsuarioNome = null;
            GlobalData.UsuarioEmail = null;
            GlobalData.UsuarioAdministrador = false;
            GlobalData.VisualUrl = null;

            try
            {
                GlobalData.FetchDbAccessInfoAsync(token).GetAwaiter().GetResult();
            }
            catch
            {
                return new AcessoDaLicenca { Situacao = SituacaoLicenca.PainelIndisponivel, Token = token };
            }

            var host = GlobalData.DbHost;
            var usuario = GlobalData.DBUser;
            var senha = GlobalData.DBPassword;
            var banco = GlobalData.DBName;

            // Com o token assinado, o Painel devolve o token de sessão e diz quem é o usuário.
            var tokenDeSessao = string.IsNullOrEmpty(GlobalData.TokenDeSessao) ? token : GlobalData.TokenDeSessao;
            var usuarioDoErp = string.IsNullOrEmpty(GlobalData.UsuarioId) ? null : new UsuarioDoErp
            {
                Id = GlobalData.UsuarioId,
                Nome = GlobalData.UsuarioNome ?? string.Empty,
                Email = GlobalData.UsuarioEmail ?? string.Empty,
                Administrador = GlobalData.UsuarioAdministrador
            };

            // O GlobalData de produção engole o erro de comunicação e deixa tudo como estava: nulo.
            if (host == null && usuario == null && banco == null)
                return new AcessoDaLicenca { Situacao = SituacaoLicenca.PainelIndisponivel, Token = token };

            if (string.IsNullOrEmpty(banco))
                return new AcessoDaLicenca { Situacao = SituacaoLicenca.SemSessao, Token = token, ValidoAte = DateTime.UtcNow.Add(ValidadeSemSessao) };

            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(host))
                return new AcessoDaLicenca { Situacao = SituacaoLicenca.AppNaoLiberado, Token = tokenDeSessao, Usuario = usuarioDoErp, ValidoAte = DateTime.UtcNow.Add(ValidadeSemUsuario) };

            var conexao = MontarConexao(usuario, senha ?? string.Empty, host, banco);

            // Mesma conexão de antes: reaproveita o cliente em vez de abrir outro.
            var cliente = anterior?.Conexao == conexao && anterior.Banco != null ? anterior.Banco.Client : new MongoClient(conexao);

            return new AcessoDaLicenca
            {
                Situacao = SituacaoLicenca.Liberada,
                Banco = cliente.GetDatabase(banco),
                Conexao = conexao,
                Token = tokenDeSessao,
                Usuario = usuarioDoErp,
                VisualUrl = GlobalData.VisualUrl,
                ValidoAte = DateTime.UtcNow.Add(ValidadeLiberada)
            };
        }

        private static string MontarConexao(string usuario, string senha, string host, string banco)
        {
            return string.Format("mongodb+srv://{0}:{1}@{2}/{3}?readPreference=primaryPreferred&ssl=false&connectTimeoutMS=350000",
                Uri.EscapeDataString(usuario),
                Uri.EscapeDataString(senha),
                host,
                banco);
        }

        private void RemoverVencidos()
        {
            var agora = DateTime.UtcNow;
            foreach (var item in _porToken)
            {
                if (item.Value.ValidoAte <= agora)
                    _porToken.TryRemove(item.Key, out _);
            }
        }
    }
}
