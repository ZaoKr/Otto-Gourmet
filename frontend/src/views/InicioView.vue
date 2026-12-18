<script setup>
import { onMounted, ref } from 'vue'
import { apiFetch, esAdmin, formatearFecha, usuarioActual } from '../api'

const estadoApi = ref(null)
const cargandoEstado = ref(false)
const errorEstado = ref('')

const resumenAdmin = ref(null)
const cargandoResumen = ref(false)
const errorResumen = ref('')

async function cargarEstado() {
  cargandoEstado.value = true
  errorEstado.value = ''
  try {
    estadoApi.value = await apiFetch('/estado')
  } catch (err) {
    errorEstado.value = err.message
  } finally {
    cargandoEstado.value = false
  }
}

async function cargarResumen() {
  if (!esAdmin()) {
    resumenAdmin.value = null
    return
  }

  cargandoResumen.value = true
  errorResumen.value = ''
  try {
    resumenAdmin.value = await apiFetch('/admin/resumen')
  } catch (err) {
    errorResumen.value = err.message
  } finally {
    cargandoResumen.value = false
  }
}

onMounted(() => {
  cargarEstado()
  cargarResumen()
})
</script>

<template>
  <div>
    <h2>Inicio</h2>

    <section class="bloque">
      <h3>Estado del servidor</h3>
      <p v-if="cargandoEstado" class="mensaje-estado">Cargando...</p>
      <p v-else-if="errorEstado" class="mensaje-error">{{ errorEstado }}</p>
      <table v-else-if="estadoApi">
        <tbody>
          <tr>
            <th>Estado</th>
            <td>{{ estadoApi.estado }}</td>
          </tr>
          <tr>
            <th>Base de datos</th>
            <td>{{ estadoApi.baseDatos }}</td>
          </tr>
          <tr>
            <th>Hora del servidor</th>
            <td>{{ formatearFecha(estadoApi.hora) }}</td>
          </tr>
        </tbody>
      </table>
      <p v-else class="mensaje-estado">No hay registros todavía.</p>
    </section>

    <section class="bloque">
      <h3>Resumen del día (administrador)</h3>
      <p v-if="!usuarioActual" class="aviso-info">
        Inicia sesión para consultar las operaciones del restaurante.
      </p>
      <p v-else-if="!esAdmin()" class="aviso-info">
        El resumen administrativo diario solo está disponible para el rol admin.
      </p>
      <template v-else>
        <p v-if="cargandoResumen" class="mensaje-estado">Cargando...</p>
        <p v-else-if="errorResumen" class="mensaje-error">{{ errorResumen }}</p>
        <template v-else-if="resumenAdmin">
          <table>
            <tbody>
              <tr>
                <th>Pedidos hoy</th>
                <td>{{ resumenAdmin.pedidosHoy }}</td>
                <th>Ventas hoy</th>
                <td>{{ resumenAdmin.ventasHoy }}</td>
              </tr>
              <tr>
                <th>Pendientes</th>
                <td>{{ resumenAdmin.pendientes }}</td>
                <th>En preparación</th>
                <td>{{ resumenAdmin.enPreparacion }}</td>
              </tr>
              <tr>
                <th>Listos</th>
                <td>{{ resumenAdmin.listos }}</td>
                <th>Clientes / Productos</th>
                <td>{{ resumenAdmin.clientes }} / {{ resumenAdmin.productos }}</td>
              </tr>
            </tbody>
          </table>

          <h3>Productos más vendidos hoy</h3>
          <p v-if="resumenAdmin.topProductos.length === 0" class="mensaje-estado">
            No hay registros todavía.
          </p>
          <table v-else>
            <thead>
              <tr>
                <th>Producto</th>
                <th>Cantidad</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in resumenAdmin.topProductos" :key="item.nombre">
                <td>{{ item.nombre }}</td>
                <td>{{ item.cantidad }}</td>
              </tr>
            </tbody>
          </table>
        </template>
      </template>
    </section>
  </div>
</template>
