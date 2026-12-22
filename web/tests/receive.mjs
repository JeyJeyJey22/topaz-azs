import assert from 'node:assert/strict'
import {chromium} from 'playwright-core'
import fs from 'node:fs'

const [url,login,password]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const fixture=process.argv.includes('--fixture')
if(fixture)assert.equal(url,'http://127.0.0.1:8785')
const browser=await chromium.launch({channel:'chrome',headless:true})
const errors=[]
try{
 const p=await browser.newPage({viewport:{width:1366,height:900}})
 p.setDefaultTimeout(7500)
 p.on('pageerror',e=>errors.push(e.message))
 await p.goto(url+'/#shop')
 await p.fill('input[name=user]',login)
 await p.fill('input[name=password]',password)
 await p.click('form button')
 await p.getByText('Приходы',{exact:true}).click()
 await p.getByRole('button',{name:'Накладная',exact:true}).click()
 const scan=async value=>{
   await p.fill('.receipt-scan input',value)
   await p.press('.receipt-scan input','Enter')
 }
 await p.waitForSelector('.receipt-scan')
 if(fixture){
  await scan('00013')
  assert.match(await p.locator('.receipt-scan small').innerText(),/нескольким/)
  await scan('01234')
  await scan('00012')
  assert.equal(await p.locator('fieldset').count(),1)
  assert.match(await p.locator('fieldset input').first().inputValue(),/Вода/)
  assert.equal(await p.getByLabel('Количество',{exact:true}).inputValue(),'2')
  const code='001'+Date.now()
  await scan(code)
  assert.equal(await p.locator('dialog input[name=barcode]').inputValue(),code)
  await p.fill('dialog input[name=name]','Новая вода')
  await p.selectOption('dialog select[name=template]','500')
  await p.selectOption('dialog select[name=priceType]','1')
  await p.fill('dialog input[name=price]','12,99')
  await p.click('dialog button.primary')
  await p.waitForSelector('fieldset:nth-of-type(2)')
  await scan(code)
  assert.equal(await p.locator('fieldset').count(),2)
  assert.equal(await p.getByLabel('Количество',{exact:true}).last().inputValue(),'2')
 }
 if(fixture){
  const fill=(label,value)=>p.getByLabel(label,{exact:true}).fill(value)
  await fill('Номер накладной',String(Math.floor(1e8*Math.random())))
  await fill('Поставщик','Тест')
  await fill('Код поставщика','123')
  await fill('Код склада','2')
  await fill('Код вида цены','1')
  for(const field of await p.getByLabel('Цена закупки, ₽',{exact:true}).all())await field.fill('12.52')
 }
 for(const width of [1366,800,390,320]){
  await p.setViewportSize({width,height:900})
  assert.ok(await p.evaluate(()=>document.body.scrollWidth<=window.innerWidth),'width '+width)
 }
 await p.setViewportSize({width:1366,height:900})
 if(fixture){
  await p.getByText('Сохранить накладную',{exact:true}).click()
  await p.waitForSelector('.bills details')
  assert.match(await p.locator('.bills details').first().innerText(),/50,08/)
 }
 await p.click('[aria-label="Выйти"]')
 await p.waitForSelector('input[name=user]')
 assert.deepEqual(errors,[])
 console.log('OK receipt layout'+(fixture?', known and ambiguous barcode, new product, repeat quantity':''))
}finally{await browser.close()}
