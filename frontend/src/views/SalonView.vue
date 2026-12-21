<script setup>
import { onMounted, ref } from 'vue'
import { apiFetch, construirQuery, esAdmin, esPersonal, formatearFecha, usuarioActual } from '../api'

// Mesas
const mesas = ref([])
const cargandoMesas = ref(false)
const errorMesas = ref('')
const mensajeMesas = ref('')

const filtroDisponibles = ref('')
const mesaEditandoId = ref(null)
const mesaNumero = ref(1)
const mesaCapacidad = ref(4)
const mesaEstado = ref(true)

// Reservaciones
const reservas = ref([])
const cargandoReservas = ref(false)
const errorReservas = ref('')
const mensajeReservas = ref('')

const filtroFecha = ref('')
const filtroEstado = ref('')

const resClienteId = ref('')
const resMesaId = ref('')
const resFechaHora = ref('')
const resCantidadPersonas = ref(2)

async function cargarMesas() {
  cargandoMesas.value = true
  errorMesas.value = ''
  try {
    const query = construirQuery({ disponibles: filtroDisponibles.value })
    mesas.value = await apiFetch(`/mesas${query}`)
  } catch (err) {
    errorMesas.value = err.message
  } finally {
    cargandoMesas.value = false
  }
}

function editarMesa(mesa) {
  mesaEditandoId.value = mesa.id
  mesaNumero.value = mesa.numeroMesa
  mesaCapacidad.value = mesa.capacidad
  mesaEstado.value = mesa.estado
  errorMesas.value = ''
  mensajeMesas.value = ''
}

function limpiarFormMesa() {
  mesaEditandoId.value = null
  mesaNumero.value = 1
  mesaCapacidad.value = 4
  mesaEstado.value = true
}

async function guardarMesa() {
  errorMesas.value = ''
  mensajeMesas.value = ''
  try {
    const cuerpo = {
      numeroMesa: Number(mesaNumero.value),
      capacidad: Number(mesaCapacidad.value),
      estado: mesaEstado.value
    }

    if (mesaEditandoId.value) {
      await apiFetch(`/mesas/${mesaEditandoId.value}`, { method: 'PUT', body: cuerpo })
      mensajeMesas.value = 'Mesa actualizada.'
    } else {
      await apiFetch('/mesas', { method: 'POST', body: cuerpo })
      mensajeMesas.value = 'Mesa creada.'
    }
    limpiarFormMesa()
    await cargarMesas()
  } catch (err) {
    errorMesas.value = err.message
  }
}

async function cambiarEstadoMesa(mesa) {
  errorMesas.value = ''
  mensajeMesas.value = ''
  try {
    await apiFetch(`/mesas/${mesa.id}/estado`, {
      method: 'PATCH',
      body: { estado: !mesa.estado }
    })
    mensajeMesas.value = 'Estado de mesa actualizado.'
    await cargarMesas()
  } catch (err) {
    errorMesas.value = err.message
  }
}

async function eliminarMesa(id) {
  errorMesas.value = ''
  mensajeMesas.value = ''
  try {
    const res = await apiFetch(`/mesas/${id}`, { method: 'DELETE' })
    mensajeMesas.value = res?.mensaje || 'Mesa eliminada.'
    await cargarMesas()
  } catch (err) {
    errorMesas.value = err.message
  }
}

async function cargarReservas() {
  if (!usuarioActual.value) return
  cargandoReservas.value = true
  errorReservas.value = ''
  try {
    const query = construirQuery({
      fecha: filtroFecha.value,
      estado: filtroEstado.value
    })
    reservas.value = await apiFetch(`/reservas${query}`)
  } catch (err) {
    errorReservas.value = err.message
  } finally {
    cargandoReservas.value = false
  }
}

async function crearReserva() {
  errorReservas.value = ''
  mensajeReservas.value = ''
  try {
    const cuerpo = {
      mesaId: Number(resMesaId.value),
      fechaHora: resFechaHora.value.length === 16 ? `${resFechaHora.value}:00` : resFechaHora.value,
      cantidadPersonas: Number(resCantidadPersonas.value)
    }

    if (esPersonal() && resClienteId.value !== '') {
      cuerpo.clienteId = Number(resClienteId.value)
    }

    await apiFetch('/reservas', { method: 'POST', body: cuerpo })
    mensajeReservas.value = 'Reservación creada.'
    resClienteId.value = ''
    resFechaHora.value = ''
    resCantidadPersonas.value = 2
    await cargarReservas()
  } catch (err) {
    errorReservas.value = err.message
  }
}

async function cambiarEstadoReserva(id, estado) {
  errorReservas.value = ''
  mensajeReservas.value = ''
  try {
    await apiFetch(`/reservas/${id}/estado`, {
      method: 'PATCH',
      body: { estado }
    })
    mensajeReservas.value = `Reservación actualizada a ${estado}.`
    await cargarReservas()
  } catch (err) {
    errorReservas.value = err.message
  }
}

async function eliminarReserva(id) {
  errorReservas.value = ''
  mensajeReservas.value = ''
  try {
    const res = await apiFetch(`/reservas/${id}`, { method: 'DELETE' })
    mensajeReservas.value = res?.mensaje || 'Reservación eliminada.'
    await cargarReservas()
  } catch (err) {
    errorReservas.value = err.message
  }
}

onMounted(() => {
  cargarMesas()
  if (usuarioActual.value) {
    cargarReservas()
  }
})
</script>

<template>
  <div>
    <h2 class="titulo-con-icono"><span class="icono icono-mesas" aria-hidden="true"></span><span>Salón y reservaciones</span></h2>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-mesas" aria-hidden="true"></span><span>Mesas (Mesas)</span></h3>
      </div>
      <p v-if="errorMesas" class="mensaje-error">{{ errorMesas }}</p>
      <p v-if="mensajeMesas" class="mensaje-exito">{{ mensajeMesas }}</p>

      <form class="formulario-linea" @submit.prevent="cargarMesas">
        <div class="campo">
          <label for="f-mesa-disp">Disponibilidad</label>
          <select id="f-mesa-disp" v-model="filtroDisponibles">
            <option value="">Todas</option>
            <option value="true">Disponibles</option>
            <option value="false">No disponibles</option>
          </select>
        </div>
        <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
      </form>

      <div v-if="esAdmin()">
        <h3 class="titulo-con-icono"><span class="icono icono-mesas" aria-hidden="true"></span><span>{{ mesaEditandoId ? 'Editar mesa' : 'Nueva mesa' }}</span></h3>
        <form class="formulario-linea" @submit.prevent="guardarMesa">
          <div class="campo">
            <label for="mesa-num">Número de mesa</label>
            <input id="mesa-num" v-model="mesaNumero" type="number" min="1" max="999" required />
          </div>
          <div class="campo">
            <label for="mesa-cap">Capacidad</label>
            <input id="mesa-cap" v-model="mesaCapacidad" type="number" min="1" max="50" required />
          </div>
          <div class="campo-check">
            <input id="mesa-est" v-model="mesaEstado" type="checkbox" />
            <label for="mesa-est">Disponible</label>
          </div>
          <div class="acciones">
            <button type="submit">{{ mesaEditandoId ? 'Guardar mesa' : 'Crear mesa' }}</button>
            <button v-if="mesaEditandoId" type="button" @click="limpiarFormMesa"><span class="icono icono-error" aria-hidden="true"></span><span>Cancelar</span></button>
          </div>
        </form>
      </div>

      <p v-if="cargandoMesas" class="mensaje-estado">Cargando información</p>
      <p v-else-if="mesas.length === 0" class="mensaje-estado">No hay registros todavía.</p>
      <div v-else class="tabla-contenedor">
        <table>
          <thead>
            <tr>
              <th>ID</th>
              <th>Número</th>
              <th>Capacidad</th>
              <th>Estado</th>
              <th v-if="esPersonal()">Acciones</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="mesa in mesas" :key="mesa.id">
              <td>{{ mesa.id }}</td>
              <td>{{ mesa.numeroMesa }}</td>
              <td>{{ mesa.capacidad }} personas</td>
              <td><span :class="['estado-pill', mesa.estado ? 'estado-pill--disponible' : 'estado-pill--nodisponible']">{{ mesa.estado ? 'Disponible' : 'No disponible' }}</span></td>
              <td v-if="esPersonal()" class="acciones">
                <button type="button" class="btn-secundario" @click="cambiarEstadoMesa(mesa)">
                  {{ mesa.estado ? 'Marcar no disponible' : 'Marcar disponible' }}
                </button>
                <template v-if="esAdmin()">
                  <button type="button" class="btn-secundario" @click="editarMesa(mesa)"><span class="icono icono-editar" aria-hidden="true"></span><span>Editar</span></button>
                  <button type="button" class="btn-peligro" @click="eliminarMesa(mesa.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Eliminar</span></button>
                </template>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-mesas" aria-hidden="true"></span><span>Reservaciones (Reservaciones)</span></h3>
      </div>
      <p v-if="!usuarioActual" class="aviso-info">
        Inicia sesión para crear o consultar reservaciones.
      </p>
      <template v-else>
        <p v-if="errorReservas" class="mensaje-error">{{ errorReservas }}</p>
        <p v-if="mensajeReservas" class="mensaje-exito">{{ mensajeReservas }}</p>

        <form class="formulario-linea" @submit.prevent="crearReserva">
          <div v-if="esPersonal()" class="campo">
            <label for="res-cliente">ID Cliente</label>
            <input id="res-cliente" v-model="resClienteId" type="number" min="1" required />
          </div>
          <div class="campo">
            <label for="res-mesa">Mesa</label>
            <select id="res-mesa" v-model="resMesaId" required>
              <option value="" disabled>Selecciona una mesa</option>
              <option v-for="m in mesas" :key="m.id" :value="m.id">
                Mesa {{ m.numeroMesa }} (cap. {{ m.capacidad }})
              </option>
            </select>
          </div>
          <div class="campo">
            <label for="res-fecha">Fecha y hora</label>
            <input id="res-fecha" v-model="resFechaHora" type="datetime-local" required />
          </div>
          <div class="campo">
            <label for="res-personas">Personas</label>
            <input id="res-personas" v-model="resCantidadPersonas" type="number" min="1" max="50" required />
          </div>
          <button type="submit"><span class="icono icono-agregar" aria-hidden="true"></span><span>Crear reservación</span></button>
        </form>

        <h3 class="titulo-con-icono"><span class="icono icono-mesas" aria-hidden="true"></span><span>Lista de reservaciones</span></h3>
        <form class="formulario-linea" @submit.prevent="cargarReservas">
          <div class="campo">
            <label for="f-res-fecha">Fecha</label>
            <input id="f-res-fecha" v-model="filtroFecha" type="date" />
          </div>
          <div class="campo">
            <label for="f-res-estado">Estado</label>
            <select id="f-res-estado" v-model="filtroEstado">
              <option value="">Todos</option>
              <option value="Pendiente">Pendiente</option>
              <option value="Confirmada">Confirmada</option>
              <option value="Completada">Completada</option>
              <option value="Cancelada">Cancelada</option>
            </select>
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <p v-if="cargandoReservas" class="mensaje-estado">Cargando información</p>
        <p v-else-if="reservas.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Cliente</th>
                <th>Mesa</th>
                <th>Fecha y hora</th>
                <th>Personas</th>
                <th>Estado</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="r in reservas" :key="r.id">
                <td>{{ r.id }}</td>
                <td>{{ r.clienteNombre || r.clienteId }}</td>
                <td>Mesa {{ r.numeroMesa }}</td>
                <td>{{ formatearFecha(r.fechaHora) }}</td>
                <td>{{ r.cantidadPersonas }}</td>
                <td><span class="estado-pill" :class="'estado-pill--' + (r.estado || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/\s+/g,'')">{{ r.estado }}</span></td>
                <td class="acciones">
                  <button
                    v-if="esPersonal() && r.estado === 'Pendiente'"
                    type="button"
                    @click="cambiarEstadoReserva(r.id, 'Confirmada')"
                  >
                    Confirmar
                  </button>
                  <button
                    v-if="esPersonal() && r.estado === 'Confirmada'"
                    type="button"
                    @click="cambiarEstadoReserva(r.id, 'Completada')"
                  >
                    Completar
                  </button>
                  <button
                    v-if="r.estado === 'Pendiente' || r.estado === 'Confirmada'"
                    type="button"
                    @click="cambiarEstadoReserva(r.id, 'Cancelada')"
                  ><span class="icono icono-error" aria-hidden="true"></span><span>Cancelar</span></button>
                  <button v-if="esAdmin()" type="button" @click="eliminarReserva(r.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Eliminar</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </template>
    </section>
  </div>
</template>
