import {chromium} from 'playwright-core'
import fs from 'node:fs'
import assert from 'node:assert/strict'
import {randomUUID} from 'node:crypto'
const [url,login,password]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const fixture=process.argv.includes('--fixture')
if(fixture)assert.equal(url,'http://127.0.0.1:8785')
const browser=await chromium.launch({channel:'chrome',headless:true})
const errors=[]
async function signin(login,password){
 const p=await browser.newPage({viewport:{width:1366,height:900}})
 p.setDefaultTimeout(7500)
 p.on('pageerror',e=>errors.push(e.message))
 await p.goto(url+'/#staff')
 await p.fill('[name=user]',login)
 await p.fill('[name=password]',password)
 await p.click('form button')
 await p.waitForSelector('main h1')
 return p
}
try{
 const p=await signin(login,password)
 await p.waitForSelector('.staff-row')
 if(fixture)await p.screenshot({path:'/tmp/azs-staff.png'})
 await p.getByText('Роли и права',{exact:true}).click()
 assert.ok(await p.locator('.role-row').count()>=4)
 if(fixture)await p.screenshot({path:'/tmp/azs-staff-roles.png'})
 for(const w of [390,320,1366]){
  await p.setViewportSize({width:w,height:850})
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'roles width '+w)
 }
 if(fixture){
  const suffix=randomUUID().slice(0,6),role='Продажи '+suffix,username='e'+suffix,pass=randomUUID()
  await p.getByText('Новая роль',{exact:true}).click()
  await p.fill('dialog [name=name]',role)
  await p.getByText('Каталог, склад и продажи магазина',{exact:true}).click()
  await p.click('dialog button.primary')
  await p.getByText(role,{exact:true}).waitFor()
  await p.click('.tabs button:first-child')
  await p.getByText('Добавить сотрудника',{exact:true}).click()
  await p.fill('dialog [name=name]','Тестовый сотрудник')
  await p.fill('dialog [name=login]',username)
  await p.locator('dialog select').selectOption({label:role})
  await p.getByText('Остатки, приходы и списания вручную',{exact:true}).click()
  await p.screenshot({path:'/tmp/azs-employee.png'})
  await p.fill('dialog [name=password]',pass)
  await p.click('dialog button.primary')
  await p.getByText(username,{exact:true}).waitFor()
  const e=await signin(username,pass)
  await e.waitForSelector('.shop-tools')
  assert.deepEqual(await e.locator('nav button').allInnerTexts(),['Магазин'])
  assert.equal(await e.getByText('Цена и коды',{exact:true}).count(),0)
  assert.equal(await e.getByText('Приходы',{exact:true}).count(),0)
  await e.getByText('Склад',{exact:true}).first().click()
  assert.equal(await e.getByText('Движение',{exact:true}).count(),1)
  await p.locator('.staff-row').filter({hasText:username}).getByText('Изменить').click()
  await p.uncheck('input[name=enabled]')
  await p.click('dialog button.primary')
  await p.locator('.staff-row').filter({hasText:username}).getByText('Заблокирован').waitFor()
  await e.click('button.refresh')
  await e.waitForSelector('input[name=user]')
 }
 await p.click('nav button:has-text("Магазин")')
 await p.getByText('Приходы',{exact:true}).click()
 await p.getByText('Приходы от поставщиков',{exact:true}).waitFor()
 await p.click('nav button:has-text("Настройки")')
 await p.getByText('Запись в ТОПАЗ',{exact:true}).waitFor()
 await p.click('[aria-label="Выйти"]')
 assert.deepEqual(errors,[])
 console.log('Staff UI, mobile widths, bills, station settings OK')
}finally{await browser.close()}
