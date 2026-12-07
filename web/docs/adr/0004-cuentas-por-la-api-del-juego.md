# 0004 · Las cuentas se crean por la API del juego, nunca escribiendo en su base

- **Estado:** Aceptada
- **Fecha:** 2026-11-30
- **Origen:** D4 del plan

## En dos frases

La web ofrece registro, pero la cuenta la crea OpenMU por su API: la web nunca inserta filas
ni calcula el hash de una contraseña. Las reglas de una cuenta válida viven en un solo
lugar, el servidor de juego.

## Contexto y problema

El registro es lo más expuesto del sitio. Escribir directo en `data."Account"` obligaría a
replicar el hash, los valores por defecto y las restricciones de OpenMU, y le daría a una
aplicación pública permiso de escritura sobre la base del juego.

## Opciones consideradas

1. `INSERT` directo en la base de OpenMU.
2. Pedirle la cuenta a OpenMU por su API.
3. No ofrecer registro en la web.

## Decisión

La opción 2. Qué API y con qué credencial se resuelve en el ADR 0022.

## Consecuencias

- **Bueno:** el rol de base de la web es de solo lectura (ADR 0019); un cambio del modelo de
  cuentas de OpenMU no rompe la web.
- **Malo:** si el juego no responde, no hay registro (503 con mensaje claro); las
  validaciones de OpenMU son más laxas que las nuestras, así que el back valida antes.

## Cómo se verifica

El rol `web_readonly` no tiene `INSERT` (prueba con Testcontainers). ArchUnit: `accounts`
no importa nada de persistencia.
