// Run after tests/receive.py on the isolated test cabinet.
import assert from 'node:assert/strict'
import {chromium} from 'playwright-core'
import fs from 'node:fs'
import path from 'node:path'

const [url,login,password]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
assert.equal(url,'http://127.0.0.1:8785')
assert.ok(process.argv.includes('--fixture'))
const dir=path.dirname(process.argv[2])
const browser=await chromium.launch({channel:'chrome',headless:true})
try{
 const p=await browser.newPage({viewport:{width:1366,height:900}})
 const errors=[]
 p.on('pageerror',e=>errors.push(e.message))
 p.setDefaultTimeout(7500)
 await p.goto(url+'/?receive=1#shop')
 await p.fill('input[name=user]',login)
 await p.fill('input[name=password]',password)
 await p.click('form button')
 await p.waitForSelector('.bills')
 const sites=(await (await p.request.get(url+'/api/dashboard')).json()).sites
 const site=sites.filter(x=>x.name.startsWith('Приёмка ')).at(-1)
 await p.goto(url+'/?station='+site.id+'&receive=1#shop')
 const button=name=>p.getByRole('button',{name,exact:true})
 await button('Новые товары для 1С').click()
 await p.waitForSelector('.onec tbody')
 assert.equal(await p.locator('.onec tbody tr').count(),2)
 await button('Закрыть').click()
 const doc=p.locator('.bills details').filter({hasText:'№ 48 от'})
 await doc.locator('summary').click()
 await doc.getByText('Выгрузить для 1С').click()
 await p.waitForSelector('.onec tbody')
 for(const width of [1366,800,390,320]){
  await p.setViewportSize({width,height:900})
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth&&document.querySelector('dialog').scrollWidth<=document.querySelector('dialog').clientWidth+1),'width '+width)
 }
 await p.setViewportSize({width:1366,height:900})
 await p.screenshot({path:path.join(dir,'preview.png')})
 p.on('dialog',d=>d.accept())
 for(const [label,name] of [['Номенклатура','products'],['Строки прихода','lines']]){
  const download=p.waitForEvent('download')
  await button(label+'.xlsx').click()
  const file=await download
  assert.ok(file.suggestedFilename().endsWith(name+'.xlsx'))
  await file.saveAs(path.join(dir,name+'.xlsx'))
 }
 await p.waitForSelector('.onec .note')
 assert.deepEqual(errors,[])
 console.log('OK cards, document, mobile layout, Excel downloads and repeat warning')
}finally{await browser.close()}
