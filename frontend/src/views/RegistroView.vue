<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiFetch, guardarSesion } from '../api'

const router = useRouter()

const nombre = ref('')
const apellido = ref('')
const email = ref('')
const password = ref('')
const generoId = ref('')
const generos = ref([])
const cargando = ref(false)
const error = ref('')

async function cargarGeneros() {
  try {
    generos.value = await apiFetch('/generos')
  } catch (err) {
    error.value = err.message
  }
}

onMounted(() => {
  cargarGeneros()
})

async function registrar() {
  cargando.value = true
  error.value = ''

  try {
    const cuerpo = {
      nombre: nombre.value,
      apellido: apellido.value,
      email: email.value,
      password: password.value,
      generoId: generoId.value === '' || generoId.value === null ? null : Number(generoId.value)
    }

    const data = await apiFetch('/auth/registro', {
      method: 'POST',
      body: cuerpo
    })

    guardarSesion(data)
    router.push('/perfil')
  } catch (err) {
    error.value = err.message
  } finally {
    cargando.value = false
  }
}
</script>

<template>
  <div class="vista">
    <div class="vista-encabezado">
      <h2 class="titulo-con-icono"><span class="icono icono-perfil" aria-hidden="true"></span><span>Registro de usuario</span></h2>
      <p class="vista-descripcion">Crea una cuenta para realizar pedidos y reservas.</p>
    </div>

    <section class="bloque bloque-formulario">
      <p v-if="error" class="mensaje-error">{{ error }}</p>

      <form @submit.prevent="registrar">
        <div class="campo">
          <label for="reg-nombre">Nombre</label>
          <input id="reg-nombre" v-model="nombre" type="text" required />
        </div>

        <div class="campo">
          <label for="reg-apellido">Apellido</label>
          <input id="reg-apellido" v-model="apellido" type="text" />
        </div>

        <div class="campo">
          <label for="reg-email">Correo electrónico</label>
          <input id="reg-email" v-model="email" type="email" required />
        </div>

        <div class="campo">
          <label for="reg-password">Contraseña (mínimo 6 caracteres)</label>
          <input id="reg-password" v-model="password" type="password" required />
        </div>

        <div class="campo">
          <label for="reg-genero">Género (opcional)</label>
          <select id="reg-genero" v-model="generoId">
            <option value="">Sin especificar</option>
            <option v-for="g in generos" :key="g.id" :value="g.id">{{ g.nombre }}</option>
          </select>
        </div>

        <div class="acciones">
          <button type="submit" :disabled="cargando">
            {{ cargando ? 'Creando cuenta...' : 'Registrarse' }}
          </button>
          <router-link to="/login">Ya tengo cuenta</router-link>
        </div>
      </form>
    </section>
  </div>
</template>
