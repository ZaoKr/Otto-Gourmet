<script setup>
import { computed, onMounted, ref } from 'vue'
import { apiFetch, construirQuery, esAdmin, esPersonal, formatearFecha, usuarioActual } from '../api'

// Caja turnos
const turnoAbierto = ref(null)
const turnos = ref([])
const cargandoTurnos = ref(false)
const errorCaja = ref('')
const mensajeCaja = ref('')

const montoInicial = ref(0)
const montoFinalDeclarado = ref(0)

const filtroTurnoEstado = ref('')
const filtroTurnoDesde = ref('')
const filtroTurnoHasta = ref('')

// Métodos de pago y pagos
const metodosPago = ref([])
const pedidos = ref([])
const pagos = ref([])
const cargandoPagos = ref(false)
const errorPagos = ref('')
const mensajePagos = ref('')

const filtroPagoPedidoId = ref('')
const pagoPedidoId = ref('')
const pagoTurnoCajaId = ref('')
const detallesPago = ref([{ metodoPagoId: '', monto: 0, referencia: '' }])

const pedidoSeleccionado = computed(() => {
  return pedidos.value.find((p) => p.id === Number(pagoPedidoId.value)) || null
})

const totalDetallesPago = computed(() => {
  return detallesPago.value
    .reduce((acc, d) => acc + Number(d.monto || 0), 0)
    .toFixed(2)
})

async function cargarTurnoAbierto() {
  if (!esPersonal()) return
  try {
    const data = await apiFetch('/caja/turnos/abierto')
    turnoAbierto.value = data || null
  } catch {
    turnoAbierto.value = null
  }
}

async function cargarTurnos() {
  if (!esPersonal()) return
  cargandoTurnos.value = true
  errorCaja.value = ''
  try {
    const query = construirQuery({
      estado: filtroTurnoEstado.value,
      desde: filtroTurnoDesde.value,
      hasta: filtroTurnoHasta.value
    })
    turnos.value = await apiFetch(`/caja/turnos${query}`)
  } catch (err) {
    errorCaja.value = err.message
  } finally {
    cargandoTurnos.value = false
  }
}

async function abrirCaja() {
  errorCaja.value = ''
  mensajeCaja.value = ''
  try {
    await apiFetch('/caja/turnos/abrir', {
      method: 'POST',
      body: { montoInicial: Number(montoInicial.value) }
    })
    mensajeCaja.value = 'Turno de caja abierto.'
    montoInicial.value = 0
    await cargarTurnoAbierto()
    await cargarTurnos()
  } catch (err) {
    errorCaja.value = err.message
  }
}

async function cerrarCaja() {
  if (!turnoAbierto.value) return
  errorCaja.value = ''
  mensajeCaja.value = ''
  try {
    await apiFetch(`/caja/turnos/${turnoAbierto.value.id}/cerrar`, {
      method: 'PATCH',
      body: { montoFinalDeclarado: Number(montoFinalDeclarado.value) }
    })
    mensajeCaja.value = 'Turno de caja cerrado.'
    montoFinalDeclarado.value = 0
    await cargarTurnoAbierto()
    await cargarTurnos()
  } catch (err) {
    errorCaja.value = err.message
  }
}

async function cargarMetodosYPedidos() {
  if (!usuarioActual.value) return
  try {
    metodosPago.value = await apiFetch('/pagos/metodos')
    if (esPersonal()) {
      pedidos.value = await apiFetch('/pedidos')
    }
  } catch (err) {
    errorPagos.value = err.message
  }
}

async function cargarPagos() {
  if (!usuarioActual.value) return
  cargandoPagos.value = true
  errorPagos.value = ''
  try {
    const query = construirQuery({ pedidoId: filtroPagoPedidoId.value })
    pagos.value = await apiFetch(`/pagos${query}`)
  } catch (err) {
    errorPagos.value = err.message
  } finally {
    cargandoPagos.value = false
  }
}

function agregarDetalle() {
  detallesPago.value.push({ metodoPagoId: '', monto: 0, referencia: '' })
}

function quitarDetalle(idx) {
  if (detallesPago.value.length > 1) {
    detallesPago.value.splice(idx, 1)
  }
}

async function registrarPago() {
  errorPagos.value = ''
  mensajePagos.value = ''
  try {
    const cuerpo = {
      pedidoId: Number(pagoPedidoId.value),
      turnoCajaId: pagoTurnoCajaId.value === '' ? null : Number(pagoTurnoCajaId.value),
      detalles: detallesPago.value.map((d) => ({
        metodoPagoId: Number(d.metodoPagoId),
        monto: Number(d.monto),
        referencia: d.referencia
      }))
    }
    await apiFetch('/pagos', { method: 'POST', body: cuerpo })
    mensajePagos.value = 'Pago registrado correctamente.'
    pagoPedidoId.value = ''
    pagoTurnoCajaId.value = ''
    detallesPago.value = [{ metodoPagoId: '', monto: 0, referencia: '' }]
    await cargarPagos()
    await cargarTurnoAbierto()
    await cargarTurnos()
  } catch (err) {
    errorPagos.value = err.message
  }
}

async function anularPago(id) {
  errorPagos.value = ''
  mensajePagos.value = ''
  try {
    await apiFetch(`/pagos/${id}/anular`, { method: 'PATCH' })
    mensajePagos.value = `Pago #${id} anulado.`
    await cargarPagos()
    await cargarTurnoAbierto()
    await cargarTurnos()
  } catch (err) {
    errorPagos.value = err.message
  }
}

onMounted(() => {
  if (usuarioActual.value) {
    cargarMetodosYPedidos()
    cargarPagos()
    if (esPersonal()) {
      cargarTurnoAbierto()
      cargarTurnos()
    }
  }
})
</script>

<template>
  <div>
    <h2 class="titulo-con-icono"><span class="icono icono-caja" aria-hidden="true"></span><span>Caja y pagos</span></h2>

    <p v-if="!usuarioActual" class="aviso-info">
      Inicia sesión para consultar pagos o gestionar turnos de caja.
    </p>

    <template v-else>
      <section v-if="esPersonal()" class="bloque">
        <h3 class="titulo-con-icono"><span class="icono icono-caja" aria-hidden="true"></span><span>Turno de caja actual (Cajas_Turnos)</span></h3>
        <p v-if="errorCaja" class="mensaje-error">{{ errorCaja }}</p>
        <p v-if="mensajeCaja" class="mensaje-exito">{{ mensajeCaja }}</p>

        <template v-if="!turnoAbierto">
          <p class="mensaje-estado">No tienes una caja abierta en este momento.</p>
          <form class="formulario-linea" @submit.prevent="abrirCaja">
            <div class="campo">
              <label for="caja-ini">Monto inicial</label>
              <input id="caja-ini" v-model="montoInicial" type="number" step="0.01" min="0" required />
            </div>
            <button type="submit"><span class="icono icono-agregar" aria-hidden="true"></span><span>Abrir caja</span></button>
          </form>
        </template>

        <template v-else>
          <div class="tabla-contenedor">
            <table>
              <tbody>
                <tr>
                  <th>ID Turno</th>
                  <td>{{ turnoAbierto.id }}</td>
                  <th>Apertura</th>
                  <td>{{ formatearFecha(turnoAbierto.fechaApertura) }}</td>
                </tr>
                <tr>
                  <th>Monto inicial</th>
                  <td>{{ turnoAbierto.montoInicial }}</td>
                  <th>Pagos activos / Total</th>
                  <td>{{ turnoAbierto.cantidadPagos }} / {{ turnoAbierto.totalPagos }}</td>
                </tr>
              </tbody>
            </table>
          </div>

          <form class="formulario-linea separado" @submit.prevent="cerrarCaja">
            <div class="campo">
              <label for="caja-fin">Monto final declarado</label>
              <input
                id="caja-fin"
                v-model="montoFinalDeclarado"
                type="number"
                step="0.01"
                min="0"
                required
              />
            </div>
            <button type="submit"><span class="icono icono-guardar" aria-hidden="true"></span><span>Cerrar caja actual</span></button>
          </form>
        </template>

        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Historial de turnos</span></h3>
        <form class="formulario-linea" @submit.prevent="cargarTurnos">
          <div class="campo">
            <label for="f-caja-estado">Estado</label>
            <select id="f-caja-estado" v-model="filtroTurnoEstado">
              <option value="">Todos</option>
              <option value="Abierta">Abierta</option>
              <option value="Cerrada">Cerrada</option>
            </select>
          </div>
          <div class="campo">
            <label for="f-caja-desde">Desde</label>
            <input id="f-caja-desde" v-model="filtroTurnoDesde" type="date" />
          </div>
          <div class="campo">
            <label for="f-caja-hasta">Hasta</label>
            <input id="f-caja-hasta" v-model="filtroTurnoHasta" type="date" />
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <p v-if="cargandoTurnos" class="mensaje-estado">Cargando información</p>
        <p v-else-if="turnos.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Empleado</th>
                <th>Apertura</th>
                <th>Cierre</th>
                <th>Inicial</th>
                <th>Declarado</th>
                <th>Pagos</th>
                <th>Total cobrado</th>
                <th>Estado</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="t in turnos" :key="t.id">
                <td>{{ t.id }}</td>
                <td>{{ t.empleado || t.empleadoId }}</td>
                <td>{{ formatearFecha(t.fechaApertura) }}</td>
                <td>{{ formatearFecha(t.fechaCierre) }}</td>
                <td>{{ t.montoInicial }}</td>
                <td>{{ t.montoFinalDeclarado ?? '-' }}</td>
                <td>{{ t.cantidadPagos }}</td>
                <td>{{ t.totalPagos }}</td>
                <td><span class="estado-pill" :class="'estado-pill--' + (t.estado || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/\s+/g,'')">{{ t.estado }}</span></td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-caja" aria-hidden="true"></span><span>Métodos de pago (Metodos_Pago)</span></h3>
      </div>
        <p v-if="metodosPago.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Nombre</th>
                <th>Descripción</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="mp in metodosPago" :key="mp.id">
                <td>{{ mp.id }}</td>
                <td>{{ mp.nombre }}</td>
                <td>{{ mp.descripcion || '-' }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section v-if="esPersonal()" class="bloque">
        <h3 class="titulo-con-icono"><span class="icono icono-caja" aria-hidden="true"></span><span>Registrar pago (Pagos, Detalle_Pagos)</span></h3>
        <p v-if="errorPagos" class="mensaje-error">{{ errorPagos }}</p>
        <p v-if="mensajePagos" class="mensaje-exito">{{ mensajePagos }}</p>

        <form @submit.prevent="registrarPago">
          <div class="campo">
            <label for="pago-pedido">Pedido</label>
            <select id="pago-pedido" v-model="pagoPedidoId" required>
              <option value="" disabled>Selecciona un pedido</option>
              <option v-for="p in pedidos" :key="p.id" :value="p.id">
                Pedido #{{ p.id }} - Total: {{ p.total }} ({{ p.estado }})
              </option>
            </select>
          </div>

          <p v-if="pedidoSeleccionado" class="mensaje-estado">
            Total del pedido seleccionado: {{ pedidoSeleccionado.total }}
          </p>

          <div v-if="esAdmin()" class="campo">
            <label for="pago-turno">ID Turno de caja (opcional, por defecto tu caja abierta)</label>
            <input id="pago-turno" v-model="pagoTurnoCajaId" type="number" min="1" />
          </div>

          <div class="tabla-contenedor">
            <table>
              <thead>
                <tr>
                  <th>Método de pago</th>
                  <th>Monto</th>
                  <th>Referencia</th>
                  <th>Quitar</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(det, idx) in detallesPago" :key="idx">
                  <td>
                    <select v-model="det.metodoPagoId" required>
                      <option value="" disabled>Selecciona</option>
                      <option v-for="mp in metodosPago" :key="mp.id" :value="mp.id">
                        {{ mp.nombre }}
                      </option>
                    </select>
                  </td>
                  <td>
                    <input v-model="det.monto" type="number" step="0.01" min="0.01" required />
                  </td>
                  <td>
                    <input v-model="det.referencia" type="text" maxlength="255" />
                  </td>
                  <td>
                    <button type="button" class="btn-peligro" @click="quitarDetalle(idx)" :disabled="detallesPago.length === 1"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Quitar</span></button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="acciones">
            <button type="button" class="btn-secundario" @click="agregarDetalle"><span class="icono icono-agregar" aria-hidden="true"></span><span>Agregar otro método</span></button>
            <strong>Suma ingresada: {{ totalDetallesPago }}</strong>
          </div>

          <div class="acciones">
            <button type="submit"><span class="icono icono-agregar" aria-hidden="true"></span><span>Registrar pago</span></button>
          </div>
        </form>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-caja" aria-hidden="true"></span><span>Listado de pagos (Pagos, Detalle_Pagos)</span></h3>
      </div>
        <p v-if="!esPersonal() && errorPagos" class="mensaje-error">{{ errorPagos }}</p>
        <p v-if="!esPersonal() && mensajePagos" class="mensaje-exito">{{ mensajePagos }}</p>

        <form class="formulario-linea" @submit.prevent="cargarPagos">
          <div class="campo">
            <label for="f-pago-ped">Filtrar por ID Pedido</label>
            <input id="f-pago-ped" v-model="filtroPagoPedidoId" type="number" min="1" />
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <p v-if="cargandoPagos" class="mensaje-estado">Cargando información</p>
        <p v-else-if="pagos.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Pedido</th>
                <th>Turno Caja</th>
                <th>Fecha</th>
                <th>Total</th>
                <th>Estado</th>
                <th>Detalle de pago</th>
                <th>Factura</th>
                <th v-if="esAdmin()">Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="pg in pagos" :key="pg.id">
                <td>{{ pg.id }}</td>
                <td>#{{ pg.pedidoId }}</td>
                <td>#{{ pg.turnoCajaId }}</td>
                <td>{{ formatearFecha(pg.fechaPago) }}</td>
                <td>{{ pg.total }}</td>
                <td><span :class="['estado-pill', pg.estado ? 'estado-pill--activo' : 'estado-pill--anulado']">{{ pg.estado ? 'Activo' : 'Anulado' }}</span></td>
                <td>
                  <ul class="lista-simple">
                    <li v-for="d in pg.detalles" :key="d.metodoPagoId">
                      {{ d.metodoPago }}: {{ d.monto }}
                      <span v-if="d.referencia"> ({{ d.referencia }})</span>
                    </li>
                  </ul>
                </td>
                <td>
                  {{ pg.factura ? `${pg.factura.numeroFactura} (${pg.factura.estado})` : 'Sin factura' }}
                </td>
                <td v-if="esAdmin()">
                  <button v-if="pg.estado" type="button" @click="anularPago(pg.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Anular pago</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </div>
</template>
