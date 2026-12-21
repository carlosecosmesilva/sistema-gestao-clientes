using Microsoft.EntityFrameworkCore;
using SistemaGestao.Application.DTOs;
using SistemaGestao.Application.Repositories;
using SistemaGestao.Infra.Data.Context;

namespace SistemaGestao.Infra.Data.Repositories
{
    public class ClienteConsultaRepository(ApplicationDbContext context) : IClienteConsultaRepository
    {
        private readonly ApplicationDbContext _context = context;

        public async Task<(IReadOnlyList<ClienteResumoDto> Itens, int Total)> ObterTodosAsync(
            string? nome,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
        {
            var consulta = _context.Clientes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(nome))
                consulta = consulta.Where(cliente => cliente.Nome.Contains(nome.Trim()));

            var total = await consulta.CountAsync(cancellationToken);
            var offset = (long)(page - 1) * pageSize;
            if (offset >= total)
                return (Array.Empty<ClienteResumoDto>(), total);

            var itens = await consulta
                .OrderBy(cliente => cliente.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(cliente => new ClienteResumoDto
                {
                    Id = cliente.Id,
                    Nome = cliente.Nome,
                    Email = cliente.Email
                })
                .ToListAsync(cancellationToken);

            return (itens, total);
        }
    }
}
