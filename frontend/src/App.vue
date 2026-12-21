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
          <span class="logo-marca" aria-hidden="true">
            <svg class="logo-svg" xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" role="img" focusable="false">
              <circle cx="32" cy="34" r="20" fill="none" stroke="#c46a2b" stroke-width="2.6"/>
              <circle cx="32" cy="34" r="13" fill="none" stroke="#c46a2b" stroke-width="2.2"/>
              <circle cx="32" cy="34" r="3" fill="none" stroke="#c46a2b" stroke-width="2"/>
              <path d="M18 12v14M14 12v6c0 2.2 1.8 4 4 4s4-1.8 4-4v-6" fill="none" stroke="#6a5f55" stroke-width="2.2" stroke-linecap="round"/>
              <path d="M46 12v10M46 22c2.2 0 4-1.8 4-4v-6M46 22v16" fill="none" stroke="#6a5f55" stroke-width="2.2" stroke-linecap="round"/>
              <path d="M24 50h16" fill="none" stroke="#c46a2b" stroke-width="2.2" stroke-linecap="round"/>
            </svg>
          </span>
          <div class="marca-texto">
            <h1 class="marca-nombre">Otto<span>-Gourmet</span></h1>
            <span class="marca-subtitulo">Panel operativo</span>
          </div>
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
            <button type="button" class="btn-secundario" @click="cerrarSesion"><span class="icono icono-cerrar-sesion" aria-hidden="true"></span>Cerrar sesión</button>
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
        <router-link to="/"><span class="icono icono-inicio" aria-hidden="true"></span><span>Inicio</span></router-link>
        <router-link v-if="!usuarioActual" to="/login"><span class="icono icono-login" aria-hidden="true"></span><span>Iniciar sesión</span></router-link>
        <router-link v-if="!usuarioActual" to="/registro"><span class="icono icono-perfil" aria-hidden="true"></span><span>Registro</span></router-link>
        <router-link to="/perfil"><span class="icono icono-perfil" aria-hidden="true"></span><span>Perfil y personal</span></router-link>
        <router-link to="/catalogo"><span class="icono icono-catalogo" aria-hidden="true"></span><span>Catálogo y recetas</span></router-link>
        <router-link to="/inventario"><span class="icono icono-inventario" aria-hidden="true"></span><span>Inventario</span></router-link>
        <router-link to="/salon"><span class="icono icono-mesas" aria-hidden="true"></span><span>Mesas y reservas</span></router-link>
        <router-link to="/pedidos"><span class="icono icono-pedidos" aria-hidden="true"></span><span>Pedidos</span></router-link>
        <router-link to="/caja"><span class="icono icono-caja" aria-hidden="true"></span><span>Caja y pagos</span></router-link>
        <router-link to="/facturacion"><span class="icono icono-facturas" aria-hidden="true"></span><span>Clientes y facturas</span></router-link>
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
