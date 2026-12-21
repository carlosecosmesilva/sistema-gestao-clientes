namespace SistemaGestao.Application.DTOs
{
    /// <summary>Representa uma página de resultados com informações de paginação.</summary>
    public sealed record PaginacaoResultadoDto<T>(
        IReadOnlyList<T> Itens,
        int Total,
        int PaginaAtual,
        int TamanhoPagina);
}
