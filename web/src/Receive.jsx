import React,{useState} from 'react'
import {ScanBarcode} from 'lucide-react'
import './receive.css'

export function NewProduct({c,api,Dialog,code='',close,created}){
 const {db}=c,cat=db.catalog
 const templates=(cat?.items||[]).filter(i=>!i.service&&!i.restricted&&i.item>0).sort((a,b)=>a.name.localeCompare(b.name,'ru'))
 const types=Object.entries(cat?.prices||{})
 const [source,pick]=useState(''),[busy,lock]=useState(false),[error,fail]=useState('')
 const selected=templates.find(i=>String(i.item)===source)
 async function save(e){
  e.preventDefault()
  if(busy)return
  const values=Object.fromEntries(new FormData(e.target))
  lock(true);fail('')
  try{
   const row=await api('/api/intake',{...values,price:Math.round(100*Number(values.price.replace(',','.'))),auto:!!db.site.outbound})
   close();created?.(row);await c.reload()
  }catch(e){fail(e.message);lock(false)}
 }
 return <Dialog title="Новый товар" close={()=>{if(!busy)close()}}>
  <form className="retail" onSubmit={save}>
   <label>Штрихкод<input name="barcode" defaultValue={code} readOnly={!!code} required autoFocus={!code} maxLength={40} autoComplete="off"
    onKeyDown={e=>{if(e.key==='Enter'){e.preventDefault();e.currentTarget.form.elements.namedItem('name').focus()}}}/></label>
   <label>Название товара<input name="name" required maxLength={128} autoFocus={!!code}/></label>
   <label>Образец из ТОПАЗа<select required name="template" value={source} onChange={e=>pick(e.target.value)}>
    <option value="">Выберите похожий товар</option>
    {templates.map(t=><option key={t.item} value={t.item}>{t.name} · № {t.item}</option>)}
   </select></label>
   <div className="retail-info">{selected?[selected.group,selected.unit,'ID НДС '+(selected.ndsId??'—')].filter(Boolean).join(' · '):'От образца возьмём группу, единицу, налоги и кассовый отдел. Подходит для обычных товаров без маркировки.'}</div>
   <label>Вид цены продажи<select name="priceType" required defaultValue={types.length===1?types[0][0]:''}>
    <option value="">Выберите вид цены</option>{types.map(([k,v])=><option key={k} value={k}>{v}</option>)}
   </select></label>
   <label>Цена продажи, ₽<input name="price" inputMode="decimal" pattern="[0-9]+([.,][0-9]{1,2})?" required/></label>
   <div className="retail-info">Карточка сохранится отдельно от накладной{db.site.outbound?' и сразу отправится в ТОПАЗ':' в кабинете. Запись в ТОПАЗ отключена'}.</div>
   {error&&<p role="alert">{error}</p>}
   <button className="primary" disabled={busy}>{created?'Создать и добавить в накладную':'Создать товар'}</button>
  </form>
 </Dialog>
}

export function PendingProducts({c,api,Panel,DataTable,match,rub}){
 const [error,fail]=useState(''),[busy,lock]=useState(false)
 const rows=c.db.pending.filter(match)
 async function send(i){
  lock(true);fail('')
  try{await api('/api/intake/'+(-i.item)+'/send',{});await c.reload()}catch(e){fail(e.message)}finally{lock(false)}
 }
 return rows.length?<Panel title="Новые товары до сверки с ТОПАЗом">
  <DataTable heads={['Товар','Код','Штрихкод','Цена','Обмен']} rows={rows.map(i=>[i.name,i.ext,i.barcode,rub(i.price),
   !i.delivery&&c.editItems&&c.db.site.outbound?<button className="link" disabled={busy} onClick={()=>send(i)}>Отправить в ТОПАЗ</button>:
    ({queued:'В очереди',sending:'Передано',done:'Ждём каталог',failed:'Ошибка · см. Настройки'})[i.delivery]||'В кабинете'])}/>
  {error&&<p role="alert">{error}</p>}
 </Panel>:null
}

export function ScanBar({lookup,input,notice}){
 const [code,edit]=useState('')
 function scan(){
  if(!code.trim())return
  lookup(code.trim());edit('');input.current.focus()
 }
 return <div className="receipt-scan">
   <label>Штрихкод товара<input autoFocus autoComplete="off" ref={input} value={code} onChange={e=>edit(e.target.value)}
    placeholder="Сканируйте или введите код и нажмите Enter" onKeyDown={e=>{if(e.key==='Enter'){e.preventDefault();scan()}}}/></label>
   <button type="button" className="outlined" disabled={!code.trim()} onClick={scan}><ScanBarcode/>Найти</button>
   <small role="status">{notice||'Каждое повторное сканирование добавляет одну единицу.'}</small>
 </div>
}
