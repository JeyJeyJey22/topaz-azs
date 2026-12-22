import assert from 'node:assert/strict'
import {chromium} from 'playwright-core'
import fs from 'node:fs'

const [url,login,password]=fs.readFileSync(process.argv[2],'utf8').trim().split('\n')
const local=url==='http://127.0.0.1:8782'
assert.ok(local||url==='https://azs.solo-gsm.ru')
const browser=await chromium.launch({channel:'chrome',headless:true})
try{
 const page=await browser.newPage({viewport:{width:1440,height:950}})
 const errors=[]
 page.on('pageerror',e=>errors.push(e.message))
 page.setDefaultTimeout(18000)
 await page.goto(url)
 await page.waitForSelector('input[name=user]')
 await page.locator('.loginbox img[alt=Соло]').evaluate(img=>img.decode())
 assert.equal(await page.title(),'Соло · Управление АЗС')
 await page.evaluate(()=>document.fonts.ready)
 if(local)await page.locator('.loginbox').screenshot({path:'/tmp/solo-login.png'})
 await page.fill('input[name=user]',login)
 await page.fill('input[name=password]',password)
 await page.click('form button')
 await page.waitForSelector('.tank-gauge')
 const logo=page.locator('header img[alt=Соло]')
 await logo.evaluate(img=>img.decode())
 for(const width of [1440,1120,1024,820,768,600,390,320]){
  await page.setViewportSize({width,height:960})
  await page.evaluate(()=>document.fonts.ready)
  const state=await page.evaluate(()=>{
   const el=s=>document.querySelector(s)
   const box=s=>el(s).getBoundingClientRect()
   return {
    width:document.body.scrollWidth,
    intact:el('header img').naturalWidth===2172&&Math.abs(box('header img').width/box('header img').height-3)<.03,
    spaced:box('header .brand').right<=box('header .station').left&&box('header .station').right<=box('.refresh').left+1,
    visible:box('header img').width>=85&&box('header img').left>=0&&box('header img').bottom<=box('header').bottom,
    active:getComputedStyle(el('nav button.active')).color,
    fuel:getComputedStyle(el('.barrel')).color
   }
  })
  assert.ok(state.width<=width&&state.intact&&state.spaced&&state.visible,JSON.stringify({width,state}))
  assert.equal(state.active,'rgb(180, 41, 6)')
  assert.ok(['rgb(252, 125, 1)','rgb(214, 16, 2)','rgb(251, 207, 0)'].includes(state.fuel),state.fuel)
  if(local&&[1440,390,320].includes(width))await page.screenshot({path:'/tmp/solo-'+width+'.png',animations:'disabled'})
 }
 await page.click('button.burger')
 await page.waitForSelector('aside.visible')
 await page.click('nav button:has-text("Топливо")')
 await page.waitForSelector('.refuels')
 await page.click('header button.station')
 await page.waitForSelector('.site-list')
 await page.click('dialog button[aria-label="Закрыть"]')
 await page.setViewportSize({width:1366,height:850})
 await page.click('[aria-label="Выйти"]')
 await page.waitForSelector('input[name=user]')
 assert.deepEqual(errors,[])
 console.log('OK logo, sign-in, header, navigation and fuel palette at 8 widths')
}finally{await browser.close()}
