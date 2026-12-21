using AutoMapper;
using FluentValidation;
using SistemaGestao.Application.DTOs;
using SistemaGestao.Application.Repositories;
using SistemaGestao.Domain.Entities;
using SistemaGestao.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SistemaGestao.Application.Services
{
    public class ClienteService(
        IClienteRepository repository,
        IClienteConsultaRepository consultaRepository,
        IMapper mapper,
        IValidator<Cliente> validator) : IClienteService
    {
        private readonly IClienteRepository _repository = repository;
        private readonly IClienteConsultaRepository _consultaRepository = consultaRepository;
        private readonly IMapper _mapper = mapper;
        private readonly IValidator<Cliente> _validator = validator;

        public async Task<PaginacaoResultadoDto<ClienteResumoDto>> ObterTodosAsync(
            string? nome,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
        {
            var (itens, total) = await _consultaRepository.ObterTodosAsync(nome, page, pageSize, cancellationToken);
            return new PaginacaoResultadoDto<ClienteResumoDto>(itens, total, page, pageSize);
        }

        public async Task<ClienteDetalheDto> ObterPorIdAsync(int id)
        {
            var cliente = await _repository.ObterPorIdAsync(id);
            return _mapper.Map<ClienteDetalheDto>(cliente);
        }

        public async Task<ClienteResultDto> CriarAsync(ClienteCreateDto dto)
        {
            var cliente = _mapper.Map<Cliente>(dto);
            cliente.Logotipo = dto.Logotipo;

            // 2. Valida Regras de Domínio (FluentValidation)
            var validationResult = await _validator.ValidateAsync(cliente);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            // 3. Valida Regra de Negócio Específica (Unicidade de Email)
            if (await _repository.ExisteEmailAsync(cliente.Email))
                throw new Exception("Este e-mail já está cadastrado.");

            // 4. Persiste (Chama a Stored Procedure via Repo)
            var clienteCriado = await _repository.AdicionarAsync(cliente);

            return new ClienteResultDto { Id = clienteCriado.Id, Nome = clienteCriado.Nome };
        }

        public async Task AtualizarAsync(ClienteDetalheDto dto)
        {
            var clienteExistente = await _repository.ObterPorIdAsync(dto.Id) ?? throw new KeyNotFoundException("Cliente não encontrado.");
            var cliente = _mapper.Map<Cliente>(dto);

            if (dto.Logotipo == null || dto.Logotipo.Length == 0)
                cliente.Logotipo = clienteExistente.Logotipo;

            // Validação de Regras de Domínio
            var validationResult = await _validator.ValidateAsync(cliente);
            if (!validationResult.IsValid)
                throw new ValidationException(validationResult.Errors);

            await _repository.AtualizarAsync(cliente);
        }

        public async Task RemoverAsync(int id)
        {
            await _repository.RemoverAsync(id);
        }
    }
}
