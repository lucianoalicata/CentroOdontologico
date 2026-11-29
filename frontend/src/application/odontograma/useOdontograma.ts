import { useCallback, useEffect, useState } from 'react';
import {
  odontogramaRepository,
  resolverCondicionDentalId,
  type IOdontogramaRepository,
} from '../../infrastructure/odontograma/odontogramaRepository';
import type {
  HistorialPiezaItem,
  MarcaOdontograma,
  TipoOdontogramaApi,
} from '../../domain/odontograma/types';

export function useOdontograma(
  pacienteId: number,
  repo: IOdontogramaRepository = odontogramaRepository,
) {
  const [tipo, setTipo] = useState<TipoOdontogramaApi>('Inicial');
  const [estaCerrado, setEstaCerrado] = useState(false);
  const [marcasGuardadas, setMarcasGuardadas] = useState<MarcaOdontograma[]>([]);
  const [marcasPendientes, setMarcasPendientes] = useState<MarcaOdontograma[]>([]);
  const [cargando, setCargando] = useState(false);
  const [guardando, setGuardando] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [mensajeExito, setMensajeExito] = useState<string | null>(null);

  const [piezaHistorial, setPiezaHistorial] = useState<number | null>(null);
  const [historial, setHistorial] = useState<HistorialPiezaItem[]>([]);
  const [cargandoHistorial, setCargandoHistorial] = useState(false);
  const [errorHistorial, setErrorHistorial] = useState<string | null>(null);

  const cargarOdontograma = useCallback(
    async (tipoObjetivo: TipoOdontogramaApi) => {
      if (!pacienteId || pacienteId <= 0) return;
      setCargando(true);
      setError(null);
      setMensajeExito(null);
      try {
        const res = await repo.obtenerOdontograma(pacienteId, tipoObjetivo);
        setEstaCerrado(res.estaCerrado);
        setMarcasGuardadas(res.marcas);
        setMarcasPendientes([]);
      } catch (err) {
        setError(err instanceof Error ? err.message : 'Error al cargar el odontograma.');
      } finally {
        setCargando(false);
      }
    },
    [pacienteId, repo],
  );

  useEffect(() => {
    let activo = true;
    if (!pacienteId || pacienteId <= 0) return;

    Promise.resolve().then(() => {
      if (!activo) return;
      setCargando(true);
      setError(null);
      setMensajeExito(null);
    });

    repo
      .obtenerOdontograma(pacienteId, tipo)
      .then((res) => {
        if (!activo) return;
        setEstaCerrado(res.estaCerrado);
        setMarcasGuardadas(res.marcas);
        setMarcasPendientes([]);
      })
      .catch((err) => {
        if (!activo) return;
        setError(
          err instanceof Error ? err.message : 'Error al cargar el odontograma.',
        );
      })
      .finally(() => {
        if (activo) setCargando(false);
      });

    return () => {
      activo = false;
    };
  }, [pacienteId, tipo, repo]);

  const consultarHistorialPieza = useCallback(
    async (codigoFdi: number) => {
      if (!pacienteId || pacienteId <= 0) return;
      setPiezaHistorial(codigoFdi);
      setCargandoHistorial(true);
      setErrorHistorial(null);
      try {
        const items = await repo.obtenerHistorialPieza(pacienteId, codigoFdi);
        setHistorial(items);
      } catch (err) {
        setErrorHistorial(
          err instanceof Error ? err.message : 'No se pudo obtener el historial de la pieza.',
        );
      } finally {
        setCargandoHistorial(false);
      }
    },
    [pacienteId, repo],
  );

  const guardarEstadosPendientes = useCallback(async () => {
    if (!pacienteId || pacienteId <= 0 || marcasPendientes.length === 0) return;
    setGuardando(true);
    setError(null);
    setMensajeExito(null);
    try {
      let ultimoEstado = null;
      for (const marca of marcasPendientes) {
        ultimoEstado = await repo.registrarEstadoPieza(pacienteId, {
          tipoOdontograma: tipo,
          codigoFdi: marca.pieza,
          condicionDentalId: resolverCondicionDentalId(marca.condicion),
          etapa: marca.etapa,
          superficie: marca.cara,
          observaciones: marca.observaciones ?? null,
        });
      }

      if (ultimoEstado) {
        setEstaCerrado(ultimoEstado.estaCerrado);
        setMarcasGuardadas(ultimoEstado.marcas);
      } else {
        await cargarOdontograma(tipo);
      }

      setMarcasPendientes([]);
      setMensajeExito('Estados guardados correctamente.');

      if (piezaHistorial !== null) {
        await consultarHistorialPieza(piezaHistorial);
      }
    } catch (err) {
      setError(
        err instanceof Error ? err.message : 'No se pudieron guardar los estados.',
      );
    } finally {
      setGuardando(false);
    }
  }, [
    pacienteId,
    marcasPendientes,
    repo,
    tipo,
    cargarOdontograma,
    piezaHistorial,
    consultarHistorialPieza,
  ]);

  const marcasVisibles: MarcaOdontograma[] = [
    ...marcasGuardadas,
    ...marcasPendientes,
  ];

  return {
    tipo,
    setTipo,
    estaCerrado,
    marcasVisibles,
    marcasPendientes,
    setMarcasPendientes,
    cargando,
    guardando,
    error,
    mensajeExito,
    guardarEstadosPendientes,
    recargar: () => cargarOdontograma(tipo),
    piezaHistorial,
    historial,
    cargandoHistorial,
    errorHistorial,
    consultarHistorialPieza,
  };
}