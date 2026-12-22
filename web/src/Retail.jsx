import React,{useRef,useState} from 'react'
import {ScanBarcode,X} from 'lucide-react'

const money=cents=>cents==null?'—':(cents/100).toLocaleString('ru-RU',{style:'currency',currency:'RUB'})
const fmtPrice=cents=>cents==null?'':(cents/100).toFixed(2).replace('.',',')
const priceOf=(item,type)=>item?.prices.find(p=>String(p.type)===type)?.price
const codesOf=x=>x?.codes??(x?.barcode?[x.barcode]:[])

export function RetailStatus({item,remote}){
 const missing=codesOf(item).filter(code=>!remote?.codes.includes(code))
 const current=priceOf(remote,String(item.price_type))
 if(!remote)return 'Нет в снимке'
 if(item.price_type==null)return 'Выберите вид цены'
 if(current!==Number(item.price)||missing.length)return <span>
   {current!==Number(item.price)&&<div>Цена в ТОПАЗе {money(current)}</div>}
   {!!missing.length&&<div>Добавить в ТОПАЗ · {missing.join(', ')}</div>}
 </span>
 return 'Совпадает со снимком'
}

export function RetailEditor({c,api,Dialog}){
 const {db,modal}=c,cat=db.catalog,id=modal.row?.item
 const local=db.items.find(i=>i.item===id),remote=cat?.items.find(i=>i.item===id)
 const original=local||remote
 const types=Object.entries(cat?.prices||{})
 const [type,select]=useState(String(local?.price_type??modal.priceType??(types.length===1?types[0][0]:'')))
 const [price,setPrice]=useState(fmtPrice(local?.price??priceOf(remote,type)))
 const [codes,setCodes]=useState(codesOf(local)),[input,edit]=useState(modal.code||'')
 const [error,warn]=useState(''),[busy,lock]=useState(false)
 const scanner=useRef(null)
 const close=()=>c.open(null)
 function add(){
   const code=input.trim()
   if(!code)return
   if(codes.includes(code)){warn('Этот штрихкод уже добавлен.');scanner.current.select();return}
   if(codes.length>=50){warn('Можно добавить до 50 штрихкодов.');return}
   setCodes([...codes,code]);edit('');warn('');scanner.current.focus()
 }
 async function save(e){
   e.preventDefault()
   if(busy)return
   const values=Object.fromEntries(new FormData(e.target))
   if(!id&&db.goods.some(x=>x.item===Number(values.item))){warn('Этот ID уже есть в каталоге. Откройте существующую карточку.');return}
   const list=input.trim()?[...codes,input.trim()]:codes
   const cents=Math.round(Number(price.replace(',','.'))*100)
   if(cents<1||cents>1000000000){warn('Укажите цену от 0,01 до 10 000 000 ₽.');return}
   lock(true);warn('')
   try{
     await api('/api/item',{...values,codes:list,price:cents,price_type:type===''?null:Number(type),auto:!!db.site.outbound})
     await c.reload();close()
   }catch(e){warn(e.message)}finally{lock(false)}
 }
 return <Dialog title="Цена продажи и штрихкоды" close={close}>
 <form onSubmit={save} className="retail">
   <label>ID товара в ТОПАЗе<input required name="item" pattern="[1-9][0-9]*" defaultValue={id} readOnly={!!id}/></label>
   <label>Название товара<input required name="name" maxLength={150} defaultValue={original?.name}/></label>
   <label>Единица измерения<input required name="unit" maxLength={15} defaultValue={original?.unit||'шт.'}/></label>
   {types.length>0&&<label>Вид цены продажи<select value={type} required={!!remote} onChange={e=>{
     const next=e.target.value
     select(next);setPrice(fmtPrice(next===String(local?.price_type)?local.price:priceOf(remote,next)))
   }}><option value="">Выберите вид цены</option>{types.map(([k,v])=><option key={k} value={k}>{v} · № {k}</option>)}</select></label>}
   <label>Цена продажи, ₽<input required inputMode="decimal" pattern="[0-9]+([.,][0-9]{1,2})?" value={price} onChange={e=>setPrice(e.target.value)}/></label>
   {remote&&<div className="retail-info">В ТОПАЗе {money(priceOf(remote,type))} · {remote.codes.join(', ')||'нет штрихкодов'}</div>}
   <div><label>Штрихкод<input ref={scanner} autoComplete="off" placeholder="Сканируйте или введите код" value={input} onChange={e=>edit(e.target.value)}
     onKeyDown={e=>{if(e.key==='Enter'){e.preventDefault();add()}}}/></label>
   <button type="button" className="link" disabled={!input.trim()} onClick={add}><ScanBarcode/>Добавить код</button>
   {codes.map(code=><div className="retail-code" key={code}><code>{code}</code><button type="button" aria-label={'Убрать '+code} onClick={()=>setCodes(codes.filter(x=>x!==code))}><X/></button></div>)}</div>
   <div className="retail-info">{db.site.outbound?'В ТОПАЗ отправятся цена и добавленные коды. Удаление кодов на кассе не выполняется.':'Изменения сохраняются в кабинете. Для продажи на кассе внесите их в ТОПАЗ.'}</div>
   {error&&<div role="alert">{error}</div>}
   <button disabled={busy} className="primary">{busy?'Сохраняем…':db.site.outbound?'Сохранить и отправить в ТОПАЗ':'Сохранить в кабинете'}</button>
 </form></Dialog>
}

export function Scanner({c,Panel}){
 const {db}=c,cat=db.catalog
 const [code,setCode]=useState(''),[value,setValue]=useState('')
 const field=useRef(null)
 const matches=[...new Set([...(cat?.items||[]),...db.items,...db.pending].filter(x=>codesOf(x).includes(code)).map(x=>x.item))]
 const id=matches.length===1?matches[0]:null
 const local=db.items.find(x=>x.item===id)||db.pending.find(x=>x.item===id),remote=cat?.items.find(x=>x.item===id)
 const hit=local||remote
 const seen=remote?.codes.includes(code)
 return <Panel title="Проверка штрихкода">
  <div className="scan-check">
   <form onSubmit={e=>{e.preventDefault();setCode(value.trim());setValue('');field.current.focus()}}>
     <label>Штрихкод<input autoFocus autoComplete="off" ref={field} value={value} onChange={e=>{setValue(e.target.value);setCode('')}} placeholder="Сканируйте товар и нажмите Enter"/></label>
     <button className="primary" disabled={!value.trim()}><ScanBarcode/>Проверить</button>
   </form>
   {!code?<p>Для сканера в режиме клавиатуры с завершением ввода по Enter. Проверка не создаёт чек.</p>:
    <div aria-live="polite"><code>{code}</code>
    {matches.length>1?<p role="alert">Код совпадает у нескольких товаров (ID {matches.join(', ')}). Проверьте привязки.</p>:
     !hit?<><p>Код не найден в кабинете и последнем снимке.</p>
      {c.editItems&&<><label>Привязать к товару<select value="" onChange={e=>{
        const row=db.goods.find(x=>x.item===Number(e.target.value))
        if(row)c.open({type:'item',row,code})
      }}><option value="">Выберите товар</option>
      {db.goods.filter(x=>!x.service).map(x=><option key={x.item} value={x.item}>{x.name} · № {x.item}</option>)}</select></label>
      <button className="link" onClick={()=>c.open({type:'product',code})}>Создать карточку с этим кодом</button></>}</>:
     <><h3>{hit.name} · {hit.pending?hit.ext:'№ '+id}</h3>
      <p>Цена кабинета <strong>{money(local?.price)}</strong> {cat?.prices[local?.price_type]}</p>
      <p>{seen?'Штрихкод есть в снимке ТОПАЗа':'Штрихкод не подтверждён снимком ТОПАЗа'}</p>
      {remote?.prices.map((p,i)=><p key={i}>ТОПАЗ · {cat.prices[p.type]} <strong>{money(p.price)}</strong></p>)}
      {cat&&<p>Снимок от {new Date(cat.captured).toLocaleString('ru-RU')}</p>}
      {c.editItems&&!hit.pending&&<button className="link" onClick={()=>c.open({type:'item',row:hit})}>Изменить цену и штрихкоды</button>}
     </>}
    </div>}
  </div>
 </Panel>
}
