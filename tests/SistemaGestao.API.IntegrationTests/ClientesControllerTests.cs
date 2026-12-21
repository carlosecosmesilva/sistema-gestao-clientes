using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using SistemaGestao.Application.DTOs;
using SistemaGestao.Application.Repositories;
using SistemaGestao.Application.Services;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SistemaGestao.API.IntegrationTests
{
    /// <summary>
    /// Fornece testes de integração para os endpoints da API ClientesController, verificando autenticação, 
    /// operações CRUD e respostas HTTP esperadas usando uma instância de servidor de teste.
    /// </summary>
    /// <remarks>Esses testes abrangem cenários como requisitos de autenticação, 
    /// tratamento de dados válidos e inválidos e códigos de resposta para o ClientesController. 
    /// A classe de teste usa um cliente HTTP real contra um servidor de teste, 
    /// garantindo que a API se comporte conforme o esperado em cenários de ponta a ponta. 
    /// Os testes são isolados e não exigem dependências externas
    /// além do servidor de teste.</remarks>
    /// <param name="factory">A instância WebApplicationFactory usada para criar um servidor de teste em memória para a API em teste.</param>
    public class ClientesControllerTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly HttpClient _client = factory.CreateClient();

        #region Autenticação

        [Fact]
        public async Task GetClientes_SemToken_DeveRetornarUnauthorized()
        {
            // Act
            var response = await _client.GetAsync("/api/clientes");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task PostLogin_ComCredenciaisValidas_DeveRetornarOkComToken()
        {
            // Arrange
            var loginData = new { Username = "admin", Password = "admin" };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginData);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("token");
        }

        [Fact]
        public async Task PostLogin_ComCredenciaisInvalidas_DeveRetornarUnauthorized()
        {
            // Arrange
            var loginData = new { Username = "admin", Password = "senhaErrada" };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginData);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        #endregion

        #region GET /api/clientes

        [Fact]
        public async Task GetClientes_ComTokenValido_DeveRetornarOk()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/clientes");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            using var content = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            content.RootElement.GetProperty("paginaAtual").GetInt32().Should().Be(1);
            content.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(10);
            content.RootElement.GetProperty("itens").GetArrayLength().Should().BeLessThanOrEqualTo(10);
        }

        [Fact]
        public async Task GetClientes_ComFiltroENovaPagina_DeveRetornarItensEMetadadosFiltrados()
        {
            // Arrange
            using var testFactory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IClienteConsultaRepository>();
                    services.AddScoped<IClienteConsultaRepository, ClienteConsultaRepositoryDeTeste>();
                });
            });
            using var client = testFactory.CreateClient();
            var token = await ObterTokenAsync();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/clientes?nome=Empresa&page=2&pageSize=1");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            using var content = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var resultado = content.RootElement;
            resultado.GetProperty("total").GetInt32().Should().Be(3);
            resultado.GetProperty("paginaAtual").GetInt32().Should().Be(2);
            resultado.GetProperty("tamanhoPagina").GetInt32().Should().Be(1);

            var itens = resultado.GetProperty("itens");
            itens.GetArrayLength().Should().Be(1);
            itens[0].GetProperty("nome").GetString().Should().Be("Empresa 2");
        }

        [Fact]
        public async Task GetClientes_ComParametrosDePaginacaoInvalidos_DeveRetornarBadRequest()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/clientes?page=0&pageSize=0");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        #endregion

        #region GET /api/clientes/{id}

        [Fact]
        public async Task GetClientePorId_ComIdValido_DeveRetornarOk()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Primeiro, criar um cliente
            var novoCliente = await CriarClienteAsync(
                token,
                "Empresa Teste GET",
                $"testeget-{Guid.NewGuid():N}@empresa.com");
            var clienteId = novoCliente.Id;

            // Act
            var response = await _client.GetAsync($"/api/clientes/{clienteId}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var resultado = await response.Content.ReadFromJsonAsync<ClienteDetalheDto>();
            resultado.Should().NotBeNull();
            resultado!.Id.Should().Be(clienteId);
        }

        [Fact]
        public async Task GetClientePorId_ComIdInvalido_DeveRetornarNotFound()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/api/clientes/99999");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        #endregion

        #region POST /api/clientes (Criar)

        [Fact]
        public async Task PostCriarCliente_ComLogotipo_DeveRetornarCreated()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var email = $"suporte-{Guid.NewGuid():N}@testeintegracao.com";

            // Preparar dados do formulário (Multipart)
            using var content = new MultipartFormDataContent
            {
                { new StringContent("Empresa Teste Integração"), "Nome" },
                { new StringContent(email), "Email" }
            };

            // Simulação do arquivo de imagem (Logotipo)
            var bytesImagem = Encoding.UTF8.GetBytes("conteudo-falso-de-imagem-png");
            var fileContent = new ByteArrayContent(bytesImagem);
            fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
            content.Add(fileContent, "Logotipo", "logo_empresa.png");

            // Act
            var response = await _client.PostAsync("/api/clientes", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Created);

            var resultado = await response.Content.ReadFromJsonAsync<ClienteResultDto>();
            resultado.Should().NotBeNull();
            resultado!.Id.Should().BeGreaterThan(0);
            resultado.Nome.Should().Be("Empresa Teste Integração");
        }

        [Fact]
        public async Task CriarEAtualizarCliente_ComEnderecoEComplemento_DevePreservarContratoDoLogradouro()
        {
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var email = $"logradouro-{Guid.NewGuid():N}@teste.com";

            using var createContent = new MultipartFormDataContent
            {
                { new StringContent("Empresa Teste Logradouro"), "Nome" },
                { new StringContent(email), "Email" },
                { new StringContent("Rua das Flores, 123"), "Logradouros[0].Endereco" },
                { new StringContent("Sala 101"), "Logradouros[0].Complemento" },
                { new StringContent("Centro"), "Logradouros[0].Bairro" },
                { new StringContent("São Paulo"), "Logradouros[0].Cidade" },
                { new StringContent("SP"), "Logradouros[0].Estado" },
                { new StringContent("01234-567"), "Logradouros[0].CEP" }
            };

            var createResponse = await _client.PostAsync("/api/clientes", createContent);
            createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            var created = await createResponse.Content.ReadFromJsonAsync<ClienteResultDto>();
            created.Should().NotBeNull();

            using var updateContent = new MultipartFormDataContent
            {
                { new StringContent("Empresa Teste Logradouro Atualizada"), "Nome" },
                { new StringContent(email), "Email" },
                { new StringContent("Avenida Paulista, 1000"), "Logradouros[0].Endereco" },
                { new StringContent("Andar 10"), "Logradouros[0].Complemento" },
                { new StringContent("Bela Vista"), "Logradouros[0].Bairro" },
                { new StringContent("São Paulo"), "Logradouros[0].Cidade" },
                { new StringContent("SP"), "Logradouros[0].Estado" },
                { new StringContent("01310-100"), "Logradouros[0].CEP" }
            };

            var updateResponse = await _client.PutAsync(
                $"/api/clientes/{created!.Id}",
                updateContent);
            updateResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

            var getResponse = await _client.GetAsync($"/api/clientes/{created.Id}");
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var cliente = await getResponse.Content.ReadFromJsonAsync<ClienteDetalheDto>();
            cliente.Should().NotBeNull();
            var logradouro = cliente!.Logradouros.Should().ContainSingle().Subject;
            logradouro.Endereco.Should().Be("Avenida Paulista, 1000");
            logradouro.Complemento.Should().Be("Andar 10");
        }

        [Fact]
        public async Task PostCriarCliente_SemDados_DeveRetornarBadRequest()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var content = new MultipartFormDataContent();

            // Act
            var response = await _client.PostAsync("/api/clientes", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task PostCriarCliente_ComEmailDuplicado_DeveRetornarBadRequest()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var emailDuplicado = $"duplicado-{Guid.NewGuid():N}@teste.com";

            // Criar primeiro cliente
            await CriarClienteAsync(token, "Empresa 1", emailDuplicado);

            // Tentar criar com mesmo email
            using var content = new MultipartFormDataContent
            {
                { new StringContent("Empresa 2"), "Nome" },
                { new StringContent(emailDuplicado), "Email" }
            };

            // Act
            var response = await _client.PostAsync("/api/clientes", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var responseContent = await response.Content.ReadAsStringAsync();
            responseContent.Should().Contain("e-mail já está cadastrado");
        }

        [Fact]
        public async Task PostCriarCliente_SemToken_DeveRetornarUnauthorized()
        {
            // Arrange
            using var content = new MultipartFormDataContent
            {
                { new StringContent("Empresa Teste"), "Nome" },
                { new StringContent("teste@empresa.com"), "Email" }
            };

            // Act
            var response = await _client.PostAsync("/api/clientes", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        #endregion

        #region POST/GET /api/clientes/{id}/logotipo

        [Theory]
        [InlineData("logo.png")]
        [InlineData("logo.jpg")]
        [InlineData("logo.jpeg")]
        [InlineData("LOGO.PNG")]
        public async Task PostLogotipo_ComArquivoValido_DeveAtualizarEPermitirDownload(string nomeArquivo)
        {
            var servico = new ClienteServiceDeTeste();
            using var testFactory = CriarFactoryComServico(servico);
            using var client = testFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await ObterTokenAsync());
            var imagem = Encoding.UTF8.GetBytes("imagem PNG de teste");

            using var content = CriarConteudoLogotipo(nomeArquivo, imagem);
            var uploadResponse = await client.PostAsync("/api/clientes/1/logotipo", content);

            uploadResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
            servico.Logotipo.Should().BeEquivalentTo(imagem);

            var downloadResponse = await client.GetAsync("/api/clientes/1/logotipo");
            downloadResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            (await downloadResponse.Content.ReadAsByteArrayAsync()).Should().BeEquivalentTo(imagem);
        }

        [Theory]
        [InlineData("logo.gif", 4, "Formato de logotipo inválido")]
        [InlineData("logo.png", 0, "não pode estar vazio")]
        [InlineData("logo.png", 5242881, "no máximo 5 MB")]
        public async Task PostLogotipo_ComArquivoInvalido_DeveRetornarBadRequest(
            string nomeArquivo,
            int tamanho,
            string mensagemEsperada)
        {
            using var testFactory = CriarFactoryComServico(new ClienteServiceDeTeste());
            using var client = testFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await ObterTokenAsync());
            using var content = CriarConteudoLogotipo(nomeArquivo, new byte[tamanho]);

            var response = await client.PostAsync("/api/clientes/1/logotipo", content);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).Should().Contain(mensagemEsperada);
        }

        [Fact]
        public async Task PostLogotipo_SemArquivo_DeveRetornarBadRequest()
        {
            using var testFactory = CriarFactoryComServico(new ClienteServiceDeTeste());
            using var client = testFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await ObterTokenAsync());
            using var content = new MultipartFormDataContent
            {
                { new StringContent("Empresa"), "Nome" }
            };

            var response = await client.PostAsync("/api/clientes/1/logotipo", content);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).Should().Contain("obrigatório");
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public async Task GetLogotipo_QuandoClienteOuLogotipoNaoExiste_DeveRetornarNotFound(
            bool clienteExiste,
            bool possuiLogotipo)
        {
            byte[]? logotipo = possuiLogotipo ? [1, 2, 3] : null;
            using var testFactory = CriarFactoryComServico(
                new ClienteServiceDeTeste(clienteExiste, logotipo));
            using var client = testFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await ObterTokenAsync());

            var response = await client.GetAsync("/api/clientes/1/logotipo");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        #endregion

        #region PUT /api/clientes/{id} (Atualizar)

        [Fact]
        public async Task PutAtualizarCliente_ComDadosValidos_DeveRetornarNoContent()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Criar cliente
            var novoCliente = await CriarClienteAsync(
                token,
                "Empresa Original",
                $"original-{Guid.NewGuid():N}@teste.com");
            var clienteId = novoCliente.Id;
            var emailAtualizado = $"atualizada-{Guid.NewGuid():N}@teste.com";

            // Preparar dados para atualização
            using var updateContent = new MultipartFormDataContent
            {
                { new StringContent("Empresa Atualizada"), "Nome" },
                { new StringContent(emailAtualizado), "Email" }
            };

            // Act
            var response = await _client.PutAsync($"/api/clientes/{clienteId}", updateContent);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        [Fact]
        public async Task PutAtualizarCliente_ComIdInvalido_DeveRetornarNotFound()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var content = new MultipartFormDataContent
            {
                { new StringContent("Empresa"), "Nome" },
                { new StringContent("teste@teste.com"), "Email" }
            };

            // Act
            var response = await _client.PutAsync("/api/clientes/99999", content);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        #endregion

        #region DELETE /api/clientes/{id}

        [Fact]
        public async Task DeleteCliente_ComIdValido_DeveRetornarNoContent()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Criar cliente
            var novoCliente = await CriarClienteAsync(
                token,
                "Empresa Para Deletar",
                $"deleta-{Guid.NewGuid():N}@teste.com");
            var clienteId = novoCliente.Id;

            // Act
            var response = await _client.DeleteAsync($"/api/clientes/{clienteId}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);

            // Verificar que foi realmente deletado
            var getResponse = await _client.GetAsync($"/api/clientes/{clienteId}");
            getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task DeleteCliente_ComIdInvalido_DeveRetornarNotFound()
        {
            // Arrange
            var token = await ObterTokenAsync();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.DeleteAsync("/api/clientes/99999");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task DeleteCliente_SemToken_DeveRetornarUnauthorized()
        {
            // Act
            var response = await _client.DeleteAsync("/api/clientes/1");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        #endregion

        #region Métodos Auxiliares

        private WebApplicationFactory<Program> CriarFactoryComServico(IClienteService service)
        {
            return factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IClienteService>();
                    services.AddSingleton(service);
                });
            });
        }

        private static MultipartFormDataContent CriarConteudoLogotipo(string nomeArquivo, byte[] bytes)
        {
            var content = new MultipartFormDataContent();
            content.Add(new ByteArrayContent(bytes), "logotipo", nomeArquivo);
            return content;
        }

        private sealed class ClienteServiceDeTeste(bool clienteExiste = true, byte[]? logotipo = null)
            : IClienteService
        {
            private readonly ClienteDetalheDto _cliente = new()
            {
                Id = 1,
                Nome = "Empresa de teste",
                Email = "teste@empresa.com",
                Logotipo = logotipo
            };

            public byte[]? Logotipo => _cliente.Logotipo;

            public Task<PaginacaoResultadoDto<ClienteResumoDto>> ObterTodosAsync(
                string? nome,
                int page,
                int pageSize,
                CancellationToken cancellationToken) => throw new NotImplementedException();

            public Task<ClienteDetalheDto> ObterPorIdAsync(int id)
            {
                return Task.FromResult(clienteExiste && id == _cliente.Id ? _cliente : null!);
            }

            public Task<ClienteResultDto> CriarAsync(ClienteCreateDto dto) => throw new NotImplementedException();

            public Task AtualizarAsync(ClienteDetalheDto dto)
            {
                if (!clienteExiste || dto.Id != _cliente.Id)
                    throw new KeyNotFoundException("Cliente não encontrado.");

                _cliente.Logotipo = dto.Logotipo;
                return Task.CompletedTask;
            }

            public Task RemoverAsync(int id) => throw new NotImplementedException();
        }

        private sealed class ClienteConsultaRepositoryDeTeste : IClienteConsultaRepository
        {
            public Task<(IReadOnlyList<ClienteResumoDto> Itens, int Total)> ObterTodosAsync(
                string? nome,
                int page,
                int pageSize,
                CancellationToken cancellationToken)
            {
                if (nome != "Empresa" || page != 2 || pageSize != 1)
                    throw new Xunit.Sdk.XunitException("Os parâmetros de filtro e paginação não foram propagados.");

                IReadOnlyList<ClienteResumoDto> itens =
                [
                    new ClienteResumoDto { Id = 2, Nome = "Empresa 2", Email = "empresa2@teste.com" }
                ];
                return Task.FromResult((itens, 3));
            }
        }

        private async Task<string> ObterTokenAsync()
        {
            var loginData = new { Username = "admin", Password = "admin" };
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginData);
            var result = await response.Content.ReadFromJsonAsync<TokenResponse>();
            if (result is null || string.IsNullOrEmpty(result.Token))
                throw new Xunit.Sdk.XunitException("Token de autenticação não foi retornado.");
            return result.Token;
        }

        private async Task<ClienteResultDto> CriarClienteAsync(string token, string nome, string email)
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var content = new MultipartFormDataContent
            {
                { new StringContent(nome), "Nome" },
                { new StringContent(email), "Email" }
            };

            var response = await _client.PostAsync("/api/clientes", content);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                throw new Xunit.Sdk.XunitException($"Falha ao criar cliente: {response.StatusCode}. {responseBody}");
            }

            return await response.Content.ReadFromJsonAsync<ClienteResultDto>()
                ?? throw new Xunit.Sdk.XunitException("Resposta de criação de cliente inválida.");
        }

        public class TokenResponse
        {
            public string Token { get; set; } = string.Empty;
        }

        #endregion
    }
}
