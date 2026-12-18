import { createRouter, createWebHistory } from 'vue-router'
import { tokenActual } from './api'
import InicioView from './views/InicioView.vue'
import LoginView from './views/LoginView.vue'
import RegistroView from './views/RegistroView.vue'
import PerfilView from './views/PerfilView.vue'
import CatalogoView from './views/CatalogoView.vue'
import InventarioView from './views/InventarioView.vue'
import SalonView from './views/SalonView.vue'
import PedidosView from './views/PedidosView.vue'
import CajaView from './views/CajaView.vue'
import FacturacionView from './views/FacturacionView.vue'

const routes = [
  { path: '/', component: InicioView },
  { path: '/login', component: LoginView },
  { path: '/registro', component: RegistroView },
  { path: '/perfil', component: PerfilView },
  { path: '/catalogo', component: CatalogoView },
  { path: '/inventario', component: InventarioView },
  { path: '/salon', component: SalonView },
  { path: '/pedidos', component: PedidosView },
  { path: '/caja', component: CajaView },
  { path: '/facturacion', component: FacturacionView }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

const rutasProtegidas = ['/perfil', '/pedidos', '/inventario', '/caja', '/facturacion']

router.beforeEach((to) => {
  if (rutasProtegidas.includes(to.path) && !tokenActual.value) {
    return '/login'
  }
})

export default router
