<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { apiFetch, guardarSesion } from '../api'

const router = useRouter()

const email = ref('')
const password = ref('')
const cargando = ref(false)
const error = ref('')

async function iniciarSesion() {
  cargando.value = true
  error.value = ''

  try {
    const data = await apiFetch('/auth/login', {
      method: 'POST',
      body: {
        email: email.value,
        password: password.value
      }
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
      <h2 class="titulo-con-icono"><span class="icono icono-login" aria-hidden="true"></span><span>Iniciar sesión</span></h2>
      <p class="vista-descripcion">Accede al panel operativo con tu cuenta.</p>
    </div>

    <section class="bloque bloque-formulario">
      <p v-if="error" class="mensaje-error">{{ error }}</p>

      <form @submit.prevent="iniciarSesion">
        <div class="campo">
          <label for="login-email">Correo electrónico</label>
          <input id="login-email" v-model="email" type="email" required />
        </div>

        <div class="campo">
          <label for="login-password">Contraseña</label>
          <input id="login-password" v-model="password" type="password" required />
        </div>

        <div class="acciones">
          <button type="submit" :disabled="cargando">
            {{ cargando ? 'Ingresando...' : 'Entrar' }}
          </button>
          <router-link to="/registro">Crear una cuenta nueva</router-link>
        </div>
      </form>
    </section>
  </div>
</template>
