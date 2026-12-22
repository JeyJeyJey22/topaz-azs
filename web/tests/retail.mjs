import {chromium} from 'playwright-core'
import fs from 'node:fs'
import assert from 'node:assert/strict'
const [url,login,password]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
assert.equal(url,'http://127.0.0.1:8785')
assert.ok(process.argv.includes('--fixture'))
const browser=await chromium.launch({channel:'chrome',headless:true})
try{
 const p=await browser.newPage()
 const errors=[]
 p.on('pageerror',e=>errors.push(e.message))
 p.on('dialog',d=>d.accept())
 p.setDefaultTimeout(9500)
 await p.goto(url+'/#settings')
 await p.fill('input[name=user]',login)
 await p.fill('input[name=password]',password)
 await p.click('form button')
 const box=p.locator('.retail-sync')
 const press=name=>box.getByRole('button',{name,exact:true}).click()
 await press('Выпустить тестовый ключ')
 assert.equal((await box.getByLabel('Ключ 1С').inputValue()).length,64)
 for(const width of [1440,390,320]){
  await p.setViewportSize({width,height:900})
  assert.ok(await box.evaluate(e=>e.scrollWidth<=e.clientWidth+1&&document.body.scrollWidth<=window.innerWidth),'width '+width)
 }
 await press('Рабочая база')
 await box.getByText('Выпустить рабочий ключ').waitFor()
 assert.equal(await box.locator('input').count(),0)
 await press('Тестовая копия')
 await press('Отозвать ключ')
 await box.getByText('Выпустить тестовый ключ').waitFor()
 assert.deepEqual(errors,[])
 console.log('OK test token, revocation, scope separation and mobile settings')
}finally{await browser.close()}
