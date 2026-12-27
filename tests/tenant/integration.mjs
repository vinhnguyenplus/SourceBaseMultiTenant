// Run from repository root after dotnet build -c Release. Local Express only.
import {spawn,execFileSync} from 'node:child_process'
import {readFileSync,readdirSync} from 'node:fs'
import {randomBytes,createHmac} from 'node:crypto'
import assert from 'node:assert/strict'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
import {setTimeout as delay} from 'node:timers/promises'
const name='VOL_MTTest_'+randomBytes(5).toString('hex')
const servers=[]
function sql(database,command){
  return execFileSync('sqlcmd',['-b','-I','-E','-C','-S','.\\SQLEXPRESS','-d',database,'-W','-h','-1'],{
    input:'SET NOCOUNT ON;\n'+command+'\nGO\n',encoding:'utf8',windowsHide:true,maxBuffer:4000000
  }).trim()
}
function create(db){ assert.match(db,/^VOL_MTTest_[a-f0-9]+$/);sql('master','CREATE DATABASE ['+db+']') }
const script=file=>readFileSync('DB/tenant/'+file+'.sql','utf8')
const base=readFileSync('DB/sqlserver/'+readdirSync('DB/sqlserver').find(f=>f.endsWith('.sql')),'utf8')
const schema=base.split(/^GO\s*$/im).filter(s=>/^CREATE TABLE \[dbo\]/im.test(s)).join('\nGO\n')
assert.equal(schema.match(/^CREATE TABLE /gim).length,57)
assert.doesNotMatch(schema,/^\s*(USE |DROP |INSERT |ALTER DATABASE)/im)
const conn=db=>'Server=.\\SQLEXPRESS;Database='+db+';Integrated Security=True;TrustServerCertificate=True'
const b64=value=>Buffer.from(JSON.stringify(value)).toString('base64url')
async function start(id){
  const db=name+id, port=18290+id
  create(db)
  sql(db,schema)
  sql(db,script('bind').replace('$(TenantId)',String(id)))
  const secret=randomBytes(32).toString('hex')
  const tokens={}
  for(const user of id===1?[1,2,4,6]:[3,5,6]){
    const data=b64({alg:'HS256',typ:'JWT'})+'.'+b64({iss:'fixture',aud:'fixture',jti:String(user),exp:Math.floor(Date.now()/1000)+600})
    tokens[user]=data+'.'+createHmac('sha256',secret).update(data).digest('base64url')
    sql(db,`SET IDENTITY_INSERT dbo.Sys_User ON;
      INSERT dbo.Sys_User(User_Id,Role_Id,UserName,UserTrueName,Enable,Token)
      VALUES(${user},1,'test${user}','test',1,'${tokens[user]}')`)
  }
  const url='http://127.0.0.1:'+port
  const child=spawn('dotnet',['bin/Release/net8.0/net8.0/VOL.WebApi.dll'],{
    cwd:'vol.api/VOL.WebApi',windowsHide:true,env:{...process.env,
      Tenancy__PrivateFiles:join(tmpdir(),name),Tenancy__Id:String(id),Tenancy__PlatformHost:String(id===1),Tenancy__Catalog:conn(name),Connection__DbConnectionString:conn(db),
      Secret__JWT:secret,Secret__Issuer:'fixture',Secret__Audience:'fixture',Kestrel__Endpoints__Local__Url:url}
  })
  servers.push(child)
  let logs=''
  for(const stream of [child.stdout,child.stderr]) stream.on('data',b=>logs=(logs+b).slice(-5000))
  async function call(path,user=6,body,expected=200,headers={}){
    const response=await fetch(url+'/api/'+path,{headers:{'Content-Type':'application/json',
      ...(user?{Authorization:'Bearer '+tokens[user]}:{}),...headers},
      method:body?'POST':'GET',body:body?JSON.stringify(body):undefined})
    const data=await response.text()
    if(response.status!==expected) console.error(logs.slice(-1600))
    assert.equal(response.status,expected,path+' '+response.status+' '+data.slice(0,250))
    return data?JSON.parse(data):null
  }
  for(let i=0;i<60&&!logs.includes('Now listening');i++){
    if(child.exitCode!==null) throw Error(logs)
    await delay(250)
  }
  assert.ok(logs.includes('Now listening'),logs)
  return {call,db,tokens,url}
}
console.log('Test catalog:',name)
try {
  create(name)
  sql(name,script('catalog'))
  sql(name,script('catalog'))
  sql(name,script('seed'))
  const a=await start(1), b=await start(2)
  const context='tenant/context', manage='tenant/manage', customer='MES_Customer/'
  const page={page:1,rows:20,wheres:'[]',sort:'CustomerID',order:'asc'}
  await a.call(context,0,null,401)
  await a.call(context,6,null,403,{'X-Tenant-Id':'2'})
  await a.call(context,6,null,403,{'X-Branch-Id':'3'})
  await b.call(context,6,null,401,{Authorization:'Bearer '+a.tokens[6]})
  assert.equal((await a.call(context)).ctx.roles[0],'ADMIN')
  assert.equal((await b.call(context)).ctx.roles[0],'VIEWER')
  await a.call(manage,6,{operation:'create',code:'forbidden'},403)
  await a.call(manage,1,{operation:'create',code:'C',name:'Test C',origin:'https://c.example.test'},204)
  assert.equal(sql(name,"select Status from Sys_Tenant where Code='C'"),'PENDING')
  console.log('Context, platform, role and branch checks OK')
  const file=(s,path='',method='GET',user=6)=>fetch(s.url+'/api/tenant/files'+path,{
    method,headers:{Authorization:'Bearer '+s.tokens[user],'Content-Type':'application/octet-stream'},
    body:method==='POST'?'private':undefined})
  const upload=await file(a,'','POST')
  assert.equal(upload.status,201)
  const path='/'+(await upload.json()).id
  assert.equal((await file(b,path)).status,404)
  assert.equal((await file(a,path,'GET',2)).status,404)
  assert.equal(await (await file(a,path)).text(),'private')
  assert.equal((await file(a,path,'DELETE')).status,204)
  assert.equal((await file(a,path)).status,404)
  await b.call(customer+'Add',6,{mainData:{CustomerName:'Denied'}},403)
  await a.call(customer+'Add',6,{mainData:{tenant_id:2}},403)
  await a.call(customer+'Export',6,{},403)
  await a.call(customer+'Import',6,{},403)
  await a.call('builder/createVuePage',6,{},403)
  await a.call(customer+'GetPageData',6,{...page,export:true},403)
  const created=await a.call(customer+'Add',6,{mainData:{CustomerName:'OnlyA'},detailData:[],delKeys:[]})
  assert.equal(sql(a.db,'select count(*) from MES_Customer'), '1',JSON.stringify(created).slice(0,350))
  const read=async s=>JSON.stringify(await s.call(customer+'GetPageData',6,page))
  assert.match(await read(a),/OnlyA/)
  assert.doesNotMatch(await read(b),/OnlyA/)
  const foreign=sql(a.db,'select CustomerID from MES_Customer')
  const search=await b.call(customer+'GetPageData',6,{...page,wheres:JSON.stringify([{name:'CustomerID',value:foreign,displayType:'='}])})
  assert.equal(search.total,0)
  assert.deepEqual(search.rows,[])
  await b.call(customer+'Update',3,{mainData:{CustomerID:foreign,CustomerName:'Changed'},detailData:[],delKeys:[]})
  await b.call(customer+'Del',3,[foreign])
  assert.equal(sql(a.db,'select CustomerName from MES_Customer'),'OnlyA')
  assert.equal(sql(b.db,'select count(*) from MES_Customer'),'0')
  await a.call(manage,6,{operation:'assignBranch',member:7,branch:1,enabled:false},409)
  await a.call(manage,6,{operation:'default'},204)
  assert.equal((await a.call(context)).choices.find(x=>x.TenantId===1).IsDefault,true)
  await a.call(manage,6,{operation:'membership',member:4,status:'SUSPENDED'},204)
  await a.call(context,4,null,403)
  await a.call(manage,6,{operation:'membership',member:4,status:'ACTIVE'},204)
  await a.call(context,4)
  await Promise.all(Array.from({length:16},async (_,i)=>{
    const data=await read(i%2?a:b)
    assert.equal(data.includes('OnlyA'),!!(i%2))
  }))
  console.log('Generated Customer CRUD and concurrent reads OK')
  await a.call(manage,6,{operation:'customize',entity:'MES_Customer',version:1,json:'{"label":"OnlyA"}'},204)
  assert.doesNotMatch(JSON.stringify(await b.call(context)),/OnlyA/)
  await a.call(manage,1,{operation:'publish',name:'Demo',entity:'MES_Customer',version:2,json:'{}'},204)
  await a.call(manage,1,{operation:'assign',entity:'MES_Customer',version:2,enabled:true},409)
  await a.call(manage,1,{operation:'assign',entity:'MES_Customer',version:1,enabled:false},204)
  await a.call(customer+'GetPageData',6,page,403)
  sql(name,"update Sys_TenantMembership set Status='REMOVED' where TenantId=1 and UserId=6")
  await a.call(context,6,null,403)
  sql(name,"update Sys_Tenant set Status='SUSPENDED' where TenantId=2")
  await b.call(context,6,null,403)
  assert.ok(Number(sql(name,"select count(*) from Sys_TenantAudit where TenantId=1 and UserId=6 and ActionName='Add' and Result=200"))>0)
  console.log('Overrides, conflict, module, revocation and audit checks OK')
  // Staging is synthetic, with one pre-existing customer in A and a new customer for B.
  sql(name,`select * into dbo.MES_Customer from [${a.db}].dbo.MES_Customer;
    insert dbo.MES_Customer(CustomerID,CustomerName) values(newid(),'OnlyB')`)
  const mapping=`create table #CustomerMap(CustomerID uniqueidentifier primary key,TenantId int not null);
    create table #Targets(TenantId int primary key,DbName sysname unique not null);
    insert #Targets values(1,'${a.db}'),(2,'${b.db}');
    insert #CustomerMap select CustomerID,case when CustomerName='OnlyA' then 1 else 2 end from dbo.MES_Customer;`
  const copy=script('customer-copy')
  assert.throws(()=>sql(name,mapping+'delete #CustomerMap where TenantId=2;'+copy),e=>e.stdout.includes('Missing or orphan mapping'))
  assert.equal(sql(b.db,'select count(*) from MES_Customer'),'0')
  sql(name,mapping+copy)
  sql(name,mapping+copy)
  assert.equal(sql(name,'select count(*) from MES_Customer'),'2')
  assert.equal(sql(a.db,'select CustomerName from MES_Customer'),'OnlyA')
  assert.equal(sql(b.db,'select CustomerName from MES_Customer'),'OnlyB')
  console.log('Mapping rejection and repeatable customer migration OK')
  // Restore the synthetic tenants after the revocation tests.
  sql(name,`UPDATE Sys_Tenant SET Status='ACTIVE' WHERE TenantId=2;
    UPDATE Sys_TenantMembership SET Status='ACTIVE' WHERE TenantId=1 AND UserId=6;
    UPDATE Sys_TenantModule SET Enabled=1 WHERE TenantId=1;
    UPDATE Sys_ModuleTemplate SET Definition='{"columns":[{"field":"CustomerName","label":"Customer"}]}' WHERE Version=1`)
  await a.call(manage,6,{operation:'customize',entity:'MES_Customer',version:1,
    json:'{"fields":{"CustomerName":{"label":"A custom"}}}'},204)
  assert.match(await read(a),/OnlyA/)
  assert.doesNotMatch(await read(a),/OnlyB/)
  assert.match(await read(b),/OnlyB/)
  assert.doesNotMatch(await read(b),/OnlyA/)
  const branch=id=>({'X-Branch-Id':String(id)})
  assert.equal((await a.call(context,6,null,200,branch(1))).ctx.branchId,1)
  await a.call(customer+'GetPageData',6,page,403,branch(2))
  const member=(await a.call(context)).ctx.membershipId
  for(const enabled of [true,false]){
    await a.call(manage,2,{operation:'assignBranch',member,branch:2,enabled},204)
    await a.call(customer+'GetPageData',6,page,enabled?200:403,branch(2))
  }
  for(const route of ['menu/getTreeMenu','FormDesignOptions/GetPageData','Sys_WorkFlow/GetPageData',
    'Sys_QuartzOptions/run','Sys_QuartzOptions/start','builder/createVuePage','MES_Customer/Export'])
    await a.call(route,6,{},403)
  const form=new FormData()
  form.append('fileInput',new Blob(['CustomerName\nDummy']), 'dummy.csv')
  const auth={Authorization:'Bearer '+a.tokens[6]}
  assert.equal((await fetch(a.url+'/api/MES_Customer/Import',{method:'POST',headers:auth,body:form})).status,403)
  assert.equal(sql(a.db,'select count(*) from MES_Customer'),'1')
  assert.equal((await fetch(a.url+'/message/negotiate?negotiateVersion=1',{method:'POST',headers:auth})).status,403)
  console.log('Post-migration reads, A1/A2 permission changes and disabled integrations OK')
  if(process.env.VOL_BROWSER_TEST) await (await import('./browser.mjs')).run(a,b)
} finally {
  for(const server of servers) server.kill()
  // Databases retained for inspection. Never drop an existing catalog.
}
