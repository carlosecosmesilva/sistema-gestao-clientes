using SistemaGestao.Web.Models;
using System.Net.Http.Headers;
using System.Text.Json;

namespace SistemaGestao.Web.Services
{
    public class ClienteService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        private readonly HttpClient _httpClient = httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

        // Método auxiliar para pegar o Token da Sessão
        private void AdicionarToken()
        {
            var token = _httpContextAccessor.HttpContext?.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        public async Task<List<ClienteViewModel>> ObterTodos()
        {
            AdicionarToken();
            const int tamanhoPagina = 100;
            var clientes = new List<ClienteViewModel>();
            var pagina = 1;
            var total = 0;

            do
            {
                var response = await _httpClient.GetAsync($"clientes?page={pagina}&pageSize={tamanhoPagina}");
                if (!response.IsSuccessStatusCode) return new List<ClienteViewModel>();

                var resultado = await response.Content.ReadFromJsonAsync<ResultadoPaginado<ClienteViewModel>>();
                if (resultado is null) return new List<ClienteViewModel>();
                if (resultado.Itens.Count == 0) break;

                foreach (var cliente in resultado.Itens)
                {
                    if (cliente.LogotipoBytes != null && cliente.LogotipoBytes.Length > 0)
                        cliente.LogotipoBase64 = Convert.ToBase64String(cliente.LogotipoBytes);
                }

                clientes.AddRange(resultado.Itens);
                total = resultado.Total;
                pagina++;
            } while (clientes.Count < total);

            return clientes;
        }

        public async Task<ClienteViewModel?> ObterPorId(int id)
        {
            AdicionarToken();
            var response = await _httpClient.GetAsync($"clientes/{id}");
            if (!response.IsSuccessStatusCode) return null;

            var cliente = await response.Content.ReadFromJsonAsync<ClienteViewModel>();

            // Converte bytes para Base64
            if (cliente?.LogotipoBytes != null && cliente.LogotipoBytes.Length > 0)
                cliente.LogotipoBase64 = Convert.ToBase64String(cliente.LogotipoBytes);

            return cliente;
        }

        public async Task<bool> Criar(ClienteViewModel model)
        {
            AdicionarToken();
            using var content = new MultipartFormDataContent
            {
                { new StringContent(model.Nome), "Nome" },
                { new StringContent(model.Email), "Email" }
            };

            // Adicionar Telefone
            if (!string.IsNullOrEmpty(model.Telefone))
            {
                content.Add(new StringContent(model.Telefone), "Telefone");
            }

            // Adicionar Logradouros
            if (model.Logradouros != null && model.Logradouros.Count > 0)
            {
                for (int i = 0; i < model.Logradouros.Count; i++)
                {
                    var logradouro = model.Logradouros[i];
                    content.Add(new StringContent(logradouro.Endereco ?? ""), $"Logradouros[{i}].Endereco");
                    content.Add(new StringContent(logradouro.Complemento ?? ""), $"Logradouros[{i}].Complemento");
                    content.Add(new StringContent(logradouro.Bairro ?? ""), $"Logradouros[{i}].Bairro");
                    content.Add(new StringContent(logradouro.Cidade ?? ""), $"Logradouros[{i}].Cidade");
                    content.Add(new StringContent(logradouro.Estado ?? ""), $"Logradouros[{i}].Estado");
                    content.Add(new StringContent(logradouro.CEP ?? ""), $"Logradouros[{i}].CEP");
                }
            }

            if (model.LogotipoUpload != null)
            {
                var fileStream = model.LogotipoUpload.OpenReadStream();
                var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(model.LogotipoUpload.ContentType);
                content.Add(fileContent, "Logotipo", model.LogotipoUpload.FileName);
            }

            var response = await _httpClient.PostAsync("clientes", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> Atualizar(ClienteViewModel model)
        {
            AdicionarToken();
            using var content = new MultipartFormDataContent();

            content.Add(new StringContent(model.Nome), "Nome");
            content.Add(new StringContent(model.Email), "Email");

            // Adicionar Telefone
            if (!string.IsNullOrEmpty(model.Telefone))
            {
                content.Add(new StringContent(model.Telefone), "Telefone");
            }

            // Adicionar Logradouros
            if (model.Logradouros != null && model.Logradouros.Count > 0)
            {
                for (int i = 0; i < model.Logradouros.Count; i++)
                {
                    var logradouro = model.Logradouros[i];
                    if (logradouro.Id > 0)
                    {
                        content.Add(new StringContent(logradouro.Id.ToString()), $"Logradouros[{i}].Id");
                    }
                    content.Add(new StringContent(logradouro.Endereco ?? ""), $"Logradouros[{i}].Endereco");
                    content.Add(new StringContent(logradouro.Complemento ?? ""), $"Logradouros[{i}].Complemento");
                    content.Add(new StringContent(logradouro.Bairro ?? ""), $"Logradouros[{i}].Bairro");
                    content.Add(new StringContent(logradouro.Cidade ?? ""), $"Logradouros[{i}].Cidade");
                    content.Add(new StringContent(logradouro.Estado ?? ""), $"Logradouros[{i}].Estado");
                    content.Add(new StringContent(logradouro.CEP ?? ""), $"Logradouros[{i}].CEP");
                }
            }

            if (model.LogotipoUpload != null)
            {
                var fileStream = model.LogotipoUpload.OpenReadStream();
                var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(model.LogotipoUpload.ContentType);
                content.Add(fileContent, "Logotipo", model.LogotipoUpload.FileName);
            }

            var response = await _httpClient.PutAsync($"clientes/{model.Id}", content);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> Deletar(int id)
        {
            AdicionarToken();
            var response = await _httpClient.DeleteAsync($"clientes/{id}");
            return response.IsSuccessStatusCode;
        }

        private sealed class ResultadoPaginado<T>
        {
            public List<T> Itens { get; set; } = [];
            public int Total { get; set; }
        }
    }
}
