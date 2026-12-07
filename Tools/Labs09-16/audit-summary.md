# Resumen de auditoría (Lab 16)

## Hallazgos y controles

| Control | Resultado esperado | Evidencia |
|---|---|---|
| Cloud Save Protected desde cliente antes de UGS Initialize | Rechazo de precondición/cliente no inicializado; el estado no cambia | `Lab16.unity` > Protected antes de inicializar; Console |
| Cloud Save Protected desde cliente autenticado | HTTP 403/Unauthorized; `audit_after_login` ausente | `Lab16.unity` > Protected tras iniciar sesión; Cloud Save Protected |
| Escritura autorizada | Solo Cloud Code Service Token para balances, inventario, progreso y combate | `TiendaModule.cs`, Protected Cloud Save |
| Parámetros de combate mutados | `dano`, `victoria`, `semilla` extras no controlan el resultado; se recalculan en servidor | `load-test.ps1 -CombatEndpoint ...`; battle JSON |
| Idempotencia | Mismo `idOperacion` devuelve operación previa; IDs de recibo se deduplican localmente | Lab13 receipt test y bot de carga |

## Resultado de implementación local

- `Tienda.sln -c Release`: compilación 0 errores, 0 warnings.
- Unity generated assemblies `Cloud2026.Runtime`, `Cloud2026.Editor`, `Cloud2026.Tests`: builds 0 errores, 0 warnings.
- Deploy/estrés usan environment explícito; deploy protege `production`; pruebas de carga no emiten requests sin `-Execute`.
- No se hizo validación contra Cloud Save remoto: hace falta un proyecto/entorno UGS conectado y token de jugador. Adjunta capturas de las dos respuestas de rechazo y confirma que las claves no aparecen en Protected.

## Diagrama

Ver `architecture.mmd`.
