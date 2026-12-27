<template>
  <main class="tenant" v-loading="busy">
    <el-alert v-if="error" type="warning" :title="error" />
    <el-button v-if="!data" @click="accept">Chấp nhận lời mời</el-button>
    <template v-else>
      <header>
        <h2>{{ current?.Name }}</h2>
        <el-tag>{{ data.ctx.roles.join(', ') || 'Platform' }}</el-tag>
        <el-select placeholder="Chuyển doanh nghiệp" @change="switchTenant">
          <el-option v-for="item in data.choices" :key="item.TenantId + item.RoleName"
            :label="item.Name + ' · ' + (item.RoleName || 'Platform')" :value="item.TenantId">
            <img v-if="item.Logo?.startsWith('/logos/')" :src="item.Logo" height="20" />
            {{ item.Name }} · {{ item.RoleName }}
          </el-option>
        </el-select>
        <el-button @click="save('default')">Đặt mặc định</el-button>
      </header>
      <el-tabs>
        <el-tab-pane v-if="data.platform" label="Doanh nghiệp">
          <el-form inline>
            <el-input v-model="draft.code" placeholder="Mã" />
            <el-input v-model="draft.name" placeholder="Tên" />
            <el-input v-model="draft.origin" placeholder="https://tenant.example" />
            <el-button type="primary" @click="save('create',draft)">Tạo</el-button>
          </el-form>
          <el-table :data="data.tenants" @row-click="row => selected = row">
            <el-table-column v-for="key in ['TenantId','Code','Name','Users','Branches','Modules']" :key="key" :prop="key" :label="key"/>
            <el-table-column label="Trạng thái" width="180">
              <template #default="{row}">
                <el-select :model-value="row.Status" @change="status => save('status',{target:row.TenantId,status})">
                  <el-option v-for="s in statuses" :key="s" :value="s" />
                </el-select>
              </template>
            </el-table-column>
          </el-table>
          <section v-if="selected">
            <h3>{{ selected.Code }}</h3>
            <el-input v-for="key in fields" :key="key" v-model="selected[key]" :placeholder="key"/>
            <el-button @click="save('profile',{...selected,target:selected.TenantId})">Lưu hồ sơ</el-button>
            <h3>Mời thành viên</h3>
            <el-input-number v-model="invite.account" :min="1"/> ID platform
            <el-input-number v-model="invite.local" :min="1"/> ID cục bộ
            <el-select v-model="invite.role"><el-option v-for="r in roles" :key="r" :value="r"/></el-select>
            <el-button @click="save('invite',{...invite,target:selected.TenantId})">Mời</el-button>
          </section>
        </el-tab-pane>
        <el-tab-pane v-if="data.members" label="Thành viên">
          <el-table :data="data.members">
            <el-table-column prop="UserId" label="User ID"/>
            <el-table-column prop="MembershipId" label="Membership ID"/>
            <el-table-column prop="Status" label="Trạng thái"/>
            <el-table-column label="Vai trò">
              <template #default="{row}">
                <el-select :model-value="row.RoleName" @change="role => save('role',{member:row.MembershipId,role})">
                  <el-option v-for="r in roles" :key="r" :value="r"/>
                </el-select>
              </template>
            </el-table-column>
            <el-table-column width="350">
              <template #default="{row}">
                <el-button v-for="s in ['ACTIVE','SUSPENDED','REMOVED']" :key="s"
                  @click="save('membership',{member:row.MembershipId,status:s})">{{ s }}</el-button>
              </template>
            </el-table-column>
          </el-table>
        </el-tab-pane>
        <el-tab-pane label="Module">
          <p>Data scope · TENANT</p>
          <p>Metadata · PLATFORM_TEMPLATE / TENANT_CUSTOM</p>
          <section v-if="data.platform">
            <el-input v-model="moduleForm.entity" placeholder="Entity"/>
            <el-input-number v-model="moduleForm.version" :min="1"/>
            <el-input v-model="moduleForm.name" placeholder="Ứng dụng"/>
            <el-input v-model="moduleForm.json" placeholder="Template JSON"/>
            <el-button @click="save('publish',moduleForm)">Phát hành</el-button>
            <p>
              <el-select v-model="moduleForm.target" placeholder="Doanh nghiệp">
                <el-option v-for="t in data.tenants" :key="t.TenantId" :value="t.TenantId" :label="t.Name"/>
              </el-select>
              <el-switch v-model="moduleForm.enabled" active-text="Bật"/>
              <el-button :disabled="!moduleForm.target" @click="save('assign',moduleForm)">Gán phiên bản</el-button>
              <el-select v-model="moduleForm.role"><el-option v-for="r in roles" :key="r" :value="r"/></el-select>
              <el-select v-model="action"><el-option v-for="a in actions" :key="a" :value="a"/></el-select>
              <el-button :disabled="!moduleForm.target" @click="save('grant',{...moduleForm,name:action})">Lưu quyền</el-button>
            </p>
          </section>
          <el-table :data="data.modules">
            <el-table-column prop="Entity" label="Module"/>
            <el-table-column prop="Version" label="Phiên bản"/>
            <el-table-column label="Dữ liệu">
              <template #default="{row}">
                <el-button v-if="row.Enabled && modulePath(row.Entity,data.ctx.permissions)" @click="openGrid(row)">Xem</el-button>
              </template>
            </el-table-column>
            <el-table-column v-if="data.platform" label="Kích hoạt">
              <template #default="{row}">
                <el-switch :model-value="row.Enabled" @change="enabled => save('assign',{entity:row.Entity,version:row.Version,enabled})"/>
              </template>
            </el-table-column>
            <el-table-column v-if="data.ctx.roles.includes('ADMIN')" label="Tùy chỉnh JSON">
              <template #default="{row}">
                <el-input v-model="row.OverrideJson"/>
                <el-button @click="save('customize',{entity:row.Entity,version:row.Version,json:row.OverrideJson})">Lưu</el-button>
              </template>
            </el-table-column>
          </el-table>
          <section v-if="grid">
            <h3>{{ grid.module.Entity }}</h3>
            <el-table :data="grid.rows">
              <el-table-column v-for="col in grid.columns" :key="col.field" :prop="col.field" :label="col.label"/>
            </el-table>
            <el-pagination :page-size="20" :total="grid.total" :current-page="grid.page"
              @current-change="page => openGrid(grid.module,page)"/>
          </section>
        </el-tab-pane>
        <el-tab-pane v-if="data.members" label="Chi nhánh và cấu hình">
          <el-input v-model="branch" placeholder="Tên chi nhánh"/>
          <el-button @click="save('branch',{name:branch})">Thêm chi nhánh</el-button>
          <p>
            <el-select v-model="assignment.branch" placeholder="Chi nhánh">
              <el-option v-for="b in data.branches" :key="b.BranchId" :value="b.BranchId" :label="b.Name"/>
            </el-select>
            <el-select v-model="assignment.member" placeholder="Membership ID">
              <el-option v-for="m in data.members" :key="m.MembershipId" :value="m.MembershipId"/>
            </el-select>
            <el-switch v-model="assignment.enabled" active-text="Cấp quyền"/>
            <el-button @click="save('assignBranch',assignment)">Lưu</el-button>
          </p>
          <el-input v-model="data.settings" type="textarea" :rows="8" placeholder="Cấu hình JSON"/>
          <el-button @click="save('settings',{json:data.settings})">Lưu cấu hình</el-button>
        </el-tab-pane>
      </el-tabs>
    </template>
  </main>
</template>

<script setup>
import { computed, ref, onMounted } from 'vue'
import store from '../store'
import { visibleColumns, modulePath } from './tenantMetadata'
const grid=ref(null)
const data=ref(null), busy=ref(false), error=ref(''), selected=ref(null), draft=ref({}), branch=ref('')
const invite=ref({role:'VIEWER'})
const assignment=ref({enabled:true})
const moduleForm=ref({version:1,json:'{}',role:'VIEWER',enabled:false})
const actions=['GetPageData','GetDetailPage','Add','Update','Del']
const action=ref(actions[0])
const statuses=['PENDING','ACTIVE','SUSPENDED','INACTIVE','ARCHIVED']
const roles=['ADMIN','STAFF','VIEWER']
const fields=['Name','Description','Logo','ContactName','Email','Phone','Address','TaxCode','Timezone','Locale','Currency']
const current=computed(()=>data.value?.choices.find(t=>t.TenantId===data.value.ctx.tenantId))
const controller=new AbortController()
async function request(path,body,url){
  const response=await fetch(url || '/api/tenant/'+path,{
    method:body?'POST':'GET',signal:controller.signal,redirect:'error',
    headers:{Authorization:store.getters.getToken(),'Content-Type':'application/json'},
    body:body && JSON.stringify(body)
  })
  if(!response.ok) throw Error('Yêu cầu bị từ chối ('+response.status+')')
  if(response.status!==204) return response.json()
}
async function openGrid(module,page=1){
  if(busy.value) return
  grid.value=null
  error.value=''
  busy.value=true
  try {
    const url=modulePath(module.Entity,data.value.ctx.permissions)
    if(!url) return
    const columns=visibleColumns(module.Definition,module.OverrideJson)
    if(!columns.length) throw Error('Template chưa cấu hình columns')
    const result=await request('',{page,rows:20,wheres:'[]'},url)
    if(!Array.isArray(result.rows)) throw Error('Không tải được dữ liệu')
    grid.value={module,page,columns,rows:result.rows,total:result.total}
  } catch(e){ error.value=e.message }
  finally {busy.value=false}
}
async function reload(path,body){
  if(busy.value) return
  busy.value=true
  error.value=''
  selected.value=null
  grid.value=null
  try {
    if(path) await request(path,body)
    data.value=await request('context')
  } catch(e){ error.value=e.message; data.value=null }
  finally {busy.value=false}
}
const save=(operation,args)=>reload('manage',{...args,operation})
const accept=()=>reload('accept',{})
async function switchTenant(id){
  const fresh=await request('context')
  const item=fresh.choices.find(t=>t.TenantId===id)
  if(!item || !/^https:\/\//.test(item.Origin)) return
  controller.abort()
  data.value=null
  store.commit('clearUserInfo')
  window.location.replace(item.Origin+'/#/login')
}
onMounted(()=>reload())
</script>

<style scoped>
.tenant {max-width:1150px;margin:36px auto;padding:24px;background:white}
header {display:flex;gap:16px;align-items:center}
.el-input,.el-select {width:200px;margin:6px}
.el-textarea {margin:16px 0}
</style>
