using Microsoft.AspNetCore.Mvc;
using SistemaGestao.Application.DTOs;
using SistemaGestao.Application.Services;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SistemaGestao.API.Controllers
{
    [Authorize] // Protege todos os endpoints por meio de JWT
    [Route("api/[controller]")]
    [ApiController]
    public class ClientesController(IClienteService service) : ControllerBase
    {
        private const long TamanhoMaximoLogotipo = 5 * 1024 * 1024;
        private readonly IClienteService _service = service;

        /// <summary>
        /// Retorna uma página de clientes, com filtro opcional por nome.
        /// </summary>
        /// <param name="nome">Filtro parcial pelo nome do cliente.</param>
        /// <param name="page">Número da página, começando em 1.</param>
        /// <param name="pageSize">Quantidade de itens por página.</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição.</param>
        /// <returns>Clientes da página solicitada e seus metadados.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            CancellationToken cancellationToken,
            [FromQuery] string? nome = null,
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            [FromQuery, Range(1, int.MaxValue)] int pageSize = 10)
        {
            var clientes = await _service.ObterTodosAsync(nome, page, pageSize, cancellationToken);
            return Ok(clientes);
        }

        /// <summary>
        /// Retorna um cliente pelo ID.
        /// </summary>
        /// <param name="id">ID do cliente.</param>
        /// <returns>Cliente correspondente ao ID fornecido.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var cliente = await _service.ObterPorIdAsync(id);
            if (cliente == null) return NotFound();
            return Ok(cliente);
        }

        /// <summary>
        /// Cria um novo cliente com upload de logotipo.
        /// </summary>
        /// <param name="model">Modelo contendo os dados do cliente e o arquivo do logotipo.</param>
        /// <returns>Retorna o cliente criado com seu ID.</returns>
        [HttpPost]
        public async Task<IActionResult> Create([FromForm] ClienteUploadModel model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (ValidarLogotipo(model.Logotipo) is { } erroLogotipo) return erroLogotipo;

            var dto = new ClienteCreateDto
            {
                Nome = model.Nome,
                Email = model.Email,
                Telefone = model.Telefone
            };

            // Conversão IFormFile -> byte[]
            if (model.Logotipo != null)
            {
                using var ms = new MemoryStream();
                await model.Logotipo.CopyToAsync(ms);
                dto.Logotipo = ms.ToArray();
            }

            // Adicionar Logradouros
            if (model.Logradouros != null && model.Logradouros.Count > 0)
            {
                dto.Logradouros = model.Logradouros.Select(l => new LogradouroDto
                {
                    Endereco = l.Endereco,
                    Complemento = l.Complemento,
                    Bairro = l.Bairro,
                    Cidade = l.Cidade,
                    Estado = l.Estado,
                    CEP = l.CEP
                }).ToList();
            }

            try
            {
                var result = await _service.CriarAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Atualiza um cliente existente com upload de logotipo.
        /// </summary>
        /// <param name="id">ID do cliente a ser atualizado.</param>
        /// <param name="model">Modelo contendo os dados atualizados do cliente e o arquivo do logotipo.</param>
        /// <returns>Retorna NoContent em caso de sucesso.</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromForm] ClienteUploadModel model)
        {
            if (ValidarLogotipo(model.Logotipo) is { } erroLogotipo) return erroLogotipo;

            var dto = new ClienteDetalheDto
            {
                Id = id,
                Nome = model.Nome,
                Email = model.Email,
                Telefone = model.Telefone
            };

            if (model.Logotipo != null)
            {
                using var ms = new MemoryStream();
                await model.Logotipo.CopyToAsync(ms);
                dto.Logotipo = ms.ToArray();
            }

            // Adicionar Logradouros
            if (model.Logradouros != null && model.Logradouros.Count > 0)
            {
                dto.Logradouros = model.Logradouros.Select(l => new LogradouroDto
                {
                    Id = l.Id,
                    Endereco = l.Endereco,
                    Complemento = l.Complemento,
                    Bairro = l.Bairro,
                    Cidade = l.Cidade,
                    Estado = l.Estado,
                    CEP = l.CEP
                }).ToList();
            }

            try
            {
                await _service.AtualizarAsync(dto);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Envia um logotipo para um cliente existente.
        /// </summary>
        /// <param name="id">ID do cliente.</param>
        /// <param name="logotipo">Arquivo PNG, JPG ou JPEG de até 5 MB.</param>
        /// <returns>Retorna NoContent em caso de sucesso.</returns>
        [HttpPost("{id}/logotipo")]
        public async Task<IActionResult> UploadLogotipo(
            int id,
            [FromForm(Name = "logotipo")] IFormFile? logotipo)
        {
            if (ValidarLogotipo(logotipo, obrigatorio: true) is { } erroLogotipo) return erroLogotipo;

            var cliente = await _service.ObterPorIdAsync(id);
            if (cliente == null) return NotFound();

            using var ms = new MemoryStream();
            await logotipo!.CopyToAsync(ms, HttpContext.RequestAborted);
            cliente.Logotipo = ms.ToArray();

            try
            {
                await _service.AtualizarAsync(cliente);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Retorna o logotipo de um cliente.
        /// </summary>
        /// <param name="id">ID do cliente.</param>
        /// <returns>O arquivo do logotipo ou NotFound se o cliente ou logotipo não existir.</returns>
        [HttpGet("{id}/logotipo")]
        public async Task<IActionResult> DownloadLogotipo(int id)
        {
            var cliente = await _service.ObterPorIdAsync(id);
            if (cliente == null || cliente.Logotipo == null || cliente.Logotipo.Length == 0)
                return NotFound();

            return File(cliente.Logotipo, "application/octet-stream");
        }

        private static IActionResult? ValidarLogotipo(IFormFile? logotipo, bool obrigatorio = false)
        {
            if (logotipo == null)
            {
                return obrigatorio
                    ? new BadRequestObjectResult(new { message = "O arquivo de logotipo é obrigatório." })
                    : null;
            }

            if (logotipo.Length == 0)
                return new BadRequestObjectResult(new { message = "O arquivo de logotipo não pode estar vazio." });

            if (logotipo.Length > TamanhoMaximoLogotipo)
                return new BadRequestObjectResult(new { message = "O logotipo deve ter no máximo 5 MB." });

            var extensao = Path.GetExtension(logotipo.FileName);
            if (!extensao.Equals(".png", StringComparison.OrdinalIgnoreCase)
                && !extensao.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                && !extensao.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            {
                return new BadRequestObjectResult(
                    new { message = "Formato de logotipo inválido. Envie um arquivo PNG, JPG ou JPEG." });
            }

            return null;
        }

        /// <summary>
        /// Remove um cliente pelo ID.
        /// </summary>
        /// <param name="id">ID do cliente a ser removido.</param>
        /// <returns>Retorna NoContent em caso de sucesso.</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (await _service.ObterPorIdAsync(id) is null)
                    return NotFound();

                await _service.RemoverAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }
    }

    // Model específica para entrada na API (Binding do IFormFile)
    public class ClienteUploadModel
    {
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public IFormFile? Logotipo { get; set; }
        public List<LogradouroUploadModel> Logradouros { get; set; } = new();
    }

    public class LogradouroUploadModel
    {
        public int Id { get; set; }
        public string Endereco { get; set; } = string.Empty;
        public string Complemento { get; set; } = string.Empty;
        public string Bairro { get; set; } = string.Empty;
        public string Cidade { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string CEP { get; set; } = string.Empty;
    }
}