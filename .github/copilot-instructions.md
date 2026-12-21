# Instruções do Projeto: sistema-gestao-clientes

## Arquitetura e Camadas

Solução .NET (`SistemaGestao.sln`) organizada em Clean Architecture / DDD:

- `src/SistemaGestao.Domain`: Entidades (`Cliente`, `Logradouro`), interfaces de repositório (`IClienteRepository`) e validações (`ClienteValidator`). Não deve depender de nenhuma outra camada.
- `src/SistemaGestao.Application`: Serviços de aplicação (`ClienteService`, `IClienteService`), DTOs (`ClienteCreateDto`, `ClienteDetalheDto`, `ClienteResultDto`, `ClienteResumoDto`, `LogradouroDto`), mapeamentos (`DomainToDtoMappingProfile`) e `DependencyInjection.cs`.
- `src/SistemaGestao.Infra.Data`: `ApplicationDbContext` (Entity Framework Core), repositórios (`ClienteRepository`) e `DependencyInjection.cs`. Scripts SQL ficam em `docs/setup_banco.sql`.
- `src/SistemaGestao.API`: Web API RESTful (`AuthController`, `ClientesController`), arquivo de testes rápidos `SistemaGestao.API.http` e coleção em `docs/collection.json`.
- `src/SistemaGestao.Web`: Front-end ASP.NET Core MVC com Razor Views (`Auth`, `Clientes`, `Home`, `Shared`), ViewModels (`ClienteViewModel`, `LogradouroViewModel`, `ErrorViewModel`), `ClienteService` consumidor da API e arquivos estáticos (Bootstrap/jQuery) em `wwwroot`.

## Regras de Implementação

- **Fluxo de dependências:** `API` e `Web` -> `Application` -> `Domain`; `Infra.Data` -> `Domain`. Nunca exponha entidades de `Domain` diretamente nos endpoints da `API` ou nas Views do `Web` (use sempre DTOs e ViewModels).
- **Validações:** Regras de negócio e integridade de `Cliente`/`Logradouro` ficam em `Domain/Validations/ClienteValidator.cs`.
- **Assincronismo:** Métodos de I/O em `Application`, `Infra.Data`, `API` e `Web/Services` devem ser assíncronos (`Async`) e propagar `CancellationToken` quando aplicável.
- **Idioma:** Mantenha nomes de classes, entidades e rotas em português conforme o padrão atual do repositório (`Cliente`, `Logradouro`, `ClientesController`); mensagens de validação e erro ao usuário em pt-BR.
- **Segurança:** Não hardcode segredos ou connection strings em `appsettings.json`, `Program.cs` ou controllers (`AuthController`).
- **Alterações de banco:** Sempre que modificar entidades ou mapeamentos no `ApplicationDbContext`, atualize ou comente o impacto em `docs/setup_banco.sql`.
- **CQRS Simplificado:** Leitura (`Query`) deve usar **Entity Framework Core** com `AsNoTracking` e projeção direta para DTOs. Escrita (`Command`) deve usar **Dapper** executando as Stored Procedures definidas em `docs/setup_banco.sql` (`sp_AdicionarCliente`, `sp_AtualizarCliente`, `sp_ExcluirCliente`, `sp_AdicionarLogradouro`).
- **BLOBs (`Logotipo`):** Nunca trafegue o campo `VARBINARY(MAX)` nas listagens; use carregamento sob demanda via endpoints específicos de logotipo (`/api/clientes/{id}/logotipo`).
- **Stack de apoio:** Validações de domínio usam **FluentValidation**; mapeamentos de DTO usam **AutoMapper**; autenticação da API usa **JWT**.

## Testes e CI

Sempre que alterar regras de negócio, serviços ou endpoints, atualize/crie testes no projeto correspondente:

- `tests/SistemaGestao.Domain.Tests` (ex.: `ClienteValidatorTests.cs`)
- `tests/SistemaGestao.Application.Tests` (ex.: `ClienteServiceTests.cs`)
- `tests/SistemaGestao.API.IntegrationTests` (ex.: `ClientesControllerTests.cs`)

Antes de concluir, considere o impacto no workflow `.github/workflows/ci.yml`.

## Commits

Use Conventional Commits em português ou inglês consistente (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `ci:`).
