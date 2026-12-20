# language: es
@seguridad @rbac
Característica: Control de acceso por roles en el taller
  Como responsable del sistema de mantenimiento
  Quiero restringir las operaciones segun la identidad y el rol del usuario
  Para proteger el historial tecnico y evitar cierres no autorizados

  Escenario: Impedir consultar equipos a un usuario no autenticado
    Dado que el usuario no ha iniciado sesion
    Cuando intenta consultar el tablero de equipos
    Entonces el sistema debe rechazar el acceso por falta de autenticacion

  Escenario: Impedir acceso con una sesion invalida o alterada
    Dado que el usuario inicia sesion como "jefe"
    Pero su credencial de sesion fue alterada
    Cuando intenta consultar el tablero de equipos
    Entonces el sistema debe rechazar el acceso por falta de autenticacion

  @critico
  Esquema del escenario: Impedir el cierre de mantenimiento a roles distintos al Jefe de Taller
    Dado que el usuario inicia sesion como "<usuario>"
    Cuando intenta cerrar una orden de mantenimiento con estado "Operativo" y observacion "ok"
    Entonces el sistema debe denegar la operacion por falta de permisos

    Ejemplos:
      | usuario  |
      | admin    |
      | operario |
