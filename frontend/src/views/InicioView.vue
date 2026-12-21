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
  <div class="vista">
    <div class="vista-encabezado">
      <h2 class="titulo-con-icono"><span class="icono icono-inicio" aria-hidden="true"></span><span>Inicio</span></h2>
      <p class="vista-descripcion">Resumen operativo y estado general del sistema.</p>
    </div>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Estado del servidor</span></h3>
      </div>
      <p v-if="cargandoEstado" class="mensaje-estado">Cargando información del servidor...</p>
      <p v-else-if="errorEstado" class="mensaje-error">{{ errorEstado }}</p>
      <div v-else-if="estadoApi" class="tabla-contenedor">
        <table>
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
      </div>
      <p v-else class="mensaje-estado">No hay información disponible.</p>
    </section>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Resumen del día (administrador)</span></h3>
      </div>
      <p v-if="!usuarioActual" class="aviso-info">
        Inicia sesión para consultar las operaciones del restaurante.
      </p>
      <p v-else-if="!esAdmin()" class="aviso-info">
        El resumen administrativo diario solo está disponible para el rol admin.
      </p>
      <template v-else>
        <p v-if="cargandoResumen" class="mensaje-estado">Cargando resumen del día...</p>
        <p v-else-if="errorResumen" class="mensaje-error">{{ errorResumen }}</p>
        <template v-else-if="resumenAdmin">
          <div class="resumen-cards">
            <div class="resumen-card"><span class="resumen-label">Pedidos hoy</span><strong class="resumen-valor">{{ resumenAdmin.pedidosHoy }}</strong></div>
            <div class="resumen-card"><span class="resumen-label">Ventas hoy</span><strong class="resumen-valor">{{ resumenAdmin.ventasHoy }}</strong></div>
            <div class="resumen-card"><span class="resumen-label">Pendientes</span><strong class="resumen-valor">{{ resumenAdmin.pendientes }}</strong></div>
            <div class="resumen-card"><span class="resumen-label">En preparación</span><strong class="resumen-valor">{{ resumenAdmin.enPreparacion }}</strong></div>
            <div class="resumen-card"><span class="resumen-label">Listos</span><strong class="resumen-valor">{{ resumenAdmin.listos }}</strong></div>
            <div class="resumen-card"><span class="resumen-label">Clientes / Productos</span><strong class="resumen-valor">{{ resumenAdmin.clientes }} / {{ resumenAdmin.productos }}</strong></div>
          </div>

          <div class="bloque-seccion">
            <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Productos más vendidos hoy</span></h3>
            <p v-if="resumenAdmin.topProductos.length === 0" class="mensaje-estado">
              No hay ventas registradas hoy.
            </p>
            <div v-else class="tabla-contenedor">
              <table>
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
            </div>
          </div>
        </template>
      </template>
    </section>
  </div>
</template>
