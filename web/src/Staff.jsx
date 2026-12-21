import React,{useEffect,useState} from 'react'
import {Check,KeyRound,LockKeyhole,Pencil,Plus,ShieldCheck,Trash2,UserPlus} from 'lucide-react'

function resolve(defs,rights){
 const result=[]
 for(const [key,[,,parent]] of Object.entries(defs)){
  if(rights.includes(key)&&(!parent||result.includes(parent)))result.push(key)
 }
 return result
}

function Rights({defs,selected,change,base}){
 const categories=[...new Set(Object.values(defs).map(x=>x[0]))]
 function toggle(key,checked){
  const next=selected.filter(x=>x!==key)
  if(checked)for(let k=key;k;k=defs[k][2])next.push(k)
  change(resolve(defs,next))
 }
 return <div className="permissions">
  {categories.map(group=><fieldset key={group}><legend>{group}</legend>
   {Object.entries(defs).filter(([,v])=>v[0]===group).map(([key,[,label,parent]])=>{
    const checked=selected.includes(key)
    return <label key={key} className={parent?'nested':''}>
     <input type="checkbox" checked={checked} onChange={e=>toggle(key,e.target.checked)}/>
     <span>{label}{base&&checked!==base.includes(key)&&<em>{checked?'Добавлено':'Исключено'}</em>}</span>
    </label>
   })}
  </fieldset>)}
 </div>
}

function StaffForm({api,Dialog,model,edit,close,saved}){
 const {roles,rights:defs}=model,{row,kind}=edit,person=kind==='employee'
 const [roleId,choose]=useState(row?.role_id??roles[0]?.id)
 const role=roles.find(r=>r.id===roleId)
 const [rights,set]=useState(()=>person?resolve(defs,[...(role?.rights||[]),...(row?.extra||[])].filter(x=>!row?.denied.includes(x))):row?.rights||[])
 const [error,fail]=useState(''),[busy,lock]=useState(false)
 const title=person?(row?'Доступ сотрудника':'Новый сотрудник'):(row?'Изменить роль':'Новая роль')
 async function save(e){
  e.preventDefault()
  const form=new FormData(e.currentTarget)
  const data={name:form.get('name').trim(),rights}
  if(person)Object.assign(data,{station_ids:form.getAll('station').map(Number),login:form.get('login').trim(),active:form.has('enabled'),role_id:roleId,password:form.get('password')||null})
  if(person&&!data.station_ids.length){fail('Выберите хотя бы одну АЗС.');return}
  lock(true);fail('')
  try{
   await api('/api/'+(person?'employees':'roles')+(row?'/'+row.id:''),data)
   saved(person?'Доступ сотрудника сохранён':'Роль сохранена')
  }catch(e){fail(e.message);lock(false)}
 }
 return <Dialog title={title} close={close} wide>
 <form onSubmit={save} className="staff-form">
  <label>{person?'Имя сотрудника':'Название роли'}<input name="name" required maxLength={80} defaultValue={row?.name} autoComplete="off" placeholder={person?'Имя и фамилия':'Например, Старший смены'}/></label>
  {person&&<>
   <div className="staff-pair"><label>Логин<input name="login" autoComplete="off" required minLength={3} maxLength={64} defaultValue={row?.login} placeholder="От 3 символов без пробелов"/></label>
   <label>{row?'Новый пароль':'Пароль'}<input name="password" autoComplete="new-password" type="password" required={!row} minLength={12} maxLength={72} placeholder={row?'Пусто — без изменений':'От 12 символов'}/></label></div>
   <label>Роль<select value={roleId} onChange={e=>{const id=Number(e.target.value);choose(id);set(roles.find(r=>r.id===id).rights)}}>
    {roles.map(r=><option key={r.id} value={r.id}>{r.name}</option>)}
   </select></label>
   <fieldset className="site-access"><legend>Доступные АЗС</legend>
    {model.sites.map(site=><label key={site.id} className="staff-enabled">
     <input type="checkbox" name="station" value={site.id} defaultChecked={(row?.station_ids||[model.current]).includes(site.id)}/>{site.name}
    </label>)}
   </fieldset>
   <label className="staff-enabled"><input type="checkbox" name="enabled" defaultChecked={row?.active??true}/>Разрешить вход в кабинет</label>
  </>}
  <div>
   <div className="rights-title"><b>Права доступа · {rights.length} из {Object.keys(defs).length}</b>
   {person&&<button type="button" className="link" onClick={()=>set(role.rights)}>Вернуть права роли</button>}</div>
   <p className="note">{person?'Изменения флажков действуют только для этого сотрудника. При выборе другой роли применяются её права.':'При выборе действия автоматически включается просмотр соответствующего раздела.'}</p>
  </div>
  <Rights defs={defs} selected={rights} change={set} base={person?role.rights:null}/>
  {row&&<p className="note">{person?'После сохранения сотруднику нужно войти заново.':'Изменения применятся ко всем сотрудникам этой роли с учётом их личных исключений. Потребуется новый вход.'}</p>}
  {error&&<p role="alert">{error}</p>}
  <div className="staff-save"><button type="button" className="outlined" onClick={close}>Отмена</button>
   <button className="primary" disabled={busy||!rights.length}>{busy?'Сохраняем…':'Сохранить'}</button>
  </div>
 </form></Dialog>
}

export function Staff({api,Panel,Dialog,Tabs,Badge,SearchBox}){
 const [model,update]=useState(null),[tab,select]=useState('Сотрудники'),[query,search]=useState('')
 const [edit,open]=useState(null),[error,fail]=useState(''),[note,notify]=useState('')
 async function load(){try{update(await api('/api/access'));fail('')}catch(e){fail(e.message)}}
 useEffect(()=>{load()},[])
 function saved(message){open(null);notify(message);load()}
 async function remove(role){
  if(!confirm('Удалить роль «'+role.name+'»?'))return
  try{await api('/api/roles/'+role.id+'/remove',{});saved('Роль удалена')}catch(e){fail(e.message)}
 }
 if(!model)return <Panel title="Доступ сотрудников">{error?<button onClick={load}>{error} · Повторить</button>:<p className="empty">Загрузка…</p>}</Panel>
 const {roles,employees,owner}=model
 const people=employees.map(e=>({...e,role:roles.find(r=>r.id===e.role_id)?.name}))
 const members=[{id:0,name:'Администратор',role:'Владелец',login:owner,active:true},...people].filter(e=>
  [e.name,e.login,e.role].join(' ').toLowerCase().includes(query.trim().toLowerCase()))
 const users=tab==='Сотрудники'
 return <>
  <div className="staff-tools"><Tabs active={tab} set={v=>{select(v);notify('')}} list={['Сотрудники','Роли и права']}/>
   {users?<button className="primary" disabled={!roles.length} onClick={()=>open({kind:'employee'})}><UserPlus/>Добавить сотрудника</button>:
    <button className="primary" onClick={()=>open({kind:'role'})}><Plus/>Новая роль</button>}</div>
  {error&&<p role="alert">{error}</p>}
  {note&&<div role="status" className="staff-status"><Check/>{note}</div>}
  {users?<Panel title="Доступ в кабинет" cls="staff-panel" action={<SearchBox q={query} set={search}/>}>
   {members.map(e=><div className="staff-row" key={e.id}>
    <div className="staff-who"><div className="avatar">{e.name[0].toUpperCase()}</div><div><b>{e.name}</b><small>{e.login}</small><small>{e.id?model.sites.filter(s=>e.station_ids.includes(s.id)).map(s=>s.name).join(', '):'Все АЗС'}</small></div></div>
    <div>{e.role}{!!(e.extra?.length||e.denied?.length)&&<small>Личные права</small>}</div>
    <Badge type={e.active?'ok':'warn'}>{e.active?'Активен':'Заблокирован'}</Badge>
    {e.id?<button className="outlined" onClick={()=>open({kind:'employee',row:e})}><Pencil/>Изменить</button>:<small><LockKeyhole/>Полный доступ</small>}
   </div>)}
   {!members.length&&<p className="empty">Никого не нашли</p>}
   {!employees.length&&!query&&<div className="staff-empty"><ShieldCheck/><div><b>{roles.length?'Добавьте первого сотрудника':'Сначала создайте роль'}</b><p>Назначьте роль и при необходимости измените права для конкретного человека.</p></div></div>}
  </Panel>:<Panel title="Роли сотрудников" cls="staff-panel">
   {roles.map(role=>{
    const count=people.filter(p=>p.role_id===role.id).length
    return <div className="role-row" key={role.id}>
     <div><b>{role.name}</b><small>Сотрудников · {count}</small></div>
     <div><b>Прав · {role.rights.length}</b><small>{[...new Set(role.rights.map(k=>model.rights[k][0]))].join(' · ')}</small></div>
     <div className="staff-tools"><button className="outlined" onClick={()=>open({kind:'role',row:role})}><Pencil/>Изменить</button>
     <button aria-label={'Удалить роль '+role.name} title={count?'Сначала назначьте сотрудникам другую роль':'Удалить роль'} disabled={!!count} onClick={()=>remove(role)}><Trash2/></button></div>
    </div>
   })}
   {!roles.length&&<p className="empty">Создайте роль для назначения прав</p>}
  </Panel>}
  <p className="note">Только владелец управляет доступом сотрудников, названием станции и подключением воркера.</p>
  {edit&&<StaffForm {...{api,Dialog,model,edit,saved}} close={()=>open(null)}/>}
 </>
}

export function PasswordForm({api,Dialog,close}){
 const [error,fail]=useState(''),[busy,lock]=useState(false)
 async function save(e){
  e.preventDefault();lock(true)
  try{await api('/api/password',Object.fromEntries(new FormData(e.currentTarget)));close()}
  catch(e){fail(e.message);lock(false)}
 }
 return <Dialog title="Сменить пароль" close={close}><form onSubmit={save}>
  <label>Текущий пароль<input name="current" type="password" autoComplete="current-password" required/></label>
  <label>Новый пароль<input name="password" type="password" autoComplete="new-password" required minLength={12} maxLength={72} placeholder="От 12 символов"/></label>
  {error&&<p role="alert">{error}</p>}<button className="primary" disabled={busy}><KeyRound/>Сохранить пароль</button>
 </form></Dialog>
}
