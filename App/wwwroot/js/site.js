// JavaScript comum a todas as telas do app.
$(function () {
    // Dicas que aparecem ao passar o mouse: data-bs-toggle="tooltip" title="..."
    $('[data-bs-toggle="tooltip"]').each(function () {
        bootstrap.Tooltip.getOrCreateInstance(this);
    });

    // Marca no menu a tela que está aberta.
    $('.menu-elements a[href]').filter(function () {
        return !this.hash && this.pathname === location.pathname;
    }).addClass('ativo').attr('aria-current', 'page').closest('.collapse').addClass('show');
});

// Envio dos formulários: um clique duplo não envia duas vezes, e sessão vencida ou falta de internet não apaga o
// que a pessoa digitou. Vale sozinho para todo <form method="post">.
(function () {
    var SESSAO = 'Sua sessão terminou. Abra o app de novo pelo ERP, em outra aba, e volte aqui para salvar: o que você digitou continua nesta tela.';
    var CONEXAO = 'Sem conexão no momento. Nada foi perdido: confira a internet e tente de novo.';

    function avisar(texto) {
        $('#aviso-de-envio').text(texto).toggleClass('d-none', !texto);
    }

    function botoes(formulario) {
        return $(formulario).find('button, input[type="submit"]').add($('[form="' + formulario.id + '"]').filter(function () { return formulario.id; }));
    }

    function liberar(formulario) {
        delete formulario.dataset.enviando;
        botoes(formulario).filter('[data-travado]').prop('disabled', false).removeAttr('data-travado');
        $(formulario).find('[data-do-botao]').remove();
    }

    document.addEventListener('submit', function (evento) {
        var formulario = evento.target;
        // Quem tratou o envio na própria tela (validação, confirmação ou $.post) já o cancelou.
        if (evento.defaultPrevented || (formulario.getAttribute('method') || '').toLowerCase() !== 'post') return;
        evento.preventDefault();
        if (formulario.dataset.enviando) return;
        formulario.dataset.enviando = '1';
        avisar('');

        // O botão que enviou também conta: nome, valor e endereço próprio.
        var botao = evento.submitter;
        if (botao && botao.name)
            $('<input type="hidden" data-do-botao>').attr('name', botao.name).val(botao.value).appendTo(formulario);
        if (botao && botao.hasAttribute('formaction'))
            formulario.action = botao.formAction;
        botoes(formulario).not(':disabled').attr('data-travado', '').prop('disabled', true);

        fetch(document.body.dataset.sessao, { cache: 'no-store', credentials: 'same-origin' })
            .then(function (resposta) {
                if (resposta.status === 401) {
                    liberar(formulario);
                    avisar(SESSAO);
                } else {
                    HTMLFormElement.prototype.submit.call(formulario);
                }
            })
            .catch(function () {
                liberar(formulario);
                avisar(CONEXAO);
            });
    });

    // Voltar do navegador devolve a página como estava, com os botões travados.
    window.addEventListener('pageshow', function () {
        document.querySelectorAll('form[data-enviando]').forEach(liberar);
    });

    $(document).ajaxError(function (_, resposta) {
        if (resposta.status === 401) avisar(SESSAO);
        else if (resposta.status === 0 && resposta.statusText !== 'abort') avisar(CONEXAO);
    });
})();
