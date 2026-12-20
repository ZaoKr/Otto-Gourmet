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
        <div class="marca" aria-label="Otto-Gourmet">
          <h1 class="marca-nombre">Otto<span>-Gourmet</span></h1>
          <span class="marca-subtitulo">Panel operativo</span>
        </div>
        <div class="estado-sesion">
          <template v-if="usuarioActual">
            <span class="estado-sesion-texto">
              <span class="indicador-sesion activa" aria-hidden="true"></span>
              <span>
                <span class="estado-sesion-nombre">{{ usuarioActual.nombre }} {{ usuarioActual.apellido }}</span>
                <span class="estado-sesion-rol">{{ usuarioActual.rol }}</span>
              </span>
            </span>
            <button type="button" class="btn-secundario" @click="cerrarSesion">Cerrar sesión</button>
          </template>
          <template v-else>
            <span class="estado-sesion-texto">
              <span class="indicador-sesion" aria-hidden="true"></span>
              <span>Sin sesión iniciada</span>
            </span>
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
      <span class="pie-marca">Otto-Gourmet</span>
      <span>Panel operativo conectado a la API</span>
    </footer>
  </div>
</template>
