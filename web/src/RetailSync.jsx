import React,{useEffect,useState} from 'react'

const labels={queued:'В очереди',sent:'Ждём ответ',done:'Записано',failed:'Проверить'}
const source=x=>(x.kind==='bill'?'Поступление':'Карточка')+' · ID '+x.target

export default function RetailSync({api,site,Panel,DataTable,Badge}){
 const [model,set]=useState(null),[scope,select]=useState('test'),[error,fail]=useState(''),[busy,lock]=useState(false)
 const [secret,show]=useState(''),[sample,pick]=useState('')
 const test=scope==='test'
 const link=model?.links.find(x=>x.scope===scope)
 const active=!!link?.active
 async function refresh(){
  try{set(await api('/api/retail'))}catch(e){fail(e.message)}
 }
 useEffect(()=>{refresh()},[site.id,site.jobs])
 async function apply(op,id){
  const prompts={
   issue:(active?'Старый ключ сразу перестанет работать. ':'')+(test?'Выпустить ключ для тестовой копии?':'Подключить очередь для рабочей базы retail? Сохранённые ранее задания будут доступны при повторном включении.'),
   disable:'Отозвать ключ? Уже полученное задание может завершиться в 1С.',
   retry:'Повторить обработку задания с тем же идентификатором?'
  }
  if(prompts[op]&&!confirm(prompts[op]))return
  lock(true);fail('')
  try{
   const result=await api('/api/retail',{scope,op,id})
   if(op==='issue'||op==='disable')show(result.token||'')
   await refresh()
  }catch(e){fail(e.message)}finally{lock(false)}
 }
 return <Panel title="Обмен с 1С:Розницей 2.3" cls="retail-sync" action={<Badge type={active?'ok':'warn'}>{!model?'Загрузка':active?'Ключ выдан':'Отключено'}</Badge>}>
 <div className="settings">
 <div className="tabs">{[['test','Тестовая копия'],['live','Рабочая база']].map(([key,title])=><button key={key} disabled={busy} className={scope===key?'active':''} onClick={()=>{if(key!==scope){select(key);show('');pick('');fail('')}}}>{title}</button>)}</div>
 <p>{site.name} · номер АЗС для 1С <b>{site.id}</b> · {scope}</p>
 <p>В очередь попадут новые карточки и поступления, отправленные после первого выпуска ключа и подтверждённые ТОПАЗом. При отключении очередь сохраняется. Обработка создаёт непроведённые документы.</p>
 {link?.seen&&<p>Последняя связь с 1С · {new Date(link.seen).toLocaleString('ru-RU')}</p>}
 {model&&<div className="bill-actions">
 <button className={test?'primary':'outlined'} disabled={busy} onClick={()=>apply('issue')}>{active?'Заменить ключ':test?'Выпустить тестовый ключ':'Выпустить рабочий ключ'}</button>
 {active&&<button className="outlined" disabled={busy} onClick={()=>apply('disable')}>Отозвать ключ</button>}
 </div>}
 {secret&&<div className="retail-key"><p>Ключ виден только сейчас. Перенесите его в settings.json на сервере 1С. Не отправляйте ключ в переписку.</p>
 <input aria-label="Ключ 1С" type="password" readOnly value={secret} onFocus={e=>e.target.select()}/>
 <button className="link" onClick={()=>navigator.clipboard.writeText(secret).then(()=>show(''),()=>fail('Выделите ключ и скопируйте вручную.'))}>Скопировать и скрыть</button></div>}
 {active&&test&&model.examples.length>0&&<div className="bill-actions">
 <select aria-label="Пример ТОПАЗа" value={sample} onChange={e=>pick(e.target.value)}><option value="">Ранее подтверждённое задание</option>
 {model.examples.map(x=><option key={x.id} value={x.id}>{source(x)} · {x.label}</option>)}</select>
 <button className="outlined" disabled={busy||!sample} onClick={()=>apply('sample',Number(sample))}>В очередь копии</button>
 </div>}
 {error&&<p role="alert">{error}</p>}
 </div>
 {link&&<DataTable heads={['Задание','Состояние','Ответ 1С','']} rows={link.rows.map(x=>[source(x),labels[x.state],x.result||'—',x.state==='failed'&&active&&<button disabled={busy} className="link" onClick={()=>apply('retry',x.id)}>Повторить</button>])} empty="Заданий пока нет"/>}
 </Panel>
}
