import { useCallback, useEffect, useState } from 'react'
import { idCondicionEnCatalogo } from '../../domain/odontograma/condiciones'
import {
  odontogramaRepository,
  type IOdontogramaRepository,
  type OdontogramaCargado,
} from '../../infrastructure/odontograma/odontogramaRepository'
import { parsearError } from '../../infrastructure/http/errorParser'
import type {
  HistorialPiezaItem,
  MarcaOdontograma,
  TipoOdontogramaApi,
} from '../../domain/odontograma/types'

/**
 * Caso de uso: ver y cargar el odontograma inicial o evolutivo de un paciente.
 * Si se indica una entrada de historia clínica, los estados guardados quedan vinculados a ella
 * (por ejemplo, los registrados durante una atención).
 * Si el odontograma admite registros lo decide la API (reglas del dominio); el hook solo lo refleja.
 */
export function useOdontograma(
  pacienteId: number,
  entradaHistoriaClinicaId: number | null = null,
  repo: IOdontogramaRepository = odontogramaRepository,
) {
  const [tipo, setTipo] = useState<TipoOdontogramaApi>('Inicial')
  const [estaCerrado, setEstaCerrado] = useState(false)
  const [admiteRegistros, setAdmiteRegistros] = useState(false)
  const [motivoSoloLectura, setMotivoSoloLectura] = useState<string | null>(null)
  const [marcasGuardadas, setMarcasGuardadas] = useState<MarcaOdontograma[]>([])
  const [marcasPendientes, setMarcasPendientes] = useState<MarcaOdontograma[]>([])
  const [cargando, setCargando] = useState(false)
  const [guardando, setGuardando] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [mensajeExito, setMensajeExito] = useState<string | null>(null)

  const [piezaHistorial, setPiezaHistorial] = useState<number | null>(null)
  const [historial, setHistorial] = useState<HistorialPiezaItem[]>([])
  const [cargandoHistorial, setCargandoHistorial] = useState(false)
  const [errorHistorial, setErrorHistorial] = useState<string | null>(null)

  const aplicar = useCallback((res: OdontogramaCargado) => {
    setEstaCerrado(res.estaCerrado)
    setAdmiteRegistros(res.admiteRegistros)
    setMotivoSoloLectura(res.motivoSoloLectura)
    setMarcasGuardadas(res.marcas)
  }, [])

  const cargarOdontograma = useCallback(
    async (tipoObjetivo: TipoOdontogramaApi) => {
      if (!pacienteId || pacienteId <= 0) return
      setCargando(true)
      setError(null)
      setMensajeExito(null)
      try {
        aplicar(await repo.obtenerOdontograma(pacienteId, tipoObjetivo))
        setMarcasPendientes([])
      } catch (err) {
        setAdmiteRegistros(false)
        setError(parsearError(err))
      } finally {
        setCargando(false)
      }
    },
    [pacienteId, repo, aplicar],
  )

  useEffect(() => {
    let activo = true
    if (!pacienteId || pacienteId <= 0) return

    Promise.resolve().then(() => {
      if (!activo) return
      setCargando(true)
      setError(null)
      setMensajeExito(null)
    })

    repo
      .obtenerOdontograma(pacienteId, tipo)
      .then((res) => {
        if (!activo) return
        aplicar(res)
        setMarcasPendientes([])
      })
      .catch((err) => {
        if (!activo) return
        // Sin datos confiables no se habilita la carga.
        setAdmiteRegistros(false)
        setMarcasGuardadas([])
        setError(parsearError(err))
      })
      .finally(() => {
        if (activo) setCargando(false)
      })

    return () => {
      activo = false
    }
  }, [pacienteId, tipo, repo, aplicar])

  const consultarHistorialPieza = useCallback(
    async (codigoFdi: number) => {
      if (!pacienteId || pacienteId <= 0) return
      setPiezaHistorial(codigoFdi)
      setCargandoHistorial(true)
      setErrorHistorial(null)
      try {
        setHistorial(await repo.obtenerHistorialPieza(pacienteId, codigoFdi))
      } catch (err) {
        setErrorHistorial(parsearError(err))
      } finally {
        setCargandoHistorial(false)
      }
    },
    [pacienteId, repo],
  )

  const refrescarHistorial = useCallback(async () => {
    if (piezaHistorial !== null) await consultarHistorialPieza(piezaHistorial)
  }, [piezaHistorial, consultarHistorialPieza])

  const guardarEstadosPendientes = useCallback(async () => {
    if (!pacienteId || pacienteId <= 0 || marcasPendientes.length === 0) return
    setGuardando(true)
    setError(null)
    setMensajeExito(null)

    // Cada marca guardada sale de la lista de pendientes en el momento: si una falla, las
    // anteriores no se vuelven a enviar (en el evolutivo se duplicarían en el historial).
    const restantes = [...marcasPendientes]
    try {
      const catalogo = await repo.listarCondiciones()
      while (restantes.length > 0) {
        const marca = restantes[0]
        const res = await repo.registrarEstadoPieza(pacienteId, {
          tipoOdontograma: tipo,
          codigoFdi: marca.pieza,
          condicionDentalId: idCondicionEnCatalogo(marca.condicion, catalogo),
          etapa: marca.etapa,
          cara: marca.cara,
          observaciones: marca.observaciones ?? null,
          entradaHistoriaClinicaId,
        })
        restantes.shift()
        aplicar(res)
        setMarcasPendientes([...restantes])
      }
      setMensajeExito('Estados guardados correctamente.')
      await refrescarHistorial()
    } catch (err) {
      const pendientes = restantes.length
      setError(
        `${parsearError(err)} Quedan ${pendientes} ${pendientes === 1 ? 'marca' : 'marcas'} sin guardar.`,
      )
    } finally {
      setGuardando(false)
    }
  }, [
    pacienteId,
    entradaHistoriaClinicaId,
    marcasPendientes,
    repo,
    tipo,
    aplicar,
    refrescarHistorial,
  ])

  /** Quita del inicial abierto un registro ya guardado (cargado por error). */
  const quitarMarcaGuardada = useCallback(
    async (marca: MarcaOdontograma) => {
      const estadoId = Number(marca.id)
      if (!pacienteId || !Number.isInteger(estadoId) || estadoId <= 0) return
      setGuardando(true)
      setError(null)
      setMensajeExito(null)
      try {
        aplicar(await repo.quitarEstadoPieza(pacienteId, marca.pieza, estadoId))
        setMensajeExito('Registro quitado del odontograma inicial.')
        await refrescarHistorial()
      } catch (err) {
        setError(parsearError(err))
      } finally {
        setGuardando(false)
      }
    },
    [pacienteId, repo, aplicar, refrescarHistorial],
  )

  const cerrarInicial = useCallback(async (): Promise<boolean> => {
    if (!pacienteId || pacienteId <= 0) return false
    setGuardando(true)
    setError(null)
    setMensajeExito(null)
    try {
      aplicar(await repo.cerrarInicial(pacienteId))
      setMensajeExito(
        'Odontograma inicial cerrado. La evolución del paciente se registra en el odontograma evolutivo.',
      )
      return true
    } catch (err) {
      setError(parsearError(err))
      return false
    } finally {
      setGuardando(false)
    }
  }, [pacienteId, repo, aplicar])

  const marcasVisibles: MarcaOdontograma[] = [...marcasGuardadas, ...marcasPendientes]

  return {
    tipo,
    setTipo,
    estaCerrado,
    admiteRegistros,
    motivoSoloLectura,
    marcasGuardadas,
    marcasVisibles,
    marcasPendientes,
    setMarcasPendientes,
    cargando,
    guardando,
    error,
    mensajeExito,
    guardarEstadosPendientes,
    quitarMarcaGuardada,
    cerrarInicial,
    recargar: () => cargarOdontograma(tipo),
    piezaHistorial,
    historial,
    cargandoHistorial,
    errorHistorial,
    consultarHistorialPieza,
  }
}
