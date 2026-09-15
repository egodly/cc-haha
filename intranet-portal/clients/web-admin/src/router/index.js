import { createRouter, createWebHashHistory } from 'vue-router'
import { getToken } from '../api/client'

const routes = [
  { path: '/login', component: () => import('../views/Login.vue') },
  {
    path: '/',
    component: () => import('../views/Layout.vue'),
    children: [
      { path: '', redirect: '/tickets' },
      { path: 'tickets', component: () => import('../views/TicketList.vue') },
      { path: 'tickets/:id', component: () => import('../views/TicketDetail.vue') },
      { path: 'new', component: () => import('../views/TicketCreate.vue') },
      { path: 'stats', component: () => import('../views/Stats.vue') },
      { path: 'tenants', component: () => import('../views/Tenants.vue') },
    ],
  },
]

const router = createRouter({ history: createWebHashHistory(), routes })

router.beforeEach((to) => {
  if (to.path !== '/login' && !getToken()) return '/login'
  return true
})

export default router
