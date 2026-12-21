---
mode: "agent"
description: "Implementa ou refatora features no sistema-gestao-clientes respeitando as camadas, DTOs, ViewModels e testes."
---

Antes de editar qualquer arquivo, leia as camadas afetadas na solução `SistemaGestao.sln`.

Para a tarefa solicitada:

1. **Plano:** Liste quais arquivos serão alterados em `Domain`, `Application`, `Infra.Data`, `API` e/ou `Web`.
2. **Backend:** Respeite o fluxo `ClientesController` -> `IClienteService`/`ClienteService` -> `IClienteRepository`/`ClienteRepository` -> `ApplicationDbContext`, atualizando DTOs e `DomainToDtoMappingProfile` quando necessário.
3. **Validação:** Ajuste `ClienteValidator.cs` se houver novas regras para `Cliente` ou `Logradouro`.
4. **Web (se aplicável):** Atualize `ClienteViewModel`, `Web/Services/ClienteService.cs` e as Razor Views em `Views/Clientes/`.
5. **Testes:** Adicione ou atualize testes em:
    - `tests/SistemaGestao.Domain.Tests/ClienteValidatorTests.cs`
    - `tests/SistemaGestao.Application.Tests/ClienteServiceTests.cs`
    - `tests/SistemaGestao.API.IntegrationTests/ClientesControllerTests.cs`
6. **Documentação e Commit:** Se criar/alterar endpoints, indique a atualização em `SistemaGestao.API.http` e `docs/collection.json`. Ao final, sugira a mensagem de commit no padrão Conventional Commits.
