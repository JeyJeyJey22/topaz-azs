import React,{useEffect,useState} from 'react'
import {ChartColumn,Check,ChevronDown,Download,Fuel,MapPin,ReceiptText,Wallet,Info} from 'lucide-react'
import {gradeColor} from './fuel-data.mjs'
import './summary.css'

function iso(day){
 return [day.getFullYear(),String(day.getMonth()+1).padStart(2,'0'),String(day.getDate()).padStart(2,'0')].join('-')
}
function period(key){
 const end=new Date(),start=new Date(end)
 if(key==='Вчера'){start.setDate(start.getDate()-1);end.setDate(end.getDate()-1)}
 if(key==='7 дней')start.setDate(start.getDate()-6)
 if(key==='Этот месяц')start.setDate(1)
 return {from:iso(start),to:iso(end)}
}
function SitePicker({sites,chosen,onApply,close,Dialog}){
 const all=sites.map(s=>s.id)
 const [ids,set]=useState(chosen??all)
 function toggle(id){set(current=>current.includes(id)?current.filter(x=>x!==id):[...current,id])}
 return <Dialog title="АЗС в отчете" close={close}>
  <form className="report-sites" onSubmit={e=>{e.preventDefault();onApply(ids.length===all.length?null:ids);close()}}>
   <label><input type="checkbox" checked={ids.length===all.length} onChange={e=>set(e.target.checked?all:[])}/>Все доступные АЗС</label>
   <div>{sites.map(s=><label key={s.id}><input type="checkbox" checked={ids.includes(s.id)} onChange={()=>toggle(s.id)}/>{s.name}</label>)}</div>
   <button className="primary" disabled={!ids.length}><Check/>Применить · {ids.length}</button>
  </form>
 </Dialog>
}

const colors=new Map([['Картой','var(--solo-orange)'],['Наличные','var(--ink)'],['Без чека','var(--solo-gold)'],['Ведомость','var(--solo-red)']])
function Breakdown({grades=false,rows,total,lit,rub,Panel}){
 const metric=grades?'volume':'amount'
 return <Panel cls="report-breakdown" title={grades?'По маркам топлива':'По типам оплаты'}>
  <table>
   <thead><tr><th>{grades?'Марка':'Оплата'}</th><th>Заправок</th><th>Литры</th><th>Сумма, ₽</th></tr></thead>
   <tbody>{rows.map(row=>{
    const share=total[metric]?100*row[metric]/total[metric]:0
    const tone=grades?gradeColor(row.name):colors.get(row.name)||'#9c9895'
    return <tr key={row.name}>
     <td><b>{row.name}</b><span className="report-track"><span style={{width:Math.max(0,Math.min(share,100))+'%',background:tone}}/></span></td>
     <td>{row.count}</td><td>{lit(row.volume)}</td><td>{rub(row.amount)}</td>
    </tr>
   })}</tbody>
  </table>
 </Panel>
}

function StationRows({site,lit,rub,combined=false,collapsed=false}){
 const [open,toggle]=useState(!collapsed)
 return <tbody>
  {!combined&&<tr className="report-subtotal">
   <th colSpan={2} scope="rowgroup">
    {site.rows.length?<button aria-expanded={open} onClick={()=>toggle(!open)}><ChevronDown/>{site.name}</button>:<span>{site.name} · Нет заправок</span>}
   </th>
   <td>{site.total.count}</td><td>{lit(site.total.volume)}</td><td>{rub(site.total.amount)}</td>
  </tr>}
  {(combined||open)&&site.rows.map((row,i)=><tr key={i}>
   <td><span className="type"><i style={{background:gradeColor(row.grade)}}/>{row.grade}</span></td>
   <td>{row.payment}</td><td>{row.count}</td><td>{lit(row.volume)}</td><td>{rub(row.amount)}</td>
  </tr>)}
 </tbody>
}

function Results({report,Panel,fmt}){
 const {total,sites,grades,payments}=report
 const [view,changeView]=useState('По АЗС')
 const combined=view==='Суммарно'
 const shiftTime=(t,day)=>!t?'открыта':(t.slice(0,10)===day?'':t.slice(8,10)+'.'+t.slice(5,7)+' ')+t.slice(11,16)
 const sessions=report.sessions.map(s=>({...s,name:s.day.replace(/(\d{4})-(\d\d)-(\d\d)/g,'$3.$2.$1')+' · '+s.station+' · № '+s.number+' · '+shiftTime(s.start,s.day)+' – '+shiftTime(s.end,s.day)}))
 const number=n=>fmt(n/100)
 const figures=[
  ['Отпущено топлива',number(total.volume)+' л',Fuel],
  ['Сумма заправок',number(total.amount)+' ₽',Wallet],
  ['Заправок',fmt(total.count,0),ReceiptText],
  ['АЗС с заправками',sites.filter(s=>s.total.count).length+' из '+sites.length,MapPin]
 ]
 const warnings=sites.filter(s=>s.incomplete||s.summaries||s.undated)
 const common={Panel,lit:number,rub:number}
 return <>
  {!!warnings.length&&<div className="report-warnings">{warnings.map(s=><div key={s.id}><Info/><div>
   <b>{s.name}</b>
   {!!s.summaries&&<p>Смен из файловых сводок — {s.summaries}. Для них известны итоги по маркам и оплатам отдельно, без разбивки каждой марки по оплатам.</p>}
   {!!s.incomplete&&<p>Пропущено сводок — {s.incomplete}. В них нет полных данных о топливе или смена лишь частично попала в период.</p>}
   {!!s.undated&&<p>Заправки без корректной даты исключены. Всего таких записей на АЗС — {s.undated}.</p>}
  </div></div>)}</div>}
  {!total.count?<section className="panel report-empty"><ChartColumn/><h2>За этот период заправок нет</h2><p>Выберите другие даты или проверьте список АЗС.</p></section>:<>
   <div className="metrics report-totals" aria-live="polite">
    {figures.map(([name,value,Icon])=><div key={name} className="metric"><div><Icon/>{name}</div><strong>{value}</strong></div>)}
   </div>
   <div className="report-pair">
    <Breakdown {...common} grades rows={grades} total={total}/>
    <Breakdown {...common} rows={payments} total={total}/>
   </div>
   <Panel cls="report-detail" title="Марки и способы оплаты" action={<div className="tabs small">
    {['По АЗС',...(sites.length>1?['Суммарно']:[]),'По сменам'].map(v=><button key={v} className={view===v?'active':''} aria-pressed={view===v} onClick={()=>changeView(v)}>{v}</button>)}
   </div>}>
    <table>
     <thead><tr><th>Марка топлива</th><th>Тип оплаты</th><th>Заправок</th><th>Литры</th><th>Сумма, ₽</th></tr></thead>
     {combined?<StationRows site={report} combined {...common}/>:view==='По сменам'?sessions.map((site,i)=><StationRows key={site.name+site.id+i} site={site} collapsed {...common}/>):sites.map(site=><StationRows key={site.id} site={site} {...common}/>)}
     <tfoot><tr><th colSpan={2}>Итого</th><td>{total.count}</td><td>{number(total.volume)}</td><td>{number(total.amount)}</td></tr></tfoot>
    </table>
   </Panel>
  </>}
 </>
}

export default function Summary({db,can,api,downloadCsv,Dialog,Panel,fmt}){
 const [dates,change]=useState(()=>period('Этот месяц'))
 const [chosen,select]=useState(null),[picker,showPicker]=useState(false)
 const [result,set]=useState(null),[error,fail]=useState(''),[version,retry]=useState(0)
 const [exporting,lock]=useState(false),[exportError,notify]=useState('')
 const {from,to}=dates
 const invalid=!from||!to?'Выберите обе даты.':from>to?'Дата начала позже даты окончания.':''
 const params=new URLSearchParams({from,to})
 if(chosen)for(const id of chosen)params.append('sites[]',id)
 const query=params.toString()
 const report=result?.query===query?result.data:null
 const selection=!chosen?'Все доступные АЗС':chosen.length===1?db.sites.find(s=>s.id===chosen[0])?.name:'Выбрано АЗС · '+chosen.length
 useEffect(()=>{
  if(invalid)return
  let active=true
  fail('');notify('')
  const timer=setTimeout(()=>{
   api('/api/summary?'+query).then(data=>{if(active)set({data,query})})
    .catch(e=>{if(active){set(null);fail(e.message)}})
  },150)
  return ()=>{active=false;clearTimeout(timer)}
 },[query,invalid,db,version])
 async function download(){
  lock(true);notify('')
  try{await downloadCsv('/api/summary/csv?'+query,'Сводный-отчет-'+from+'_'+to+'.csv')}
  catch(e){notify(e.message)}finally{lock(false)}
 }
 return <>
  <div className="heading report-heading">
   <h1>Сводный отчет</h1>
   {can('reports.export')&&<button className="outlined" disabled={!report||!!invalid||exporting} onClick={download}><Download/>{exporting?'Выгрузка…':'Скачать CSV'}</button>}
  </div>
  <div className="report-filters">
   <div className="report-scope">
    <span>АЗС в отчете</span>
    <button className="outlined" aria-haspopup="dialog" onClick={()=>showPicker(true)}><MapPin/><span>{selection}</span><ChevronDown/></button>
   </div>
   <label>С<input type="date" name="from" required value={from} onChange={e=>change({from:e.target.value,to})}/></label>
   <label>По включительно<input type="date" name="to" required value={to} onChange={e=>change({from,to:e.target.value})}/></label>
   <div className="report-presets">{['Сегодня','Вчера','7 дней','Этот месяц'].map(label=>{
    const range=period(label)
    return <button key={label} aria-pressed={from===range.from&&to===range.to} onClick={()=>change(range)}>{label}</button>
   })}</div>
  </div>
  {picker&&<SitePicker sites={db.sites} chosen={chosen} onApply={select} close={()=>showPicker(false)} Dialog={Dialog}/>}
  {exportError&&<p role="alert">{exportError}</p>}
  {invalid?<p role="alert">{invalid}</p>:error?<p role="alert">{error} <button className="link" onClick={()=>retry(x=>x+1)}>Повторить</button></p>:
   !report?<p className="empty" role="status">Собираем отчет…</p>:<Results key={query} {...{report,Panel,fmt}}/>}
  <p className="note">Даты определяются по местному времени заправки в ТОПАЗе. В сумму входят заправки по ведомости и без чека. Данные открытых смен могут обновляться.</p>
 </>
}
