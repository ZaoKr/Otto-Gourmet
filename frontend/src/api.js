import { ref } from 'vue'

const BASE_URL = (import.meta.env.VITE_API_URL || 'http://localhost:5196/api').replace(/\/+$/, '')

function leerUsuarioGuardado() {
  try {
    const texto = localStorage.getItem('usuario')
    return texto ? JSON.parse(texto) : null
  } catch {
    return null
  }
}

export const tokenActual = ref(localStorage.getItem('token') || '')
export const usuarioActual = ref(leerUsuarioGuardado())
// Datos de la sesión en memoria devueltos al hacer login o registro
export const sesionDetalle = ref(null)

export function guardarSesion(respuesta) {
  const token = respuesta?.token || ''
  const usuario = respuesta?.usuario || null

  if (token) {
    localStorage.setItem('token', token)
  } else {
    localStorage.removeItem('token')
  }

  if (usuario) {
    localStorage.setItem('usuario', JSON.stringify(usuario))
  } else {
    localStorage.removeItem('usuario')
  }

  tokenActual.value = token
  usuarioActual.value = usuario
  sesionDetalle.value = respuesta
    ? {
        id: respuesta.id,
        usuarioId: respuesta.usuarioId,
        fechaInicio: respuesta.fechaInicio,
        fechaExpiracion: respuesta.fechaExpiracion
      }
    : null
}

export function actualizarUsuario(usuario) {
  if (usuario) {
    localStorage.setItem('usuario', JSON.stringify(usuario))
    usuarioActual.value = usuario
  }
}

export function limpiarSesion() {
  localStorage.removeItem('token')
  localStorage.removeItem('usuario')
  localStorage.removeItem('otto_pedido_carrito')
  tokenActual.value = ''
  usuarioActual.value = null
  sesionDetalle.value = null
}

export function esAdmin() {
  return usuarioActual.value?.rol === 'admin'
}

export function esPersonal() {
  const u = usuarioActual.value
  if (!u) return false
  const rol = u.rol
  return rol === 'admin' || rol === 'mesero' || rol === 'cajero' || Boolean(u.esEmpleado)
}

export function construirQuery(params = {}) {
  const query = new URLSearchParams()
  for (const [clave, valor] of Object.entries(params)) {
    if (valor !== undefined && valor !== null && valor !== '') {
      query.append(clave, String(valor))
    }
  }
  const texto = query.toString()
  return texto ? `?${texto}` : ''
}

export function formatearFecha(valor) {
  if (!valor) return '-'
  const fecha = new Date(valor)
  if (Number.isNaN(fecha.getTime())) return String(valor)
  return fecha.toLocaleString('es-BO')
}

export async function apiFetch(ruta, opciones = {}) {
  const headers = {
    Accept: 'application/json',
    ...(opciones.headers || {})
  }

  const token = localStorage.getItem('token')
  if (token) {
    headers.Authorization = `Bearer ${token}`
  }

  const config = {
    method: opciones.method || 'GET',
    headers
  }

  if (opciones.body !== undefined) {
    headers['Content-Type'] = 'application/json'
    config.body = typeof opciones.body === 'string' ? opciones.body : JSON.stringify(opciones.body)
  }

  const respuesta = await fetch(`${BASE_URL}${ruta}`, config)
  const texto = await respuesta.text()

  let datos = null
  if (respuesta.status !== 204 && texto.trim()) {
    try {
      datos = JSON.parse(texto)
    } catch {
      datos = { mensaje: texto }
    }
  }

  if (!respuesta.ok) {
    const rutaBase = ruta.split('?')[0]
    const esRutaAuthPublica = rutaBase === '/auth/login' || rutaBase === '/auth/registro'
    const usaBearer = typeof headers.Authorization === 'string' &&
      headers.Authorization.startsWith('Bearer ')

    if (respuesta.status === 401 && usaBearer && !esRutaAuthPublica) {
      limpiarSesion()
      if (typeof window !== 'undefined') {
        window.location.href = '/login'
      }
    }

    const mensaje = datos?.mensaje || datos?.Mensaje || datos?.title || `Error HTTP ${respuesta.status}`
    throw new Error(mensaje)
  }

  if (respuesta.status === 204 || !texto.trim()) {
    return null
  }

  return datos
}
