import assert from 'node:assert/strict'
import {createRequire} from 'node:module'
import {resolve,sep} from 'node:path'
import {existsSync} from 'node:fs'

// Two isolated origins, built Vue assets, real local APIs. Fixture sessions replace password login.
export async function run(a,b){
  const {chromium}=createRequire(import.meta.url)('playwright-core')
  const browser=await chromium.launch({channel:'msedge',headless:true})
  try {
    const page=await browser.newPage()
    page.setDefaultTimeout(6000)
    const root=resolve('vol.web/dist')
    const origins={'https://a.example.test':a,'https://b.example.test':b}
    page.on('pageerror',err=>console.error(err.message.slice(0,160)))
    await page.route('**/*',async route=>{
      const request=route.request()
      const url=new URL(request.url())
      const server=origins[url.origin]
      if(!server) return route.abort()
      if(url.pathname.startsWith('/api/')){
        const response=await route.fetch({url:server.url+url.pathname+url.search,maxRedirects:0})
        return route.fulfill({response})
      }
      const path=resolve(root,url.pathname==='/'?'index.html':url.pathname.slice(1))
      if(!path.startsWith(root+sep)||!existsSync(path)) return route.abort()
      return route.fulfill({path})
    })
    await page.addInitScript(tokens=>{
      if(location.hash==='#/tenant' && tokens[location.origin])
        localStorage.setItem('user',JSON.stringify({token:tokens[location.origin]}))
      if(location.hostname==='b.example.test'){
        window.leaked=false
        new MutationObserver(()=>{if(/OnlyA|A custom/.test(document.body?.innerText)) window.leaked=true})
          .observe(document,{childList:true,subtree:true,characterData:true})
      }
    },{'https://a.example.test':a.tokens[6],'https://b.example.test':b.tokens[6]})
    const check=async (name,role,record,label)=>{
      await page.locator('header h2').getByText(name,{exact:true}).waitFor()
      await page.locator('header').getByText(role,{exact:true}).waitFor()
      await page.getByRole('tab',{name:'Module',exact:true}).click()
      await page.getByRole('button',{name:'Xem',exact:true}).click()
      await page.getByText(record,{exact:true}).first().waitFor()
      await page.getByText(label,{exact:true}).first().waitFor()
    }
    await page.goto('https://a.example.test/#/tenant')
    await check('Tenant A','ADMIN','OnlyA','A custom')
    await page.locator('header .el-select').click()
    await page.locator('.el-select-dropdown__item').filter({hasText:'Tenant B'}).first().click()
    await page.waitForURL('https://b.example.test/#/login')
    assert.equal(await page.evaluate(()=>localStorage.getItem('user')),null)
    await page.goto('https://b.example.test/?session=fixture#/tenant')
    console.log('B context status', (await page.locator('body').innerText()).slice(0,100))
    await check('Tenant B','VIEWER','OnlyB','Customer')
    assert.equal(await page.evaluate(()=>window.leaked),false)
    assert.equal(await page.getByRole('tab',{name:'Thành viên'}).count(),0)
    console.log('Edge tenant A to B, roles, grid and override isolation OK')
  } finally { await browser.close() }
}
