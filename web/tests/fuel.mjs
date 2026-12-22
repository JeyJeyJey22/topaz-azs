import assert from 'node:assert/strict'
import {levels,refuels,totals} from '../src/fuel-data.mjs'
import {chromium} from 'playwright-core'
import fs from 'node:fs'

const sample={id:237,number:1,fuel:'Аи95',start:7000.01,received:640.04,pumped:110.05,inDuct:20,outDuct:25,loss:35,surplus:10,measured:null}
const [half]=levels(1,[sample])
assert.equal(half.balance,750000)
assert.equal(half.fraction,.5)
assert.equal(levels(2,[sample])[0].fraction,null)
assert.equal(levels(1,[{...sample,number:6}])[0].fraction,null)
const orders=[
 {at:'2026-12-22T09:10:11',number:1,status:0,volume:12.81,ordered:13,amount:1023.52,tankId:237,modeName:'Без чека'},
 {at:'2026-12-22T10:08:26',number:2,status:0,volume:14.3,ordered:15,amount:999.57,tankId:238,modeName:'Картой'},
 {at:'2026-12-22T11:05:04',number:3,status:0,volume:0,amount:0,tankId:238,modeName:'Картой'},
 {at:'2026-12-22T11:11:44',number:4,status:1,volume:31,amount:900,tankId:238,modeName:'Наличные'}
]
assert.deepEqual(refuels(orders).map(o=>o.number),[2,1])
assert.deepEqual(totals(refuels(orders)),{volume:2711,amount:202309})
console.log('OK balances, capacity, order status, dispensed litres and kopecks')
if(!process.argv[2])process.exit(0)
const [url,user,pw]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const fixture=process.argv.includes('--fixture')
if(fixture)assert.equal(url,'http://127.0.0.1:8782')
const browser=await chromium.launch({channel:'chrome',headless:true})
const errors=[]
try{
 const p=await browser.newPage({viewport:{width:1440,height:940}})
 p.setDefaultTimeout(16000)
 p.on('pageerror',e=>errors.push(e.message))
 if(fixture){
  const tanks=[sample,...[8628.72,9232.25,7398.79,13703.46].map((start,i)=>({...sample,start,id:238+i,number:i+2,
   fuel:i===2?'ДТ':'Аи92',received:0,pumped:0,inDuct:0,outDuct:0,loss:0,surplus:0}))]
  const fuel=orders.concat(Array.from({length:21},(_,i)=>({...orders[0],at:'2026-12-21T17:10:'+String(59-i),
   number:25-i,tankId:239+i%3,modeName:i%2?'Наличные':'Ведомость'})))
  await p.route('**/api/dashboard',async route=>{
   const response=await route.fetch(),db=await response.json()
   if(!response.ok())return route.fulfill({response})
   const shift={...db.shifts[0],id:777,number:777,revision:1,tanks,received:'2026-12-22T05:10:00Z',start:'2026-12-22T08:00:00',end:null}
   db.shifts.unshift(shift)
   await route.fulfill({response,json:db})
  })
  await p.route('**/api/shifts/777',route=>route.fulfill({json:{data:{fuel}}}))
 }
 await p.goto(url+'/#fuel')
 await p.fill('[name=user]',user)
 await p.fill('[name=password]',pw)
 await p.click('form button')
 await p.waitForSelector('.tank-gauge')
 await p.waitForSelector('.refuel-table,.refuels .empty:not(:has-text("Загрузка"))')
 await p.evaluate(()=>document.fonts.ready)
 assert.equal(await p.locator('.tank-gauge').count(),5)
 assert.equal(await p.locator('.tank-value small').first().innerText().then(s=>s.replace(/\s/g,'')),'из15000л')
 console.log('Gauges and history',await p.locator('.tank-pct').allInnerTexts(),await p.locator('.refuel-table tbody tr').count())
 for(const width of [1440,1024,820,768,390,320]){
  await p.setViewportSize({width,height:960})
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'overflow '+width)
  if(width>=768)assert.equal(await p.locator('.tank-gauge').evaluateAll(nodes=>new Set(nodes.map(n=>n.offsetTop)).size),1)
  if(fixture&&[1440,390,768,320].includes(width))await p.screenshot({path:'/tmp/topaz-fuel-'+width+'.png',animations:'disabled'})
 }
 if(fixture){
  const rows=p.locator('.refuel-table tbody tr')
  assert.equal(await rows.count(),20)
  assert.match(await rows.first().innerText(),/10:08:26/)
  await p.click('[aria-label="Следующие заправки"]')
  assert.equal(await rows.count(),3)
  await p.locator('.tank-gauge').first().click()
  assert.equal(await rows.count(),1)
  assert.match(await rows.first().innerText(),/12,81/)
  assert.match(await rows.first().innerText(),/Без чека/)
  await p.selectOption('[aria-label="Тип оплаты"]',{label:'Ведомость'})
  assert.equal(await rows.count(),0)
  await p.locator('.tank-gauge').first().click()
  assert.equal(await rows.count(),11)
  await p.selectOption('[aria-label="Тип оплаты"]',{label:'Картой'})
  assert.match(await p.locator('.refuel-sum').innerText(),/999,57/)
  await p.click('.tank-footer summary')
  assert.equal(await p.locator('.tank-footer tbody tr').count(),5)
  await p.click('[aria-label="Предыдущая смена"]')
  await p.getByText('В сводке этой смены нет отдельных заправок.').waitFor()
  assert.equal(await rows.count(),0)
 }
 await p.setViewportSize({width:1366,height:840})
 await p.click('nav button:has-text("Обзор")')
 await p.waitForSelector('.fuel-levels')
 await p.click('.tank-footer .link')
 await p.waitForSelector('.refuels')
 await p.click('[aria-label="Выйти"]')
 await p.waitForSelector('input[name=user]')
 assert.deepEqual(errors,[])
 console.log('OK fuel overview, history, widths and navigation')
}finally{await browser.close()}
