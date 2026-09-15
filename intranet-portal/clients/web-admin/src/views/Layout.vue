<template>
  <el-container class="app">
    <el-aside width="200px" class="aside">
      <div class="brand">内网门户</div>
      <el-menu :default-active="active" router>
        <el-menu-item index="/tickets">工单中心</el-menu-item>
        <el-menu-item index="/new">提交问题</el-menu-item>
        <el-menu-item v-if="store.isHandler" index="/stats">统计</el-menu-item>
        <el-menu-item v-if="store.isPlatformAdmin" index="/tenants">租户管理</el-menu-item>
      </el-menu>
    </el-aside>
    <el-container>
      <el-header class="header">
        <span>{{ store.user?.name }}（{{ roleLabel }}）</span>
        <el-button link @click="onLogout">退出</el-button>
      </el-header>
      <el-main><router-view /></el-main>
    </el-container>
  </el-container>
</template>

<script setup>
import { computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useUserStore } from '../store/user'
import { Role } from '../api/enums'

const store = useUserStore()
const route = useRoute()
const router = useRouter()
const active = computed(() => '/' + (route.path.split('/')[1] || 'tickets'))
const roleLabel = computed(() => Role[store.user?.role] ?? '')

onMounted(() => { if (!store.user) store.fetchMe() })

async function onLogout() {
  await store.logout()
  router.push('/login')
}
</script>

<style scoped>
.app { height: 100vh; }
.aside { background: #001529; }
.brand { color: #fff; font-size: 18px; text-align: center; padding: 16px 0; }
.header { display: flex; align-items: center; justify-content: flex-end; gap: 12px; background: #fff; border-bottom: 1px solid #eee; }
</style>
