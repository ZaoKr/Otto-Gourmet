<script setup>
import { computed, onMounted, ref } from 'vue'
import { apiFetch, construirQuery, esPersonal, formatearFecha, usuarioActual } from '../api'

const CLAVE_CARRITO = 'otto_pedido_carrito'

const estados = ref([])
const pedidos = ref([])
const productos = ref([])
const mesas = ref([])
const metodosPago = ref([])

const cargando = ref(false)
const error = ref('')
const mensaje = ref('')
const filtroEstado = ref('')

// Formulario de nuevo pedido
const tipoPedido = ref('Mesa')
const mesasSeleccionadas = ref([])
const metodoPago = ref('Efectivo')
const notasGenerales = ref('')
const itemsNuevo = ref([{ productoId: '', cantidad: 1, notas: '' }])

// Mesas seleccionadas por pedido
const mesaPorPedido = ref({})

const totalCalculado = computed(() => {
  let suma = 0
  for (const item of itemsNuevo.value) {
    const prod = productos.value.find((p) => p.id === Number(item.productoId))
    if (prod) {
      suma += Number(prod.precio) * Number(item.cantidad || 0)
    }
  }
  return suma.toFixed(2)
})

async function cargarEstados() {
  try {
    estados.value = await apiFetch('/pedidos/estados')
  } catch (err) {
    error.value = err.message
  }
}

async function cargarCatalogoParaPedido() {
  try {
    productos.value = await apiFetch('/productos?soloDisponibles=true')
    mesas.value = await apiFetch('/mesas?disponibles=true')
    if (usuarioActual.value) {
      metodosPago.value = await apiFetch('/pagos/metodos')
      if (metodosPago.value.length > 0 && !metodosPago.value.some((m) => m.nombre === metodoPago.value)) {
        metodoPago.value = metodosPago.value[0].nombre
      }
    }
  } catch (err) {
    error.value = err.message
  }
}

function cargarCarrito() {
  let datos = []

  try {
    datos = JSON.parse(localStorage.getItem(CLAVE_CARRITO) || '[]')
  } catch {
    return
  }

  if (!Array.isArray(datos) || datos.length === 0) return

  const items = []

  for (const dato of datos) {
    const productoId = Number(dato.productoId)
    const existe = productos.value.some((p) => p.id === productoId && p.disponible)
    if (!existe || items.some((i) => i.productoId === productoId)) continue

    items.push({
      productoId,
      cantidad: Math.min(20, Math.max(1, Number(dato.cantidad) || 1)),
      notas: dato.notas || ''
    })
  }

  if (items.length === 0) return

  itemsNuevo.value = items
  mensaje.value = 'Productos del carrito agregados al pedido.'
}

function productoDeItem(item) {
  return productos.value.find((p) => p.id === Number(item.productoId))
}

async function cargarPedidos() {
  if (!usuarioActual.value) return
  cargando.value = true
  error.value = ''
  try {
    const query = construirQuery({ estado: filtroEstado.value })
    const lista = await apiFetch(`/pedidos${query}`)
    pedidos.value = lista

    const mapa = {}
    for (const p of lista) {
      if (p.mesas && p.mesas.length > 0) {
        mapa[p.id] = p.mesas.map((m) => m.numeroMesa)
      } else if (p.numeroMesa) {
        mapa[p.id] = [p.numeroMesa]
      } else {
        mapa[p.id] = []
      }
    }
    mesaPorPedido.value = mapa
  } catch (err) {
    error.value = err.message
  } finally {
    cargando.value = false
  }
}

function agregarItem() {
  itemsNuevo.value.push({ productoId: '', cantidad: 1, notas: '' })
}

function quitarItem(idx) {
  if (itemsNuevo.value.length > 1) {
    itemsNuevo.value.splice(idx, 1)
  }
}

async function crearPedido() {
  error.value = ''
  mensaje.value = ''
  if (tipoPedido.value === 'Mesa' && mesasSeleccionadas.value.length === 0) {
    error.value = 'Selecciona al menos una mesa.'
    return
  }
  try {
    const cuerpo = {
      tipo: tipoPedido.value,
      numerosMesa: tipoPedido.value === 'Mesa' ? mesasSeleccionadas.value.map(Number) : [],
      metodoPago: metodoPago.value,
      notas: notasGenerales.value,
      items: itemsNuevo.value.map((i) => ({
        productoId: Number(i.productoId),
        cantidad: Number(i.cantidad),
        notas: i.notas
      }))
    }

    await apiFetch('/pedidos', { method: 'POST', body: cuerpo })
    localStorage.removeItem(CLAVE_CARRITO)
    mensaje.value = 'Pedido creado correctamente.'
    notasGenerales.value = ''
    mesasSeleccionadas.value = []
    itemsNuevo.value = [{ productoId: '', cantidad: 1, notas: '' }]
    await cargarPedidos()
  } catch (err) {
    error.value = err.message
  }
}

async function cambiarEstado(pedidoId, nuevoEstado) {
  error.value = ''
  mensaje.value = ''
  try {
    await apiFetch(`/pedidos/${pedidoId}/estado`, {
      method: 'PATCH',
      body: { estado: nuevoEstado }
    })
    mensaje.value = `Pedido #${pedidoId} actualizado a ${nuevoEstado}.`
    await cargarPedidos()
  } catch (err) {
    error.value = err.message
  }
}

async function asignarMesa(pedidoId) {
  error.value = ''
  mensaje.value = ''
  try {
    const numeros = (mesaPorPedido.value[pedidoId] || []).map(Number)
    await apiFetch(`/pedidos/${pedidoId}/mesa`, {
      method: 'PATCH',
      body: { numerosMesa: numeros }
    })
    mensaje.value = `Mesas actualizadas para el pedido #${pedidoId}.`
    await cargarPedidos()
  } catch (err) {
    error.value = err.message
  }
}

function siguientesEstados(estadoActual) {
  if (!esPersonal()) {
    return estadoActual === 'Pendiente' ? ['Cancelado'] : []
  }
  if (estadoActual === 'Pendiente') return ['EnPreparacion', 'Cancelado']
  if (estadoActual === 'EnPreparacion') return ['Listo', 'Cancelado']
  if (estadoActual === 'Listo') return ['Entregado', 'Cancelado']
  return []
}

onMounted(async () => {
  await cargarEstados()
  await cargarCatalogoParaPedido()
  cargarCarrito()
  if (usuarioActual.value) {
    await cargarPedidos()
  }
})
</script>

<template>
  <div>
    <h2 class="titulo-con-icono"><span class="icono icono-pedidos" aria-hidden="true"></span><span>Pedidos</span></h2>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-pedidos" aria-hidden="true"></span><span>Estados de pedido (Estados_Pedido)</span></h3>
      </div>
      <p v-if="estados.length === 0" class="mensaje-estado">No hay registros todavía.</p>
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
            <tr v-for="est in estados" :key="est.id">
              <td>{{ est.id }}</td>
              <td>{{ est.nombre }}</td>
              <td>{{ est.descripcion || '-' }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <p v-if="!usuarioActual" class="aviso-info">
      Inicia sesión para crear y consultar pedidos.
    </p>

    <template v-else>
      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-mesas" aria-hidden="true"></span><span>Nuevo pedido (Pedidos, Pedidos_Mesas, Pedidos_Items, Pedidos_Items_Notas)</span></h3>
      </div>
        <p v-if="error" class="mensaje-error">{{ error }}</p>
        <p v-if="mensaje" class="mensaje-exito">{{ mensaje }}</p>

        <p class="aviso-info">
          Puedes seleccionar una o varias mesas para un mismo pedido (sin repetir productos en los ítems).
        </p>

        <form @submit.prevent="crearPedido">
          <div class="campo">
            <label for="ped-tipo">Tipo de pedido</label>
            <select id="ped-tipo" v-model="tipoPedido">
              <option value="Mesa">Mesa</option>
              <option value="ParaLlevar">ParaLlevar</option>
            </select>
          </div>

          <div v-if="tipoPedido === 'Mesa'" class="campo">
            <label>Mesas disponibles</label>
            <div class="acciones">
              <label v-for="m in mesas" :key="m.id" class="campo-check">
                <input type="checkbox" :value="m.numeroMesa" v-model="mesasSeleccionadas" />
                Mesa {{ m.numeroMesa }} (cap. {{ m.capacidad }})
              </label>
            </div>
            <p v-if="mesas.length === 0" class="mensaje-estado">No hay mesas disponibles.</p>
          </div>

          <div class="campo">
            <label for="ped-metodo">Método de pago</label>
            <select id="ped-metodo" v-model="metodoPago">
              <option v-for="mp in metodosPago" :key="mp.id" :value="mp.nombre">
                {{ mp.nombre }}
              </option>
            </select>
          </div>

          <div class="campo">
            <label for="ped-notas">Notas generales</label>
            <input id="ped-notas" v-model="notasGenerales" type="text" maxlength="255" />
          </div>

          <h3 class="titulo-con-icono"><span class="icono icono-pedidos" aria-hidden="true"></span><span>Productos del pedido</span></h3>
          <div class="tabla-contenedor">
            <table>
              <thead>
                <tr>
                  <th>Imagen</th>
                  <th>Producto</th>
                  <th>Cantidad (1-20)</th>
                  <th>Nota del plato</th>
                  <th>Quitar</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="(item, idx) in itemsNuevo" :key="idx">
                  <td>
                    <img
                      v-if="productoDeItem(item)?.imgUrl"
                      :src="productoDeItem(item).imgUrl"
                      :alt="productoDeItem(item).nombre"
                      class="pedido-img"
                      loading="lazy"
                    />
                    <span v-else>-</span>
                  </td>
                  <td>
                    <select v-model="item.productoId" required>
                      <option value="" disabled>Selecciona</option>
                      <option v-for="prod in productos" :key="prod.id" :value="prod.id">
                        {{ prod.nombre }} ({{ prod.precio }})
                      </option>
                    </select>
                  </td>
                  <td>
                    <input v-model="item.cantidad" type="number" min="1" max="20" required />
                  </td>
                  <td>
                    <input v-model="item.notas" type="text" maxlength="150" />
                  </td>
                  <td>
                    <button type="button" class="btn-peligro" @click="quitarItem(idx)" :disabled="itemsNuevo.length === 1"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Quitar</span></button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>

          <div class="acciones">
            <button type="button" class="btn-secundario" @click="agregarItem"><span class="icono icono-agregar" aria-hidden="true"></span><span>Agregar otro producto</span></button>
            <strong>Total estimado: {{ totalCalculado }}</strong>
          </div>

          <div class="acciones">
            <button type="submit"><span class="icono icono-agregar" aria-hidden="true"></span><span>Crear pedido</span></button>
          </div>
        </form>
      </section>

      <section class="bloque">
        <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-pedidos" aria-hidden="true"></span><span>Lista de pedidos</span></h3>
      </div>

        <form class="formulario-linea" @submit.prevent="cargarPedidos">
          <div class="campo">
            <label for="f-ped-estado">Filtrar por estado</label>
            <select id="f-ped-estado" v-model="filtroEstado">
              <option value="">Todos</option>
              <option v-for="est in estados" :key="est.id" :value="est.nombre">
                {{ est.nombre }}
              </option>
            </select>
          </div>
          <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
        </form>

        <p v-if="cargando" class="mensaje-estado">Cargando información</p>
        <p v-else-if="pedidos.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Fecha</th>
                <th>Usuario</th>
                <th>Tipo / Mesas</th>
                <th>Método</th>
                <th>Estado</th>
                <th>Total</th>
                <th>Ítems y notas</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="p in pedidos" :key="p.id">
                <td>{{ p.id }}</td>
                <td>{{ formatearFecha(p.creadoEn) }}</td>
                <td>{{ p.usuario ? `${p.usuario.nombre} ${p.usuario.apellido}` : p.usuarioId }}</td>
                <td>
                  <div>{{ p.tipo }}</div>
                  <div v-if="p.mesas && p.mesas.length > 0">
                    Mesa(s):
                    <span v-for="(m, i) in p.mesas" :key="m.mesaId">
                      #{{ m.numeroMesa }}<span v-if="i < p.mesas.length - 1">, </span>
                    </span>
                  </div>
                </td>
                <td>{{ p.metodoPago }}</td>
                <td><span class="estado-pill" :class="'estado-pill--' + (p.estado || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/\s+/g,'')">{{ p.estado }}</span></td>
                <td>{{ p.total }}</td>
                <td>
                  <div v-if="p.notas">General: {{ p.notas }}</div>
                  <ul class="lista-simple">
                    <li v-for="it in p.items" :key="it.id">
                      {{ it.cantidad }} x {{ it.producto?.nombre || it.productoId }} ({{ it.precioUnitario }})
                      <span v-if="it.notas"> — Nota: {{ it.notas }}</span>
                    </li>
                  </ul>
                </td>
                <td>
                  <div class="acciones">
                    <button
                      v-for="sig in siguientesEstados(p.estado)"
                      :key="sig"
                      type="button"
                      @click="cambiarEstado(p.id, sig)"
                    >
                      Pasar a {{ sig }}
                    </button>
                  </div>

                  <div v-if="esPersonal()" class="acciones separado">
                    <template v-if="p.estado === 'Cancelado' || p.estado === 'Entregado' || p.estado === 'Pagado'">
                      <span>No se puede cambiar la mesa de este pedido.</span>
                    </template>
                    <template v-else>
                      <div class="acciones">
                        <label v-for="m in mesas" :key="m.id" class="campo-check">
                          <input type="checkbox" :value="m.numeroMesa" v-model="mesaPorPedido[p.id]" />
                          Mesa {{ m.numeroMesa }}
                        </label>
                      </div>
                      <button type="button" class="btn-secundario" @click="asignarMesa(p.id)"><span class="icono icono-guardar" aria-hidden="true"></span><span>Guardar mesas</span></button>
                    </template>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
.pedido-img {
  width: 48px;
  height: 48px;
  object-fit: cover;
  border-radius: 6px;
  display: block;
}
</style>
