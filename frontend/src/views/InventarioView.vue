<script setup>
import { onMounted, ref } from 'vue'
import { apiFetch, construirQuery, esAdmin, esPersonal, formatearFecha } from '../api'

// Unidades de medida
const unidades = ref([])
const cargandoUnidades = ref(false)
const errorUnidades = ref('')

// Insumos
const insumos = ref([])
const cargandoInsumos = ref(false)
const errorInsumos = ref('')
const mensajeInsumos = ref('')

const filtroBuscar = ref('')
const filtroUnidadId = ref('')
const filtroEstado = ref('')

const insumoEditandoId = ref(null)
const insCodigo = ref('')
const insNombre = ref('')
const insUnidadId = ref('')
const insStockMinimo = ref(0)
const insStockInicial = ref(0)
const insEstado = ref(true)

// Movimientos de inventario
const movimientos = ref([])
const cargandoMovimientos = ref(false)
const errorMovimientos = ref('')
const mensajeMovimientos = ref('')

const filtroMovInsumoId = ref('')
const filtroMovTipo = ref('')
const filtroMovDesde = ref('')
const filtroMovHasta = ref('')

const movInsumoId = ref('')
const movTipo = ref('Entrada')
const movCantidad = ref(1)
const movMotivo = ref('')

async function cargarUnidades() {
  if (!esPersonal()) return
  cargandoUnidades.value = true
  errorUnidades.value = ''
  try {
    unidades.value = await apiFetch('/insumos/unidades')
  } catch (err) {
    errorUnidades.value = err.message
  } finally {
    cargandoUnidades.value = false
  }
}

async function cargarInsumos() {
  if (!esPersonal()) return
  cargandoInsumos.value = true
  errorInsumos.value = ''
  try {
    const query = construirQuery({
      buscar: filtroBuscar.value,
      unidadMedidaId: filtroUnidadId.value,
      estado: filtroEstado.value
    })
    insumos.value = await apiFetch(`/insumos${query}`)
  } catch (err) {
    errorInsumos.value = err.message
  } finally {
    cargandoInsumos.value = false
  }
}

function editarInsumo(ins) {
  insumoEditandoId.value = ins.id
  insCodigo.value = ins.codigo || ''
  insNombre.value = ins.nombre
  insUnidadId.value = ins.unidadMedidaId
  insStockMinimo.value = ins.stockMinimo
  insStockInicial.value = 0
  insEstado.value = ins.estado
  errorInsumos.value = ''
  mensajeInsumos.value = ''
}

function limpiarFormInsumo() {
  insumoEditandoId.value = null
  insCodigo.value = ''
  insNombre.value = ''
  insUnidadId.value = ''
  insStockMinimo.value = 0
  insStockInicial.value = 0
  insEstado.value = true
}

async function guardarInsumo() {
  errorInsumos.value = ''
  mensajeInsumos.value = ''
  try {
    const cuerpo = {
      codigo: insCodigo.value,
      nombre: insNombre.value,
      stockMinimo: Number(insStockMinimo.value),
      stockInicial: insumoEditandoId.value ? 0 : Number(insStockInicial.value),
      unidadMedidaId: Number(insUnidadId.value),
      estado: insEstado.value
    }

    if (insumoEditandoId.value) {
      await apiFetch(`/insumos/${insumoEditandoId.value}`, { method: 'PUT', body: cuerpo })
      mensajeInsumos.value = 'Insumo actualizado.'
    } else {
      await apiFetch('/insumos', { method: 'POST', body: cuerpo })
      mensajeInsumos.value = 'Insumo creado.'
    }
    limpiarFormInsumo()
    await cargarInsumos()
    await cargarMovimientos()
  } catch (err) {
    errorInsumos.value = err.message
  }
}

async function cambiarEstadoInsumo(ins) {
  errorInsumos.value = ''
  mensajeInsumos.value = ''
  try {
    await apiFetch(`/insumos/${ins.id}/estado`, {
      method: 'PATCH',
      body: { estado: !ins.estado }
    })
    mensajeInsumos.value = 'Estado de insumo actualizado.'
    await cargarInsumos()
  } catch (err) {
    errorInsumos.value = err.message
  }
}

async function eliminarInsumo(id) {
  errorInsumos.value = ''
  mensajeInsumos.value = ''
  try {
    const res = await apiFetch(`/insumos/${id}`, { method: 'DELETE' })
    mensajeInsumos.value = res?.mensaje || 'Insumo eliminado.'
    await cargarInsumos()
  } catch (err) {
    errorInsumos.value = err.message
  }
}

async function cargarMovimientos() {
  if (!esPersonal()) return
  cargandoMovimientos.value = true
  errorMovimientos.value = ''
  try {
    const query = construirQuery({
      insumoId: filtroMovInsumoId.value,
      tipo: filtroMovTipo.value,
      desde: filtroMovDesde.value,
      hasta: filtroMovHasta.value
    })
    movimientos.value = await apiFetch(`/inventario/movimientos${query}`)
  } catch (err) {
    errorMovimientos.value = err.message
  } finally {
    cargandoMovimientos.value = false
  }
}

async function registrarMovimiento() {
  errorMovimientos.value = ''
  mensajeMovimientos.value = ''
  try {
    await apiFetch('/inventario/movimientos', {
      method: 'POST',
      body: {
        insumoId: Number(movInsumoId.value),
        tipoMovimiento: movTipo.value,
        cantidad: Number(movCantidad.value),
        motivo: movMotivo.value
      }
    })
    mensajeMovimientos.value = 'Movimiento registrado.'
    movCantidad.value = 1
    movMotivo.value = ''
    await cargarInsumos()
    await cargarMovimientos()
  } catch (err) {
    errorMovimientos.value = err.message
  }
}

onMounted(() => {
  if (esPersonal()) {
    cargarUnidades()
    cargarInsumos()
    cargarMovimientos()
  }
})
</script>

<template>
  <div>
    <h2 class="titulo-con-icono"><span class="icono icono-inventario" aria-hidden="true"></span><span>Inventario</span></h2>

    <p v-if="!esPersonal()" class="aviso-info">
      Inicia sesión como mesero, cajero o administrador para consultar y gestionar el inventario.
    </p>

    <template v-else>
      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Unidades de medida (Unidades_Medida)</span></h3>
      </div>
        <p v-if="cargandoUnidades" class="mensaje-estado">Cargando información</p>
        <p v-else-if="errorUnidades" class="mensaje-error">{{ errorUnidades }}</p>
        <p v-else-if="unidades.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Nombre</th>
                <th>Abreviatura</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="u in unidades" :key="u.id">
                <td>{{ u.id }}</td>
                <td>{{ u.nombre }}</td>
                <td>{{ u.abreviatura }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Insumos (Insumos)</span></h3>
      </div>
        <p v-if="errorInsumos" class="mensaje-error">{{ errorInsumos }}</p>
        <p v-if="mensajeInsumos" class="mensaje-exito">{{ mensajeInsumos }}</p>

        <form class="formulario-linea" @submit.prevent="cargarInsumos">
          <div class="campo">
            <label for="filtro-ins-buscar">Buscar</label>
            <input id="filtro-ins-buscar" v-model="filtroBuscar" type="text" placeholder="Nombre o código" />
          </div>
          <div class="campo">
            <label for="filtro-ins-unidad">Unidad</label>
            <select id="filtro-ins-unidad" v-model="filtroUnidadId">
              <option value="">Todas</option>
              <option v-for="u in unidades" :key="u.id" :value="u.id">
                {{ u.nombre }} ({{ u.abreviatura }})
              </option>
            </select>
          </div>
          <div class="campo">
            <label for="filtro-ins-estado">Estado</label>
            <select id="filtro-ins-estado" v-model="filtroEstado">
              <option value="">Todos</option>
              <option value="true">Activos</option>
              <option value="false">Inactivos</option>
            </select>
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <div v-if="esAdmin()">
          <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>{{ insumoEditandoId ? 'Editar insumo' : 'Nuevo insumo' }}</span></h3>
          <form class="formulario-linea" @submit.prevent="guardarInsumo">
            <div class="campo">
              <label for="ins-codigo">Código (opcional)</label>
              <input id="ins-codigo" v-model="insCodigo" type="text" />
            </div>
            <div class="campo">
              <label for="ins-nombre">Nombre</label>
              <input id="ins-nombre" v-model="insNombre" type="text" required />
            </div>
            <div class="campo">
              <label for="ins-unidad">Unidad</label>
              <select id="ins-unidad" v-model="insUnidadId" required>
                <option value="" disabled>Selecciona</option>
                <option v-for="u in unidades" :key="u.id" :value="u.id">
                  {{ u.nombre }} ({{ u.abreviatura }})
                </option>
              </select>
            </div>
            <div class="campo">
              <label for="ins-min">Stock mínimo</label>
              <input id="ins-min" v-model="insStockMinimo" type="number" step="0.001" min="0" required />
            </div>
            <div v-if="!insumoEditandoId" class="campo">
              <label for="ins-ini">Stock inicial</label>
              <input id="ins-ini" v-model="insStockInicial" type="number" step="0.001" min="0" required />
            </div>
            <div class="campo-check">
              <input id="ins-estado" v-model="insEstado" type="checkbox" />
              <label for="ins-estado">Activo</label>
            </div>
            <div class="acciones">
              <button type="submit">{{ insumoEditandoId ? 'Guardar insumo' : 'Crear insumo' }}</button>
              <button v-if="insumoEditandoId" type="button" @click="limpiarFormInsumo"><span class="icono icono-error" aria-hidden="true"></span><span>Cancelar</span></button>
            </div>
          </form>
        </div>

        <p v-if="cargandoInsumos" class="mensaje-estado">Cargando información</p>
        <p v-else-if="insumos.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Código</th>
                <th>Nombre</th>
                <th>Stock</th>
                <th>Stock mínimo</th>
                <th>Unidad</th>
                <th>Estado</th>
                <th v-if="esAdmin()">Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="ins in insumos" :key="ins.id">
                <td>{{ ins.id }}</td>
                <td>{{ ins.codigo }}</td>
                <td>{{ ins.nombre }}</td>
                <td>{{ ins.stock }}</td>
                <td>{{ ins.stockMinimo }}</td>
                <td>{{ ins.unidadMedida }} ({{ ins.abreviatura }})</td>
                <td><span :class="['estado-pill', ins.estado ? 'estado-pill--disponible' : 'estado-pill--inactivo']">{{ ins.estado ? 'Activo' : 'Inactivo' }}</span></td>
                <td v-if="esAdmin()" class="acciones">
                  <button type="button" class="btn-secundario" @click="editarInsumo(ins)"><span class="icono icono-editar" aria-hidden="true"></span><span>Editar</span></button>
                  <button type="button" class="btn-secundario" @click="cambiarEstadoInsumo(ins)">
                    {{ ins.estado ? 'Desactivar' : 'Activar' }}
                  </button>
                  <button type="button" class="btn-peligro" @click="eliminarInsumo(ins.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Eliminar</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-inventario" aria-hidden="true"></span><span>Movimientos de inventario (Movimientos_Inventario)</span></h3>
      </div>
        <p v-if="errorMovimientos" class="mensaje-error">{{ errorMovimientos }}</p>
        <p v-if="mensajeMovimientos" class="mensaje-exito">{{ mensajeMovimientos }}</p>

        <form class="formulario-linea" @submit.prevent="registrarMovimiento">
          <div class="campo">
            <label for="mov-insumo">Insumo</label>
            <select id="mov-insumo" v-model="movInsumoId" required>
              <option value="" disabled>Selecciona un insumo</option>
              <option v-for="ins in insumos" :key="ins.id" :value="ins.id">
                {{ ins.nombre }} (stock: {{ ins.stock }} {{ ins.abreviatura }})
              </option>
            </select>
          </div>
          <div class="campo">
            <label for="mov-tipo">Tipo</label>
            <select id="mov-tipo" v-model="movTipo" required>
              <option value="Entrada">Entrada</option>
              <option value="Salida">Salida</option>
              <option value="Ajuste">Ajuste (+/-)</option>
            </select>
          </div>
          <div class="campo">
            <label for="mov-cantidad">Cantidad</label>
            <input id="mov-cantidad" v-model="movCantidad" type="number" step="0.001" required />
          </div>
          <div class="campo">
            <label for="mov-motivo">Motivo</label>
            <input id="mov-motivo" v-model="movMotivo" type="text" />
          </div>
          <button type="submit"><span class="icono icono-agregar" aria-hidden="true"></span><span>Registrar movimiento</span></button>
        </form>

        <h3 class="titulo-con-icono"><span class="icono icono-inventario" aria-hidden="true"></span><span>Historial de movimientos</span></h3>
        <form class="formulario-linea" @submit.prevent="cargarMovimientos">
          <div class="campo">
            <label for="f-mov-insumo">Insumo</label>
            <select id="f-mov-insumo" v-model="filtroMovInsumoId">
              <option value="">Todos</option>
              <option v-for="ins in insumos" :key="ins.id" :value="ins.id">{{ ins.nombre }}</option>
            </select>
          </div>
          <div class="campo">
            <label for="f-mov-tipo">Tipo</label>
            <select id="f-mov-tipo" v-model="filtroMovTipo">
              <option value="">Todos</option>
              <option value="Entrada">Entrada</option>
              <option value="Salida">Salida</option>
              <option value="Ajuste">Ajuste</option>
            </select>
          </div>
          <div class="campo">
            <label for="f-mov-desde">Desde</label>
            <input id="f-mov-desde" v-model="filtroMovDesde" type="date" />
          </div>
          <div class="campo">
            <label for="f-mov-hasta">Hasta</label>
            <input id="f-mov-hasta" v-model="filtroMovHasta" type="date" />
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <p v-if="cargandoMovimientos" class="mensaje-estado">Cargando información</p>
        <p v-else-if="movimientos.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Fecha</th>
                <th>Insumo</th>
                <th>Tipo</th>
                <th>Cantidad</th>
                <th>Stock actual</th>
                <th>Usuario</th>
                <th>Motivo</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="m in movimientos" :key="m.id">
                <td>{{ m.id }}</td>
                <td>{{ formatearFecha(m.fecha) }}</td>
                <td>{{ m.insumo }}</td>
                <td>{{ m.tipoMovimiento }}</td>
                <td>{{ m.cantidad }}</td>
                <td>{{ m.stockActual }}</td>
                <td>{{ m.usuario }}</td>
                <td>{{ m.motivo || '-' }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </div>
</template>
