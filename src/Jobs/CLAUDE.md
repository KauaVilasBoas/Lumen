# Jobs (`Lumen.Jobs`)

Background jobs com Hangfire (AspNetCore + SqlServer). Interno.

- Todo job implementa `IJobDefinition` (`Contracts/`): `Name`, `Cron`, `ExecuteAsync`. O registro recorrente fica em `Scheduling/HangfireSchedulerExtensions.cs`.
- Um job não contém regra de negócio: delega a um serviço do módulo e só orquestra e loga.
- Job que precisa avisar outro módulo publica integration event via `IEventBus` (ex.: `CleanupJobExecutedEvent`, de `Lumen.Modules.Audit.Contracts`).
- Cron e nomes de job vêm de `SharedKernel/Constants` (`JobSchedules`); nada inline.
- Um job deve ser idempotente: o Hangfire reexecuta em caso de falha.
