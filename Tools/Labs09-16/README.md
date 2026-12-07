# Laboratorios 09–16: operaciones y evidencias

Las guías disponibles en `Laboratorios/` solo incluyen S07–S09. Los Labs 10–16 se implementan a partir de los requisitos entregados en el chat.

## 09 PvP asíncrono
- Publicar `defensa` y `nivel` en Cloud Save > Player Data > Public. `nivel` debe tener un índice público numérico antes de que `BuscarRival` consulte.
- En el Dashboard crea índice Public Player Data: campo `nivel`, tipo Number. En el cliente ejecuta `Publicar defensa` y después `Buscar rival`. Prueba dos perfiles anónimos; el propio jugador se excluye.
- Captura Cloud Save > Player Data > Public con `defensa` y `nivel`, y el resultado de búsqueda/combate.

## 10 Progresión
- La victoria otorga XP a cada héroe del equipo; el servidor incrementa nivel y guarda `progreso` en Protected junto al saldo y el combate.
- Abre `CombateLab8.unity`, inicia sesión, prepara al guerrero, gana a `bandidos` y captura el JSON de `progreso` y la batalla repetida.

## 11 Leaderboards
- Crea Leaderboard ID `trofeos`, tipo Integer, orden descendente. La puntuación debe sincronizarse desde un endpoint Cloud Code que lea el valor Protected; nunca aceptes el score enviado por el cliente como autoridad.
- El cliente consulta `trofeos` en tiempo real. Captura la tabla y el player score después de una victoria.

## 12 LiveOps
- Mantén `catalogo_economia`, `tabla_heroes` y `rivales_npc` como contenido base. En Remote Config crea `liveops_overrides` con `activo`, `eventoId`, `ofertas` y `loot`; activa/desactiva el override para probar el merge/reversión.
- Captura Remote Config con override activo e inactivo y la oferta/recompensa efectiva en cliente.

## 13 Analytics
- Instala Analytics SDK compatible con Unity 6.3; no recolectes nada antes del consentimiento afirmativo. Registra eventos tipados para combate, oferta y compra; guarda localmente IDs de recibo ya emitidos.
- Captura la pantalla de consentimiento, eventos en Analytics Debugger y la segunda entrega del recibo deduplicada.

## 14 CI/CD y costos
- Ejecuta `Tools/Labs09-16/deploy.ps1 -DryRun` y revisa versión con `ugs --version`; despliega solo al entorno de desarrollo seleccionado explícitamente.
- El reporte `cost-estimate.csv` es una hoja de cálculo parametrizable: los costos finales dependen del plan, región y volumen real mostrado en Unity Dashboard. Optimizaciones: reducir consultas repetidas con caché/índices; agrupar escrituras protegidas en lotes idempotentes.
- Captura dry-run, versiones y Usage del Dashboard.

## 15 Pruebas y estrés
- Ejecuta los EditMode tests en Test Runner > EditMode y `dotnet test CloudCode.Modules/Tienda/Tienda.sln -c Release`.
- `load-test.ps1` soporta concurrencia, 20 reintentos del mismo recibo, entrada mutada y p95. Ejecuta únicamente en entorno de desarrollo con token temporal; captura el resumen JSON.

## 16 Auditoría
- En `CombateLab8.unity`, usa el controlador de auditoría para probar escritura Protected sin sesión y después de iniciar sesión. Ambos intentos deben rechazarse; una escritura válida se realiza desde Cloud Code.
- Captura errores antes/después, Cloud Save Protected y el diagrama `architecture.mmd`.

**Estado de preparación:** módulos locales compilables y scripts de prueba son seguros por defecto/dry-run. Crear índices, leaderboard, overrides y verificar permisos exige seleccionar el proyecto/entorno del Dashboard y no se altera remotamente desde este checkout.
