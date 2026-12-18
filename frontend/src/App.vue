<script setup>
import { useRouter } from 'vue-router'
import { apiFetch, limpiarSesion, tokenActual, usuarioActual } from './api'

const router = useRouter()

async function cerrarSesion() {
  try {
    if (tokenActual.value) {
      await apiFetch('/auth/logout', { method: 'POST' })
    }
  } catch {
    // Aunque falle la petición de cierre, limpiamos la sesión local
  } finally {
    limpiarSesion()
    router.push('/login')
  }
}
</script>

<template>
  <div class="contenedor">
    <header class="cabecera">
      <div class="cabecera-superior">
        <h1>Otto-Gourmet</h1>
        <div class="estado-sesion">
          <template v-if="usuarioActual">
            <span>
              Sesión: {{ usuarioActual.nombre }} {{ usuarioActual.apellido }} ({{ usuarioActual.rol }})
            </span>
            <button type="button" @click="cerrarSesion">Cerrar sesión</button>
          </template>
          <template v-else>
            <span>Sin sesión iniciada</span>
          </template>
        </div>
      </div>

      <nav class="menu" aria-label="Navegación principal">
        <router-link to="/">Inicio</router-link>
        <router-link v-if="!usuarioActual" to="/login">Iniciar sesión</router-link>
        <router-link v-if="!usuarioActual" to="/registro">Registro</router-link>
        <router-link to="/perfil">Perfil y personal</router-link>
        <router-link to="/catalogo">Catálogo y recetas</router-link>
        <router-link to="/inventario">Inventario</router-link>
        <router-link to="/salon">Mesas y reservas</router-link>
        <router-link to="/pedidos">Pedidos</router-link>
        <router-link to="/caja">Caja y pagos</router-link>
        <router-link to="/facturacion">Clientes y facturas</router-link>
      </nav>
    </header>

    <main>
      <router-view />
    </main>

    <footer class="pie">
      Otto-Gourmet - Panel operativo conectado a la API
    </footer>
  </div>
</template>
