# 0024 · Contraseñas: NIST SP 800-63B rev. 4 adaptado al límite del juego, más HIBP

- **Estado:** Aceptada; mínimo de 4 decidido por el usuario el 2026-11-30
- **Fecha:** 2026-11-30
- **Origen:** Plan §3.5

## En dos frases

Se sigue NIST: sin reglas de composición y con rechazo de contraseñas filtradas, consultando
Have I Been Pwned por k-anonimato. El largo va de 4 a 20 caracteres ASCII porque el paquete
de login del cliente del juego no admite más de 20.

## Contexto y problema

NIST recomienda permitir al menos 64 caracteres y, con un solo factor, un mínimo de 15. El
protocolo del juego corta en 20 y la contraseña se escribe en el cliente cada vez. La web no
guarda la contraseña: el hash lo hace OpenMU.

## Opciones consideradas

1. Mínimo 15, máximo 20.
2. Mínimo 8, máximo 20, más HIBP.
3. Mínimo 10, máximo 20, más HIBP.

## Decisión

La opción 2, que es lo que definió el usuario en `secciones.md`. La recomendación del
arquitecto es la 3; es una de las preguntas del informe. Solo ASCII imprimible, porque el
cliente no garantiza otra codificación. Una contraseña filtrada se rechaza con 422
`password-compromised`.

## Consecuencias

- **Bueno:** nunca sale la contraseña ni su hash completo; sin reglas absurdas; medidor de
  fuerza como ayuda.
- **Malo:** nos apartamos de NIST en los dos largos, con controles que compensan: HIBP,
  límite de pedidos, Turnstile y el bloqueo por intentos de OpenMU.

## Cómo se verifica

Pruebas del caso de uso con HIBP simulado; si HIBP no responde, se registra y se sigue (no
bloquea el alta). La contraseña no aparece en logs (prueba y regla de Semgrep). Los límites
del formulario salen del esquema generado.
