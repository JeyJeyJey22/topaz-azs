import React,{useEffect,useState,useRef} from 'react'
import {createRoot} from 'react-dom/client'
import {LayoutDashboard,CalendarDays,Warehouse,Fuel,Store,Users,Settings,ChevronDown,ChevronLeft,ChevronRight,RotateCw,ArrowUpRight,Download,LogOut,Plus,Menu,X,Copy,Check,ChartPie,Wallet,ReceiptText,ArrowRight,FileText,Clock3,Radio,Search,Tag,CheckCircle2,Pencil,Send,LockKeyhole,PanelLeft,UserRound,Layers,TriangleAlert} from 'lucide-react'
import './styles.css'
import {FuelLevels,FuelShift} from './Fuel'
import {titleFuel,gradeColor} from './fuel-data.mjs'
import {NewProduct,PendingProducts} from './Receive'
import Bills from './Bills'
import RetailSync from './RetailSync'
import {Staff,PasswordForm} from './Staff'
import Audit from './Audit'
import Summary from './Summary'
import {UserCog,KeyRound,History,ChartNoAxesCombined} from 'lucide-react'
import {RetailEditor,Scanner,RetailStatus} from './Retail'
const fmt=(n,min=2)=>Number(n||0).toLocaleString('ru-RU',{minimumFractionDigits:min,maximumFractionDigits:min})
const rub=n=>fmt(n/100)+' ₽',lit=n=>fmt(n/100)+' л',sum=(a,k)=>a.reduce((s,i)=>s+Number(i[k]||0),0)
const date=v=>v?new Date(v).toLocaleDateString('ru-RU',{day:'numeric',month:'short',year:'numeric'}).replace(' г.',''):'—'
const time=v=>v?new Date(v).toLocaleTimeString('ru-RU',{hour:'2-digit',minute:'2-digit'}):'—'
const today=()=>new Date(Date.now()-new Date().getTimezoneOffset()*60000).toISOString().slice(0,10)
let csrf=document.querySelector('meta[name=csrf-token]').content
const receivingDesk=new URLSearchParams(location.search).get('receive')==='1'
const selectedSite=new URLSearchParams(location.search).get('station')
const stationHeaders=selectedSite?{'X-Station-Id':selectedSite}:{}
function switchSite(id,page=location.hash){
 location.assign('?station='+id+(receivingDesk?'&receive=1':'')+page)
}
async function api(url,body,file=false){
 const res=await fetch(url,{method:body?'POST':'GET',headers:{...stationHeaders,'Accept':'application/json','Content-Type':'application/json','X-CSRF-TOKEN':csrf},body:body?JSON.stringify(body):undefined,cache:'no-store'})
 if(file&&res.ok&&res.headers.get('Content-Type')?.startsWith('application/xml'))return res.blob()
 if(file&&res.ok)throw Error('Не получен XML. Проверьте вход в кабинет.')
 let data=await res.json().catch(()=>({}))
 if(!res.ok){
   if(res.status===419){location.reload();throw Error('Сессия истекла')}
   let err=Error(res.status===422?(data.errors?'Проверьте значения полей':data.message||'Проверьте значения полей'):res.status>=500?'Сервис временно недоступен':data.message||'Запрос не выполнен')
   err.status=res.status;throw err
 }
 if(data.csrf)csrf=data.csrf
 return data
}
const pages=[['overview','Обзор',LayoutDashboard],['summary','Сводный отчет',ChartNoAxesCombined],['shifts','Смены',CalendarDays],['fuel','Топливо',Fuel],['shop','Магазин',Store],['partners','Контрагенты',Users],['staff','Сотрудники',UserCog],['audit','Журнал действий',History],['settings','Настройки',Settings]]
const tones=['var(--solo-red)','var(--solo-orange)','var(--solo-gold)','var(--ink)','#a8a29e']
const moneyKeys={101:3,103:1,104:2,105:0}
const reason={summary:'В сводке нет ID контрагентов',agent_only:'Есть только привязка агента',missing_partner:'Не указан контрагент',partner_conflict:'Конфликт контрагентов',shift_not_final:'Смена не завершена',check_order:'Проверить заказ',check_debt_register:'Сверить регистр долгов',check_fuel_link:'Проверить движение топлива',mode_mismatch:'Способ оплаты изменился',matched:'Сверено'}
const stockKind={opening:'Начальный остаток',receipt:'Приход',writeoff:'Списание'}
const itemName=(db,id)=>db.goods.find(i=>i.item==id)?.name||'Товар № '+id
const party=(db,id)=>db.partners.find(p=>p.pid==id)?.name||(id?'Контрагент № '+id:'Не определён')
const balance=p=>Number(p.opening)+Number(p.charged)-Number(p.paid)
const Brand=()=> <div className="brand"><img alt="Соло" src="/solo.png" width="2172" height="724" fetchPriority="high"/></div>
function Login({reload}){
 const [error,setE]=useState(''),[busy,setB]=useState(false)
 return <main className="login"><div className="loginbox"><Brand/><h1>Вход в кабинет АЗС</h1>
 <form onSubmit={async e=>{e.preventDefault();setB(true);try{await api('/login',Object.fromEntries(new FormData(e.target)));await reload()}catch(e){setE(e.message)}finally{setB(false)}}}>
 <label>Логин<input autoComplete="username" required name="user"/></label><label>Пароль<input required type="password" autoComplete="current-password" name="password"/></label>
 {error&&<p role="alert">{error}</p>}<button disabled={busy} className="primary">{busy?'Проверяем…':'Войти'} <ArrowRight/></button></form></div></main>
}
function DataTable({heads,rows,empty='Нет записей',onRow}){
 return rows.length?<div className="scroll"><table><thead><tr>{heads.map((h,i)=><th key={i}>{h}</th>)}</tr></thead><tbody>{rows.map((row,i)=><tr key={i} className={onRow?'click':''} onClick={()=>onRow?.(i)}>{row.map((v,k)=><td key={k}>{v}</td>)}</tr>)}</tbody></table></div>:<div className="empty">{empty}</div>
}
function Panel({title,action,children,cls=''}){return <section className={'panel '+cls}><div className="panel-title"><h2>{title}</h2>{action}</div>{children}</section>}
const Badge=({children,type=''})=><span className={'badge '+type}>{children}</span>
function Dialog({close,title,children,wide=false}){
 const ref=useRef(null)
 useEffect(()=>{ref.current.showModal();return ()=>ref.current?.close()},[])
 return <dialog className={wide?"staff-dialog":""} ref={ref} onCancel={close} onClick={e=>{if(e.target===ref.current)close()}}><div className="inside"><div className="panel-title"><h2>{title}</h2><button aria-label="Закрыть" onClick={close}><X/></button></div>{children}</div></dialog>
}
async function exportShift(s){
 try{await downloadCsv('/api/shifts/'+s.id+'/csv','Смена-'+s.number+'.csv')}
 catch(e){alert(e.message)}
}
async function downloadCsv(url,filename){
 const response=await fetch(url,{cache:'no-store',headers:{...stationHeaders,Accept:'text/csv'}})
 if(!response.ok||!response.headers.get('Content-Type')?.startsWith('text/csv')){
   throw Error('Не удалось скачать CSV. Проверьте права доступа и обновите страницу.')
 }
 const a=document.createElement('a')
 a.href=URL.createObjectURL(await response.blob())
 a.download=filename
 a.click()
 setTimeout(()=>URL.revokeObjectURL(a.href),5000)
}
function ShiftNav({c}){
 const {db,s,pick}=c
 const [open,set]=useState(false)
 const i=db.shifts.indexOf(s)
 if(!s)return null
 return <div className="tools"><div className="picker"><button aria-label="Предыдущая смена" disabled={i===db.shifts.length-1} onClick={()=>pick(db.shifts[i+1])}><ChevronLeft/></button>
 <button onClick={()=>set(true)}><CalendarDays/>{date(s.start)} <b>·</b> № {s.number}<ChevronDown/></button>
 <button aria-label="Следующая смена" disabled={!i} onClick={()=>pick(db.shifts[i-1])}><ChevronRight/></button></div>
 {c.can("reports.export")&&<button className="outlined export" aria-label="Выгрузить смену в CSV" onClick={()=>exportShift(s)}><Download/><span>Скачать CSV</span></button>}
 {open&&<Dialog close={()=>set(false)} title="Выберите смену">{db.shifts.map(x=><button key={x.id} className="shift-choice" onClick={()=>{pick(x);set(false)}}>№ {x.number} · {date(x.start)} · {time(x.start)} {x.id===s.id&&<Check/>}</button>)}</Dialog>}</div>
}
function Totals({s}){
 const bills=s.groups.filter(g=>g.mode===105)
 return <div className="metrics">{[
 ['Сумма заказов',rub(sum(s.groups,'amount')),Wallet],
 ['Отпущено топлива',lit(sum(s.groups,'volume')),Fuel],
 ['Заправок',sum(s.groups,'count'),ReceiptText],
 ['По ведомости',rub(sum(bills,'amount')),FileText]
 ].map(([label,val,I],i)=><div className="metric" key={label}><div><I/>{label}</div><strong>{s.fuelUnknown?'—':val}</strong></div>)}</div>
}
function Sales({s}){
 const [mode,set]=useState('volume')
 const fuel={}
 s.tanks.forEach(t=>{
  const g=s.byTank.find(g=>g.tankId===t.id),k=titleFuel(t.fuel)
  fuel[k]??={name:k,volume:0,amount:0,count:0}
  if(g){for(let key of ['volume','amount','count'])fuel[k][key]+=g[key]}
 })
 const all=Object.values(fuel).sort((a,b)=>b[mode]-a[mode]),total=sum(all,mode)
 return <Panel title="Отпуск по маркам" action={<div className="tabs small">{[['volume','Литры'],['amount','Рубли']].map(([k,v])=><button key={k} className={mode===k?'active':''} onClick={()=>set(k)}>{v}</button>)}</div>}>
 <div className="bars">{all.map(x=><div key={x.name} className="bar"><div><b>{x.name}</b><span>{x.count} запр.</span><strong>{mode==='volume'?lit(x.volume):rub(x.amount)}</strong></div>
 <div className="track"><div style={{width:(total?100*x[mode]/total:0)+'%',background:gradeColor(x.name)}}/></div></div>)}
 {!all.length&&<div className="empty">Нет данных об отпуске</div>}</div></Panel>
}
function Payments({s,c}){
 const [hover,set]=useState(null)
 const sorted=[...s.groups].sort((a,b)=>b.amount-a.amount),total=sum(sorted,'amount')
 let start=0
 return <Panel title="Способы оплаты" action={<button className="link" onClick={()=>c.open({type:'payments'})}>Подробнее<ChevronRight/></button>}>
 <div className="split"><div className="donut"><svg viewBox="0 0 120 120" aria-label="Доли сумм заказов">
 {sorted.map((g,i)=>{let pct=total?g.amount/total*100:0,offset=start;start+=pct
 return <circle key={i} cx="60" cy="60" r="51" pathLength="100" fill="none" stroke={tones[moneyKeys[g.mode]??4]} strokeWidth={hover===i?16:13} strokeDasharray={Math.max(0,pct-.65)+' '+(100-Math.max(0,pct-.65))} strokeDashoffset={-offset} transform="rotate(-90 60 60)" onMouseEnter={()=>set(i)} onMouseLeave={()=>set(null)}/>})}</svg>
 <div><strong>{hover===null?sum(sorted,'count'):fmt(sorted[hover]?.amount/total*100,1)+'%'}</strong><small>{hover===null?'заправок':sorted[hover]?.name}</small></div></div>
 <div className="legend">{sorted.map((g,i)=><button key={i} onMouseEnter={()=>set(i)} onMouseLeave={()=>set(null)} onClick={()=>c.open({type:'payments'})}><i style={{background:tones[moneyKeys[g.mode]??4]}}/>{g.name}<strong>{rub(g.amount)}</strong></button>)}</div></div></Panel>
}
function Overview({c}){
 const {s}=c
 return <><Totals s={s}/>{s.fuelUnknown?(c.can('shop.view')?<ShopDocs c={c}/>:<Panel title="Магазин"><p className="shop-info">Строк продаж · {s.shop.lines} · {rub(s.shop.total)}</p></Panel>):<><FuelLevels {...{c,Panel,DataTable,fmt,lit}}/><div className="charts"><Sales s={s}/><Payments key={s.id} s={s} c={c}/></div></>}
 <div className="footnote"><Clock3/> {time(s.start)} – {time(s.end)} · {s.revision?'Снимок воркера, версия '+s.revision:'Сводка из файла'} · {s.end?'Смена закрыта':'Смена открыта'}</div></>
}
function Shifts({c}){
 let [q,set]=useState('')
 const rows=c.db.shifts.filter(s=>String(s.number).includes(q)||date(s.start).includes(q))
 return <Panel title="Журнал смен" action={<SearchBox q={q} set={set}/>}>
 <DataTable heads={['Смена','Начало','Конец','Источник','Заправки','Заказы топлива','Магазин, строки','']} rows={rows.map(s=>[<b>№ {s.number}</b>,date(s.start)+' · '+time(s.start),s.end?date(s.end)+' · '+time(s.end):'Открыта',s.revision?'Воркер':'Файл',s.fuelUnknown?'—':sum(s.groups,'count'),s.fuelUnknown?'—':rub(sum(s.groups,'amount')),rub(s.shop.total),<button aria-label={'Открыть смену '+s.number}><ArrowUpRight/></button>])} onRow={i=>{c.pick(rows[i]);c.go('overview')}}/></Panel>
}
function SearchBox({q,set}){return <div className="search"><Search/><input placeholder="Поиск" aria-label="Поиск" value={q} onChange={e=>set(e.target.value)}/></div>}
function Tabs({list,active,set}){return <div className="tabs">{list.map(v=><button key={v} onClick={()=>set(v)} className={active===v?'active':''}>{v}</button>)}</div>}
function FuelPage({c}){
 const [tab,set]=useState('Резервуары')
 const {s,detail}=c
 return <><Tabs list={['Резервуары','Заказы','Приёмка']} active={tab} set={set}/>
 {tab==='Резервуары'?<FuelShift key={s.id} {...{c,Panel,DataTable,fmt,lit,rub}}/>:tab==='Заказы'?<Panel title="Заказы топлива"><DataTable heads={['№','Время','Резервуар ID','Оплата','Заказано, л','Отпуск, л','Сумма']} rows={(detail?.fuel||[]).map(o=>[o.number,time(o.at),o.tankId,o.modeName,fmt(o.ordered),fmt(o.volume),rub(o.amount*100)])} empty={s.revision?'Заказов нет':'В сводке нет отдельных заказов'}/></Panel>:<Panel title="Приёмка топлива"><DataTable heads={['Документ ID','Резервуар ID','Контрагент','По документу, л','Отклонение, л','Цена']} rows={s.receipts.map(x=>[x.id,x.tankId,party(c.db,x.partnerId),fmt(x.documentVolume),fmt(x.discrepancy),rub(x.price*100)])} empty="Нет данных о приёмках"/></Panel>}
 <Sales s={s}/></>
}
function ShopDocs({c}){
 const {s,detail,db}=c
 if(!s.revision)return <Panel title="Документы магазина"><DataTable heads={['Склад','Оплата','Статус ТОПАЗа','Позиций','Сумма строк']} rows={s.shop.count?[[s.shop.storage,s.shop.name,<Badge type="warn">{s.shop.status} · проверить</Badge>,s.shop.lines,rub(s.shop.total)]]:[]} empty="В смене нет документов магазина"/></Panel>
 return <Panel title="Документы магазина">{detail?.shop.length?detail.shop.map(h=><details key={h.id}><summary>№ {h.id} · {time(h.at)} · {h.modeName} · статус {h.status} · признак возврата {h.returnFlag}</summary><DataTable heads={['Товар','Количество','Цена','Сумма строк']} rows={detail.lines.filter(l=>l.headId===h.id).map(l=>[itemName(db,l.itemId),fmt(l.quantity,3),rub(l.price*100),rub(l.total*100)])}/></details>):<div className="empty">Документов нет</div>}</Panel>
}
function Shop({c}){
 const {db,s}=c,cat=db.catalog
 const [tab,set]=useState(receivingDesk&&c.can('bills.view')?'Приходы':'Каталог'),[q,search]=useState(''),[price,choosePrice]=useState(''),[warehouse,chooseWarehouse]=useState('')
 const match=x=>[x.name,x.item,x.fullName,x.ext,x.group,x.barcode,...(x.codes||[])].join(' ').toLowerCase().includes(q.trim().toLowerCase())
 const goods=db.items.filter(match)
 const index=new Map((cat?.items||[]).map(x=>[x.item,x]))
 const remote=(cat?.items||[]).filter(match).sort((a,b)=>a.name.localeCompare(b.name,'ru'))
 const stock={}
 for(const x of db.stock){
   const key=x.item+'-'+x.warehouse;stock[key]??={...x,qty:0};stock[key].qty+=Number(x.qty)
 }
 const amounts=(cat?.stock||[]).filter(x=>(!warehouse||warehouse==x.warehouse)&&match(index.get(x.item)||x))
 const qty=v=>v==null?'—':fmt(v/1000,3)
 const stale=cat&&Date.now()-Date.parse(cat.received)>900000
 const tabs=<Tabs list={['Каталог','Сканер','Склад',...(c.can('bills.view')?['Приходы']:[]),'Документы ТОПАЗа']} active={tab} set={v=>{set(v);search('')}}/>
 if(tab==='Сканер')return <>{tabs}<Scanner c={c} Panel={Panel}/></>
 if(tab==='Приходы')return <>{tabs}<Bills Dialog={Dialog} c={c} api={api} catalog={cat} today={today} Panel={Panel} DataTable={DataTable}/></>
 return <>{tabs}
 {tab!=='Документы ТОПАЗа'&&<div className="shop-tools">
 <div>{cat?<><Badge type={stale?'warn':'ok'}>{stale?'Данные устарели':'ТОПАЗ'}</Badge> Снимок от {date(cat.captured)} · {time(cat.captured)} · Карточек {cat.items.length}</>:<><Badge type="warn">Нет выгрузки</Badge> Ожидаем каталог от воркера {db.me.owner&&<button className="link" onClick={()=>c.go('settings')}>Настройки</button>}</>}</div>
 <SearchBox q={q} set={search}/></div>}
 {tab==='Каталог'&&c.can('items.edit')&&!c.editItems&&<p className="note">Для изменения товаров при включённом обмене требуется право отправки в ТОПАЗ.</p>}
 {tab==='Каталог'?<>
 {cat&&<Panel cls="shop-data" title="Товары ТОПАЗа" action={<select aria-label="Вид цены" value={price} onChange={e=>choosePrice(e.target.value)}><option value="">Все виды цен</option>{Object.entries(cat.prices).map(([id,name])=><option key={id} value={id}>{name} · № {id}</option>)}</select>}>
 <DataTable heads={['Наименование','ID','Штрихкоды','Ед.','Вид цены','Цена','']} rows={remote.map(x=>{
 const prices=x.prices.filter(p=>!price||p.type==price)
 return [<div className="shop-name"><b>{x.name}</b>{(x.group||x.service)&&<small>{[x.group,x.service?'Услуга':''].filter(Boolean).join(' · ')}</small>}</div>,x.item,x.codes.length?x.codes.map(code=><div key={code}>{code}</div>):'—',x.unit||'—',prices.length?prices.map((p,i)=><div key={i}>{cat.prices[p.type]}</div>):'—',prices.length?prices.map((p,i)=><div key={i}><b>{p.price==null?'—':rub(p.price)}</b></div>):'—',c.editItems&&!x.service&&<button className="link" onClick={()=>c.open({type:'item',row:x,priceType:price||undefined})}>Цена и коды</button>]
 })} empty={q?'Ничего не найдено':'Каталог ТОПАЗа пуст'}/>
 {(cat.unmatched.codes>0||cat.unmatched.prices>0)&&<p className="footnote">Без карточки товара · штрихкодов {cat.unmatched.codes}, цен {cat.unmatched.prices}</p>}
 </Panel>}
 <PendingProducts {...{c,api,Panel,DataTable,match,rub}}/><Panel title="Карточки кабинета" action={c.editItems&&<button className="primary" onClick={()=>c.open({type:'product'})}><Plus/>Товар</button>}><DataTable heads={['Наименование','ID ТОПАЗа','Штрихкоды','Ед.','Цена продажи','Сверка с ТОПАЗом','']} rows={goods.map(x=>[x.name,x.item,x.codes?.join(', ')||x.barcode||'—',x.unit,<div>{rub(x.price)}<small>{cat?.prices[x.price_type]}</small></div>,<RetailStatus item={x} remote={index.get(x.item)}/>,c.editItems&&<button aria-label="Изменить"><Pencil/></button>])} onRow={c.editItems?i=>c.open({type:'item',row:goods[i]}):undefined} empty={q?'Ничего не найдено':'Здесь появятся товары, созданные вручную'}/></Panel></>
 :tab==='Склад'?<>
 {cat&&<Panel cls="shop-data" title="Остатки ТОПАЗа" action={<select aria-label="Склад" value={warehouse} onChange={e=>chooseWarehouse(e.target.value)}><option value="">Все склады</option>{Object.entries(cat.warehouses).map(([id,name])=><option key={id} value={id}>{name} · № {id}</option>)}</select>}>
 <div className="shop-info"><Badge type="warn">Нужна сверка</Badge> Сравните оба регистра с отчётом ТОПАЗа на время снимка. Каждая колонка показана отдельно. Прочерк означает отсутствие записи.</div>
 <DataTable heads={['Товар','ID','Склад','Ед.','rgItemRests','rgItemRestsChange']} rows={amounts.map(x=>[<b className="shop-name">{index.get(x.item)?.name||'Товар без карточки'}</b>,x.item,cat.warehouses[x.warehouse],index.get(x.item)?.unit||'—',qty(x.rests),qty(x.changes)])} empty={q?'Ничего не найдено':'Нет строк по выбранному складу'}/>
 </Panel>}
 <Panel title="Остатки по ручным движениям" action={c.can("stock.edit")&&<button className="primary" disabled={!db.goods.length} onClick={()=>c.open({type:'stock'})}><Plus/>Движение</button>}>
 <DataTable heads={['Товар','Склад ID','Количество']} rows={Object.values(stock).map(x=>[itemName(db,x.item),x.warehouse,fmt(x.qty/1000,3)])} empty="Ручных движений пока нет"/></Panel>
 <Panel title="Журнал движений"><DataTable heads={['Дата','Товар','Склад ID','Операция','Основание','Количество']} rows={db.stock.map(x=>[date(x.date),itemName(db,x.item),x.warehouse,stockKind[x.kind],x.reference,fmt(x.qty/1000,3)])}/></Panel><p className="note">Продажи ТОПАЗа не уменьшают эти остатки, пока не сверены статусы документов.</p></>
 :s?<><ShiftNav c={c}/><ShopDocs c={c}/><p className="note">Статусы и возвраты требуют сверки. Суммы строк не включены в выручку.</p></>:<Panel title="Документы ТОПАЗа"><div className="empty">Смены ещё не получены</div></Panel>}</>
}
function Partners({c}){
 const {db,open}=c
 const [tab,set]=useState('Балансы')
 return <>
 <div className="metrics triple">{[['Начислено по ведомостям',sum(db.partners,'charged')],['К погашению',db.partners.reduce((a,p)=>a+Math.max(0,balance(p)),0)],['Требует сверки',sum(db.review,'amount')]].map(([k,v])=><div key={k} className="metric"><div>{k}</div><strong>{rub(v)}</strong></div>)}</div>
 <Tabs list={['Балансы','Начисления','На проверке','Погашения']} active={tab} set={set}/>
 {tab==='Балансы'?<Panel title="Контрагенты" action={c.can("partners.edit")&&<button className="primary" onClick={()=>open({type:'partner'})}><Plus/>Контрагент</button>}><DataTable heads={['Название','ID','На начало','Начислено','Погашено','Баланс','']} rows={db.partners.map(p=>[c.can("partners.edit")?<button className="link" onClick={()=>open({type:'partner',row:p})}>{p.name}<Pencil/></button>:p.name,p.pid,rub(p.opening),rub(p.charged),rub(p.paid),<b>{rub(balance(p))}</b>,c.can("payments.add")&&<button className="outlined" onClick={()=>open({type:'payment',row:p})}>Внести оплату</button>])} empty="Добавьте контрагента или подключите воркер для загрузки ведомостей"/></Panel>
 :tab==='Начисления'?<Panel title="Сверенные начисления"><DataTable heads={['Контрагент','Смена','Заказ ID','Начисление']} rows={db.charges.map(x=>[party(db,x.partnerId),x.number,x.orderId,rub(x.amount)])}/></Panel>
 :tab==='На проверке'?<Panel title="Не включены в долг"><DataTable heads={['Смена','Контрагент','Заказы','Причина','Сумма']} rows={db.review.map(x=>[x.number||x.sid,party(db,x.partnerId),x.count,reason[x.reason]||x.reason,rub(x.amount)])}/></Panel>
 :<Panel title="Погашения"><DataTable heads={['Дата','Контрагент','Документ','Сумма','']} rows={db.payments.map(p=>[date(p.paid),party(db,p.pid),p.note||'—',rub(p.amount),p.voided?'Отменено':c.can('payments.void')&&<button className="link" onClick={()=>open({type:'void',row:p})}>Отменить</button>])}/></Panel>}
 <p className="note">Баланс складывается из начального долга и сверенных начислений за вычетом оплат. Отрицательный баланс означает аванс.</p></>
}
function CatalogTrial(){
 const [trial,show]=useState({}),[error,warn]=useState(''),[busy,lock]=useState(false),[copied,mark]=useState(false)
 const {code,expires,waiting,result}=trial
 useEffect(()=>{
   let active=true
   async function refresh(){
     try{
       const state=await api('/api/catalog-trial')
       if(active){show(old=>state.waiting?{...old,...state}:state);warn('')}
     }catch(e){if(active)warn(e.message)}
   }
   if(!busy)refresh()
   let timer=waiting&&!busy?setInterval(refresh,4000):null
   return ()=>{active=false;clearInterval(timer)}
 },[waiting,busy])
 async function issue(){
   lock(true);warn('');mark(false)
   try{const response=await api('/api/catalog-trial',{});show({...response,waiting:true})}
   catch(e){warn(e.message)}finally{lock(false)}
 }
 return <Panel title="Тестовая отправка" action={result?<Badge type="ok">{result.demo?'Пример принят':'Пакет принят'}</Badge>:waiting?<Badge type="warn">Ждём пакет</Badge>:null}>
 <div className="settings">
 {result?<><p>{result.demo?'Проверка на вымышленных товарах':'Проверка магазина'} · {date(result.received)} · {time(result.received)}</p>
 <div className="trial-report">{[['Карточки',result.items],['Штрихкоды',result.codes],['Цены',result.prices],['Виды цен',result.priceTypes],['Склады',result.warehouses],['Без цены',result.noPrice],['Строки rgItemRests',result.rests],['Строки rgItemRestsChange',result.changes]].map(([label,value])=><div key={label}>{label}<b>{value}</b></div>)}</div>
 <p>Повторяющихся кодов у разных товаров — {result.duplicates}. Строк без карточки — {result.unmatched}.</p>
 {(!result.items||!result.prices||!(result.rests+result.changes))&&<Badge type="warn">Есть пустые разделы</Badge>}
 <p className="note">Рабочие данные не изменились. Сводка доступна 30 минут. Остатки требуют сверки с отчётом ТОПАЗа.</p></>
 :<><p>На компьютере АЗС запустите <code>Test-send.cmd</code> из архива 0.3.1. После чтения базы получите код и вставьте его в окно программы.</p>
 <p className="note">Проверка выполняется один раз без установки службы. В рабочий учёт данные не попадут.</p></>}
 {code&&waiting&&<><div className="trial-code"><code>{code}</code><button className="outlined" onClick={async()=>{try{await navigator.clipboard.writeText(code);mark(true)}catch{warn('Выделите код и скопируйте вручную')}}}>{copied?<Check/>:<Copy/>}{copied?'Скопировано':'Скопировать'}</button></div><p className="note">Код действует 10 минут, до {time(expires*1000)}. Результат появится здесь автоматически.</p></>}
 {waiting&&!code&&<p>Если код не сохранился, получите новый. Прежний перестанет действовать.</p>}
 <button disabled={busy} className={waiting?'link':'primary'} onClick={issue}>{waiting?'Получить новый код':result?'Повторить проверку':'Получить код'}</button>
 {error&&<p role="alert">{error}</p>}
 </div></Panel>
}
function WritePanel({c}){
 const {outbound,writer_seen,jobs}=c.db.site
 const [busy,lock]=useState(false),[error,set]=useState('')
 async function action(url,body,message){
   if(!confirm(message))return
   lock(true);set('')
   try{await api(url,body);await c.reload()}catch(e){set(e.message)}finally{lock(false)}
 }
 return <Panel title="Запись в ТОПАЗ" action={<Badge type={outbound?'ok':'warn'}>{outbound?'Включена':'Выключена'}</Badge>}>
  <div className="settings"><p>Последний опрос <b>{writer_seen?new Date(writer_seen).toLocaleString('ru-RU'):'нет связи с модулем записи'}</b></p>
   <p>Служба «Соло · Приёмка» на ПК с ТОПАЗом передаёт товары, приходы, цены и штрихкоды. На втором компьютере достаточно браузера. Удаление кодов в кабинете не удаляет их на кассе.</p>
   <button className="primary" disabled={busy||(!outbound&&!writer_seen)} onClick={()=>action('/api/outbound',{enabled:!outbound},outbound?
    'Остановить выдачу заданий? Начатая операция может завершиться.':'После проверки на копии включить запись в ТОПАЗ? Будут отправлены оставшиеся задания и новые изменения.')}>{outbound?'Приостановить запись':'Включить запись'}</button>
   {error&&<p role="alert">{error}</p>}
  </div>
  <DataTable heads={['Создано','Задание','Статус','Результат','']} empty="Заданий пока нет" rows={jobs.map(j=>[
   new Date(j.created).toLocaleString('ru-RU'),(j.kind==='bill'?'Приход ID ':j.kind==='product'?'Новая карточка № ':'Товар ID ')+j.target,
   ({queued:'В очереди',sending:'Передано',done:'Записано',failed:'Ошибка'})[j.status],
   <span className="shop-name">{j.result||'—'}</span>,j.status==='failed'&&<button className="link" disabled={!outbound||busy}
    onClick={()=>action('/api/jobs/'+j.job+'/retry',{},'Повторить задание с тем же идентификатором?')}>Повторить</button>
  ])}/>
 </Panel>
}
function SiteList({c}){
 return <div className="site-list">
  {c.db.sites.map(s=><button type="button" key={s.id} className={s.id===c.db.site.id?'selected':''}
    onClick={()=>s.id===c.db.site.id?c.open(null):switchSite(s.id)}>
   <Fuel/><span>{s.name}</span>{s.id===c.db.site.id?<Check/>:<ChevronRight/>}
  </button>)}
  {c.db.me.owner&&<button type="button" className="link" onClick={()=>c.open({type:'stations'})}><Plus/>Добавить АЗС</button>}
 </div>
}
function SettingsPage({c}){
 const site=c.db.site
 if(!c.db.me.owner)return <WritePanel c={c}/>
 return <><Panel title="Мои АЗС" action={<button className="outlined" onClick={()=>c.open({type:'station',row:site})}><Pencil/>Переименовать текущую</button>}><SiteList c={c}/></Panel>
 <WritePanel c={c}/>
 <RetailSync {...{site,api,Panel,DataTable,Badge}}/>
 <CatalogTrial/>
 <Panel title="Воркер ТОПАЗа" action={<Badge type={site.seen?'ok':'warn'}>{site.seen?'Данные получены':site.worker?'Ожидает отправки':'Не подключён'}</Badge>}>
 <div className="settings"><p>ID станции <b>{site.worker||'не назначен'}</b></p><p>Последний пакет <b>{site.seen?date(site.seen)+' · '+time(site.seen):'ещё не получен'}</b></p>
 <p>Каталог магазина <b>{c.db.catalog?date(c.db.catalog.received)+' · '+time(c.db.catalog.received)+' · карточек '+c.db.catalog.items.length:'ещё не получен'}</b></p>
 <p>Адрес API <code>{location.origin}</code></p>
 <ol><li>Установите воркер 0.3.2 на компьютере АЗС. В архиве запустите <code>Connect.cmd</code> от администратора и скопируйте ID станции.</li><li>Укажите этот ID при выпуске токена. Сохраните токен сразу после создания.</li><li>В окне подключения подтвердите адрес API, введите токен и YES. Воркер отправит смены и каталог. Магазин обновляется каждые пять минут.</li></ol>
 <button className="primary" onClick={()=>c.open({type:'link',row:site})}>{site.worker?'Заменить токен':'Подключить воркер'}</button></div>
 </Panel></>
}
const fields={
 partner:[['pid','ID контрагента в ТОПАЗе','id'],['name','Название'],['opening','Начальный долг, ₽','signed']],
 payment:[['paid','Дата платежа','date'],['amount','Сумма, ₽','money'],['note','Номер документа или комментарий','optional']],
 stock:[['kind','Операция','kind'],['item','Товар','goods'],['warehouse','ID склада','id'],['date','Дата','date'],['qty','Количество','qty'],['reference','Основание']],
 stations:[['name','Название новой АЗС']],station:[['name','Название станции']],link:[['worker','ID станции из воркера','worker']]
}
const names={partner:'Контрагент',payment:'Внести оплату',stock:'Складское движение',stations:'Добавить АЗС',station:'Название станции',link:'Токен воркера',payments:'Способы оплаты',void:'Отменить погашение?'}
function Editor({c}){
 const {type,row={}}=c.modal
 const [busy,set]=useState(false),[error,err]=useState(''),[token,secret]=useState(''),[copied,copy]=useState(false)
 const [key]=useState(()=>crypto.randomUUID())
 const close=()=>c.open(null)
 const defaults={opening:0,warehouse:2,date:today(),paid:today(),unit:'шт.',...row}
 async function submit(e){
  e.preventDefault();if(busy)return;set(true);err('')
  try{
   const body=Object.fromEntries(new FormData(e.target))
   if(type==='payment')body.pid=row.pid
   if(['payment','stock'].includes(type))body.request_id=key
   for(let k of ['opening','amount','price','qty'])if(body[k]!=null)body[k]=Math.round(Number(body[k].replace(',','.'))*(k==='qty'?1000:100))
   let res=await api('/api/'+(type==='void'?'payments/'+row.id+'/void':type),body)
   if(type==='stations'){switchSite(res.id,'#settings');return}
   if(res.token)secret(res.token);else close()
   await c.reload()
  }catch(x){err(x.message)}finally{set(false)}
 }
 return <Dialog close={close} title={names[type]}>
 {type==='payments'?<><DataTable heads={['Оплата','Заказы','Литры','Сумма']} rows={c.s.groups.map(g=>[g.name,g.count,fmt(g.volume/100),rub(g.amount)])}/><p className="note">По ведомости и «Без чека» учитываются отдельно. Здесь показана стоимость отпуска по заказам.</p></>
 :token?<><p>Скопируйте токен сейчас. Повторно посмотреть его нельзя.</p><code className="token">{token}</code><button className="primary" onClick={async()=>{try{await navigator.clipboard.writeText(token);copy(true)}catch{err('Выделите токен и скопируйте вручную')}}}>{copied?<Check/>:<Copy/>}{copied?'Скопировано':'Скопировать'}</button>{error}</>
 :<form onSubmit={submit}>{type==='stations'&&<p>Откроются настройки новой станции. Подключите её воркер и назначьте сотрудникам доступ.</p>}{type==='payment'&&<b>{row.name}</b>}{type==='void'&&<p>{party(c.db,row.pid)} · {rub(row.amount)}. Баланс пересчитается, запись сохранится в истории.</p>}{type==='link'&&row.worker&&<p>Прежний токен перестанет работать. Обновите токен на станции.</p>}
 {fields[type]?.map(([k,label,t])=><label key={k}>{label}
 {t==='kind'?<select name={k}>{Object.entries(stockKind).map(([v,n])=><option key={v} value={v}>{n}</option>)}</select>:t==='goods'?<select name={k}>{c.db.goods.map(i=><option key={i.item} value={i.item}>{i.name} · № {i.item}</option>)}</select>:
 <input name={k} required={t!=='optional'} type={t==='date'?'date':'text'} readOnly={!!row[k]&&['pid','item'].includes(k)} inputMode={['money','signed','qty','id'].includes(t)?'decimal':undefined} pattern={t==='id'?'[1-9][0-9]*':t==='money'?'[0-9]+([.,][0-9]{1,2})?':t==='signed'?'-?[0-9]+([.,][0-9]{1,2})?':t==='qty'?'[0-9]+([.,][0-9]{1,3})?':t==='worker'?'[a-fA-F0-9]{32}':undefined} defaultValue={defaults[k]!=null&&['money','signed'].includes(t)?defaults[k]/100:defaults[k]??''}/>}</label>)}
 {error&&<p role="alert">{error}</p>}
 <button disabled={busy} className="primary">{busy?'Сохраняем…':type==='link'?'Выпустить токен':type==='void'?'Подтвердить отмену':'Сохранить'}</button></form>}
 </Dialog>
}
function App(){
 const [db,dbSet]=useState(),[id,choose]=useState(),[requested,nav]=useState(location.hash.slice(1)||'overview'),[modal,open]=useState(null),[menu,toggle]=useState(false),[loading,load]=useState(false),[error,set]=useState(''),[detail,show]=useState()
 async function reload(manual=false){
   if(manual)load(true)
   try{
     const data=await api('/api/dashboard')
     stationHeaders['X-Station-Id']=String(data.site.id)
     data.goods=[...new Map([...(data.catalog?.items||[]),...data.items].map(x=>[x.item,x])).values()].filter(x=>x.item>0).sort((a,b)=>a.name.localeCompare(b.name,'ru'))
     dbSet(data);set('')
   }catch(e){if(e.status===401){open(null);show(null);choose(undefined);toggle(false);dbSet(null)}else if(e.status===403&&selectedSite){location.replace('/'+location.hash)}else set(e.message)}finally{if(manual)setTimeout(()=>load(false),400)}
 }
 useEffect(()=>{reload();let change=()=>nav(location.hash.slice(1)||'overview');window.addEventListener('hashchange',change)
 let interval=setInterval(()=>{if(!document.hidden&&db)reload()},30000)
 return ()=>{clearInterval(interval);window.removeEventListener('hashchange',change)}},[!!db])
 const can=right=>!!db?.me?.rights.includes(right)
 const owner=!!db?.me?.owner
 const allowed={overview:can('reports.view'),summary:can('reports.view'),shifts:can('reports.view'),fuel:can('fuel.view'),shop:can('shop.view'),partners:can('partners.view'),staff:owner,audit:can('audit.view'),settings:owner||can('topaz.manage')}
 const visible=pages.filter(([p])=>allowed[p]===true)
 const page=allowed[requested]===true?requested:visible[0]?.[0]||'none'
 const s=db?.shifts.find(x=>x.id===id)||db?.shifts[0]
 const detailKey=[s?.id,s?.revision,page].join('/')
 useEffect(()=>{
  if(loading||!s?.revision||!['fuel','shop'].includes(page))return
  let mounted=true
  api('/api/shifts/'+s.id).then(x=>{if(mounted)show({key:detailKey,data:x.data})})
   .catch(e=>{if(mounted)show({key:detailKey,error:e.message})})
  return ()=>{mounted=false}
 },[detailKey,db?.site.id,loading])
 if(db===undefined)return <div className="login">{error?<button onClick={()=>reload()}>Повторить загрузку</button>:<Brand/>}</div>
 if(!db)return <Login reload={reload}/>
 function go(p){location.hash=p;nav(p);toggle(false);window.scrollTo(0,0)}
 const sendAllowed=!db.site.outbound||can('topaz.send')
 const c={db,s,go,pick:x=>choose(x.id),open,modal,detail:detail?.key===detailKey?detail.data:null,reload,can,editItems:can('items.edit')&&sendAllowed,createBills:can('bills.create')&&sendAllowed}
 const Page=({shifts:Shifts,shop:Shop,fuel:FuelPage,partners:Partners,settings:SettingsPage})[page]||Overview
 const title=page==='none'?'Доступ ограничен':page==='overview'?'Обзор смены':pages.find(i=>i[0]===page)?.[1]||'Обзор'
 return <div className="shell">
 <header><button className="burger" aria-label="Меню" onClick={()=>toggle(true)}><Menu/></button><Brand/><button className="station" disabled={!owner&&db.sites.length===1} onClick={()=>open({type:'choose-site'})}><Fuel/><span>{db.site.name}</span>{(owner||db.sites.length>1)&&<ChevronDown/>}</button>
 <div className="status">{['staff','audit','summary','settings','partners','none'].includes(page)?null:page==='shop'&&db.catalog?<><Radio/>Каталог · {time(db.catalog.received)}</>:s?.revision?<><Radio/>Снимок {date(s.received)} · {time(s.received)}</>:<><FileText/>Данные из файла</>}</div><button className="refresh" aria-label="Обновить" title="Обновить" onClick={()=>reload(true)}><RotateCw className={loading?'spin':''}/></button></header>
 {menu&&<button aria-label="Закрыть меню" className="shade" onClick={()=>toggle(false)}/>}
 <aside className={menu?'visible':''}><Brand/><div className="navlabel">Управление</div><nav>{visible.map(([p,n,Icon])=><button key={p} onClick={()=>go(p)} className={p===page?'active':''}><Icon/>{n}</button>)}</nav>
 <div className="bottom">{owner&&<button className="connection" onClick={()=>go('settings')}><Radio/><span>Воркер ТОПАЗа<small><i className={db.site.seen?'green':''}/>{db.site.seen?'Пакет '+date(db.site.seen):db.site.worker?'Ожидание данных':'Не подключён'}</small></span><ChevronRight/></button>}
 {!owner&&<button className="link own-password" onClick={()=>open({type:'password'})}><KeyRound/>Сменить пароль</button>}
 <div className="account"><div className="avatar">{db.me.name[0].toUpperCase()}</div><span>{db.me.name}<small>{db.me.role}</small></span><button aria-label="Выйти" title="Выйти" onClick={async()=>{await api('/logout',{});location.reload()}}><LogOut/></button></div></div></aside>
 <div className="body">
 <main>{page!=='summary'&&<div className="heading"><h1>{title}</h1>{['overview','fuel'].includes(page)&&<ShiftNav c={c}/>}</div>}
 {error&&<p role="alert">{error}</p>}
 {detail?.key===detailKey&&detail.error?<p role="alert">{detail.error} <button className="link" onClick={()=>reload(true)}>Повторить загрузку</button></p>:page==='none'?<p>Попросите владельца назначить права доступа.</p>:page==='summary'?<Summary {...{db,can,api,downloadCsv,Dialog,Panel,fmt}}/>:page==='audit'?<Audit {...{db,api,Panel}}/>:page==='staff'?<Staff {...{api,Panel,Dialog,Tabs,Badge,SearchBox}}/>:!s&&['overview','fuel'].includes(page)?<Panel title="Нет смен">{owner&&<button className="link" onClick={()=>go('settings')}>Подключить воркер</button>}</Panel>:<Page c={c}/>}</main></div>
 {modal?.type==='choose-site'?<Dialog title="Выберите АЗС" close={()=>open(null)}><SiteList c={c}/></Dialog>:modal?.type==='password'?<PasswordForm api={api} Dialog={Dialog} close={()=>open(null)}/>:modal?.type==='product'?<NewProduct {...{c,api,Dialog}} code={modal.code} close={()=>open(null)} created={modal.created}/>:modal?.type==='item'?<RetailEditor c={c} Dialog={Dialog} api={api}/>:modal&&<Editor c={c}/>}</div>
}
createRoot(document.getElementById('root')).render(<App/>)
