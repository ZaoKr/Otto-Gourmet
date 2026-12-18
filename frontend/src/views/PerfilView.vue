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
  <div>
    <h2>Perfil, sesiones y personal</h2>

    <section class="bloque">
      <h3>Usuario actual (Usuarios)</h3>
      <p v-if="!tokenActual" class="aviso-info">
        No hay sesión iniciada.
        <router-link to="/login">Ir a iniciar sesión</router-link>
      </p>
      <template v-else>
        <p v-if="cargando" class="mensaje-estado">Cargando...</p>
        <p v-if="error" class="mensaje-error">{{ error }}</p>
        <p v-if="mensaje" class="mensaje-exito">{{ mensaje }}</p>

        <table v-if="perfil || usuarioActual">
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

        <div class="acciones separado">
          <button type="button" @click="cargarPerfil" :disabled="cargando">Actualizar perfil</button>
          <button type="button" @click="cerrarSesion">Cerrar sesión</button>
        </div>
      </template>
    </section>

    <section class="bloque">
      <h3>Sesión activa (Sesiones)</h3>
      <p v-if="!tokenActual" class="mensaje-estado">No hay sesión activa.</p>
      <table v-else>
        <tbody>
          <tr>
            <th>Token Bearer</th>
            <td>{{ tokenActual }}</td>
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
    </section>

    <section class="bloque">
      <h3>Personal y roles (Empleados, Empleados_Roles, Roles)</h3>
      <template v-if="esAdmin()">
        <p v-if="errorPersonal" class="mensaje-error">{{ errorPersonal }}</p>
        <p v-if="mensajePersonal" class="mensaje-exito">{{ mensajePersonal }}</p>
        <p v-if="cargandoPersonal" class="mensaje-estado">Cargando...</p>
        <p v-else-if="empleados.length === 0" class="mensaje-estado">No hay empleados registrados.</p>
        <table v-else>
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
                <label v-for="rol in roles" :key="rol.id" class="campo-check">
                  <input
                    type="checkbox"
                    :value="rol.id"
                    v-model="rolesPorEmpleado[emp.usuarioId]"
                  />
                  {{ rol.nombre }}
                </label>
              </td>
              <td>
                <button type="button" @click="guardarRoles(emp.usuarioId)">Guardar roles</button>
              </td>
            </tr>
          </tbody>
        </table>
      </template>
      <p v-else class="aviso-info">Solo el administrador puede gestionar empleados y roles.</p>
    </section>
  </div>
</template>
