import { useCallback, useEffect, useState, type DependencyList } from 'react'
import { parsearError } from '../../infrastructure/http/errorParser'

interface Estado<T> {
  datos: T | null
  error: string | null
  /** Clave de las dependencias para las que se cargaron los datos. */
  clave: string | null
}

/**
 * Consulta de solo lectura con estados de carga y error. Se vuelve a ejecutar cuando cambian
 * las dependencias o al llamar a `recargar`. Mientras llega la respuesta conserva los datos
 * anteriores, para que la pantalla no parpadee.
 */
export function useConsulta<T>(consultar: () => Promise<T>, dependencias: DependencyList) {
  const [version, setVersion] = useState(0)
  const [estado, setEstado] = useState<Estado<T>>({ datos: null, error: null, clave: null })
  const clave = JSON.stringify([...dependencias, version])

  useEffect(() => {
    let activo = true
    consultar()
      .then((datos) => {
        if (activo) setEstado({ datos, error: null, clave })
      })
      .catch((err: unknown) => {
        if (activo)
          setEstado((previo) => ({ datos: previo.datos, error: parsearError(err), clave }))
      })
    return () => {
      activo = false
    }
    // La consulta cambia con sus dependencias, que llegan como clave.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [clave])

  const recargar = useCallback(() => setVersion((v) => v + 1), [])

  return {
    datos: estado.datos,
    error: estado.clave === clave ? estado.error : null,
    cargando: estado.clave !== clave,
    recargar,
  }
}
