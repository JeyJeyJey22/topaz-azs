import {chromium} from 'playwright-core'
import fs from 'node:fs'
const [url,user,pw]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const br=await chromium.launch({channel:'chrome',headless:true})
try{
const p=await br.newPage({viewport:{width:1440,height:940}})
p.on('pageerror',e=>console.log(e.message))
p.on('response',r=>{if(r.status()>=400&&r.status()!=401)console.log(r.url(),r.status())})
await p.goto(url)
await p.fill('[name=user]',user)
await p.fill('[name=password]',pw)
await p.click('form button')
await p.waitForSelector('.metric',{timeout:8000})
await p.evaluate(()=>document.fonts.ready)
for (const w of [1440,1024,820,768,390,320]){
 await p.setViewportSize({width:w,height:w===1440?1000:870})
 await p.waitForTimeout(300)
 console.log(w, await p.evaluate(()=>document.body.scrollWidth),await p.locator('.metric strong').allTextContents())
 if([1440,390,320].includes(w))await p.screenshot({path:'/tmp/topaz-web-'+w+'.png',fullPage:true})
}
await p.setViewportSize({width:1366,height:840})
for(const route of ['partners','shop','shifts','fuel','settings']){
 await p.click('nav button:has-text("'+({partners:'Контрагенты',shop:'Магазин',shifts:'Смены',fuel:'Топливо',settings:'Настройки'})[route]+'")')
 await p.waitForTimeout(200)
 console.log(await p.locator('h1').innerText())
 if(route==='partners')await p.getByText('На проверке',{exact:true}).click()
 if(route==='shop')await p.getByText('Документы ТОПАЗа',{exact:true}).click()
 if(route==='shifts')await p.getByRole('button',{name:'Открыть смену 250'}).click()
}
await p.click('[aria-label="Выйти"]')
await p.waitForSelector('form')
}finally{await br.close()}
