using AutoMapper;
using FluentAssertions;
using SistemaGestao.Application.DTOs;
using SistemaGestao.Application.Mappings;
using SistemaGestao.Domain.Entities;

namespace SistemaGestao.Application.Tests
{
    public class DomainToDtoMappingProfileTests
    {
        private readonly IMapper _mapper = new MapperConfiguration(
            configuration => configuration.AddProfile<DomainToDtoMappingProfile>())
            .CreateMapper();

        [Fact]
        public void MapearLogradouro_EntreEntidadeEDto_DevePreservarEnderecoEComplemento()
        {
            var logradouro = new Logradouro
            {
                Endereco = "Rua das Flores, 123",
                Complemento = "Sala 101",
                Bairro = "Centro",
                Cidade = "São Paulo",
                Estado = "SP",
                CEP = "01234-567"
            };

            var dto = _mapper.Map<LogradouroDto>(logradouro);
            var entidade = _mapper.Map<Logradouro>(dto);

            dto.Endereco.Should().Be(logradouro.Endereco);
            dto.Complemento.Should().Be(logradouro.Complemento);
            entidade.Endereco.Should().Be(logradouro.Endereco);
            entidade.Complemento.Should().Be(logradouro.Complemento);
        }
    }
}
