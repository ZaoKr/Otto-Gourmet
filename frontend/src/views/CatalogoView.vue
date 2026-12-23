<script setup>
import { computed, onMounted, ref } from 'vue'
import { apiFetch, construirQuery, esAdmin, esPersonal } from '../api'

const CLAVE_CARRITO = 'otto_pedido_carrito'
const carrito = ref(leerCarrito())
const totalCarrito = computed(() =>
  carrito.value.reduce((suma, item) => suma + Number(item.precio) * Number(item.cantidad), 0).toFixed(2)
)

// Categorías
const categorias = ref([])
const cargandoCategorias = ref(false)
const errorCategorias = ref('')
const mensajeCategorias = ref('')

const catEditandoId = ref(null)
const catNombre = ref('')
const catDescripcion = ref('')
const catEstado = ref(true)

// Productos
const productos = ref([])
const cargandoProductos = ref(false)
const errorProductos = ref('')
const mensajeProductos = ref('')

const filtroCategoriaId = ref('')
const filtroBuscar = ref('')
const filtroSoloDisponibles = ref(false)

const prodEditandoId = ref(null)
const prodCodigo = ref('')
const prodNombre = ref('')
const prodDescripcion = ref('')
const prodPrecio = ref(0)
const prodImgUrl = ref('')
const prodCategoriaId = ref('')
const prodDisponible = ref(true)

// Receta del producto seleccionado
const productoReceta = ref(null)
const recetaItems = ref([])
const insumos = ref([])
const cargandoReceta = ref(false)
const errorReceta = ref('')
const mensajeReceta = ref('')

async function cargarCategorias() {
  cargandoCategorias.value = true
  errorCategorias.value = ''
  try {
    categorias.value = await apiFetch('/categorias')
  } catch (err) {
    errorCategorias.value = err.message
  } finally {
    cargandoCategorias.value = false
  }
}

function editarCategoria(cat) {
  catEditandoId.value = cat.id
  catNombre.value = cat.nombre
  catDescripcion.value = cat.descripcion || ''
  catEstado.value = cat.estado
  mensajeCategorias.value = ''
  errorCategorias.value = ''
}

function limpiarFormCategoria() {
  catEditandoId.value = null
  catNombre.value = ''
  catDescripcion.value = ''
  catEstado.value = true
}

async function guardarCategoria() {
  errorCategorias.value = ''
  mensajeCategorias.value = ''
  try {
    const cuerpo = {
      nombre: catNombre.value,
      descripcion: catDescripcion.value,
      estado: catEstado.value
    }

    if (catEditandoId.value) {
      await apiFetch(`/categorias/${catEditandoId.value}`, { method: 'PUT', body: cuerpo })
      mensajeCategorias.value = 'Categoría actualizada.'
    } else {
      await apiFetch('/categorias', { method: 'POST', body: cuerpo })
      mensajeCategorias.value = 'Categoría creada.'
    }
    limpiarFormCategoria()
    await cargarCategorias()
  } catch (err) {
    errorCategorias.value = err.message
  }
}

async function eliminarCategoria(id) {
  errorCategorias.value = ''
  mensajeCategorias.value = ''
  try {
    const res = await apiFetch(`/categorias/${id}`, { method: 'DELETE' })
    mensajeCategorias.value = res?.mensaje || 'Categoría eliminada.'
    await cargarCategorias()
  } catch (err) {
    errorCategorias.value = err.message
  }
}

async function cargarProductos() {
  cargandoProductos.value = true
  errorProductos.value = ''
  try {
    const query = construirQuery({
      categoriaId: filtroCategoriaId.value,
      buscar: filtroBuscar.value,
      soloDisponibles: filtroSoloDisponibles.value ? 'true' : ''
    })
    productos.value = await apiFetch(`/productos${query}`)
  } catch (err) {
    errorProductos.value = err.message
  } finally {
    cargandoProductos.value = false
  }
}

function leerCarrito() {
  try {
    const datos = JSON.parse(localStorage.getItem(CLAVE_CARRITO) || '[]')
    if (!Array.isArray(datos)) return []

    return datos
      .filter((item) => Number(item.productoId) > 0 && Number(item.cantidad) > 0)
      .map((item) => ({
        productoId: Number(item.productoId),
        nombre: item.nombre || '',
        precio: Number(item.precio) || 0,
        imgUrl: item.imgUrl || '',
        cantidad: Math.min(20, Number(item.cantidad)),
        notas: item.notas || ''
      }))
  } catch {
    return []
  }
}

function guardarCarrito() {
  localStorage.setItem(CLAVE_CARRITO, JSON.stringify(carrito.value))
}

function agregarAlPedido(prod) {
  if (!prod.disponible) return

  const existente = carrito.value.find((item) => item.productoId === prod.id)

  if (existente) {
    existente.cantidad = Math.min(20, Number(existente.cantidad) + 1)
    existente.precio = Number(prod.precio)
    existente.imgUrl = prod.imgUrl || ''
  } else {
    carrito.value.push({
      productoId: prod.id,
      nombre: prod.nombre,
      precio: Number(prod.precio),
      imgUrl: prod.imgUrl || '',
      cantidad: 1,
      notas: ''
    })
  }

  guardarCarrito()
  mensajeProductos.value = `${prod.nombre} agregado al pedido.`
  errorProductos.value = ''
}

function cambiarCantidadCarrito(productoId, delta) {
  const item = carrito.value.find((p) => p.productoId === productoId)
  if (!item) return

  const cantidad = Number(item.cantidad) + delta

  if (cantidad <= 0) {
    quitarDelCarrito(productoId)
    return
  }

  item.cantidad = Math.min(20, cantidad)
  guardarCarrito()
}

function quitarDelCarrito(productoId) {
  carrito.value = carrito.value.filter((item) => item.productoId !== productoId)
  guardarCarrito()
}

function vaciarCarrito() {
  carrito.value = []
  localStorage.removeItem(CLAVE_CARRITO)
}

function editarProducto(prod) {
  prodEditandoId.value = prod.id
  prodCodigo.value = prod.codigo || ''
  prodNombre.value = prod.nombre
  prodDescripcion.value = prod.descripcion || ''
  prodPrecio.value = prod.precio
  prodImgUrl.value = prod.imgUrl || ''
  prodCategoriaId.value = prod.categoriaId
  prodDisponible.value = prod.disponible
  mensajeProductos.value = ''
  errorProductos.value = ''
}

function limpiarFormProducto() {
  prodEditandoId.value = null
  prodCodigo.value = ''
  prodNombre.value = ''
  prodDescripcion.value = ''
  prodPrecio.value = 0
  prodImgUrl.value = ''
  prodCategoriaId.value = ''
  prodDisponible.value = true
}

async function guardarProducto() {
  errorProductos.value = ''
  mensajeProductos.value = ''
  try {
    const cuerpo = {
      codigo: prodCodigo.value,
      nombre: prodNombre.value,
      descripcion: prodDescripcion.value,
      precio: Number(prodPrecio.value),
      imgUrl: prodImgUrl.value,
      disponible: prodDisponible.value,
      categoriaId: Number(prodCategoriaId.value)
    }

    if (prodEditandoId.value) {
      await apiFetch(`/productos/${prodEditandoId.value}`, { method: 'PUT', body: cuerpo })
      mensajeProductos.value = 'Producto actualizado.'
    } else {
      await apiFetch('/productos', { method: 'POST', body: cuerpo })
      mensajeProductos.value = 'Producto creado.'
    }
    limpiarFormProducto()
    await cargarProductos()
    await cargarCategorias()
  } catch (err) {
    errorProductos.value = err.message
  }
}

async function cambiarDisponibilidad(prod) {
  errorProductos.value = ''
  mensajeProductos.value = ''
  try {
    await apiFetch(`/productos/${prod.id}/disponibilidad`, {
      method: 'PATCH',
      body: { disponible: !prod.disponible }
    })
    mensajeProductos.value = 'Disponibilidad actualizada.'
    await cargarProductos()
  } catch (err) {
    errorProductos.value = err.message
  }
}

async function eliminarProducto(id) {
  errorProductos.value = ''
  mensajeProductos.value = ''
  try {
    const res = await apiFetch(`/productos/${id}`, { method: 'DELETE' })
    mensajeProductos.value = res?.mensaje || 'Producto eliminado.'
    if (productoReceta.value?.id === id) {
      productoReceta.value = null
      recetaItems.value = []
    }
    await cargarProductos()
    await cargarCategorias()
  } catch (err) {
    errorProductos.value = err.message
  }
}

async function abrirReceta(prod) {
  productoReceta.value = prod
  cargandoReceta.value = true
  errorReceta.value = ''
  mensajeReceta.value = ''
  try {
    const datos = await apiFetch(`/productos/${prod.id}/receta`)
    recetaItems.value = datos.map((item) => ({
      insumoId: item.insumoId,
      insumo: item.insumo,
      unidadMedida: item.unidadMedida,
      abreviatura: item.abreviatura,
      cantidadRequerida: item.cantidadRequerida
    }))

    if (esPersonal() && insumos.value.length === 0) {
      insumos.value = await apiFetch('/insumos')
    }
  } catch (err) {
    errorReceta.value = err.message
  } finally {
    cargandoReceta.value = false
  }
}

function agregarFilaReceta() {
  recetaItems.value.push({
    insumoId: '',
    insumo: '',
    unidadMedida: '',
    abreviatura: '',
    cantidadRequerida: 1
  })
}

function quitarFilaReceta(indice) {
  recetaItems.value.splice(indice, 1)
}

async function guardarReceta() {
  if (!productoReceta.value) return
  errorReceta.value = ''
  mensajeReceta.value = ''
  try {
    const cuerpo = recetaItems.value.map((item) => ({
      insumoId: Number(item.insumoId),
      cantidadRequerida: Number(item.cantidadRequerida)
    }))
    const actualizada = await apiFetch(`/productos/${productoReceta.value.id}/receta`, {
      method: 'PUT',
      body: cuerpo
    })
    recetaItems.value = actualizada.map((item) => ({ ...item }))
    mensajeReceta.value = 'Receta guardada.'
  } catch (err) {
    errorReceta.value = err.message
  }
}

async function eliminarReceta() {
  if (!productoReceta.value) return
  errorReceta.value = ''
  mensajeReceta.value = ''
  try {
    const res = await apiFetch(`/productos/${productoReceta.value.id}/receta`, {
      method: 'DELETE'
    })
    recetaItems.value = []
    mensajeReceta.value = res?.mensaje || 'Receta eliminada.'
  } catch (err) {
    errorReceta.value = err.message
  }
}

onMounted(() => {
  cargarCategorias()
  cargarProductos()
})
</script>

<template>
  <div>
    <h2 class="titulo-con-icono"><span class="icono icono-catalogo" aria-hidden="true"></span><span>Catálogo y recetas</span></h2>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-catalogo" aria-hidden="true"></span><span>Categorías (Categorias)</span></h3>
      </div>
      <p v-if="errorCategorias" class="mensaje-error">{{ errorCategorias }}</p>
      <p v-if="mensajeCategorias" class="mensaje-exito">{{ mensajeCategorias }}</p>

      <form v-if="esAdmin()" class="formulario-linea" @submit.prevent="guardarCategoria">
        <div class="campo">
          <label for="cat-nombre">Nombre</label>
          <input id="cat-nombre" v-model="catNombre" type="text" required />
        </div>
        <div class="campo">
          <label for="cat-desc">Descripción</label>
          <input id="cat-desc" v-model="catDescripcion" type="text" />
        </div>
        <div class="campo-check">
          <input id="cat-estado" v-model="catEstado" type="checkbox" />
          <label for="cat-estado">Activa</label>
        </div>
        <div class="acciones">
          <button type="submit"><span class="icono" :class="catEditandoId ? 'icono-guardar' : 'icono-agregar'" aria-hidden="true"></span><span>{{ catEditandoId ? 'Guardar cambios' : 'Crear categoría' }}</span></button>
          <button v-if="catEditandoId" type="button" @click="limpiarFormCategoria"><span class="icono icono-error" aria-hidden="true"></span><span>Cancelar</span></button>
        </div>
      </form>

      <p v-if="cargandoCategorias" class="mensaje-estado">Cargando información</p>
      <p v-else-if="categorias.length === 0" class="mensaje-estado">No hay registros todavía.</p>
      <div v-else class="tabla-contenedor">
        <table>
          <thead>
            <tr>
              <th>ID</th>
              <th>Nombre</th>
              <th>Slug</th>
              <th>Descripción</th>
              <th>Estado</th>
              <th>Productos</th>
              <th v-if="esAdmin()">Acciones</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="cat in categorias" :key="cat.id">
              <td>{{ cat.id }}</td>
              <td>{{ cat.nombre }}</td>
              <td>{{ cat.slug }}</td>
              <td>{{ cat.descripcion || '-' }}</td>
              <td>{{ cat.estado ? 'Activa' : 'Inactiva' }}</td>
              <td>{{ cat.cantidadProductos }}</td>
              <td v-if="esAdmin()" class="acciones">
                <button type="button" class="btn-secundario" @click="editarCategoria(cat)"><span class="icono icono-editar" aria-hidden="true"></span><span>Editar</span></button>
                <button type="button" class="btn-peligro" @click="eliminarCategoria(cat.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Eliminar</span></button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-catalogo" aria-hidden="true"></span><span>Productos (Productos)</span></h3>
      </div>
      <p v-if="errorProductos" class="mensaje-error">{{ errorProductos }}</p>
      <p v-if="mensajeProductos" class="mensaje-exito">{{ mensajeProductos }}</p>

      <form class="formulario-linea" @submit.prevent="cargarProductos">
        <div class="campo">
          <label for="filtro-cat">Categoría</label>
          <select id="filtro-cat" v-model="filtroCategoriaId">
            <option value="">Todas</option>
            <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
          </select>
        </div>
        <div class="campo">
          <label for="filtro-buscar">Buscar</label>
          <input id="filtro-buscar" v-model="filtroBuscar" type="text" placeholder="Nombre o descripción" />
        </div>
        <div class="campo-check">
          <input id="filtro-disp" v-model="filtroSoloDisponibles" type="checkbox" />
          <label for="filtro-disp">Solo disponibles</label>
        </div>
        <button type="submit" class="btn-secundario"><span class="icono icono-filtrar" aria-hidden="true"></span><span>Filtrar</span></button>
      </form>

      <div v-if="esAdmin()">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>{{ prodEditandoId ? 'Editar producto' : 'Nuevo producto' }}</span></h3>
        <form class="formulario-linea" @submit.prevent="guardarProducto">
          <div class="campo">
            <label for="prod-codigo">Código (opcional)</label>
            <input id="prod-codigo" v-model="prodCodigo" type="text" />
          </div>
          <div class="campo">
            <label for="prod-nombre">Nombre</label>
            <input id="prod-nombre" v-model="prodNombre" type="text" required />
          </div>
          <div class="campo">
            <label for="prod-desc">Descripción</label>
            <input id="prod-desc" v-model="prodDescripcion" type="text" />
          </div>
          <div class="campo">
            <label for="prod-precio">Precio</label>
            <input id="prod-precio" v-model="prodPrecio" type="number" step="0.01" min="0.01" required />
          </div>
          <div class="campo">
            <label for="prod-img">URL de imagen (opcional)</label>
            <input id="prod-img" v-model="prodImgUrl" type="text" />
          </div>
          <div class="campo">
            <label for="prod-cat">Categoría</label>
            <select id="prod-cat" v-model="prodCategoriaId" required>
              <option value="" disabled>Selecciona una categoría</option>
              <option v-for="cat in categorias" :key="cat.id" :value="cat.id">{{ cat.nombre }}</option>
            </select>
          </div>
          <div class="campo-check">
            <input id="prod-disp" v-model="prodDisponible" type="checkbox" />
            <label for="prod-disp">Disponible</label>
          </div>
          <div class="acciones">
            <button type="submit"><span class="icono" :class="prodEditandoId ? 'icono-guardar' : 'icono-agregar'" aria-hidden="true"></span><span>{{ prodEditandoId ? 'Guardar producto' : 'Crear producto' }}</span></button>
            <button v-if="prodEditandoId" type="button" @click="limpiarFormProducto"><span class="icono icono-error" aria-hidden="true"></span><span>Cancelar</span></button>
          </div>
        </form>
      </div>

      <p v-if="cargandoProductos" class="mensaje-estado">Cargando información</p>
      <p v-else-if="productos.length === 0" class="mensaje-estado">No hay registros todavía.</p>
      <div v-else class="tabla-contenedor">
        <table>
          <thead>
            <tr>
              <th v-if="esPersonal()">ID</th>
              <th v-if="esPersonal()">Código</th>
              <th>Nombre</th>
              <th>Categoría</th>
              <th>Precio</th>
              <th>Disponible</th>
              <th>Imagen</th>
              <th>Acciones</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="prod in productos" :key="prod.id">
              <td v-if="esPersonal()">{{ prod.id }}</td>
              <td v-if="esPersonal()">{{ prod.codigo }}</td>
              <td>{{ prod.nombre }}</td>
              <td>{{ prod.categoria?.nombre || prod.categoriaId }}</td>
              <td>{{ prod.precio }}</td>
              <td>{{ prod.disponible ? 'Sí' : 'No' }}</td>
              <td>
                <img v-if="prod.imgUrl" :src="prod.imgUrl" :alt="prod.nombre" class="producto-img" loading="lazy" />
                <span v-else>-</span>
              </td>
              <td class="acciones">
                <button
                  type="button"
                  class="btn-secundario"
                  :disabled="!prod.disponible"
                  @click="agregarAlPedido(prod)"
                >
                  <span class="icono icono-pedidos" aria-hidden="true"></span><span>Agregar al pedido</span>
                </button>
                <button type="button" class="btn-secundario" @click="abrirReceta(prod)"><span class="icono icono-receta" aria-hidden="true"></span><span>Receta</span></button>
                <template v-if="esAdmin()">
                  <button type="button" class="btn-secundario" @click="editarProducto(prod)"><span class="icono icono-editar" aria-hidden="true"></span><span>Editar</span></button>
                  <button type="button" class="btn-secundario" @click="cambiarDisponibilidad(prod)">
                    {{ prod.disponible ? 'Desactivar' : 'Activar' }}
                  </button>
                  <button type="button" class="btn-peligro" @click="eliminarProducto(prod.id)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Eliminar</span></button>
                </template>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div v-if="carrito.length > 0" class="carrito">
        <div class="carrito-encabezado">
          <h3 class="titulo-con-icono"><span class="icono icono-pedidos" aria-hidden="true"></span><span>Carrito del pedido</span></h3>
          <strong>Total: {{ totalCarrito }}</strong>
        </div>
        <div v-for="item in carrito" :key="item.productoId" class="carrito-item">
          <img v-if="item.imgUrl" :src="item.imgUrl" :alt="item.nombre" class="carrito-img" loading="lazy" />
          <span v-else class="carrito-img"></span>
          <span class="carrito-nombre">{{ item.nombre }}</span>
          <span>{{ item.precio }}</span>
          <div class="acciones">
            <button type="button" @click="cambiarCantidadCarrito(item.productoId, -1)">-</button>
            <span>{{ item.cantidad }}</span>
            <button type="button" @click="cambiarCantidadCarrito(item.productoId, 1)">+</button>
            <button type="button" class="btn-peligro" @click="quitarDelCarrito(item.productoId)">Quitar</button>
          </div>
        </div>
        <div class="acciones">
          <router-link to="/pedidos" class="btn btn-primario">Continuar con el pedido</router-link>
          <button type="button" class="btn-secundario" @click="vaciarCarrito">Vaciar carrito</button>
        </div>
      </div>
    </section>

    <section v-if="productoReceta" class="bloque">
      <h3 class="titulo-con-icono"><span class="icono icono-catalogo" aria-hidden="true"></span><span>Receta de: {{ productoReceta.nombre }} (Recetas_Ingredientes)</span></h3>
      <p v-if="cargandoReceta" class="mensaje-estado">Cargando información</p>
      <p v-if="errorReceta" class="mensaje-error">{{ errorReceta }}</p>
      <p v-if="mensajeReceta" class="mensaje-exito">{{ mensajeReceta }}</p>

      <template v-if="!cargandoReceta">
        <p v-if="recetaItems.length === 0" class="mensaje-estado">No hay registros todavía.</p>
        <div v-else class="tabla-contenedor">
        <table>
            <thead>
              <tr>
                <th>Insumo</th>
                <th>Cantidad requerida</th>
                <th>Unidad</th>
                <th v-if="esAdmin()">Quitar</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(item, idx) in recetaItems" :key="idx">
                <td>
                  <template v-if="esAdmin()">
                    <select v-if="insumos.length > 0" v-model="item.insumoId">
                      <option value="" disabled>Selecciona un insumo</option>
                      <option v-for="ins in insumos" :key="ins.id" :value="ins.id">
                        {{ ins.nombre }} ({{ ins.abreviatura }})
                      </option>
                    </select>
                    <input v-else v-model="item.insumoId" type="number" min="1" placeholder="ID insumo" />
                  </template>
                  <template v-else>{{ item.insumo }}</template>
                </td>
                <td>
                  <input
                    v-if="esAdmin()"
                    v-model="item.cantidadRequerida"
                    type="number"
                    step="0.001"
                    min="0.001"
                  />
                  <span v-else>{{ item.cantidadRequerida }}</span>
                </td>
                <td>{{ item.unidadMedida }} ({{ item.abreviatura }})</td>
                <td v-if="esAdmin()">
                  <button type="button" class="btn-peligro" @click="quitarFilaReceta(idx)"><span class="icono icono-eliminar" aria-hidden="true"></span><span>Quitar</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <div v-if="esAdmin()" class="acciones">
          <button type="button" class="btn-secundario" @click="agregarFilaReceta"><span class="icono icono-agregar" aria-hidden="true"></span><span>Agregar ingrediente</span></button>
          <button type="button" class="btn-secundario" @click="guardarReceta"><span class="icono icono-guardar" aria-hidden="true"></span><span>Guardar receta</span></button>
          <button type="button" class="btn-secundario" @click="eliminarReceta">Eliminar receta</button>
          <button type="button" class="btn-secundario" @click="productoReceta = null"><span class="icono icono-error" aria-hidden="true"></span><span>Cerrar</span></button>
        </div>
        <div v-else class="acciones">
          <button type="button" class="btn-secundario" @click="productoReceta = null"><span class="icono icono-error" aria-hidden="true"></span><span>Cerrar</span></button>
        </div>
      </template>
    </section>
  </div>
</template>

<style scoped>
.producto-img {
  width: 64px;
  height: 64px;
  object-fit: cover;
  border-radius: 6px;
  display: block;
}

.carrito {
  margin-top: 18px;
  padding: 16px;
  border: 1px solid var(--color-borde);
  border-radius: var(--radio-sm);
  background: #fff;
}

.carrito-encabezado {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  align-items: center;
  flex-wrap: wrap;
}

.carrito-item {
  display: grid;
  grid-template-columns: 48px minmax(0, 1fr) auto auto;
  gap: 10px;
  align-items: center;
  padding: 10px 0;
  border-top: 1px solid var(--color-borde);
}

.carrito-img {
  width: 48px;
  height: 48px;
  object-fit: cover;
  border-radius: 6px;
}

.carrito-nombre {
  min-width: 0;
}

.carrito-item .acciones {
  margin-top: 0;
}
</style>
