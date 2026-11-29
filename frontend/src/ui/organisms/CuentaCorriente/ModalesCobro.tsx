import { useState, type ReactNode } from 'react'
import {
  Button,
  Group,
  Modal,
  NumberInput,
  Select,
  Stack,
  Text,
  TextInput,
  Textarea,
} from '@mantine/core'
import { ETIQUETA_MEDIO_PAGO, montoPaciente, opcionesCobertura } from '../../../domain/pagos/reglas'
import type { AfiliacionDto } from '../../../domain/obrasSociales/types'
import type { MedioPago } from '../../../domain/pagos/types'
import { fechaLocalIso as fechaLocal } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'

interface BaseProps {
  abierto: boolean
  onCerrar: () => void
}

function ModalConfirmacion({
  abierto,
  onCerrar,
  titulo,
  children,
  etiqueta,
  deshabilitado,
  color,
  onConfirmar,
}: BaseProps & {
  titulo: string
  children: ReactNode
  etiqueta: string
  deshabilitado?: boolean
  color?: string
  onConfirmar: () => Promise<boolean>
}) {
  const [enviando, setEnviando] = useState(false)
  async function confirmar() {
    setEnviando(true)
    const ok = await onConfirmar()
    setEnviando(false)
    if (ok) onCerrar()
  }
  return (
    <Modal opened={abierto} onClose={onCerrar} title={titulo} centered>
      <Stack>
        {children}
        <Group justify="flex-end">
          <Button variant="default" onClick={onCerrar} disabled={enviando}>
            Cancelar
          </Button>
          <Button
            color={color}
            loading={enviando}
            disabled={deshabilitado}
            onClick={() => void confirmar()}
          >
            {etiqueta}
          </Button>
        </Group>
      </Stack>
    </Modal>
  )
}

/** Elige con qué cobertura se factura y muestra cuánto paga el paciente. */
export function SelectorCobertura({
  afiliaciones,
  valor,
  onCambiar,
  total,
}: {
  afiliaciones: AfiliacionDto[]
  valor: string
  onCambiar: (v: string) => void
  total: number
}) {
  const elegida = afiliaciones.find((a) => String(a.id) === valor)
  const paciente = montoPaciente(total, elegida?.porcentajeCobertura ?? 0)
  return (
    <Stack gap={4}>
      <Select
        label="Cobertura"
        data={opcionesCobertura(afiliaciones)}
        value={valor}
        onChange={(v) => onCambiar(v ?? '')}
        allowDeselect={false}
      />
      <Text size="sm">
        Total {formatearPrecio(total)}
        {elegida && ` · Obra social ${formatearPrecio(total - paciente)}`} · Paga el paciente{' '}
        <Text span fw={700}>
          {formatearPrecio(paciente)}
        </Text>
      </Text>
    </Stack>
  )
}

export function ModalFacturarAtencion({
  abierto,
  onCerrar,
  total,
  afiliaciones,
  onConfirmar,
}: BaseProps & {
  total: number
  afiliaciones: AfiliacionDto[]
  onConfirmar: (afiliacionId: number | null) => Promise<boolean>
}) {
  const [cobertura, setCobertura] = useState('')
  return (
    <ModalConfirmacion
      abierto={abierto}
      onCerrar={onCerrar}
      titulo="Facturar atención"
      etiqueta="Facturar"
      onConfirmar={() => onConfirmar(cobertura ? Number(cobertura) : null)}
    >
      <SelectorCobertura
        afiliaciones={afiliaciones}
        valor={cobertura}
        onCambiar={setCobertura}
        total={total}
      />
    </ModalConfirmacion>
  )
}

export function ModalRegistrarPago({
  abierto,
  onCerrar,
  saldo,
  onConfirmar,
}: BaseProps & {
  saldo: number
  onConfirmar: (monto: number, medio: MedioPago) => Promise<boolean>
}) {
  const [monto, setMonto] = useState<number | string>(saldo)
  const [medio, setMedio] = useState<MedioPago>('Efectivo')
  const valido = Number(monto) > 0 && Number(monto) <= saldo
  return (
    <ModalConfirmacion
      abierto={abierto}
      onCerrar={onCerrar}
      titulo="Registrar pago"
      etiqueta="Registrar pago"
      deshabilitado={!valido}
      onConfirmar={() => onConfirmar(Number(monto), medio)}
    >
      <Text size="sm">Saldo del cargo: {formatearPrecio(saldo)}</Text>
      <NumberInput
        label="Monto"
        prefix="$ "
        decimalScale={2}
        thousandSeparator="."
        decimalSeparator=","
        min={0.01}
        max={saldo}
        value={monto}
        onChange={setMonto}
        error={!valido ? 'Debe ser mayor a cero y no superar el saldo.' : undefined}
      />
      <Select
        label="Medio de pago"
        allowDeselect={false}
        data={(Object.keys(ETIQUETA_MEDIO_PAGO) as MedioPago[]).map((m) => ({
          value: m,
          label: ETIQUETA_MEDIO_PAGO[m],
        }))}
        value={medio}
        onChange={(v) => setMedio((v as MedioPago) ?? 'Efectivo')}
      />
    </ModalConfirmacion>
  )
}

export function ModalFinanciar({
  abierto,
  onCerrar,
  monto,
  onConfirmar,
}: BaseProps & {
  monto: number
  onConfirmar: (cantidad: number, primerVencimiento: string) => Promise<boolean>
}) {
  const [cantidad, setCantidad] = useState<number | string>(3)
  const [vencimiento, setVencimiento] = useState(fechaLocal(30))
  const n = Number(cantidad)
  const valido = n >= 2 && n <= 24 && vencimiento >= fechaLocal()
  return (
    <ModalConfirmacion
      abierto={abierto}
      onCerrar={onCerrar}
      titulo="Financiar en cuotas"
      etiqueta="Armar plan"
      deshabilitado={!valido}
      onConfirmar={() => onConfirmar(n, vencimiento)}
    >
      <Group grow>
        <NumberInput
          label="Cuotas mensuales"
          min={2}
          max={24}
          value={cantidad}
          onChange={setCantidad}
        />
        <TextInput
          label="Primer vencimiento"
          type="date"
          min={fechaLocal()}
          value={vencimiento}
          onChange={(e) => setVencimiento(e.currentTarget.value)}
        />
      </Group>
      {valido && (
        <Text size="sm" c="dimmed">
          {n} cuotas de aproximadamente {formatearPrecio(Math.floor((monto / n) * 100) / 100)}. La
          diferencia de redondeo va a la última.
        </Text>
      )}
    </ModalConfirmacion>
  )
}

export function ModalAnularCargo({
  abierto,
  onCerrar,
  onConfirmar,
}: BaseProps & { onConfirmar: (motivo: string) => Promise<boolean> }) {
  const [motivo, setMotivo] = useState('')
  return (
    <ModalConfirmacion
      abierto={abierto}
      onCerrar={onCerrar}
      titulo="Anular cargo"
      etiqueta="Anular"
      color="red"
      deshabilitado={!motivo.trim()}
      onConfirmar={() => onConfirmar(motivo.trim())}
    >
      <Text size="sm" c="dimmed">
        El cargo no se borra: queda anulado con el motivo y quién lo anuló. Solo se anulan cargos
        sin pagos.
      </Text>
      <Textarea
        label="Motivo"
        withAsterisk
        autosize
        minRows={2}
        maxLength={300}
        value={motivo}
        onChange={(e) => setMotivo(e.currentTarget.value)}
      />
    </ModalConfirmacion>
  )
}

export function ModalCargoManual({
  abierto,
  onCerrar,
  onConfirmar,
}: BaseProps & { onConfirmar: (concepto: string, importe: number) => Promise<boolean> }) {
  const [concepto, setConcepto] = useState('')
  const [importe, setImporte] = useState<number | string>('')
  const valido = concepto.trim().length > 0 && Number(importe) > 0
  return (
    <ModalConfirmacion
      abierto={abierto}
      onCerrar={onCerrar}
      titulo="Nuevo cargo manual"
      etiqueta="Registrar cargo"
      deshabilitado={!valido}
      onConfirmar={() => onConfirmar(concepto.trim(), Number(importe))}
    >
      <TextInput
        label="Concepto"
        withAsterisk
        maxLength={200}
        value={concepto}
        onChange={(e) => setConcepto(e.currentTarget.value)}
      />
      <NumberInput
        label="Importe"
        prefix="$ "
        decimalScale={2}
        thousandSeparator="."
        decimalSeparator=","
        min={0.01}
        value={importe}
        onChange={setImporte}
      />
    </ModalConfirmacion>
  )
}
