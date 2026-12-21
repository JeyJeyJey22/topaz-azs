import React,{useEffect,useState} from 'react'
import {Plus,Download} from 'lucide-react'

const blank=()=>({name:'',item:'',unit:'',nds:'',qty:'1',factor:'1',price:'',total:''})
const money=n=>Number(n).toLocaleString('ru-RU',{style:'currency',currency:'RUB'})
const decimal=s=>s.trim().replace(',','.')
function amount(line){
 const q=decimal(line.qty), p=decimal(line.price)
 if(!/^\d{1,7}(\.\d{1,3})?$/.test(q)||!/^\d{1,7}(\.\d{1,2})?$/.test(p))return ''
 const cents=(BigInt(Math.round(Number(q)*1000))*BigInt(Math.round(Number(p)*100))+500n)/1000n
 return cents/100n+'.'+String(cents%100n).padStart(2,'0')
}
const quantity='[0-9]{1,7}([.,][0-9]{1,3})?', price='[0-9]{1,7}([.,][0-9]{1,2})?'
function Field({label,value,change,pattern,...props}){
 return <label>{label}<input required maxLength={64} value={value} onChange={e=>change(e.target.value)}
   inputMode={pattern?'decimal':undefined} pattern={pattern} {...props}/></label>
}
export default function Bills({c,api,catalog,today,Panel,DataTable}){
 const [rows,setRows]=useState(null),[draft,set]=useState(null),[error,fail]=useState(''),[busy,lock]=useState(false)
 async function load(){try{setRows(await api('/api/bills'))}catch(e){fail(e.message)}}
 useEffect(()=>{load()},[c.db.site.jobs])
 const auto=!!c.db.site.outbound
 function start(){
   fail('')
   set({number:'',topaz:'',date:today(),supplier:'',partner:'',storage:'',priceType:'',within:true,lines:[blank()]})
 }
 function change(i,patch){
   set({...draft,lines:draft.lines.map((l,j)=>i===j?{...l,...patch}:l)})
 }
 const index=new Map((catalog?.items||[]).map(x=>[x.item,x]))
 const goods=c.db.goods.map(x=>index.get(x.item)||x).filter(x=>!x.service)
 const key=x=>x.name+' · ID '+x.item
 const header=(name,label,props)=><Field label={label} value={draft[name]} change={v=>set({...draft,[name]:v})} {...props}/>
 const lines=draft?.lines.map(l=>({...l,qty:decimal(l.qty),price:decimal(l.price),factor:decimal(l.factor),total:draft.within?amount(l):decimal(l.total)}))
 async function save(e){
   e.preventDefault()
   const doc=(draft.topaz||draft.number).trim()
   if(!/^[0-9]{1,10}$/.test(doc)||+doc<1||+doc>2147483647)return fail('Укажите отдельный номер ТОПАЗа от 1 до 2147483647.')
   if(lines.some(l=>!(+l.qty>0&&+l.factor>0)||+l.total<+amount(l)))return fail('Количество и коэффициент должны быть положительными. Итог с НДС не может быть меньше суммы строки.')
   lock(true);fail('')
   try{await api('/api/bills',{...draft,lines,auto});set(null);await load()}
   catch(e){fail(e.message)}finally{lock(false)}
 }
 async function download(row){
   if(row.exported&&!confirm('XML уже выдавался. Повторный импорт может удвоить остатки. Скачать ещё раз?'))return
   lock(true);fail('')
   try{
     const blob=await api('/api/bills/'+row.id+'/xml',{repeat:!!row.exported},true)
     const a=document.createElement('a')
     a.href=URL.createObjectURL(blob);a.download='InBill-'+row.id+'.xml';a.click()
     setTimeout(()=>URL.revokeObjectURL(a.href),30000)
   }catch(e){fail(e.message)}finally{await load();lock(false)}
 }
 return <div className="bills">
 {!draft?<Panel title="Приходы от поставщиков" action={c.createBills&&<button className="primary" onClick={start}><Plus/>Накладная</button>}>
   <p className="shop-info">{c.can('bills.create')&&!c.createBills?'Для оформления накладных при включённом обмене требуется право отправки в ТОПАЗ.':auto?'Новые накладные отправляются в ТОПАЗ автоматически. Подробности в настройках.':'Ручной режим для новых документов. Импортируйте XML только один раз.'}</p>
   {!rows?<p className="shop-info">{error?'Журнал недоступен':'Загрузка…'}</p>:!rows.length?<div className="empty">Накладных пока нет</div>:rows.map(r=>
    <details key={r.id}><summary>№ {r.number} от {r.date.split('-').reverse().join('.')} · {r.supplier} · {money(r.sum)} · {({queued:'В очереди',sending:'Передано',done:'Записано в ТОПАЗ',failed:'Ошибка · см. Настройки'})[r.delivery]||(r.exported?'XML выдан':'Готова к выгрузке')}</summary>
    <p className="shop-info">ТОПАЗ № {r.topaz} · Поставщик {r.partner} · Склад {r.storage} · Вид цены {r.priceType} · {r.within?'Цена с НДС':'Цена без НДС'}</p>
    <DataTable heads={['Товар','Код','Ед.','Коэф.','Код НДС','Кол-во','Цена','Итого']} rows={r.lines.map(l=>[l.name,l.item,l.unit,l.factor,l.nds,l.qty,money(l.price),money(l.total)])}/>
    <div className="bill-actions">{c.can('bills.xml')&&!r.delivery&&<button className="primary" disabled={busy} onClick={()=>download(r)}><Download/>Скачать XML</button>}
    {r.exported&&<span>Последняя выдача {new Date(r.exported).toLocaleString('ru-RU')}</span>}</div></details>)}
 </Panel>:<Panel title="Новая приходная накладная">
 <form onSubmit={save}>
 <p>Укажите внешние коды (ExtCode) из справочников ТОПАЗа. Внутренние ID для импорта не подходят.</p>
 <div className="bill-grid">
 {header('number','Номер накладной')}{header('date','Дата',{type:'date'})}{header('supplier','Поставщик')}
 {header('partner','Код поставщика')}{header('storage','Код склада')}{header('priceType','Код вида цены')}
 {header('topaz','Номер ТОПАЗа',{required:false,placeholder:'Как у поставщика, если числовой',inputMode:'numeric'})}
 </div>
 <label><input type="checkbox" checked={draft.within} onChange={e=>set({...draft,within:e.target.checked})}/> НДС включён в цену</label>
 <datalist id="bill-goods">{goods.map(x=><option key={x.item} value={key(x)}>{x.unit} {x.ext}</option>)}</datalist>
 {draft.lines.map((l,i)=>{
   const selected=goods.find(g=>key(g)===l.name)
   const local=selected&&c.db.items.find(x=>x.item===selected.item)
   const field=(k,label,pattern)=><Field label={label} value={l[k]} pattern={pattern} change={v=>change(i,{[k]:v})}/>
   return <fieldset key={i}><legend>Позиция {i+1}</legend>
    <div className="bill-grid">
    <Field label="Товар" list="bill-goods" maxLength={200} value={l.name} change={v=>{
      const x=goods.find(g=>key(g)===v)
      change(i,{name:v,item:x?.ext||'',unit:'',nds:''})
    }}/>
    {field('item','Код товара')}{field('unit','Код единицы')}
    {field('factor','Коэффициент',quantity)}{field('qty','Количество',quantity)}{field('price','Цена закупки, ₽',price)}
    {field('nds','Код ставки НДС')}
    {draft.within?<label>Итого, ₽<input readOnly value={amount(l)}/></label>:field('total','Итого с НДС, ₽','[0-9]{1,10}([.,][0-9]{1,2})?')}
    <button type="button" disabled={draft.lines.length===1} onClick={()=>set({...draft,lines:draft.lines.filter((_,j)=>i!==j)})}>Удалить строку</button>
    </div>
    {selected&&<div className="bill-actions">
     {c.editItems&&<button type="button" className="link" onClick={()=>c.open({type:'item',row:selected})}>Цена продажи и штрихкоды</button>}
     {local&&<span>В кабинете {money(local.price/100)} · {local.codes.join(', ')||'без штрихкода'}</span>}
    </div>}
   </fieldset>
 })}
 <div className="bill-actions"><button type="button" disabled={draft.lines.length>=200} onClick={()=>set({...draft,lines:[...draft.lines,blank()]})}><Plus/>Позиция</button>
 <strong>Всего {money(lines.reduce((s,l)=>s+(Number(l.total)||0),0))}</strong></div>
 <div className="bill-actions"><button className="primary" disabled={busy}>{auto?'Сохранить и отправить в ТОПАЗ':'Сохранить накладную'}</button>
 <button type="button" disabled={busy} onClick={()=>{set(null);fail('')}}>Отмена</button></div>
 </form></Panel>}
 {error&&<p role="alert">{error}</p>}
 </div>
}
