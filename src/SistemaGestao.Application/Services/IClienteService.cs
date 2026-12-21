using SistemaGestao.Application.DTOs;

namespace SistemaGestao.Application.Services
{
    public interface IClienteService
    {
        Task<PaginacaoResultadoDto<ClienteResumoDto>> ObterTodosAsync(
            string? nome,
            int page,
            int pageSize,
            CancellationToken cancellationToken);
        Task<ClienteDetalheDto> ObterPorIdAsync(int id);
        Task<ClienteResultDto> CriarAsync(ClienteCreateDto dto);
        Task AtualizarAsync(ClienteDetalheDto dto);
        Task RemoverAsync(int id);
    }
}