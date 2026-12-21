import {chromium} from 'playwright-core'
import fs from 'node:fs'
import assert from 'node:assert/strict'
const [url,user,pw]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const br=await chromium.launch({channel:'chrome',headless:true})
try {
 const p=await br.newPage({viewport:{width:1366,height:840}})
 const errors=[]
 p.on('pageerror',e=>errors.push(e.message))
 await p.goto(url+'/#shop')
 await p.fill('[name=user]',user)
 await p.fill('[name=password]',pw)
 await p.click('form button')
 await p.waitForSelector('.shop-tools',{timeout:8000})
 if(process.argv.includes('--fixture')){
  await p.selectOption('[aria-label="Вид цены"]','1')
  await p.fill('[aria-label="Поиск"]','01234')
  const rows=p.locator('.shop-data tbody tr')
  assert.equal(await rows.count(),1)
  assert.match(await rows.innerText(),/50,05/)
  assert.doesNotMatch(await rows.innerText(),/85,50/)
  await p.click('.tabs button:has-text("Склад")')
  await p.selectOption('[aria-label="Склад"]','2')
  assert.equal(await rows.count(),1)
  assert.match(await rows.innerText(),/-1,375/)
  assert.match(await rows.innerText(),/4,000/)
  await p.click('button:has-text("Движение")')
  assert.match(await p.locator('dialog').innerText(),/Сок/)
  await p.keyboard.press('Escape')
 }
 for(const w of [1366,390,320]){
  await p.setViewportSize({width:w,height:820})
  await p.waitForTimeout(180)
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'width '+w)
  if(process.argv.includes('--fixture'))await p.screenshot({path:'/tmp/topaz-autoshop-'+w+'.png'})
 }
 assert.deepEqual(errors,[])
 console.log('Shop UI ok, desktop and mobile')
 await p.setViewportSize({width:1366,height:840})
 await p.click('[aria-label="Выйти"]')
}finally{await br.close()}
