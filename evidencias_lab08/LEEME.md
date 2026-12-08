# Evidencias · Laboratorio 08

Evidencias recopiladas el 2026-12-07 en el proyecto `Cloud_Laboratorios`.

## Archivos

- `pruebas_unitarias.txt`: salida de `dotnet test CloudCode.Modules/Tienda/TestProject/TestProject.csproj` — 7 aprobadas, 0 fallidas, 0 omitidas.
- `estado_modulo_development.json`: respuesta depurada del CLI UGS con nombre, lenguaje, fechas y endpoints del módulo; se excluyeron URLs firmadas y campos sensibles.
- `resumen_pruebas_y_modulo.png`: tarjeta resumen generada desde los resultados anteriores (no es captura del Dashboard).
- `unity_repeticion_determinista.png`: combate en Game View con resultado y repetición idéntica.
- `unity_trampa_ignorada.png`: consola de Unity muestra que el servidor resolvió la acción con sus datos autoritativos pese a los extras enviados.
- `unity_validaciones_no_poseido_duplicado.png`: rechazos HTTP 422 para héroe no poseído y héroe duplicado.
- `unity_validaciones_422.png`: rechazos HTTP 422 restantes, incluidos equipo con más de tres héroes y rival inexistente.

## Toma manual pendiente

La presencia y endpoints de `Tienda` en `development` se verificaron por consulta CLI de solo lectura. Para una evidencia visual de la consola Dashboard, tomar una captura de `Cloud Code > C# Modules > Modules` con entorno `development` seleccionado y `Tienda` visible. No hace falta exponer claves ni URLs de descarga.

## Alcance de archivos

No se modificó lógica de negocio ni configuración del módulo. Los outputs de compilación y pruebas quedan en `bin/` / `obj/` y no forman parte de esta carpeta de evidencias ni deben agregarse al ZIP final. No incluir tampoco `Library/`, `Temp/` ni archivos de credenciales.
