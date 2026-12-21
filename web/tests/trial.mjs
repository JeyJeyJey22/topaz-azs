import {chromium} from 'playwright-core'
import fs from 'node:fs'
import assert from 'node:assert/strict'
const [url,user,pw]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const br=await chromium.launch({channel:'chrome',headless:true})
try {
 const p=await br.newPage({viewport:{width:1366,height:840}})
 const errors=[]
 p.on('pageerror',e=>errors.push(e.message))
 await p.goto(url+'/#settings')
 await p.fill('[name=user]',user)
 await p.fill('[name=password]',pw)
 await p.click('form button')
 await p.getByText('Тестовая отправка',{exact:true}).waitFor({timeout:8000})
 if(process.argv[3] && url==='http://127.0.0.1:8784'){
  await p.getByText('Получить код',{exact:true}).click()
  const code=await p.locator('.trial-code code').innerText({timeout:5000})
  assert.equal(code.length,20)
  const response=await p.request.put(url+'/v1/catalog-trial',{data:JSON.parse(fs.readFileSync(process.argv[3])),headers:{Authorization:'Bearer '+code}})
  assert.equal(response.status(),200)
  await p.getByText('Пакет принят',{exact:true}).waitFor({timeout:9000})
  assert.equal(await p.locator('.trial-code').count(),0)
  assert.equal(await p.locator('.trial-report b').first().innerText(),'3')
 }
 for(const w of [1366,390,320]){
  await p.setViewportSize({width:w,height:820})
  await p.waitForTimeout(150)
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'width '+w)
 }
 assert.deepEqual(errors,[])
 console.log('Trial UI ok, desktop and mobile')
 await p.setViewportSize({width:1366,height:840})
 await p.click('[aria-label="Выйти"]')
}finally{await br.close()}
