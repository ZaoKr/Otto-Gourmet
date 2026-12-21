<script setup>
import { onMounted, ref } from 'vue'
import { apiFetch, construirQuery, esAdmin, esPersonal, formatearFecha, usuarioActual } from '../api'

// Datos fiscales
const clientes = ref([])
const clienteIdConsulta = ref('')
const datosFiscales = ref([])
const cargandoDatos = ref(false)
const errorDatos = ref('')
const mensajeDatos = ref('')

const datoEditandoId = ref(null)
const razonSocial = ref('')
const numeroDocumento = ref('')
const tipoDocumento = ref('NIT')

// Facturas
const pagos = ref([])
const facturas = ref([])
const cargandoFacturas = ref(false)
const errorFacturas = ref('')
const mensajeFacturas = ref('')

const filtroFacturaPagoId = ref('')
const facPagoId = ref('')
const facModoDato = ref('existente')
const facDatoFiscalId = ref('')
const facRazonSocial = ref('')
const facNumeroDocumento = ref('')
const facTipoDocumento = ref('NIT')

async function cargarClientes() {
  if (!esPersonal()) {
    clientes.value = []
    return
  }

  try {
    clientes.value = await apiFetch('/clientes')
  } catch (err) {
    errorDatos.value = err.message
    clientes.value = []
  }
}

async function cargarDatosFiscales() {
  if (!usuarioActual.value) return
  if (esPersonal() && !clienteIdConsulta.value) {
    datosFiscales.value = []
    return
  }

  cargandoDatos.value = true
  errorDatos.value = ''
  try {
    const query = esPersonal() ? construirQuery({ clienteId: clienteIdConsulta.value }) : ''
    datosFiscales.value = await apiFetch(`/facturas/datos-fiscales${query}`)
  } catch (err) {
    errorDatos.value = err.message
    datosFiscales.value = []
  } finally {
    cargandoDatos.value = false
  }
}

function editarDatoFiscal(dato) {
  datoEditandoId.value = dato.id
  razonSocial.value = dato.razonSocial
  numeroDocumento.value = dato.numeroDocumento
  tipoDocumento.value = dato.tipoDocumento
  errorDatos.value = ''
  mensajeDatos.value = ''
}

function limpiarFormDato() {
  datoEditandoId.value = null
  razonSocial.value = ''
  numeroDocumento.value = ''
  tipoDocumento.value = 'NIT'
}

async function guardarDatoFiscal() {
  errorDatos.value = ''
  mensajeDatos.value = ''
  try {
    const cuerpo = {
      razonSocial: razonSocial.value,
      numeroDocumento: numeroDocumento.value,
      tipoDocumento: tipoDocumento.value
    }

    if (datoEditandoId.value) {
      await apiFetch(`/facturas/datos-fiscales/${datoEditandoId.value}`, {
        method: 'PUT',
        body: cuerpo
      })
      mensajeDatos.value = 'Dato fiscal actualizado.'
    } else {
      await apiFetch('/facturas/datos-fiscales', {
        method: 'POST',
        body: cuerpo
      })
      mensajeDatos.value = 'Dato fiscal creado.'
    }

    limpiarFormDato()
    await cargarDatosFiscales()
  } catch (err) {
    errorDatos.value = err.message
  }
}

async function eliminarDatoFiscal(id) {
  errorDatos.value = ''
  mensajeDatos.value = ''
  try {
    const res = await apiFetch(`/facturas/datos-fiscales/${id}`, { method: 'DELETE' })
    mensajeDatos.value = res?.mensaje || 'Dato fiscal eliminado.'
    await cargarDatosFiscales()
  } catch (err) {
    errorDatos.value = err.message
  }
}

async function cargarPagosDisponibles() {
  if (!usuarioActual.value) return
  try {
    pagos.value = await apiFetch('/pagos')
  } catch (err) {
    errorFacturas.value = err.message
  }
}

async function cargarFacturas() {
  if (!usuarioActual.value) return
  cargandoFacturas.value = true
  errorFacturas.value = ''
  try {
    const query = construirQuery({ pagoId: filtroFacturaPagoId.value })
    facturas.value = await apiFetch(`/facturas${query}`)
  } catch (err) {
    errorFacturas.value = err.message
  } finally {
    cargandoFacturas.value = false
  }
}

async function emitirFactura() {
  errorFacturas.value = ''
  mensajeFacturas.value = ''
  try {
    const cuerpo = {
      pagoId: Number(facPagoId.value)
    }

    if (facModoDato.value === 'existente' && facDatoFiscalId.value !== '') {
      cuerpo.datoFiscalId = Number(facDatoFiscalId.value)
    } else if (facModoDato.value === 'nuevo') {
      cuerpo.datoFiscal = {
        razonSocial: facRazonSocial.value,
        numeroDocumento: facNumeroDocumento.value,
        tipoDocumento: facTipoDocumento.value
      }
    }

    await apiFetch('/facturas', { method: 'POST', body: cuerpo })
    mensajeFacturas.value = 'Factura emitida correctamente.'
    facPagoId.value = ''
    facDatoFiscalId.value = ''
    facRazonSocial.value = ''
    facNumeroDocumento.value = ''
    await cargarFacturas()
    await cargarPagosDisponibles()
  } catch (err) {
    errorFacturas.value = err.message
  }
}

async function anularFactura(id) {
  errorFacturas.value = ''
  mensajeFacturas.value = ''
  try {
    await apiFetch(`/facturas/${id}/anular`, { method: 'PATCH' })
    mensajeFacturas.value = `Factura #${id} anulada.`
    await cargarFacturas()
    await cargarPagosDisponibles()
  } catch (err) {
    errorFacturas.value = err.message
  }
}

onMounted(() => {
  if (usuarioActual.value) {
    if (!esPersonal()) {
      cargarDatosFiscales()
    } else {
      cargarClientes()
    }
    cargarPagosDisponibles()
    cargarFacturas()
  }
})
</script>

<template>
  <div>
    <h2 class="titulo-con-icono"><span class="icono icono-facturas" aria-hidden="true"></span><span>Clientes, datos fiscales y facturación</span></h2>

    <p v-if="!usuarioActual" class="aviso-info">
      Inicia sesión para gestionar datos fiscales y facturas.
    </p>

    <template v-else>
      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-facturas" aria-hidden="true"></span><span>Datos fiscales de clientes (Clientes, Clientes_Datos_Fiscales)</span></h3>
      </div>
        <p v-if="esPersonal()" class="aviso-info">
          Selecciona un cliente de la lista para consultar o editar sus datos fiscales.
        </p>

        <p v-if="errorDatos" class="mensaje-error">{{ errorDatos }}</p>
        <p v-if="mensajeDatos" class="mensaje-exito">{{ mensajeDatos }}</p>

        <form v-if="esPersonal()" class="formulario-linea" @submit.prevent="cargarDatosFiscales">
          <div class="campo">
            <label for="df-cliente-id">Cliente</label>
            <select id="df-cliente-id" v-model="clienteIdConsulta" required>
              <option value="" disabled>Selecciona un cliente</option>
              <option v-for="c in clientes" :key="c.usuarioId" :value="c.usuarioId">
                #{{ c.usuarioId }} - {{ c.usuario?.nombre }} {{ c.usuario?.apellido }} ({{ c.usuario?.email }})
              </option>
            </select>
          </div>
          <button type="submit">Consultar datos fiscales</button>
        </form>

        <form
          v-if="usuarioActual.esCliente || datoEditandoId"
          class="formulario-linea separado"
          @submit.prevent="guardarDatoFiscal"
        >
          <div class="campo">
            <label for="df-razon">Razón social</label>
            <input id="df-razon" v-model="razonSocial" type="text" required />
          </div>
          <div class="campo">
            <label for="df-doc">Número de documento</label>
            <input id="df-doc" v-model="numeroDocumento" type="text" required />
          </div>
          <div class="campo">
            <label for="df-tipo">Tipo de documento</label>
            <input id="df-tipo" v-model="tipoDocumento" type="text" placeholder="NIT / CI" required />
          </div>
          <div class="acciones">
            <button type="submit">{{ datoEditandoId ? 'Guardar cambios' : 'Agregar dato fiscal' }}</button>
            <button v-if="datoEditandoId" type="button" @click="limpiarFormDato"><span class="icono icono-error" aria-hidden="true"></span><span>Cancelar</span></button>
          </div>
        </form>

        <p v-if="cargandoDatos" class="mensaje-estado">Cargando información</p>
        <p v-else-if="datosFiscales.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>ID Cliente</th>
                <th>Razón social</th>
                <th>Documento</th>
                <th>Tipo</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="d in datosFiscales" :key="d.id">
                <td>{{ d.id }}</td>
                <td>{{ d.clienteId }}</td>
                <td>{{ d.razonSocial }}</td>
                <td>{{ d.numeroDocumento }}</td>
                <td>{{ d.tipoDocumento }}</td>
                <td class="acciones">
                  <button type="button" class="btn-secundario" @click="editarDatoFiscal(d)"><span class="icono icono-editar" aria-hidden="true"></span><span>Editar</span></button>
                  <button v-if="esAdmin() || !esPersonal()" type="button" @click="eliminarDatoFiscal(d.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Eliminar</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-facturas" aria-hidden="true"></span><span>Emitir factura (Facturas)</span></h3>
      </div>
        <p v-if="errorFacturas" class="mensaje-error">{{ errorFacturas }}</p>
        <p v-if="mensajeFacturas" class="mensaje-exito">{{ mensajeFacturas }}</p>

        <form @submit.prevent="emitirFactura">
          <div class="campo">
            <label for="fac-pago">Pago a facturar</label>
            <select id="fac-pago" v-model="facPagoId" required>
              <option value="" disabled>Selecciona un pago activo sin factura</option>
              <option
                v-for="pg in pagos.filter((x) => x.estado && !x.factura)"
                :key="pg.id"
                :value="pg.id"
              >
                Pago #{{ pg.id }} - Pedido #{{ pg.pedidoId }} - Total: {{ pg.total }}
              </option>
            </select>
          </div>

          <div class="campo">
            <label for="fac-modo">Datos fiscales a usar</label>
            <select id="fac-modo" v-model="facModoDato">
              <option value="existente">Usar ID de dato fiscal existente</option>
              <option value="nuevo">Ingresar datos fiscales nuevos</option>
              <option value="primero">Usar primer dato fiscal registrado del cliente</option>
            </select>
          </div>

          <div v-if="facModoDato === 'existente'" class="campo">
            <label for="fac-df-id">ID Dato fiscal</label>
            <select v-if="datosFiscales.length > 0" id="fac-df-id" v-model="facDatoFiscalId" required>
              <option value="" disabled>Selecciona</option>
              <option v-for="d in datosFiscales" :key="d.id" :value="d.id">
                #{{ d.id }} - {{ d.razonSocial }} ({{ d.tipoDocumento }} {{ d.numeroDocumento }})
              </option>
            </select>
            <input v-else id="fac-df-id" v-model="facDatoFiscalId" type="number" min="1" required />
          </div>

          <template v-if="facModoDato === 'nuevo'">
            <div class="campo">
              <label for="fac-razon">Razón social</label>
              <input id="fac-razon" v-model="facRazonSocial" type="text" required />
            </div>
            <div class="campo">
              <label for="fac-doc">Número de documento</label>
              <input id="fac-doc" v-model="facNumeroDocumento" type="text" required />
            </div>
            <div class="campo">
              <label for="fac-tipo">Tipo de documento</label>
              <input id="fac-tipo" v-model="facTipoDocumento" type="text" required />
            </div>
          </template>

          <div class="acciones">
            <button type="submit"><span class="icono icono-agregar" aria-hidden="true"></span><span>Emitir factura</span></button>
          </div>
        </form>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-facturas" aria-hidden="true"></span><span>Listado de facturas (Facturas)</span></h3>
      </div>
        <form class="formulario-linea" @submit.prevent="cargarFacturas">
          <div class="campo">
            <label for="f-fac-pago">Filtrar por ID Pago</label>
            <input id="f-fac-pago" v-model="filtroFacturaPagoId" type="number" min="1" />
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <p v-if="cargandoFacturas" class="mensaje-estado">Cargando información</p>
        <p v-else-if="facturas.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Número factura</th>
                <th>Código autorización</th>
                <th>Fecha emisión</th>
                <th>ID Pago</th>
                <th>Datos fiscales</th>
                <th>Estado</th>
                <th v-if="esAdmin()">Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="f in facturas" :key="f.id">
                <td>{{ f.id }}</td>
                <td>{{ f.numeroFactura }}</td>
                <td>{{ f.codigoAutorizacion }}</td>
                <td>{{ formatearFecha(f.fechaEmision) }}</td>
                <td>#{{ f.pagoId }}</td>
                <td>
                  <template v-if="f.datoFiscal">
                    {{ f.datoFiscal.razonSocial }} ({{ f.datoFiscal.tipoDocumento }} {{ f.datoFiscal.numeroDocumento }})
                  </template>
                  <template v-else>{{ f.datoFiscalId }}</template>
                </td>
                <td><span class="estado-pill" :class="'estado-pill--' + (f.estado || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/\s+/g,'')">{{ f.estado }}</span></td>
                <td v-if="esAdmin()">
                  <button v-if="f.estado === 'Emitida'" type="button" @click="anularFactura(f.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Anular factura</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </div>
</template>
