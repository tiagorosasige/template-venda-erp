# Como o app sabe de quem é o acesso
```
O ERP abre o app com ?token=... no endereço. O token é assinado, vale poucos minutos e diz a licença,
o usuário e o app. O LicencaMiddleware confere o token no Painel, guarda o token de sessão em um
cookie, tira o token do endereço e entrega ao DBAccess o banco daquela licença. Os links internos
do app funcionam sem token. Quem chega sem sessão não entra. A sessão dura 12 horas e é renovada
enquanto o app estiver em uso.

No seu computador não há token: o app usa a conexão do appsettings.Local.json.
Copie o appsettings.Local.exemplo.json para appsettings.Local.json e preencha com o usuário de banco
da sua conta de teste. Esse arquivo o Git ignora e ele não entra na publicação. Não o inclua no .zip.

Licença que não tem este app vinculado no Painel não abre o app: vê a tela de pedido de liberação
(Views/Licenca/Aviso.cshtml), dá ciência e o pedido segue para o parceiro no Painel.
Para ver essa tela no seu computador, abra o app com ?token=nao-liberado
```
# Quem é o usuário
```
using VendaERP.Core.Security;

var usuario = LicencaMiddleware.UsuarioAtual(HttpContext);   // Id, Nome, Email, Administrador

[SomenteAdministrador]                                       // só o administrador da conta entra
public IActionResult Configuracoes() { ... }

O administrador é o usuário gerenciador da conta no ERP. Para regras mais finas, use o Id do usuário
como chave de uma coleção de permissões do seu app.
No seu computador o usuário é simulado como administrador. Para ver o app como um usuário comum,
abra com ?token=usuario-comum
```
# Teste e homologação
```
O upload no Painel não troca a versão que os seus clientes usam. Ele cria a versão de teste, que abre
pelo menu do ERP só na sua licença de parceiro e na sua licença de demonstração. Os clientes só
recebem a versão nova depois que o Venda ERP homologa o app.
```
# Arquivos que você não deve alterar
```
GlobalData.cs                               (o Painel troca este arquivo no upload)
Program.cs                                  (pode acrescentar serviços; não remova o LicencaMiddleware)
VendaERP.Core/Security/                     (sessão, conexão por licença e tela de pedido)
VendaERP.Core/_Helpers/NAO_ALTERAR_DBSettings.cs
```
# Busca por texto
```
Use BuscaTexto em toda busca digitada pelo usuário. Ela ignora acento ("jose" acha "José da Silva") e acha
CPF, CNPJ e telefone com ou sem pontuação.

var filtro = BuscaTexto.Filtro<DtoPessoa>(busca, x => x.NomeFantasia, x => x.RazaoSocial, x => x.CNPJ_CPF);
```
# Duas pessoas no mesmo cadastro
```
As classes das coleções do app herdam de EntidadeDoApp. A tela guarda a Versao que mostrou e a devolve ao salvar.
Se outra pessoa alterou nesse meio-tempo, nada é gravado e a tela avisa.

var usuario = LicencaMiddleware.UsuarioAtual(HttpContext);
var gravou = colecao.AlterarSeNaoMudou(id, versao, usuario, Builders<Visita>.Update.Set(x => x.Motivo, motivo));

ExcluirSeNaoMudou tira o documento das telas, mas ele continua no banco com quem excluiu e quando. Por isso toda
consulta usa GravacaoSegura.NaoExcluidos<Visita>(). Incluir não grava duas vezes o mesmo formulário.
```
# Visual do ERP do parceiro
```
O app abre com a logomarca e as cores que o parceiro da licença configurou no Painel. No CSS do app use as variáveis
--padrao, --padrao_letra, --receita, --receita_letra, --perigo e --texto_marca, nunca uma cor de marca fixa.
Para ver o seu visual no computador, preencha "VisualUrl" no appsettings.Local.json.
```
# Datas e números
```
HorarioDeBrasilia.Hoje() é o dia de hoje no Brasil; DateTime.Now e DateTime.Today usam o relógio do servidor.
Campo decimal ou double de formulário aceita "1.234,56". Use <input type="text" inputmode="decimal">.
```
# Bibliotecas de tela
```
Bootstrap 5.3, Bootstrap Icons e jQuery 3, todos em wwwroot/lib. Não inclua outra versão nem endereço externo.
O CSS do app fica em wwwroot/css/site.css, que carrega por último.
```
# Declaração de variaveis padrão
```
Acesso ao banco de dados: private readonly DBAccess _db;
```
# Repositorios disponíveis para o acesso ao banco de dados
```
_db.repositoryAgenda
_db.repositoryAtributos
_db.repositoryBanco
_db.repositoryBoleto
_db.repositoryBoletoRemessa
_db.repositoryCentroCusto
_db.repositoryCheque
_db.repositoryContrato
_db.repositoryContratoTipo
_db.repositoryCotacao
_db.repositoryCotacaoCotista
_db.repositoryCotacaoItem
_db.repositoryCotacaoItemCotado
_db.repositoryDeposito
_db.repositoryDepositoProduto
_db.repositoryDepositoProdutoLote
_db.repositoryEquipamentos
_db.repositoryEstoqueEntrada
_db.repositoryEstoqueMovEntreDeposito
_db.repositoryEstoqueMovEntreDepositoProduto
_db.repositoryEstoqueProdutoStatus
_db.repositoryEstoqueSaida
_db.repositoryEstoqueUnidade
_db.repositoryEtapa
_db.repositoryFormaPagamento
_db.repositoryGrupoDRE
_db.repositoryInitNFesMultiVendas
_db.repositoryLancamento
_db.repositoryLancamentoGrupo
_db.repositoryLinhaProducao
_db.repositoryLog
_db.repositoryLogMDFe
_db.repositoryLogNFe
_db.repositoryLogNFSe
_db.repositoryLogOFX
_db.repositoryLogOrdemServiço
_db.repositoryLogRetornoRemessa
_db.repositoryNotaEntrada
_db.repositoryNotaEntradaDuplicata
_db.repositoryNotaEntradaProduto
_db.repositoryOportunidade
_db.repositoryOportunidadeEvento
_db.repositoryOrdemCompra
_db.repositoryOrdemCompraItem
_db.repositoryOrdemExpedicao
_db.repositoryOrdemExpedicaoItem
_db.repositoryOrdemProducao
_db.repositoryOrdemProducaoCheckList
_db.repositoryOrdemProducaoComposicao
_db.repositoryOrdemProducaoHistorico
_db.repositoryOrdemProducaoStatus
_db.repositoryOrdemServico
_db.repositoryPessoa
_db.repositoryPessoaContato
_db.repositoryPessoaGrupo
_db.repositoryPlanoDeConta
_db.repositoryProcesso
_db.repositoryProcessoProdutivo
_db.repositoryProduto
_db.repositoryProdutoAttributo
_db.repositoryProdutoCaracteristica
_db.repositoryProdutoCatalogo
_db.repositoryProdutoCategoria
_db.repositoryProdutoComposto
_db.repositoryProdutoFaturamentoParcial
_db.repositoryProdutoGrade
_db.repositoryProdutoImagem
_db.repositoryProdutoMarca
_db.repositoryProdutoOpcoesAlimenticio
_db.repositoryProdutoPreco
_db.repositoryProdutoQualidade
_db.repositoryProdutoSimilar
_db.repositoryProdutoTabelaPreco
_db.repositoryProdutoTamanho
_db.repositoryProjeto
_db.repositoryRetornosBancarios
_db.repositoryTransferenciaBancaria
_db.repositoryVale
_db.repositoryVenda
_db.repositoryVendaAgrupamento
_db.repositoryVendaCategoria
_db.repositoryVendaEquipamento
_db.repositoryVendaLaudo
_db.repositoryVendaMeta
_db.repositoryVendaProduto
_db.repositoryVendaRapida
_db.repositoryVendaStatus
_db.repositoryVendaTerceiros
_db.repositoryVendaVeiculo
```