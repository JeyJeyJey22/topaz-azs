import React,{useEffect,useState} from 'react'
import {ChevronDown,ChevronLeft,ChevronRight,Search} from 'lucide-react'

function boundary(value,next=false){
 const date=new Date(value+'T00:00:00')
 if(next)date.setDate(date.getDate()+1)
 return Math.floor(date.getTime()/1000)
}

function Change({row,site,area}){
 const at=new Date(row.created*1000)
 return <details className="audit-entry">
  <summary>
   <span>{at.toLocaleDateString('ru-RU')}<small>{at.toLocaleTimeString('ru-RU')}</small></span>
   <span><b>{row.actor}</b><small>{row.role} · {row.login}</small></span>
   <span><b>{row.action}</b><small>{row.subject}</small></span>
   <span>{site}<small>{area}</small></span>
   <ChevronDown/>
  </summary>
  {row.changes.length?<div className="audit-diff">
   <div><b>Поле</b><b>Было</b><b>Стало</b></div>
   {row.changes.map(x=><div key={x.field}><span>{x.field}</span><span>{x.old??'—'}</span><span>{x.new??'—'}</span></div>)}
  </div>:<p className="note">Действие выполнено. Значения полей не записывались.</p>}
 </details>
}

export default function Audit({db,api,Panel}){
 const initial={scope:db.me.owner?'all':'site',station:'',q:'',actor:'',area:'',from:'',until:'',page:1}
 const [filter,set]=useState(initial),[data,show]=useState(),[error,fail]=useState(''),[busy,wait]=useState(true)
 const update=patch=>set(f=>({...f,...patch,page:1}))
 const sites=new Map(db.sites.map(s=>[s.id,s.name]))
 const invalid=filter.from&&filter.until&&filter.from>filter.until
 useEffect(()=>{
  if(invalid)return
  let active=true
  wait(true)
  const timer=setTimeout(async()=>{
   const params=new URLSearchParams()
   for(const [key,value] of Object.entries(filter)){
    if(value!=='')params.set(key,['from','until'].includes(key)?boundary(value,key==='until'):value)
   }
   try{
    const reply=await api('/api/audit?'+params)
    if(active){show(reply);fail('')}
   }catch(e){if(active)fail(e.message)}
   finally{if(active)wait(false)}
  },200)
  return ()=>{active=false;clearTimeout(timer)}
 },[filter,db])
 const pages=Math.max(1,Math.ceil((data?.total||0)/25))
 return <>
  <div className="audit-filter">
   <label className="audit-search">Поиск<span><Search/><input placeholder="Имя, товар, сумма…" maxLength={100} value={filter.q} onChange={e=>update({q:e.target.value})}/></span></label>
   {db.me.owner&&<label>Станции<select value={filter.station||filter.scope} onChange={e=>{
    const v=e.target.value
    update({scope:Number(v)?'site':v,station:Number(v)?v:'',actor:'',area:''})
   }}>
    <option value="all">Все АЗС и доступ</option>
    {db.sites.map(s=><option key={s.id} value={s.id}>{s.name}</option>)}
    <option value="access">Сотрудники и роли</option>
   </select></label>}
   <label>Сотрудник<select value={filter.actor} onChange={e=>update({actor:e.target.value})}>
    <option value="">Все сотрудники</option>
    {data?.actors.map(a=><option key={a.actor_id} value={a.actor_id}>{a.actor} · {a.login}</option>)}
   </select></label>
   <label>Раздел<select value={filter.area} onChange={e=>update({area:e.target.value})}>
    <option value="">Все разделы</option>
    {Object.entries(data?.areas||{}).filter(([id])=>filter.scope==='all'||(filter.scope==='access')===(id==='access')).map(([id,name])=><option value={id} key={id}>{name}</option>)}
   </select></label>
   <label>С<input type="date" value={filter.from} onChange={e=>update({from:e.target.value})}/></label>
   <label>По<input type="date" value={filter.until} onChange={e=>update({until:e.target.value})}/></label>
  </div>
  <Panel title={'Действия'+(data&&!invalid&&!error?' · '+data.total:'')} cls="audit" action={<button className="link" onClick={()=>set(initial)}>Сбросить фильтры</button>}>
   <small className="audit-hint">Время на устройстве · {Intl.DateTimeFormat().resolvedOptions().timeZone}. Нажмите на запись, чтобы увидеть изменения.</small>
   {invalid||error?<p role="alert" className="empty">{invalid?'Начало периода позже окончания.':error}</p>:
    !data||busy&&!data.rows.length?<p className="empty">Загрузка…</p>:
    !data.rows.length?<p className="empty">Записей нет. Журнал ведётся с момента установки обновления.</p>:
    <div aria-busy={busy}>
     {data.rows.map(row=><Change key={row.id} row={row} site={sites.get(row.station_id)||'Весь кабинет'} area={data.areas[row.area]}/>)}
    </div>}
   {pages>1&&!invalid&&!error&&<div className="audit-pages">
    <button className="outlined" disabled={busy||filter.page===1} aria-label="Предыдущая страница" onClick={()=>set({...filter,page:filter.page-1})}><ChevronLeft/></button>
    {filter.page} из {pages}
    <button className="outlined" disabled={busy||filter.page>=pages} aria-label="Следующая страница" onClick={()=>set({...filter,page:filter.page+1})}><ChevronRight/></button>
   </div>}
  </Panel>
 </>
}
