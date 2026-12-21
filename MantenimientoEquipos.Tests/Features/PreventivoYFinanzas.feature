# language: es
@preventivo @finanzas
Característica: Programacion de preventivos y cierre financiero
  Como Jefe de Taller y Administrador
  Quiero programar mantenimientos preventivos y liquidar costos de ordenes cerradas
  Para mantener el control operativo, financiero y de trazabilidad

  @regla_negocio
  Escenario: Programar preventivo e impedir dos preventivos abiertos para el mismo equipo
    Dado que el usuario inicia sesion como "jefe"
    Cuando programa un preventivo para el equipo "SOLD-03" en 10 dias
    Entonces la operacion debe completarse con exito
    Cuando vuelve a programar un preventivo para el equipo "SOLD-03" en 15 dias
    Entonces la operacion debe ser rechazada por conflicto

  @rbac
  Esquema del escenario: Impedir programar preventivo a roles distintos al Jefe de Taller
    Dado que el usuario inicia sesion como "<usuario>"
    Cuando programa un preventivo para el equipo "SOLD-03" en 10 dias
    Entonces el sistema debe denegar la operacion por falta de permisos

    Ejemplos:
      | usuario  |
      | operario |
      | admin    |

  @rbac
  Escenario: Impedir cierre financiero a roles distintos al Administrador
    Dado que el usuario inicia sesion como "jefe"
    Cuando intenta registrar el cierre financiero de la orden "OC-013" con repuestos "Rodamiento" y costo 150
    Entonces el sistema debe denegar la operacion por falta de permisos

  @bd @trazabilidad
  Escenario: Completar cierre financiero y registrar trazabilidad del usuario
    Dado que el usuario inicia sesion como "jefe"
    Y que se reporto una falla "Electrica" en el equipo "SOLD-01" por "Falla en contactor"
    Cuando cierra la orden generada dejando el equipo "Operativo" con observacion "Cambio de contactor"
    Y el usuario inicia sesion como "admin"
    Y registra el cierre financiero de la orden generada con repuestos "Contactor 220V" y costo 245.50
    Entonces la operacion debe completarse con exito
    Y en base de datos la orden debe quedar en estado "Completado"
    Y el equipo "SOLD-01" debe registrar 1 evento de "CierreFinanciero" para esa orden
    Y el evento de "CierreFinanciero" debe registrar el usuario "Administrador General"
