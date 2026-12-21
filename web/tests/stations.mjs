import {chromium} from 'playwright-core'
import fs from 'node:fs'
import assert from 'node:assert/strict'
import {randomUUID} from 'node:crypto'
const [url,login,password]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const fixture=process.argv.includes('--fixture')
if(fixture)assert.equal(url,'http://127.0.0.1:8785')
const browser=await chromium.launch({channel:'chrome',headless:true})
const errors=[]
try{
 const p=await browser.newPage({viewport:{width:1366,height:850}})
 p.setDefaultTimeout(9500)
 p.on('pageerror',e=>errors.push(e.message))
 await p.goto(url+'/#audit')
 await p.fill('[name=user]',login)
 await p.fill('[name=password]',password)
 await p.click('form button')
 await p.waitForSelector('.audit-entry, .audit .empty:not(:has-text("Загрузка"))')
 await p.getByRole('heading',{name:'Журнал действий'}).waitFor()
 const first=await p.locator('.station span').innerText()
 if(fixture){
  await p.fill('.audit-search input','БЕНЗИН')
  await p.waitForSelector('.audit [aria-busy=false] .audit-entry:has-text("Бензин")')
  await p.locator('.audit-entry summary').filter({hasText:'Бензин'}).first().click()
  await p.getByText('22,00 ₽',{exact:true}).first().waitFor()
 }
 for(const width of [1366,390,320]){
  await p.setViewportSize({width,height:820})
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'audit width '+width)
  await p.evaluate(()=>window.scrollTo(0,0))
  if(fixture)await p.screenshot({animations:'disabled',path:'/tmp/azs-journal-'+width+'.png'})
 }
 await p.click('.station')
 await p.locator('dialog').getByText('Добавить АЗС').click()
 await p.waitForSelector('dialog [name=name]')
 if(fixture){
  const name='Запад '+randomUUID().slice(0,6)
  await p.fill('dialog [name=name]',name)
  await p.click('dialog button.primary')
  await p.locator('.station span').getByText(name).waitFor()
  await p.getByText('Мои АЗС').waitFor()
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'settings width')
  await p.click('.station')
  await p.locator('dialog').getByText(first,{exact:true}).click()
  await p.locator('.station span').getByText(first,{exact:true}).waitFor()
 }else await p.click('dialog [aria-label="Закрыть"]')
 await p.setViewportSize({width:1366,height:850})
 await p.click('nav button:has-text("Сотрудники")')
 await p.getByText('Добавить сотрудника',{exact:true}).click()
 await p.waitForSelector('input[name=station]')
 assert.equal(await p.locator('input[name=station]:checked').count(),1)
 await p.getByText('Все изменения на доступных АЗС, включая суммы и цены',{exact:true}).waitFor()
 await p.click('dialog [aria-label="Закрыть"]')
 await p.click('[aria-label="Выйти"]')
 await p.waitForSelector('input[name=user]')
 assert.deepEqual(errors,[])
 console.log('OK journal, station selector, permissions and mobile layouts')
}finally{await browser.close()}
