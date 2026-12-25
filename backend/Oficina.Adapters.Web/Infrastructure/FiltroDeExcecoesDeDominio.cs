using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Oficina.Domain.Exceptions;

namespace Oficina.Adapters.Web.Infrastructure;

/// <summary>
/// Converte exceções de domínio e requisições recusadas pelo servidor em ProblemDetails. São respostas esperadas e
/// não geram log de erro; as demais seguem para o middleware de exceções, que as registra e responde 500 sem
/// detalhes.
/// </summary>
/// <param name="fabrica">
/// Fábrica de ProblemDetails do ASP.NET Core usada para montar as respostas de erro. Não nula.
/// </param>
internal sealed class FiltroDeExcecoesDeDominio(ProblemDetailsFactory fabrica) : IExceptionFilter
{
    /// <summary>
    /// Traduz a exceção em ProblemDetails e a marca como tratada. Validação gera 400 com erros por campo; não
    /// encontrado gera 404; autenticação gera 401; as demais regras de domínio e conflitos geram 409. Exceções fora
    /// do domínio não são tratadas aqui.
    /// </summary>
    /// <param name="context">Contexto da exceção e da requisição MVC. Não nulo.</param>
    public void OnException(ExceptionContext context)
    {
        ProblemDetails problema;
        if (context.Exception is BadHttpRequestException requisicao)
        {
            // Ex.: corpo acima do limite (413), recusado pelo Kestrel durante a leitura.
            problema = fabrica.CreateProblemDetails(context.HttpContext, requisicao.StatusCode);
        }
        else if (context.Exception is not DomainException erro)
        {
            return;
        }
        else if (erro is ValidacaoException validacao)
        {
            var erros = new ModelStateDictionary();
            erros.AddModelError(validacao.Campo, validacao.Message);
            problema = fabrica.CreateValidationProblemDetails(context.HttpContext, erros, StatusCodes.Status400BadRequest);
        }
        else
        {
            var status = erro switch
            {
                NaoAutorizadoException => StatusCodes.Status401Unauthorized,
                NaoEncontradoException => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status409Conflict
            };
            problema = fabrica.CreateProblemDetails(context.HttpContext, status, detail: erro.Message);
        }

        context.Result = new ObjectResult(problema) { StatusCode = problema.Status };
        context.ExceptionHandled = true;
    }
}
