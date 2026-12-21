using SistemaGestao.Application.DTOs;

namespace SistemaGestao.Application.Repositories
{
    public interface IClienteConsultaRepository
    {
        Task<(IReadOnlyList<ClienteResumoDto> Itens, int Total)> ObterTodosAsync(
            string? nome,
            int page,
            int pageSize,
            CancellationToken cancellationToken);
    }
}
