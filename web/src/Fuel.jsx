import React,{useId,useState} from 'react'
import {Banknote,ChevronLeft,ChevronRight,CreditCard,FileText,ReceiptText,Database,ChevronDown,TriangleAlert} from 'lucide-react'
import {levels,gradeColor,refuels,hundredths,totals} from './fuel-data.mjs'
import './fuel.css'

// Cylindrical glass with a liquid surface at the actual fraction of rated capacity.
function Barrel({fraction,color}){
 const id=useId().replace(/[^a-z0-9_-]/gi,'')
 const paint=name=>'url(#'+id+name+')'
 const top=15,bottom=119
 const y=bottom-(bottom-top)*Math.min(1,Math.max(0,fraction))
 return <svg className="barrel" viewBox="0 0 116 138" aria-hidden="true" style={{color}}>
  <defs>
   <linearGradient id={id+'glass'}>
    <stop stopColor="#d2d3d4"/><stop offset=".18" stopColor="#f9f9f9"/>
    <stop offset=".48" stopColor="#eff0f0"/><stop offset=".85" stopColor="#e4e6e8"/><stop offset="1" stopColor="#c6c8cb"/>
   </linearGradient>
   <linearGradient id={id+'fluid'}>
    <stop stopColor="#000" stopOpacity=".14"/><stop offset=".17" stopColor="white" stopOpacity=".16"/>
    <stop offset=".43" stopColor="white" stopOpacity=".02"/><stop offset=".82" stopColor="#000" stopOpacity=".06"/><stop offset="1" stopColor="#000" stopOpacity=".22"/>
   </linearGradient>
   <linearGradient id={id+'rim'}>
    <stop stopColor="#a3a5a9"/><stop offset=".16" stopColor="#fbfbfb"/><stop offset=".51" stopColor="#cfd1d2"/>
    <stop offset=".8" stopColor="#aeb0b1"/><stop offset="1" stopColor="#949798"/>
   </linearGradient>
  </defs>
  <ellipse cx="58" cy="127" rx="43" ry="7" fill="#25221e" opacity=".08"/>
  <path d="M12 15v104a46 10 0 0 0 92 0V15Z" fill={paint('glass')}/>
  {fraction>0&&<>
   <path d={`M12 ${y}V119a46 10 0 0 0 92 0V${y}Z`} fill="currentColor"/>
   <path d={`M12 ${y}V119a46 10 0 0 0 92 0V${y}Z`} fill={paint('fluid')}/>
   <ellipse cx="58" cy={y} rx="46" ry="10" fill="currentColor"/>
   <ellipse cx="58" cy={y} rx="46" ry="10" fill="white" fillOpacity=".30" stroke="#fff" strokeOpacity=".65"/>
  </>}
  <path d="M25 25v96" stroke="white" strokeWidth="6" strokeLinecap="round" opacity=".29"/>
  {[15,119].map(h=><path key={h} d={`M10 ${h} a48 10 0 0 0 96 0v4a48 10 0 0 1-96 0Z`} fill={paint('rim')} stroke="#a3a5a8" strokeWidth=".55"/>)}
  <ellipse cx="58" cy="15" rx="48" ry="10" fill={fraction>=1?'none':'#f9f9f9'} stroke="#b8babc"/>
  <ellipse cx="58" cy="15" rx="41" ry="6.8" fill={fraction>=1?'none':paint('glass')} stroke="#fff"/>
  {[42,90].map(h=><path key={h} d={`M12 ${h} a46 10 0 0 0 92 0`} fill="none" stroke="#fff" strokeOpacity=".55" strokeWidth="1.5"/>)}
  {Array.from({length:9},(_,i)=><path key={i} d={`M98 ${32+i*10.4}h-${i===4?11:5}`} stroke="#312619" strokeOpacity=".42" strokeWidth="1.5" strokeLinecap="round"/>)}
 </svg>
}

function Gauge({tank:t,selected,onPick,fmt,lit}){
 const alert=t.balance<0||t.fraction>1
 const color=gradeColor(t.grade)
 const pct=t.fraction===null?'':fmt(100*t.fraction,1)+' %'
 const content=<>
  <span className="tank-title"><b>{t.grade}</b><span>№ {t.number}</span></span>
  <span className="tank-graphic">
   <Barrel fraction={t.fraction} color={color}/>
   <b className="tank-pct">{pct||'—'}</b>
  </span>
  <span className="tank-value"><strong>{lit(t.balance)}</strong>
   <small>{t.capacity?'из '+fmt(t.capacity,0)+' л':'Объём не задан'}</small>
   {alert&&<small className="level-alert"><TriangleAlert/>{t.balance<0?'Ниже нуля':'Сверх объёма'}</small>}
  </span>
 </>
 const props={className:'tank-gauge',style:{'--fuel':color}}
 return onPick?<button {...props} aria-pressed={selected} title={'Заправки из резервуара № '+t.number}
  onClick={()=>onPick(selected?'':String(t.id))}>{content}</button>:<div {...props}>{content}</div>
}

export function FuelLevels({c,Panel,DataTable,fmt,lit,tankId,onPick}){
 const tanks=levels(c.db.site.id,c.s.tanks)
 const total=tanks.reduce((a,t)=>a+t.balance,0)
 return <Panel cls="fuel-levels" title="Остатки топлива" action={tanks.length>0&&<div className="tank-total">По расчёту <b>{lit(total)}</b></div>}>
  {!tanks.length?<div className="empty">Нет данных по резервуарам в этой смене</div>:<>
   <div className="tank-grid">{tanks.map(t=><Gauge key={t.id} tank={t} selected={String(t.id)===tankId} {...{onPick,fmt,lit}}/>)}</div>
   <div className="tank-footer">
    <details>
     <summary>Движение и замеры <ChevronDown/></summary>
     <DataTable heads={['Резервуар','Топливо','На начало, л','Приём, л','Отпуск, л','Расчётный остаток, л','Замер, л']} rows={tanks.map(t=>[
      <span className="tank"><Database/>№ {t.number}</span>,<span className="type"><i style={{background:gradeColor(t.grade)}}/>{t.grade}</span>,
      fmt(t.start),fmt(t.received),fmt(t.pumped),<b>{fmt(t.balance/100)}</b>,t.measured==null?'—':fmt(t.measured)
     ])}/>
    </details>
    {!onPick&&c.can('fuel.view')&&<button className="link" onClick={()=>c.go('fuel')}>История заправок<ChevronRight/></button>}
   </div>
  </>}
 </Panel>
}

const modeIcons=new Map([['Наличные',Banknote],['Ведомость',FileText],['Картой',CreditCard]])
const pageSize=20
function History({c,Panel,tankId,setTank,lit,rub,page,choosePage}){
 const [mode,chooseMode]=useState('')
 const {s,detail}=c
 const tanks=levels(c.db.site.id,s.tanks)
 const index=new Map(tanks.map(t=>[t.id,t]))
 const list=refuels(detail?.fuel||[])
 const methods=[...new Set(list.map(o=>o.modeName))].sort((a,b)=>a.localeCompare(b,'ru'))
 const rows=list.filter(o=>(!tankId||String(o.tankId)===tankId)&&(!mode||o.modeName===mode))
 const total=totals(rows)
 const pages=Math.max(1,Math.ceil(rows.length/pageSize))
 const current=Math.min(pages,page)
 const visible=rows.slice((current-1)*pageSize,current*pageSize)
 const empty=!s.revision?'В сводке этой смены нет отдельных заправок.':!detail?'Загрузка заправок…':
  tankId||mode?'Нет заправок по выбранным фильтрам.':'В этой смене пока нет завершённых заправок.'
 return <Panel cls="refuels" title="История заправок" action={!!s.revision&&<div className="refuel-filters">
  <select aria-label="Резервуар" value={tankId} onChange={e=>setTank(e.target.value)}>
   <option value="">Все резервуары</option>
   {tanks.map(t=><option key={t.id} value={t.id}>№ {t.number} · {t.grade}</option>)}
  </select>
  <select aria-label="Тип оплаты" value={mode} onChange={e=>{chooseMode(e.target.value);choosePage(1)}}>
   <option value="">Все типы оплаты</option>
   {methods.map(name=><option key={name}>{name}</option>)}
  </select>
 </div>}>
 {visible.length?<><div className="refuel-sum" aria-live="polite">
  <span>Заправок <b>{rows.length}</b></span><span>Отпущено <b>{lit(total.volume)}</b></span><span>Сумма <b>{rub(total.amount)}</b></span>
 </div>
 <table className="refuel-table">
  <thead><tr><th>Время</th><th>Заказ</th><th>Топливо</th><th>Резервуар</th><th>Отпущено</th><th>Сумма</th><th>Тип оплаты</th></tr></thead>
  <tbody>{visible.map(o=>{
   const t=index.get(o.tankId),Icon=modeIcons.get(o.modeName)||ReceiptText
   const date=o.at.slice(0,10).split('-').reverse().join('.')
   return <tr key={o.id??[o.at,o.number,o.tankId].join('-')}>
    <td><time dateTime={o.at}>{o.at.slice(11,19)}<small>{date}</small></time></td>
    <td>№ {o.number}</td>
    <td><span className="type"><i style={{background:t?gradeColor(t.grade):'#9c9b99'}}/>{t?.grade||'—'}</span></td>
    <td>{t?'№ '+t.number:'ID '+o.tankId}</td>
    <td>{lit(hundredths(o.volume))}</td><td><b>{rub(hundredths(o.amount))}</b></td>
    <td><span className="payment-method"><Icon/>{o.modeName||'Не указан'}</span></td>
   </tr>
  })}</tbody>
 </table>
 {pages>1&&<div className="audit-pages">
  <button className="outlined" disabled={current===1} aria-label="Предыдущие заправки" onClick={()=>choosePage(current-1)}><ChevronLeft/></button>
  {current} из {pages}
  <button className="outlined" disabled={current===pages} aria-label="Следующие заправки" onClick={()=>choosePage(current+1)}><ChevronRight/></button>
 </div>}</>:<div className="empty" role="status">{empty}</div>}
 </Panel>
}

export function FuelShift(props){
 const [tankId,chooseTank]=useState(''),[page,choosePage]=useState(1)
 const setTank=id=>{chooseTank(id);choosePage(1)}
 return <>
  <FuelLevels {...props} tankId={tankId} onPick={setTank}/>
  <History {...props} {...{tankId,setTank,page,choosePage}}/>
 </>
}
