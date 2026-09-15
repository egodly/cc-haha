<template>
  <div v-loading="loading">
    <el-space style="margin-bottom: 12px">
      <el-button type="primary" @click="dialog = true">新建租户</el-button>
      <el-button @click="load">刷新</el-button>
    </el-space>

    <el-table :data="rows">
      <el-table-column prop="code" label="租户代码" width="180" />
      <el-table-column prop="name" label="名称" min-width="180" />
      <el-table-column label="状态" width="100">
        <template #default="{ row }">
          <el-tag :type="row.isActive ? 'success' : 'info'">{{ row.isActive ? '启用' : '停用' }}</el-tag>
        </template>
      </el-table-column>
      <el-table-column label="创建时间" width="180">
        <template #default="{ row }">{{ new Date(row.createdAt).toLocaleString() }}</template>
      </el-table-column>
      <el-table-column label="操作" width="120">
        <template #default="{ row }">
          <el-button link @click="toggle(row)">{{ row.isActive ? '停用' : '启用' }}</el-button>
        </template>
      </el-table-column>
    </el-table>

    <el-dialog v-model="dialog" title="新建租户" width="460px">
      <el-form label-width="110px">
        <el-form-item label="租户代码"><el-input v-model="form.code" placeholder="如 acme" /></el-form-item>
        <el-form-item label="租户名称"><el-input v-model="form.name" /></el-form-item>
        <el-form-item label="管理员账号"><el-input v-model="form.adminAccount" placeholder="工号/登录名" /></el-form-item>
        <el-form-item label="管理员密码"><el-input v-model="form.adminPassword" type="password" show-password /></el-form-item>
        <el-form-item label="管理员姓名"><el-input v-model="form.adminName" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialog = false">取消</el-button>
        <el-button type="primary" @click="create">创建</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { ElMessage } from 'element-plus'
import { platform } from '../api/client'

const rows = ref([])
const loading = ref(false)
const dialog = ref(false)
const form = reactive({ code: '', name: '', adminAccount: '', adminPassword: '', adminName: '' })

async function load() {
  loading.value = true
  try { rows.value = await platform.tenants() } finally { loading.value = false }
}
async function create() {
  try {
    await platform.createTenant({ ...form })
    ElMessage.success('已创建')
    dialog.value = false
    Object.assign(form, { code: '', name: '', adminAccount: '', adminPassword: '', adminName: '' })
    load()
  } catch (e) {
    ElMessage.error(e?.message || '创建失败')
  }
}
async function toggle(row) {
  await platform.setTenantActive(row.id, !row.isActive)
  load()
}
onMounted(load)
</script>
