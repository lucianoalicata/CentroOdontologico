import { useCallback, useEffect, useState } from 'react';
import type {
  NuevaFichaRapidaInput,
  PacienteResumenFicha,
  ResultadoInicioAtencion,
  TurnoAgendaOdontologo,
} from '../../domain/turnos/agendaOdontologo';
import { turnoRequiereFicha } from '../../domain/turnos/agendaOdontologo';
import {
  agendaOdontologoRepository,
  type AgendaOdontologoRepository,
} from '../../infrastructure/turnos/agendaOdontologoRespository';
import { parsearError } from '../../infrastructure/http/errorParser';

export function obtenerFechaHoyIso(): string {
  const ahora = new Date();
  const offsetMs = ahora.getTimezoneOffset() * 60_000;
  return new Date(ahora.getTime() - offsetMs).toISOString().slice(0, 10);
}

export function useAgendaOdontologo(
  repo: AgendaOdontologoRepository = agendaOdontologoRepository,
) {
  const [fechaIso, setFechaIso] = useState<string>(() => obtenerFechaHoyIso());
  const [turnos, setTurnos] = useState<TurnoAgendaOdontologo[]>([]);
  const [cargando, setCargando] = useState<boolean>(false);
  const [procesandoTurnoId, setProcesandoTurnoId] = useState<string | null>(
    null,
  );
  const [error, setError] = useState<string | null>(null);
  const [turnoPendienteFicha, setTurnoPendienteFicha] =
    useState<TurnoAgendaOdontologo | null>(null);

  const recargarAgenda = useCallback(async () => {
    setCargando(true);
    setError(null);
    try {
      const datos = await repo.obtenerAgendaDia(fechaIso);
      setTurnos(datos);
    } catch (err) {
      setError(parsearError(err));
    } finally {
      setCargando(false);
    }
  }, [fechaIso, repo]);

  useEffect(() => {
    let activo = true;

    Promise.resolve().then(() => {
      if (!activo) return;
      setCargando(true);
      setError(null);
    });

    repo
      .obtenerAgendaDia(fechaIso)
      .then((datos) => {
        if (!activo) return;
        setTurnos(datos);
      })
      .catch((err) => {
        if (!activo) return;
        setError(parsearError(err));
      })
      .finally(() => {
        if (activo) setCargando(false);
      });

    return () => {
      activo = false;
    };
  }, [fechaIso, repo]);

  const confirmarInicio = useCallback(
    async (turno: TurnoAgendaOdontologo): Promise<TurnoAgendaOdontologo | null> => {
      setProcesandoTurnoId(turno.id);
      setError(null);
      try {
        const turnoActualizado = await repo.iniciarAtencion(turno.id);
        setTurnos((prev) =>
          prev.map((item) =>
            item.id === turnoActualizado.id ? turnoActualizado : item,
          ),
        );
        setTurnoPendienteFicha(null);
        return turnoActualizado;
      } catch (err) {
        setError(parsearError(err));
        return null;
      } finally {
        setProcesandoTurnoId(null);
      }
    },
    [repo],
  );

  const solicitarInicioAtencion = useCallback(
    async (turno: TurnoAgendaOdontologo): Promise<ResultadoInicioAtencion | null> => {
      if (turnoRequiereFicha(turno)) {
        setTurnoPendienteFicha(turno);
        return { estado: 'REQUIERE_FICHA', turno };
      }

      const iniciado = await confirmarInicio(turno);
      if (!iniciado) return null;
      return { estado: 'LISTO', turno: iniciado };
    },
    [confirmarInicio],
  );

  const vincularFichaEIniciar = useCallback(
    async (
      turnoId: string,
      ficha: PacienteResumenFicha,
    ): Promise<TurnoAgendaOdontologo | null> => {
      setProcesandoTurnoId(turnoId);
      setError(null);
      try {
        const turnoVinculado = await repo.vincularFichaATurno(turnoId, ficha);
        const turnoEnAtencion = await repo.iniciarAtencion(turnoVinculado.id);
        setTurnos((prev) =>
          prev.map((item) =>
            item.id === turnoEnAtencion.id ? turnoEnAtencion : item,
          ),
        );
        setTurnoPendienteFicha(null);
        return turnoEnAtencion;
      } catch (err) {
        setError(parsearError(err));
        return null;
      } finally {
        setProcesandoTurnoId(null);
      }
    },
    [repo],
  );

  const crearFichaEIniciar = useCallback(
    async (
      turnoId: string,
      input: NuevaFichaRapidaInput,
    ): Promise<TurnoAgendaOdontologo | null> => {
      setProcesandoTurnoId(turnoId);
      setError(null);
      try {
        const turnoVinculado = await repo.crearYVincularFicha(turnoId, input);
        const turnoEnAtencion = await repo.iniciarAtencion(turnoVinculado.id);
        setTurnos((prev) =>
          prev.map((item) =>
            item.id === turnoEnAtencion.id ? turnoEnAtencion : item,
          ),
        );
        setTurnoPendienteFicha(null);
        return turnoEnAtencion;
      } catch (err) {
        setError(parsearError(err));
        return null;
      } finally {
        setProcesandoTurnoId(null);
      }
    },
    [repo],
  );

  const cerrarModalFicha = useCallback(() => {
    setTurnoPendienteFicha(null);
  }, []);

  return {
    fechaIso,
    setFechaIso,
    turnos,
    cargando,
    procesandoTurnoId,
    error,
    turnoPendienteFicha,
    recargarAgenda,
    solicitarInicioAtencion,
    vincularFichaEIniciar,
    crearFichaEIniciar,
    cerrarModalFicha,
  };
}