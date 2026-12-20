# language: es
@mantenimiento @acid
Característica: Ejecucion de mantenimiento y consistencia en base de datos
  Como Jefe de Taller
  Quiero registrar el resultado tecnico de una reparacion de forma atomica
  Para mantener sincronizados el equipo, la orden de trabajo y su historial

  Antecedentes:
    Dado que el usuario inicia sesion como "jefe"

  @regla_negocio
  Escenario: Exigir motivo tecnico cuando el equipo queda Detenido
    Cuando intenta cerrar la orden "OC-014" dejando el equipo "Detenido" con observacion "   "
    Entonces la operacion debe ser rechazada por regla "OBSERVACION_REQUERIDA"

  @regla_negocio
  Esquema del escenario: Validar estados finales y existencia de la orden
    Cuando intenta cerrar la orden "<orden>" dejando el equipo "<estado>" con observacion "revision"
    Entonces la operacion debe ser rechazada por regla "<regla>"

    Ejemplos:
      | orden    | estado    | regla               |
      | OC-014   | EnProceso | ESTADO_INVALIDO     |
      | OC-99999 | Operativo | ORDEN_NO_ENCONTRADA |

  @bd
  Escenario: Devolver equipo a produccion y registrar historial en una transaccion
    Dado que se reporto una falla "Electrica" en el equipo "SOLD-01" por "Chispas al encender"
    Cuando cierra la orden generada dejando el equipo "Operativo" con observacion "Cambio de borne completado"
    Entonces la operacion debe completarse con exito
    Y en base de datos la orden debe quedar en estado "CierreOperativo"
    Y en base de datos el equipo "SOLD-01" debe quedar operativo
    Y el equipo "SOLD-01" debe registrar 1 evento de "Reparacion" para esa orden

  @concurrencia @presion
  Escenario: Evitar doble cierre cuando 10 tecnicos intentan cerrar la misma orden a la vez
    Dado que se reporto una falla "Mecanica" en el equipo "SOLD-01" por "Fuga de aire"
    Cuando 10 peticiones intentan cerrar simultaneamente la orden generada
    Entonces solo 1 cierre debe aceptarse y los 9 restantes deben rechazarse por conflicto
    Y el equipo "SOLD-01" debe registrar 1 evento de "Reparacion" para esa orden
