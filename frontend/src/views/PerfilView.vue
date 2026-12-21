<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import {
  actualizarUsuario,
  apiFetch,
  esAdmin,
  formatearFecha,
  limpiarSesion,
  sesionDetalle,
  tokenActual,
  usuarioActual
} from '../api'

const router = useRouter()
const perfil = ref(null)
const cargando = ref(false)
const error = ref('')
const mensaje = ref('')

const empleados = ref([])
const roles = ref([])
const rolesPorEmpleado = ref({})
const cargandoPersonal = ref(false)
const errorPersonal = ref('')
const mensajePersonal = ref('')

async function cargarPersonal() {
  if (!esAdmin()) {
    empleados.value = []
    roles.value = []
    rolesPorEmpleado.value = {}
    return
  }

  cargandoPersonal.value = true
  errorPersonal.value = ''
  try {
    const [listaEmpleados, listaRoles] = await Promise.all([
      apiFetch('/empleados'),
      apiFetch('/roles')
    ])
    empleados.value = listaEmpleados || []
    roles.value = listaRoles || []

    const mapa = {}
    for (const emp of empleados.value) {
      mapa[emp.usuarioId] = (emp.roles || []).map((r) => r.rolId)
    }
    rolesPorEmpleado.value = mapa
  } catch (err) {
    errorPersonal.value = err.message
  } finally {
    cargandoPersonal.value = false
  }
}

async function guardarRoles(usuarioId) {
  errorPersonal.value = ''
  mensajePersonal.value = ''
  try {
    await apiFetch(`/empleados/${usuarioId}/roles`, {
      method: 'PUT',
      body: { rolIds: (rolesPorEmpleado.value[usuarioId] || []).map(Number) }
    })
    mensajePersonal.value = `Roles actualizados para el usuario #${usuarioId}.`
    await cargarPersonal()
    if (perfil.value && perfil.value.id === usuarioId) {
      await cargarPerfil()
    }
  } catch (err) {
    errorPersonal.value = err.message
  }
}

async function cargarPerfil() {
  if (!tokenActual.value) {
    perfil.value = null
    return
  }

  cargando.value = true
  error.value = ''
  try {
    const data = await apiFetch('/auth/yo')
    perfil.value = data
    actualizarUsuario(data)
    await cargarPersonal()
  } catch (err) {
    error.value = err.message
  } finally {
    cargando.value = false
  }
}

async function cerrarSesion() {
  error.value = ''
  mensaje.value = ''
  try {
    await apiFetch('/auth/logout', { method: 'POST' })
    mensaje.value = 'Sesión cerrada.'
  } catch (err) {
    error.value = err.message
  } finally {
    limpiarSesion()
    perfil.value = null
    router.push('/login')
  }
}

onMounted(() => {
  cargarPerfil()
})
</script>

<template>
  <div class="vista">
    <div class="vista-encabezado">
      <h2 class="titulo-con-icono"><span class="icono icono-perfil" aria-hidden="true"></span><span>Perfil, sesiones y personal</span></h2>
      <p class="vista-descripcion">Consulta tu cuenta activa y administra el personal del restaurante.</p>
    </div>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Usuario actual (Usuarios)</span></h3>
      </div>
      <p v-if="!tokenActual" class="aviso-info">
        No hay sesión iniciada.
        <router-link to="/login">Ir a iniciar sesión</router-link>
      </p>
      <template v-else>
        <p v-if="cargando" class="mensaje-estado">Cargando perfil...</p>
        <p v-if="error" class="mensaje-error">{{ error }}</p>
        <p v-if="mensaje" class="mensaje-exito">{{ mensaje }}</p>

        <div v-if="perfil || usuarioActual" class="tabla-contenedor">
          <table>
            <tbody>
              <tr>
                <th>ID</th>
                <td>{{ (perfil || usuarioActual).id }}</td>
              </tr>
              <tr>
                <th>Nombre completo</th>
                <td>{{ (perfil || usuarioActual).nombre }} {{ (perfil || usuarioActual).apellido }}</td>
              </tr>
              <tr>
                <th>Correo</th>
                <td>{{ (perfil || usuarioActual).email }}</td>
              </tr>
              <tr>
                <th>ID Género</th>
                <td>{{ (perfil || usuarioActual).generoId ?? 'No definido' }}</td>
              </tr>
              <tr>
                <th>Rol efectivo</th>
                <td>{{ (perfil || usuarioActual).rol }}</td>
              </tr>
              <tr>
                <th>Es cliente / Es empleado</th>
                <td>
                  {{ (perfil || usuarioActual).esCliente ? 'Sí' : 'No' }} /
                  {{ (perfil || usuarioActual).esEmpleado ? 'Sí' : 'No' }}
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <div class="acciones separado">
          <button type="button" class="btn-secundario" @click="cargarPerfil" :disabled="cargando"><span class="icono icono-guardar" aria-hidden="true"></span><span>Actualizar perfil</span></button>
          <button type="button" class="btn-peligro" @click="cerrarSesion"><span class="icono icono-cerrar-sesion" aria-hidden="true"></span><span>Cerrar sesión</span></button>
        </div>
      </template>
    </section>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-info" aria-hidden="true"></span><span>Sesión activa (Sesiones)</span></h3>
      </div>
      <p v-if="!tokenActual" class="mensaje-estado">No hay sesión activa.</p>
      <div v-else class="tabla-contenedor">
        <table>
          <tbody>
            <tr>
              <th>Token Bearer</th>
              <td class="celda-token">{{ tokenActual }}</td>
            </tr>
            <tr v-if="sesionDetalle">
              <th>ID de sesión</th>
              <td>{{ sesionDetalle.id }}</td>
            </tr>
            <tr v-if="sesionDetalle">
              <th>Inicio</th>
              <td>{{ formatearFecha(sesionDetalle.fechaInicio) }}</td>
            </tr>
            <tr v-if="sesionDetalle">
              <th>Expiración</th>
              <td>{{ formatearFecha(sesionDetalle.fechaExpiracion) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>

    <section class="bloque">
      <div class="bloque-encabezado">
        <h3 class="titulo-con-icono"><span class="icono icono-perfil" aria-hidden="true"></span><span>Personal y roles (Empleados, Empleados_Roles, Roles)</span></h3>
      </div>
      <template v-if="esAdmin()">
        <p v-if="errorPersonal" class="mensaje-error">{{ errorPersonal }}</p>
        <p v-if="mensajePersonal" class="mensaje-exito">{{ mensajePersonal }}</p>
        <p v-if="cargandoPersonal" class="mensaje-estado">Cargando personal...</p>
        <p v-else-if="empleados.length === 0" class="mensaje-estado">No hay empleados registrados.</p>
        <div v-else class="tabla-contenedor">
          <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Empleado</th>
                <th>Correo</th>
                <th>Rol actual</th>
                <th>Roles</th>
                <th>Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="emp in empleados" :key="emp.usuarioId">
                <td>{{ emp.usuarioId }}</td>
                <td>{{ emp.usuario?.nombre }} {{ emp.usuario?.apellido }}</td>
                <td>{{ emp.usuario?.email }}</td>
                <td>{{ emp.usuario?.rol }}</td>
                <td>
                  <div class="roles-lista">
                    <label v-for="rol in roles" :key="rol.id" class="campo-check">
                      <input
                        type="checkbox"
                        :value="rol.id"
                        v-model="rolesPorEmpleado[emp.usuarioId]"
                      />
                      {{ rol.nombre }}
                    </label>
                  </div>
                </td>
                <td class="acciones">
                  <button type="button" class="btn-secundario" @click="guardarRoles(emp.usuarioId)"><span class="icono icono-guardar" aria-hidden="true"></span><span>Guardar roles</span></button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </template>
      <p v-else class="aviso-info">Solo el administrador puede gestionar empleados y roles.</p>
    </section>
  </div>
</template>
